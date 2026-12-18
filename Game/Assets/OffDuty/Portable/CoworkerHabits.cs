using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private int personalities, entourage;
        private readonly Pursuit[] detours;
        private readonly PlanPoint[] destinations;
        private readonly int[] traitImmuneUntil;
        private readonly int[] bossTraitTier;
        private readonly int[] bossTraitLastAt;

        private int TraitKey(int floor, int actorIndex)
        {
            return floor * ShowdownTuning.ActorsPerFloor + actorIndex;
        }

        private bool TraitImmune(int floor, int actorIndex)
        {
            return traitImmuneUntil[TraitKey(floor, actorIndex)] > now;
        }

        private int ApplyTraitStun(int floor, int actorIndex, bool slacker)
        {
            int duration;
            int immunity;
            if (actorIndex == 1)
            {
                if (bossTraitLastAt[floor] > 0 && now - bossTraitLastAt[floor] >= ShowdownTuning.BossTraitDecayTicks)
                    bossTraitTier[floor] = 0;
                int tier = bossTraitTier[floor];
                if (slacker)
                    duration = tier == 0 ? ShowdownTuning.SlackerBossStunBaseTicks :
                        tier == 1 ? ShowdownTuning.SlackerBossStunMidTicks : ShowdownTuning.SlackerBossStunMinTicks;
                else
                    duration = tier == 0 ? ShowdownTuning.SleeperBossStunBaseTicks :
                        tier == 1 ? ShowdownTuning.SleeperBossStunMidTicks : ShowdownTuning.SleeperBossStunMinTicks;
                immunity = ShowdownTuning.BossTraitImmunityBaseTicks +
                    Math.Min(2, tier) * ShowdownTuning.BossTraitImmunityStepTicks;
                bossTraitTier[floor] = Math.Min(2, tier + 1);
                bossTraitLastAt[floor] = now;
            }
            else
            {
                duration = ShowdownTuning.SleeperStunTicks;
                immunity = ShowdownTuning.NonBossTraitImmunityTicks;
            }
            traitImmuneUntil[TraitKey(floor, actorIndex)] = now + duration + immunity;
            return duration;
        }

        private void Cast(int floor, int mix, ref DepartmentState room)
        {
            // Independent stream: a new gag never changes the weapon/supply draw.
            // Use revealed information only. Restoring a ticket restores the cast.
            var random = new Random(10513 + mix * 15739 + floor * 37409);
            var main = (Trait)Choose(ref personalities, 5, random.Next());
            int extras = 31 ^ (1 << ((int)main - 1));
            bool chaosTraits = campaignStage > 0 || rooms[floor].Number == 2 || rooms[floor].Number == 50 || isExplore;
            for (int i = 0; i < riders.Length; ++i)
            {
                if (riders[i].Floor != floor) continue;
                if (chaosTraits && i >= 1 && (i + floor) % 2 == 1)
                    riders[i].Trait = (i % 2 == 1) ? Trait.Workaholic : Trait.Clinger;
                else
                    riders[i].Trait = i < 4 ? main : (Trait)Choose(ref extras, 5, random.Next());
                detours[i] = new Pursuit();
            }
            room.Left = Hire((Role)Choose(ref entourage, 6, random.Next()), false);
            room.Right = Hire((Role)Choose(ref entourage, 6, random.Next()), true);
        }

        private bool Concealed(int slot)
        {
            string held;
            if (!state.Holders.TryGetValue(slot, out held)) return false;
            for (int i = 0; i < riders.Length; ++i)
                if (riders[i].Id == held && riders[i].Trait == Trait.Shy && riders[i].Showing(now)) return true;
            return false;
        }

        private void Personalities(int floor, ref DepartmentState room)
        {
            var map = layout.For(floor);
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active || r.Floor != floor || state.Returns.ContainsKey(r.Id)) continue;
                int by = Reach.Owner(state, r.Id, active);
                if (by < 0 || !On(by, floor) || kits[by].RailAt > 0) continue;
                if (r.TraitAt > 0 && now - r.TraitAt < (r.Trait == Trait.Sleeper ? ShowdownTuning.SleeperCooldownTicks : ShowdownTuning.DefaultTraitCooldownTicks)) continue;
                // Do not cancel the stamp the player deliberately called for.
                if (Applicant(floor) >= 0 || OnForm(floor, people[by].Position) ||
                    room.Boss.Attack == Strike.Seal && OnForm(floor, room.Boss.Aim)) continue;
                if (r.Trait == Trait.Sleeper)
                {
                    if (people[by].Velocity.Length < .4) continue;
                    bool drowsy = false;
                    for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
                    {
                        var actor = room.Actor(j);
                        // Never cancel any active telegraphed boss attack (locked Seal or Pie),
                        // and enforce per-target immunity + diminishing returns on the boss.
                        if (!actor.Active(now) || actor.Stunned > now || TraitImmune(floor, j) ||
                            j == 1 && actor.Attack != Strike.Waiting ||
                            r.Position.DistanceTo(actor.Position) > 4.65 ||
                            !map.Visible(r.Position, actor.Position)) continue;
                        int duration = ApplyTraitStun(floor, j, false);
                        TripUp(floor, -1, j, Mishap.Bubble, duration);
                        drowsy = true;
                    }
                    if (!drowsy) continue;
                    riders[i].TraitAt = now;
                    Tell(by, Bulletin.Asleep);
                }
                else if (room.Boss.Active(now) && room.Boss.Stunned <= now &&
                    r.Position.DistanceTo(room.Boss.Position) < 10 && map.Visible(room.Boss.Position, r.Position))
                {
                    if (r.Trait == Trait.Shy)
                    {
                        riders[i].TraitAt = now;
                        Tell(by, Bulletin.Hide);
                    }
                    else if (r.Trait == Trait.Slacker && room.Boss.Attack != Strike.Waiting &&
                        !TraitImmune(floor, 1) &&
                        room.Boss.Aim.DistanceTo(people[by].Position) < 2.8)
                    {
                        riders[i].TraitAt = now;
                        int duration = ApplyTraitStun(floor, 1, true);
                        TripUp(floor, -1, 1, Mishap.Disguise, duration);
                        Tell(by, Bulletin.FakeWork);
                    }
                }
            }
        }

        private void FinishJokes(Snapshot next)
        {
            if (state == null) return;
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (next.Returns.ContainsKey(r.Id)) backAtDesk[i] = now + 250;
                if (!r.Active || Reach.Owner(next, r.Id) >= 0 || next.Seats.Contains(r.Id) ||
                    next.Returns.ContainsKey(r.Id) || next.Finished || r.OnChair || next.Progress[r.Id] != 0)
                {
                    riders[i].Detour = Detour.None;
                    riders[i].DetourUntil = 0;
                    if (!r.OnChair || !r.Active || next.Finished) riders[i].RailAt = 0;
                    continue;
                }
                int by = Reach.Owner(state, r.Id, active);
                if (by < 0 || (r.Trait != Trait.Lost && r.Trait != Trait.Workaholic) || r.Position.Y < 5.85 || !On(by, r.Floor) ||
                    kits[by].RailAt > 0 || r.TraitAt > 0 && now - r.TraitAt < 248) continue;
                // A short wrong turn or Workaholic sprint back to desk to save PPT!
                riders[i].TraitAt = now;
                if (r.Trait == Trait.Workaholic)
                {
                    Divert(i, Detour.WrongLift, layout.For(r.Floor).Stations[Math.Min(i, layout.For(r.Floor).Stations.Count - 1)], 95);
                    Tell(by, Bulletin.WorkaholicBolt);
                }
                else
                {
                    Divert(i, Detour.WrongLift, layout.For(r.Floor).BlueArrival, 78);
                    Tell(by, Bulletin.Confused);
                }
            }
            if (next.Finished)
                for (int i = 0; i < kits.Length; ++i) kits[i].RailAt = 0;
        }

        internal double CartStruggleWobble(Snapshot current, CartBody cart, int driver)
        {
            if (cart.Riding || cart.Position.Y <= 6.5 || cart.Floor < 0 || cart.Floor >= rooms.Length) return 0;
            int floor = cart.Floor;
            bool chaosFloor = campaignStage > 0 || rooms[floor].Number == 2 || rooms[floor].Number == 50 || isExplore;
            if (!chaosFloor) return 0;
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active || r.Floor != floor || r.Trait != Trait.Workaholic || !current.Seats.Contains(r.Id)) continue;
                int cycle = (now + i * 73) % 225;
                if (cycle < 34)
                {
                    if (cycle == 0)
                    {
                        riders[i].TraitAt = now;
                        if (ValidPlayer(driver) && On(driver, floor)) Tell(driver, Bulletin.WorkaholicBolt);
                    }
                    return Math.Sin(now * 0.55 + i) * 0.028;
                }
            }
            return 0;
        }

        private void Divert(int i, Detour kind, PlanPoint goal, int ticks)
        {
            riders[i].Detour = kind;
            riders[i].DetourUntil = now + ticks;
            destinations[i] = goal;
            detours[i] = new Pursuit();
        }

        private bool FollowDetour(int i, ref PassengerBody rider)
        {
            if (rider.Detour == Detour.None) return false;
            var map = layout.For(rider.Floor);
            var before = rider.Position;
            var goal = destinations[i];
            if (rider.DetourUntil <= now || !Free(i, rider.Floor) || rider.OnChair || before.Y < 4.5 ||
                before.DistanceTo(goal) <= .34)
            {
                rider.Detour = Detour.None;
                rider.DetourUntil = 0;
                return false;
            }
            double speed = rider.Detour == Detour.Credit ? 5.6 : rider.Detour == Detour.WrongLift ? 2.9 : 2.5;
            rider.Position = detours[i].Move(map, before, goal, speed, now);
            rider.Velocity = (rider.Position - before) * Round.TicksPerSecond;
            if (rider.Velocity.Length > 0) rider.Yaw = Math.Atan2(rider.Velocity.X, -rider.Velocity.Y);
            return true;
        }
    }
}
