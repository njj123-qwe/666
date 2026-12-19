using System;
using System.Text;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Evaluates Green-Exit "Door Slam Betrayal" on multiplayer clock-out:
    // crewmates inside the 1F Green Exit zone escape cleanly while stragglers
    // locked outside are branded "Left Behind (996 Overtime)" on the Results board.
    public struct ExitBetrayal
    {
        public int EscapedMask, AbandonedMask, EscapedCount, AbandonedCount;

        public bool Happened { get { return EscapedMask != 0 && AbandonedMask != 0; } }
        public bool IsAbandoned(int slot) { return slot >= 0 && (AbandonedMask & (1 << slot)) != 0; }
        public bool IsDoorSlammer(int slot) { return Happened && slot >= 0 && (EscapedMask & (1 << slot)) != 0; }

        public static bool InGreenExit(PlayerBody p)
        {
            return p.Floor == 0 && p.RideTicks == 0 &&
                p.Position.Y <= 5.5 && p.Position.X >= 7.4 && p.Position.X <= 16.6;
        }

        public static int CountOutside(Snapshot state, PlayerBody[] people)
        {
            if (state == null || people == null || state.Connected.Count < 2) return 0;
            int outside = 0;
            foreach (int slot in state.Connected)
                if (slot >= 0 && slot < people.Length && !InGreenExit(people[slot])) ++outside;
            return outside;
        }

        public static ExitBetrayal Evaluate(Snapshot state, PlayerBody[] people)
        {
            var r = default(ExitBetrayal);
            if (state == null || people == null || !state.Passed ||
                state.Reason != RoundEnd.ClockOut || state.Connected.Count < 2)
                return r;
            foreach (int slot in state.Connected)
            {
                if (slot < 0 || slot >= people.Length) continue;
                if (InGreenExit(people[slot]))
                {
                    r.EscapedMask |= 1 << slot;
                    ++r.EscapedCount;
                }
                else
                {
                    r.AbandonedMask |= 1 << slot;
                    ++r.AbandonedCount;
                }
            }
            return r;
        }

        public static string FormatCrewList(int mask)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 4; ++i)
            {
                if ((mask & (1 << i)) == 0) continue;
                if (sb.Length > 0) sb.Append('/');
                sb.Append('P').Append(i + 1);
            }
            return sb.ToString();
        }
    }
}
