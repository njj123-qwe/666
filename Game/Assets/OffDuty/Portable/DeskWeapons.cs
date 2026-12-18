using System;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private const int VolleySlots = 16;
        private int nextBurstId;
        private readonly int[] volleyBurst = new int[VolleySlots];
        private readonly int[] volleyHits = new int[VolleySlots];

        private int StartVolley()
        {
            int id = ++nextBurstId;
            int slot = id & (VolleySlots - 1);
            volleyBurst[slot] = id;
            volleyHits[slot] = 0;
            return id;
        }

        private int RecordVolleyHit(int burstId, int actorIndex)
        {
            if (burstId <= 0 || actorIndex < 0 || actorIndex > ShowdownTuning.ActorsPerFloor) return 1;
            int slot = burstId & (VolleySlots - 1);
            if (volleyBurst[slot] != burstId) return 1;
            int shift = actorIndex * 4;
            int hits = ((volleyHits[slot] >> shift) & 0xF) + 1;
            volleyHits[slot] = (volleyHits[slot] & ~(0xF << shift)) | ((Math.Min(15, hits) & 0xF) << shift);
            return hits;
        }

        private void AddShot(int floor, int owner, Weapon weapon, PlanPoint from, double yaw, bool pie,
            int burstId = 0, bool stun = false, bool ricochet = false, bool laser = false)
        {
            bool enemy = pie || laser;
            if (!enemy)
            {
                int playerShots = 0;
                for (int i = 0; i < count; ++i)
                    if (!shots[i].Pie && !shots[i].Laser) ++playerShots;
                if (playerShots >= ShowdownTuning.MaxPlayerShots || count >= shots.Length) return;
            }
            else if (count >= shots.Length)
            {
                // Evict the oldest non-pan player shot so boss pies and director lasers are never dropped.
                int evict = -1;
                for (int i = 0; i < count; ++i)
                {
                    if (shots[i].Pie || shots[i].Laser || shots[i].Weapon == Weapon.Pan) continue;
                    if (evict < 0 || shots[i].Born < shots[evict].Born) evict = i;
                }
                if (evict < 0) return;
                Array.Copy(shots, evict + 1, shots, evict, count - evict - 1);
                --count;
            }
            shots[count++] = new PaperShot { Floor = floor, Owner = owner, Weapon = weapon,
                Position = from, Yaw = GroundMotion.Wrap(yaw), Born = now, Pie = pie,
                Stun = stun, Ricochet = ricochet, Laser = laser, BurstId = burstId };
        }

        // Height is cosmetic in this planar simulation. The same line test
        // controls the small yaw assist, the shot, and cover from a report.
        internal static double Assist(FloorMap map, DepartmentState room, PlayerBody player, Manager extra = default(Manager))
        {
            double best = player.Yaw, closest = double.MaxValue;
            for (int i = 0; i < 5; ++i)
            {
                var foe = i < 4 ? room.Actor(i) : extra;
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

        // Single-target weapon DPS at 50 Hz (before -> after; with Gloves 0.7x cooldown):
        // - Paper    (废稿纸团): 18t (0.36s), 1 dmg              -> 2.78 -> 2.78 DPS (gloves 4.17)
        // - Cannon   (公章重炮): 47t (0.94s), 3 dmg (+2 splash)  -> 3.19 -> 3.19 DPS (gloves 4.69)
        // - Shredder (碎纸喷筒): 37t -> 27t (0.54s), 5 pellets,
        //                        capped 5 -> 2 dmg/target        -> 6.76 -> 3.70 DPS close / 1.85 far (gloves 5.56)
        // - Stapler  (连发订书机): 33t (0.66s), 3x1 dmg          -> 4.55 -> 4.55 DPS (gloves 6.52)
        // - Pan      (黄金甩锅): 56t (1.12s), 2+2 -> 3+3 dmg     -> 3.57 -> 5.36 DPS boomerang / 2.68 one-way (gloves 7.69)
        private void Fire(int slot, int floor, bool pressed)
        {
            var player = people[slot];
            var gun = kits[slot].Weapon;
            if (pressed && kits[slot].ReadyAt <= now)
            {
                int cooldown = gun == Weapon.Pan ? ShowdownTuning.PanCooldownTicks :
                    gun == Weapon.Paper ? ShowdownTuning.PaperCooldownTicks :
                    gun == Weapon.Cannon ? ShowdownTuning.CannonCooldownTicks :
                    gun == Weapon.Stapler ? ShowdownTuning.StaplerCooldownTicks :
                    ShowdownTuning.ShredderCooldownTicks;
                if (kits[slot].Wear == Workwear.Gloves) cooldown = (cooldown * 7) / 10;
                if (kits[slot].WeaponTier > 0) cooldown = Math.Max(8, (cooldown * (10 - kits[slot].WeaponTier * 2)) / 10);
                kits[slot].ReadyAt = now + cooldown;
                burstYaw[slot] = Assist(layout.For(floor), rooms[floor], player,
                    directorFloor == floor ? director : default(Manager));
                burst[slot] = gun == Weapon.Stapler ? 3 : 1;
                repeat[slot] = now;
            }
            if (burst[slot] == 0 || repeat[slot] > now) return;
            --burst[slot];
            repeat[slot] = now + 5;
            kits[slot].FiredAt = now;
            Gain(slot, StampBook.Gun(gun));
            int spread = gun == Weapon.Shredder ? 2 : 0;
            int burstId = gun == Weapon.Shredder ? StartVolley() : 0;
            bool stun = gun == Weapon.Stapler && kits[slot].HasMod(ComboMod.StunStapler);
            bool ricochet = gun == Weapon.Pan && kits[slot].HasMod(ComboMod.RicochetPan);
            for (int n = -spread; n <= spread; ++n)
                AddShot(floor, slot, gun, player.Position, burstYaw[slot] + n * .152, false, burstId, stun, ricochet, false);
        }

        private static bool Cross(PlanPoint from, PlanPoint to, PlanPoint p, double radius)
        {
            return HitShapes.SegmentHitsCircle(from, to, p, radius);
        }

        private bool TryRicochetPan(ref PaperShot p, int floor, int hitActor, PlanPoint fromPos)
        {
            if (!p.Ricochet || p.Bounces >= ShowdownTuning.RicochetMaxBounces) return false;
            var map = layout.For(floor);
            int bestTarget = -1;
            double bestDist = 16.0;
            PlanPoint bestPos = default(PlanPoint);
            for (int k = 0; k < 5; ++k)
            {
                if (k == hitActor) continue;
                var cand = k < 4 ? rooms[floor].Actor(k) : (directorFloor == floor ? director : default(Manager));
                if (!cand.Alive) continue;
                double d = fromPos.DistanceTo(cand.Position);
                if (d >= bestDist || !map.Visible(fromPos, cand.Position)) continue;
                bestDist = d;
                bestTarget = k;
                bestPos = cand.Position;
            }
            if (bestTarget < 0) return false;
            ++p.Bounces;
            var delta = bestPos - fromPos;
            if (delta.Length > .001) p.Yaw = Math.Atan2(delta.X, -delta.Y);
            p.Struck = 1 << hitActor;
            p.Returning = false;
            if (hitActor < 4) Gag(floor, -1, hitActor, Mishap.Ricochet, fromPos);
            else { Gag(floor, -1, -1, Mishap.Ricochet, fromPos); rooms[floor].Victim = Role.Director; }
            ++ricochetCount;
            RecordHighlight(HighlightKind.RicochetChain, p.Bounces + 1);
            return true;
        }

        private bool Connect(ref PaperShot p, PlanPoint to)
        {
            int floor = p.Floor;
            var map = layout.For(floor);
            bool enemyShot = p.Pie || p.Laser;
            for (int i = 0; i < people.Length; ++i)
            {
                if (!On(i, floor)) continue;
                if (enemyShot ? Sheltered(i) : i == p.Owner || kits[i].SlowUntil <= now) continue;
                var at = people[i].Position;
                double r = p.Pie ? .82 : p.Laser ? .72 : .64;
                if (!Cross(p.Position, to, at, r) || !map.Visible(p.Position, at)) continue;
                if (p.Pie) Hurt(floor, i, Strike.Pie);
                else if (p.Laser) HurtByDirector(floor, i, Strike.Laser);
                else if (ValidOwner(p))
                {
                    ClearSlow(i, p.Owner);
                    Tell(i, Bulletin.Rescued);
                    Tell(p.Owner, Bulletin.Rescued);
                    kits[p.Owner].HitAt = now;
                }
                return true;
            }
            if (Intercept(ref p, to)) return true;
            if (!ValidOwner(p)) return false;
            for (int j = 0; j < 5; ++j)
            {
                var foe = j < 4 ? rooms[floor].Actor(j) : (directorFloor == floor ? director : default(Manager));
                double radius = (j == 1 || j == 4 ? .8 : .55) + (p.Weapon == Weapon.Cannon ? .28 : 0);
                if ((p.Struck & (1 << j)) != 0 || !foe.Alive || !Cross(p.Position, to, foe.Position, radius) ||
                    !map.Visible(p.Position, foe.Position)) continue;
                if (p.Weapon == Weapon.Shredder && RecordVolleyHit(p.BurstId, j) > ShowdownTuning.ShredderMaxHitsPerTarget)
                    return true;
                int damage = p.Weapon == Weapon.Cannon ? ShowdownTuning.CannonDirectDamage :
                    p.Weapon == Weapon.Pan ? ShowdownTuning.PanDamage : 1;
                if (ValidPlayer(p.Owner) && kits[p.Owner].WeaponTier > 0)
                    damage += kits[p.Owner].WeaponTier;
                // Stage 4 · 28F KPI Auditor weak-point: StunStapler shots deal +2 bonus Audit Break damage!
                if (j == 1 && p.Stun && rooms[floor].BossArchetype == BossKind.KpiAuditor)
                    damage += 2;
                int interruptStep = p.Weapon == Weapon.Shredder ? ShowdownTuning.ShredderBossInterruptStep : 2;
                var hitPos = foe.Position;
                if (j < 4) HitActor(floor, j, p.Owner, damage, p.Weapon == Weapon.Paper, interruptStep);
                else HitDirector(p.Owner, damage, interruptStep);
                if (p.Stun) ApplyStunStapler(floor, j, p.Owner);
                if (p.Weapon == Weapon.Pan)
                {
                    if (TryRicochetPan(ref p, floor, j, hitPos)) return false;
                    p.Struck |= 1 << j;
                    continue;
                }
                if (p.Weapon == Weapon.Cannon)
                {
                    for (int a = 0; a < 5; ++a)
                    {
                        if (j == a) continue;
                        var other = a < 4 ? rooms[floor].Actor(a) : (directorFloor == floor ? director : default(Manager));
                        if (!other.Alive || other.Position.DistanceTo(hitPos) >= 3.25 ||
                            !map.Visible(hitPos, other.Position)) continue;
                        if (a < 4) HitActor(floor, a, p.Owner, ShowdownTuning.CannonSplashDamage, false);
                        else HitDirector(p.Owner, ShowdownTuning.CannonSplashDamage);
                    }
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
                bool enemy = shot.Pie || shot.Laser;
                bool pan = !enemy && shot.Weapon == Weapon.Pan;
                if (pan)
                {
                    // The spinning lid may hit each rival once in each
                    // direction. Ricochet Pan bounces off walls up to RicochetMaxBounces
                    // before returning to its owner.
                    bool hitWall = !map.CanPass(shot.Position, next, .17);
                    if (!shot.Returning && hitWall && shot.Ricochet && shot.Bounces < ShowdownTuning.RicochetMaxBounces)
                    {
                        var fwd = PlanPoint.Forward(shot.Yaw);
                        var flipX = shot.Position + new PlanPoint(-fwd.X, fwd.Y) * step;
                        var flipY = shot.Position + new PlanPoint(fwd.X, -fwd.Y) * step;
                        if (map.CanPass(shot.Position, flipX, .17))
                        {
                            shot.Yaw = Math.Atan2(-fwd.X, -fwd.Y);
                            next = flipX;
                            hitWall = false;
                        }
                        else if (map.CanPass(shot.Position, flipY, .17))
                        {
                            shot.Yaw = Math.Atan2(fwd.X, fwd.Y);
                            next = flipY;
                            hitWall = false;
                        }
                        if (!hitWall)
                        {
                            ++shot.Bounces;
                            shot.Struck = 0;
                        }
                    }
                    int turnBackTicks = shot.Ricochet ? 48 : 24;
                    if (!shot.Returning && (now - shot.Born >= turnBackTicks || hitWall))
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
                bool wall = !map.CanPass(shot.Position, next, shot.Pie ? .21 : shot.Laser ? .12 : pan ? .17 : .038);
                // Contacts along the final unobstructed segment still count.
                if (wall) next = shot.Position;
                bool hit = Connect(ref shot, next) && !pan;
                if (!hit && !wall && now - shot.Born < shot.Life)
                {
                    shot.Position = next;
                    shots[save++] = shot;
                    continue;
                }
                if (enemy) { rooms[shot.Floor].ImpactAt = now; rooms[shot.Floor].Impact = next; }
                else { rooms[shot.Floor].EffectAt = now; rooms[shot.Floor].Effect = next; }
            }
            count = save;
        }
    }
}
