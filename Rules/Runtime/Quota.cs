using System;

namespace OffDuty.Rules
{
    public sealed class Quota
    {
        private static readonly Quota[] ByPlayerCount =
        {
            new Quota(4, 3, 180),
            new Quota(5, 4, 145),
            new Quota(6, 5, 120),
            new Quota(7, 6, 105)
        };

        public readonly int Total;
        public readonly int Need;
        public readonly int LimitTicks;

        private Quota(int total, int need, int seconds)
        {
            Total = total;
            Need = need;
            LimitTicks = seconds * 50;
        }

        public static Quota For(int players)
        {
            if (players < 1 || players > ByPlayerCount.Length)
                throw new ArgumentOutOfRangeException("players");
            return ByPlayerCount[players - 1];
        }

        internal static Quota Custom(int total, int need, int seconds)
        {
            if (total < 1 || total > 7) throw new ArgumentOutOfRangeException("total");
            if (need < 1 || need > total) throw new ArgumentOutOfRangeException("need");
            if (seconds < 10) throw new ArgumentOutOfRangeException("seconds");
            return new Quota(total, need, seconds);
        }
    }
}
