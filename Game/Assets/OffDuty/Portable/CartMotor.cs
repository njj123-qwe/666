using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed class CartMotor
    {
        internal const double Top = 5.2;
        private const double Reverse = 2, TurnRate = 2.4;
        internal readonly ToyMotion Toys = new ToyMotion();
        private const double Dt = GroundMotion.Step;
        private readonly CartRisk brakes;
        private bool aligning, trainHit, catchingUp;
        private int lastDriver = -1;

        internal CartMotor(string gear) { brakes = new CartRisk(gear); }

        internal CartBody Move(CartBody cart, Snapshot state, int driver, PlayerBody[] people,
            PlayerIntent command, bool wax = false, FloorMap map = null, int incidentFloor = 0, bool jetBoost = false)
        {
            if (map == null) map = OfficeLayout.Classic;
            bool driving = driver >= 0 && people[driver].Floor == cart.Floor && people[driver].RideTicks == 0;
            var player = driving ? people[driver] : new PlayerBody();
            if (driver != lastDriver) { aligning = driving; catchingUp = false; }
            lastDriver = driver;
            bool releasing = driving && (command.TapMode ? command.GrabPressed : command.GrabReleased);
            bool approaching = driving && !releasing && !catchingUp && player.Position.DistanceTo(cart.Trail) > 1e-6;
            bool brake = !driving || approaching || releasing || command.Brake || command.RecoverHeld;
            bool jet = jetBoost && driving && !brake;
            double turnRate = jet ? 2.85 : TurnRate;
            double angle = driving && !approaching && !releasing ? command.Strafe * turnRate * Dt : 0;
            var start = cart.Position;
            var trail = cart.Trail;
            var heading = GroundMotion.Wrap(cart.Yaw + angle);
            var forward = PlanPoint.Forward(heading);
            bool yuan = state.Seats.Contains("C");
            bool drifting = false;
            if (map.IsTower)
            {
                bool clamped = approaching || releasing || command.Brake || command.RecoverHeld;
                foreach (var person in people)
                    if (person.Floor == cart.Floor && person.RecoveryTicks > 0) clamped = true;
                Toys.Contact(map, start, state.Tick + 1, !clamped && !map.Delivery.Contains(start),
                    driving && command.Forward != 0);
                if (Toys.HitPad >= 0)
                {
                    var impulse = Toys.Boost(forward * cart.Speed + Toys.Drift, true);
                    cart.Speed = impulse.X * forward.X + impulse.Y * forward.Y;
                    Toys.Drift = impulse - forward * cart.Speed;
                }
                // Swivelling casters permit sideways motion without rotating
                // the viewer. The foot brake arrests both components.
                double lateral = Toys.Drift.Length;
                if (lateral > 0)
                {
                    double decel = clamped ? 1 / (2 * brakes.StopMeters(1, yuan, wax)) : 3.5;
                    Toys.Drift = GroundMotion.Limit(Toys.Drift, Math.Max(0, lateral - decel * Dt));
                    drifting = true;
                }
            }
            double topSpeed = jet ? Top * 1.45 : Top;
            double distance = Travel(ref cart, command.Forward, brake, yuan, wax, jet);
            var wanted = drifting ? GroundMotion.Limit(forward * distance + Toys.Drift * Dt, topSpeed * Dt)
                                  : forward * distance;
            var center = GroundMotion.Slide(start, wanted, OfficeLayout.CartRadius, map);

            // The driver must also fit. When backing up or pivoting near a wall
            // shift the cart just enough to leave the driver's disk outside it.
            var tail = center - forward * CartBody.TrailOffset;
            if (!map.CanPass(trail, tail, OfficeLayout.PlayerRadius))
            {
                var fit = GroundMotion.Slide(trail, tail - trail, OfficeLayout.PlayerRadius, map);
                var adjusted = fit + forward * CartBody.TrailOffset;
                if (map.CanPass(start, adjusted, OfficeLayout.CartRadius) &&
                    map.CanPass(trail, adjusted - forward * CartBody.TrailOffset, OfficeLayout.PlayerRadius))
                    center = adjusted;
                else
                {
                    heading = cart.Yaw;
                    angle = 0;
                    center = start;
                }
            }

            var moved = center - start;
            bool corrected = moved.DistanceTo(wanted) > 1e-8;
            if (corrected && drifting) Toys.Drift = new PlanPoint();
            if (Math.Abs(distance) > 1e-8 && corrected)
            {
                double achieved = (moved.X * forward.X + moved.Y * forward.Y) / distance;
                cart.Speed *= Math.Max(0, Math.Min(1, achieved));
            }
            cart.Position = center;
            cart.Velocity = moved * Round.TicksPerSecond;
            // Normally use end-of-tick speed (particularly when braking).
            // On contact, measure actual movement, including a sideways nudge.
            // This must not feed wall motion back into the next throttle step.
            cart.RuleSpeed = corrected || drifting ? (distance < 0 ? -1 : 1) * cart.Velocity.Length : cart.Speed;
            cart.Yaw = heading;
            // Compare both bodies at the end of this step, after ordinary
            // steering and wall sweeps. An impact only changes the heading
            // from here on; it cannot redirect the distance already travelled.
            double push = trainHit ? 0 : TrainCourse.Deflection(cart, TrainCourse.Clock(state.Incident, 1), incidentFloor);
            if (push != 0)
            {
                var turned = GroundMotion.Wrap(heading + push);
                var nextTrail = center - PlanPoint.Forward(turned) * CartBody.TrailOffset;
                if (map.CanPass(trail, nextTrail, OfficeLayout.PlayerRadius))
                {
                    cart.Yaw = turned;
                    angle += push;
                    trainHit = true;
                }
                else push = 0;
            }
            cart.YawRate = angle * Round.TicksPerSecond;
            cart.Nudge = push;

            if (driving)
            {
                if (releasing || command.YawDelta != 0) aligning = false;
                double look = command.YawDelta;
                if (aligning)
                {
                    double toHandle = GroundMotion.Wrap(cart.Yaw - player.Yaw);
                    look = Math.Max(-.17, Math.Min(.17, toHandle));
                    if (Math.Abs(toHandle) <= .17) aligning = false;
                }
                else look += angle - push;
                player.Yaw = GroundMotion.Wrap(player.Yaw + look);
                player.Pitch = Math.Max(-1.22, Math.Min(1.22, player.Pitch + command.PitchDelta));
                var before = player.Position;
                // A full 12 degree turn moves a 1.16 m handle trail by 24 cm.
                // Ease into it without a camera kick or a braking input.
                if (!releasing && (approaching || catchingUp || push != 0))
                    player.Position = GroundMotion.Slide(before,
                        GroundMotion.Limit(cart.Trail - before, approaching ? .13 : .17), OfficeLayout.PlayerRadius, map);
                else if (!releasing) player.Position = cart.Trail;
                catchingUp = !releasing && !approaching && player.Position.DistanceTo(cart.Trail) > 1e-6;
                player.Velocity = (player.Position - before) * Round.TicksPerSecond;
                people[driver] = player;
            }
            return cart;
        }

        // Derive deceleration from the current A5 stopping distance. Integrate
        // only the moving part of the last step, even when it is below 20 ms.
        private double Travel(ref CartBody cart, double throttle, bool brake, bool yuan, bool wax, bool jet = false)
        {
            double before = cart.Speed;
            if (brake)
            {
                double remaining = brakes.StopMeters(before, yuan, wax);
                if (remaining <= 1e-12) { cart.Speed = 0; return 0; }
                double duration = 2 * remaining / Math.Abs(before);
                cart.Speed = before * Math.Max(0, 1 - Dt / duration);
                return (before + cart.Speed) * .5 * Math.Min(Dt, duration);
            }
            if (jet && throttle >= 0)
            {
                double jetGoal = Math.Max(throttle, .85) * (Top * 1.45);
                double jetChange = 16 * Dt;
                cart.Speed = before + Math.Max(-jetChange, Math.Min(jetChange, jetGoal - before));
                return (before + cart.Speed) * .5 * Dt;
            }
            double goal = throttle * (throttle >= 0 ? Top : Reverse);
            double change = (throttle == 0 ? 3.5 : 8) * Dt;
            cart.Speed = before + Math.Max(-change, Math.Min(change, goal - before));
            return (before + cart.Speed) * .5 * Dt;
        }
    }
}
