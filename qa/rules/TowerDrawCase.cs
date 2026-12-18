using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace OffDuty.Rules.Tests
{
    internal static class TowerDrawCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");
        private static readonly Roster Shifts = Roster.Parse(Csv);
        private const string Example = "0.9|2|K|T|ABCD|0300F10811S01201B13810S0|0011223313";

        public static void Run()
        {
            AllTripsAndSeatsVaryAcrossRefills();
            RestoringATripLeavesTheNextDrawAlone();
            RejectDamagedAndImpossibleTrips();
            PlanOwnsBothCollections();
            SyncRootCannotRewriteARecordedPlan();
            BrokenRosterAllowsOnlyClassicSoloPractice();
            FreeExplorePlanHasAllNineFloors();
        }

        private static void AllTripsAndSeatsVaryAcrossRefills()
        {
            var deck = Deck.ForTower(Shifts, 30917);
            var trips = new Dictionary<string, int>();
            var firsts = new HashSet<int>();
            var nearest = new HashSet<string>();
            var absences = new HashSet<char>();
            var restBag = new HashSet<char>();
            var events = new HashSet<string>();
            var combinations = new HashSet<string>();
            var layouts = new HashSet<string>();
            var stations = new HashSet<int>();
            string lastEvent = "", lastGear = "", olderGear = "";
            int[] previous = null;
            int doubles = 0;
            for (int i = 0; i < 45000; ++i)
            {
                int players = 1 + i % 4;
                Shift shift = deck.Draw(players);
                Check.Eq("0.9", shift.Revision);
                Check.Eq(players, shift.Players);
                var plan = shift.Tower;
                var floors = plan.Floors.Select(f => f.Number).ToArray();
                Check.Eq(4, floors.Length);
                Check.Eq(4, floors.Distinct().Count(), "repeated department");
                if (previous != null)
                {
                    Check.Eq(false, previous[0] == floors[0], "repeated starting department");
                    Check.Eq(true, previous.Except(floors).Any(), "only reordered the floors");
                }
                previous = floors;
                firsts.Add(floors[0]);
                string route = string.Join(",", floors);
                int count;
                trips.TryGetValue(route, out count);
                trips[route] = count + 1;
                foreach (var floor in plan.Floors)
                {
                    Check.Eq(true, new[] { 1, 3, 8, 12, 16, 23, 28, 38, 50 }.Contains(floor.Number));
                    var main = TowerFloor.MainFor(floor.Number);
                    Check.Eq(main, floor.MainKind);
                    Check.Eq(true, floor.MainKind != floor.SecondKind);
                    Check.Eq(true, floor.SecondKind == ToyKind.Belt || floor.SecondKind == ToyKind.Sofa ||
                        floor.SecondKind == ToyKind.Fan);
                    Check.Eq(true, (floor.Layout | floor.MainVariant | floor.SecondVariant) >> 1 == 0);
                    layouts.Add(floor.Number + "/" + floor.Layout + floor.MainVariant +
                        (int)floor.SecondKind + floor.SecondVariant);
                }

                string[] ids = shift.Ids;
                Check.Eq(players + 3, ids.Length);
                Check.Eq(ids.Length, plan.Places.Count);
                string names = string.Concat(ids.Take(4));
                Check.Eq(4, names.Length);
                Check.Eq(4, names.Distinct().Count());
                char away = "ABCDE".Except(names).Single();
                absences.Add(away);
                if (i % 5 == 0) restBag.Clear();
                Check.Eq(true, restBag.Add(away), "someone took two holidays in one bag");
                nearest.Add(ids[0]);
                var counts = new int[4];
                var seats = new HashSet<int>();
                for (int n = 0; n < ids.Length; ++n)
                {
                    var p = plan.Places[n];
                    if (n < 4) Check.Eq(n, p.Floor, "one named colleague per floor");
                    else Check.Eq("N" + (n - 3), ids[n]);
                    Check.Eq(true, ++counts[p.Floor] <= 2, "three passengers on a floor");
                    Check.Eq(true, n == 0 ? p.Station == 0 : p.Station >= 1 && p.Station <= 6);
                    Check.Eq(true, seats.Add(p.Floor * 10 + p.Station), "shared station");
                    stations.Add(floors[p.Floor] * 10 + p.Station);
                }
                if (i % 3 == 0) events.Clear();
                Check.Eq(true, shift.Hazard == "M" || shift.Hazard == "T" || shift.Hazard == "W");
                Check.Eq(true, events.Add(shift.Hazard), "duplicate event in a bag");
                Check.Eq(false, lastEvent == shift.Hazard, "duplicate event across a refill");
                Check.Eq(true, shift.Gear == "K" || shift.Gear == "P");
                Check.Eq(false, lastGear == shift.Gear && olderGear == shift.Gear, "third identical gear");
                if (lastGear == shift.Gear) ++doubles;
                olderGear = lastGear;
                lastGear = shift.Gear;
                lastEvent = shift.Hazard;
                combinations.Add(names + shift.Hazard + shift.Gear);
            }

            Check.Eq(3024, trips.Count);
            Check.Eq(9, firsts.Count);
            Check.Eq(5, absences.Count);
            Check.Eq(5, nearest.Count, "every colleague can be nearest");
            Check.Eq(144, layouts.Count, "both layouts, both variants and both secondary kinds per floor");
            Check.Eq(63, stations.Count, "all seven stations in every department");
            Check.Eq(720, combinations.Count, "all ordered named groups with all hazards and gears");
            Check.Eq(true, doubles > 0, "gears may repeat twice");
            Console.WriteLine("45000 draws, {0} routes ({1}..{2} each), {3} starts, {4} nearest, {5} away, " +
                "9000 holiday bags, 15000 event bags, {6} floor setups, {7} stations",
                trips.Count, trips.Values.Min(), trips.Values.Max(), firsts.Count, nearest.Count,
                absences.Count, layouts.Count, stations.Count);
        }

        private static void RestoringATripLeavesTheNextDrawAlone()
        {
            var deck = Deck.ForTower(Shifts, -43);
            var reference = Deck.ForTower(Shifts, -43);
            var otherRoom = Deck.ForTower(Shifts, 71);
            Check.Eq(true, deck.IsTower);
            Reject<ArgumentOutOfRangeException>(() => deck.Draw(0));
            Reject<ArgumentOutOfRangeException>(() => deck.Draw(5));
            for (int i = 0; i < 100; ++i)
            {
                int players = i % 4 + 1;
                Shift original = deck.Draw(players);
                Check.Eq(reference.Draw(players).Ticket, original.Ticket, "restore spent a draw");
                Reject<FormatException>(() => deck.Restore(original.Ticket + "|"));
                Check.Eq(original.Ticket, deck.Restore(original.Ticket).Ticket);
                Shift copy = otherRoom.Restore(original.Ticket);
                Check.Eq(original.Ticket, copy.Ticket);
                Check.Eq(original.Key, copy.Key);
                Check.Eq(original.Revision, copy.Revision);
                Check.Eq(original.Players, copy.Players);
                Check.Eq(original.Gear, copy.Gear);
                Check.Eq(original.Hazard, copy.Hazard);
                Check.Eq(string.Join(",", original.Ids), string.Join(",", copy.Ids));
                Check.Eq(true, original.Tower.Places.SequenceEqual(copy.Tower.Places));
                for (int n = 0; n < 4; ++n)
                {
                    var a = original.Tower.Floors[n];
                    var b = copy.Tower.Floors[n];
                    Check.Eq(a.Number, b.Number);
                    Check.Eq(a.Layout, b.Layout);
                    Check.Eq(a.MainVariant, b.MainVariant);
                    Check.Eq(a.SecondKind, b.SecondKind);
                    Check.Eq(a.SecondVariant, b.SecondVariant);
                }
            }
            Check.Eq(Deck.ForTower(Shifts, 71).Draw(1).Ticket, otherRoom.Draw(1).Ticket);
        }

        // Hand-authored payloads with fresh checksums exercise validation beyond corruption detection.
        private static string Signed(string body)
        {
            using (var sha = SHA256.Create())
                return body + "|" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "");
        }

        private static void RejectDamagedAndImpossibleTrips()
        {
            var deck = Deck.ForTower(Shifts, 19);
            var classic = new Deck(Shifts, 19);
            Check.Eq(false, classic.IsTower);
            Check.Eq(null, classic.Draw(1).Tower);
            var valid = Signed(Example);
            var trip = deck.Restore(valid);
            Check.Eq("ABCDN1", string.Concat(trip.Ids));
            Check.Eq(38, trip.Tower.Floors[3].Number);
            Check.Eq(ToyKind.Fan, trip.Tower.Floors[0].SecondKind);
            Check.Eq(3, trip.Tower.Places[4].Station);
            Reject<FormatException>(() => classic.Restore(valid));
            Reject<FormatException>(() => Deck.ForTower(Roster.Parse(Csv, "alternate"), 9).Restore(valid));
            string[] bad = { null, "", new string('x', 8192), valid + "\n", valid.Substring(1),
                valid.Replace("ABCD", "ABCE"), classic.Draw(1).Ticket };
            foreach (string t in bad) Reject<FormatException>(() => deck.Restore(t));
            string[] impossible = {
                Example.Replace("0.9", "0.5"), Example.Replace("|2|", "|02|"), Example.Replace("|2|", "|5|"),
                Example.Replace("|2|", "|1|"), Example.Replace("|K|", "|X|"), Example.Replace("|T|", "|M2|"),
                Example.Replace("ABCD", "ABXD"), Example.Replace("ABCD", "ABBD"), Example.Replace("ABCD", "ABC"),
                Example.Replace("0300", "9900"), Example.Replace("0811", "0311"), Example.Replace("0300", "0320"),
                Example.Replace("0300", "0302"), Example.Replace("F1", "B1"), Example.Replace("F1", "X1"),
                Example.Replace("F1", "F2"), Example.Replace("F1", "F"), Example.Replace("0011", "0111"),
                Example.Replace("0011", "0010"), Example.Replace("2233", "3322"),
                Example.Replace("3313", "3343"), Example.Replace("3313", "3317"), Example.Replace("3313", "3311"),
                Example.Replace("|2|", "|3|") + "14", Example + "|more"
            };
            foreach (string body in impossible) Reject<FormatException>(() => deck.Restore(Signed(body)));
            Check.Eq(Deck.ForTower(Shifts, 19).Draw(2).Ticket, deck.Draw(2).Ticket);
            Console.WriteLine("Rejected {0} damaged or impossible trips including {1} re-signed payloads",
                bad.Length + impossible.Length, impossible.Length);
        }

        private static void PlanOwnsBothCollections()
        {
            var shift = Deck.ForTower(Shifts, 1).Draw(4);
            var ids = shift.Ids;
            ids[0] = "X";
            Check.Eq(false, shift.Ids[0] == "X");
            var floors = shift.Tower.Floors.ToArray();
            var places = shift.Tower.Places.ToArray();
            var plan = new TowerPlan(floors, places);
            floors[0] = floors[1];
            places[0] = places[1];
            Check.Eq(shift.Tower.Floors[0].Number, plan.Floors[0].Number);
            Check.Eq(0, plan.Places[0].Station);
            Reject<NotSupportedException>(() => ((IList<TowerFloor>)plan.Floors)[0] = floors[1]);
            Reject<NotSupportedException>(() => ((IList<TowerPlace>)plan.Places)[0] = places[1]);
            Reject<ArgumentException>(() => new TowerPlan(floors, shift.Tower.Places.ToArray()));
            Reject<ArgumentException>(() => new TowerPlan(shift.Tower.Floors.ToArray(), places));
            Reject<ArgumentException>(() => new TowerFloor(3, 0, 0, (ToyKind)900, 0));
        }

        private static void TryOverwriteFirst<T>(System.Collections.ICollection collection, T value)
        {
            var exposed = collection.SyncRoot as IList<T>;
            if (exposed == null) return;
            try { exposed[0] = value; }
            catch (NotSupportedException) { }
        }

        private static void SyncRootCannotRewriteARecordedPlan()
        {
            var deck = Deck.ForTower(Shifts, 44);
            int changedFloors = 0, changedPlaces = 0;
            for (int i = 0; i < 32; ++i)
            {
                var shift = deck.Draw(1 + i % 4);
                var plan = shift.Tower;
                TryOverwriteFirst<TowerFloor>(plan.Floors, null);
                TryOverwriteFirst(plan.Places, plan.Places[1]);
                var replay = deck.Restore(shift.Ticket).Tower;
                if (plan.Floors[0] == null || plan.Floors[0].Number != replay.Floors[0].Number) ++changedFloors;
                if (!plan.Places.SequenceEqual(replay.Places)) ++changedPlaces;
            }
            int original = TowerFloor.Numbers[0];
            TryOverwriteFirst(TowerFloor.Numbers, -1);
            bool changedNumbers = TowerFloor.Numbers[0] != original;
            if (changedNumbers) TryOverwriteFirst(TowerFloor.Numbers, original);
            Console.WriteLine("SyncRoot changes across 32 trips: floors={0}, places={1}, catalog={2}",
                changedFloors, changedPlaces, changedNumbers);
            Check.Eq(0, changedFloors, "a floor changed after the ticket was issued");
            Check.Eq(0, changedPlaces, "a station changed after the ticket was issued");
            Check.Eq(false, changedNumbers, "the department catalog was overwritten");
        }

        private static void BrokenRosterAllowsOnlyClassicSoloPractice()
        {
            var broken = Roster.LoadOrPractice(Csv.Replace("W1,A", "W1,X"));
            var deck = Deck.ForTower(broken, 2);
            var practice = deck.Draw(1);
            Check.Eq(true, practice.Practice && !practice.Recordable);
            Check.Eq(null, practice.Tower);
            Check.Eq(true, deck.Restore(practice.Ticket).Practice);
            Reject<InvalidOperationException>(() => deck.Draw(2));
            Reject<FormatException>(() => deck.Restore(new Deck(broken, 1).Draw(2).Ticket));
            Reject<FormatException>(() => deck.Restore(Signed(Example)));

            // An alternate classic roster may authorize a new key, but it does not
            // make a missing original department entry valid for the tower release.
            var alternate = Roster.Parse(Csv.Replace("W2,A,D,B,C", "W3,A,E,B,C"), "next");
            var fallback = Deck.ForTower(alternate, 12);
            Check.Eq(true, fallback.Draw(1).Practice);
            Reject<InvalidOperationException>(() => fallback.Draw(2));
        }

        private static void FreeExplorePlanHasAllNineFloors()
        {
            var explore = TowerPlan.FreeExplore();
            Check.Eq(true, explore.Practice && explore.Explore && !explore.Recordable);
            Check.Eq(9, explore.Tower.FloorCount);
            Check.Eq(9, explore.Tower.Floors.Select(f => f.Number).Distinct().Count());
            Check.Eq(1, explore.Tower.Floors[0].Number);
            Check.Eq(28, explore.Tower.Floors[1].Number);
            Check.Eq(50, explore.Tower.Floors[2].Number);
            var round = new Round(explore, 1, new[] {
                new SpawnPoint(10, 12, 0), new SpawnPoint(10, 12, 1),
                new SpawnPoint(10, 12, 2), new SpawnPoint(10, 12, 3)
            });
            // Free-explore mode must never time out even past 180s.
            var passengers = new[] {
                new PassengerSample("A", 10, 12, 0, false, 0),
                new PassengerSample("B", 10, 12, 0, false, 1),
                new PassengerSample("C", 10, 12, 0, false, 2),
                new PassengerSample("D", 10, 12, 0, false, 3)
            };
            for (int tick = 1; tick <= Quota.For(1).LimitTicks + 50; ++tick)
            {
                var frame = new Frame(1, tick) { PlayerFloors = new[] { 0 } };
                frame.Inputs.Add(new RoundInput(0));
                frame.Passengers.AddRange(passengers);
                round.Step(frame);
            }
            Check.Eq(false, round.Current.Finished, "Free explore must not time out");
        }

        private static void Reject<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
    }
}
