using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal static class CartRecovery
    {
        internal const int ChargeTicks = 60, CooldownTicks = 150;

        internal static bool Advance(ref CartBody cart, PlayerBody[] people, PlayerIntent[] commands,
            bool[] active, int driver, FloorMap map = null)
        {
            if (map == null) map = OfficeLayout.Classic;
            bool cooling = cart.RecoveryCooldown > 0;
            if (cooling) --cart.RecoveryCooldown;
            int request = -1;
            for (int i = 0; i < people.Length; ++i)
            {
                var point = people[i].Position;
                bool canReset = !cooling && !cart.Riding && active[i] && (driver < 0 || driver == i) &&
                    people[i].Floor == cart.Floor && people[i].RideTicks == 0 && commands[i].RecoverHeld &&
                    (Reach.Near(point, cart.Handle, map) || Reach.Near(point, cart.Position, map));
                if (!canReset) people[i].RecoveryTicks = 0;
                else if (!commands[i].PauseRecovery) ++people[i].RecoveryTicks;
                if (request < 0 && people[i].RecoveryTicks >= ChargeTicks) request = i;
            }
            if (request < 0) return false;
            cart = ClosestSafeDock(cart, people[request].Position, map);
            cart.RecoveryCooldown = CooldownTicks;
            for (int i = 0; i < people.Length; ++i) people[i].RecoveryTicks = 0;
            return true;
        }

        // Re-centre on a nearby level quarter-metre grid. Require room for both
        // staggered seats, the handle and a driver. Never recover into the lift.
        private static CartBody ClosestSafeDock(CartBody cart, PlanPoint player, FloorMap map)
        {
            var result = new CartBody { Position = OfficeLayout.CartStart, Floor = cart.Floor };
            double best = double.MaxValue;
            for (int row = (int)(map.MinY * 4) + 4; row <= map.MaxY * 4 - 4; ++row)
            for (int col = (int)(map.MinX * 4) + 4; col <= map.MaxX * 4 - 4; ++col)
            {
                var point = new PlanPoint(col * .25, row * .25);
                double distance = point.DistanceTo(cart.Position);
                if (distance > best || map.Delivery.Contains(point) ||
                    !map.CanStand(point, OfficeLayout.CartRadius + .05)) continue;
                for (int turn = 0; turn < 4; ++turn)
                {
                    var candidate = new CartBody { Floor = cart.Floor, Position = point, Yaw = (turn - 1) * Math.PI / 2 };
                    double cost = distance + .35 * player.DistanceTo(candidate.Trail);
                    if (cost >= best || map.Delivery.Contains(candidate.Seat(0)) ||
                        map.Delivery.Contains(candidate.Seat(1)) ||
                        !map.CanStand(candidate.Trail, OfficeLayout.PlayerRadius + .06) ||
                        !map.Visible(candidate.Trail, candidate.Handle)) continue;
                    result = candidate;
                    best = cost;
                }
            }
            return result;
        }
    }
}
