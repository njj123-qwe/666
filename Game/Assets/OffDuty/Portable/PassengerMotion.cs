using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One torso per rider. Limbs are presentation only and never affect a stamp.
    internal sealed class PassengerMotion
    {
        private readonly PlanPoint[] safe, homes;
        private readonly TowerLayout layout;
        private readonly ToyMotion[] toys;
        internal ToyMotion Motion(int index) { return toys[index]; }
        private readonly PlanPoint[] ejection;
        private WalkHome path;

        internal PassengerMotion(int count, TowerLayout layout = null)
        {
            this.layout = layout;
            homes = new PlanPoint[count];
            safe = new PlanPoint[count];
            ejection = new PlanPoint[count];
            if (layout != null) toys = new ToyMotion[count];
            for (int i = 0; i < count; ++i)
            {
                safe[i] = homes[i] = layout == null ? OfficeLayout.PassengerStart(i) : layout.Home(i);
                if (toys != null) toys[i] = new ToyMotion();
            }
        }

        internal void Eject(int index, CartBody cart)
        {
            double outward = cart.YawRate > 0 ? -4.5 : 4.5;
            ejection[index] = PlanPoint.Right(cart.Yaw) * outward + cart.Velocity * .14;
        }

        internal void Relocate(int index, int floor, PlanPoint position)
        {
            if (index < 0 || index >= safe.Length) return;
            safe[index] = position;
            if (layout != null && floor >= 0 && floor < layout.FloorCount)
                homes[index] = layout.For(floor).Stations[0];
            if (toys != null) toys[index] = new ToyMotion();
            ejection[index] = new PlanPoint();
            path = null;
        }

        internal PassengerSample Move(int index, ref PassengerBody rider, Snapshot state,
            CartBody cart, PlayerBody[] people, bool[] active, bool[] blocked, bool recovered,
            ShowdownPlay showdown = null)
        {
            var map = layout == null ? OfficeLayout.Classic : layout.For(rider.Floor);
            var start = rider.Position;
            int owner = Reach.Owner(state, rider.Id, active);
            if (owner >= 0 && (rider.Floor != people[owner].Floor || people[owner].RideTicks != 0))
            {
                blocked[owner] = true;
                owner = -1;
            }
            int seat = rider.Floor == cart.Floor && !cart.Riding ? state.Seats.IndexOf(rider.Id) : -1;
            ReturnState returning;
            // Returning takes control even if the caller is already at the desk.
            // Do not resume a pre-call ejection when the walk ends.
            if (owner >= 0 || seat >= 0 || rider.OnChair || state.Returns.ContainsKey(rider.Id))
                ejection[index] = new PlanPoint();
            bool external = false;
            var toy = toys == null || (showdown != null && showdown.IsSlice) ? null : toys[index];
            if (toy != null)
            {
                bool carried = seat >= 0 || owner >= 0 || state.Returns.ContainsKey(rider.Id) ||
                    showdown != null && showdown.Called(index);
                if (carried || rider.OnChair) toy.Drift = new PlanPoint();
                toy.Contact(map, start, state.Tick + 1, !carried && !map.Delivery.Contains(start), carried);
            }
            if (seat >= 0 && recovered)
            {
                rider.Position = cart.Seat(seat);
                rider.Yaw = cart.Yaw;
                rider.Velocity = new PlanPoint();
                external = true;
            }
            else if (!map.CanStand(start, OfficeLayout.PassengerRadius))
            {
                rider.Position = safe[index];
                rider.Velocity = new PlanPoint();
                external = true;
            }
            else if (showdown != null && showdown.Guide(index, ref rider))
            {
                ejection[index] = new PlanPoint();
                external = true;
            }
            else if (rider.OnChair || toy != null && (toy.HitPad >= 0 || toy.Drift.Length > 0))
            {
                if (!rider.OnChair)
                {
                    rider.Velocity = toy.Drift + ejection[index];
                    ejection[index] = new PlanPoint();
                }
                if (toy != null && toy.HitPad >= 0)
                {
                    rider.Velocity = toy.Boost(rider.Velocity, false);
                    if (map.Toys[toy.HitPad].Kind == ToyKind.Sofa)
                    {
                        if (rider.OnChair && rider.Trait == Trait.Racer)
                        {
                            rider.TraitAt = state.Tick + 1;
                            rider.Velocity = GroundMotion.Limit(rider.Velocity * 1.53, 12.95);
                        }
                        if (showdown != null && showdown.TeamBuildingActive(state.Tick + 1))
                            rider.Velocity = GroundMotion.Limit(rider.Velocity * 1.45, 15.5);
                    }
                }
                external = rider.Velocity.Length > 0;
                bool rocket = showdown != null && showdown.IsRocketChair(index, rider.SlideTick);
                ChairSlide.Move(ref rider, map, state.Tick + 1, rocket);
                if (!rider.OnChair) toy.Drift = rider.Velocity;
            }
            else
            {
                if (seat >= 0)
                {
                    var offset = cart.Seat(seat) - start;
                    rider.Position = GroundMotion.Slide(start, GroundMotion.Limit(offset, .21), OfficeLayout.PassengerRadius, map);
                    rider.Yaw = cart.Yaw;
                }
                else if (owner >= 0)
                {
                    var player = people[owner];
                    bool sliceMode = showdown != null && showdown.IsSlice;
                    external = Follow(ref rider, player, map, sliceMode, state.Tick + 1);
                    blocked[owner] = blocked[owner] || rider.Position.DistanceTo(player.Position) > 2.45 ||
                        !map.Visible(player.Position, rider.Position);
                }
                else if (state.Returns.TryGetValue(rider.Id, out returning) && returning.Walking)
                {
                    if (path == null) path = new WalkHome(start, homes[index], map);
                    path.Step(ref rider);
                    external = true;
                }
                else if (ejection[index].Length > .04)
                {
                    rider.Position = GroundMotion.Slide(start, ejection[index] * GroundMotion.Step,
                        OfficeLayout.PassengerRadius, map);
                    ejection[index] = ejection[index] * .89;
                    external = true;
                }
                rider.Velocity = (rider.Position - start) * Round.TicksPerSecond;
            }
            if (showdown != null && showdown.IsSlice)
                showdown.SliceEnforceRiderDoor(ref rider);
            if (!map.Delivery.Contains(rider.Position)) safe[index] = rider.Position;
            return rider.Sample(external);
        }

        private static bool Follow(ref PassengerBody rider, PlayerBody player, FloorMap map,
            bool sliceMode = false, int tick = 0)
        {
            PlanPoint target;
            double kAccel = 185, kDamp = 24, maxSpeed = 6;
            if (sliceMode)
            {
                // Side-shoulder carry keeps center crosshair & vision cone 100% clear!
                var fwd = PlanPoint.Forward(player.Yaw);
                var right = PlanPoint.Right(player.Yaw);
                double wiggle = rider.Trait == Trait.Workaholic ? Math.Sin(tick * 0.28) * 0.14 : 0;
                var preferred = player.Position + fwd * 1.18 + right * (0.62 + wiggle);
                if (map.CanPass(player.Position, preferred, OfficeLayout.PassengerRadius))
                    target = preferred;
                else
                {
                    var leftSide = player.Position + fwd * 1.18 - right * 0.62;
                    target = map.CanPass(player.Position, leftSide, OfficeLayout.PassengerRadius)
                        ? leftSide : player.Position + fwd * 1.05;
                }
                kAccel = 215;
                kDamp = 26;
                maxSpeed = 7.0;
            }
            else
            {
                target = player.Position + PlanPoint.Forward(player.Yaw) * 1.4;
            }
            var acceleration = (target - rider.Position) * kAccel - rider.Velocity * kDamp + player.Velocity * 12;
            var velocity = GroundMotion.Limit(rider.Velocity + acceleration * GroundMotion.Step, maxSpeed);
            var proposed = velocity * GroundMotion.Step;
            var next = GroundMotion.Slide(rider.Position, proposed, OfficeLayout.PassengerRadius, map);
            bool deflected = next.DistanceTo(rider.Position + proposed) > 1e-8;
            rider.Yaw = GroundMotion.Wrap(rider.Yaw + GroundMotion.Wrap(player.Yaw + Math.PI - rider.Yaw) * .16);
            rider.Position = next;
            return deflected;
        }
    }
}
