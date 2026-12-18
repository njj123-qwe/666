using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public sealed class TowerLayout
    {
        private readonly FloorMap[] maps;
        private readonly TowerPlan plan;
        public int FloorCount { get { return maps.Length; } }

        public static TowerLayout Build(TowerPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            return new TowerLayout(plan);
        }

        private TowerLayout(TowerPlan plan)
        {
            this.plan = plan;
            maps = new FloorMap[plan.Floors.Count];
            for (int i = 0; i < maps.Length; ++i)
                maps[i] = DepartmentLayout.Build(plan.Floors[i]);
        }

        public FloorMap For(int floor)
        {
            if (floor < 0 || floor >= maps.Length) throw new ArgumentOutOfRangeException("floor");
            return maps[floor];
        }

        // Replace, never edit, an already published collision map.
        internal void Unlock(int floor)
        {
            if (!maps[floor].SideOpen) maps[floor] = DepartmentLayout.Build(plan.Floors[floor], true);
        }

        public PlanPoint Home(int passengerIndex)
        {
            var place = plan.Places[passengerIndex];
            return For(place.Floor).Stations[place.Station];
        }
    }
}
