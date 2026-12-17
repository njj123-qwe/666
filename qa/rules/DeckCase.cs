using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OffDuty.Rules.Tests
{
    internal static class DeckCase
    {
        private static readonly string[] Keys = { "M1", "M2", "W1", "W2", "T1", "T2" };
        private static readonly string[] Slots = { "ABCD", "ADEC", "ABCE", "ADBC", "ABCD", "AECB" };

        public static void Run()
        {
            string csv = ReadShifts();
            Roster roster = Roster.Parse(csv);
            Check.Eq(6, roster.Count);
            Check.Eq(string.Join(",", Keys), string.Join(",", roster.Keys));
            KnownShiftIsImmutable(roster);
            EveryOmissionCanWin(roster);
            AuthoringErrorsIdentifyTheField(csv);
            RuntimeUsesOnlyHealthyRosters(csv);
            Check.Eq(240, ValidOrders(null));
            foreach (string previous in new[] { "M", "W", "T" })
                Check.Eq(160, ValidOrders(previous));
            BagRulesSurviveRefills(csv);
            FourthDrawLeavesACompleteSuffix(roster);
            InvalidPlayerCountDoesNotConsumeADraw(roster);
            RestoreUsesTheTicketWithoutSpendingADraw(roster);
            RejectBrokenOrImpossibleTickets(csv);
        }

        private static string ReadShifts()
        {
            const string path = "../../Rules/Content/shifts.csv";
            Check.Eq(true, File.Exists(path), "missing " + path);
            string csv = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path));
            Check.Eq(false, csv.StartsWith("\uFEFF", StringComparison.Ordinal), "UTF-8 BOM");
            return csv;
        }

        private static void KnownShiftIsImmutable(Roster roster)
        {
            Shift shift = roster.Create("T2", "K", 4);
            string[] ids = shift.Ids;
            ids[0] = "unknown";
            Check.Eq("A,E,C,B,N1,N2,N3", string.Join(",", shift.Ids));
            Check.Eq("A,E,C,B", string.Join(",", roster.Create("T2", "P", 1).Ids));
            Check.Eq("T", shift.Hazard);
            Check.Eq("0.2", shift.Revision);
            Check.Eq(false, shift.Practice);
            Check.Eq(true, shift.Recordable);
            Reject<ArgumentException>(() => roster.Create("T9", "P", 1), "unknown key");
            Reject<ArgumentException>(() => roster.Create("T2", "PK", 1), "two gears");
            Reject<ArgumentOutOfRangeException>(() => roster.Create("T2", "P", 0), "zero players");
        }

        private static void EveryOmissionCanWin(Roster roster)
        {
            int openings = 0, wins = 0;
            for (int i = 0; i < Keys.Length; ++i)
            foreach (string gear in new[] { "P", "K" })
            for (int players = 1; players <= 4; ++players)
            {
                Shift shift = roster.Create(Keys[i], gear, players);
                string[] ids = shift.Ids;
                string context = Keys[i] + "/" + gear + "/" + players;
                Check.Eq(Keys[i], shift.Key, context);
                Check.Eq(Keys[i].Substring(0, 1), shift.Hazard, context);
                Check.Eq(players, shift.Players, context);
                Check.Eq(gear, shift.Gear, context);
                Check.Eq(Slots[i] + "N1N2N3".Substring(0, (players - 1) * 2), string.Concat(ids), context);
                Check.Eq(Quota.For(players).Total, ids.Length, context);
                ++openings;
                foreach (string omitted in ids)
                {
                    var score = new Score(ids, Quota.For(players).Need);
                    foreach (string id in ids)
                    {
                        if (id == omitted) continue;
                        Check.Eq(false, score.Passed, context + " short, omit " + omitted);
                        Check.Eq(true, score.Stamp(id), context);
                    }
                    Check.Eq(true, score.Passed, context + " omit " + omitted);
                    Check.Eq(false, score.AllHome, context);
                    ++wins;
                }
            }
            Check.Eq(48, openings);
            Check.Eq(264, wins);
            Console.WriteLine("Checked {0} openings and {1} minimum wins, all one-short losses", openings, wins);
        }

        private static void AuthoringErrorsIdentifyTheField(string csv)
        {
            BadRoster(null, 1, "key");
            BadRoster(csv.Replace("near", "position"), 1, "near");
            BadRoster(csv.Replace("M2,", "M1,"), 3, "key");
            BadRoster(csv.Substring(0, csv.IndexOf("T2,", StringComparison.Ordinal)), 7, "key");
            string missingW1 = csv.Replace("\r\n", "\n").Replace("W1,A,B,C,E,W\n", "");
            FormatException missing = Reject<FormatException>(() => Roster.Parse(missingW1), "missing W1");
            Check.Eq(true, missing.Message.Contains("W1"), missing.Message);
            BadRoster(csv.Replace("W1,A,B,C,E,W", ""), 4, "key");
            BadRoster(csv.Replace("T2,A,E,C,B", "T2,A,E,E,B"), 7, "east");
            BadRoster(csv.Replace("T2,A,E,C,B", "T2,A,E,X,B"), 7, "east");
            BadRoster(csv.Replace("W1,A,B,C,E", "W1,D,B,C,E"), 4, "near");
            BadRoster(csv.Replace("T2,A,E,C,B,T", "T2,A,E,C,B,M"), 7, "hazard");
            BadRoster(csv.Replace("T2,A,E,C,B,T", "T2,A,E,C,B,TW"), 7, "hazard");
            BadRoster(csv.Replace("T2,A,E,C,B,T", "T2,A,E,C,B"), 7, "hazard");
            BadRoster(csv.Replace("T2,A,E,C,B,T", "T2,A,E,C,B,T,M"), 7, "hazard");
            BadRoster(csv.Replace("T2,A,E,C,B", "T2,A,C,E,B"), 7, "west");
            string alternate = csv.Replace("W2,A,D,B,C", "W3,A,E,B,C");
            BadRoster(alternate, 5, "key");
            Check.Eq("0.2-test1", Roster.Parse(alternate, "0.2-test1").Create("W3", "P", 1).Revision);
            BadRoster(alternate.Replace("W3,A,E,B,C", "W3,A,E,E,C"), 5, "east", "0.2-test1");
            string impossible = csv.Replace("T1,A,B,C,D,T", "M3,A,B,C,D,M")
                .Replace("T2,A,E,C,B,T", "M4,A,E,C,B,M");
            BadRoster(impossible, 7, "hazard", "0.2-test1");
            BadRoster(csv.Replace("W1,A,B,C,E,W", "M3,A,B,C,E,M")
                .Replace("W2,A,D,B,C,W", "M4,A,D,B,C,M"), 5, "hazard", "0.2-test1");
            BadRoster(csv, 1, "revision", "0.2|broken");
        }

        private static void BadRoster(string csv, int line, string field, string revision = "0.2")
        {
            FormatException error = Reject<FormatException>(() => Roster.Parse(csv, revision), field);
            Check.Eq(true, error.Message.Contains("line " + line), error.Message);
            Check.Eq(true, error.Message.Contains(field), error.Message);
        }

        private static void RuntimeUsesOnlyHealthyRosters(string csv)
        {
            Check.Eq(false, new Deck(Roster.LoadOrPractice(csv), 2).Draw(1).Practice);
            foreach (string input in new[] { null, "", "invalid", csv.Replace("T2,A,E,C,B", "T2,A,E,E,B") })
            {
                var deck = new Deck(Roster.LoadOrPractice(input), 2);
                for (int players = 1; players <= 4; ++players)
                {
                    Shift shift = deck.Draw(players);
                    Check.Eq(true, shift.Practice);
                    Check.Eq(false, shift.Recordable);
                    Check.Eq("", shift.Hazard);
                    Check.Eq("P", shift.Gear);
                    Check.Eq(players, shift.Players);
                    Check.Eq("ABCD" + "N1N2N3".Substring(0, (players - 1) * 2), string.Concat(shift.Ids));
                }
                Check.Eq(7, deck.Draw(4).Ids.Length);
                Reject<ArgumentOutOfRangeException>(() => deck.Draw(0), "invalid practice player count");
            }
            string impossible = csv.Replace("T1,A,B,C,D,T", "M3,A,B,C,D,M")
                .Replace("T2,A,E,C,B,T", "M4,A,E,C,B,M");
            Check.Eq(true, new Deck(Roster.LoadOrPractice(impossible, "test"), 2).Draw(4).Practice);
        }

        private static T Reject<T>(Action action, string reason) where T : Exception
        {
            try { action(); }
            catch (T error) { return error; }
            throw new Exception("Accepted " + reason);
        }

        private static int ValidOrders(string previous)
        {
            return CountOrders(previous, new bool[Keys.Length], 0);
        }

        private static int CountOrders(string previous, bool[] used, int depth)
        {
            if (depth == Keys.Length) return 1;
            int count = 0;
            for (int i = 0; i < Keys.Length; ++i)
            {
                if (used[i] || Keys[i].Substring(0, 1) == previous) continue;
                used[i] = true;
                count += CountOrders(Keys[i].Substring(0, 1), used, depth + 1);
                used[i] = false;
            }
            return count;
        }

        private static void BagRulesSurviveRefills(string csv)
        {
            string[] lines = csv.TrimEnd('\r', '\n').Replace("\r", "").Split('\n');
            string reordered = lines[0] + "\n" + string.Join("\n", lines.Skip(1).Reverse());
            var deck = new Deck(Roster.Parse(csv), 2026);
            var control = new Deck(Roster.Parse(reordered), 2026);
            var pairings = new HashSet<string>();
            string previous = "", lastGear = "", secondLastGear = "";
            int doubles = 0;
            for (int bag = 0; bag < 100; ++bag)
            {
                var left = new HashSet<string>(Keys);
                for (int i = 0; i < 6; ++i)
                {
                    Shift shift = deck.Draw(1 + i % 4);
                    Shift other = control.Draw(1);
                    string context = "bag " + bag + " draw " + i;
                    Check.Eq(true, left.Remove(shift.Key), context);
                    Check.Eq(false, shift.Practice, context);
                    Check.Eq(shift.Key, other.Key, context);
                    Check.Eq(shift.Gear, other.Gear, context);
                    Check.Eq(false, previous == shift.Hazard, context);
                    Check.Eq(false, shift.Gear == lastGear && shift.Gear == secondLastGear, context);
                    Check.Eq(true, shift.Gear == "P" || shift.Gear == "K", context);
                    if (shift.Gear == lastGear) ++doubles;
                    pairings.Add(shift.Key + shift.Gear);
                    previous = shift.Hazard;
                    secondLastGear = lastGear;
                    lastGear = shift.Gear;
                }
                Check.Eq(0, left.Count);
            }
            Check.Eq(true, doubles > 0, "gears may repeat twice");
            Check.Eq(12, pairings.Count);
            Console.WriteLine("Checked 100 bags including refills, {0} key/gear pairs", pairings.Count);
        }

        private static void FourthDrawLeavesACompleteSuffix(Roster roster)
        {
            var fourth = new HashSet<string>();
            for (int seed = 0; seed < 2048; ++seed)
            {
                var deck = new Deck(roster, seed);
                if (deck.Draw(1).Key != "M1" || deck.Draw(1).Key != "W1" || deck.Draw(1).Key != "M2")
                    continue;
                fourth.Add(deck.Draw(1).Key);
            }
            Check.Eq(true, fourth.SetEquals(new[] { "T1", "T2" }), "after M1,W1,M2");
        }

        private static void InvalidPlayerCountDoesNotConsumeADraw(Roster roster)
        {
            var deck = new Deck(roster, 24);
            var control = new Deck(roster, 24);
            Reject<ArgumentOutOfRangeException>(() => deck.Draw(5), "five players");
            Shift expected = control.Draw(4);
            Shift actual = deck.Draw(4);
            Check.Eq(expected.Key, actual.Key);
            Check.Eq(expected.Gear, actual.Gear);
        }

        private static void RestoreUsesTheTicketWithoutSpendingADraw(Roster roster)
        {
            var deck = new Deck(roster, -31);
            var control = new Deck(roster, -31);
            var otherRoom = new Deck(roster, 107);
            var bag = new SortedSet<string>(StringComparer.Ordinal);
            string previous = "", history = "";
            for (int i = 0; i < 24; ++i)
            {
                if (bag.Count == 0) bag.UnionWith(Keys);
                int players = 1 + i % 4;
                Shift original = deck.Draw(players);
                Check.Eq(control.Draw(players).Ticket, original.Ticket, "restore spent a draw");
                string expected = string.Join("|", "0.2", "-31", string.Join(",", bag), previous, history,
                    original.Key, original.Gear, players.ToString());
                Check.Eq(expected, original.Ticket, "ticket must contain pre-draw state");
                CompareShift(original, deck.Restore(original.Ticket));
                CompareShift(original, otherRoom.Restore(original.Ticket));
                bag.Remove(original.Key);
                previous = original.Hazard;
                history += original.Gear;
                if (history.Length > 2) history = history.Substring(1);
            }
            Shift direct = roster.Create("W2", "K", 2);
            CompareShift(direct, otherRoom.Restore(direct.Ticket));
            const string chosen = "0.2|42|T1,T2,W2|M|PP|T1|K|3";
            Check.Eq("T1", otherRoom.Restore(chosen).Key);
            Check.Eq("T2", otherRoom.Restore(chosen.Replace("|T1|", "|T2|")).Key);
            var safeDeck = new Deck(Roster.LoadOrPractice(null), 6);
            Shift practice = safeDeck.Draw(4);
            CompareShift(practice, safeDeck.Restore(practice.Ticket));
            Reject<FormatException>(() => otherRoom.Restore(practice.Ticket), "practice on a healthy roster");
            Reject<FormatException>(() => safeDeck.Restore(direct.Ticket), "formal ticket on fallback roster");
            Check.Eq(new Deck(roster, 107).Draw(2).Ticket, otherRoom.Draw(2).Ticket, "replay advanced another room");
            Console.WriteLine("Replayed 24 draws in both rooms without spending a draw");
        }

        private static void CompareShift(Shift original, Shift replay)
        {
            Check.Eq(original.Key, replay.Key);
            Check.Eq(original.Hazard, replay.Hazard);
            Check.Eq(original.Gear, replay.Gear);
            Check.Eq(original.Players, replay.Players);
            Check.Eq(original.Revision, replay.Revision);
            Check.Eq(original.Practice, replay.Practice);
            Check.Eq(string.Join(",", original.Ids), string.Join(",", replay.Ids));
            Check.Eq(original.Ticket, replay.Ticket);
        }

        private static void RejectBrokenOrImpossibleTickets(string csv)
        {
            var deck = new Deck(Roster.Parse(csv), 3);
            string[] bad = {
                null, "", "0.2|1", "0.2|42|T1,T2,W2|M|PP|T2|K|3|",
                "0.3|42|T1,T2,W2|M|PP|T1|K|3",    // other version
                "0.2|x|T1,T2,W2|M|PP|T1|K|3",     // bad seed
                "0.2|42|T1,T2,W2|M|PP|T1|K|5",   // player count
                "0.2|42|T1,T2,W2|M|PP|T1|K|03",  // noncanonical count
                "0.2|42|W2,T2,T1|M|PP|T1|K|3",   // unsorted bag
                "0.2|42|T1,T2,W2|M|PP|T1|P|3",   // third P
                "0.2|42|T1,T2,W2|M|PP|T1|X|3",   // unknown gear
                "0.2|42|T1,T2,W2|M|PK|W2|K|3",   // leaves adjacent trains
                "0.2|42|T1,T2,W2|M|PP|W1|K|3",   // key already consumed
                "0.2|42|T1,T2,W2|M|PP|W3|K|3",   // key not released
                "0.2|42|T1,T2,W2|M|PX|T1|K|3",   // bad history
                "0.2|42|T1,T2,W2|M|P|T1|K|3",    // insufficient history
                "0.2|42|T1,T2,W2|X|PP|T1|K|3",   // bad previous event
                "0.2|42|T1,T2,W2|W|PP|T1|K|3",   // cannot finish prefix M,M,W
                "0.2|42|T1,T2,W2||PP|T1|K|3",    // missing prior event
                "0.2|42|T1,T1,W2|M|PP|T1|K|3",   // duplicated key
                "0.2|42|T1,T2,W3|M|PP|T1|K|3",   // unknown key in bag
                "0.2|42||M|PP|T1|K|3",           // empty bag
                "0.2|42|M1,M2,T1,T2,W1,W2|M|PK|M2|P|3" // refill repeats event
            };
            foreach (string ticket in bad)
                Reject<FormatException>(() => deck.Restore(ticket), "broken ticket " + ticket);
            var updated = new Deck(Roster.Parse(csv, "0.2-test1"), 3);
            string old = deck.Draw(1).Ticket;
            Reject<FormatException>(() => updated.Restore(old), "old ticket with new revision");
            Check.Eq(new Deck(Roster.Parse(csv), 3).Draw(1).Ticket, old, "bad ticket consumed a draw");
            Console.WriteLine("Rejected {0} malformed or impossible tickets", bad.Length);
        }
    }
}
