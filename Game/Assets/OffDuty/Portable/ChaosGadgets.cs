using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // 0.95 P0 High-risk chaos gadgets (Overloaded Microwave, Wet Coffee Spill,
    // Badge Lanyard Grapple), Emote Pings, and Air-Toss Alley-Oop tracking.
    internal sealed partial class ShowdownPlay
    {
        private readonly ChaosProp[] props = new ChaosProp[ShowdownFrame.MaxProps];
        private int propCount;
        private int microwaveMultiCount, alleyOopCount, grappleSaveCount;

        internal void TriggerEmote(int slot, EmoteKind emote)
        {
            if (!ValidPlayer(slot) || emote == EmoteKind.None) return;
            kits[slot].Emote = emote;
            kits[slot].EmoteAt = now;
            Tell(slot, Bulletin.EmotePing);
        }

        internal void GiveSupply(int slot, Supply item)
        {
            if (ValidPlayer(slot)) kits[slot].Item = item;
        }

        internal bool DropSupplyToFloor(int slot, int floor)
        {
            if (!ValidPlayer(slot) || kits[slot].Item == Supply.None)
            {
                if (ValidPlayer(slot)) Tell(slot, Bulletin.NoTool);
                return false;
            }
            var item = kits[slot].Item;
            var player = people[slot];
            var map = layout.For(floor);
            var spot = GroundMotion.Slide(player.Position, PlanPoint.Forward(player.Yaw) * 1.15, 0.35, map);
            kits[slot].Item = Supply.None;
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.DeliveryCrate,
                Floor = floor,
                Owner = slot,
                Born = Math.Max(1, now - 40), // Instantly landed on floor for teammate pickup
                FuseUntil = now + 880,
                Position = spot,
                Target = new PlanPoint((int)item, 35.77) // Wire-safe sentinel inside [West..East]x[0..South]
            });
            Tell(slot, Bulletin.Placed);
            return true;
        }

        private void SpawnGreedRelic(int floor, FloorMap map)
        {
            PlanPoint[] spots = {
                new PlanPoint(12.0, 22.8),
                new PlanPoint(12.0, 19.6),
                new PlanPoint(18.5, 16.5),
                new PlanPoint(5.5, 16.5),
                map.Annex.Form
            };
            var at = map.Annex.Form;
            for (int i = 0; i < spots.Length; ++i)
            {
                if (map.CanStand(spots[i], 0.55)) { at = spots[i]; break; }
            }
            int relicKind = (campaignStage % 2 == 1) ? 1 : 2;
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.DeliveryCrate,
                Floor = floor,
                Owner = 0,
                Born = 0,
                FuseUntil = now + 600,
                Position = at,
                Target = new PlanPoint(relicKind, 35.88) // Wire-safe High-Risk Greed Relic sentinel
            });
        }

        private void AddProp(ChaosProp prop)
        {
            if (propCount >= props.Length)
            {
                int evict = 0;
                for (int i = 1; i < propCount; ++i)
                    if (props[i].Born < props[evict].Born) evict = i;
                Array.Copy(props, evict + 1, props, evict, propCount - evict - 1);
                --propCount;
            }
            props[propCount++] = prop;
        }

        private bool UseChaosSupply(int slot, int floor, Supply tool)
        {
            var player = people[slot];
            var map = layout.For(floor);
            var forward = PlanPoint.Forward(player.Yaw);
            if (tool == Supply.Microwave)
            {
                var spawn = GroundMotion.Slide(player.Position, forward * 0.78, 0.34, map);
                AddProp(new ChaosProp
                {
                    Kind = ChaosPropKind.Microwave,
                    Floor = floor,
                    Owner = slot,
                    Born = now,
                    FuseUntil = now + ShowdownTuning.MicrowaveFuseTicks,
                    Position = spawn,
                    Velocity = forward * 8.4,
                    Target = spawn
                });
                Tell(slot, Bulletin.ThrowMicrowave);
                return true;
            }
            if (tool == Supply.CoffeeSpill)
            {
                var spot = GroundMotion.Slide(player.Position, forward * 1.45, 0.35, map);
                AddProp(new ChaosProp
                {
                    Kind = ChaosPropKind.CoffeeSpill,
                    Floor = floor,
                    Owner = slot,
                    Born = now,
                    FuseUntil = now + ShowdownTuning.CoffeeSpillDurationTicks,
                    Position = spot,
                    Target = spot
                });
                Tell(slot, Bulletin.SpillPlaced);
                return true;
            }
            if (tool == Supply.Grapple)
                return FireGrapple(slot, floor, player, map, forward);
            return false;
        }

        private bool FireGrapple(int slot, int floor, PlayerBody player, FloorMap map, PlanPoint forward)
        {
            double maxRange = ShowdownTuning.GrappleRange;
            var pullSpot = GroundMotion.Slide(player.Position, forward * 1.15, OfficeLayout.PassengerRadius, map);

            // 1. Prioritize pulling a loose coworker within forward cone.
            int bestRider = -1;
            double bestScore = double.MaxValue;
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!Free(i, floor)) continue;
                var d = riders[i].Position - player.Position;
                double dist = d.Length;
                if (dist < 1.2 || dist > maxRange) continue;
                double yawDiff = Math.Abs(GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - player.Yaw));
                if (yawDiff > 0.42 || !map.CanPassHigh(player.Position, riders[i].Position, 0.25, ShowdownTuning.AirTossClearance))
                    continue;
                double score = yawDiff * 4.0 + dist * 0.12;
                if (score < bestScore) { bestScore = score; bestRider = i; }
            }
            if (bestRider >= 0)
            {
                var from = riders[bestRider].Position;
                ChairSlide.Clear(ref riders[bestRider]);
                riders[bestRider].Detour = Detour.None;
                riders[bestRider].DetourUntil = 0;
                riders[bestRider].Position = pullSpot;
                riders[bestRider].Velocity = (pullSpot - from) * 2.0;
                chuteMovedRiders.Add(bestRider);
                SpawnGrappleBeam(floor, slot, player.Position, from);
                AwardCoins(slot, 25, 40);
                ++grappleSaveCount;
                RecordHighlight(HighlightKind.GrappleSave, grappleSaveCount);
                Gag(floor, -1, -1, Mishap.Grappled, from);
                Tell(slot, Bulletin.GrappleYank);
                return true;
            }

            // 2. Next check teammates (rescue slowed/tumbling ally or prank-yank if ChaosFriendlyFire).
            int bestAlly = -1;
            bestScore = double.MaxValue;
            for (int i = 0; i < people.Length; ++i)
            {
                if (i == slot || !On(i, floor)) continue;
                var d = people[i].Position - player.Position;
                double dist = d.Length;
                if (dist < 1.3 || dist > maxRange) continue;
                double yawDiff = Math.Abs(GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - player.Yaw));
                if (yawDiff > 0.44 || !map.CanPassHigh(player.Position, people[i].Position, 0.25, ShowdownTuning.AirTossClearance))
                    continue;
                bool needsHelp = kits[i].Hurt(now) || kits[i].Tumbling(now);
                if (!needsHelp && !ChaosFriendlyFire) continue;
                double score = (needsHelp ? 0 : 3.0) + yawDiff * 4.0 + dist * 0.1;
                if (score < bestScore) { bestScore = score; bestAlly = i; }
            }
            if (bestAlly >= 0)
            {
                var from = people[bestAlly].Position;
                bool wasHurt = kits[bestAlly].Hurt(now);
                if (wasHurt) ClearSlow(bestAlly, slot);
                var yankDir = player.Position - from;
                double len = yankDir.Length;
                var vel = len > 0.01 ? yankDir * (Math.Min(11.0, len * 1.45) / len) : new PlanPoint();
                ApplyPlayerImpulse(bestAlly, vel, wasHurt ? 12 : 26, slot, !wasHurt);
                SpawnGrappleBeam(floor, slot, player.Position, from);
                AwardCoins(slot, wasHurt ? 35 : 15, 45);
                ++grappleSaveCount;
                RecordHighlight(HighlightKind.GrappleSave, grappleSaveCount);
                Gag(floor, -1, -1, Mishap.Grappled, from);
                Tell(slot, Bulletin.GrappleYank);
                return true;
            }

            // 3. Otherwise yank & stun a rival or Boss!
            int bestFoe = -1;
            bestScore = double.MaxValue;
            for (int j = 0; j < 5; ++j)
            {
                var foe = j < 4 ? rooms[floor].Actor(j) : (directorFloor == floor ? director : default(Manager));
                if (!foe.Alive) continue;
                var d = foe.Position - player.Position;
                double dist = d.Length;
                if (dist < 1.2 || dist > maxRange) continue;
                double yawDiff = Math.Abs(GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - player.Yaw));
                if (yawDiff > 0.44 || !map.Visible(player.Position, foe.Position)) continue;
                double score = yawDiff * 4.0 + dist * 0.1;
                if (score < bestScore) { bestScore = score; bestFoe = j; }
            }
            if (bestFoe >= 0)
            {
                var foe = bestFoe < 4 ? rooms[floor].Actor(bestFoe) : director;
                var from = foe.Position;
                var yank = player.Position - from;
                double len = yank.Length;
                if (len > 1.8)
                {
                    var move = yank * (Math.Min(3.4, len - 1.5) / len);
                    if (bestFoe < 4) Pull(floor, bestFoe, move, 3.4);
                    else director.Position = GroundMotion.Slide(director.Position, move, OfficeLayout.PassengerRadius, map);
                    if (bestFoe < 4) TryAbyssKnockout(floor, bestFoe, slot, move, map);
                    else TryDirectorAbyssHit(floor, slot, move, map);
                }
                if (bestFoe < 4)
                {
                    var a = rooms[floor].Actor(bestFoe);
                    if (!Signing(floor, bestFoe) && !(bestFoe == 1 && a.Attack == Strike.Seal))
                    {
                        CancelSpecial(floor, bestFoe);
                        Doze(ref a, Math.Max(a.Stunned, now + (bestFoe == 1 ? 42 : 70)));
                        SetActor(floor, bestFoe, a);
                    }
                    Gag(floor, -1, bestFoe, Mishap.Grappled, from);
                }
                else if (director.Attack != Strike.Audit)
                {
                    Doze(ref director, Math.Max(director.Stunned, now + 42));
                    Gag(floor, -1, -1, Mishap.Grappled, from);
                    rooms[floor].Victim = Role.Director;
                }
                SpawnGrappleBeam(floor, slot, player.Position, from);
                AwardCoins(slot, 20, 35);
                Tell(slot, Bulletin.GrappleYank);
                return true;
            }

            Tell(slot, Bulletin.NoTarget);
            return false;
        }

        private void SpawnGrappleBeam(int floor, int owner, PlanPoint from, PlanPoint to)
        {
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.GrappleBeam,
                Floor = floor,
                Owner = owner,
                Born = now,
                FuseUntil = now + ShowdownTuning.GrappleBeamTicks,
                Position = from,
                Target = to
            });
        }

        private void StepChaosProps()
        {
            int save = 0;
            for (int i = 0; i < propCount; ++i)
            {
                var p = props[i];
                if (p.Floor < 0 || p.Floor >= rooms.Length) continue;
                var map = layout.For(p.Floor);
                if (p.Kind == ChaosPropKind.Microwave)
                {
                    if (p.Velocity.Length > 0.12)
                    {
                        var step = p.Velocity * GroundMotion.Step;
                        var next = p.Position + step;
                        if (map.CanPassHigh(p.Position, next, 0.30, 1.35))
                        {
                            p.Position = next;
                            p.Velocity = p.Velocity * 0.93;
                        }
                        else
                        {
                            var slid = GroundMotion.Slide(p.Position, step, 0.30, map);
                            var moved = slid - p.Position;
                            p.Position = slid;
                            p.Velocity = moved.Length < step.Length * 0.5 ? p.Velocity * -0.62 : p.Velocity * 0.78;
                        }
                    }
                    else p.Velocity = new PlanPoint();

                    if (now >= p.FuseUntil)
                    {
                        DetonateMicrowave(p);
                        props[save++] = new ChaosProp
                        {
                            Kind = ChaosPropKind.BlastWave,
                            Floor = p.Floor,
                            Owner = p.Owner,
                            Born = now,
                            FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks,
                            Position = p.Position,
                            Target = p.Position
                        };
                        continue;
                    }
                    props[save++] = p;
                }
                else if (p.Kind == ChaosPropKind.CoffeeSpill)
                {
                    if (now >= p.FuseUntil) continue;
                    StepCoffeeSpill(p, map);
                    props[save++] = p;
                }
                else if (p.Kind == ChaosPropKind.DeliveryCrate)
                {
                    bool shared = Math.Abs(p.Target.Y - 35.77) < 0.05;
                    bool greed = Math.Abs(p.Target.Y - 35.88) < 0.05;
                    if (greed) p.FuseUntil = now + 600; // Keep unclaimed Greed Relic alive & wire-safe (<= now+900)
                    else if (now >= p.FuseUntil) continue;
                    int age = now - p.Born;
                    // On landing tick (age == 40), bonk nearby rivals (airdrop crates only)!
                    if (!shared && !greed && age == 40)
                    {
                        for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
                        {
                            var a = rooms[p.Floor].Actor(j);
                            if (!a.Alive || a.Position.DistanceTo(p.Position) > 2.2) continue;
                            HitActor(p.Floor, j, 0, 2, false, 1);
                            a = rooms[p.Floor].Actor(j);
                            if (a.Alive && !(j == 1 && a.Attack == Strike.Seal))
                            {
                                Doze(ref a, Math.Max(a.Stunned, now + 80));
                                SetActor(p.Floor, j, a);
                            }
                        }
                    }
                    // After landing, any player touching the crate grabs a Supply, Shared Tool, or High-Risk Greed Relic!
                    bool claimed = false;
                    if (greed || age >= 40)
                    {
                        for (int slot = 0; slot < people.Length; ++slot)
                        {
                            if (!On(slot, p.Floor) || people[slot].Position.DistanceTo(p.Position) > 1.35) continue;
                            if (shared && slot == p.Owner && age < 75) continue; // 0.7s drop grace for sharer
                            if (greed)
                            {
                                int relicKind = (int)Math.Round(p.Target.X);
                                if (relicKind == 1)
                                {
                                    // Chairman's Encrypted Gold Hard Drive: +250c team bonus + Overclock + Turbo,
                                    // BUT wakes/enrages Boss immediately & leaves a slapstick spill behind!
                                    AwardFloorCoins(p.Floor, slot, 250, 120);
                                    kits[slot].Mods |= ComboMod.Overclock;
                                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 450);
                                    if (rooms[p.Floor].Boss.Alive)
                                    {
                                        rooms[p.Floor].Boss.Wakes = Math.Min(rooms[p.Floor].Boss.Wakes, now);
                                        rooms[p.Floor].Boss.Ready = Math.Min(rooms[p.Floor].Boss.Ready, now + 18);
                                    }
                                    var behind = GroundMotion.Slide(p.Position, PlanPoint.Forward(people[slot].Yaw + Math.PI) * 1.1, 0.35, map);
                                    AddProp(new ChaosProp { Kind = ChaosPropKind.CoffeeSpill, Floor = p.Floor, Owner = slot,
                                        Born = now, FuseUntil = now + ShowdownTuning.CoffeeSpillDurationTicks, Position = behind, Target = behind });
                                }
                                else
                                {
                                    // Expired 996 Nitro Americano: +200c + 9s Super Rush + free Microwave,
                                    // BUT triggers an immediate hilarious caffeine slip-lunge & floor spill!
                                    AwardCoins(slot, 200, 100);
                                    kits[slot].RushUntil = Math.Max(kits[slot].RushUntil, now + 400);
                                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 450);
                                    kits[slot].Item = Supply.Microwave;
                                    kits[slot].SlipUntil = now + 140;
                                    ApplyPlayerImpulse(slot, PlanPoint.Forward(people[slot].Yaw) * 8.5, 16);
                                    AddProp(new ChaosProp { Kind = ChaosPropKind.CoffeeSpill, Floor = p.Floor, Owner = slot,
                                        Born = now, FuseUntil = now + ShowdownTuning.CoffeeSpillDurationTicks, Position = p.Position, Target = p.Position });
                                }
                                AddProp(new ChaosProp { Kind = ChaosPropKind.BlastWave, Floor = p.Floor, Owner = slot,
                                    Born = now, FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks, Position = p.Position, Target = p.Position });
                                Gag(p.Floor, -1, -1, Mishap.Explosion, p.Position);
                                Tell(slot, Bulletin.CrateLoot);
                            }
                            else if (shared)
                            {
                                int raw = (int)Math.Round(p.Target.X);
                                if (raw >= 1 && raw <= (int)Supply.Grapple) kits[slot].Item = (Supply)raw;
                                if (slot != p.Owner && ValidPlayer(p.Owner)) AwardCoins(p.Owner, 15, 25);
                                Tell(slot, Bulletin.CrateLoot);
                            }
                            else
                            {
                                Supply[] chaosPool = { Supply.Microwave, Supply.CoffeeSpill, Supply.Grapple };
                                kits[slot].Item = chaosPool[(now + slot) % chaosPool.Length];
                                AwardCoins(slot, 35, 30);
                                Tell(slot, Bulletin.CrateLoot);
                            }
                            claimed = true;
                            break;
                        }
                    }
                    if (!claimed) props[save++] = p;
                }
                else if (p.Kind == ChaosPropKind.GrappleBeam || p.Kind == ChaosPropKind.BlastWave)
                {
                    if (now >= p.FuseUntil) continue;
                    props[save++] = p;
                }
            }
            propCount = save;
        }

        private void DetonateMicrowave(ChaosProp bomb)
        {
            int floor = bomb.Floor;
            var map = layout.For(floor);
            var center = bomb.Position;
            int hits = 0;

            // 1. Blast all rivals, Boss, and KPI Director inside blast radius.
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = rooms[floor].Actor(j);
                if (!a.Alive) continue;
                var diff = a.Position - center;
                double d = diff.Length;
                if (d > ShowdownTuning.MicrowaveBlastRadius ||
                    !map.CanPassHigh(center, a.Position, 0.1, ShowdownTuning.AirTossClearance)) continue;
                ++hits;
                var dir = d > 0.05 ? diff * (1.0 / d) : new PlanPoint(0, 1);
                Pull(floor, j, dir * 3.4, 3.4);
                bool abyss = TryAbyssKnockout(floor, j, bomb.Owner, dir * 3.4, map);
                if (!abyss)
                {
                    int dmg = j == 1 ? ShowdownTuning.MicrowaveBossDamage : ShowdownTuning.MicrowaveDamage;
                    // Stage 4 · 28F KPI Auditor weak-point: Microwave deals +2 bonus Audit Break damage!
                    if (j == 1 && rooms[floor].BossArchetype == BossKind.KpiAuditor) dmg += 2;
                    HitActor(floor, j, bomb.Owner, dmg, false, 1);
                }
                a = rooms[floor].Actor(j);
                if (a.Alive && !Signing(floor, j) && !(j == 1 && a.Attack == Strike.Seal))
                {
                    Doze(ref a, Math.Max(a.Stunned, now + (j == 1 ? 75 : 130)));
                    SetActor(floor, j, a);
                }
            }
            if (directorFloor == floor && director.Alive)
            {
                var diff = director.Position - center;
                double d = diff.Length;
                if (d <= ShowdownTuning.MicrowaveBlastRadius &&
                    map.CanPassHigh(center, director.Position, 0.1, ShowdownTuning.AirTossClearance))
                {
                    ++hits;
                    var dir = d > 0.05 ? diff * (1.0 / d) : new PlanPoint(0, 1);
                    director.Position = GroundMotion.Slide(director.Position, dir * 3.0, OfficeLayout.PassengerRadius, map);
                    if (!TryDirectorAbyssHit(floor, bomb.Owner, dir * 3.0, map))
                        HitDirector(bomb.Owner, ShowdownTuning.MicrowaveBossDamage, 1);
                    if (director.Alive && director.Attack != Strike.Audit)
                        Doze(ref director, Math.Max(director.Stunned, now + 70));
                }
            }

            // 2. Scatter loose coworkers onto spinning chairs away from the blast!
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!Free(i, floor)) continue;
                var diff = riders[i].Position - center;
                double d = diff.Length;
                if (d > ShowdownTuning.MicrowaveFriendlyRadius || d < 0.01) continue;
                double yaw = Math.Atan2(diff.X, -diff.Y);
                ChairSlide.Launch(ref riders[i], now, Math.Max(0, bomb.Owner), yaw, false);
                riders[i].Velocity = PlanPoint.Forward(yaw) * 7.8;
            }

            // 3. Slapstick launch players (owner always if standing on it; teammates when ChaosFriendlyFire is on)!
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor)) continue;
                bool isOwner = i == bomb.Owner;
                if (!isOwner && !ChaosFriendlyFire) continue;
                var diff = people[i].Position - center;
                double d = diff.Length;
                if (d > ShowdownTuning.MicrowaveFriendlyRadius) continue;
                var dir = d > 0.05 ? diff * (1.0 / d) : PlanPoint.Forward(people[i].Yaw + Math.PI);
                double scale = Math.Max(0.45, 1.0 - d / (ShowdownTuning.MicrowaveFriendlyRadius + 0.5));
                ApplyPlayerImpulse(i, dir * (11.5 * scale), ShowdownTuning.TumbleBlastTicks, bomb.Owner, !isOwner);
            }

            Gag(floor, -1, -1, Mishap.Explosion, center);
            if (ValidPlayer(bomb.Owner))
            {
                Tell(bomb.Owner, Bulletin.MicrowaveBoom);
                if (hits >= 2)
                {
                    ++microwaveMultiCount;
                    AwardCoins(bomb.Owner, ShowdownTuning.CoinMicrowaveMulti, 65);
                    RecordHighlight(HighlightKind.MicrowaveBlast, hits);
                }
                else if (hits == 1)
                {
                    AwardCoins(bomb.Owner, 20, 35);
                }
                if (perks[bomb.Owner] == 1 && hits > 0)
                    AwardCoins(bomb.Owner, 35, 25); // Demolitionist perk bonus!
            }
        }

        private void StepCoffeeSpill(ChaosProp spill, FloorMap map)
        {
            int floor = spill.Floor;
            var center = spill.Position;
            double radius = ShowdownTuning.CoffeeSpillRadius;

            // Slip rivals & Boss
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = rooms[floor].Actor(j);
                if (!a.Alive || a.Stunned > now || Signing(floor, j)) continue;
                int key = floor * ShowdownTuning.ActorsPerFloor + j;
                if (slipImmuneUntil[key] > now) continue;
                if (j == 1 && a.Attack == Strike.Seal) continue;
                if (a.Position.DistanceTo(center) > radius) continue;
                int stun = j == 1 ? 48 : 92;
                var push = PlanPoint.Forward(a.Yaw) * 1.8;
                Pull(floor, j, push, 1.8);
                a = rooms[floor].Actor(j);
                CancelSpecial(floor, j);
                Doze(ref a, Math.Max(a.Stunned, now + stun));
                SetActor(floor, j, a);
                slipImmuneUntil[key] = now + stun + 100;
                Gag(floor, -1, j, Mishap.CoffeeSlip, a.Position);
                if (ValidPlayer(spill.Owner)) AwardCoins(spill.Owner, 15, 30);
            }
            if (directorFloor == floor && director.Alive && director.Stunned <= now &&
                directorSlipImmuneUntil <= now && director.Attack != Strike.Audit &&
                director.Position.DistanceTo(center) <= radius)
            {
                director.Position = GroundMotion.Slide(director.Position, PlanPoint.Forward(director.Yaw) * 1.6,
                    OfficeLayout.PassengerRadius, map);
                Doze(ref director, Math.Max(director.Stunned, now + 45));
                directorSlipImmuneUntil = now + 150;
                Gag(floor, -1, -1, Mishap.CoffeeSlip, director.Position);
                rooms[floor].Victim = Role.Director;
                if (ValidPlayer(spill.Owner)) AwardCoins(spill.Owner, 20, 35);
            }

            // Slip players (after brief 0.5s grace for owner; teammates slip if ChaosFriendlyFire is on)
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor) || kits[i].Slipping(now)) continue;
                bool isOwner = i == spill.Owner;
                if (isOwner && now - spill.Born < 25) continue;
                if (!isOwner && !ChaosFriendlyFire) continue;
                if (people[i].Position.DistanceTo(center) > radius - 0.15) continue;
                kits[i].SlipUntil = now + ShowdownTuning.SlipDurationTicks;
                var dir = people[i].Velocity.Length > 0.3
                    ? people[i].Velocity * (1.0 / people[i].Velocity.Length)
                    : PlanPoint.Forward(people[i].Yaw);
                ApplyPlayerImpulse(i, dir * 6.2, 16, spill.Owner, !isOwner);
                Tell(i, Bulletin.Slipped);
            }
        }

        private static bool FindVoidGapHit(FloorMap map, PlanPoint pos, PlanPoint push, out PlanPoint gapCenter)
        {
            gapCenter = new PlanPoint();
            if (map == null || map.Blocks == null) return false;
            var probe = pos + GroundMotion.Limit(push, 1.35);
            for (int k = 0; k < map.Blocks.Count; ++k)
            {
                var b = map.Blocks[k];
                if (b.Kind != BlockKind.VoidGap) continue;
                if (b.IntersectsSweep(pos, probe, 0.72))
                {
                    gapCenter = b.Center;
                    return true;
                }
            }
            return false;
        }

        internal bool TryAbyssKnockout(int floor, int actorSlot, int attacker, PlanPoint push, FloorMap map)
        {
            var a = rooms[floor].Actor(actorSlot);
            if (!a.Alive || Signing(floor, actorSlot)) return false;
            PlanPoint gap;
            if (!FindVoidGapHit(map, a.Position, push, out gap)) return false;
            int dmg = actorSlot == 1 ? 4 : Math.Max(4, a.Health);
            if (actorSlot == 1 && rooms[floor].BossArchetype == BossKind.KpiAuditor) dmg += 2;
            HitActor(floor, actorSlot, attacker, dmg, false, 1);
            a = rooms[floor].Actor(actorSlot);
            if (a.Alive && !(actorSlot == 1 && a.Attack == Strike.Seal))
            {
                CancelSpecial(floor, actorSlot);
                Doze(ref a, Math.Max(a.Stunned, now + 110));
                SetActor(floor, actorSlot, a);
            }
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.BlastWave,
                Floor = floor,
                Owner = Math.Max(0, attacker),
                Born = now,
                FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks,
                Position = gap,
                Target = gap
            });
            Gag(floor, -1, actorSlot, Mishap.Explosion, gap);
            if (ValidPlayer(attacker))
            {
                AwardCoins(attacker, 100, 120);
                RecordHighlight(HighlightKind.MicrowaveBlast, 3);
            }
            return true;
        }

        internal bool TryDirectorAbyssHit(int floor, int attacker, PlanPoint push, FloorMap map)
        {
            if (directorFloor != floor || !director.Alive) return false;
            PlanPoint gap;
            if (!FindVoidGapHit(map, director.Position, push, out gap)) return false;
            HitDirector(attacker, 4, 1);
            if (director.Alive && director.Attack != Strike.Audit)
                Doze(ref director, Math.Max(director.Stunned, now + 90));
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.BlastWave,
                Floor = floor,
                Owner = Math.Max(0, attacker),
                Born = now,
                FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks,
                Position = gap,
                Target = gap
            });
            Gag(floor, -1, -1, Mishap.Explosion, gap);
            rooms[floor].Victim = Role.Director;
            if (ValidPlayer(attacker))
            {
                AwardCoins(attacker, 100, 120);
                RecordHighlight(HighlightKind.MicrowaveBlast, 3);
            }
            return true;
        }
    }
}
