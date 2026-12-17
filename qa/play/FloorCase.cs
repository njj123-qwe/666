using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class FloorCase
    {
        public static void Run()
        {
            FromTheDoorNorthLeadsToTheLift();
            WallsAndFurnitureStopBodiesAndHands();
            TwoMetreCrossLaneAndLiftFitTheTurningCart();
            AllRoutesAreConnected(OfficeLayout.PlayerStart, OfficeLayout.PlayerRadius);
            AllRoutesAreConnected(OfficeLayout.CartStart, OfficeLayout.CartRadius);
        }

        private static void FromTheDoorNorthLeadsToTheLift()
        {
            var start = OfficeLayout.PlayerStart;
            Check.Eq(new PlanPoint(12, 14), start);
            Check.Eq(new PlanPoint(13.8, 13.8), OfficeLayout.CartStart);
            var arrival = start + PlanPoint.Forward(0) * 11.6;
            Check.Eq(true, OfficeLayout.Delivery.Contains(arrival));
            Check.Eq(true, OfficeLayout.CanPass(start, arrival, .31));
            Check.Eq(true, (PlanPoint.Forward(Math.PI / 2) - PlanPoint.Right(0)).Length < 1e-8);
            Check.Eq(true, (PlanPoint.Right(Math.PI / 2) - new PlanPoint(0, 1)).Length < 1e-8);
            Check.Eq(true, Math.Abs(OfficeLayout.LiftCenter.DistanceTo(start) - 12.48) < 1e-8);
            Check.Eq(true, OfficeLayout.Delivery.Contains(new PlanPoint(10.95, .25)));
            Check.Eq(true, OfficeLayout.Delivery.Contains(new PlanPoint(13.05, 3.3)));
            Check.Eq(false, OfficeLayout.Delivery.Contains(new PlanPoint(10.949, .25)));
            Check.Eq(false, OfficeLayout.Delivery.Contains(new PlanPoint(13.051, 3.3)));
            Check.Eq(false, OfficeLayout.Delivery.Contains(new PlanPoint(12, .249)));
            Check.Eq(false, OfficeLayout.Delivery.Contains(new PlanPoint(12, 3.301)));
        }

        private static void WallsAndFurnitureStopBodiesAndHands()
        {
            foreach (int left in new[] { 6, 14 })
            foreach (int top in new[] { 5, 9 })
            {
                var north = new PlanPoint(left + 2, top - .4);
                var south = new PlanPoint(left + 2, top + 2.4);
                Check.Eq(false, OfficeLayout.Visible(north, south), "cannot grab through a desk");
                Check.Eq(false, OfficeLayout.CanPass(north, south, .3), "cannot tunnel through a desk");
                Check.Eq(false, OfficeLayout.CanStand(new PlanPoint(left + .02, top + 1.99), .01));
                Check.Eq(false, OfficeLayout.CanStand(new PlanPoint(left + 3.99, top + .01), .01));
            }

            // A rounded corner clears a .40 m body at (.3,.3), catches at (.2,.2).
            Check.Eq(true, OfficeLayout.CanStand(new PlanPoint(5.7, 4.7), .4));
            Check.Eq(false, OfficeLayout.CanStand(new PlanPoint(5.8, 4.8), .4));
            var a = new PlanPoint(5.4, 5.1);
            var b = new PlanPoint(6.1, 4.4);
            Check.Eq(true, OfficeLayout.Visible(a, b));
            Check.Eq(false, OfficeLayout.CanPass(a, b, .4), "swept corner, endpoints clear");
            Check.Eq(true, OfficeLayout.CanPass(a, b, .34));
            Check.Eq(false, OfficeLayout.Visible(new PlanPoint(10.5, 2), new PlanPoint(11.5, 2)));
            Check.Eq(true, OfficeLayout.Visible(new PlanPoint(12, 4), new PlanPoint(12, 2)));

            foreach (var point in new[] {
                new PlanPoint(.15, 8), new PlanPoint(23.85, 8), new PlanPoint(12, .15), new PlanPoint(12, 15.85),
                new PlanPoint(3, 2), new PlanPoint(20, 2), new PlanPoint(4, 14), new PlanPoint(20, 14),
                new PlanPoint(-20, 8), new PlanPoint(double.NaN, 5), new PlanPoint(3, double.PositiveInfinity)
            }) Check.Eq(false, OfficeLayout.CanStand(point, .3), "unsafe body " + point);
            Check.Eq(false, OfficeLayout.CanStand(OfficeLayout.PlayerStart, -1));
            Check.Eq(false, OfficeLayout.CanPass(OfficeLayout.PlayerStart, b, double.NaN));
            Check.Eq(false, OfficeLayout.Visible(OfficeLayout.PlayerStart, new PlanPoint(double.NaN, 7)));
        }

        private static void TwoMetreCrossLaneAndLiftFitTheTurningCart()
        {
            // Half the diagonal of the real .897 x 1.357 m kit bounds every heading.
            double swept = Math.Sqrt(.897 * .897 + 1.357 * 1.357) / 2;
            Check.Eq(true, OfficeLayout.CartRadius >= swept && OfficeLayout.CartRadius < 1);
            var west = new PlanPoint(3, 8);
            var east = new PlanPoint(21, 8);
            Check.Eq(true, OfficeLayout.CanPass(west, east, .9999), "full width of cross lane");
            Check.Eq(false, OfficeLayout.CanPass(west, east, 1.001), "desks define both lane edges");
            foreach (double y in new[] { 4, 8, 11.9 })
                Check.Eq(true, OfficeLayout.CanPass(new PlanPoint(4, y), new PlanPoint(20, y),
                    OfficeLayout.CartRadius), "cart crossing y=" + y);
            var entry = new PlanPoint(12, 4);
            var lift = new PlanPoint(12, 1.52);
            Check.Eq(true, OfficeLayout.CanPass(entry, lift, 1.0499), "clear 2.1 m lift mouth");
            Check.Eq(false, OfficeLayout.CanPass(entry, lift, 1.051), "lift jambs");
            Check.Eq(true, OfficeLayout.CanPass(new PlanPoint(12, 14), lift, swept));
            Check.Eq(true, OfficeLayout.CanPass(new PlanPoint(12, 12), new PlanPoint(12, 5), 1.9999));
            ReportMargin("north", new PlanPoint(4, 4), new PlanPoint(20, 4), .99);
            ReportMargin("cross", west, east, 1);
            ReportMargin("south", new PlanPoint(4, 11.9), new PlanPoint(20, 11.9), .90);
            ReportMargin("lift", entry, lift, 1.05);
        }

        private static void ReportMargin(string route, PlanPoint from, PlanPoint to, double expectedRadius)
        {
            double low = 0, high = 2;
            for (int i = 0; i < 24; ++i)
            {
                double test = (low + high) / 2;
                if (OfficeLayout.CanPass(from, to, test)) low = test;
                else high = test;
            }
            Check.Eq(true, Math.Abs(expectedRadius - low) < .001, route + " clearance");
            Console.WriteLine("{0} straight path: cart turning clearance {1:F3} m per side",
                route, low - OfficeLayout.CartRadius);
        }

        // Every edge has a swept-volume check. Connecting both the start and all
        // seven exact slots to the same grid component as the lift proves round trips.
        private static void AllRoutesAreConnected(PlanPoint start, double radius)
        {
            const int perMetre = 4;
            var seen = new bool[24 * perMetre + 1, 16 * perMetre + 1];
            var queue = new Queue<PlanPoint>();
            var targets = new List<PlanPoint> { OfficeLayout.LiftCenter };
            for (int i = 0; i < 7; ++i)
            {
                var spawn = SpawnPoint.At(i);
                var p = OfficeLayout.PassengerStart(i);
                Check.Eq(new PlanPoint(spawn.X, spawn.Y), p);
                Check.Eq(true, OfficeLayout.CanStand(p, OfficeLayout.PassengerRadius), "blocked slot " + i);
                Check.Eq(true, OfficeLayout.CanStand(p, radius), "cannot collect " + i);
                Check.Eq(false, OfficeLayout.Delivery.Contains(p), "free delivery at spawn");
                targets.Add(p);
            }
            Check.Eq(true, OfficeLayout.CanStand(start, radius));
            queue.Enqueue(start);
            var directions = new[] { new PlanPoint(0, 0), new PlanPoint(0, .25),
                new PlanPoint(.25, 0), new PlanPoint(-.25, 0), new PlanPoint(0, -.25) };
            while (queue.Count > 0 && targets.Count > 0)
            {
                var p = queue.Dequeue();
                for (int i = targets.Count - 1; i >= 0; --i)
                    if (p.DistanceTo(targets[i]) <= .25 && OfficeLayout.CanPass(p, targets[i], radius))
                        targets.RemoveAt(i);

                foreach (var direction in directions)
                {
                    var q = p + direction;
                    int x = (int)Math.Round(q.X * perMetre), y = (int)Math.Round(q.Y * perMetre);
                    if (x < 0 || y < 0 || x >= seen.GetLength(0) || y >= seen.GetLength(1) || seen[x, y]) continue;
                    var next = new PlanPoint(x * .25, y * .25);
                    if (!OfficeLayout.CanPass(p, next, radius)) continue;
                    seen[x, y] = true;
                    queue.Enqueue(next);
                }
            }
            Check.Eq(0, targets.Count, "unreachable at radius " + radius + ": " + string.Join(", ", targets));
        }
    }
}
