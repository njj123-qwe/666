using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Path queries are only needed behind a corner. Reuse an existing corner
    // path as the target moves. A visible target always gets a direct sweep.
    internal sealed class Pursuit
    {
        private WalkHome path;
        private PlanPoint destination;
        private int refresh;

        internal PlanPoint Move(FloorMap map, PlanPoint from, PlanPoint target, double speed, int tick)
        {
            const double radius = OfficeLayout.PassengerRadius;
            var next = target;
            if (map.CanPass(from, target, radius)) path = null;
            else
            {
                if (!map.CanStand(target, radius))
                {
                    var nudge = new PlanPoint(0,0);
                    for (int i = 0; i < 8; ++i)
                    {
                        nudge = PlanPoint.Forward(i * Math.PI / 4) * .12;
                        if (map.CanStand(target + nudge, radius)) { target += nudge; break; }
                    }
                }
                if (path == null || tick >= refresh && destination.DistanceTo(target) > .72)
                {
                    refresh = tick + 35;
                    destination = target;
                    path = new WalkHome(from, target, map);
                }
                if (!path.Next(from, out next)) return from;
                if (!map.CanPass(from, next, radius)) { path = null; return from; }
            }
            return GroundMotion.Slide(from, GroundMotion.Limit(next - from,
                speed * GroundMotion.Step), radius, map);
        }
    }

    internal sealed partial class ShowdownPlay
    {
        private readonly int[] podiumTicks;
        private bool Call(int floor, int slot, bool all)
        {
            int closest = -1;
            double distance = double.MaxValue;
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!Free(i, floor)) continue;
                if (all)
                {
                    wingCalls[i] = now + 280;
                    callBy[i] = -1;
                }
                double d = people[slot].Position.DistanceTo(riders[i].Position);
                if (d >= distance) continue;
                distance = d;
                closest = i;
            }
            if (closest < 0) return false;
            if (!all) { wingCalls[closest] = now + 390; callBy[closest] = slot; }
            return true;
        }

        // This runs inside the existing passenger step, so a phone, a grab,
        // a seat or a stamp always wins over a summon. No extra stamp sensor.
        internal bool Guide(int i, ref PassengerBody rider)
        {
            if (TrackPassenger(i, ref rider)) return true;
            if (wingCalls[i] <= now) return FollowDetour(i, ref rider);
            rider.Detour = Detour.None;
            rider.DetourUntil = 0;
            int by = callBy[i];
            if (!Free(i, rider.Floor) || by >= 0 && !On(by, rider.Floor))
            {
                wingCalls[i] = 0;
                return false;
            }
            var goal = by < 0 ? new PlanPoint(12, 5.12) : people[by].Position;
            var map = layout.For(rider.Floor);
            if (rider.Position.DistanceTo(goal) <= (by < 0 ? .25 : 1.12) && map.Visible(rider.Position, goal))
            {
                wingCalls[i] = 0;
                rider.Velocity = new PlanPoint();
                return true;
            }
            var old = rider.Position;
            var next = way[8 + i].Move(map, old, goal, by < 0 ? 3.65 : 5.1, now);
            rider.Position = next;
            rider.Velocity = (next - old) * Round.TicksPerSecond;
            if (rider.Velocity.Length > 0) rider.Yaw = Math.Atan2(next.X - old.X, old.Y - next.Y);
            return true;
        }

        internal bool Called(int index) { return wingCalls[index] > now || riders[index].RailAt > 0 || riders[index].DetourUntil > now; }

        private void Feature(int floor, int slot, ref DepartmentState room, Bulletin notice)
        {
            room.FeatureAt = now;
            for (int i = 0; i < kits.Length; ++i)
                if (On(i, floor)) Tell(i, notice);
            int deptIndex = StampBook.Department(room.Number);
            if (slot >= 0 && deptIndex >= 0) Gain(slot, 11 + deptIndex);
        }

        private static void Doze(ref Manager foe, int until)
        {
            if (!foe.Alive) return;
            foe.Stunned = until;
            foe.Walking = false;
            foe.Attack = Strike.Waiting;
            foe.Ready = until + 15;
        }

        private static readonly PlanPoint[] OutletOffsets = {
            new PlanPoint(0, 0),
            new PlanPoint(-.72, 0),
            new PlanPoint(.72, 0),
            new PlanPoint(0, .78),
            new PlanPoint(0, -.78),
            new PlanPoint(-.72, .78),
            new PlanPoint(.72, .78),
            new PlanPoint(0, 1.35),
            new PlanPoint(-1.35, 0),
            new PlanPoint(1.35, 0),
            new PlanPoint(-1.35, .78),
            new PlanPoint(1.35, .78)
        };

        private PlanPoint CourierOutlet(FloorMap map, int floor, int riderIndex, CartBody cart)
        {
            var origin = new PlanPoint(12, 6.18);
            double riderGap = 2 * OfficeLayout.PassengerRadius + .04;
            double playerGap = OfficeLayout.PassengerRadius + OfficeLayout.PlayerRadius + .04;
            double cartGap = OfficeLayout.PassengerRadius + OfficeLayout.CartRadius + .04;
            for (int n = 0; n < OutletOffsets.Length; ++n)
            {
                var spot = origin + OutletOffsets[n];
                if (!map.CanStand(spot, OfficeLayout.PassengerRadius)) continue;
                bool occupied = cart.Floor == floor && !cart.Riding &&
                    cart.Position.DistanceTo(spot) < cartGap;
                for (int k = 0; !occupied && k < riders.Length; ++k)
                    occupied = k != riderIndex && riders[k].Active && riders[k].Floor == floor &&
                        riders[k].Position.DistanceTo(spot) < riderGap;
                for (int k = 0; !occupied && k < people.Length; ++k)
                    occupied = On(k, floor) && people[k].Position.DistanceTo(spot) < playerGap;
                if (!occupied) return spot;
            }
            return origin;
        }

        private void Department(int floor, ref DepartmentState room, CartBody cart)
        {
            var map = layout.For(floor);
            var point = map.Annex.Feature(now);
            int kind = room.Number;
            if (kind == 16)
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (!On(i, floor)) { podiumTicks[i] = 0; continue; }
                    if (people[i].Position.DistanceTo(point) > 1.22 || people[i].Velocity.Length > .3)
                        podiumTicks[i] = 0;
                    else ++podiumTicks[i];
                }
            if (room.Ready(now))
            {
                for (int i = 0; i < people.Length; ++i)
                {
                    if (!On(i, floor) || people[i].Position.DistanceTo(point) > 1.22 ||
                        !map.Visible(people[i].Position, point)) continue;
                    if (kind == 3)
                    {
                        for (int j = 0; j < people.Length; ++j)
                            if (On(j, floor) && people[i].Position.DistanceTo(people[j].Position) < 5)
                                kits[j].RushUntil = Math.Max(kits[j].RushUntil, now + 260);
                        Feature(floor, i, ref room, Bulletin.Banquet);
                    }
                    else if (kind == 12)
                    {
                        Doze(ref room.Boss, now + 310);
                        Doze(ref room.Snitch, now + 310);
                        Doze(ref room.Left.Body, now + 310);
                        Doze(ref room.Right.Body, now + 310);
                        Feature(floor, i, ref room, Bulletin.Nap);
                    }
                    else if (kind == 16 && podiumTicks[i] >= 15 && Call(floor, i, true))
                        Feature(floor, i, ref room, Bulletin.Dismiss);
                    else if (kind == 38) Feature(floor, i, ref room, Bulletin.Gust);
                    if (!room.Ready(now)) break;
                }
            }

            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active || r.Floor != floor || state.Returns.ContainsKey(r.Id)) continue;
                if (kind == 23 && room.Ready(now) && r.Position.DistanceTo(point) <= 1.88)
                {
                    int credit = Reach.Owner(state, r.Id);
                    if (credit < 0 && r.Rolling) credit = r.SlideSlot;
                    if (credit < 0 && state.Seats.Contains(r.Id)) credit = Reach.Owner(state, Reach.Handle);
                    if (credit >= 0 && On(credit, floor))
                    {
                        Feature(floor, credit, ref room, Bulletin.Live);
                        for (int j = 0; j < people.Length; ++j)
                            if (On(j, floor)) kits[j].GuardUntil = Math.Max(now + 285, kits[j].GuardUntil);
                    }
                }
                if (!Free(i, floor)) { wingCalls[i] = 0; continue; }
                if (wingCalls[i] > now && r.OnChair)
                {
                    ChairSlide.Clear(ref riders[i]);
                    continue;
                }
                if (!r.OnChair || r.RailAt > 0) continue;
                if (kind == 8 && room.Ready(now) && r.Rolling && r.Position.DistanceTo(point) < 1.38)
                {
                    // A marked inlet and a marked outlet, both on this floor.
                    // It is still a free chair. Catch or brake it before it stamps.
                    Feature(floor, r.SlideSlot, ref room, Bulletin.Return);
                    riders[i].Position = CourierOutlet(map, floor, i, cart);
                    riders[i].Yaw = 0;
                    riders[i].Velocity = new PlanPoint(0, -6.55);
                    continue;
                }
                if (room.Wind(now) && Math.Abs(r.Position.X - 12) < 1.36 &&
                    r.Position.Y > 5 && r.Position.Y < 19.8 && lastGust[i] != r.SlideTick)
                {
                    riders[i].Velocity = new PlanPoint(0, -11.9);
                    lastGust[i] = r.SlideTick;
                }
                if (lastMat[i] == r.SlideTick) continue;
                for (int j = 0; j < strips.Length; ++j)
                {
                    var mat = strips[j];
                    if (mat.Until <= now || mat.Floor != floor || !mat.Contains(r.Position)) continue;
                    riders[i].Velocity = PlanPoint.Forward(mat.Yaw) * 11.6;
                    lastMat[i] = r.SlideTick;
                    break;
                }
            }
        }
    }
}
