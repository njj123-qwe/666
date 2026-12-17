using System;
using System.IO;
using System.Linq;
using System.Text;

namespace OffDuty.Rules.Tests
{
    internal static class UpdateCase
    {
        private const string Source = "../../Rules/Content/shifts.csv";
        private const string Candidate = "../../qa/fixtures/shifts-alt.csv";
        private const string Revision = "0.2-test1";
        private const string Before = "W2,A,D,B,C,W";
        private const string After = "W3,A,E,B,C,W";

        private static string Read(string path)
        {
            return new UTF8Encoding(false, true).GetString(File.ReadAllBytes(path));
        }

        public static void Run()
        {
            string original = Read(Source), revised = Read(Candidate);
            Check.Eq(original.Replace(Before, After), revised, "only the W2 row changes");
            var old = Roster.Parse(original);
            var next = Roster.Parse(revised, Revision);
            Check.Eq(6, next.Count);
            MinimumDeliveries(old, next);
            HistoricalTickets(old, next);
            InvalidCopiesUsePractice(revised);
            Reject(() => Roster.Parse(revised), "W3 in the 0.2 release");
            Reject(() => Roster.Parse(original.Replace(Before, "W2,A,E,B,C,W"), Revision),
                "reusing W2 for another layout under a new revision");
            Check.Eq(original, Read(Source), "release changed during rehearsal");
            Console.WriteLine("0.2 unchanged, W2 keeps its original meaning in a later revision");
        }

        private static void MinimumDeliveries(Roster old, Roster next)
        {
            int openings = 0, wins = 0, affected = 0, changed = 0, unchanged = 0;
            foreach (string key in next.Keys)
            foreach (string gear in new[] { "P", "K" })
            for (int players = 1; players <= 4; ++players)
            {
                var previous = old.Create(key == "W3" ? "W2" : key, gear, players);
                var current = next.Create(key, gear, players);
                string[] was = previous.Ids, now = current.Ids;
                string context = key + "-" + gear + "-" + players;
                Check.Eq(Revision, current.Revision, context);
                Check.Eq(previous.Hazard, current.Hazard, context);
                Check.Eq(gear, current.Gear, context);
                Check.Eq(players + 3, now.Length, context);
                Check.Eq(key == "W3" ? "AEBC" + "N1N2N3".Substring(0, 2 * (players - 1))
                    : string.Concat(was), string.Concat(now), context);
                ++openings;
                for (int omit = 0; omit < now.Length; ++omit)
                {
                    var score = new Score(now, Quota.For(players).Need);
                    string[] delivered = now.Where(id => id != now[omit]).ToArray();
                    if (key == "W3")
                    {
                        ++affected;
                        var earlier = was.Where(id => id != was[omit]);
                        bool same = earlier.SequenceEqual(delivered);
                        Check.Eq(omit == 1, same, "only skipping the pantry keeps the list " + context);
                        if (same) ++unchanged;
                        else ++changed;
                        Check.Eq(false, score.Stamp("D"), "off-shift passenger " + context);
                    }
                    foreach (string id in delivered)
                    {
                        Check.Eq(false, score.Passed, "one short " + context);
                        Check.Eq(true, score.Stamp(id), context);
                        Check.Eq(false, score.Stamp(id), "duplicate " + context);
                    }
                    Check.Eq(players + 2, score.Count, context);
                    Check.Eq(true, score.Passed, context + " skipped " + now[omit]);
                    Check.Eq(false, score.AllHome, context);
                    ++wins;
                }
            }
            Check.Eq(48, openings);
            Check.Eq(264, wins);
            Check.Eq(44, affected);
            Check.Eq(36, changed);
            Check.Eq(8, unchanged);
            Console.WriteLine("{0} shifts, {1} openings, {2} minimum wins, W3 {3} lists ({4} changed, {5} kept)",
                next.Count, openings, wins, affected, changed, unchanged);
        }

        private static void HistoricalTickets(Roster old, Roster next)
        {
            const string earlier = "0.2|42|M1,M2,T1,T2,W1,W2|||W2|K|2";
            var update = new Deck(next, 72);
            var original = new Deck(old, 72);
            Check.Eq("ADBCN1", string.Concat(original.Restore(earlier).Ids));
            Reject(() => update.Restore(earlier), "old ticket in new room");
            Reject(() => update.Restore(earlier.Replace("0.2|", Revision + "|")), "relabelled W2 ticket");
            string later = next.Create("W3", "P", 4).Ticket;
            Check.Eq("AEBCN1N2N3", string.Concat(update.Restore(later).Ids));
            Reject(() => original.Restore(later), "new ticket in old room");
            var restored = new Deck(Roster.Parse(Read(Source)), 72);
            var shift = restored.Restore(earlier);
            Check.Eq("W2", shift.Key);
            Check.Eq("K", shift.Gear);
            Check.Eq("ADBCN1", string.Concat(shift.Ids));
            Check.Eq(earlier, shift.Ticket);
            var control = new Deck(old, 72);
            for (int draw = 0; draw < 12; ++draw)
            {
                var expected = control.Draw(2);
                Check.Eq(expected.Ticket, original.Draw(2).Ticket, "old room bag");
                Check.Eq(expected.Ticket, restored.Draw(2).Ticket, "rollback bag");
                Check.Eq(expected.Ticket.Replace("0.2|", Revision + "|").Replace("W2", "W3"),
                    update.Draw(2).Ticket, "revision must not spend an extra draw");
            }
            Console.WriteLine("W2 ticket restored before/after, cross-version tickets rejected, two bags preserved");
        }

        private static void InvalidCopiesUsePractice(string csv)
        {
            string[] broken = {
                csv.Replace(After, "W3,A,E,E,C,W"), csv.Replace(After, "W1,A,E,B,C,W"),
                csv.Replace(After + "\n", ""), csv.Replace(After, "W3,A,X,B,C,W"),
                csv.Replace(After, "W3,A,E,B,C,T"), "\ufeff" + csv, null
            };
            foreach (string text in broken)
            {
                Reject(() => Roster.Parse(text, Revision), "broken candidate");
                var fallback = new Deck(Roster.LoadOrPractice(text, Revision), 4).Draw(1);
                Check.Eq(true, fallback.Practice);
                Check.Eq(false, fallback.Recordable);
                Check.Eq("ABCD", string.Concat(fallback.Ids));
                Check.Eq("P", fallback.Gear);
                Check.Eq("", fallback.Hazard);
                var valid = new Deck(Roster.LoadOrPractice(csv, Revision), 4).Draw(1);
                Check.Eq(false, valid.Practice);
                Check.Eq(Revision, valid.Revision);
                Check.Eq(true, valid.Recordable);
            }
            Console.WriteLine("{0} damaged copies rejected, solo practice then valid opening each time", broken.Length);
        }

        private static void Reject(Action operation, string failure)
        {
            try { operation(); }
            catch (FormatException) { return; }
            throw new Exception("Accepted " + failure);
        }
    }
}
