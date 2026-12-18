using System;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private void Gag(int f, int by, int target, Mishap what, PlanPoint pos)
        {
            rooms[f].Clash = what;
            rooms[f].ClashHere = pos;
            rooms[f].ClashAt = now;
            rooms[f].Instigator = by < 0 ? Role.None : rooms[f].Job(by);
            rooms[f].Victim = target < 0 ? Role.None : rooms[f].Job(target);
        }

        private void SetActor(int f, int who, Manager actor)
        {
            if (who == 0) rooms[f].Snitch = actor;
            else if (who == 1) rooms[f].Boss = actor;
            else if (who == 2) rooms[f].Left.Body = actor;
            else rooms[f].Right.Body = actor;
        }

        private void CancelSpecial(int f, int who)
        {
            if (who == 2) rooms[f].Left.Until = 0;
            if (who == 3) rooms[f].Right.Until = 0;
        }

        private bool Signing(int f, int j)
        {
            var b = rooms[f].Boss;
            return j == 1 && (Applicant(f) >= 0 || b.Attack == Strike.Seal && OnForm(f, b.Aim));
        }

        private void Pull(int f, int j, PlanPoint delta, double limit)
        {
            if (Signing(f, j)) return;
            var a = rooms[f].Actor(j);
            a.Position = GroundMotion.Slide(a.Position, GroundMotion.Limit(delta, limit),
                OfficeLayout.PassengerRadius, layout.For(f));
            SetActor(f, j, a);
        }

        private void TripUp(int f, int by, int target, Mishap how, int duration)
        {
            var a = rooms[f].Actor(target);
            if (!a.Alive || Signing(f, target)) return;
            if (target == 1)
            {
                if (rooms[f].Left.Guarding(now)) CancelSpecial(f, 2);
                if (rooms[f].Right.Guarding(now)) CancelSpecial(f, 3);
            }
            CancelSpecial(f, target);
            // Rivalry creates a window to escape, never an unearned boss kill.
            Doze(ref a, Math.Max(a.Stunned, now + duration));
            SetActor(f, target, a);
            Gag(f, by, target, how, a.Position);
            if (by >= 0 && target >= 0)
            {
                ++crossfireCount;
                RecordHighlight(HighlightKind.Crossfire, crossfireCount);
            }
        }

        private void FriendlyFire(int f, Strike attack, PlanPoint start, PlanPoint aim, PlanPoint axis)
        {
            bool seal = attack == Strike.Seal;
            int by = seal ? 1 : 0;
            var map = layout.For(f);
            for (int j = 0; j < 4; ++j)
            {
                var a = rooms[f].Actor(j);
                if (j == by || !a.Active(now) || !map.Visible(start, a.Position)) continue;
                if (seal)
                {
                    if (!HitShapes.InCircle(map, aim, a.Position, ShowdownTuning.SealRadius)) continue;
                }
                else
                {
                    if (!HitShapes.InReportCone(start, axis, a.Position)) continue;
                }
                TripUp(f, by, j, seal ? Mishap.Seal : Mishap.Photo, seal ? 126 : 83);
            }
        }

        private int PassBaton(int f, int who)
        {
            if (who < 2) return -1;
            var d = rooms[f];
            var helper = who == 2 ? d.Left : d.Right;
            if (helper.Role != Role.Blame || !helper.Working(now)) return -1;
            for (int n = 0; n < 3; ++n)
            {
                int j = n == 0 ? 1 : n == 1 ? 5 - who : 0;
                var foe = d.Actor(j);
                if (!foe.Alive || !layout.For(f).Visible(helper.Body.Position, foe.Position) ||
                    helper.Body.Position.DistanceTo(foe.Position) > 12) continue;
                CancelSpecial(f, who);
                TripUp(f, who, j, Mishap.Deflect, 99);
                return j;
            }
            return -1;
        }

        private void HitActor(int floor, int who, int slot, int damage, bool paper, int interruptStep = 2)
        {
            var d = rooms[floor];
            if (!d.Actor(who).Alive) return;
            if (who == 1 && d.Applause(now))
            {
                int guard = d.Left.Guarding(now) ? 2 : 3;
                CancelSpecial(floor, guard);
                Gag(floor, guard, 1, Mishap.Applause, d.Boss.Position);
                who = guard;
            }
            int next = PassBaton(floor, who);
            if (next >= 0) { who = next; if (ValidPlayer(slot)) Tell(slot, Bulletin.PassBack); }
            if (who < 2)
            {
                Damage(floor, who == 1, slot, damage, interruptStep);
                return;
            }
            var actor = rooms[floor].Actor(who);
            if (ValidPlayer(slot)) kits[slot].HitAt = now;
            actor.HitAt = now;
            actor.Health = Math.Max(0, actor.Health - damage);
            CancelSpecial(floor, who);
            if (actor.Health == 0)
            {
                actor.Attack = Strike.Waiting;
                actor.Walking = false;
                actor.OutAt = now;
                AwardFloorCoins(floor, slot, ShowdownTuning.CoinRivalDown, 25);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.RivalDown);
            }
            else if (paper && rooms[floor].Job(who) == Role.Credit)
            {
                Doze(ref actor, now + 155);
                Gag(floor, who, -1, Mishap.Bait, actor.Position);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.Bait);
            }
            else if (actor.Attack != Strike.Waiting)
            {
                Doze(ref actor, now + 48);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.Interrupt);
            }
            SetActor(floor, who, actor);
        }

        private bool Intercept(ref PaperShot p, PlanPoint to)
        {
            int f = p.Floor;
            var map = layout.For(f);
            var d = rooms[f];
            if (ValidOwner(p) && p.Weapon == Weapon.Pan && !d.Approved &&
                Cross(p.Position, to, map.Annex.Form, AnnexPlan.SignRadius) && map.Visible(p.Position, map.Annex.Form))
                Approve(f, true);

            for (int j = 0; j < 4; ++j)
            {
                var a = d.Actor(j);
                if (!a.Alive) continue;
                if (ValidOwner(p) && j >= 2 && d.Job(j) == Role.Monitor && (j == 2 ? d.Left : d.Right).Working(now) &&
                    Cross(p.Position, to, a.Aim, .61) && map.Visible(p.Position, a.Aim))
                {
                    CancelSpecial(f, j);
                    kits[p.Owner].HitAt = now;
                    Tell(p.Owner, Bulletin.Interrupt);
                    return true;
                }
                if (!p.Pie || j == 1 || !a.Active(now) || !Cross(p.Position, to, a.Position, .68) ||
                    !map.Visible(p.Position, a.Position)) continue;
                if (PassBaton(f, j) < 0) TripUp(f, 1, j, Mishap.Pie, 96);
                return true;
            }
            return false;
        }
    }
}
