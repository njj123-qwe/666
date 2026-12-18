using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    public sealed class HostBridge
    {
        public readonly OfficeSimulation Simulation;
        internal const int MaxPending = 16;
        // A bridge is a handle to one simulation's inbox. Transient wrappers
        // must not lose pending commands or make a coalesced wire sequence
        // reusable. Weak object keys keep equal round IDs in separate rooms
        // independent and let an abandoned simulation take its inbox with it.
        private static readonly ConditionalWeakTable<OfficeSimulation, Inbox> Inboxes =
            new ConditionalWeakTable<OfficeSimulation, Inbox>();
        private readonly Inbox inbox;
        private readonly LocalSession local;

        internal HostBridge(LocalSession session) : this(session.Simulation)
        {
            local = session;
        }

        private sealed class Inbox
        {
            internal readonly Queue<PlayerIntent>[] Incoming;
            internal readonly int[] LastWire, LastSampled, LastApplied;
            internal readonly PlayerIntent[] Step;
            internal readonly bool[] ReadNextPose;
            internal readonly PlayerIntent.ButtonHistory[] BeforeCut;
            internal readonly UseButton[] Use;
            internal readonly LeavePolicy Leaving = new LeavePolicy();
            internal readonly EndVote Votes = new EndVote();

            internal Inbox(OfficeSimulation simulation)
            {
                int count = 0;
                foreach (int slot in simulation.Current.Connected) count = Math.Max(count, slot + 1);
                Incoming = new Queue<PlayerIntent>[count];
                LastWire = new int[count];
                LastSampled = new int[count];
                LastApplied = new int[count];
                Step = new PlayerIntent[count];
                ReadNextPose = new bool[count];
                BeforeCut = new PlayerIntent.ButtonHistory[count];
                Use = new UseButton[count];
                for (int i = 0; i < count; ++i)
                {
                    Incoming[i] = new Queue<PlayerIntent>(MaxPending);
                    Use[i] = new UseButton();
                    LastWire[i] = LastSampled[i] = LastApplied[i] = -1;
                }
            }
        }

        // E changes alternate and can outlive their wire packets. Keep just
        // their sequence numbers so a direct input can supersede older edges.
        private sealed class UseButton
        {
            private bool received, physical, held;
            private readonly Queue<int> changes = new Queue<int>(MaxPending);

            internal void Attach(bool initial, int consumed, bool advanced)
            {
                if (!advanced && changes.Count > 0) return;
                while (changes.Count > 0 && changes.Peek() <= consumed)
                {
                    changes.Dequeue();
                    held = !held;
                }
                // The next edge already matches the direct input's level.
                if (changes.Count > 0 && held != initial) changes.Dequeue();
                held = initial;
                if (changes.Count == 0) physical = initial;
            }

            internal void Sample(bool down, int sequence)
            {
                received = true;
                if (down == physical) return;
                physical = down;
                if (changes.Count == MaxPending) { changes.Dequeue(); changes.Dequeue(); }
                changes.Enqueue(sequence);
            }

            internal bool Read()
            {
                if (changes.Count > 0) { held = !held; changes.Dequeue(); }
                else if (!received) physical = held = false;
                received = false;
                return held;
            }
        }

        public HostBridge(OfficeSimulation simulation)
        {
            if (simulation == null) throw new ArgumentNullException("simulation");
            Simulation = simulation;
            inbox = Inboxes.GetValue(simulation, sim => new Inbox(sim));
            // Direct B2 input can advance the simulation between attachments.
            // The accepted wire sequence can be much higher and must never fall.
            foreach (int i in simulation.Current.Connected)
            {
                bool useHeld;
                int consumed = simulation.LastInputSequence(i, out useHeld);
                bool advanced = consumed > inbox.LastApplied[i];
                var queue = inbox.Incoming[i];
                if (advanced)
                    while (queue.Count > 0 && queue.Peek().Sequence <= consumed) queue.Dequeue();
                inbox.Use[i].Attach(useHeld, consumed, advanced);
                inbox.LastApplied[i] = consumed;
                inbox.LastWire[i] = Math.Max(inbox.LastWire[i], consumed);
            }
        }

        internal static bool Valid(PlayerIntent input)
        {
            return input.ValidAxes && input.Target == null && input.Sequence >= 0 &&
                (!input.GrabPressed || input.GrabHeld) && (!input.GrabReleased || !input.GrabHeld);
        }

        public bool Submit(int slot, int sequence, PlayerIntent input)
        {
            var state = Simulation.Current;
            if (state.Finished || slot < 0 || slot >= inbox.Incoming.Length || !state.Connected.Contains(slot) ||
                inbox.Leaving.Pending(slot) ||
                input.RoundId != state.RoundId || input.Slot != slot || input.Sequence != sequence ||
                sequence <= inbox.LastWire[slot] || !Valid(input) || Pending(slot) >= MaxPending) return false;
            if (input.Cancel) Cancel(slot);
            inbox.Incoming[slot].Enqueue(input);
            inbox.LastWire[slot] = sequence;
            return true;
        }

        public int Pending(int slot) { return inbox.Incoming[slot].Count; }

        internal void Cancel(int slot) { inbox.Votes.Cancel(slot, Simulation.Current.Tick + 1); }

        internal void Disconnect(int slot)
        {
            var state = Simulation.Current;
            if (state.Connected.Contains(slot) && inbox.Leaving.OnLeft(slot, state.Tick + 1))
            {
                inbox.Incoming[slot].Clear();
                inbox.Use[slot] = new UseButton();
            }
        }

        // All ordinary samples through the first grab/release share this
        // step. Keep later edges and their look deltas in order. A turn
        // after pressing must not change which target that press aimed at.
        private PlayerIntent ReadStep(int slot, InputStream stream)
        {
            // Fold controls only after takeover has filtered obsolete packets.
            // A deferred hand edge must not repeat movement or button levels.
            var queue = inbox.Incoming[slot];
            var controls = default(PlayerIntent);
            foreach (var input in queue)
            {
                if (input.Sequence <= inbox.LastSampled[slot]) continue;
                inbox.Use[slot].Sample(input.UseHeld, input.Sequence);
                controls.Forward = input.Forward;
                controls.Strafe = input.Strafe;
                controls.RecoverHeld |= input.RecoverHeld;
                controls.Brake |= input.Brake;
            }
            inbox.LastSampled[slot] = inbox.LastWire[slot];
            // Count actual B2 commands separately. Silence consumes no sequence.
            bool useHeld = inbox.Use[slot].Read();
            if (inbox.LastApplied[slot] == int.MaxValue)
                return new PlayerIntent(Simulation.Current.RoundId, slot, -1);
            if (queue.Count == 0 && !useHeld)
            {
                var waiting = new PlayerIntent(Simulation.Current.RoundId, slot, inbox.LastApplied[slot] + 1);
                if (stream == null || !stream.BridgeGap(ref waiting))
                    return new PlayerIntent(Simulation.Current.RoundId, slot, -1);
                ++inbox.LastApplied[slot];
                return waiting;
            }
            var result = new PlayerIntent(Simulation.Current.RoundId, slot, ++inbox.LastApplied[slot]) {
                UseHeld = useHeld,
                Forward = controls.Forward, Strafe = controls.Strafe,
                RecoverHeld = controls.RecoverHeld, Brake = controls.Brake
            };
            if (queue.Count == 0) { result.MissingPose = true; return result; }
            PlayerIntent command;
            double yaw = 0, pitch = 0;
            do
            {
                command = queue.Dequeue();
                yaw += command.YawDelta;
                pitch += command.PitchDelta;
            } while (queue.Count > 0 && !command.HasEdge && !inbox.ReadNextPose[slot] &&
                !inbox.BeforeCut[slot].Known && !command.BeforeCut.Known);

            if (!command.MissingPose)
            {
                result.BeforeCut = command.BeforeCut.Known ? command.BeforeCut : inbox.BeforeCut[slot];
                inbox.BeforeCut[slot] = default(PlayerIntent.ButtonHistory);
                inbox.ReadNextPose[slot] = command.LiftPressed || command.SlidePressed || command.TossPressed ||
                    command.RerollPressed || command.DropPressed || command.GachaPressed || command.Kit != KitKeys.None;
            }
            result.MissingPose = command.MissingPose;
            result.LiftPressed = command.LiftPressed;
            result.SlidePressed = command.SlidePressed;
            result.TossPressed = command.TossPressed;
            result.RerollPressed = command.RerollPressed;
            result.DropPressed = command.DropPressed;
            result.GachaPressed = command.GachaPressed;
            result.Emote = command.Emote;
            result.Kit = command.Kit;
            result.GrabPressed = command.GrabPressed;
            result.GrabReleased = command.GrabReleased;
            result.GrabHeld = command.GrabHeld;
            result.TapMode = command.TapMode;
            result.YawDelta = yaw % (2 * Math.PI);
            result.PitchDelta = Math.Max(-2 * Math.PI, Math.Min(2 * Math.PI, pitch));
            return result;
        }

        public Snapshot Tick() { return Tick(null); }

        private void Arrived(int slot, InputStream stream)
        {
            bool driving = Reach.Owner(Simulation.Current, Reach.Handle) == slot;
            if (stream != null) stream.Arrived(Simulation.Current.Tick, driving);
            var queue = inbox.Incoming[slot];
            PlayerIntent? release = null;
            foreach (var command in queue)
            {
                inbox.BeforeCut[slot].Observe(command);
                if (driving && !release.HasValue && InputStream.LetGo(command))
                    release = InputStream.Release(command);
            }
            queue.Clear();
            if (release.HasValue) queue.Enqueue(release.Value);
            // The simulation's gesture latch survives a ride. Preserve the
            // next physical sample as well, even across a long network gap.
            inbox.Use[slot] = new UseButton();
        }

        internal Snapshot Tick(InputStream[] streams)
        {
            int tick = Simulation.Current.Tick + 1;
            int riding = 0;
            int floorsBefore = 0;
            for (int i = 0; i < inbox.Step.Length; ++i)
            {
                var p = Simulation.Player(i);
                floorsBefore |= (p.Floor & 3) << (i * 2);
                if (p.RideTicks > 0) riding |= 1 << i;
                inbox.Step[i] = ReadStep(i, streams == null ? null : streams[i]);
                inbox.Step[i].Cancel = inbox.Votes.Take(i, tick);
            }
            var leaving = inbox.Leaving.Drain(tick);
            var state = local == null ? Simulation.Tick(inbox.Step, leaving) : local.Tick(inbox.Step, leaving);
            foreach (int i in state.Connected)
            {
                var nowP = Simulation.Player(i);
                int prevFloor = (floorsBefore >> (i * 2)) & 3;
                if (nowP.RideTicks == 0 && ((riding & (1 << i)) != 0 || nowP.Floor != prevFloor))
                    Arrived(i, streams == null ? null : streams[i]);
            }
            Array.Clear(inbox.Step, 0, inbox.Step.Length);
            return state;
        }
    }
}
