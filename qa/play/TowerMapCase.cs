using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TowerMapCase
    {
        private static readonly double TurnRadius = CartBody.TrailOffset + OfficeLayout.PlayerRadius;
        private static readonly PlanPoint Lobby = P(12, 5);
        private static readonly int[] Numbers = { 1, 3, 8, 12, 16, 23, 28, 38, 50 };

        public static void Run()
        {
            ClassicFloorStillUsesItsOwnWalls();
            BadMapsMustFail();
            StationRoutesUseTheShortcuts();
            int mapsChecked = 0, failedPaths = 0, blockedStarts = 0;
            double farthest = 0, toBlue = 0, firstWalk = 0;
            foreach (int number in Numbers)
            {
                ShortcutsMoveRealPartitions(number);
                for (int layout = 0; layout <= 1; ++layout)
                {
                    double longest = 0;
                    for (int main = 0; main <= 1; ++main)
                    foreach (ToyKind second in Enum.GetValues(typeof(ToyKind)))
                    for (int variant = 0; variant <= 1; ++variant)
                    {
                        if (second == TowerFloor.MainFor(number)) continue;
                        var spec = new TowerFloor(number, layout, main, second, variant);
                        var map = Build(spec);
                        string name = number + "F/" + layout + " " + main + " " + second + variant;
                        RoomAndEntrances(map, name);
                        toBlue = Math.Max(toBlue, Lobby.DistanceTo(P(16.8, 5)) + map.BlueArrival.DistanceTo(P(16.8, 5)));
                        RelayHasRoomToTurn(map, spec, name);
                        foreach (var station in map.Stations)
                        {
                            if (!SafeStart(map, station)) ++blockedStarts;
                            Check.Eq(0, blockedStarts, name + " blocked station " + station);
                        }
                        var goals = new List<PlanPoint>(map.Stations) {
                            P(-6, 2), P(30, 2), P(-6, 26), P(30, 26), OfficeLayout.PlayerStart,
                            map.Annex.HiddenDoor, map.Annex.Locker, map.Annex.Tool, map.Annex.Armory,
                            OfficeLayout.CartStart, map.BlueArrival };
                        if (number == 28) goals.Add(map.Annex.Chute);
                        foreach (double radius in new[] { OfficeLayout.PlayerRadius, OfficeLayout.PassengerRadius,
                                                          OfficeLayout.CartRadius, TurnRadius })
                        {
                            // A cart pointing north can pull straight into the narrower green door.
                            // Outside that final approach require room for a full turn with the driver.
                            var routes = new Routes(map, radius);
                            foreach (var goal in goals)
                            {
                                double distance = routes.MetresTo(goal);
                                if (double.IsInfinity(distance)) ++failedPaths;
                                Check.Eq(0, failedPaths, name + " radius " + radius + " to " + goal);
                                if (radius == OfficeLayout.PlayerRadius && goal.Equals(OfficeLayout.PlayerStart))
                                    firstWalk = Math.Max(firstWalk, distance + toBlue);
                                if (radius == OfficeLayout.PassengerRadius && map.Stations.Contains(goal))
                                    longest = Math.Max(longest, distance + Lobby.DistanceTo(OfficeLayout.LiftCenter));
                            }
                        }
                        ++mapsChecked;
                    }
                    Console.WriteLine("{0:D2}F {1} dry walks to green <= {2:F2} m", number,
                        layout == 0 ? "A" : "B", longest);
                    farthest = Math.Max(farthest, longest);
                }
            }
            // Skip the first floor. Each trip goes blue -> station -> green -> blue.
            // Count the last return to blue too, even though it is optional.
            double walking = firstWalk + 3 * (farthest + 2 * toBlue);
            double estimate = walking / 4.5 + 3 * (farthest / 2.6 + 1 + .7);
            Console.WriteLine("mapsChecked={0} failedPaths={1} blockedStarts={2} travel+stops={3:F1}s",
                mapsChecked, failedPaths, blockedStarts, estimate);
            Check.Eq(true, mapsChecked == 144 && failedPaths == 0 && blockedStarts == 0);
            Check.Eq(true, estimate < 140, "leave forty seconds for pickup, aiming and mistakes");
        }

        private static PlanPoint P(double x, double y) { return new PlanPoint(x, y); }

        private static FloorMap Build(TowerFloor spec)
        {
            var floors = new List<TowerFloor> { spec };
            foreach (int number in Numbers)
                if (number != spec.Number && floors.Count < 4)
                    floors.Add(new TowerFloor(number, 0, 0, TowerFloor.MainFor(number) == ToyKind.Fan ?
                        ToyKind.Belt : ToyKind.Fan, 0));
            var places = new[] { new TowerPlace(0, 0), new TowerPlace(1, 1), new TowerPlace(2, 4),
                new TowerPlace(3, 3), new TowerPlace(3, 5), new TowerPlace(0, 6), new TowerPlace(1, 2) };
            var tower = TowerLayout.Build(new TowerPlan(floors.ToArray(), places));
            for (int i = 0; i < places.Length; ++i)
            {
                var place = places[i];
                var map = tower.For(place.Floor);
                Check.Eq(floors[place.Floor].Number, map.Number);
                Check.Eq(floors[place.Floor].Layout, map.Layout);
                Check.Eq(map.Stations[place.Station], tower.Home(i), "phone must return to the correct floor and desk");
            }
            return tower.For(0);
        }

        private static void CannotReplace<T>(ReadOnlyCollection<T> items)
        {
            var before = items[0];
            var exposed = ((ICollection)items).SyncRoot as IList<T>;
            // An array advertises IList<T>.IsReadOnly yet accepts index assignment.
            if (exposed != null)
            {
                try { exposed[0] = default(T); }
                catch (NotSupportedException) { }
            }
            Check.Eq(before, items[0], "SyncRoot must not rewrite " + typeof(T).Name);
        }

        private static void ClassicFloorStillUsesItsOwnWalls()
        {
            var old = OfficeLayout.Classic;
            CannotReplace(old.Blocks);
            CannotReplace(old.Stations);
            Check.Eq(false, old.CanStand(P(-6, 26), OfficeLayout.CartRadius));
            Check.Eq(false, old.Visible(P(8, 4), P(8, 8)));
            Check.Eq(true, old.CanPass(P(12, 14), P(12, 1.52), OfficeLayout.CartRadius));
            Check.Eq(0, old.Toys.Count);
            for (int i = 0; i < 7; ++i) Check.Eq(OfficeLayout.PassengerStart(i), old.Stations[i]);
        }

        private static bool SafeStart(FloorMap map, PlanPoint p)
        {
            if (!map.CanStand(p, TurnRadius)) return false;
            foreach (var area in new[] { map.Delivery, map.BlueLift, map.Wax, map.Toys[0].Area, map.Toys[1].Area })
                if (area.IntersectsSweep(p, p, OfficeLayout.CartRadius)) return false;
            return !Track().IntersectsSweep(p, p, OfficeLayout.CartRadius);
        }

        private static void RoomAndEntrances(FloorMap map, string name)
        {
            Check.Eq(48.0, map.Width);
            Check.Eq(36.0, map.Depth);
            Check.Eq(-12.0, map.MinX);
            Check.Eq(0.0, map.MinY);
            Check.Eq(7, map.Stations.Count);
            Check.Eq(P(10, 12), map.Stations[0]);
            Check.Eq(2, map.Toys.Count);
            Check.Eq(false, Overlap(map.Delivery, map.BlueLift));
            Check.Eq(true, map.Delivery.Contains(OfficeLayout.LiftCenter));
            Check.Eq(true, map.BlueLift.Contains(map.BlueArrival));
            Check.Eq(true, map.BlueLift.Center.DistanceTo(P(16.8, 1.6)) < 1e-8);
            Check.Eq(true, map.CanPass(map.BlueArrival, P(16.8, 5), TurnRadius));
            Check.Eq(true, map.CanPass(P(16.8, 5), Lobby, TurnRadius));
            Check.Eq(true, map.CanPass(P(12, 14.5), OfficeLayout.LiftCenter, OfficeLayout.CartRadius));
            Check.Eq(true, map.CanPass(P(4, 26), P(20, 26), OfficeLayout.CartRadius));
            Check.Eq(true, map.CanPass(P(2.36, 8), P(20, 8), OfficeLayout.PassengerRadius));
            Check.Eq(TrainCourse.Sample(0, 0), map.TrainStart);
            Check.Eq(TrainCourse.Sample(Incident.TrainTicks, 0), map.TrainEnd);
            Check.Eq(true, map.Wax.Contains(WaxLane.Center));
            Check.Eq(true, map.Blocks.Contains(map.Landmark));
            Check.Eq(true, map.Signs.Count >= 3);
            CannotReplace(map.Blocks);
            CannotReplace(map.Stations);
            CannotReplace(map.Toys);
            CannotReplace(map.Signs);
            foreach (var sign in map.Signs)
                Check.Eq(true, sign.X > map.MinX && sign.X < map.MaxX && sign.Y > 0 && sign.Y < map.MaxY);
            var hero = map.Landmark;
            Check.Eq(true, map.Visible(OfficeLayout.PlayerStart, P(hero.MaxX + .1, hero.Center.Y)));
            Check.Eq(true, map.Visible(map.BlueArrival, P(hero.MaxX + .1, hero.MinY - .1)));
            foreach (var start in new[] { P(12, 14), P(11.25, 14), P(12.75, 14), P(12, 14.75) })
            {
                Check.Eq(true, map.CanStand(start, OfficeLayout.PlayerRadius));
                foreach (var point in new[] { map.Stations[0], OfficeLayout.LiftCenter })
                {
                    var offset = point - start;
                    double angle = Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI;
                    Check.Eq(true, Math.Abs(angle + 28) < 37.5 && map.Visible(start, point), "75 degree opening");
                }
            }
            Check.Eq(true, map.CanStand(P(13.8, 14.96), OfficeLayout.PlayerRadius), "cart handle berth");
            foreach (var block in map.Blocks)
            {
                Check.Eq(false, map.CanStand(block.Center, .01), name + " inside solid " + block.Center);
                Check.Eq(false, Overlap(block, map.Wax), name + " wax hidden by furniture");
                foreach (var toy in map.Toys) Check.Eq(false, Overlap(block, toy.Area), name + " buried toy");
            }
            for (int i = 0; i < map.Stations.Count; ++i)
            {
                var p = map.Stations[i];
                Check.Eq(true, p.DistanceTo(OfficeLayout.CartStart) > 1.64);
                Check.Eq(true, p.DistanceTo(OfficeLayout.PlayerStart) > 1.64);
                for (int j = 0; j < i; ++j) Check.Eq(true, p.DistanceTo(map.Stations[j]) > 1.64);
            }
            Check.Eq(false, map.Visible(P(10, 2), P(12, 2)), "cannot reach through lift jamb");
            Check.Eq(false, map.CanStand(P(double.NaN, 8), .3));
            Check.Eq(false, map.CanPass(Lobby, Lobby, double.NaN));
            Check.Eq(false, map.CanStand(P(map.MinX + .2, 8), .3));
            Check.Eq(false, map.CanStand(P(map.MaxX - .2, 8), .3));
        }

        private static bool Overlap(FloorBlock a, FloorBlock b)
        {
            return a.MinX < b.MaxX && b.MinX < a.MaxX && a.MinY < b.MaxY && b.MinY < a.MaxY;
        }

        private static void RelayHasRoomToTurn(FloorMap map, TowerFloor spec, string name)
        {
            var a = map.Toys[0];
            var b = map.Toys[1];
            Check.Eq(spec.MainKind, a.Kind);
            Check.Eq(spec.SecondKind, b.Kind);
            Check.Eq(true, a.Kind != b.Kind);
            Check.Eq(spec.MainVariant, a.Variant);
            Check.Eq(spec.SecondVariant, b.Variant);
            Check.Eq(false, Overlap(a.Area, b.Area));
            foreach (var pad in map.Toys)
            {
                Check.Eq(true, Math.Abs(1 - pad.Direction.Length) < 1e-8);
                Check.Eq(true, pad.Contains(pad.Center));
                foreach (var keepClear in new[] { map.Delivery, map.BlueLift, map.Wax, Track() })
                    Check.Eq(false, Overlap(keepClear, pad.Area));
            }
            var landing = a.Center + a.Direction * Math.Abs(a.Center.X - b.Center.X);
            Check.Eq(true, b.Contains(landing), name + " main pad misses second pad");
            Check.Eq(true, map.CanPass(a.Center - a.Direction * 3, landing, OfficeLayout.CartRadius));
            Check.Eq(true, map.CanPass(landing, landing + b.Direction * 7, OfficeLayout.CartRadius));
            Check.Eq(true, map.CanPass(P(2, 17.5), P(22, 17.5), OfficeLayout.CartRadius));
            // Aim across the outside half-metre of the earlier pad. Moving a pad
            // along this axis must turn one real hit into a miss.
            double side = a.Direction.X;
            var edge = P(12 - side * 6.7, 17.5);
            Check.Eq(spec.MainVariant == 0, a.Contains(edge));
            Check.Eq(spec.SecondVariant == 0, b.Contains(P(12, 16.4)));
        }

        private static void BadMapsMustFail()
        {
            var spec = new TowerFloor(3, 0, 0, ToyKind.Fan, 0);
            var map = Build(spec);
            var blocks = new List<FloorBlock>(map.Blocks);
            blocks.Add(new FloorBlock(BlockKind.Partition, map.MinX, 24.15, map.MaxX, 24.25, 2));
            var broken = new FloorMap(spec, blocks, map.Stations, map.Toys, map.Signs);
            var before = P(12, 24);
            var after = P(12, 24.5);
            Check.Eq(true, broken.CanStand(before, .1) && broken.CanStand(after, .1));
            Check.Eq(false, broken.CanPass(before, after, .1), "no tunnelling across a thin partition");
            Check.Eq(true, double.IsInfinity(new Routes(broken, .1).MetresTo(P(12, 26))), "sealed corridor");
            var places = new List<PlanPoint>(map.Stations);
            places[1] = P(16, 8);
            var wax = new FloorMap(spec, map.Blocks, places, map.Toys, map.Signs);
            places[1] = map.Stations[1];
            Check.Eq(false, SafeStart(wax, wax.Stations[1]), "station on wax");
            var edge = P(13.5, 9.3);
            Check.Eq(true, map.CanStand(edge, TurnRadius) && !Track().IntersectsSweep(edge, edge, OfficeLayout.CartRadius));
            Check.Eq(false, SafeStart(map, edge), "cart overlaps wax beyond chair track");
            Check.Eq(false, SafeStart(map, map.Toys[0].Center), "station on moving pad");
            Check.Eq(false, SafeStart(map, map.Landmark.Center), "station inside landmark");
            Check.Eq(true, map.CanStand(P(-6, 26), OfficeLayout.CartRadius), "03F southwest cart turn");
            Console.WriteLine("Rejected thin wall sweep, sealed corridor and starts in wax, main pad or landmark.");
        }

        private static void ShortcutsMoveRealPartitions(int number)
        {
            // Same two trips, opposite shortcuts. Both ends must stay usable in either plan.
            PlanPoint a, b, c, d;
            switch (number)
            {
                case 1: a = P(-5.0, 13.0); b = P(2.5, 13.0); c = P(21.5, 13.0); d = P(29.0, 13.0); break;
                case 3: a = P(-4, 13.5); b = P(12, 13.5); c = P(28, 13.5); d = b; break;
                case 8: a = P(1.5, 5); b = P(1.5, 19); c = P(22.5, 5); d = P(22.5, 19); break;
                case 12: a = P(3, 17.5); b = P(3, 26); c = P(21, 17.5); d = P(21, 26); break;
                case 16: a = P(2, 2); b = P(2, 10); c = P(23, 2); d = P(23, 10); break;
                case 23: a = P(-4, 6); b = P(3.5, 6); c = P(-4, 13.5); d = P(3.5, 13.5); break;
                case 28: a = P(0.8, 17.5); b = P(0.8, 25.5); c = P(23.2, 17.5); d = P(23.2, 25.5); break;
                case 50: a = P(-4.5, 13.5); b = P(2.5, 13.5); c = P(-4.5, 21.5); d = P(2.5, 21.5); break;
                default: a = P(21, 13.5); b = P(28, 13.5); c = P(21, 21.75); d = P(28, 21.75); break;
            }
            ToyKind second = TowerFloor.MainFor(number) == ToyKind.Fan ? ToyKind.Belt : ToyKind.Fan;
            var first = Build(new TowerFloor(number, 0, 0, second, 0));
            var next = Build(new TowerFloor(number, 1, 0, second, 0));
            foreach (var p in new[] { a, b, c, d })
                Check.Eq(true, first.CanStand(p, OfficeLayout.CartRadius) && next.CanStand(p, OfficeLayout.CartRadius),
                    number + " shortcut endpoint " + p);
            Check.Eq(true, first.CanPass(a, b, OfficeLayout.CartRadius) && !next.Visible(a, b), number + " shortcut A");
            Check.Eq(true, next.CanPass(c, d, OfficeLayout.CartRadius) && !first.Visible(c, d), number + " shortcut B");
        }

        // Compare pickup trips from the same lift through visible padded corners.
        // Retest every shortest-path edge against the other floor's solids.
        private static double[] StationRoutes(FloorMap map, FloorMap alternate, double radius, out bool[] blocked)
        {
            var points = new List<PlanPoint>(map.Stations) { OfficeLayout.LiftCenter };
            double pad = radius + .035;
            foreach (var b in map.Blocks)
            foreach (double x in new[] { b.MinX - pad, b.MaxX + pad })
            foreach (double y in new[] { b.MinY - pad, b.MaxY + pad })
                if (map.CanStand(P(x, y), radius)) points.Add(P(x, y));
            var length = new double[points.Count];
            var visited = new bool[points.Count];
            blocked = new bool[points.Count];
            for (int i = 0; i < length.Length; ++i) length[i] = double.PositiveInfinity;
            length[map.Stations.Count] = 0;
            for (int n = 0; n < points.Count; ++n)
            {
                int next = -1;
                for (int i = 0; i < length.Length; ++i)
                    if (!visited[i] && (next < 0 || length[i] < length[next])) next = i;
                if (double.IsInfinity(length[next])) break;
                visited[next] = true;
                for (int i = 0; i < points.Count; ++i)
                {
                    if (visited[i]) continue;
                    double candidate = length[next] + points[next].DistanceTo(points[i]);
                    if (candidate >= length[i] || !map.CanPass(points[next], points[i], radius)) continue;
                    length[i] = candidate;
                    blocked[i] = blocked[next] || !alternate.CanPass(points[next], points[i], radius);
                }
            }
            return length;
        }

        private static void StationRoutesUseTheShortcuts()
        {
            var unchanged = new List<string>();
            foreach (int number in Numbers)
            {
                ToyKind second = TowerFloor.MainFor(number) == ToyKind.Fan ? ToyKind.Belt : ToyKind.Fan;
                var a = Build(new TowerFloor(number, 0, 0, second, 0));
                var b = Build(new TowerFloor(number, 1, 0, second, 0));
                foreach (double radius in new[] { OfficeLayout.PassengerRadius, OfficeLayout.CartRadius })
                {
                    bool[] blockedOnB, blockedOnA;
                    var first = StationRoutes(a, b, radius, out blockedOnB);
                    var other = StationRoutes(b, a, radius, out blockedOnA);
                    int biggest = 0;
                    double difference = 0;
                    for (int i = 0; i < a.Stations.Count; ++i)
                    {
                        Check.Eq(a.Stations[i], b.Stations[i]);
                        Check.Eq(false, double.IsInfinity(first[i]) || double.IsInfinity(other[i]));
                        if (!(first[i] < other[i] ? blockedOnB[i] : blockedOnA[i])) continue;
                        double change = Math.Abs(first[i] - other[i]);
                        if (change > difference) { biggest = i; difference = change; }
                    }
                    string name = number + "F " + (radius == OfficeLayout.CartRadius ? "cart" : "passenger");
                    Console.WriteLine("{0} station {1} to green A={2:F2} B={3:F2} delta={4:F2} m",
                        name, biggest, first[biggest], other[biggest], difference);
                    if (difference < 2) unchanged.Add(name);
                }
            }
            Check.Eq(0, unchanged.Count, "no substantial pickup shortcut on " + string.Join(", ", unchanged));
        }

        private static FloorBlock Track()
        {
            return new FloorBlock(BlockKind.Wall, 2.04, 7.68, 20.32, 8.32, 0);
        }

        // Half-metre, four-way flood fill. Every edge is swept including the
        // final connector to the exact target. Distance is a walkable upper bound.
        private sealed class Routes
        {
            private readonly FloorMap map;
            private readonly double radius;
            private readonly FloorBlock[] avoid;
            private readonly int[,] steps = new int[97, 73];

            internal Routes(FloorMap map, double radius)
            {
                this.map = map;
                this.radius = radius;
                avoid = new[] { map.Toys[0].Area, map.Toys[1].Area, map.Wax, Track() };
                var queue = new Queue<PlanPoint>();
                steps[X(Lobby), Y(Lobby)] = 1;
                queue.Enqueue(Lobby);
                var directions = new[] { P(.5, 0), P(-.5, 0), P(0, .5), P(0, -.5) };
                while (queue.Count != 0)
                {
                    var p = queue.Dequeue();
                    foreach (var direction in directions)
                    {
                        var q = p + direction;
                        int x = X(q), y = Y(q);
                        if (steps[x, y] > 0 || !Clear(p, q)) continue;
                        steps[x, y] = steps[X(p), Y(p)] + 1;
                        queue.Enqueue(q);
                    }
                }
            }

            private static int X(PlanPoint p) { return (int)Math.Round((p.X + 12) * 2); }
            private static int Y(PlanPoint p) { return (int)Math.Round(p.Y * 2); }

            private bool Clear(PlanPoint from, PlanPoint to)
            {
                if (!map.CanPass(from, to, radius)) return false;
                foreach (var area in avoid)
                    if (area.IntersectsSweep(from, to, Math.Min(radius, OfficeLayout.CartRadius))) return false;
                return true;
            }

            internal double MetresTo(PlanPoint target)
            {
                double best = double.PositiveInfinity;
                for (int x = X(target) - 1; x <= X(target) + 1; ++x)
                for (int y = Y(target) - 1; y <= Y(target) + 1; ++y)
                {
                    var p = P(x * .5 - 12, y * .5);
                    if (steps[x, y] > 0 && Clear(p, target))
                        best = Math.Min(best, (steps[x, y] - 1) * .5 + target.DistanceTo(p));
                }
                return best;
            }
        }
    }
}
