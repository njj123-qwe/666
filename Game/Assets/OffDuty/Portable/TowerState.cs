using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One immutable, shared directory. Reuse it until a visit, stamp or incident
    // changes it. Unvisited departments disclose only their head count.
    public sealed class TowerState
    {
        private readonly TowerLayout layout;
        private readonly FloorMap[] known;
        private readonly int[] counts = new int[4];
        private readonly Dictionary<string, int> locations = new Dictionary<string, int>(StringComparer.Ordinal);
        public readonly int VisitedMask, IncidentFloor;
        internal static readonly ReadOnlyCollection<ToyFeedback> NoFeedback = new List<ToyFeedback>().AsReadOnly();
        public readonly ReadOnlyCollection<ToyFeedback> Feedback;

        internal TowerState(TowerLayout layout, int mask, PassengerBody[] riders, string incidentTarget,
            ReadOnlyCollection<ToyFeedback> feedback = null)
            : this(null, mask, null, riders, incidentTarget, feedback)
        {
            this.layout = layout;
            known = new FloorMap[4];
            for (int i = 0; i < 4; ++i) if (Visited(i)) known[i] = layout.For(i);
        }

        // A guest has only the maps the team has opened. Never fabricate a
        // complete TowerLayout or a place/name for an unvisited passenger.
        internal TowerState(FloorMap[] maps, int mask, int[] remaining, PassengerBody[] riders,
            string incidentTarget, ReadOnlyCollection<ToyFeedback> feedback)
        {
            known = maps;
            Feedback = feedback ?? NoFeedback;
            VisitedMask = mask;
            if (remaining != null)
                for (int i = 0; i < counts.Length; ++i)
                    if (!Visited(i)) counts[i] = remaining[i];
            foreach (var rider in riders)
            {
                if (rider.Id == null) continue;
                locations.Add(rider.Id, rider.Floor);
                if (rider.Active) ++counts[rider.Floor];
            }
            IncidentFloor = FloorOf(incidentTarget);
        }

        public bool Visited(int floor) { return floor >= 0 && floor < 4 && (VisitedMask & (1 << floor)) != 0; }
        public int Remaining(int floor) { return counts[floor]; }
        public int Number(int floor) { return Visited(floor) ? Map(floor).Number : 0; }
        public FloorMap Map(int floor)
        {
            if (!Visited(floor)) return null;
            return known[floor];
        }

        internal int FloorOf(string id)
        {
            int floor;
            return id != null && locations.TryGetValue(id, out floor) ? floor : -1;
        }

        internal TowerState Update(int mask, Snapshot state, PassengerBody[] riders,
            ReadOnlyCollection<ToyFeedback> feedback = null)
        {
            bool changed = false;
            for (int i = 0; i < 4; ++i)
                if (Visited(i) && layout.For(i) != known[i]) changed = true;
            if (!changed && mask == VisitedMask && (feedback ?? NoFeedback) == Feedback && state.Stamped.Count == 0 &&
                (IncidentFloor >= 0 || state.Incident.Target == null)) return this;
            return new TowerState(layout, mask, riders, state.Incident.Target, feedback);
        }
    }
}
