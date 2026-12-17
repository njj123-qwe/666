namespace OffDuty.Net
{
    // A Q press has no aim dependency. Stamp it at host receipt, even when
    // earlier movement is buffered. The rules decide whether that step counts.
    internal sealed class EndVote
    {
        private readonly int[] cancelledAt = new int[4];

        internal void Cancel(int slot, int tick)
        {
            if (slot > 0 && slot < cancelledAt.Length && tick > 0) cancelledAt[slot] = tick;
        }

        internal bool Take(int slot, int tick)
        {
            bool pressed = cancelledAt[slot] == tick;
            cancelledAt[slot] = 0;
            return pressed;
        }
    }
}
