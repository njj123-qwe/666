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
            if (slice != null) return slice.GuideCoworker(i, ref rider, state);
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
            var next = way[rooms.Length * 2 + i].Move(map, old, goal, by < 0 ? 3.65 : 5.1, now);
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

        private PlanPoint PlayerOutlet(FloorMap map, int floor, int playerSlot, CartBody cart)
        {
            var origin = new PlanPoint(12, 6.5);
            double playerGap = 2 * OfficeLayout.PlayerRadius + .06;
            double cartGap = OfficeLayout.PlayerRadius + OfficeLayout.CartRadius + .06;
            for (int n = 0; n < OutletOffsets.Length; ++n)
            {
                var spot = origin + OutletOffsets[n];
                if (!map.CanStand(spot, OfficeLayout.PlayerRadius)) continue;
                bool occupied = cart.Floor == floor && !cart.Riding &&
                    cart.Position.DistanceTo(spot) < cartGap;
                for (int k = 0; !occupied && k < people.Length; ++k)
                    occupied = k != playerSlot && On(k, floor) && people[k].Position.DistanceTo(spot) < playerGap;
                if (!occupied) return spot;
            }
            return map.CanStand(origin, OfficeLayout.PlayerRadius) ? origin : map.BlueArrival;
        }

        private void KnockbackRivals(int floor, PlanPoint center, double radius, double pushDist, int stunTicks, bool southOnly)
        {
            var map = layout.For(floor);
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = rooms[floor].Actor(j);
                if (!a.Alive || Signing(floor, j)) continue;
                var diff = a.Position - center;
                double d = diff.Length;
                if (!southOnly && d > radius) continue;
                var dir = southOnly ? new PlanPoint(0, 1) : (d > .01 ? diff * (1 / d) : new PlanPoint(0, 1));
                Pull(floor, j, dir * pushDist, pushDist);
                bool abyss = TryAbyssKnockout(floor, j, 0, dir * pushDist, map);
                if (!abyss && southOnly && j == 1 && rooms[floor].Number == 50 &&
                    rooms[floor].BossArchetype == BossKind.CeoMech)
                {
                    // 50F Rotor Wind blasts Chairman Mech & shatters its Phase 2/3 996 Shield!
                    HitActor(floor, j, 0, 2, false, 1);
                    AwardFloorCoins(floor, -1, 40, 45);
                }
                a = rooms[floor].Actor(j);
                int finalStun = (southOnly && j == 1 && rooms[floor].BossArchetype == BossKind.CeoMech)
                    ? Math.Max(stunTicks, 85) : stunTicks;
                if (finalStun > 0 && !(j == 1 && a.Attack == Strike.Seal))
                {
                    CancelSpecial(floor, j);
                    Doze(ref a, Math.Max(a.Stunned, now + finalStun));
                    SetActor(floor, j, a);
                }
            }
            if (directorFloor == floor && director.Alive)
            {
                var diff = director.Position - center;
                double d = diff.Length;
                if (southOnly || d <= radius)
                {
                    var dir = southOnly ? new PlanPoint(0, 1) : (d > .01 ? diff * (1 / d) : new PlanPoint(0, 1));
                    director.Position = GroundMotion.Slide(director.Position, GroundMotion.Limit(dir * pushDist, pushDist),
                        OfficeLayout.PassengerRadius, map);
                    TryDirectorAbyssHit(floor, 0, dir * pushDist, map);
                    if (stunTicks > 0 && director.Attack != Strike.Audit)
                        Doze(ref director, Math.Max(director.Stunned, now + Math.Min(stunTicks, 45)));
                }
            }
        }

        public static PlanPoint ForkliftPosition(int tick, bool turbo)
        {
            double speed = turbo ? 0.044 : 0.022;
            double x = 12.0 + 15.0 * Math.Sin(tick * speed);
            return new PlanPoint(x, 13.8);
        }

        public static double ForkliftYaw(int tick, bool turbo)
        {
            double speed = turbo ? 0.044 : 0.022;
            return Math.Cos(tick * speed) >= 0 ? Math.PI * 0.5 : -Math.PI * 0.5;
        }

        private void StepWarehouse(int floor, ref DepartmentState room)
        {
            if (room.Number != 2) return;
            var map = layout.For(floor);
            bool turbo = room.FeatureAt > 0 && now - room.FeatureAt < 180;
            var fork = ForkliftPosition(now, turbo);
            double fyaw = ForkliftYaw(now, turbo);
            var fdir = PlanPoint.Forward(fyaw);

            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = room.Actor(j);
                if (!a.Alive || Signing(floor, j) || a.Position.DistanceTo(fork) > 1.75) continue;
                var push = (fdir + new PlanPoint(0, a.Position.Y < fork.Y ? -0.6 : 0.6)) * 2.8;
                Pull(floor, j, push, 2.8);
                bool abyss = TryAbyssKnockout(floor, j, 0, push, map);
                bool bossWeakPoint = turbo && j == 1 && room.BossArchetype == BossKind.SecurityChief;
                if (turbo && !abyss)
                {
                    HitActor(floor, j, 0, bossWeakPoint ? 5 : j == 1 ? 3 : 4, false, 1);
                    RecordHighlight(HighlightKind.ForkliftKo, 1);
                    if (bossWeakPoint)
                    {
                        AwardFloorCoins(floor, -1, 60, 55);
                        Gag(floor, -1, j, Mishap.Explosion, a.Position);
                    }
                }
                a = room.Actor(j);
                if (a.Alive && !(j == 1 && a.Attack == Strike.Seal))
                {
                    CancelSpecial(floor, j);
                    Doze(ref a, Math.Max(a.Stunned, now + (bossWeakPoint ? 140 : turbo ? 110 : 75)));
                    SetActor(floor, j, a);
                }
            }
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor) || kits[i].Tumbling(now)) continue;
                if (people[i].Position.DistanceTo(fork) > 1.45) continue;
                var away = new PlanPoint(0, people[i].Position.Y < fork.Y ? -1 : 1) + fdir * 0.5;
                ApplyPlayerImpulse(i, away * (turbo ? 7.2 : 5.2), 18);
            }

            double westSpeed = 4.5 * GroundMotion.Step;
            double eastSpeed = 4.2 * GroundMotion.Step;
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!Free(i, floor)) continue;
                var p = riders[i].Position;
                if (p.Y >= 5.5 && p.Y <= 24.5)
                {
                    if (p.X >= -10.0 && p.X <= -5.2)
                        riders[i].Position = GroundMotion.Slide(p, new PlanPoint(0, -westSpeed), OfficeLayout.PassengerRadius, map);
                    else if (p.X >= 29.2 && p.X <= 34.0)
                        riders[i].Position = GroundMotion.Slide(p, new PlanPoint(0, eastSpeed), OfficeLayout.PassengerRadius, map);
                }
            }
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor)) continue;
                var p = people[i].Position;
                if (p.Y >= 5.5 && p.Y <= 24.5)
                {
                    if (p.X >= -10.0 && p.X <= -5.2)
                        people[i].Position = GroundMotion.Slide(p, new PlanPoint(0, -westSpeed * 0.72), OfficeLayout.PlayerRadius, map);
                    else if (p.X >= 29.2 && p.X <= 34.0)
                        people[i].Position = GroundMotion.Slide(p, new PlanPoint(0, eastSpeed * 0.72), OfficeLayout.PlayerRadius, map);
                }
            }
        }

        private void Department(int floor, ref DepartmentState room, CartBody cart)
        {
            var map = layout.For(floor);
            var point = map.Annex.Feature(now);
            int kind = room.Number;
            StepWarehouse(floor, ref room);
            if (kind == 16)
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (!On(i, floor)) { podiumTicks[i] = 0; continue; }
                    if (people[i].Position.DistanceTo(point) > 1.22 || people[i].Velocity.Length > .3)
                        podiumTicks[i] = 0;
                    else ++podiumTicks[i];
                }
            if (kind == 28)
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (!On(i, floor) || state.Holders.ContainsKey(i) ||
                        people[i].Position.DistanceTo(map.Annex.Chute) > 1.45 ||
                        !map.Visible(people[i].Position, map.Annex.Chute) ||
                        people[i].Velocity.Length > .35)
                        chuteTicks[i] = 0;
                    else ++chuteTicks[i];
                }
            if (room.Ready(now))
            {
                if (kind == 1)
                {
                    int triggerSlot = -1;
                    int driver = Reach.Owner(state, Reach.Handle, active);
                    if (cart.Floor == floor && !cart.Riding && ValidPlayer(driver) && On(driver, floor) &&
                        cart.Position.DistanceTo(point) <= 1.65 && map.Visible(cart.Position, point))
                        triggerSlot = driver;
                    for (int i = 0; triggerSlot < 0 && i < people.Length; ++i)
                        if (On(i, floor) && people[i].Position.DistanceTo(point) <= 1.45 &&
                            map.Visible(people[i].Position, point))
                            triggerSlot = i;
                    if (triggerSlot >= 0)
                    {
                        kits[triggerSlot].RushUntil = Math.Max(kits[triggerSlot].RushUntil, now + 260);
                        kits[triggerSlot].BoostUntil = Math.Max(kits[triggerSlot].BoostUntil, now + 260);
                        kits[triggerSlot].Mods |= ComboMod.JetCart;
                        kits[triggerSlot].JetUntil = Math.Max(kits[triggerSlot].JetUntil, now + ShowdownTuning.JetCartDurationTicks);
                        AwardCoins(triggerSlot, 25, 25);
                        KnockbackRivals(floor, point, 3.2, 2.2, 55, false);
                        Feature(floor, triggerSlot, ref room, Bulletin.DriftPad);
                    }
                }
                else
                {
                    for (int i = 0; i < people.Length; ++i)
                    {
                        if (!On(i, floor) || people[i].Position.DistanceTo(point) > 1.22 ||
                            !map.Visible(people[i].Position, point)) continue;
                        if (kind == 2)
                        {
                            AwardCoins(i, 35, 35);
                            Feature(floor, i, ref room, Bulletin.ForkliftRam);
                        }
                        else if (kind == 3)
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
                            if (directorFloor == floor && director.Alive) Doze(ref director, now + 310);
                            Feature(floor, i, ref room, Bulletin.Nap);
                        }
                        else if (kind == 16 && podiumTicks[i] >= 15 && Call(floor, i, true))
                            Feature(floor, i, ref room, Bulletin.Dismiss);
                        else if (kind == 38) Feature(floor, i, ref room, Bulletin.Gust);
                        else if (kind == 50)
                        {
                            Feature(floor, i, ref room, Bulletin.RotorWind);
                            KnockbackRivals(floor, point, 30.0, 3.2, 65, true);
                        }
                        if (!room.Ready(now)) break;
                    }
                }
            }

            if (kind == 50 && room.Wind(now))
            {
                for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
                {
                    var a = room.Actor(j);
                    if (!a.Alive || Signing(floor, j)) continue;
                    if (Math.Abs(a.Position.X - 12) < 2.8 && a.Position.Y > 5 && a.Position.Y < 25)
                    {
                        a.Position = GroundMotion.Slide(a.Position, new PlanPoint(0, .06), OfficeLayout.PassengerRadius, map);
                        if (j == 0) room.Snitch = a;
                        else if (j == 1) room.Boss = a;
                        else if (j == 2) room.Left.Body = a;
                        else room.Right.Body = a;
                    }
                }
                if (directorFloor == floor && director.Alive &&
                    Math.Abs(director.Position.X - 12) < 2.8 && director.Position.Y > 5 && director.Position.Y < 25)
                    director.Position = GroundMotion.Slide(director.Position, new PlanPoint(0, .06),
                        OfficeLayout.PassengerRadius, map);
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
                if (kind == 28 && room.Ready(now) && r.Rolling &&
                    r.Position.DistanceTo(map.Annex.Chute) <= 1.9 && map.Visible(r.Position, map.Annex.Chute))
                {
                    int nextFloor = (floor + 1) % layout.FloorCount;
                    if (rooms[nextFloor].Number == 0) Open(nextFloor);
                    extraVisitedMask |= 1 << nextFloor;
                    var nextMap = layout.For(nextFloor);
                    riders[i].Floor = nextFloor;
                    riders[i].Position = CourierOutlet(nextMap, nextFloor, i, cart);
                    riders[i].Yaw = 0;
                    riders[i].Velocity = new PlanPoint(0, -6.55);
                    lastBash[i] = lastMat[i] = lastGust[i] = wingCalls[i] = 0;
                    chuteMovedRiders.Add(i);
                    room.ChuteAt = now;
                    Feature(floor, r.SlideSlot, ref room, Bulletin.ChuteSend);
                    Gag(floor, -1, -1, Mishap.Chute, map.Annex.Chute);
                    AwardFloorCoins(floor, r.SlideSlot, ShowdownTuning.CoinChuteDrop, 45);
                    RecordHighlight(HighlightKind.ChuteDrop, 1);
                    continue;
                }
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
                if (room.Wind(now) && lastGust[i] != r.SlideTick)
                {
                    if (kind == 50 && Math.Abs(r.Position.X - 12) < 2.6 && r.Position.Y > 4.5 && r.Position.Y < 26.5)
                    {
                        riders[i].Velocity = new PlanPoint(r.Velocity.X * .35, -12.6);
                        lastGust[i] = r.SlideTick;
                    }
                    else if (kind == 38 && Math.Abs(r.Position.X - 12) < 1.36 && r.Position.Y > 5 && r.Position.Y < 19.8)
                    {
                        riders[i].Velocity = new PlanPoint(0, -11.9);
                        lastGust[i] = r.SlideTick;
                    }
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

            if (kind == 28 && room.Ready(now))
            {
                for (int i = 0; i < people.Length; ++i)
                {
                    if (!On(i, floor) || state.Holders.ContainsKey(i)) continue;
                    if (people[i].Position.DistanceTo(map.Annex.Chute) > 1.45 ||
                        !map.Visible(people[i].Position, map.Annex.Chute)) continue;
                    if (!((useEdge[i] && people[i].Focus.UseTarget == null) || chuteTicks[i] >= 20)) continue;
                    int nextFloor = (floor + 1) % layout.FloorCount;
                    if (rooms[nextFloor].Number == 0) Open(nextFloor);
                    extraVisitedMask |= 1 << nextFloor;
                    var nextMap = layout.For(nextFloor);
                    var p = people[i];
                    p.Floor = nextFloor;
                    p.Position = PlayerOutlet(nextMap, nextFloor, i, cart);
                    p.Velocity = new PlanPoint();
                    p.Yaw = 0;
                    people[i] = p;
                    kits[i].BoostUntil = Math.Max(kits[i].BoostUntil, now + ShowdownTuning.CrossFloorHelpTicks);
                    room.ChuteAt = now;
                    room.FeatureAt = now;
                    Tell(i, Bulletin.ChuteDrop);
                    chuteTicks[i] = 0;
                    break;
                }
            }
        }
    }
}
