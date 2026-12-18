using System;
using System.Collections.Generic;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One authored floor at a time. Solid footprints double as the art team's
    // furniture bounds. A partition moves between two bays, never onto a desk.
    internal sealed class DepartmentLayout
    {
        internal const double West = -12, East = 36, South = 36;
        internal static readonly FloorBlock Blue = new FloorBlock(BlockKind.BlueLift, 15.05, .1, 18.55, 3.1, 2.4);
        private readonly List<FloorBlock> blocks = new List<FloorBlock>();
        private readonly List<PlanPoint> stations = new List<PlanPoint> { new PlanPoint(10, 12) };
        private readonly List<PlanPoint> signs = new List<PlanPoint>();

        internal static FloorMap Build(TowerFloor floor, bool approved = false)
        {
            var room = new DepartmentLayout();
            bool a = floor.Layout == 0;
            switch (floor.Number)
            {
                case 1: room.Parking(a); break;
                case 2: room.Warehouse(a); break;
                case 3: room.Canteen(a); break;
                case 8: room.Parcel(a); break;
                case 12: room.Nap(a); break;
                case 16: room.Conference(a); break;
                case 23: room.Studio(a); break;
                case 28: room.Atrium(a); break;
                case 38: room.Garden(a); break;
                case 50: room.Helipad(a); break;
                default: throw new ArgumentOutOfRangeException("floor");
            }

            room.Annex(floor, approved);
            // The first arrow crosses the hall. The second catches it and turns
            // north towards the green lift. Each variant shifts its own target.
            double side = floor.Number == 3 || floor.Number == 12 || floor.Number == 23 ? 1 : -1;
            var main = new PlanPoint(12 - side * (6 - floor.MainVariant), 17.5);
            var second = new PlanPoint(12, 17 + floor.SecondVariant);
            var toys = new[] {
                new ToyPad(floor.MainKind, floor.MainVariant, main, new PlanPoint(side, 0)),
                new ToyPad(floor.SecondKind, floor.SecondVariant, second, new PlanPoint(0, -1)) };
            return new FloorMap(floor, room.blocks, room.stations, toys, room.signs, approved);
        }

        private DepartmentLayout()
        {
            Add(BlockKind.Wall, West - .16, 0, West, South, OfficeLayout.Ceiling);
            Add(BlockKind.Wall, East, 0, East + .16, South, OfficeLayout.Ceiling);
            Add(BlockKind.Wall, West - .16, -.16, East + .16, 0, OfficeLayout.Ceiling);
            Add(BlockKind.Wall, West - .16, South, East + .16, South + .16, OfficeLayout.Ceiling);
            foreach (var b in OfficeLayout.Blocks)
                if (b.Kind == BlockKind.LiftWall) blocks.Add(b);
            Add(BlockKind.LiftWall, Blue.MinX - .2, 0, Blue.MinX, Blue.MaxY, 2.68);
            Add(BlockKind.LiftWall, Blue.MaxX, 0, Blue.MaxX + .2, Blue.MaxY, 2.68);
            Add(BlockKind.LiftWall, Blue.MinX, 0, Blue.MaxX, Blue.MinY, 2.58);

            // Wall-backed prop runs preserve the window walk and all four corners.
            Add(BlockKind.Cabinet, West, 4, West + .45, 11, 1.35);
            Add(BlockKind.Cabinet, East - .45, 16, East, 24, 1.15);
            Add(BlockKind.Cabinet, -3, 0, 5.5, .45, 1.8);
            Add(BlockKind.Cabinet, 22, 0, 28, .45, 1.8);
            Add(BlockKind.Cabinet, 5, South - .45, 19, South, .92);
            signs.Add(new PlanPoint(12, 5));
            signs.Add(new PlanPoint(16.8, 4.5));
        }

        // A loop past the old south windows. The filing stacks conceal a walk-in
        // supply room at one end. The other end has its own sorting islands.
        private void Annex(TowerFloor floor, bool approved)
        {
            double sign = AnnexPlan.Side(floor.Number, floor.Layout);
            double center = 12 + sign * 18;
            double other = 24 - center;
            Add(BlockKind.Archive, center - 5.85, 28, center - 1.94, 28.5, 3.16);
            Add(BlockKind.Archive, center + 1.94, 28, center + 5.85, 28.5, 3.16);
            double wall = center - sign * 5.6;
            if (!approved) Add(BlockKind.Archive, wall - .25, 28.5, wall + .25, South, 3.16);
            else
            {
                Add(BlockKind.Archive, wall - .25, 28.5, wall + .25, 31.95, 3.16);
                Add(BlockKind.Archive, wall - .25, 35.25, wall + .25, South, 3.16);
            }
            Add(BlockKind.Cabinet, center - 4.9, 35.36, center + 4.9, 36, 1.55);
            // The crate next to the side entrance is always north of the track.
            Add(BlockKind.Crate, center - 4.8, sign > 0 ? 30 : 31.4, center - 3.6, sign > 0 ? 32 : 33.65, 1.22);
            Add(BlockKind.Crate, center + 3.6, sign > 0 ? 31.4 : 30, center + 4.8, sign > 0 ? 33.65 : 32, 1.48);

            // The wide, uncluttered return aisle fits the full turning circle.
            Add(BlockKind.Crate, other - 4.15, 29, other - 1.75, 31, 1.65);
            Add(BlockKind.Crate, other + 1.75, 29, other + 4.15, 31, 1.13);
            Add(BlockKind.Bench, other - 2.4, 34.72, other + 2.4, 35.68, .87);
            Add(BlockKind.Planter, -11.9, 13.3, -10.3, 17.2, 1.13);
            Add(BlockKind.Planter, 34.3, 11, 35.9, 15, 1.13);
            Add(BlockKind.Rack, -11.75, 1.2, -10.6, 6.35, 1.65);
            Add(BlockKind.Rack, 34.55, 19.8, 35.8, 25.2, 1.82);
            Add(BlockKind.Crate, 3.3, 28.8, 6.2, 30, 1.09);
            Add(BlockKind.Crate, 17.8, 28.8, 20.7, 30, 1.56);
            // A real work station in the new wing, not just extra empty floor.
            stations[6] = new PlanPoint(12 + (floor.Number % 3 == 0 ? -1 : 1) * (floor.Number % 4 + 3.0), 32.65);
        }

        private void Add(BlockKind kind, double x0, double y0, double x1, double y1, double height)
        {
            var block = new FloorBlock(kind, x0, y0, x1, y1, height);
            blocks.Add(block);
            if (kind == BlockKind.Partition || kind == BlockKind.Landmark || kind == BlockKind.Stage)
                signs.Add(block.Center);
        }

        private void Desk(double x, double y) { stations.Add(new PlanPoint(x, y)); }

        // Two hot counters, a steamer tower and a back row of communal tables.
        // Roll the collection queue to the opposite side to open a service aisle.
        private void Canteen(bool a)
        {
            Add(BlockKind.Landmark, 4.3, 9.35, 8.15, 11.8, 2.75);
            Add(BlockKind.Counter, 16.2, 9.7, 19.5, 11.7, 1.15);
            Add(BlockKind.Counter, 2.8, 4.15, 7.25, 6.55, 1.35);
            Add(BlockKind.Counter, 21.8, 27.5, 25.2, 28, 1.35);
            double x = a ? 22.95 : -.8;
            Add(BlockKind.Partition, x, 4.2, x + 1.85, 15.6, 1.45);
            foreach (double left in new[] { -4.45, 27.4 })
            {
                Add(BlockKind.Counter, left, 4.2, left + 1.05, 7, 1.12);
                Add(BlockKind.Counter, left, 9.5, left + 1.05, 11.6, 1.12);
            }
            Add(BlockKind.Counter, -4.5, 16.7, -2.5, 21.5, 1.1);
            Add(BlockKind.Counter, 26.5, 16.7, 28.5, 21.5, 1.1);
            foreach (double left in new[] { -.8, 6.6, 14, 21.4 })
                Add(BlockKind.Bench, left, 20.5, left + 3.7, 22.8, .86);
            Desk(-4, 13.5); Desk(28, 13.5); Desk(-4, 23.5); Desk(28, 23.5); Desk(5, 2); Desk(11.5, 25.5);
        }

        // Parallel parcel racks feed a crosswise sorting gate. A giant parcel
        // marks the west half. Behind the racks the returns lane runs wall to wall.
        private void Parcel(bool a)
        {
            Add(BlockKind.Landmark, 5.2, 9.55, 8.2, 12.45, 2.7);
            Add(BlockKind.Counter, 15.8, 9.55, 18.8, 12.45, 1.2);
            double x = a ? 18.8 : -2.6;
            Add(BlockKind.Partition, x, 9.55, x + 7.8, 12.45, 1.85);
            Add(BlockKind.Rack, -4.5, 4, -3.25, 9, 2.2);
            Add(BlockKind.Rack, 27.25, 4, 28.5, 9, 2.2);
            foreach (double left in new[] { 3.8, 5.9, 24.3 })
                Add(BlockKind.Rack, left, 4, left + 1.25, 6.5, 1.65);
            Add(BlockKind.Rack, -3.45, 15.9, -1.85, 21.8, 2.1);
            Add(BlockKind.Rack, 25.85, 15.9, 27.45, 21.8, 2.1);
            foreach (double left in new[] { 3.5, 8.5, 14.1, 19.1 })
                Add(BlockKind.Rack, left, 20, left + 1.4, 24, 1.6);
            Desk(-.5, 14.5); Desk(24.5, 14.5); Desk(-6, 6); Desk(30, 11); Desk(6.5, 23); Desk(26, 25.5);
        }

        // Sleeping pods form quiet side courts. A mobile bank of lockers
        // changes which end of the moon lounge has a direct route to the windows.
        private void Nap(bool a)
        {
            Add(BlockKind.Landmark, 4.65, 9.6, 8.2, 12.65, 2.65);
            Add(BlockKind.Pod, 2.5, 9.6, 3.9, 12.65, 1.15);
            Add(BlockKind.Pod, 15.8, 9.6, 17.8, 12.65, 1.15);
            Add(BlockKind.Pod, 18.3, 9.6, 20.5, 12.65, 1.15);
            Add(BlockKind.Pod, 4, 3.8, 7.3, 6.4, 1.25);
            Add(BlockKind.Pod, 22.25, 3.8, 23.45, 6.4, 1.25);
            foreach (double left in new[] { -4.3, 25.0 })
            foreach (double north in new[] { 3.8, 9.9, 16.0 })
                Add(BlockKind.Pod, left, north, left + 3.3, north + 2.7, 1.4);
            Add(BlockKind.Stage, 8.4, 20.6, 15.6, 22.8, 1.1);
            double x = a ? 15.6 : -1;
            Add(BlockKind.Partition, x, 20.6, x + 9.4, 22.8, 1.55);
            Desk(-3, 8.25); Desk(27, 8.25); Desk(-3, 14.45); Desk(27, 14.45); Desk(3, 26); Desk(21, 26);
        }

        // Staggered audience rows open onto a long dais. A bank of folding
        // chairs and the south dais move together to open one continuous aisle.
        private void Conference(bool a)
        {
            Add(BlockKind.Landmark, 3.8, 9.45, 8.15, 11.65, 2.8);
            Add(BlockKind.Bench, 15.95, 9.55, 20.35, 11.25, 1.05);
            Add(BlockKind.Bench, 2.85, 12.55, 7.75, 14, 1.05);
            Add(BlockKind.Bench, 16.25, 12.55, 21.15, 14, 1.05);
            foreach (double left in new[] { -4.6, 25.0 })
            foreach (double north in new[] { 9.45, 11.9, 14.3 })
                Add(BlockKind.Bench, left, north, left + 3.6, north + 1.15, 1.05);
            double stage = a ? 11.6 : 4.4;
            Add(BlockKind.Stage, stage, 20.15, stage + 8, 23, 1.55);
            Add(BlockKind.Meeting, -4.4, 19.5, .95, 22.4, .9);
            Add(BlockKind.Meeting, 23.05, 19.5, 28.4, 22.4, .9);
            Add(BlockKind.Counter, 6, 3.75, 7.35, 6.4, 1.2);
            double x = a ? 22.2 : -1.7;
            Add(BlockKind.Partition, x, 3.75, x + 7.5, 6.4, 1.35);
            Desk(2, 2); Desk(23, 2); Desk(-5.5, 17.5); Desk(29.5, 17.5); Desk(8, 25.5); Desk(16, 25.5);
        }

        // Two L-shaped sets and a U-shaped control booth. Shift the west
        // backdrop between the live camera and the rehearsal camera.
        private void Studio(bool a)
        {
            Add(BlockKind.Landmark, 4.9, 9.4, 8.2, 11.65, 2.75);
            Add(BlockKind.Counter, 5, 4.15, 7.3, 6.55, 1.1);
            Add(BlockKind.Workstation, 16.5, 10, 20.4, 14, 1.15);
            Add(BlockKind.Workstation, 23.85, 5, 28.4, 6.3, 1.2);
            Add(BlockKind.Workstation, 27.25, 6.3, 28.4, 12.8, 1.2);
            Add(BlockKind.Workstation, 23.85, 11.5, 27.25, 12.8, 1.2);
            Add(BlockKind.Stage, -3.3, 20.2, 4.25, 21.4, 2.15);
            Add(BlockKind.Stage, -3.3, 21.4, -2.1, 24.1, 2.15);
            Add(BlockKind.Stage, 9.5, 21.3, 15, 23.8, 1.35);
            Add(BlockKind.Stage, 19.35, 21.3, 24.65, 22.8, 2.15);
            Add(BlockKind.Stage, 24.65, 15.95, 26, 22.8, 2.15);
            double y = a ? 8 : .45;
            Add(BlockKind.Partition, -1.6, y, 1.1, y + 9.95, 2.25);
            Desk(-4, 6); Desk(-4, 13.5); Desk(25, 9); Desk(2, 24.5); Desk(21, 25.5); Desk(28.5, 18.5);
        }

        // Greenhouse islands around a branching garden path. The trellis
        // trades places between two east-wing connections to the skyline walk.
        private void Garden(bool a)
        {
            Add(BlockKind.Landmark, 4.2, 9.4, 8.15, 11.6, 2.85);
            Add(BlockKind.Planter, 5.5, 11.6, 7, 13.55, 1.2);
            Add(BlockKind.Planter, 16, 9.4, 19.3, 11.6, 1.6);
            Add(BlockKind.Planter, 17.2, 11.6, 18.7, 13.55, 1.2);
            foreach (double north in new[] { 3.8, 9.9, 17.7, 22.0 })
                Add(BlockKind.Planter, -4.4, north, -1.3, north + 2.2, 1.15);
            Add(BlockKind.Planter, 3.75, 3.9, 5.7, 6.5, 1.05);
            Add(BlockKind.Planter, 6.15, 3.9, 7.3, 6.5, 1.45);
            Add(BlockKind.Planter, 22.3, 3.9, 25.4, 6.5, 1.45);
            Add(BlockKind.Planter, 26, 3.9, 28.5, 6.5, 1.05);
            Add(BlockKind.Planter, 2.25, 20.35, 5.5, 23.8, 1.3);
            Add(BlockKind.Planter, 8.6, 21.7, 11.35, 23.45, 1.05);
            Add(BlockKind.Planter, 11.35, 20, 12.65, 23.45, 1.95);
            Add(BlockKind.Planter, 12.65, 21.7, 15.4, 23.45, 1.05);
            Add(BlockKind.Planter, 18.5, 20.35, 19.65, 23.8, 1.3);
            double y = a ? 15.4 : 6.5;
            Add(BlockKind.Partition, 23.5, y, 25.6, y + 9.4, 1.85);
            Desk(-3, 8); Desk(-3, 15); Desk(28, 13.5); Desk(28, 21.5); Desk(7, 25.5); Desk(17, 25.5);
        }

        // B1 Underground Parking: wide outer drift lanes, symmetrical columns,
        // a parked office buggy landmark, and an open central drift straightaway.
        private void Parking(bool a)
        {
            Add(BlockKind.Landmark, 4.6, 9.5, 8.2, 12.2, 2.35);
            Add(BlockKind.Counter, 16.0, 9.5, 19.4, 12.2, 1.45);
            Add(BlockKind.Rack, 4.2, 3.9, 6.8, 6.1, 1.95);
            Add(BlockKind.Counter, -6.8, 4.2, -4.6, 6.5, 2.1);
            Add(BlockKind.Counter, -6.8, 19.6, -4.6, 22.0, 2.1);
            Add(BlockKind.Counter, 28.6, 4.2, 30.8, 6.5, 2.1);
            Add(BlockKind.Counter, 28.6, 19.6, 30.8, 22.0, 2.1);
            Add(BlockKind.Rack, 2.6, 20.6, 7.6, 23.2, 1.45);
            Add(BlockKind.Rack, 16.4, 20.6, 21.4, 23.2, 1.45);
            double x = a ? 23.2 : -1.0;
            Add(BlockKind.Partition, x, 4.2, x + 1.8, 15.4, 1.55);
            Desk(-5.0, 13.0); Desk(29.0, 13.0); Desk(-5.5, 24.5); Desk(29.5, 24.5); Desk(0.5, 2.0); Desk(12.0, 25.5);
        }

        // B2 Underground Logistics Warehouse: asymmetric cargo bay with notched VoidGap
        // loading wells, west/east heavy conveyor lanes, and a central patrol forklift highway.
        private void Warehouse(bool a)
        {
            Add(BlockKind.Landmark, 4.4, 9.5, 8.2, 11.9, 2.85);
            Add(BlockKind.Rack, 16.0, 9.5, 19.6, 11.9, 1.95);
            Add(BlockKind.VoidGap, -4.4, 17.4, -2.2, 22.6, 1.15);
            Add(BlockKind.VoidGap, 26.2, 17.4, 28.4, 22.6, 1.15);
            Add(BlockKind.Crate, 3.6, 4.0, 6.8, 6.2, 1.55);
            Add(BlockKind.Crate, 22.8, 4.0, 26.2, 6.2, 1.55);
            Add(BlockKind.Rack, 2.8, 20.6, 7.6, 23.0, 1.65);
            Add(BlockKind.Rack, 16.4, 20.6, 21.2, 23.0, 1.65);
            double x = a ? 23.4 : -1.2;
            Add(BlockKind.Partition, x, 4.0, x + 2.0, 10.8, 1.85);
            Desk(-6.8, 10.5); Desk(30.8, 10.5); Desk(-6.8, 25.2); Desk(30.8, 25.2); Desk(12.0, 25.5); Desk(1.2, 2.0);
        }

        // 28F Company Atrium: wide sunlit plaza with glass-balcony VoidGap chasms flanking
        // the central catwalk, a sculptural landmark, shifting bridge, and chute lane.
        private void Atrium(bool a)
        {
            Add(BlockKind.Landmark, 4.4, 9.45, 8.1, 12.1, 2.9);
            Add(BlockKind.VoidGap, 15.9, 9.45, 19.6, 12.1, 1.15);
            Add(BlockKind.Bench, 3.4, 3.9, 7.0, 5.9, .95);
            Add(BlockKind.Bench, 23.0, 3.9, 26.6, 5.9, .95);
            Add(BlockKind.VoidGap, -5.2, 4.0, -3.2, 8.8, 1.15);
            Add(BlockKind.VoidGap, -5.2, 13.0, -3.2, 18.8, 1.15);
            Add(BlockKind.VoidGap, 27.2, 4.0, 29.2, 8.8, 1.15);
            Add(BlockKind.VoidGap, 27.2, 13.0, 29.2, 18.8, 1.15);
            Add(BlockKind.Bench, 4.4, 20.6, 8.8, 22.8, .95);
            Add(BlockKind.Bench, 15.2, 20.6, 19.6, 22.8, .95);
            double x = a ? 19.6 : -3.2;
            Add(BlockKind.Partition, x, 20.6, x + 7.6, 22.8, 1.45);
            Desk(-7.5, 11.0); Desk(31.5, 11.0); Desk(0.8, 25.5); Desk(23.2, 25.5); Desk(1.2, 2.0); Desk(22.0, 2.0);
        }

        // 50F Rooftop Helipad: open wind-swept octagonal sky deck with rotor beacon landmark,
        // VoidGap sky-drop ledges, shifting cargo barrier, and a central wind corridor.
        private void Helipad(bool a)
        {
            Add(BlockKind.Landmark, 4.5, 9.45, 8.15, 11.9, 2.95);
            Add(BlockKind.Crate, 16.0, 9.5, 19.6, 11.9, 1.55);
            Add(BlockKind.VoidGap, 3.6, 3.9, 6.8, 6.2, 1.15);
            Add(BlockKind.VoidGap, 23.0, 3.9, 26.6, 6.2, 1.15);
            Add(BlockKind.Crate, 24.4, 11.2, 27.0, 14.8, 1.55);
            Add(BlockKind.VoidGap, 24.4, 19.4, 27.0, 23.2, 1.15);
            Add(BlockKind.Crate, 3.4, 20.6, 7.8, 23.2, 1.35);
            Add(BlockKind.Crate, 16.2, 20.6, 20.6, 23.2, 1.35);
            double y = a ? 15.6 : 6.4;
            Add(BlockKind.Partition, -1.6, y, 0.4, y + 9.2, 1.75);
            Desk(-4.5, 13.5); Desk(-4.5, 21.5); Desk(30.5, 12.5); Desk(30.5, 22.0); Desk(12.0, 25.5); Desk(18.0, 25.5);
        }
    }
}
