using OffDuty.Rules;

namespace OffDuty.Play
{
    public static class WaxLane
    {
        public const double West = 12.8, East = 19.6, North = 7, South = 9;
        public static readonly PlanPoint Center = new PlanPoint((West + East) / 2, (North + South) / 2);

        public static bool Affects(IncidentState incident, PlanPoint board, int floor = 0, int incidentFloor = 0)
        {
            return floor == incidentFloor && incident.Effect == Effect.Wax &&
                board.X >= West && board.X <= East && board.Y >= North && board.Y <= South;
        }
    }
}
