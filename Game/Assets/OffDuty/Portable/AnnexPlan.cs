using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Geometry is inferred only after a floor opens. Loot is rolled by the host.
    public sealed class AnnexPlan
    {
        public readonly PlanPoint HiddenDoor, Locker, Tool, Armory, Spare, Switch, File, Vending, Chute;
        public readonly int Number;
        public readonly PlanPoint Form, SideDoor;
        public readonly CameraRail Rail;
        public const double SignRadius = 1.42;
        public const double VendingRadius = 2.15;
        public static double Side(int number, int layout)
        {
            return ((number % 3 == 0) == (layout == 0)) ? -1 : 1;
        }

        internal AnnexPlan(TowerFloor floor)
        {
            Number = floor.Number;
            double side = Side(Number, floor.Layout);
            HiddenDoor = new PlanPoint(12 + side * 18, 28.25);
            Form = new PlanPoint(16, 17.1);
            SideDoor = new PlanPoint(12 + side * 12.4, 33.6);
            if (Number == 23) Rail = new CameraRail(side);
            Locker = HiddenDoor + new PlanPoint(0, 4.45);
            Spare = HiddenDoor + new PlanPoint(-side * 2.45, 2.35);
            File = HiddenDoor + new PlanPoint(side * 2.39, 2.52);
            Tool = new PlanPoint(12 + (floor.MainVariant == 0 ? -1.55 : 1.55), 5.42);
            Armory = new PlanPoint(12 + (floor.SecondVariant == 0 ? -2.02 : 2.02), 15.04);
            Switch = new PlanPoint(12 + (floor.Layout == 0 ? 2.75 : -2.75), 8.04);
            Vending = new PlanPoint(20.35, 1.65);
            Chute = new PlanPoint(12, 24.4);
        }

        public PlanPoint Feature(int tick)
        {
            switch (Number)
            {
                case 1: return new PlanPoint(12, 22.0);
                case 3: return new PlanPoint(12 + 6.75 * Math.Cos(tick * .024), 15.6 + .9 * Math.Sin(tick * .024));
                case 8: return new PlanPoint(12, 19.05);
                case 23: return new PlanPoint(12 + 7.3 * Math.Sin(tick * .020), 8.05);
                case 28: return Chute;
                case 50: return Switch;
                default: return Switch;
            }
        }
    }
}
