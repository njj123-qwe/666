using System;

namespace OffDuty.Play
{
    // One authorized slot, one 20 ms step. Metres use PlanPoint axes. Look deltas
    // are radians, clockwise yaw from north and positive pitch above horizontal.
    public struct PlayerIntent
    {
        public readonly long RoundId;
        public readonly int Slot, Sequence;
        public double Forward, Strafe, YawDelta, PitchDelta;
        public bool GrabPressed, GrabReleased, GrabHeld, TapMode;
        public KitKeys Kit;
        public EmoteKind Emote;
        public bool UseHeld, Brake, RecoverHeld, Cancel, LiftPressed, SlidePressed, TossPressed, RerollPressed, DropPressed, GachaPressed;
        // Host-only gap between real samples. Never accepted on the wire.
        internal bool PauseRecovery;
        // The last confirmed view known when an input was made. A delayed
        // gesture from a closing lift must not run after the doors reopen.
        internal int ViewTick;
        // No fresh look or edge sample was available for this host step.
        internal bool MissingPose;
        // Host history only. A real pose discarded at a lift boundary can
        // establish the previous button levels, never an action of its own.
        internal struct ButtonHistory
        {
            internal bool Known, Lift, Slide, Toss, Reroll, Drop, Gacha;
            internal KitKeys Kit;
            internal EmoteKind Emote;
            internal void Observe(PlayerIntent sample)
            {
                if (sample.MissingPose) return;
                Known = true;
                Lift = sample.LiftPressed;
                Slide = sample.SlidePressed;
                Toss = sample.TossPressed;
                Reroll = sample.RerollPressed;
                Drop = sample.DropPressed;
                Gacha = sample.GachaPressed;
                Kit = sample.Kit;
                Emote = sample.Emote;
            }
        }
        internal ButtonHistory BeforeCut;
        internal bool HasEdge { get { return GrabPressed || GrabReleased || LiftPressed || SlidePressed || TossPressed || RerollPressed || DropPressed || GachaPressed || Emote != EmoteKind.None || Kit != KitKeys.None; } }
        // Optional expected target. Never overrides authoritative focus/range.
        public string Target;

        public PlayerIntent(long roundId, int slot, int sequence) : this()
        {
            RoundId = roundId;
            Slot = slot;
            Sequence = sequence;
        }

        public bool ValidAxes
        {
            get
            {
                return (byte)Kit <= 63 && (byte)Emote <= (byte)EmoteKind.Nice &&
                    Math.Abs(Forward) <= 1 && Math.Abs(Strafe) <= 1 &&
                    Math.Abs(YawDelta) <= 2 * Math.PI && Math.Abs(PitchDelta) <= 2 * Math.PI;
            }
        }
    }

    // Dynamic input updates and fixed simulation ticks need not interleave.
    // Drain at most one edge per key per step so a click between ticks stays visible.
    public sealed class IntentBuffer
    {
        private struct Button
        {
            private bool physical, held;
            private int edges;

            public void Set(bool down)
            {
                if (down == physical) return;
                physical = down;
                // Keep the most recent complete clicks if the consumer stalls.
                if (edges == 16) edges -= 2;
                ++edges;
            }

            public bool Read(out bool pressed, out bool released)
            {
                pressed = edges > 0 && !held;
                released = edges > 0 && held;
                if (edges > 0) { held = !held; --edges; }
                return held;
            }
        }

        private Button grab, use, brake, recover, cancel, lift, slide, toss, reroll, drop, gacha, tool, weapon, wear, shop1, shop2, shop3;
        private EmoteKind pendingEmote;
        private double yaw, pitch;
        public double Forward, Strafe;
        public bool TapMode;

        public void SetGrab(bool held) { grab.Set(held); }
        public void SetUse(bool held) { use.Set(held); }
        public void SetBrake(bool held) { brake.Set(held); }
        public void SetRecover(bool held) { recover.Set(held); }
        public void SetCancel(bool held) { cancel.Set(held); }
        public void SetLift(bool held) { lift.Set(held); }
        public void SetTool(bool held) { tool.Set(held); }
        public void SetWeapon(bool held) { weapon.Set(held); }
        public void SetWear(bool held) { wear.Set(held); }
        public void SetShop1(bool held) { shop1.Set(held); }
        public void SetShop2(bool held) { shop2.Set(held); }
        public void SetShop3(bool held) { shop3.Set(held); }
        public void SetSlide(bool held) { slide.Set(held); }
        public void SetToss(bool held) { toss.Set(held); }
        public void SetReroll(bool held) { reroll.Set(held); }
        public void SetDrop(bool held) { drop.Set(held); }
        public void SetGacha(bool held) { gacha.Set(held); }
        public void TriggerEmote(EmoteKind kind) { if (kind != EmoteKind.None) pendingEmote = kind; }

        public void Look(double yawDelta, double pitchDelta)
        {
            yaw += yawDelta;
            pitch += pitchDelta;
        }

        public PlayerIntent Read(long round, int slot, int sequence)
        {
            var input = new PlayerIntent(round, slot, sequence);
            input.Forward = Forward;
            input.Strafe = Strafe;
            input.YawDelta = yaw % (Math.PI * 2);
            input.PitchDelta = Math.Max(-Math.PI, Math.Min(Math.PI, pitch));
            yaw = pitch = 0;
            input.TapMode = TapMode;
            input.GrabHeld = grab.Read(out input.GrabPressed, out input.GrabReleased);
            bool pressed, released;
            input.UseHeld = use.Read(out pressed, out released);
            input.Brake = brake.Read(out pressed, out released);
            input.RecoverHeld = recover.Read(out pressed, out released);
            cancel.Read(out input.Cancel, out released);
            lift.Read(out input.LiftPressed, out released);
            slide.Read(out input.SlidePressed, out released);
            toss.Read(out input.TossPressed, out released);
            reroll.Read(out input.RerollPressed, out released);
            drop.Read(out input.DropPressed, out released);
            gacha.Read(out input.GachaPressed, out released);
            input.Emote = pendingEmote;
            pendingEmote = EmoteKind.None;
            tool.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Tool;
            weapon.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Weapon;
            wear.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Wear;
            shop1.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Shop1;
            shop2.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Shop2;
            shop3.Read(out pressed, out released);
            if (pressed) input.Kit |= KitKeys.Shop3;
            return input;
        }
    }
}
