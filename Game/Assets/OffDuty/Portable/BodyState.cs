using OffDuty.Rules;

namespace OffDuty.Play
{
    // Value copies for renderers and observers. No reference to simulation buffers escapes.
    public struct Interaction
    {
        public string Target { get; internal set; }
        public string Prompt { get; internal set; }
        public HandAction Hand { get; internal set; }
        public int Seat { get; internal set; }
        public string UseTarget { get; internal set; }
        public bool AtPanel { get; internal set; }
        public bool CanRecover { get; internal set; }
        public bool Stamping { get; internal set; }
        public bool AtLift { get; internal set; }
    }

    public struct PlayerBody
    {
        public int Floor { get; internal set; }
        public int RideTicks { get; internal set; }
        public string LiftReason { get; internal set; }
        public PlanPoint Position { get; internal set; }
        public PlanPoint Velocity { get; internal set; }
        public double Yaw { get; internal set; }
        public double Pitch { get; internal set; }
        public int RecoveryTicks { get; internal set; }
        public Interaction Focus { get; internal set; }
    }

    public struct PassengerBody
    {
        public int Floor { get; internal set; }
        public string Id { get; internal set; }
        public bool Active { get; internal set; }
        public PlanPoint Position { get; internal set; }
        public PlanPoint Velocity { get; internal set; }
        public double Yaw { get; internal set; }
        // A stopped rider stays seated until caught, recalled or stamped.
        // Yaw and Velocity are the actual heading and planar speed of the chair.
        public int SlideTick { get; internal set; }
        public double SlideMetres { get; internal set; }
        public Trait Trait { get; internal set; }
        public int TraitAt { get; internal set; }
        public int RailAt { get; internal set; }
        public Detour Detour { get; internal set; }
        public int DetourUntil { get; internal set; }
        public int TossTicks { get; internal set; }
        public bool Airborne { get { return TossTicks > 0; } }
        public bool Showing(int tick)
        {
            return Active && TraitAt > 0 && tick - TraitAt < OfficeComedy.Display(Trait);
        }
        public bool OnChair { get { return SlideTick > 0; } }
        public bool Rolling { get { return OnChair && Velocity.Length > 0; } }
        internal int SlideSlot { get; set; }

        internal PassengerSample Sample(bool external = false)
        {
            return new PassengerSample(Id, Position.X, Position.Y, Velocity.Length, external, Floor);
        }
    }

    public struct CartBody
    {
        public int Floor { get; internal set; }
        public bool Riding { get; internal set; }
        public const double HandleOffset = .645;
        public const double TrailOffset = 1.16;
        public PlanPoint Position { get; internal set; }
        public PlanPoint Velocity { get; internal set; }
        public double Yaw { get; internal set; }
        public double YawRate { get; internal set; }
        // Signed heading impulse from a chair on this step only.
        public double Nudge { get; internal set; }
        public double Speed { get; internal set; }
        // A collision can translate the body without changing the drive speed.
        internal double RuleSpeed { get; set; }
        public int RecoveryCooldown { get; internal set; }
        public PlanPoint Handle { get { return Position - PlanPoint.Forward(Yaw) * HandleOffset; } }
        public PlanPoint Trail { get { return Position - PlanPoint.Forward(Yaw) * TrailOffset; } }

        public PlanPoint Seat(int index)
        {
            double side = index == 0 ? -1 : 1;
            return Position + PlanPoint.Right(Yaw) * (.235 * side) - PlanPoint.Forward(Yaw) * (.18 * side);
        }
    }
}
