using System;
using System.Collections.Generic;

namespace OffDuty.Play
{
    // Cached static visibility graph between padded obstacle corners for one FloorMap.
    // FloorMap instances are immutable; unlocking a side door creates a new FloorMap
    // which lazily builds its own cache on first path query.
    internal sealed class WalkGraph
    {
        internal const double Radius = OfficeLayout.PassengerRadius;
        internal const double Pad = Radius + .03;
        internal readonly PlanPoint[] Corners;
        internal readonly int[] Offsets;
        internal readonly int[] Neighbors;
        internal readonly double[] Weights;

        private WalkGraph(PlanPoint[] corners, int[] offsets, int[] neighbors, double[] weights)
        {
            Corners = corners;
            Offsets = offsets;
            Neighbors = neighbors;
            Weights = weights;
        }

        internal static WalkGraph Build(FloorMap map)
        {
            var list = new List<PlanPoint>(map.Blocks.Count * 4);
            for (int i = 0; i < map.Blocks.Count; ++i)
            {
                var b = map.Blocks[i];
                Add(map, list, b.MinX - Pad, b.MinY - Pad);
                Add(map, list, b.MinX - Pad, b.MaxY + Pad);
                Add(map, list, b.MaxX + Pad, b.MinY - Pad);
                Add(map, list, b.MaxX + Pad, b.MaxY + Pad);
            }
            var corners = list.ToArray();
            int n = corners.Length;
            var adj = new List<int>[n];
            var dists = new List<double>[n];
            for (int i = 0; i < n; ++i)
            {
                adj[i] = new List<int>();
                dists[i] = new List<double>();
            }
            int edgeCount = 0;
            for (int a = 0; a < n; ++a)
            {
                var pa = corners[a];
                for (int b = a + 1; b < n; ++b)
                {
                    if (!map.CanPass(pa, corners[b], Radius)) continue;
                    double d = pa.DistanceTo(corners[b]);
                    adj[a].Add(b);
                    dists[a].Add(d);
                    adj[b].Add(a);
                    dists[b].Add(d);
                    edgeCount += 2;
                }
            }
            var offsets = new int[n + 1];
            var neighbors = new int[edgeCount];
            var weights = new double[edgeCount];
            int cursor = 0;
            for (int i = 0; i < n; ++i)
            {
                offsets[i] = cursor;
                var a = adj[i];
                var d = dists[i];
                for (int j = 0; j < a.Count; ++j)
                {
                    neighbors[cursor] = a[j];
                    weights[cursor] = d[j];
                    ++cursor;
                }
            }
            offsets[n] = cursor;
            return new WalkGraph(corners, offsets, neighbors, weights);
        }

        private static void Add(FloorMap map, List<PlanPoint> nodes, double x, double y)
        {
            var point = new PlanPoint(x, y);
            if (map.CanStand(point, Radius)) nodes.Add(point);
        }
    }

    // One route is built when the phone actually wins or a pursuer turns a corner.
    // Corner-to-corner visibility is cached on FloorMap; each query only connects
    // start/home and runs Dijkstra over the cached graph.
    internal sealed class WalkHome
    {
        private const double Radius = WalkGraph.Radius;
        private readonly FloorMap map;
        private readonly Stack<PlanPoint> turns = new Stack<PlanPoint>();

        internal WalkHome(PlanPoint start, PlanPoint home, FloorMap map)
        {
            this.map = map;
            if (map.CanPass(start, home, Radius)) { turns.Push(home); return; }
            var graph = map.GetWalkGraph();
            var corners = graph.Corners;
            var offsets = graph.Offsets;
            var neighbors = graph.Neighbors;
            var weights = graph.Weights;
            int cornerCount = corners.Length;
            int nodeCount = cornerCount + 2;
            var costs = new double[nodeCount];
            var visited = new bool[nodeCount];
            var parent = new int[nodeCount];
            for (int i = 1; i < nodeCount; ++i) costs[i] = double.PositiveInfinity;
            visited[0] = true;
            for (int c = 0; c < cornerCount; ++c)
            {
                if (!map.CanPass(start, corners[c], Radius)) continue;
                costs[c + 2] = start.DistanceTo(corners[c]);
                parent[c + 2] = 0;
            }
            for (int step = 1; step < nodeCount; ++step)
            {
                int next = -1;
                double best = double.PositiveInfinity;
                for (int j = 1; j < nodeCount; ++j)
                {
                    if (!visited[j] && costs[j] < best)
                    {
                        best = costs[j];
                        next = j;
                    }
                }
                if (next < 0) return;
                if (next == 1) break;
                visited[next] = true;
                int ci = next - 2;
                double toHome = best + corners[ci].DistanceTo(home);
                if (toHome < costs[1] && map.CanPass(corners[ci], home, Radius))
                {
                    costs[1] = toHome;
                    parent[1] = next;
                }
                int end = offsets[ci + 1];
                for (int e = offsets[ci]; e < end; ++e)
                {
                    int nb = neighbors[e] + 2;
                    if (visited[nb]) continue;
                    double cost = best + weights[e];
                    if (cost < costs[nb])
                    {
                        costs[nb] = cost;
                        parent[nb] = next;
                    }
                }
            }
            if (double.IsInfinity(costs[1])) return;
            for (int i = 1; i != 0; i = parent[i])
                turns.Push(i == 1 ? home : corners[i - 2]);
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
    }
}
