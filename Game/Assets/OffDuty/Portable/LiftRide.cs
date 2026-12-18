using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // An individual ride. All steps, including the first and last, consume time.
    // The destination is disclosed only as its doors start opening.
    public sealed class LiftRide
    {
        public const int Duration = 35, FastDuration = 18, Opening = 10;
        internal const int NoticeDuration = Round.TicksPerSecond;
        private int noticeUntil;
        private bool lastPress, waitUse, waitRecover;
        internal LiftRide() { }

        // The network sends one bounded code, never arbitrary HUD text.
        internal const string Outside = "走进蓝色客梯再按 F", Occupied = "先松手或送达同事，再按 F",
            Loaded = "车上有人 · 先送达或松开车把", Recovering = "先停止扶车，再按 F",
            Gripping = "握稳车把再按 F", Moving = "按空格停稳空车，再按 F", Blocked = "出口被挡 · 稍后再按 F";

        internal static bool AtGate(PlayerBody p, FloorMap map, bool driving, CartBody cart)
        {
            return map.IsTower && map.BlueLift.Contains(driving ? cart.Position : p.Position);
        }

        private static string Denied(PlayerBody p, FloorMap map, CartBody cart,
            Snapshot state, PlayerIntent input, string held)
        {
            bool driving = held == Reach.Handle;
            if (!AtGate(p, map, driving, cart)) return Outside;
            if (held == null) return "";
            if (!driving) return Occupied;
            if (state.Seats[0] != null || state.Seats[1] != null) return Loaded;
            if (p.RecoveryTicks > 0 || input.RecoverHeld) return Recovering;
            if (cart.Floor != p.Floor || p.Position.DistanceTo(cart.Trail) > .01 ||
                (input.TapMode ? input.GrabPressed : input.GrabReleased)) return Gripping;
            if (Math.Abs(cart.Speed) > .001 || Math.Abs(cart.RuleSpeed) > .001 ||
                Math.Abs(cart.YawRate) > .001) return Moving;
            return "";
        }

        // Companions may share a trip. Prefer separate places inside the cab,
        // keeping a centre lane for a cart already there or en route.
        private static bool TryFootBerth(FloorMap map, int floor, CartBody cart, PlayerBody[] people,
            Snapshot state, out PlanPoint berth)
        {
            var centre = map.BlueArrival;
            bool reserveLane = state.Connected.Count > 1 || cart.Riding;
            // Check the three rows inside first, then continue out to the lobby.
            for (int row = 0; row < 7; ++row)
            for (int col = 0; col < 3; ++col)
            {
                if (reserveLane && col == 0 && row < 3) continue;
                double side = col == 0 ? 0 : col == 1 ? -1.2 : 1.2;
                var point = centre + new PlanPoint(side, (row < 3 ? -row : row - 2) * .85);
                if (cart.Floor == floor &&
                    point.DistanceTo(cart.Position) <= OfficeLayout.CartRadius + OfficeLayout.PlayerRadius) continue;
                bool clear = true;
                foreach (int slot in state.Connected)
                    if (people[slot].Floor == floor &&
                        people[slot].Position.DistanceTo(point) <= OfficeLayout.PlayerRadius * 2)
                        clear = false;
                if (!clear || !map.CanPass(centre, point, OfficeLayout.PlayerRadius)) continue;
                berth = point;
                return true;
            }
            berth = default(PlanPoint);
            return false;
        }

        // The arriving cart faces south. Check its actual rectangle and the
        // driver's disk as a pair, without pushing anyone already in the lift.
        private static bool TryCartBerth(FloorMap map, int floor, PlayerBody[] people, Snapshot state,
            out PlanPoint berth)
        {
            var trail = new PlanPoint(0, CartBody.TrailOffset);
            for (int row = 0; row <= 12; ++row)
            for (int column = 0; column < 3; ++column)
            {
                // Try the usual berth and its two flanks first. A full cab
                // extends into a clear three-metre stretch of the lobby.
                double side = column == 0 ? 0 : column == 1 ? -.85 : .85;
                var point = map.BlueArrival + new PlanPoint(side, row * .25);
                var driver = point - trail;
                if (!map.CanPass(map.BlueArrival, point, OfficeLayout.CartRadius) ||
                    !map.CanPass(map.BlueArrival - trail, driver, OfficeLayout.PlayerRadius)) continue;
                bool clear = true;
                foreach (int slot in state.Connected)
                {
                    if (people[slot].Floor != floor) continue;
                    var waiting = people[slot].Position;
                    var d = waiting - point;
                    double dx = Math.Max(0, Math.Abs(d.X) - OfficeLayout.CartWidth / 2);
                    double dy = Math.Max(0, Math.Abs(d.Y) - OfficeLayout.CartDepth / 2);
                    if (dx * dx + dy * dy <= OfficeLayout.PlayerRadius * OfficeLayout.PlayerRadius ||
                        waiting.DistanceTo(driver) <= 2 * OfficeLayout.PlayerRadius)
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear) continue;
                berth = point;
                return true;
            }
            berth = default(PlanPoint);
            return false;
        }

        internal bool Advance(int slot, TowerLayout layout, Snapshot state, PlayerBody[] people,
            ref PlayerIntent input, ref CartBody cart, out bool release, bool fastLift = false)
        {
            release = false;
            var p = people[slot];
            string held;
            state.Holders.TryGetValue(slot, out held);
            // A missing or rejected sample is not a physical key release.
            bool sample = input.Sequence >= 0 && !input.MissingPose;
            if (sample && input.BeforeCut.Known) lastPress = input.BeforeCut.Lift;
            bool edge = sample && input.LiftPressed && !lastPress;
            if (sample) lastPress = input.LiftPressed;
            if (state.Tick >= noticeUntil) p.LiftReason = "";
            if (p.RideTicks == 0 && edge)
            {
                p.LiftReason = Denied(p, layout.For(p.Floor), cart, state, input, held);
                noticeUntil = state.Tick + NoticeDuration;
                if (p.LiftReason.Length == 0)
                {
                    p.RideTicks = fastLift ? FastDuration : Duration;
                    if (held == Reach.Handle)
                    {
                        cart.Riding = true;
                        cart.Velocity = new PlanPoint();
                        cart.YawRate = cart.Speed = cart.RuleSpeed = cart.Nudge = 0;
                    }
                }
            }

            // Continuous E and R from the old floor must be released before use.
            if (input.Sequence >= 0)
            {
                if (!input.UseHeld) waitUse = false;
                if (!input.RecoverHeld) waitRecover = false;
            }
            if (p.RideTicks == 0)
            {
                if (waitUse) input.UseHeld = false;
                if (waitRecover) input.RecoverHeld = false;
                people[slot] = p;
                return false;
            }

            waitUse |= input.UseHeld;
            waitRecover |= input.RecoverHeld;
            // Recovery runs later this step, even when the countdown reaches zero.
            input.RecoverHeld = false;
            p.Velocity = new PlanPoint();
            p.RecoveryTicks = 0;
            bool driving = held == Reach.Handle;
            release = driving && (input.TapMode ? input.GrabPressed : input.GrabReleased);
            if (--p.RideTicks == Opening)
            {
                int next = (p.Floor + 1) % layout.FloorCount;
                var map = layout.For(next);
                PlanPoint berth;
                bool bringingCart = driving && !release;
                bool clear = bringingCart
                    ? TryCartBerth(map, next, people, state, out berth)
                    : TryFootBerth(map, next, cart, people, state, out berth);
                if (!clear)
                {
                    p.RideTicks = 0;
                    p.LiftReason = Blocked;
                    noticeUntil = state.Tick + NoticeDuration;
                    people[slot] = p;
                    return true;
                }
                if (bringingCart)
                {
                    cart.Floor = next;
                    cart.Yaw = Math.PI;
                    cart.Position = berth;
                    p.Position = cart.Trail;
                }
                else p.Position = berth;
                p.Floor = next;
                p.Yaw = Math.PI;
                p.Pitch = -.10;
            }
            people[slot] = p;
            return true;
        }
    }
}
