using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // 0.95 P0 Slapstick knockback, elastic wall-bounce, coffee-slip momentum,
    // toggleable friendly chaos physics, and Magnet Cart coworker attraction.
    internal sealed partial class ShowdownPlay
    {
        private readonly PlanPoint[] knockVel;
        private readonly PlanPoint[] slipVel;
        private readonly int[] slipImmuneUntil;
        private int directorSlipImmuneUntil;
        internal bool ChaosFriendlyFire = true;

        internal void ApplyPlayerImpulse(int slot, PlanPoint impulse, int tumbleTicks,
            int sourceSlot = -1, bool friendlySource = false)
        {
            if (!ValidPlayer(slot) || !active[slot] || riding[slot]) return;
            knockVel[slot] = GroundMotion.Limit(knockVel[slot] + impulse, 14.5);
            if (tumbleTicks > 0)
                kits[slot].TumbleUntil = Math.Max(kits[slot].TumbleUntil, now + tumbleTicks);
            if (friendlySource && ValidPlayer(sourceSlot) && sourceSlot != slot)
            {
                kits[sourceSlot].ChaosHits = Math.Min(999, kits[sourceSlot].ChaosHits + 1);
                if (tumbleTicks >= ShowdownTuning.TumbleBlastTicks && (campaignStage > 0 || ConnectedCount() > 1) &&
                    (kits[slot].Hurt(now) || (burnoutAt[slot] > 0 && now - burnoutAt[slot] < 480)))
                {
                    // Friendly blast on a rattled teammate triggers hilarious 996 Burnout Downed!
                    kits[slot].SlowUntil = Math.Max(kits[slot].SlowUntil, now + 148);
                    kits[slot].TumbleUntil = Math.Max(kits[slot].TumbleUntil, now + 195);
                    burnoutAt[slot] = 0;
                }
                else if (campaignStage > 0 || ConnectedCount() > 1)
                {
                    burnoutAt[slot] = now;
                }
                Tell(slot, Bulletin.FriendlyBlast);
                Tell(sourceSlot, Bulletin.FriendlyBlast);
                RecordHighlight(HighlightKind.FriendlyChaos, kits[sourceSlot].ChaosHits);
            }
        }

        internal void ApplyExternalMotion(int slot, ref PlayerBody player, FloorMap map, bool iceFloor)
        {
            if (!ValidPlayer(slot) || map == null) return;
            int tick = now + 1;
            bool slipping = kits[slot].Slipping(tick) || iceFloor;
            if (knockVel[slot].Length > 0.14)
            {
                var before = player.Position;
                var delta = knockVel[slot] * GroundMotion.Step;
                var after = GroundMotion.Slide(before, delta, OfficeLayout.PlayerRadius, map);
                var moved = after - before;
                // Elastic wall bounce when launched squarely into a desk or wall.
                if (delta.Length > 0.02 && moved.Length < delta.Length * 0.55)
                    knockVel[slot] = knockVel[slot] * -0.52;
                else
                    knockVel[slot] = knockVel[slot] * (slipping ? 0.94 : 0.86);
                player.Position = after;
                player.Velocity = player.Velocity + moved * Round.TicksPerSecond;
            }
            else
            {
                knockVel[slot] = new PlanPoint();
            }

            if (slipping)
            {
                bool hauling = state != null && state.Holders.ContainsKey(slot);
                slipVel[slot] = GroundMotion.Limit(slipVel[slot] * 0.91 + player.Velocity * 0.13, hauling ? 3.2 : 8.8);
                if (slipVel[slot].Length > 0.18)
                {
                    double slideGain = hauling && !kits[slot].Slipping(tick) ? 0.14 : 0.62;
                    var before = player.Position;
                    var after = GroundMotion.Slide(before, slipVel[slot] * GroundMotion.Step * slideGain,
                        OfficeLayout.PlayerRadius, map);
                    player.Position = after;
                    player.Velocity = (after - before) * Round.TicksPerSecond;
                    if (kits[slot].Slipping(tick))
                        player.Yaw = GroundMotion.Wrap(player.Yaw + Math.Sin(tick * 0.42) * 0.045);
                }
            }
            else
            {
                slipVel[slot] = slipVel[slot] * 0.72;
                if (slipVel[slot].Length < 0.08) slipVel[slot] = new PlanPoint();
            }
        }

        internal void ClearPlayerMotion(int slot)
        {
            if (!ValidPlayer(slot)) return;
            knockVel[slot] = new PlanPoint();
            slipVel[slot] = new PlanPoint();
        }

        private void StepMagnetCart(int floor, CartBody cart)
        {
            if (cart.Floor != floor || cart.Riding) return;
            int driver = Reach.Owner(state, Reach.Handle, active);
            if (!ValidPlayer(driver) || !On(driver, floor) || !kits[driver].HasMod(ComboMod.MagnetCart)) return;
            var map = layout.For(floor);
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!Free(i, floor) || riders[i].OnChair) continue;
                var diff = cart.Position - riders[i].Position;
                double d = diff.Length;
                if (d < 0.75 || d > ShowdownTuning.MagnetCartRadius || !map.Visible(cart.Position, riders[i].Position))
                    continue;
                var pull = diff * (1.0 / d) * (3.4 * GroundMotion.Step);
                var next = GroundMotion.Slide(riders[i].Position, pull, OfficeLayout.PassengerRadius, map);
                riders[i].Position = next;
                riders[i].Velocity = (next - riders[i].Position) * Round.TicksPerSecond;
            }
        }
    }
}
