using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public static class OfficeLayout
    {
        public const double Width = 24, Depth = 16, Ceiling = 3.2;
        public const double PlayerRadius = .31, PassengerRadius = .32;
        public const double CartWidth = .897, CartDepth = 1.357;
        // The turning envelope contains the cart at every heading.
        public static readonly double CartRadius = Math.Sqrt(CartWidth * CartWidth + CartDepth * CartDepth) / 2;
        public static readonly PlanPoint PlayerStart = new PlanPoint(12, 14);
        public static readonly PlanPoint CartStart = new PlanPoint(13.8, 13.8);
        public static readonly PlanPoint LiftCenter = new PlanPoint(12, 1.52);
        public static readonly FloorBlock Delivery = new FloorBlock(BlockKind.Delivery, 10.95, .25, 13.05, 3.3, 2.4);

        public static PlanPoint PassengerStart(int index)
        {
            var slot = SpawnPoint.At(index);
            return new PlanPoint(slot.X, slot.Y);
        }

        public static readonly ReadOnlyCollection<FloorBlock> Blocks = new List<FloorBlock> {
            new FloorBlock(BlockKind.Wall, -.16, 0, 0, Depth, Ceiling),
            new FloorBlock(BlockKind.Wall, Width, 0, Width + .16, Depth, Ceiling),
            new FloorBlock(BlockKind.Wall, -.16, -.16, Width + .16, 0, Ceiling),
            new FloorBlock(BlockKind.Wall, -.16, Depth, Width + .16, Depth + .16, Ceiling),
            new FloorBlock(BlockKind.LiftWall, 10.75, 0, Delivery.MinX, 3.01, 2.68),
            new FloorBlock(BlockKind.LiftWall, Delivery.MaxX, 0, 13.25, 3.01, 2.68),
            new FloorBlock(BlockKind.LiftWall, Delivery.MinX, 0, Delivery.MaxX, .09, 2.58),
            new FloorBlock(BlockKind.Island, 6, 5, 10, 7, 1.33),
            new FloorBlock(BlockKind.Island, 14, 5, 18, 7, 1.33),
            new FloorBlock(BlockKind.Island, 6, 9, 10, 11, 1.33),
            new FloorBlock(BlockKind.Island, 14, 9, 18, 11, 1.33),
            new FloorBlock(BlockKind.Tea, 1, .73, 7.6, 2.73, 1.0),
            new FloorBlock(BlockKind.Workstation, 16.5, .67, 23, 2.27, 1.33),
            new FloorBlock(BlockKind.Print, 1, 12.8, 6.2, 15, 1.1),
            new FloorBlock(BlockKind.Meeting, 17.17, 12.8, 22.87, 15.03, .8)
        }.AsReadOnly();

        public static readonly FloorMap Classic = new FloorMap(Blocks);

        public static bool CanStand(PlanPoint center, double radius) { return Classic.CanStand(center, radius); }
        public static bool Visible(PlanPoint from, PlanPoint to) { return Classic.Visible(from, to); }

        public static bool CanPass(PlanPoint from, PlanPoint to, double radius)
        {
            return Classic.CanPass(from, to, radius);
        }
    }
}
