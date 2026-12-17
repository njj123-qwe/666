using OffDuty.Rules;

namespace OffDuty.Play
{
    public enum ToyPhase { Idle, Warning, Active }

    // Direction is the arrow on the floor, in world metres. The motion system
    // decides how much of the incoming velocity each kind carries through.
    public struct ToyPad
    {
        public readonly ToyKind Kind;
        public readonly int Variant;
        public readonly PlanPoint Direction;
        public readonly FloorBlock Area;
        public PlanPoint Center { get { return Area.Center; } }

        internal ToyPad(ToyKind kind, int variant, PlanPoint center, PlanPoint direction)
        {
            Kind = kind;
            Variant = variant;
            Direction = direction;
            Area = new FloorBlock(BlockKind.Toy, center.X - 1.15, center.Y - 1.05,
                center.X + 1.15, center.Y + 1.05, 0);
        }

        public bool Contains(PlanPoint p) { return Area.Contains(p); }

        // Physics, paper strips and the map use the same published 50 Hz clock.
        // A gust always follows a visible 0.8 s warning. No clock per viewer.
        public const int FanCycle = 180;
        private const int WarnAt = 80, BlowAt = 120;
        public ToyPhase Phase(int tick)
        {
            if (Kind != ToyKind.Fan) return ToyPhase.Active;
            int step = tick % FanCycle;
            return step < WarnAt ? ToyPhase.Idle : step < BlowAt ? ToyPhase.Warning : ToyPhase.Active;
        }

        public int PhaseTicks(int tick)
        {
            if (Kind != ToyKind.Fan) return 0;
            int step = tick % FanCycle;
            return (step < WarnAt ? WarnAt : step < BlowAt ? BlowAt : FanCycle) - step;
        }
    }
}
