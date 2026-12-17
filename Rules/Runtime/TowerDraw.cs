using System;
using System.Collections.Generic;

namespace OffDuty.Rules
{
    // Per-room history. Restoring a ticket never enters this class.
    internal sealed class TowerDraw
    {
        private sealed class Route
        {
            public readonly int[] Numbers;
            public readonly int Mask;

            public Route(int a, int b, int c, int d)
            {
                var floors = TowerFloor.Numbers;
                Numbers = new[] { floors[a], floors[b], floors[c], floors[d] };
                Mask = (1 << a) | (1 << b) | (1 << c) | (1 << d);
            }
        }

        private static readonly Route[] Routes = EnumerateRoutes();
        private readonly List<Route> candidates = new List<Route>(Routes.Length);
        private readonly Random random;
        private Route previous;
        private string holidays = "", events = "", lastGear = "", olderGear = "";
        private char lastEvent;
        internal readonly string Revision;

        internal TowerDraw(Roster roster, Random random)
        {
            this.random = random;
            Revision = Roster.TowerRevision;
            if (roster.Revision != Roster.DefaultRevision)
            {
                if (roster.Revision.Length > 32) throw new ArgumentOutOfRangeException("roster");
                Revision += "-" + roster.Revision;
            }
        }

        private static Route[] EnumerateRoutes()
        {
            var routes = new List<Route>();
            int count = TowerFloor.Numbers.Count;
            for (int a = 0; a < count; ++a)
            for (int b = 0; b < count; ++b)
            for (int c = 0; c < count; ++c)
            for (int d = 0; d < count; ++d)
                if (a != b && a != c && a != d && b != c && b != d && c != d)
                    routes.Add(new Route(a, b, c, d));
            return routes.ToArray();
        }

        // Each allowed ordered route gets exactly one entry, including on the first draw.
        private Route NextRoute()
        {
            candidates.Clear();
            foreach (var route in Routes)
                if (previous == null || (route.Mask != previous.Mask && route.Numbers[0] != previous.Numbers[0]))
                    candidates.Add(route);
            previous = candidates[random.Next(candidates.Count)];
            return previous;
        }

        private char Take(ref string bag, char avoid = '\0')
        {
            int blocked = bag.IndexOf(avoid);
            int index = random.Next(blocked < 0 ? bag.Length : bag.Length - 1);
            if (blocked >= 0 && index >= blocked) ++index;
            char selected = bag[index];
            bag = bag.Remove(index, 1);
            return selected;
        }

        private string DrawNames()
        {
            if (holidays.Length == 0) holidays = "ABCDE";
            string present = "ABCDE".Replace(Take(ref holidays).ToString(), "");
            var names = new char[4];
            for (int i = 0; i < names.Length; ++i) names[i] = Take(ref present);
            return new string(names);
        }

        private TowerPlan DrawPlan(int total)
        {
            var route = NextRoute();
            var floors = new TowerFloor[4];
            var places = new TowerPlace[total];
            for (int i = 0; i < floors.Length; ++i)
            {
                int number = route.Numbers[i];
                int main = (int)TowerFloor.MainFor(number);
                var second = (ToyKind)((main + random.Next(1, 3)) % 3);
                floors[i] = new TowerFloor(number, random.Next(2), random.Next(2), second, random.Next(2));
                places[i] = new TowerPlace(i, i == 0 ? 0 : random.Next(1, 7));
            }
            string available = "0123";
            for (int i = 4; i < total; ++i)
            {
                int floor = Take(ref available) - '0';
                int occupied = places[floor].Station;
                int station = random.Next(1, occupied == 0 ? 7 : 6);
                if (occupied != 0 && station >= occupied) ++station;
                places[i] = new TowerPlace(floor, station);
            }
            return new TowerPlan(floors, places);
        }

        internal Shift Draw(int players)
        {
            var plan = DrawPlan(Quota.For(players).Total);
            string names = DrawNames();
            if (events.Length == 0) events = "MWT";
            lastEvent = Take(ref events, lastEvent);
            string gear = random.Next(2) == 0 ? "P" : "K";
            if (olderGear == lastGear && gear == lastGear) gear = gear == "P" ? "K" : "P";
            olderGear = lastGear;
            lastGear = gear;
            return TowerTicket.Create(Revision, players, gear, lastEvent.ToString(), names, plan);
        }
    }
}
