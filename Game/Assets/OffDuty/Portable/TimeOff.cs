using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private readonly int[] signing;
        private readonly int[] looking;
        private readonly bool[] wasUsing;

        // Stopping on the document for a quarter second calls the boss.
        // Simply crossing this busy aisle must never summon reinforcements.
        private int Applicant(int floor)
        {
            if (rooms[floor].Approved) return -1;
            var site = layout.For(floor).Annex;
            for (int i = 0; i < kits.Length; ++i)
                if (On(i, floor) && signing[i] >= 12 &&
                    people[i].Position.DistanceTo(site.Form) <= AnnexPlan.SignRadius) return i;
            return -1;
        }

        private void RequestLeave(int i, int floor)
        {
            var map = layout.For(floor);
            if (map.SideOpen || people[i].Position.DistanceTo(map.Annex.Form) > AnnexPlan.SignRadius ||
                people[i].Velocity.Length > .6)
            {
                signing[i] = 0;
                return;
            }
            if (++signing[i] != 12) return;
            if (rooms[floor].Boss.Maximum == 0) rooms[floor].Boss = Spawn(floor, true);
            if (!rooms[floor].Boss.Alive) return;
            Tell(i, Bulletin.CalledBoss);
            // Do not cancel a telegraphed attack. He can sign on the next one.
            var boss = rooms[floor].Boss;
            if (boss.Attack == Strike.Waiting)
                rooms[floor].Boss.Ready = Math.Max(boss.Wakes, Math.Min(now + 12, boss.Ready));
        }

        private bool OnForm(int floor, PlanPoint aim)
        {
            return !rooms[floor].Approved && aim.DistanceTo(layout.For(floor).Annex.Form) <= AnnexPlan.SignRadius;
        }

        private void Approve(int floor, bool forged)
        {
            if (rooms[floor].Approved) return;
            rooms[floor].SignedAt = now;
            rooms[floor].Forged = forged;
            if (!rooms[floor].Found) rooms[floor].DoorTick = now;
            layout.Unlock(floor);
            // Stage 3 · 23F Stream Producer weak-point: luring Boss onto the PTO Leave Form
            // short-circuits the broadcast for 4 damage + 150-tick stun!
            if (rooms[floor].BossArchetype == BossKind.StreamProducer && rooms[floor].Boss.Alive)
            {
                Damage(floor, true, -1, 4, 1);
                if (rooms[floor].Boss.Alive)
                {
                    Doze(ref rooms[floor].Boss, Math.Max(rooms[floor].Boss.Stunned, now + 150));
                    Gag(floor, -1, 1, Mishap.Explosion, rooms[floor].Boss.Position);
                }
            }
            for (int i = 0; i < kits.Length; ++i)
            {
                if (On(i, floor))
                {
                    // Eight seconds to make the detour. The document is a one-shot,
                    // and never marks a colleague delivered or changes the quota.
                    kits[i].RushUntil = Math.Max(kits[i].RushUntil, now + 400);
                    AwardCoins(i, ShowdownTuning.CoinLeaveApproval, 40);
                    Tell(i, forged ? Bulletin.Shortcut : Bulletin.Approved);
                }
                else if (active[i] && people[i].Floor != floor)
                {
                    kits[i].BoostUntil = Math.Max(kits[i].BoostUntil, now + ShowdownTuning.CrossFloorHelpTicks);
                    AwardCoins(i, ShowdownTuning.CoinLeaveApproval / 2, 20);
                    Tell(i, Bulletin.CrossHelp);
                }
            }
        }

        private void Dolly(int slot, int floor, PlayerIntent cmd)
        {
            bool press = useEdge[slot];
            var map = layout.For(floor);
            var rail = map.Annex.Rail;
            if (rail == null || !map.SideOpen) return;
            string held;
            state.Holders.TryGetValue(slot, out held);
            if (cmd.Brake || held == Reach.Handle)
            {
                kits[slot].RailAt = 0;
                return;
            }
            if (kits[slot].RailAt == 0)
            {
                if (!press || people[slot].Focus.UseTarget != null ||
                    people[slot].Position.DistanceTo(rail.Start) > CameraRail.Boarding) return;
                kits[slot].RailAt = now;
                looking[slot] = 0;
                Tell(slot, Bulletin.Rail);
                RecordHighlight(HighlightKind.ApprovedRail, 1);
            }

            var player = people[slot];
            double metres = (now - kits[slot].RailAt - 9) * CameraRail.Step;
            var before = player.Position;
            var slide = GroundMotion.Limit(rail.At(metres) - before, CameraRail.Step);
            player.Position = GroundMotion.Slide(before, slide, OfficeLayout.PlayerRadius, map);
            player.Velocity = (player.Position - before) * Round.TicksPerSecond;
            // Follow bends with a level horizon and bounded yaw. Manual mouse
            // input always wins, including slow turns and pauses to look back.
            if (Math.Abs(cmd.YawDelta) + Math.Abs(cmd.PitchDelta) > .001) looking[slot] = now + 34;
            if (now >= looking[slot])
            {
                var ahead = rail.At(metres + 5.25) - player.Position;
                double yaw = metres > rail.Length - 6 ? 0 : Math.Atan2(ahead.X, -ahead.Y);
                double turn = GroundMotion.Wrap(yaw - player.Yaw);
                player.Yaw = GroundMotion.Wrap(player.Yaw + Math.Sign(turn) * Math.Min(.062, Math.Abs(turn) * .19));
                player.Pitch += Math.Max(-.02, Math.Min(.02, (-.076 - player.Pitch) * .084));
            }
            if (metres >= rail.Length + .36)
            {
                kits[slot].RailAt = 0;
                player.Velocity = new PlanPoint();
                Tell(slot, Bulletin.Alight);
            }
            people[slot] = player;
        }

        private bool TrackPassenger(int i, ref PassengerBody rider)
        {
            var map = layout.For(rider.Floor);
            var rail = map.Annex.Rail;
            if (rail == null || !map.SideOpen) return false;
            int owner = Reach.Owner(state, rider.Id, active);
            bool dragged = owner >= 0 && On(owner, rider.Floor) && kits[owner].RailAt > 0;
            if (!dragged)
            {
                if (!rider.OnChair || !Free(i, rider.Floor) || wingCalls[i] > now)
                {
                    rider.RailAt = 0;
                    return false;
                }
                if (rider.RailAt == 0)
                {
                    if (!rider.Rolling || rider.Position.DistanceTo(rail.Start) > 1.24) return false;
                    rider.RailAt = now;
                    Tell(rider.SlideSlot, Bulletin.Rail);
                }
            }
            else rider.RailAt = 0;
            int began = dragged ? kits[owner].RailAt : rider.RailAt;
            double metres = (now - began - 9) * CameraRail.Step + (dragged ? 1.26 : 0);
            var start = rider.Position;
            var goal = rail.At(metres);
            if (dragged && metres > 0 && metres < rail.Length)
            {
                // Stagger the two seats. Blend back to the centreline before
                // the lens so every arrival has the same safe braking space.
                var tangent = rail.At(metres + 2.7) - rail.At(metres - 2.7);
                double weight = Math.Min(1, Math.Min(metres / 2.8, (rail.Length - metres) / 4));
                goal += new PlanPoint(-tangent.Y, tangent.X) * (.66 * weight / Math.Max(.01, tangent.Length));
            }
            if (dragged && metres > rail.Length)
                goal += new PlanPoint(0, -Math.Min(1.26, metres - rail.Length));
            var delta = GroundMotion.Limit(goal - start, .25);
            rider.Position = GroundMotion.Slide(start, delta, OfficeLayout.PassengerRadius, map);
            rider.Velocity = (rider.Position - start) * Round.TicksPerSecond;
            if (rider.Velocity.Length > 0)
                rider.Yaw = Math.Atan2(rider.Velocity.X, -rider.Velocity.Y);
            if (!dragged)
            {
                rider.SlideMetres += start.DistanceTo(rider.Position);
                if (metres >= rail.Length)
                {
                    rider.RailAt = 0;
                    rider.Velocity = new PlanPoint();
                    if (On(rider.SlideSlot, rider.Floor)) Tell(rider.SlideSlot, Bulletin.Alight);
                }
            }
            return true;
        }
    }
}
