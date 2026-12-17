using System;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private void AddShot(int floor, int owner, Weapon weapon, PlanPoint from, double yaw, bool pie)
        {
            if (count >= shots.Length) return;
            shots[count++] = new PaperShot { Floor = floor, Owner = owner, Weapon = weapon,
                Position = from, Yaw = GroundMotion.Wrap(yaw), Born = now, Pie = pie };
        }

        // Height is cosmetic in this planar simulation. The same line test
        // controls the small yaw assist, the shot, and cover from a report.
        internal static double Assist(FloorMap map, DepartmentState room, PlayerBody player)
        {
            double best = player.Yaw, closest = double.MaxValue;
            for (int i = 0; i < 2; ++i)
            {
                var foe = i == 0 ? room.Snitch : room.Boss;
                if (!foe.Alive) continue;
                var d = foe.Position - player.Position;
                var yaw = Math.Atan2(d.X, -d.Y);
                double angle = Math.Abs(GroundMotion.Wrap(yaw - player.Yaw));
                if (angle > .095 || d.Length > 20 || !map.Visible(player.Position, foe.Position)) continue;
                double weight = angle + .002 * d.Length;
                if (weight < closest) { best = yaw; closest = weight; }
            }
            return best;
        }

        private void Fire(int slot, int floor, bool pressed)
        {
            var player = people[slot];
            var gun = kits[slot].Weapon;
            if (pressed && kits[slot].ReadyAt <= now)
            {
                int cooldown = gun == Weapon.Pan ? 56 : gun == Weapon.Paper ? 18 : gun == Weapon.Cannon ? 47 :
                    gun == Weapon.Stapler ? 33 : 37;
                if (kits[slot].Wear == Workwear.Gloves) cooldown = (cooldown * 7) / 10;
                kits[slot].ReadyAt = now + cooldown;
                burstYaw[slot] = Assist(layout.For(floor), rooms[floor], player);
                burst[slot] = gun == Weapon.Stapler ? 3 : 1;
                repeat[slot] = now;
            }
            if (burst[slot] == 0 || repeat[slot] > now) return;
            --burst[slot];
            repeat[slot] = now + 5;
            kits[slot].FiredAt = now;
            Gain(slot, StampBook.Gun(gun));
            int spread = gun == Weapon.Shredder ? 2 : 0;
            for (int n = -spread; n <= spread; ++n)
                AddShot(floor, slot, gun, player.Position, burstYaw[slot] + n * .152, false);
        }

        private static bool Cross(PlanPoint from, PlanPoint to, PlanPoint p, double radius)
        {
            var d = to - from;
            var a = p - from;
            double f = (a.X * d.X + a.Y * d.Y) / Math.Max(1e-8, d.X * d.X + d.Y * d.Y);
            return (from + d * Math.Max(0, Math.Min(1, f))).DistanceTo(p) <= radius;
        }

        private bool Connect(ref PaperShot p, PlanPoint to)
        {
            int floor = p.Floor;
            var map = layout.For(floor);
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor)) continue;
                if (p.Pie ? Sheltered(i) : i == p.Owner || kits[i].SlowUntil <= now) continue;
                var at = people[i].Position;
                if (!Cross(p.Position, to, at, p.Pie ? .82 : .64) || !map.Visible(p.Position, at)) continue;
                if (p.Pie) Hurt(floor, i, Strike.Pie);
                else
                {
                    kits[i].SlowUntil = 0;
                    Tell(i, Bulletin.Rescued);
                    Tell(p.Owner, Bulletin.Rescued);
                    Gain(p.Owner, StampBook.Rescue);
                    kits[p.Owner].HitAt = now;
                }
                return true;
            }
            if (p.Pie) return false;
            for (int j = 0; j < 2; ++j)
            {
                var foe = j == 0 ? rooms[floor].Snitch : rooms[floor].Boss;
                double radius = (j == 0 ? .55 : .8) + (p.Weapon == Weapon.Cannon ? .28 : 0);
                if ((p.Struck & (1 << j)) != 0 || !foe.Alive || !Cross(p.Position, to, foe.Position, radius) ||
                    !map.Visible(p.Position, foe.Position)) continue;
                int damage = p.Weapon == Weapon.Cannon ? 3 : p.Weapon == Weapon.Pan ? 2 : 1;
                Damage(floor, j == 1, p.Owner, damage);
                if (p.Weapon == Weapon.Pan)
                {
                    p.Struck |= 1 << j;
                    continue;
                }
                if (p.Weapon == Weapon.Cannon)
                {
                    var other = j == 0 ? rooms[floor].Boss : rooms[floor].Snitch;
                    if (other.Alive && other.Position.DistanceTo(foe.Position) < 3.25 &&
                        map.Visible(foe.Position, other.Position)) Damage(floor, j == 0, p.Owner, 2);
                }
                return true;
            }
            return false;
        }

        private void Flight()
        {
            int save = 0;
            for (int i = 0; i < count; ++i)
            {
                var shot = shots[i];
                var map = layout.For(shot.Floor);
                double step = shot.Speed * GroundMotion.Step;
                var next = shot.Position + PlanPoint.Forward(shot.Yaw) * step;
                bool pan = shot.Weapon == Weapon.Pan;
                if (pan)
                {
                    // The spinning lid may hit each rival once in each
                    // direction. A wall turns it back, never through cover.
                    if (!shot.Returning && (now - shot.Born >= 24 || !map.CanPass(shot.Position, next, .17)))
                    {
                        shot.Returning = true;
                        shot.Struck = 0;
                    }
                    if (shot.Returning)
                    {
                        if (!On(shot.Owner, shot.Floor)) continue;
                        var home = people[shot.Owner].Position - shot.Position;
                        if (home.Length <= step + .18) continue;
                        shot.Yaw = Math.Atan2(home.X, -home.Y);
                        next = shot.Position + home * (step / home.Length);
                    }
                }
                bool wall = !map.CanPass(shot.Position, next, shot.Pie ? .21 : pan ? .17 : .038);
                // Contacts along the final unobstructed segment still count.
                if (wall) next = shot.Position;
                bool hit = Connect(ref shot, next) && !pan;
                if (!hit && !wall && now - shot.Born < shot.Life)
                {
                    shot.Position = next;
                    shots[save++] = shot;
                    continue;
                }
                if (shot.Pie) { rooms[shot.Floor].ImpactAt = now; rooms[shot.Floor].Impact = next; }
                else { rooms[shot.Floor].EffectAt = now; rooms[shot.Floor].Effect = next; }
            }
            count = save;
        }
    }
}
