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
        private readonly int[] cartBowlUntil;
        private readonly int[] cartScoopCooldown;
        private int cartCrewSlot = -1;
        private double cartPrevSpeed;
        private int directorSlipImmuneUntil;
        internal bool ChaosFriendlyFire = true;
        internal int CartCrewSlot { get { return cartCrewSlot; } }

        internal void ForceDownPlayer(int slot)
        {
            if (!ValidPlayer(slot)) return;
            kits[slot].SlowUntil = Math.Max(kits[slot].SlowUntil, now + 180);
            kits[slot].TumbleUntil = Math.Max(kits[slot].TumbleUntil, now + 240);
        }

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

        private void StepCartCrewCarry(CartBody cart, PlayerIntent[] commands)
        {
            int driver = Reach.Owner(state, Reach.Handle, active);

            // 1. If a downed teammate is currently loaded on the cart flatbed
            if (cartCrewSlot >= 0)
            {
                int rider = cartCrewSlot;
                if (!ValidPlayer(rider) || !On(rider, cart.Floor) || cart.Riding || cart.RecoveryCooldown > 0 || !kits[rider].Downed(now))
                {
                    cartCrewSlot = -1;
                }
                else
                {
                    var fwd = PlanPoint.Forward(cart.Yaw);
                    var seatPos = cart.Position + fwd * 0.24;
                    people[rider].Floor = cart.Floor;
                    people[rider].Position = seatPos;
                    people[rider].Yaw = cart.Yaw;
                    people[rider].Velocity = cart.Velocity;
                    knockVel[rider] = new PlanPoint();
                    if (kits[rider].SlowUntil < now + 24) kits[rider].SlowUntil = now + 24;
                    if (kits[rider].TumbleUntil < now + 72) kits[rider].TumbleUntil = now + 72;

                    // 1A. Rolling into the Floor 1 Green Exit auto-revives the carried teammate!
                    if (ExitBetrayal.InGreenExit(people[rider]))
                    {
                        cartCrewSlot = -1;
                        cartScoopCooldown[rider] = now + 100;
                        ClearSlow(rider, ValidPlayer(driver) ? driver : rider);
                        if (ValidPlayer(driver) && driver != rider)
                        {
                            AwardCoins(driver, 60, 80);
                            Tell(driver, Bulletin.AlleyOop);
                        }
                        Tell(rider, Bulletin.AlleyOop);
                        Gag(cart.Floor, -1, -1, Mishap.AlleyOop, cart.Position);
                        return;
                    }

                    // 1B. Brake-slam [Space] or Air-Toss [C] at speed launches teammate as a Human Bowling Ball!
                    double curAbs = Math.Abs(cart.Speed), prevAbs = Math.Abs(cartPrevSpeed);
                    double launchSpeed = Math.Max(curAbs, prevAbs);
                    if (ValidPlayer(driver) && (commands[driver].Brake || commands[driver].TossPressed) && launchSpeed >= 1.2)
                    {
                        double dirSign = (Math.Abs(cartPrevSpeed) > Math.Abs(cart.Speed) ? cartPrevSpeed : cart.Speed) < 0 ? -1.0 : 1.0;
                        cartCrewSlot = -1;
                        cartScoopCooldown[rider] = now + 75;
                        cartBowlUntil[rider] = now + 55;
                        ApplyPlayerImpulse(rider, fwd * (dirSign * Math.Max(11.5, launchSpeed * 2.2)), 50, driver, false);
                        AwardCoins(driver, 25, 45);
                        Tell(driver, Bulletin.CoworkerToss);
                        Tell(rider, Bulletin.CoworkerToss);
                        Gag(cart.Floor, -1, -1, Mishap.Rocket, cart.Position);
                        cartPrevSpeed = cart.Speed;
                        return;
                    }

                    // 1C. Direct Human Battering-Ram collision into Boss / Snitch / Deputies / Director!
                    if (curAbs >= 1.8 && StrikeWithHumanRam(cart.Floor, seatPos, fwd * (cart.Speed < 0 ? -1.0 : 1.0), ValidPlayer(driver) ? driver : rider, rider))
                    {
                        cartCrewSlot = -1;
                        cartScoopCooldown[rider] = now + 90;
                        ClearSlow(rider, ValidPlayer(driver) ? driver : rider);
                        return;
                    }
                }
            }
            else if (ValidPlayer(driver) && !cart.Riding && cart.RecoveryCooldown == 0 && cart.Floor == people[driver].Floor)
            {
                // 2. Scoop a downed teammate right onto the pushcart flatbed!
                for (int other = 0; other < people.Length; ++other)
                {
                    if (other == driver || !On(other, cart.Floor) || !kits[other].Downed(now) || now < cartScoopCooldown[other])
                        continue;
                    if (people[other].Position.DistanceTo(cart.Position) <= 1.60)
                    {
                        cartCrewSlot = other;
                        people[other].Position = cart.Position + PlanPoint.Forward(cart.Yaw) * 0.24;
                        people[other].Yaw = cart.Yaw;
                        AwardCoins(driver, 25, 40);
                        Tell(driver, Bulletin.CoworkerToss);
                        Tell(other, Bulletin.Rescued);
                        Gag(cart.Floor, -1, -1, Mishap.Rocket, cart.Position);
                        break;
                    }
                }
            }

            // 3. Check mid-flight Human Bowling Ball teammates slamming into enemies!
            cartPrevSpeed = cart.Speed;
            for (int s = 0; s < people.Length; ++s)
            {
                if (cartBowlUntil[s] <= now || !On(s, people[s].Floor)) continue;
                double spd = knockVel[s].Length;
                if (spd < 1.8) { cartBowlUntil[s] = 0; continue; }
                var dir = knockVel[s] * (1.0 / spd);
                if (StrikeWithHumanRam(people[s].Floor, people[s].Position, dir, s, s))
                {
                    cartBowlUntil[s] = 0;
                    ClearSlow(s, -1);
                }
            }
        }

        private bool StrikeWithHumanRam(int floor, PlanPoint pos, PlanPoint dir, int creditSlot, int ramSlot)
        {
            if (floor < 0 || floor >= rooms.Length) return false;
            var map = layout.For(floor);
            bool hitAny = false;
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = rooms[floor].Actor(j);
                if (!a.Alive || a.Position.DistanceTo(pos) > 1.55) continue;
                hitAny = true;
                Pull(floor, j, dir * 2.8, 2.8);
                if (!TryAbyssKnockout(floor, j, creditSlot, dir * 2.8, map))
                    HitActor(floor, j, creditSlot, j == 1 ? 2 : 3, false, 1);
                a = rooms[floor].Actor(j);
                if (a.Alive && !Signing(floor, j) && !(j == 1 && a.Attack == Strike.Seal))
                {
                    CancelSpecial(floor, j);
                    Doze(ref a, Math.Max(a.Stunned, now + 90));
                    SetActor(floor, j, a);
                }
            }
            if (directorFloor == floor && director.Alive && director.Position.DistanceTo(pos) <= 1.65)
            {
                hitAny = true;
                director.Position = GroundMotion.Slide(director.Position, dir * 2.8, OfficeLayout.PassengerRadius, map);
                if (!TryDirectorAbyssHit(floor, creditSlot, dir * 2.8, map))
                    HitDirector(creditSlot, 2, 1);
                if (director.Alive && director.Attack != Strike.Audit)
                    Doze(ref director, Math.Max(director.Stunned, now + 85));
            }
            if (!hitAny) return false;
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.BlastWave,
                Floor = floor,
                Owner = creditSlot,
                Born = now,
                FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks,
                Position = pos,
                Target = pos
            });
            if (ValidPlayer(creditSlot)) AwardCoins(creditSlot, 45, 65);
            if (ValidPlayer(ramSlot) && ramSlot != creditSlot) AwardCoins(ramSlot, 25, 45);
            Gag(floor, -1, -1, Mishap.Rocket, pos);
            RecordHighlight(HighlightKind.RocketStrike, 1);
            return true;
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
