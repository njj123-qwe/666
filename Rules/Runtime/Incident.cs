namespace OffDuty.Rules
{
    public enum IncidentPhase { Idle, Warning, Active, Cancelled, Returned, Done }
    public enum Effect { None, Return, Wax, Train, Cancelled, Done }

    public sealed class Incident
    {
        public const int WarningTicks = 200;
        public const int WaxTicks = 400;
        public const int TrainTicks = 300;
        private readonly string hazard;

        public string Target { get; private set; }
        public IncidentPhase Phase { get; private set; }
        public int StartTick { get; private set; }

        public Incident(string hazard)
        {
            this.hazard = hazard;
        }

        // The host submits eligible passengers in slot and passenger order.
        public bool TryStart(int tick, string passenger, double distance, bool seated, bool playerCaused)
        {
            if (Phase != IncidentPhase.Idle || !playerCaused) return false;
            if (hazard != "M" && hazard != "W" && hazard != "T") return false;
            bool moved = distance >= 2 && !double.IsInfinity(distance);
            if (string.IsNullOrEmpty(passenger) || (!seated && !moved)) return false;
            Target = passenger;
            StartTick = tick;
            Phase = IncidentPhase.Warning;
            return true;
        }

        // The host resolves delivery of Target and interaction range before this call.
        // Wax and Train apply each active tick. Terminal effects are emitted once.
        public Effect Advance(int tick, bool stamped, bool interacted)
        {
            if (Phase != IncidentPhase.Warning && Phase != IncidentPhase.Active) return Effect.None;
            if (tick < StartTick) return Effect.None;
            int elapsed = tick - StartTick;
            if (hazard == "M")
            {
                if (stamped || (interacted && elapsed <= WarningTicks)) return Cancel();
                if (elapsed < WarningTicks) return Effect.None;
                Phase = IncidentPhase.Returned;
                return Effect.Return;
            }

            if (elapsed < WarningTicks) return Effect.None;
            int duration = hazard == "W" ? WaxTicks : TrainTicks;
            if (elapsed >= WarningTicks + duration)
            {
                Phase = IncidentPhase.Done;
                return Effect.Done;
            }
            if (hazard == "T" && interacted) return Cancel();
            Phase = IncidentPhase.Active;
            return hazard == "W" ? Effect.Wax : Effect.Train;
        }

        private Effect Cancel()
        {
            Phase = IncidentPhase.Cancelled;
            return Effect.Cancelled;
        }
    }
}
