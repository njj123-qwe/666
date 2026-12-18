using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal sealed partial class ShowdownPlay
    {
        private readonly int[] attacks;

        private Manager Spawn(int floor, bool chief, BossKind kind = BossKind.Classic)
        {
            var map = layout.For(floor);
            int n = ConnectedCount();
            int health = chief ? BossBaseHealth(kind, n) : 2 + n / 3;
            var at = chief ? new PlanPoint(12.32, 11.6) :
                new PlanPoint(map.Layout == 0 ? 8.55 : 15.45, 7.85);
            int delay = floor == 0 && !chief ? 138 : chief ? 55 : 85;
            return new Manager { Position = at, Aim = at, Yaw = floor == 0 ? Math.PI : 0,
                Health = health, Maximum = health, Wakes = now + delay, Ready = now + delay + 31 };
        }

        private bool Sheltered(int slot)
        {
            var p = people[slot];
            var map = layout.For(p.Floor);
            if (kits[slot].RailAt > 0) return true;
            if (map.Delivery.Contains(p.Position) || map.BlueLift.Contains(p.Position)) return true;
            return p.Position.Y > 28.4 && Math.Abs(p.Position.X - map.Annex.HiddenDoor.X) < 5.85;
        }

        private int Target(int floor, PlanPoint from, bool chief = false)
        {
            int best = -1;
            double near = double.MaxValue;
            for (int i = 0; i < kits.Length; ++i)
            {
                if (!On(i, floor) || Sheltered(i) || chief && Concealed(i)) continue;
                var pos = people[i].Position;
                double d = pos.DistanceTo(from);
                if (!layout.For(floor).Visible(from, pos)) d += 7;
                if (d >= near) continue;
                best = i;
                near = d;
            }
            return best;
        }

        private void Encounter(int floor, ref DepartmentState room)
        {
            var map = layout.For(floor);
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active || r.Floor != floor || !r.Rolling || !Free(i, floor)) continue;
                double speed = r.Velocity.Length;
                if (speed < 2.3) continue;
                bool rocket = IsRocketChair(i, r.SlideTick);
                bool multiBash = rocket && speed > 5.0;
                if (!multiBash && lastBash[i] == r.SlideTick) continue;
                int hitMask = rocket ? rocketBashMask[i] : 0;
                for (int j = 0; j < 5; ++j)
                {
                    int rival = j < 2 ? 1 - j : j;
                    if (multiBash && (hitMask & (1 << rival)) != 0) continue;
                    var foe = rival < 4 ? room.Actor(rival) : (directorFloor == floor ? director : default(Manager));
                    double hitDist = rival == 1 || rival == 4 ? 1.03 : .90;
                    if (!foe.Alive || r.Position.DistanceTo(foe.Position) >= hitDist ||
                        !map.Visible(r.Position, foe.Position)) continue;
                    if (rocket)
                    {
                        rocketBashMask[i] |= 1 << rival;
                        hitMask = rocketBashMask[i];
                    }
                    lastBash[i] = r.SlideTick;
                    if (ValidPlayer(r.SlideSlot))
                    {
                        Gain(r.SlideSlot, StampBook.Chair);
                        Tell(r.SlideSlot, Bulletin.ChairHit);
                    }
                    int dmg = rocket ? 5 : 4;
                    if (rival < 4) HitActor(floor, rival, r.SlideSlot, dmg, false);
                    else HitDirector(r.SlideSlot, dmg);
                    if (rocket)
                    {
                        if (rival < 4) Gag(floor, -1, rival, Mishap.Rocket, foe.Position);
                        else { Gag(floor, -1, -1, Mishap.Rocket, foe.Position); room.Victim = Role.Director; }
                        ++rocketBashCount;
                        RecordHighlight(HighlightKind.RocketStrike, rocketBashCount);
                    }
                    // Normal chairs bash one rival per launch; high-speed Rocket Chairs keep plowing through.
                    if (!multiBash) break;
                }
            }
            Hunt(floor, false, ref room.Snitch);
            Hunt(floor, true, ref room.Boss);
        }

        private void Hunt(int floor, bool chief, ref Manager foe)
        {
            foe.Walking = false;
            if (!foe.Active(now) || foe.Stunned > now) return;
            if (ScatterDuringDrill(floor, ref foe, chief)) return;
            var map = layout.For(floor);
            int signer = chief ? Applicant(floor) : -1;
            int target = signer >= 0 ? signer : Target(floor, foe.Position, chief);
            if (target < 0 && !(foe.Attack == Strike.Seal && OnForm(floor, foe.Aim)))
            {
                foe.Attack = Strike.Waiting;
                foe.Ready = Math.Max(foe.Ready, now + 22);
                return;
            }
            if (foe.Attack != Strike.Waiting)
            {
                if (now < foe.ImpactAt) return;
                var move = foe.Attack;
                var aim = foe.Aim;
                var start = foe.Position;
                foe.Attack = Strike.Waiting;
                foe.Impact = now;
                bool furious = chief && foe.Health * 2 <= foe.Maximum;
                foe.Ready = now + (chief ? furious ? 44 : 73 : 165);
                if (chief && ExecuteArchetypeStrike(floor, rooms[floor].BossArchetype, ref foe, map, move, start, aim, furious))
                    return;
                if (move == Strike.Pie)
                {
                    // ShowdownWire serializes Owner as a byte in 0..players-1; keep 0 as the
                    // wire-safe sentinel for enemy pies and always guard !p.Pie when crediting.
                    AddShot(floor, 0, Weapon.Paper, start, foe.Yaw, true);
                    if (furious)
                    {
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw - .27, true);
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw + .27, true);
                    }
                }
                else
                {
                    var axis = PlanPoint.Forward(foe.Yaw);
                    if (move == Strike.Seal && OnForm(floor, aim)) Approve(floor, false);
                    FriendlyFire(floor, move, start, aim, axis);
                    for (int i = 0; i < kits.Length; ++i)
                    {
                        if (!On(i, floor) || Sheltered(i)) continue;
                        var pos = people[i].Position;
                        if (!map.Visible(start, pos)) continue;
                        if (move == Strike.Seal)
                        {
                            if (!HitShapes.InCircle(map, aim, pos, ShowdownTuning.SealRadius)) continue;
                        }
                        else
                        {
                            if (!HitShapes.InReportCone(start, axis, pos)) continue;
                        }
                        int prevHurt = kits[i].HurtAt;
                        Hurt(floor, i, move);
                        if (move == Strike.Seal && rooms[floor].BossArchetype != BossKind.Classic &&
                            kits[i].HurtAt == now && prevHurt != now &&
                            kits[i].SlowUntil > now && !state.Holders.ContainsKey(i))
                        {
                            var push = pos - aim;
                            double len = push.Length;
                            var dir = len > 0.05 ? push * (1.0 / len) : PlanPoint.Forward(foe.Yaw);
                            ApplyPlayerImpulse(i, dir * 4.8, ShowdownTuning.TumbleSealTicks);
                        }
                    }
                }
                return;
            }
            var goal = people[target].Position;
            var delta = goal - foe.Position;
            double range = delta.Length;
            bool clear = map.Visible(foe.Position, goal);
            if (range > .001) foe.Yaw = Math.Atan2(delta.X, -delta.Y);
            if (now >= foe.Ready && clear && range < (chief ? 12 : 11.5))
            {
                foe.Attack = !chief ? Strike.Report : signer >= 0 ? Strike.Seal :
                    (attacks[floor]++ % 2 == 0 && range > 2.5 ? Strike.Pie : Strike.Seal);
                foe.WindUp = now;
                foe.Aim = goal;
                return;
            }
            if (clear && range < (chief ? 2.6 : 4.1)) return;
            var before = foe.Position;
            double speed = chief ? (foe.Health * 2 <= foe.Maximum ? 3.48 : 2.61) : 2.18;
            var next = way[floor * 2 + (chief ? 1 : 0)].Move(map, before, goal, speed, now);
            if (next.DistanceTo(before) < .001) return;
            foe.Walking = true;
            foe.Position = next;
            foe.Yaw = Math.Atan2(next.X - before.X, before.Y - next.Y);
        }

        private void Hurt(int floor, int slot, Strike cause, int source = -1)
        {
            var kit = kits[slot];
            if (kit.HurtAt > 0 && now - kit.HurtAt < ShowdownTuning.HurtGateTicks) return;
            // Do not renew a penalty under a player still escaping it.
            // A shield remains useful even during the recovery interval.
            if (!kit.Shield(now) && (kit.Hurt(now) || kit.Recovering(now))) return;
            kits[slot].HurtAt = now;
            if (kit.Shield(now))
            {
                if (kit.GuardUntil > now)
                {
                    Gain(slot, StampBook.Reflect);
                    Tell(slot, Bulletin.Rebound);
                    HitActor(floor, source >= 0 ? source : cause == Strike.Report ? 0 : 1, slot, 2, false);
                }
                else
                {
                    kits[slot].ArmorReady = now + 510;
                    Tell(slot, Bulletin.Blocked);
                }
                return;
            }
            // At 2.6 m/s even a carrier can clear the next 2.45 m circle
            // during its wind-up once a preceding seal wears off.
            bool burnoutEnabled = campaignStage > 0 || rooms[floor].Number == 2 || rooms[floor].Number == 50 || isExplore;
            bool heavyHit = cause == Strike.Seal || cause == Strike.Audit || cause == Strike.Laser;
            bool triggerBurnout = burnoutEnabled && (burnoutAt[slot] > 0 && now - burnoutAt[slot] < 480) &&
                (heavyHit || kits[slot].Tumbling(now));
            if (triggerBurnout)
            {
                kits[slot].SlowUntil = now + 148;
                kits[slot].TumbleUntil = now + 195;
                burnoutAt[slot] = 0;
            }
            else
            {
                kits[slot].SlowUntil = now + (cause == Strike.Report ? 90 : cause == Strike.Seal ? 98 : 70);
                if (burnoutEnabled) burnoutAt[slot] = now;
                // Blame Deflector perk: counter-stun pulse on nearby rivals when struck!
                if (perks[slot] == 2)
                {
                    var pPos = people[slot].Position;
                    for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
                    {
                        var a = rooms[floor].Actor(j);
                        if (!a.Alive || a.Position.DistanceTo(pPos) > 4.2 || (j == 1 && a.Attack == Strike.Seal)) continue;
                        Doze(ref a, Math.Max(a.Stunned, now + 55));
                        SetActor(floor, j, a);
                    }
                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 110);
                }
            }
            Tell(slot, source < 0 ? (cause == Strike.Report ? Bulletin.Reported : Bulletin.Hit) :
                cause == Strike.Report ? Bulletin.Camera : Bulletin.Dash);
            // Reinforcements arrive once, and only from the floor's Snitch (source < 0).
            // Monitor deputy camera photos (source >= 0) slow without summoning the boss.
            if (source < 0 && cause == Strike.Report && rooms[floor].Boss.Maximum == 0)
                rooms[floor].Boss = Spawn(floor, true, rooms[floor].BossArchetype);
        }

        private void Damage(int floor, bool chief, int slot, int damage, int interruptStep = 2)
        {
            var foe = chief ? rooms[floor].Boss : rooms[floor].Snitch;
            if (!foe.Alive) return;
            bool shieldBroken = false;
            if (chief)
            {
                var arch = rooms[floor].BossArchetype;
                // Stage 2 · 03F Head Chef weak-point: hitting while stunned/slipped deals 2x crit damage!
                if (arch == BossKind.HeadChef && foe.Stunned > now)
                    damage *= 2;
                // Stage 5 · 50F Chairman Mech Phase 2/3 Golden 996 Shield: heavy/counter hits (>=2 dmg)
                // shatter the shield for +2 bonus damage + 90-tick stun!
                else if (arch == BossKind.CeoMech && foe.Health * 3 <= foe.Maximum * 2 && damage >= 2)
                {
                    damage += 2;
                    shieldBroken = true;
                }
            }
            if (ValidPlayer(slot)) kits[slot].HitAt = now;
            foe.Health = Math.Max(0, foe.Health - damage);
            foe.HitAt = now;
            if (foe.Health == 0)
            {
                foe.Walking = false;
                foe.OutAt = now;
                foe.Attack = Strike.Waiting;
                bool ceo = chief && rooms[floor].BossArchetype == BossKind.CeoMech;
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (i != slot && !On(i, floor)) continue;
                    if (!chief) Gain(i, StampBook.Snitch);
                    ClearSlow(i, slot);
                    if (chief) kits[i].RushUntil = Math.Max(kits[i].RushUntil, now + 340);
                    AwardCoins(i, ceo ? 400 : chief ? ShowdownTuning.CoinBossDown : ShowdownTuning.CoinRivalDown,
                        ceo ? 200 : chief ? 80 : 25);
                    Tell(i, ceo ? Bulletin.CeoDown : chief ? Bulletin.ChiefDown : Bulletin.SnitchDown);
                }
                if (ceo) RecordHighlight(HighlightKind.CeoDefeated, 1);
            }
            else if (shieldBroken)
            {
                Doze(ref foe, Math.Max(foe.Stunned, now + 90));
                Gag(floor, -1, 1, Mishap.Explosion, foe.Position);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.Interrupt);
            }
            else if (foe.Attack != Strike.Waiting &&
                (!chief || damage >= 2 || (foe.Maximum - foe.Health) % interruptStep == 0))
            {
                Doze(ref foe, now + 39);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.Interrupt);
            }
            if (chief) rooms[floor].Boss = foe;
            else rooms[floor].Snitch = foe;
        }
    }
}
