using System;

namespace OffDuty.Rules.Tests
{
    internal static class QuotaCase
    {
        public static void Run()
        {
            RejectPlayerCount(0);
            RejectPlayerCount(5);
            int omissions = 0;
            omissions += CheckOmissions(1, new[] { "A", "B", "C", "D" }, 3, 9000);
            omissions += CheckOmissions(2, new[] { "A", "B", "C", "D", "N1" }, 4, 7250);
            omissions += CheckOmissions(3, new[] { "A", "B", "C", "D", "N1", "N2" }, 5, 6000);
            omissions += CheckOmissions(4, new[] { "A", "B", "C", "D", "N1", "N2", "N3" }, 6, 5250);
            Check.Eq(22, omissions);
            OnlyDistinctListedPassengersCount();
            Console.WriteLine("Checked {0} omissions for 1-4 players", omissions);
        }

        private static void RejectPlayerCount(int players)
        {
            try { Quota.For(players); }
            catch (ArgumentOutOfRangeException) { return; }
            throw new Exception("Accepted invalid player count " + players);
        }

        private static int CheckOmissions(int players, string[] ids, int need, int limitTicks)
        {
            var quota = Quota.For(players);
            Check.Eq(ids.Length, quota.Total);
            Check.Eq(need, quota.Need);
            Check.Eq(limitTicks, quota.LimitTicks);

            int checkedOmissions = 0;
            foreach (string skipped in ids)
            {
                string context = players + " players, skipped " + skipped;
                var score = new Score(ids, quota.Need);
                int delivered = 0;
                for (int i = ids.Length - 1; i >= 0; --i)
                {
                    if (ids[i] == skipped) continue;
                    Check.Eq(false, score.Passed, context);
                    Check.Eq(true, score.Stamp(ids[i]), context);
                    delivered++;
                    Check.Eq(delivered, score.Count, context);
                }
                Check.Eq(need, score.Count, context);
                Check.Eq(true, score.Passed, context);
                Check.Eq(false, score.AllHome, context);
                Check.Eq(true, score.Stamp(skipped), context);
                Check.Eq(ids.Length, score.Count, context);
                Check.Eq(true, score.Passed, context);
                Check.Eq(true, score.AllHome, context);
                checkedOmissions++;
            }
            return checkedOmissions;
        }

        private static void OnlyDistinctListedPassengersCount()
        {
            var score = new Score(new[] { "A", "B", "C", "D" }, 2);
            Check.Eq(false, score.Stamp("unknown"));
            Check.Eq(false, score.Stamp("a"));
            Check.Eq(0, score.Count);
            Check.Eq(true, score.Stamp("A"));
            Check.Eq(false, score.Stamp("A"));
            Check.Eq(1, score.Count);
            Check.Eq(false, score.Passed);
            Check.Eq(true, score.Stamp("C"));
            Check.Eq(true, score.Passed);
            Check.Eq(false, score.AllHome);
        }
    }
}
