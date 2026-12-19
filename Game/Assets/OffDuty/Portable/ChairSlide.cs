using System;

namespace OffDuty.Play
{
    // A chair borrows the passenger's disk and velocity. There is no second
    // body to claim, collide, stamp or keep moving after a successful catch.
    internal static class ChairSlide
    {
        private const double LaunchSpeed = 9.6, Friction = 4.8, LiftBrake = 21;
        private const double Radius = OfficeLayout.PassengerRadius;

        internal static void Launch(ref PassengerBody rider, int tick, int slot, double yaw, bool rocket = false, bool airToss = false)
        {
            rider.SlideTick = tick;
            rider.SlideSlot = slot;
            rider.SlideMetres = 0;
            rider.TossTicks = airToss ? ShowdownTuning.AirTossTicks : 0;
            rider.Yaw = yaw;
            double speed = airToss ? ShowdownTuning.AirTossSpeed :
                rocket ? LaunchSpeed * ShowdownTuning.RocketChairSpeedScale : LaunchSpeed;
            rider.Velocity = PlanPoint.Forward(yaw) * speed;
        }

        internal static void LaunchSliceThrow(ref PassengerBody rider, int tick, int slot, double yaw)
        {
            rider.SlideTick = tick;
            rider.SlideSlot = slot;
            rider.SlideMetres = 0;
            rider.TossTicks = 22;
            rider.Yaw = yaw;
            bool racer = rider.Trait == Trait.Racer;
            if (racer) rider.TraitAt = tick;
            double speed = racer ? 14.8 : 12.6;
            rider.Velocity = PlanPoint.Forward(yaw) * speed;
        }

        internal static void Clear(ref PassengerBody rider)
        {
            rider.RailAt = rider.SlideTick = rider.SlideSlot = rider.TossTicks = 0;
            rider.SlideMetres = 0;
            rider.Velocity = new PlanPoint();
        }

        // Integrate constant rolling resistance using the average speed.
        // Re-evaluate the brake and wall tangent every eight centimetres.
        internal static void Move(ref PassengerBody rider, FloorMap map, int tick = 0, bool rocket = false)
        {
            var start = rider.Position;
            double speed = rider.Velocity.Length;
            bool airborne = rider.TossTicks > 0;
            if (airborne) --rider.TossTicks;
            if (speed == 0) return;
            int steps = (int)Math.Ceiling(speed * GroundMotion.Step / .08);
            double dt = GroundMotion.Step / steps;
            var direction = rider.Velocity * (1 / speed);
            for (int step = 0; step < steps && speed > 0; ++step)
            {
                var from = rider.Position;
                double brake = airborne ? Friction * .36 :
                    map.Delivery.Contains(from) ? LiftBrake :
                    rocket ? Friction * .72 :
                    rider.Trait == Trait.Racer && rider.Showing(tick) ? Friction * .54 : Friction;
                double next = Math.Max(0, speed - brake * dt);
                double distance = (speed + next) * .5 * dt;
                var delta = direction * distance;
                if (airborne && map.CanPassHigh(from, from + delta, Radius, ShowdownTuning.AirTossClearance))
                {
                    rider.Position = from + delta;
                    speed = next < 1e-6 ? 0 : next;
                    continue;
                }
                rider.Position = GroundMotion.Slide(from, delta, Radius, map);
                var moved = rider.Position - from;
                if ((moved - delta).Length > 1e-8)
                {
                    double length = moved.Length;
                    if (length < 1e-6) { speed = 0; break; }
                    // A wall removes the blocked component but keeps the glide
                    // along it. A square hit leaves no impulse for the next step.
                    direction = moved * (1 / length);
                    next *= Math.Min(1, length / distance);
                }
                speed = next < 1e-6 ? 0 : next;
            }
            // If landing directly above a low desk at the end of an air toss, extend airborne 1 tick so it lands cleanly past the obstacle.
            if (airborne && rider.TossTicks == 0 && !map.CanStand(rider.Position, Radius))
                rider.TossTicks = speed > 0.5 ? 2 : 0;
            // Even the chord between two published poses must clear a corner.
            if (!airborne && steps > 1 && !map.CanPass(start, rider.Position, Radius))
                rider.Position = GroundMotion.Slide(start, rider.Position - start, Radius, map);
            if (rider.OnChair) rider.SlideMetres += start.DistanceTo(rider.Position);
            rider.Velocity = direction * speed;
            rider.Yaw = Math.Atan2(direction.X, -direction.Y);
        }
    }
}
