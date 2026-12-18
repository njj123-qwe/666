using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // 0.8 Mid-run Random Big Office Events (Team Building, Fire Drill, Year-End Audit)
    // and the roaming KPI Director Boss.
    internal sealed partial class ShowdownPlay
    {
        private const int RankedEventTick = 1750;
        private const int ExploreEventPeriod = 2250;
        private int eventCycles, nextCrateAt;
        private int directorAttacks;
        private Pursuit directorWay;

        internal bool TeamBuildingActive(int tick)
        {
            return bigEvent == BigEventKind.TeamBuilding && eventUntil > tick;
        }

        internal bool FireDrillActive(int tick)
        {
            return bigEvent == BigEventKind.FireDrill && eventUntil > tick;
        }

        internal bool BlackoutActive(int tick)
        {
            return bigEvent == BigEventKind.Blackout && eventUntil > tick;
        }

        internal bool SprinklerActive(int tick)
        {
            return bigEvent == BigEventKind.SprinklerFlood && eventUntil > tick;
        }

        internal bool DeliveryStormActive(int tick)
        {
            return bigEvent == BigEventKind.DeliveryStorm && eventUntil > tick;
        }

        internal bool FastLift(int tick)
        {
            return FireDrillActive(tick);
        }

        private BigEventKind PickBigEvent(int salt)
        {
            var f0 = layout.For(0);
            int f1Num = layout.FloorCount > 1 ? layout.For(1).Number : 0;
            int mix = f0.Number * 31 + f0.Layout * 7 + f1Num * 13 + layout.FloorCount * 5 + salt * 17;
            int idx = ((mix % 6) + 6) % 6;
            return (BigEventKind)(1 + idx);
        }

        // Test & debug hook for invoking a specific big event deterministically.
        internal void TriggerBigEvent(BigEventKind kind)
        {
            if (kind == BigEventKind.None) return;
            StartBigEvent(kind);
        }

        private void StepBigEvents()
        {
            if (!isRehearsal)
            {
                if (!isExplore)
                {
                    if (eventCycles == 0 && now == RankedEventTick)
                    {
                        ++eventCycles;
                        StartBigEvent(PickBigEvent(0));
                    }
                }
                else if (bigEvent == BigEventKind.None || eventUntil <= now)
                {
                    if (now >= ExploreEventPeriod && (eventAt == 0 || now - eventAt >= ExploreEventPeriod))
                    {
                        ++eventCycles;
                        StartBigEvent(PickBigEvent(eventCycles));
                    }
                }
            }

            if (bigEvent == BigEventKind.TeamBuilding && eventUntil > now)
            {
                int boostTo = Math.Min(eventUntil, now + 50);
                for (int i = 0; i < kits.Length; ++i)
                    if (active[i]) kits[i].BoostUntil = Math.Max(kits[i].BoostUntil, boostTo);
            }
            if (DeliveryStormActive(now) && now >= nextCrateAt)
            {
                nextCrateAt = now + 95;
                SpawnDeliveryCrate();
            }

            StepDirector();
        }

        private void SpawnDeliveryCrate()
        {
            int targetFloor = ValidPlayer(0) ? people[0].Floor : 0;
            if (targetFloor < 0 || targetFloor >= rooms.Length) targetFloor = 0;
            if (rooms[targetFloor].Number == 0) Open(targetFloor);
            var map = layout.For(targetFloor);
            PlanPoint[] spots = {
                new PlanPoint(12.0, 12.5), new PlanPoint(8.5, 16.5), new PlanPoint(15.5, 16.5),
                new PlanPoint(12.0, 7.5), new PlanPoint(2.5, 14.0), new PlanPoint(21.5, 14.0)
            };
            int startIdx = Math.Abs(now * 13 + targetFloor * 7) % spots.Length;
            PlanPoint chosen = spots[0];
            for (int k = 0; k < spots.Length; ++k)
            {
                var cand = spots[(startIdx + k) % spots.Length];
                if (map.CanStand(cand, 0.45)) { chosen = cand; break; }
            }
            AddProp(new ChaosProp
            {
                Kind = ChaosPropKind.DeliveryCrate,
                Floor = targetFloor,
                Owner = 0,
                Born = now,
                FuseUntil = now + 400, // lands at Born + 40, lingers as loot until Born + 400
                Position = chosen,
                Target = chosen
            });
        }

        private void StartBigEvent(BigEventKind kind)
        {
            bigEvent = kind;
            eventAt = now;
            if (kind == BigEventKind.TeamBuilding)
            {
                eventUntil = now + ShowdownTuning.EventTeamBuildingTicks;
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (!active[i]) continue;
                    kits[i].BoostUntil = Math.Max(kits[i].BoostUntil, now + 200);
                    Tell(i, Bulletin.EventParty);
                }
            }
            else if (kind == BigEventKind.FireDrill)
            {
                eventUntil = now + ShowdownTuning.EventFireDrillTicks;
                for (int i = 0; i < kits.Length; ++i)
                    if (active[i]) Tell(i, Bulletin.EventDrill);
            }
            else if (kind == BigEventKind.YearEndAudit)
            {
                eventUntil = now + ShowdownTuning.EventAuditTicks;
                int hostFloor = ValidPlayer(0) ? people[0].Floor : 0;
                if (hostFloor < 0 || hostFloor >= rooms.Length) hostFloor = 0;
                if (rooms[hostFloor].Number == 0) Open(hostFloor);
                SpawnDirector(hostFloor);
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (!active[i]) continue;
                    Tell(i, people[i].Floor == directorFloor ? Bulletin.DirectorIn : Bulletin.EventAudit);
                }
                Gag(directorFloor, -1, -1, Mishap.Director, director.Position);
                rooms[directorFloor].Instigator = Role.Director;
            }
            else if (kind == BigEventKind.Blackout)
            {
                eventUntil = now + 1100;
                for (int i = 0; i < kits.Length; ++i)
                    if (active[i]) Tell(i, Bulletin.EventBlackout);
            }
            else if (kind == BigEventKind.SprinklerFlood)
            {
                eventUntil = now + 1000;
                for (int i = 0; i < kits.Length; ++i)
                    if (active[i]) Tell(i, Bulletin.EventSprinkler);
            }
            else if (kind == BigEventKind.DeliveryStorm)
            {
                eventUntil = now + 1100;
                nextCrateAt = now + 20;
                for (int i = 0; i < kits.Length; ++i)
                    if (active[i]) Tell(i, Bulletin.EventDelivery);
            }
        }

        private void SpawnDirector(int floor)
        {
            var map = layout.For(floor);
            var spot = new PlanPoint(12.0, 11.6);
            PlanPoint[] fallbacks = {
                new PlanPoint(12.0, 11.6),
                new PlanPoint(12.0, 10.2),
                new PlanPoint(12.0, 16.0),
                new PlanPoint(12.0, 6.2)
            };
            bool hasBoss = rooms[floor].Boss.Alive;
            var bossAt = rooms[floor].Boss.Position;
            bool picked = false;
            for (int i = 0; i < fallbacks.Length; ++i)
            {
                if (!map.CanStand(fallbacks[i], OfficeLayout.PassengerRadius)) continue;
                if (!picked) { spot = fallbacks[i]; picked = true; }
                if (!hasBoss || fallbacks[i].DistanceTo(bossAt) >= 2.8) { spot = fallbacks[i]; break; }
            }
            int n = ConnectedCount();
            int hp = ShowdownTuning.DirectorBaseHealth + (n - 1) * 2;
            directorFloor = floor;
            directorAttacks = 0;
            directorWay = new Pursuit();
            directorTapeImmuneUntil = directorTapeTier = directorFoamImmuneUntil = 0;
            director = new Manager
            {
                Position = spot,
                Aim = spot,
                Yaw = Math.PI,
                Health = hp,
                Maximum = hp,
                Wakes = now + 45,
                Ready = now + 75
            };
        }

        private void StepDirector()
        {
            if (directorFloor < 0 || !director.Alive) return;
            if (bigEvent == BigEventKind.YearEndAudit && eventUntil <= now)
            {
                director.Health = 0;
                director.Attack = Strike.Waiting;
                director.Walking = false;
                directorFloor = -1;
                return;
            }
            director.Walking = false;
            if (!director.Active(now) || director.Stunned > now) return;
            var map = layout.For(directorFloor);
            int target = Target(directorFloor, director.Position, true);
            if (target < 0)
            {
                director.Attack = Strike.Waiting;
                director.Ready = Math.Max(director.Ready, now + 22);
                return;
            }
            if (director.Attack != Strike.Waiting)
            {
                if (now < director.ImpactAt) return;
                var move = director.Attack;
                var start = director.Position;
                director.Attack = Strike.Waiting;
                director.Impact = now;
                bool furious = director.Health * 2 <= director.Maximum;
                director.Ready = now + (furious ? 48 : 70);
                if (move == Strike.Laser)
                {
                    AddShot(directorFloor, 0, Weapon.Paper, start, director.Yaw, false, 0, false, false, true);
                    AddShot(directorFloor, 0, Weapon.Paper, start, director.Yaw - .24, false, 0, false, false, true);
                    AddShot(directorFloor, 0, Weapon.Paper, start, director.Yaw + .24, false, 0, false, false, true);
                }
                else if (move == Strike.Audit)
                {
                    rooms[directorFloor].ImpactAt = now;
                    rooms[directorFloor].Impact = start;
                    for (int i = 0; i < kits.Length; ++i)
                    {
                        if (!On(i, directorFloor) || Sheltered(i)) continue;
                        if (!HitShapes.InCircle(map, start, people[i].Position, ShowdownTuning.AuditWaveRadius)) continue;
                        HurtByDirector(directorFloor, i, Strike.Audit);
                        if (!kits[i].Shield(now))
                        {
                            var push = people[i].Position - start;
                            double len = push.Length;
                            var dir = len > 0.05 ? push * (1.0 / len) : PlanPoint.Forward(director.Yaw);
                            ApplyPlayerImpulse(i, dir * 7.2, ShowdownTuning.TumbleSealTicks);
                        }
                    }
                }
                return;
            }
            var goal = people[target].Position;
            var delta = goal - director.Position;
            double range = delta.Length;
            bool clear = map.Visible(director.Position, goal);
            if (range > .001) director.Yaw = Math.Atan2(delta.X, -delta.Y);
            bool wantAudit = (directorAttacks % 2) == 1;
            if (now >= director.Ready && clear && (wantAudit ? range <= 4.2 : range < 13.0))
            {
                director.Attack = wantAudit ? Strike.Audit : Strike.Laser;
                director.WindUp = now;
                director.Aim = wantAudit ? director.Position : goal;
                ++directorAttacks;
                return;
            }
            if (!wantAudit && clear && range < 2.8) return;
            var before = director.Position;
            double speed = director.Health * 2 <= director.Maximum ? 3.7 : 2.95;
            if (directorWay == null) directorWay = new Pursuit();
            var next = directorWay.Move(map, before, goal, speed, now);
            if (next.DistanceTo(before) < .001) return;
            director.Walking = true;
            director.Position = next;
            director.Yaw = Math.Atan2(next.X - before.X, before.Y - next.Y);
        }

        private void HurtByDirector(int floor, int slot, Strike cause)
        {
            var kit = kits[slot];
            if (kit.HurtAt > 0 && now - kit.HurtAt < ShowdownTuning.HurtGateTicks) return;
            if (!kit.Shield(now) && (kit.Hurt(now) || kit.Recovering(now))) return;
            kits[slot].HurtAt = now;
            if (kit.Shield(now))
            {
                if (kit.GuardUntil > now)
                {
                    Gain(slot, StampBook.Reflect);
                    Tell(slot, Bulletin.Rebound);
                    HitDirector(slot, 2);
                }
                else
                {
                    kits[slot].ArmorReady = now + 510;
                    Tell(slot, Bulletin.Blocked);
                }
                return;
            }
            kits[slot].SlowUntil = now + (cause == Strike.Audit ? 95 : 82);
            Tell(slot, cause == Strike.Audit ? Bulletin.AuditWave : Bulletin.AuditLaser);
        }

        private void HitDirector(int slot, int damage, int interruptStep = 2)
        {
            if (directorFloor < 0 || !director.Alive) return;
            if (ValidPlayer(slot)) kits[slot].HitAt = now;
            director.Health = Math.Max(0, director.Health - damage);
            director.HitAt = now;
            if (director.Health == 0)
            {
                director.Walking = false;
                director.OutAt = now;
                director.Attack = Strike.Waiting;
                if (bigEvent == BigEventKind.YearEndAudit && eventUntil > now)
                    eventUntil = now;
                for (int i = 0; i < kits.Length; ++i)
                {
                    if (i != slot && !On(i, directorFloor)) continue;
                    ClearSlow(i, slot);
                    kits[i].RushUntil = Math.Max(kits[i].RushUntil, now + 360);
                    AwardCoins(i, ShowdownTuning.CoinDirectorDown, 150);
                    if (!kits[i].Has(StampBook.Boss))
                    {
                        Gain(i, StampBook.Boss);
                        kits[i].Weapon = Weapon.Pan;
                        burst[i] = 0;
                    }
                    else
                    {
                        GrantNextMod(i);
                    }
                    Tell(i, Bulletin.DirectorDown);
                }
                RecordHighlight(HighlightKind.DirectorDown, 1);
                return;
            }
            if (director.Attack != Strike.Waiting &&
                (damage >= 2 || (director.Maximum - director.Health) % interruptStep == 0))
            {
                Doze(ref director, now + 39);
                if (ValidPlayer(slot)) Tell(slot, Bulletin.Interrupt);
            }
        }

        private void GrantNextMod(int slot)
        {
            ComboMod[] order = { ComboMod.RicochetPan, ComboMod.StunStapler, ComboMod.RocketChair, ComboMod.JetCart };
            for (int i = 0; i < order.Length; ++i)
            {
                if (kits[slot].HasMod(order[i])) continue;
                kits[slot].Mods |= order[i];
                return;
            }
        }

        // During Fire Drill, rivals panic and scatter away from the closest player on the floor.
        private bool ScatterDuringDrill(int floor, ref Manager foe, bool preserveSeal)
        {
            if (!FireDrillActive(now)) return false;
            if (preserveSeal && Signing(floor, 1)) return false;
            var map = layout.For(floor);
            int near = Target(floor, foe.Position, false);
            if (near < 0) return false;
            foe.Attack = Strike.Waiting;
            var away = foe.Position - people[near].Position;
            double len = away.Length;
            var dir = len > .01 ? away * (1 / len) : new PlanPoint(0, 1);
            var step = GroundMotion.Limit(dir * 3.4 * GroundMotion.Step, 3.4 * GroundMotion.Step);
            var next = GroundMotion.Slide(foe.Position, step, OfficeLayout.PassengerRadius, map);
            if (next.DistanceTo(foe.Position) > .001)
            {
                foe.Yaw = Math.Atan2(next.X - foe.Position.X, foe.Position.Y - next.Y);
                foe.Position = next;
                foe.Walking = true;
            }
            return true;
        }
    }
}
