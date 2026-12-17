using System;
using System.Collections.Generic;

namespace OffDuty.Play
{
    // One route is built when the phone actually wins. Link visible, padded
    // furniture corners once, then walk the shortest route in ordinary steps.
    internal sealed class WalkHome
    {
        private const double Radius = OfficeLayout.PassengerRadius;
        private readonly FloorMap map;
        private readonly Stack<PlanPoint> turns = new Stack<PlanPoint>();

        internal WalkHome(PlanPoint start, PlanPoint home, FloorMap map)
        {
            this.map = map;
            if (map.CanPass(start, home, Radius)) { turns.Push(home); return; }
            var nodes = new List<PlanPoint> { start, home };
            const double pad = Radius + .03;
            foreach (var b in map.Blocks)
            {
                Add(nodes, b.MinX - pad, b.MinY - pad);
                Add(nodes, b.MinX - pad, b.MaxY + pad);
                Add(nodes, b.MaxX + pad, b.MinY - pad);
                Add(nodes, b.MaxX + pad, b.MaxY + pad);
            }
            var costs = new double[nodes.Count];
            var visited = new bool[nodes.Count];
            var parent = new int[nodes.Count];
            for (int i = 1; i < costs.Length; ++i) costs[i] = double.PositiveInfinity;
            for (int i = 0; i < nodes.Count; ++i)
            {
                int next = -1;
                for (int j = 0; j < nodes.Count; ++j)
                    if (!visited[j] && (next < 0 || costs[j] < costs[next])) next = j;
                if (double.IsInfinity(costs[next])) return;
                if (next == 1) break;
                visited[next] = true;
                for (int j = 0; j < nodes.Count; ++j)
                {
                    if (visited[j]) continue;
                    double cost = costs[next] + nodes[next].DistanceTo(nodes[j]);
                    if (cost >= costs[j] || !map.CanPass(nodes[next], nodes[j], Radius)) continue;
                    costs[j] = cost;
                    parent[j] = next;
                }
            }
            for (int i = 1; i != 0; i = parent[i]) turns.Push(nodes[i]);
        }

        internal bool Next(PlanPoint from, out PlanPoint target)
        {
            while (turns.Count > 0 && from.DistanceTo(turns.Peek()) < .0001) turns.Pop();
            target = turns.Count > 0 ? turns.Peek() : from;
            return turns.Count != 0;
        }

        internal void Step(ref PassengerBody rider)
        {
            if (turns.Count == 0) return;
            var target = turns.Peek();
            var delta = target - rider.Position;
            rider.Yaw = Math.Atan2(delta.X, -delta.Y);
            rider.Position = GroundMotion.Slide(rider.Position,
                GroundMotion.Limit(delta, 3.6 * GroundMotion.Step), Radius, map);
            if (rider.Position.DistanceTo(target) < 1e-6) turns.Pop();
        }

        private void Add(List<PlanPoint> nodes, double x, double y)
        {
            var point = new PlanPoint(x, y);
            if (map.CanStand(point, Radius)) nodes.Add(point);
        }
    }
}
