using System.Collections.Generic;

namespace OffDuty.Net
{
    // One entry per occupied slot. A replacement bridge shares this inbox.
    // Never rescale the clock, release a hand or change the roster here.
    internal sealed class LeavePolicy
    {
        private readonly int[] due = new int[4];

        internal bool OnLeft(int slot, int tick)
        {
            if (tick <= 0 || slot < 0 || slot >= due.Length || Pending(slot)) return false;
            due[slot] = tick;
            return true;
        }

        internal bool Pending(int slot) { return due[slot] != 0; }

        internal int[] Drain(int tick)
        {
            List<int> leaving = null;
            for (int i = 0; i < due.Length; ++i)
            {
                if (due[i] == 0 || due[i] > tick) continue;
                if (leaving == null) leaving = new List<int>(4);
                leaving.Add(i);
                due[i] = 0;
            }
            return leaving == null ? null : leaving.ToArray();
        }
    }
}
