using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Geometry belongs to the floor, never to the viewer. Coordinates are local
    // metres: east = +X, south = +Y. Trigger footprints are not solid blocks.
    public sealed class FloorMap
    {
        public readonly int Number, Layout;
        public readonly AnnexPlan Annex;
        public readonly bool IsTower, SideOpen;
        public readonly double MinX, MinY, MaxX, MaxY;
        public double Width { get { return MaxX - MinX; } }
        public double Depth { get { return MaxY - MinY; } }
        public readonly ReadOnlyCollection<FloorBlock> Blocks;
        public readonly ReadOnlyCollection<PlanPoint> Stations, Signs;
        public readonly ReadOnlyCollection<ToyPad> Toys;
        public readonly FloorBlock Landmark, BlueLift;
        public readonly PlanPoint BlueArrival;
        public readonly FloorBlock Delivery = OfficeLayout.Delivery;
        public readonly FloorBlock Wax = new FloorBlock(BlockKind.Wax,
            WaxLane.West, WaxLane.North, WaxLane.East, WaxLane.South, 0);
        public readonly PlanPoint TrainStart = new PlanPoint(TrainCourse.StartX, TrainCourse.LaneY);
        public readonly PlanPoint TrainEnd = new PlanPoint(TrainCourse.EndX, TrainCourse.LaneY);
        private WalkGraph walkGraph;

        internal WalkGraph GetWalkGraph()
        {
            var cached = Volatile.Read(ref walkGraph);
            if (cached != null) return cached;
            var built = WalkGraph.Build(this);
            return Interlocked.CompareExchange(ref walkGraph, built, null) ?? built;
        }

        internal FloorMap(ReadOnlyCollection<FloorBlock> classic)
        {
            Number = 16;
            MaxX = OfficeLayout.Width;
            MaxY = OfficeLayout.Depth;
            Blocks = classic;
            var stations = new List<PlanPoint>();
            for (int i = 0; i < 7; ++i) stations.Add(OfficeLayout.PassengerStart(i));
            Stations = stations.AsReadOnly();
            Signs = new List<PlanPoint>().AsReadOnly();
            Toys = new List<ToyPad>().AsReadOnly();
        }

        internal FloorMap(TowerFloor floor, IEnumerable<FloorBlock> solids, IEnumerable<PlanPoint> stations,
            IEnumerable<ToyPad> toys, IEnumerable<PlanPoint> signs, bool approved = false)
        {
            IsTower = true;
            SideOpen = approved;
            Number = floor.Number;
            Annex = new AnnexPlan(floor);
            Layout = floor.Layout;
            MinX = DepartmentLayout.West;
            MaxX = DepartmentLayout.East;
            MaxY = DepartmentLayout.South;
            Blocks = new List<FloorBlock>(solids).AsReadOnly();
            Stations = new List<PlanPoint>(stations).AsReadOnly();
            Signs = new List<PlanPoint>(signs).AsReadOnly();
            Toys = new List<ToyPad>(toys).AsReadOnly();
            BlueLift = DepartmentLayout.Blue;
            // Cart points south. Its driver fits behind the handle, facing the hall.
            BlueArrival = new PlanPoint(BlueLift.Center.X, BlueLift.MaxY - .65);
            foreach (var block in Blocks)
                if (block.Kind == BlockKind.Landmark) Landmark = block;
        }

        public bool CanStand(PlanPoint center, double radius) { return CanPass(center, center, radius); }
        public bool Visible(PlanPoint from, PlanPoint to) { return CanPass(from, to, 0); }

        public bool CanPass(PlanPoint from, PlanPoint to, double radius)
        {
            if (!(radius >= 0) || !Inside(from, radius) || !Inside(to, radius)) return false;
            for (int i = 0; i < Blocks.Count; ++i)
                if (Blocks[i].IntersectsSweep(from, to, radius)) return false;
            return true;
        }

        // Airborne tosses and thrown gadgets clear low furniture (Height <= clearanceHeight)
        // while still colliding with full-height walls, lifts, and tall partitions.
        public bool CanPassHigh(PlanPoint from, PlanPoint to, double radius, double clearanceHeight)
        {
            if (!(radius >= 0) || !Inside(from, radius) || !Inside(to, radius)) return false;
            for (int i = 0; i < Blocks.Count; ++i)
            {
                var b = Blocks[i];
                if (b.Height > 0 && b.Height <= clearanceHeight &&
                    b.Kind != BlockKind.Wall && b.Kind != BlockKind.LiftWall && b.Kind != BlockKind.BlueLift)
                    continue;
                if (b.IntersectsSweep(from, to, radius)) return false;
            }
            return true;
        }

        private bool Inside(PlanPoint p, double radius)
        {
            return p.X > MinX + radius && p.X < MaxX - radius &&
                   p.Y > MinY + radius && p.Y < MaxY - radius;
        }
    }
}
