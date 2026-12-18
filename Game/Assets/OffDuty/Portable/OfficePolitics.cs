using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        // Give a recalled rider time to be found at the desk again.
        private readonly int[] backAtDesk;
        private readonly Pursuit[] pursuit;
        private readonly int[] provoked;

        private Deputy Hire(Role role, bool right)
        {
            var at = new PlanPoint(right ? 20.25 : 3.75, 17.5);
            int n = ConnectedCount();
            int hp = 3 + n / 3;
            return new Deputy { Role = role, Body = new Manager { Health = hp, Maximum = hp,
                Wakes = now + (right ? 114 : 76), Ready = now + (right ? 132 : 98),
                Position = at, Aim = at, Yaw = right ? -1.32 : 1.32 } };
        }

        // Actors 0 and 1 retain the snitch and chief combat rules. Each new
        // actor has one unambiguous silhouette, one tell and one counter.
        private void Politics(int f, ref DepartmentState d)
        {
            Scheme(f, 2, ref d.Left);
            Scheme(f, 3, ref d.Right);
        }

        private void Scheme(int f, int who, ref Deputy pawn)
        {
            var map = layout.For(f);
            int key = f * 2 + who - 2;
            var actor = pawn.Body;
            pawn.Body.Walking = false;
            if (!actor.Active(now) || actor.Stunned > now) return;
            if (FireDrillActive(now))
            {
                pawn.Until = 0;
                if (ScatterDuringDrill(f, ref pawn.Body, false)) return;
            }
            var pos = actor.Position;
            var role = pawn.Role;
            if (pawn.Working(now))
            {
                if (role == Role.Overtime) Charge(f, who, ref pawn);
                else if (role == Role.Monitor) Photograph(f, who, ref pawn);
                return;
            }
            if (actor.Attack == Strike.Trick)
            {
                if (actor.ImpactAt > now) return;
                pawn.Body.Attack = Strike.Waiting;
                pawn.Body.Impact = now;
                pawn.Body.Ready = now + (role == Role.Meeting ? 316 : role == Role.Monitor ? 345 : 222);
                switch (role)
                {
                    case Role.Overtime:
                        pawn.Until = now + 46;
                        break;
                    case Role.Monitor:
                        pawn.Until = now + 275;
                        break;
                    case Role.Meeting:
                        Conference(f, who, pos);
                        break;
                    case Role.Flatter:
                        if (rooms[f].Boss.Alive && pos.DistanceTo(rooms[f].Boss.Position) < 6.4 &&
                            map.Visible(pos, rooms[f].Boss.Position)) pawn.Until = now + 162;
                        break;
                    case Role.Blame:
                        pawn.Until = now + 148;
                        break;
                }
                return;
            }
            int target = Target(f, pos);
            if (target < 0) return;
            var player = people[target].Position;
            // Keep the first direct trip quiet. The side aisles, back wing,
            // form, chair passes or a well aimed shot pull the pair into play.
            if (player.DistanceTo(pos) < 7.1 || player.Y > 18.5 || Applicant(f) >= 0 ||
                actor.HitAt > 0 && now - actor.HitAt < 160)
                provoked[key] = now + 370;
            var goal = player;
            if (role == Role.Credit)
            {
                int seat = FreeChair(f, pos);
                if (seat >= 0)
                {
                    provoked[key] = now + 330;
                    goal = riders[seat].Position;
                    if (goal.DistanceTo(pos) < 1.68 && actor.Ready <= now)
                    {
                        ChairSlide.Clear(ref riders[seat]);
                        Divert(seat, Detour.Credit, new PlanPoint(12, 4.93), 172);
                        pawn.Body.Impact = now;
                        pawn.Body.Ready = now + 238;
                        Gag(f, who, -1, Mishap.Credit, goal);
                        return;
                    }
                }
            }
            if (provoked[key] <= now) return;
            if (role == Role.Flatter && rooms[f].Boss.Alive) goal = rooms[f].Boss.Position;
            if (role == Role.Meeting) goal = new PlanPoint(12, 17.5);
            var delta = goal - pos;
            if (delta.Length > .02) pawn.Body.Yaw = Math.Atan2(delta.X, -delta.Y);
            bool line = map.Visible(pos, goal);
            double distance = delta.Length;
            bool canDo = role == Role.Meeting ? distance < .64 :
                role == Role.Flatter ? rooms[f].Boss.Alive && distance < 4.5 :
                role == Role.Blame ? distance < 7.4 :
                role == Role.Overtime || role == Role.Monitor ? distance < 9 : false;
            if (actor.Ready <= now && line && canDo)
            {
                pawn.Body.Attack = Strike.Trick;
                pawn.Body.Aim = role == Role.Meeting ? pos : goal;
                pawn.Body.WindUp = now;
                return;
            }
            double stop = role == Role.Credit ? 1.14 : role == Role.Meeting ? .6 : role == Role.Flatter ? 2 : 3.05;
            if (line && distance < stop) return;
            if (pursuit[key] == null) pursuit[key] = new Pursuit();
            double speed = role == Role.Credit ? 4.12 : role == Role.Overtime ? 2.85 + DeadlinePressure() * 1.65 : 2.48;
            var next = pursuit[key].Move(map, pos, goal, speed, now);
            if (next.DistanceTo(pos) < .001) return;
            pawn.Body.Position = next;
            pawn.Body.Yaw = Math.Atan2(next.X - pos.X, pos.Y - next.Y);
            pawn.Body.Walking = true;
        }

        private double DeadlinePressure()
        {
            return 1 - Math.Max(0, state.Remaining) / (double)Math.Max(1, state.Tick + state.Remaining);
        }

        private int FreeChair(int f, PlanPoint from)
        {
            int best = -1;
            double near = 8.7;
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Rolling || r.Velocity.Length > 5.2 || r.RailAt > 0 || !Free(i, f) || r.Position.Y < 5.85 || wingCalls[i] > now) continue;
                double dist = r.Position.DistanceTo(from);
                if (dist >= near || !layout.For(f).Visible(r.Position, from)) continue;
                best = i;
                near = dist;
            }
            return best;
        }

        private void Conference(int f, int who, PlanPoint center)
        {
            var map = layout.For(f);
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!Free(i, f) || backAtDesk[i] > now || r.OnChair || r.Position.Y < 5.85 || r.DetourUntil > now ||
                    wingCalls[i] > now || r.Position.DistanceTo(center) > 6.5 || !map.Visible(center, r.Position)) continue;
                Divert(i, Detour.Meeting, center, 92);
            }
            for (int j = 0; j < 4; ++j)
            {
                var a = rooms[f].Actor(j);
                if (j == who || !a.Alive || a.Position.DistanceTo(center) > 6.5 || !map.Visible(center, a.Position)) continue;
                Pull(f, j, center - a.Position, 2.1);
                TripUp(f, who, j, Mishap.Meeting, 116);
            }
        }

        private void Photograph(int f, int who, ref Deputy pawn)
        {
            var at = pawn.Body.Aim;
            var map = layout.For(f);
            for (int j = 0; j < 4; ++j)
            {
                var a = rooms[f].Actor(j);
                if (j == who || !a.Alive || a.Position.DistanceTo(at) > Deputy.CameraRadius ||
                    !map.Visible(at, a.Position)) continue;
                TripUp(f, who, j, Mishap.Photo, 132);
                pawn.Until = 0;
                return;
            }
            for (int i = 0; i < people.Length; ++i)
            {
                var pos = people[i].Position;
                if (!On(i, f) || Sheltered(i) || pos.DistanceTo(at) > Deputy.CameraRadius || !map.Visible(at, pos)) continue;
                pawn.Until = 0;
                Hurt(f, i, Strike.Report, who);
                return;
            }
        }

        private void Charge(int f, int who, ref Deputy pawn)
        {
            var from = pawn.Body.Position;
            var map = layout.For(f);
            var heading = PlanPoint.Forward(pawn.Body.Yaw);
            var to = from + heading * ((8.8 + DeadlinePressure() * 4.1) * GroundMotion.Step);
            if (!map.CanPass(from, to, OfficeLayout.PassengerRadius))
            {
                pawn.Until = 0;
                Doze(ref pawn.Body, now + 72);
                return;
            }
            pawn.Body.Walking = true;
            pawn.Body.Position = to;
            for (int j = 0; j < 4; ++j)
            {
                var a = rooms[f].Actor(j);
                if (j == who || !a.Alive || a.Position.DistanceTo(to) > 1.14 || !map.Visible(to, a.Position)) continue;
                Pull(f, j, heading * 2, 1.65);
                TripUp(f, who, j, Mishap.Charge, 114);
                pawn.Until = 0;
                Doze(ref pawn.Body, now + 67);
                return;
            }
            for (int i = 0; i < people.Length; ++i)
            {
                var pos = people[i].Position;
                if (!On(i, f) || Sheltered(i) || pos.DistanceTo(to) > 1.04 || !map.Visible(to, pos)) continue;
                pawn.Until = 0;
                Hurt(f, i, Strike.Trick, who);
                return;
            }
        }
    }
}
