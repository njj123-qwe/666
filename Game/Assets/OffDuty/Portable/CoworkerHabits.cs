using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private int personalities, entourage;
        private readonly Pursuit[] detours = new Pursuit[7];
        private readonly PlanPoint[] destinations = new PlanPoint[7];

        private void Cast(int floor, int mix, ref DepartmentState room)
        {
            // Independent stream: a new gag never changes the weapon/supply draw.
            // Use revealed information only. Restoring a ticket restores the cast.
            var random = new Random(10513 + mix * 15739 + floor * 37409);
            var main = (Trait)Choose(ref personalities, 5, random.Next());
            int extras = 31 ^ (1 << ((int)main - 1));
            for (int i = 0; i < riders.Length; ++i)
            {
                if (riders[i].Floor != floor) continue;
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
                if (r.TraitAt > 0 && now - r.TraitAt < (r.Trait == Trait.Sleeper ? 162 : 315)) continue;
                // Do not cancel the stamp the player deliberately called for.
                if (Applicant(floor) >= 0 || OnForm(floor, people[by].Position) ||
                    room.Boss.Attack == Strike.Seal && OnForm(floor, room.Boss.Aim)) continue;
                if (r.Trait == Trait.Sleeper)
                {
                    if (people[by].Velocity.Length < .4) continue;
                    bool drowsy = false;
                    for (int j = 0; j < 4; ++j)
                    {
                        var actor = room.Actor(j);
                        if (!actor.Active(now) || actor.Stunned > now || r.Position.DistanceTo(actor.Position) > 4.65 ||
                            !map.Visible(r.Position, actor.Position)) continue;
                        TripUp(floor, -1, j, Mishap.Bubble, 105);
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
                        room.Boss.Aim.DistanceTo(people[by].Position) < 2.8)
                    {
                        riders[i].TraitAt = now;
                        TripUp(floor, -1, 1, Mishap.Disguise, 102);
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
                if (by < 0 || r.Trait != Trait.Lost || r.Position.Y < 5.85 || !On(by, r.Floor) ||
                    kits[by].RailAt > 0 || r.TraitAt > 0 && now - r.TraitAt < 248) continue;
                // A short wrong turn only. No floor change, no theft from a lift,
                // no override of a catch, a chair shot, a phone or the remote.
                riders[i].TraitAt = now;
                Divert(i, Detour.WrongLift, layout.For(r.Floor).BlueArrival, 78);
                Tell(by, Bulletin.Confused);
            }
            if (next.Finished)
                for (int i = 0; i < kits.Length; ++i) kits[i].RailAt = 0;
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
