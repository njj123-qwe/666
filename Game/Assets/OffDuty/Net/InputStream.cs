using System;
using System.Collections.Generic;
using OffDuty.Play;

namespace OffDuty.Net
{
    // One consumer at 50 Hz per connected guest. A 30 Hz view can generate
    // two consecutive samples in one call. Draining one at a time avoids
    // losing half a step or breaking a long hold. No sample is ever replayed.
    internal sealed class InputStream
    {
        // A resize or the first heavy scene can stall a host for 600 ms.
        // Bound this real-time receiving window separately from the bridge's
        // one-step inbox. Even a full window cannot move or charge twice.
        private const int Backlog = 40;
        private const int RecoveryWindow = 12;
        private readonly List<PlayerIntent> samples = new List<PlayerIntent>(Backlog);
        private int nextPose;
        private int highest = -1;
        private PlayerIntent last;
        private PlayerIntent.ButtonHistory beforeCut;
        private int gaps, minimumView;
        private bool waitForRelease, readNextPose;

        internal bool Accept(PlayerIntent command, HostBridge bridge)
        {
            if (command.Sequence <= highest) return true;
            highest = command.Sequence;
            if (command.Cancel)
            {
                bridge.Cancel(command.Slot);
                command.Cancel = false;
            }
            if (command.ViewTick < minimumView)
            {
                beforeCut.Observe(command);
                if (!LetGo(command) || Reach.Owner(bridge.Simulation.Current, Reach.Handle) != command.Slot)
                    return true;
                command = Release(command);
            }
            if (samples.Count == Backlog) return false;
            samples.Add(command);
            return true;
        }

        internal static bool LetGo(PlayerIntent input)
        {
            return input.TapMode ? input.GrabPressed : input.GrabReleased;
        }

        internal static PlayerIntent Release(PlayerIntent input)
        {
            return new PlayerIntent(input.RoundId, input.Slot, input.Sequence) {
                GrabReleased = true, MissingPose = true
            };
        }

        // A click sent before the arrival acknowledgement cannot start
        // another trip or turn the new camera. Letting go of an empty cart
        // is the sole local action that remains meaningful across the cut.
        internal void Arrived(int tick, bool driving)
        {
            PlayerIntent? release = null;
            for (int i = nextPose; i < samples.Count; ++i)
            {
                beforeCut.Observe(samples[i]);
                if (driving && !release.HasValue && LetGo(samples[i])) release = Release(samples[i]);
            }
            samples.Clear();
            if (release.HasValue) samples.Add(release.Value);
            minimumView = tick;
            nextPose = gaps = 0;
            // Preserve the key latch. If the first two new samples are a
            // real release and re-press, neither may be folded away.
            waitForRelease = false;
            last = default(PlayerIntent);
        }

        private int ReadPose(ref PlayerIntent input, int count, int acknowledged)
        {
            // E, R and brake keep their original sample clock. An earlier
            // contest may already have consumed this sample's movement.
            if (nextPose == samples.Count)
            {
                input.Forward = input.Strafe = input.YawDelta = input.PitchDelta = 0;
                input.GrabPressed = input.GrabReleased = false;
                input.LiftPressed = input.SlidePressed = false;
                input.Kit = KitKeys.None;
                input.MissingPose = true;
                input.GrabHeld = last.GrabHeld;
                input.TapMode = last.TapMode;
                return acknowledged;
            }

            // The first grip already received belongs to this host step, even
            // after idle samples. Use one movement and only aim up to that
            // edge. Later turns and releases belong to a later step.
            int end = Math.Max(nextPose, count - 1);
            if (readNextPose || beforeCut.Known) end = nextPose;
            else for (int i = nextPose; i < samples.Count; ++i)
                if (samples[i].HasEdge) { end = i; break; }
            var pose = samples[end];
            if (!pose.MissingPose)
            {
                input.BeforeCut = beforeCut;
                beforeCut = default(PlayerIntent.ButtonHistory);
                readNextPose = pose.LiftPressed || pose.SlidePressed || pose.Kit != KitKeys.None;
            }
            input.LiftPressed = pose.LiftPressed;
            input.SlidePressed = pose.SlidePressed;
            input.Kit = pose.Kit;
            input.MissingPose = pose.MissingPose;
            input.Forward = pose.Forward;
            input.Strafe = pose.Strafe;
            input.GrabPressed = pose.GrabPressed;
            input.GrabReleased = pose.GrabReleased;
            input.GrabHeld = pose.GrabHeld;
            input.TapMode = pose.TapMode;
            double yaw = 0, pitch = 0;
            for (; nextPose <= end; ++nextPose)
            {
                yaw += samples[nextPose].YawDelta;
                pitch += samples[nextPose].PitchDelta;
            }
            input.YawDelta = yaw % (2 * Math.PI);
            input.PitchDelta = Math.Max(-2 * Math.PI, Math.Min(2 * Math.PI, pitch));
            return pose.Sequence;
        }

        internal void Apply(HostBridge bridge, int slot, ref int acknowledged)
        {
            if (samples.Count == 0) return;
            // A faster clock or a delayed TCP burst must not leave the camera
            // permanently behind. Fold only the oldest continuous samples,
            // keeping every click and E edge in its original order.
            int count = 1;
            while (samples.Count - count >= 6)
            {
                var previous = samples[count - 1];
                var next = samples[count];
                // Unlike a directional level, each R sample is one real
                // step of charge. Preserve short bursts across a retry.
                if (previous.RecoverHeld && samples.Count - count < RecoveryWindow) break;
                if (previous.HasEdge || (readNextPose || beforeCut.Known) && count > nextPose ||
                    previous.UseHeld != next.UseHeld || previous.RecoverHeld != next.RecoverHeld ||
                    previous.Brake != next.Brake) break;
                ++count;
            }
            var input = samples[count - 1];
            int pose = ReadPose(ref input, count, acknowledged);
            samples.RemoveRange(0, count);
            nextPose -= count;
            if (!input.UseHeld) waitForRelease = false;
            if (waitForRelease) input.UseHeld = false;
            if (bridge.Submit(slot, input.Sequence, input))
            {
                acknowledged = pose;
                last = input;
                gaps = 0;
            }
        }

        internal bool BridgeGap(ref PlayerIntent command)
        {
            command.MissingPose = true;
            // Host and guest may drain different counts on the same display
            // callback. Bridge up to 40 ms with levels alone. A longer
            // retry only freezes R progress. Never invent a movement,
            // a tap or another step of charge for an absent player.
            if (++gaps > 2)
            {
                if (last.UseHeld) waitForRelease = true;
                if (gaps > RecoveryWindow || !last.RecoverHeld) return false;
                command.RecoverHeld = command.PauseRecovery = true;
                return true;
            }
            if (!last.RecoverHeld && !last.UseHeld && !last.Brake && !last.GrabHeld) return false;
            command.GrabHeld = last.GrabHeld;
            command.TapMode = last.TapMode;
            command.UseHeld = last.UseHeld;
            command.Brake = last.Brake;
            command.RecoverHeld = last.RecoverHeld;
            command.PauseRecovery = true;
            return true;
        }
    }
}
