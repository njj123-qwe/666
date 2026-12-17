using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    // Rules, interactions, ownership and HUD always use the latest confirmed
    // state. Other players' motion trails by four to five steps. Use a much
    // shorter interpolation window for the guest holding the cart.
    internal sealed class ViewBuffer
    {
        private readonly List<RoomFrame> frames = new List<RoomFrame>();
        private readonly Queue<PlayerIntent> pending = new Queue<PlayerIntent>();
        private int viewer, driveStart, firstLookTick;
        // Discontinuities belong to one body. A lift upstairs must not
        // interrupt the driver's smooth motion down here.
        private readonly int[] peopleCut = new int[4], ridersCut = new int[7];
        private int cartCut, lastPrediction = -1;
        private double time, alignedYaw;
        private RoomFrame released;
        internal RoomFrame Display { get; private set; }

        internal void Clear()
        {
            frames.Clear();
            pending.Clear();
            Display = null;
            released = null;
            firstLookTick = 0;
            driveStart = 0;
            lastPrediction = -1;
            cartCut = 0;
            Array.Clear(peopleCut, 0, peopleCut.Length);
            Array.Clear(ridersCut, 0, ridersCut.Length);
            time = 0;
        }

        private void MarkCuts(RoomFrame frame, RoomFrame prior, bool cart)
        {
            int tick = frame.State.Tick;
            if (cart) cartCut = tick;
            for (int i = 0; i < frame.People.Length; ++i)
            {
                string before, now;
                prior.State.Holders.TryGetValue(i, out before);
                frame.State.Holders.TryGetValue(i, out now);
                if (before != now || frame.State.Connected.Contains(i) != prior.State.Connected.Contains(i) ||
                    RoomFrame.RideChanged(prior.People[i], frame.People[i]) || cart && now == Reach.Handle)
                    peopleCut[i] = tick;
            }
            for (int i = 0; i < frame.Riders.Length; ++i)
            {
                var rider = frame.Riders[i];
                var old = prior.Riders[i];
                string id = rider.Id;
                if (id == null) continue;
                if (id != old.Id || rider.Active != old.Active || rider.SlideTick != old.SlideTick ||
                    rider.Floor != old.Floor || Reach.Owner(frame.State, id) != Reach.Owner(prior.State, id) ||
                    frame.State.Seats.IndexOf(id) != prior.State.Seats.IndexOf(id) ||
                    frame.State.Returns.ContainsKey(id) != prior.State.Returns.ContainsKey(id))
                    ridersCut[i] = tick;
            }
        }

        internal void Add(RoomFrame frame, int slot)
        {
            var before = frames.Count == 0 ? null : frames[frames.Count - 1];
            if (before != null && (before.State.RoundId != frame.State.RoundId || viewer != slot))
            {
                Clear();
                before = null;
            }
            viewer = slot;
            if (frame.Effects.Tower != null && frame.Acknowledged != null)
                lastPrediction = Math.Max(lastPrediction, frame.Acknowledged[slot]);
            // Never play a previous driver's path or a recovery into this
            // grip. Start at the confirmed pose after the cut.
            int owner = Reach.Owner(frame.State, Reach.Handle);
            int prior = before == null ? -1 : Reach.Owner(before.State, Reach.Handle);
            bool cut = frame.Cart.RecoveryCooldown == CartRecovery.CooldownTicks;
            if (frame.Effects.Tower != null && before != null)
            {
                bool riding = before.Cart.Floor != frame.Cart.Floor || before.Cart.Riding != frame.Cart.Riding;
                bool local = RoomFrame.RideChanged(before.People[slot], frame.People[slot]);
                MarkCuts(frame, before, cut || riding || prior != owner);
                if (local || frame.People[slot].RideTicks > 0) pending.Clear();
                cut |= local || riding;
            }
            if (owner == slot && (prior != slot || cut))
            {
                driveStart = frame.State.Tick;
                firstLookTick = cut ? driveStart : 0;
            }
            if (owner >= 0 || cut || frame.State.Holders.ContainsKey(slot)) released = null;
            else if (prior == slot) released = frame;
            double look = 0;
            bool turned = false;
            while (pending.Count > 0 && pending.Peek().Sequence <= frame.Acknowledged[slot])
            {
                double delta = pending.Dequeue().YawDelta;
                look += delta;
                turned |= delta != 0;
            }
            if (prior == slot && firstLookTick == 0 && turned)
            {
                // A receipt can acknowledge several mouse samples. Their full
                // sum is already visible. Only the automatic turn belongs in
                // the remaining segment of the buffered approach.
                firstLookTick = frame.State.Tick;
                alignedYaw = frame.People[slot].Yaw - look;
            }
            frames.Add(frame);
            if (frames.Count > 12) frames.RemoveAt(0);
            Display = frame;
        }

        internal void Predict(PlayerIntent command)
        {
            if (Display == null || Display.State.Finished || command.RoundId != Display.State.RoundId ||
                command.Slot != viewer || command.Sequence <= lastPrediction) return;
            lastPrediction = command.Sequence;
            if (Display.People[viewer].RideTicks > 0) return;
            if (pending.Count == 12) pending.Dequeue();
            pending.Enqueue(command);
        }

        private static PlanPoint Mix(PlanPoint a, PlanPoint b, double t)
        {
            // Recoveries and teleports are cuts, never glides through a wall.
            return a.DistanceTo(b) > 1 ? b : a + (b - a) * t;
        }

        private static double Turn(double a, double b, double t)
        {
            return GroundMotion.Wrap(a + GroundMotion.Wrap(b - a) * t);
        }

        private void Drive(ref CartBody cart, ref PlayerBody driver, FloorMap map)
        {
            // Each host tick carries at least ownership. With full poses at
            // most three steps apart, two to three steps of history suffice
            // even while steering. Never advance past a received pose.
            // After letting go, ease from the driver clock back to the
            // spectator clock over four steps, never sampling backwards.
            double lead = released == null ? 2 : Math.Min(2, Math.Max(0, (released.State.Tick - time - 1) / 2));
            double at = Math.Max(driveStart, time + lead);
            int i = frames.Count - 1;
            while (i > 0 && frames[i].State.Tick > at) --i;
            var a = frames[i];
            var b = frames[Math.Min(i + 1, frames.Count - 1)];
            double t = a == b ? 0 : (at - a.State.Tick) / (b.State.Tick - a.State.Tick);
            var from = a.People[viewer].Position;
            var to = b.People[viewer].Position;
            var pose = cart;
            pose.Position = Mix(a.Cart.Position, b.Cart.Position, t);
            pose.Yaw = Turn(a.Cart.Yaw, b.Cart.Yaw, t);
            // The motor walks us up to the handle before locking the trail.
            // If one approach step sufficed, attach as soon as the host
            // confirms it. Never snap to a moving handle or predict a grab.
            bool near = a.State.Tick == driveStart && a.Cart.Yaw == b.Cart.Yaw &&
                a.Cart.Position.DistanceTo(b.Cart.Position) < 1e-6 && from.DistanceTo(to) <= .13;
            var eye = (near || from.DistanceTo(a.Cart.Trail) < 1e-6) && to.DistanceTo(b.Cart.Trail) < 1e-6
                ? pose.Trail : Mix(from, to, t);
            if (!map.CanPass(a.Cart.Position, pose.Position, OfficeLayout.CartRadius) ||
                !map.CanPass(from, eye, OfficeLayout.PlayerRadius))
            {
                pose.Position = a.Cart.Position;
                pose.Yaw = a.Cart.Yaw;
                eye = from;
                t = 0;
            }
            // Preserve walking and looking immediately after release. Only
            // finish the already confirmed movement up to the release point.
            if (released != null)
            {
                var correction = eye - released.People[viewer].Position;
                eye = map.CanPass(driver.Position, driver.Position + correction, OfficeLayout.PlayerRadius)
                    ? driver.Position + correction : driver.Position;
            }
            // Smooth the automatic turn up to the first confirmed mouse turn.
            // From then on retain the latest aim relative to the cart. Both
            // paths keep all pending look deltas and the current pitch.
            double turn = pose.Yaw - cart.Yaw;
            if (firstLookTick == 0)
            {
                var reference = released ?? frames[frames.Count - 1];
                turn = Turn(a.People[viewer].Yaw, b.People[viewer].Yaw, t) - reference.People[viewer].Yaw;
            }
            else
            {
                if (a.State.Tick < firstLookTick)
                {
                    // Finish the pre-look motion at its usual display time.
                    // Only later steering and chair impulses remain to replay.
                    double target = b.State.Tick == firstLookTick ? alignedYaw : b.People[viewer].Yaw;
                    double heading = Turn(a.People[viewer].Yaw, target, t);
                    while (frames[i].State.Tick < firstLookTick) ++i;
                    turn = heading - alignedYaw + frames[i].Cart.Yaw - cart.Yaw;
                    t = 0;
                }
                // A chair turns only the cart. Remove the unplayed part of
                // its impulse from the steering applied to the camera.
                for (int j = i + 1; j < frames.Count; ++j)
                    turn += frames[j].Cart.Nudge * (j == i + 1 ? 1 - t : 1);
            }
            driver.Yaw = GroundMotion.Wrap(driver.Yaw + GroundMotion.Wrap(turn));
            driver.Position = eye;
            cart = pose;
        }

        internal void Advance(double seconds, int lastTick)
        {
            if (frames.Count == 0) return;
            var latest = frames[frames.Count - 1];
            if (latest.State.Finished) { Display = latest; return; }
            time = Math.Max(lastTick - 5, Math.Min(lastTick - 4, time + Math.Max(0, seconds) * 50));
            time = Math.Max(time, 0);
            while (frames.Count > 1 && frames[1].State.Tick <= time) frames.RemoveAt(0);
            var a = frames[0];
            var b = frames.Count > 1 ? frames[1] : a;
            double t = a == b ? 0 : Math.Max(0, Math.Min(1, (time - a.State.Tick) / (b.State.Tick - a.State.Tick)));
            var people = (PlayerBody[])latest.People.Clone();
            var riders = (PassengerBody[])latest.Riders.Clone();
            var cart = latest.Cart;
            var state = latest.State;
            var tower = latest.Effects.Tower;
            var map = tower == null ? OfficeLayout.Classic : tower.Map(people[viewer].Floor);
            string held;
            state.Holders.TryGetValue(viewer, out held);
            for (int i = 0; i < people.Length; ++i)
            {
                if (i == viewer || a.State.Tick < peopleCut[i] || people[i].RideTicks > 0) continue;
                var position = Mix(a.People[i].Position, b.People[i].Position, t);
                if (tower != null && !tower.Map(people[i].Floor).CanPass(a.People[i].Position, position,
                    OfficeLayout.PlayerRadius)) continue;
                people[i].Position = position;
                people[i].Yaw = Turn(a.People[i].Yaw, b.People[i].Yaw, t);
                people[i].Pitch = a.People[i].Pitch + (b.People[i].Pitch - a.People[i].Pitch) * t;
            }
            // Only project still unacknowledged movement into the local camera.
            // Never predict a successful grab, a score, the cart motor or an event.
            // Reuse only the last confirmed boosts and slow debuffs, advancing
            // their expiry by one host step per pending movement sample.
            int step = state.Tick;
            var speed = latest.Effects.Showdown == null ? default(StaffKit) : latest.Effects.Showdown.Kit(viewer);
            foreach (var input in pending)
            {
                if (held == Reach.Handle)
                {
                    people[viewer].Yaw = GroundMotion.Wrap(people[viewer].Yaw + input.YawDelta);
                    people[viewer].Pitch = Math.Max(-1.22, Math.Min(1.22, people[viewer].Pitch + input.PitchDelta));
                }
                else GroundMotion.Walk(ref people[viewer], input, held != null, map, speed.Stride(++step));
            }
            if (released != null && time >= released.State.Tick) released = null;
            if (held == Reach.Handle || released != null)
            {
                if (!cart.Riding && people[viewer].RideTicks == 0) Drive(ref cart, ref people[viewer], map);
            }
            else if (!cart.Riding && a.State.Tick >= cartCut &&
                Reach.Owner(state, Reach.Handle) == Reach.Owner(a.State, Reach.Handle))
            {
                var position = Mix(a.Cart.Position, b.Cart.Position, t);
                if (tower == null || tower.Map(cart.Floor).CanPass(a.Cart.Position, position, OfficeLayout.CartRadius))
                {
                    cart.Position = position;
                    cart.Yaw = Turn(a.Cart.Yaw, b.Cart.Yaw, t);
                }
            }
            for (int i = 0; i < riders.Length; ++i)
            {
                string id = riders[i].Id;
                if (id == null) continue;
                int seat = state.Seats.IndexOf(id);
                if (seat >= 0)
                {
                    if (tower != null && riders[i].Position.DistanceTo(latest.Cart.Seat(seat)) > .001) continue;
                    riders[i].Position = cart.Seat(seat);
                    if (held == Reach.Handle) riders[i].Yaw = cart.Yaw;
                }
                else if (id == held)
                {
                    var position = riders[i].Position + (people[viewer].Position - latest.People[viewer].Position);
                    if (tower == null || map.CanPass(riders[i].Position, position, OfficeLayout.PassengerRadius))
                        riders[i].Position = position;
                }
                else if (a.State.Tick >= ridersCut[i] && Reach.Owner(state, id) == Reach.Owner(a.State, id) &&
                    !a.State.Seats.Contains(id))
                {
                    var position = Mix(a.Riders[i].Position, b.Riders[i].Position, t);
                    if (tower != null && !tower.Map(riders[i].Floor).CanPass(a.Riders[i].Position, position,
                        OfficeLayout.PassengerRadius)) continue;
                    riders[i].Position = position;
                    riders[i].Yaw = Turn(a.Riders[i].Yaw, b.Riders[i].Yaw, t);
                }
            }
            Display = new RoomFrame(state, latest.Effects, cart, people, riders, latest.Acknowledged,
                latest.TapMask, latest.VoluntaryMask);
        }
    }
}
