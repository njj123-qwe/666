using System;

namespace OffDuty.Desktop
{
    // One 20 ms simulation quantum. Keep sub-frame remainder for interpolation only.
    public sealed class FrameClock
    {
        private const long Quantum = TimeSpan.TicksPerSecond / 50;
        private long remainder;

        public int Advance(TimeSpan elapsed)
        {
            remainder += Math.Max(0, Math.Min(elapsed.Ticks, 5 * Quantum));
            int steps = (int)(remainder / Quantum);
            remainder %= Quantum;
            return steps;
        }

        public double Fraction { get { return (double)remainder / Quantum; } }
        public void Reset() { remainder = 0; }
    }
}
