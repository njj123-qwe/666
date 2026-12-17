using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class GameplayFixesCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));

        public static void Run()
        {
            ClearSlowGrantsRecoveryProtection();
            ShredderCapAndPanBuff();
            ProjectilePoolReservesEnemyPies();
            EnemyPieOwnerNeverCreditsHost();
            EnemyHpScalesWithConnectedPlayers();
            SleeperCcCapAndSealPreservation();
            SlackerDisguiseDoesNotStack();
            MonitorPhotoDoesNotSummonBoss();
            PodiumTicksResetOnFloorLeave();
            WalkHomeCacheEquivalenceAndSpeed();
            CourierOutletNudgesWhenOccupied();
        }

        private sealed class Arena
        {
            internal readonly OfficeSimulation Clock;
            internal readonly PlayerBody[] Team;
            internal readonly PassengerBody[] Crowd;
            internal readonly ShowdownPlay Engine;
            internal readonly bool[] Active, InLift;
            internal CartBody Cart;
            internal int Tick { get { return Clock.Current.Tick; } }
            internal ShowdownFrame View { get { return Engine.Frame(); } }
            internal DepartmentState Room { get { return View.Floor(0); } }
            internal FloorMap Map { get { return Clock.Layout.For(0); } }
            internal int First { get { return Array.FindIndex(Crowd, p => p.Floor == 0); } }

            internal Arena(Func<DepartmentState, bool> match, int crew = 1)
            {
                var deck = Deck.ForTower(Shifts, 1409);
                for (int seed = 1; seed < 1200; ++seed)
                {
                    var game = OfficeSimulation.Open(deck.Draw(crew), seed);
                    if (!match(game.Effects.Showdown.Floor(0))) continue;
                    Clock = game;
                    Team = Enumerable.Range(0, crew).Select(game.Player).ToArray();
                    Crowd = Enumerable.Range(0, game.Current.Total).Select(game.Passenger).ToArray();
                    Active = Enumerable.Repeat(true, crew).ToArray();
                    InLift = new bool[crew];
                    Cart = game.Cart;
                    Engine = new ShowdownPlay(game.Layout, Team, Crowd, Active, InLift);
                    return;
                }
                throw new InvalidOperationException("No matching floor fixture");
            }

            internal void Step(PlayerIntent[] cmds = null, int mask = 1)
            {
                if (cmds == null) cmds = new PlayerIntent[Team.Length];
                Engine.Step(Clock.Current, cmds, mask, Cart);
                Clock.Tick(null);
            }

            internal void Fire(int slot = 0, KitKeys key = KitKeys.None, bool fire = false, int mask = 1)
            {
                var cmds = new PlayerIntent[Team.Length];
                cmds[slot].Kit = key;
                cmds[slot].SlidePressed = fire;
                Step(cmds, mask);
            }

            internal void Wait(int ticks)
            {
                for (int i = 0; i < ticks; ++i) Step();
            }

            internal void Face(int slot, PlanPoint target)
            {
                var d = target - Team[slot].Position;
                Team[slot].Yaw = Math.Atan2(d.X, -d.Y);
            }
        }

        private static Manager ActorAt(double x, double y, int hp, int ready = 0, int stunned = 0)
        {
            return new Manager
            {
                Position = new PlanPoint(x, y),
                Aim = new PlanPoint(x, y),
                Health = hp,
                Maximum = hp,
                Ready = ready,
                Stunned = stunned
            };
        }

        private static void ClearSlowGrantsRecoveryProtection()
        {
            // 1. Teammate rescue shot starts 0.8s (40-tick) recovery protection.
            var rescue = new Arena(d => d.Number != 3, 2);
            var room = rescue.Room;
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = new Manager();
            room.Snitch = ActorAt(12, 11.5, 2);
            rescue.Engine.PlaceCast(room);
            rescue.Team[0].Position = new PlanPoint(12, 2.0); // sheltered in green lift
            rescue.Team[1].Position = new PlanPoint(12, 14.5);
            // Wait until Snitch reports Player 1.
            while (!rescue.View.Kit(1).Hurt(rescue.Tick) && rescue.Tick < 150) rescue.Step();
            Check.Eq(true, rescue.View.Kit(1).Hurt(rescue.Tick), "player 1 should be slowed by report");
            int firstHurt = rescue.View.Kit(1).HurtAt;
            // Advance past the 46-tick HurtAt gate while still slowed (slow lasts 90 ticks).
            rescue.Wait(50);
            Check.Eq(true, rescue.Tick - firstHurt >= ShowdownTuning.HurtGateTicks);
            Check.Eq(true, rescue.View.Kit(1).Hurt(rescue.Tick), "still slowed at +50 ticks");
            // Player 0 rescues Player 1 with a paper shot.
            rescue.Team[0].Position = new PlanPoint(12, 16.5);
            rescue.Face(0, rescue.Team[1].Position);
            rescue.Fire(0, fire: true);
            while (rescue.View.Kit(1).Hurt(rescue.Tick) && rescue.Tick < firstHurt + 85) rescue.Step();
            int rescuedTick = rescue.Tick;
            Check.Eq(false, rescue.View.Kit(1).Hurt(rescuedTick), "rescue clears active slow");
            Check.Eq(true, rescue.View.Kit(1).SlowUntil > 0, "SlowUntil must stay > 0 for Recovering()");
            Check.Eq(true, rescue.View.Kit(1).Recovering(rescuedTick), "rescue must start 0.8s recovery");
            Check.Eq(true, rescue.View.Kit(1).Recovering(rescuedTick + ShowdownTuning.RecoveryTicks - 1));
            Check.Eq(false, rescue.View.Kit(1).Recovering(rescuedTick + ShowdownTuning.RecoveryTicks));
            Check.Eq(true, rescue.View.Kit(0).Has(StampBook.Rescue));

            // 2. Coffee rescue also starts 0.8s protection and blocks re-slow during recovery.
            var coffee = new Arena(d => d.Item == Supply.Coffee && d.Number != 3, 2);
            coffee.Team[0].Position = coffee.Map.Annex.Tool;
            coffee.Step();
            Check.Eq(Supply.Coffee, coffee.View.Kit(0).Item);
            var cRoom = coffee.Room;
            cRoom.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            cRoom.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            cRoom.Snitch = ActorAt(12, 11.5, 2);
            cRoom.Boss = ActorAt(12, 17.0, 8, ready: 999);
            coffee.Engine.PlaceCast(cRoom);
            coffee.Team[0].Position = new PlanPoint(12, 2.0);
            coffee.Team[1].Position = new PlanPoint(12, 14.5);
            while (!coffee.View.Kit(1).Hurt(coffee.Tick) && coffee.Tick < 150) coffee.Step();
            coffee.Wait(50);
            Check.Eq(true, coffee.View.Kit(1).Hurt(coffee.Tick));
            // Position a fresh boss ready to seal Player 1 right after coffee.
            coffee.Fire(0, key: KitKeys.Tool);
            int coffeeTick = coffee.Tick;
            Check.Eq(false, coffee.View.Kit(1).Hurt(coffeeTick));
            Check.Eq(true, coffee.View.Kit(1).Recovering(coffeeTick), "coffee must start 0.8s recovery");
            Check.Eq(true, coffee.View.Kit(0).Has(StampBook.Rescue));
            // Put an immediately-impacting pie right onto Player 1 during recovery window.
            var bRoom = coffee.Room;
            bRoom.Boss = new Manager
            {
                Position = new PlanPoint(12, 15.2),
                Aim = coffee.Team[1].Position,
                Yaw = 0,
                Health = 8,
                Maximum = 8,
                Attack = Strike.Seal,
                WindUp = coffeeTick - Manager.Duration(Strike.Seal) + 5
            };
            coffee.Engine.PlaceCast(bRoom);
            coffee.Wait(10);
            Check.Eq(false, coffee.View.Kit(1).Hurt(coffee.Tick), "cannot re-slow player during coffee 0.8s recovery");

            Console.WriteLine("OK ClearSlow 0.8s protection (shot rescue + coffee)");
        }

        private static void ShredderCapAndPanBuff()
        {
            // 1. Shredder single-target cap (<= 2 dmg/volley) & no trivial 1st-shot boss interrupt.
            var sh = new Arena(d => d.Weapon == Weapon.Shredder);
            sh.Team[0].Position = sh.Map.Annex.Armory;
            sh.Step();
            Check.Eq(Weapon.Shredder, sh.View.Kit(0).Weapon);
            var room = sh.Room;
            room.Snitch = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = new Manager
            {
                Position = new PlanPoint(12, 14.5),
                Aim = new PlanPoint(12, 17.0),
                Health = 6,
                Maximum = 6,
                Attack = Strike.Seal,
                WindUp = sh.Tick
            };
            sh.Engine.PlaceCast(room);
            sh.Team[0].Position = new PlanPoint(12, 16.5);
            sh.Face(0, room.Boss.Position);
            sh.Fire(0, fire: true);
            Check.Eq(5, sh.View.ShotCount, "shredder still fires 5 pellets");
            Check.Eq(ShowdownTuning.ShredderCooldownTicks, sh.View.Kit(0).ReadyAt - sh.Tick);
            sh.Wait(12);
            Check.Eq(4, sh.Room.Boss.Health, "single close shredder volley must be capped at 2 damage");
            Check.Eq(Strike.Seal, sh.Room.Boss.Attack, "first shredder volley must not trivially interrupt boss");

            // 2nd volley after cooldown crosses 3 damage taken and interrupts boss.
            sh.Wait(ShowdownTuning.ShredderCooldownTicks - 12);
            sh.Fire(0, fire: true);
            sh.Wait(12);
            Check.Eq(2, sh.Room.Boss.Health, "second shredder volley deals 2 more damage");
            Check.Eq(Strike.Waiting, sh.Room.Boss.Attack, "boss interrupted at 3 damage threshold");

            // 2. Shredder multi-target spread hits distinct enemies in cone.
            var multi = new Arena(d => d.Weapon == Weapon.Shredder);
            multi.Team[0].Position = multi.Map.Annex.Armory;
            multi.Step();
            var mRoom = multi.Room;
            mRoom.Boss = new Manager();
            mRoom.Snitch = ActorAt(12, 14.0, 2, ready: 999);
            mRoom.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(10.9, 14.2, 3, ready: 999) };
            mRoom.Right = new Deputy { Role = Role.Blame, Body = ActorAt(13.1, 14.2, 3, ready: 999) };
            multi.Engine.PlaceCast(mRoom);
            multi.Team[0].Position = new PlanPoint(12, 17.5);
            multi.Face(0, mRoom.Snitch.Position);
            multi.Fire(0, fire: true);
            multi.Wait(15);
            int damaged = (multi.Room.Snitch.Health < 2 ? 1 : 0) +
                (multi.Room.Left.Body.Health < 3 ? 1 : 0) +
                (multi.Room.Right.Body.Health < 3 ? 1 : 0);
            Check.Eq(true, damaged >= 2, "shredder cone should still hit multiple distinct enemies");

            // 3. Golden Pan buff: 3 outbound + 3 return = 6 damage boomerang.
            var pan = new Arena(d => d.Number != 3);
            var pRoom = pan.Room;
            pRoom.Snitch = new Manager();
            pRoom.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            pRoom.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            pRoom.Boss = ActorAt(12, 14.0, 1, ready: 999);
            pan.Engine.PlaceCast(pRoom);
            pan.Team[0].Position = new PlanPoint(12, 16.5);
            pan.Face(0, pRoom.Boss.Position);
            pan.Fire(0, fire: true);
            pan.Wait(35);
            pan.Team[0].Position = pan.Room.Boss.Position;
            pan.Step();
            Check.Eq(Weapon.Pan, pan.View.Kit(0).Weapon);
            // Place a fresh 6-HP boss at 5m and throw one golden pan.
            pRoom = pan.Room;
            pRoom.Boss = ActorAt(12, 10.5, 6, ready: 999);
            pan.Engine.PlaceCast(pRoom);
            pan.Team[0].Position = new PlanPoint(12, 15.5);
            pan.Face(0, pRoom.Boss.Position);
            pan.Wait(60);
            pan.Fire(0, fire: true);
            pan.Wait(15);
            Check.Eq(3, pan.Room.Boss.Health, "pan outbound must deal 3 damage");
            pan.Wait(35);
            Check.Eq(0, pan.Room.Boss.Health, "pan return must deal 3 more damage (6 total)");

            Console.WriteLine("OK Shredder cap (2/volley, 3.70 DPS) + Golden Pan buff (3+3, 5.36 DPS)");
        }

        private static void ProjectilePoolReservesEnemyPies()
        {
            var s = new Arena(d => d.Weapon == Weapon.Shredder && d.Wear == Workwear.Gloves, 4);
            // Unlock secret room and equip Shredder + Gloves on all 4 players.
            s.Team[0].Position = s.Map.Annex.HiddenDoor;
            s.Step();
            for (int i = 0; i < 4; ++i) s.Team[i].Position = s.Map.Annex.Armory;
            s.Step();
            for (int i = 0; i < 4; ++i) s.Team[i].Position = s.Map.Annex.Locker;
            s.Step();
            // Switch all 4 to Paper (life 48t, gloves cooldown 12t) to build up persistent player shots,
            // then switch back to Shredder (5 pellets each) to exceed the 26-shot player cap.
            var cmds = new PlayerIntent[4];
            for (int i = 0; i < 4; ++i)
            {
                s.Team[i].Position = new PlanPoint(11.4 + i * .4, 18.2);
                s.Team[i].Yaw = 0;
                cmds[i].Kit = KitKeys.Weapon;
            }
            s.Step(cmds); // now on Paper
            var room = s.Room;
            room.Snitch = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = ActorAt(12, 19.0, 4, ready: 999);
            room.Boss.Maximum = 12;
            s.Engine.PlaceCast(room);

            // Fire 2 volleys of Paper (12t apart -> 8 long-lived shots in clear central aisle).
            for (int i = 0; i < 4; ++i) { cmds[i].Kit = KitKeys.None; cmds[i].SlidePressed = true; }
            s.Step(cmds); // +4 Paper
            s.Wait(11);
            s.Step(cmds); // +4 Paper = 8 Paper in flight
            // Switch back to Shredder and wait 12t for Paper cooldown to finish.
            for (int i = 0; i < 4; ++i) { cmds[i].Kit = KitKeys.Weapon; cmds[i].SlidePressed = false; }
            s.Step(cmds);
            s.Wait(11);
            // Stage furious boss to release 3 pies on the exact next tick while all 4 players fire 20 Shredder pellets!
            room = s.Room;
            room.Boss = new Manager
            {
                Position = new PlanPoint(12, 19.2),
                Aim = new PlanPoint(12, 18.2),
                Yaw = 0,
                Health = 4,
                Maximum = 12,
                Attack = Strike.Pie,
                WindUp = s.Tick + 1 - Manager.Duration(Strike.Pie)
            };
            s.Engine.PlaceCast(room);
            for (int i = 0; i < 4; ++i) { cmds[i].Kit = KitKeys.None; cmds[i].SlidePressed = true; }
            s.Step(cmds); // 8 Paper + 20 Shredder attempts -> capped at 26 player shots + 3 boss pies = 29!

            int playerShots = 0, pies = 0;
            for (int i = 0; i < s.View.ShotCount; ++i)
            {
                if (s.View.Shot(i).Pie) ++pies;
                else ++playerShots;
            }
            Check.Eq(ShowdownTuning.MaxPlayerShots, playerShots, "player shots should saturate at cap 26");
            Check.Eq(3, pies, "all 3 furious boss pies must spawn despite saturated player shots");
            Check.Eq(true, s.View.ShotCount <= ShowdownFrame.Limit, "total pool must stay <= 32");
            Console.WriteLine("OK projectile pool reservation: {0} player (cap {1}) + {2} pies (total {3}/32)",
                playerShots, ShowdownTuning.MaxPlayerShots, pies, s.View.ShotCount);
        }

        private static void EnemyPieOwnerNeverCreditsHost()
        {
            var s = new Arena(d => d.Number != 3, 2);
            var room = s.Room;
            room.Snitch = new Manager();
            // Monitor camera aimed straight in the path of the boss's pie.
            room.Left = new Deputy
            {
                Role = Role.Monitor,
                Until = s.Tick + 200,
                Body = new Manager
                {
                    Position = new PlanPoint(15, 14.5),
                    Aim = new PlanPoint(12, 16.0),
                    Health = 3,
                    Maximum = 3
                }
            };
            room.Right = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Boss = new Manager
            {
                Position = new PlanPoint(12, 11.5),
                Aim = new PlanPoint(12, 19.0),
                Yaw = Math.PI,
                Health = 8,
                Maximum = 8,
                Attack = Strike.Pie,
                WindUp = s.Tick + 1 - Manager.Duration(Strike.Pie)
            };
            s.Engine.PlaceCast(room);
            s.Team[0].Position = new PlanPoint(12, 2.0);  // host sheltered far away
            s.Team[1].Position = new PlanPoint(12, 19.0); // target in hall outside Monitor's 2.45m circle
            s.Step();
            Check.Eq(1, s.View.ShotCount);
            Check.Eq(true, s.View.Shot(0).Pie);
            Check.Eq(0, s.View.Shot(0).Owner, "wire-safe sentinel owner 0");
            s.Wait(30);
            Check.Eq(0, s.View.Kit(0).HitAt, "enemy pie must never credit host slot 0 HitAt");
            Check.Eq(true, s.Room.Left.Working(s.Tick), "enemy pie must not cancel Monitor camera as if player-owned");
            Console.WriteLine("OK enemy pie Owner=0 wire-safe and never credits host");
        }

        private static void EnemyHpScalesWithConnectedPlayers()
        {
            // Find a seed where floor 0 has no boss at start (only Snitch + 2 deputies) and floor 1 starts with Boss.
            OfficeSimulation sim = null;
            var deck = Deck.ForTower(Shifts, 2025);
            for (int seed = 1; seed < 100; ++seed)
            {
                var candidate = OfficeSimulation.Open(deck.Draw(4), seed);
                if (candidate.Effects.Showdown.Floor(0).Boss.Maximum == 0)
                {
                    sim = candidate;
                    break;
                }
            }
            Check.Eq(true, sim != null);
            // Opening 4 players: Snitch = 2 + 4/3 = 3, Deputies = 3 + 4/3 = 4.
            Check.Eq(3, sim.Effects.Showdown.Floor(0).Snitch.Maximum);
            Check.Eq(4, sim.Effects.Showdown.Floor(0).Left.Body.Maximum);

            // Disconnect 3 peers so only slot 0 remains connected.
            sim.Tick(null, new[] { 1, 2, 3 });
            Check.Eq(1, sim.Current.Connected.Count);

            // Wait for Snitch to report slot 0 and summon Floor 0 Boss -> must scale for 1 connected player (HP 6, not 12!).
            for (int t = 0; t < 260 && sim.Effects.Showdown.Floor(0).Boss.Maximum == 0; ++t)
                sim.Tick(null);
            Check.Eq(6, sim.Effects.Showdown.Floor(0).Boss.Maximum,
                "boss summoned after 3 disconnects should scale to 1 connected player (6 HP)");

            // Also verify opening a new floor via ShowdownPlay scales deputies & boss to connected count = 2.
            var arena = new Arena(d => true, 4);
            arena.Active[2] = false;
            arena.Active[3] = false;
            arena.Step(mask: 3); // opens floor 1 while only 2 players are active
            var floor1 = arena.View.Floor(1);
            Check.Eq(8, floor1.Boss.Maximum, "floor 1 boss with 2 connected should have 8 HP");
            Check.Eq(3, floor1.Left.Body.Maximum, "floor 1 deputy with 2 connected should have 3 HP");
            Console.WriteLine("OK connected-player HP scaling (4p->1p boss=6, 4p->2p boss=8 deputy=3)");
        }

        private static void SleeperCcCapAndSealPreservation()
        {
            // Find a solo tower simulation where passenger 0 has Trait.Sleeper and no phone hazard.
            OfficeSimulation sim = null;
            for (int seed = 1; seed < 800; ++seed)
            {
                var shift = Deck.ForTower(Shifts, seed).Draw(1);
                if (shift.Hazard == "M") continue;
                var candidate = OfficeSimulation.Open(shift, 9101);
                if (candidate.Passenger(0).Trait == Trait.Sleeper && candidate.Passenger(0).Id != "D")
                {
                    sim = candidate;
                    break;
                }
            }
            Check.Eq(true, sim != null, "missing Sleeper seed");

            // Use a live ShowdownPlay wired to a real Round where player 0 holds Sleeper rider 0.
            var team = new[] { sim.Player(0) };
            var crowd = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var active = new[] { true };
            var inLift = new[] { false };
            var show = new ShowdownPlay(sim.Layout, team, crowd, active, inLift);

            // Walk player 0 to rider 0 and grab them inside real OfficeSimulation so state.Holders[0] == rider 0.
            var grabSim = sim;
            int seq = 0;
            for (int t = 0; t < 200 && !grabSim.Current.Holders.ContainsKey(0); ++t)
            {
                var p = grabSim.Player(0);
                var r = grabSim.Passenger(0);
                var d = r.Position - p.Position;
                var input = new PlayerIntent(grabSim.Current.RoundId, 0, ++seq);
                double yaw = Math.Atan2(d.X, -d.Y);
                input.YawDelta = GroundMotion.Wrap(yaw - p.Yaw);
                if (d.Length > 1.3) input.Forward = 1;
                else { input.GrabPressed = input.GrabHeld = true; }
                grabSim.Tick(new[] { input });
            }
            Check.Eq(true, grabSim.Current.Holders.ContainsKey(0), "failed to grab Sleeper");

            // Stage a Boss right next to the player and drag the Sleeper back and forth for 1000 ticks.
            var startRoom = show.Frame().Floor(0);
            startRoom.Snitch = new Manager();
            startRoom.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            startRoom.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            startRoom.Boss = ActorAt(12, 13.0, 12);
            show.PlaceCast(startRoom);
            var heldSnap = grabSim.Current;
            int stunnedTicks = 0;
            int sealsStarted = 0;
            int sealsCancelled = 0;
            bool wasSealing = false;
            int sealImpactAt = 0;
            var emptyCmds = new PlayerIntent[1];
            for (int tick = 1; tick <= 1000; ++tick)
            {
                // Move player 0 + held Sleeper smoothly back and forth within 2.5m of Boss at >= 1.0 m/s.
                double x = 11.2 + (tick % 40 < 20 ? (tick % 20) * .08 : (20 - tick % 20) * .08);
                double vx = tick % 40 < 20 ? 4.0 : -4.0;
                team[0].Position = new PlanPoint(x, 14.5);
                team[0].Velocity = new PlanPoint(vx, 0);
                crowd[0].Position = new PlanPoint(x, 13.8);
                crowd[0].Velocity = new PlanPoint(vx, 0);
                // Advance a synthetic Snapshot tick while preserving Holders[0] = crowd[0].Id.
                show.Step(heldSnap, emptyCmds, 1, grabSim.Cart);
                var nextInput = new PlayerIntent(grabSim.Current.RoundId, 0, ++seq) { GrabHeld = true };
                grabSim.Tick(new[] { nextInput });
                heldSnap = grabSim.Current;
                var b = show.Frame().Floor(0).Boss;
                int now = show.Frame().Floor(0).Boss.Stunned;
                if (now > heldSnap.Tick) ++stunnedTicks;
                if (wasSealing && b.Attack != Strike.Seal && heldSnap.Tick < sealImpactAt)
                    ++sealsCancelled;
                if (!wasSealing && b.Attack == Strike.Seal)
                {
                    ++sealsStarted;
                    sealImpactAt = b.ImpactAt;
                }
                wasSealing = b.Attack == Strike.Seal;
            }
            double ratio = stunnedTicks / 1000.0;
            Console.WriteLine("Sleeper 1000t drag: boss stunned={0}/1000 ({1:P1}), sealsStarted={2}, sealsCancelled={3}",
                stunnedTicks, ratio, sealsStarted, sealsCancelled);
            Check.Eq(true, stunnedTicks > 0, "Sleeper should still CC boss briefly");
            Check.Eq(true, ratio < 0.25, "boss CC ratio must be < 25%, got " + ratio);
            Check.Eq(true, sealsStarted > 0, "boss should wind up Seals during test");
            Check.Eq(0, sealsCancelled, "Sleeper must never cancel a locked Seal");
        }

        private static void SlackerDisguiseDoesNotStack()
        {
            // Two players both holding Slackers next to a Boss winding up an attack.
            var arena = new Arena(d => d.Number != 3, 2);
            // Find two riders on floor 0 or place both riders on floor 0 with Trait.Slacker.
            arena.Crowd[0].Floor = 0;
            arena.Crowd[0].Trait = Trait.Slacker;
            arena.Crowd[1].Floor = 0;
            arena.Crowd[1].Trait = Trait.Slacker;
            var room = arena.Room;
            room.Snitch = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = new Manager
            {
                Position = new PlanPoint(12, 13.5),
                Aim = new PlanPoint(12, 14.5),
                Health = 8,
                Maximum = 8,
                Attack = Strike.Seal,
                WindUp = 1
            };
            arena.Engine.PlaceCast(room);
            // Use a direct Round to create a clean snapshot with two holders on floor 0.
            var bare = new Round(Shifts.Create("M1", "K", 2), 778);
            var g1 = new Frame(778, 1);
            g1.Inputs.Add(new RoundInput(0, HandAction.Grab, "A"));
            g1.Inputs.Add(new RoundInput(1, HandAction.Grab, "B"));
            var snap = bare.Step(g1);
            Check.Eq("A", snap.Holders[0]);
            Check.Eq("B", snap.Holders[1]);
            arena.Crowd[0].Id = "A";
            arena.Crowd[1].Id = "B";
            arena.Team[0].Position = new PlanPoint(11.6, 14.5);
            arena.Team[1].Position = new PlanPoint(12.4, 14.5);
            arena.Crowd[0].Position = new PlanPoint(11.6, 14.0);
            arena.Crowd[1].Position = new PlanPoint(12.4, 14.0);

            var cmds = new PlayerIntent[2];
            arena.Engine.Step(snap, cmds, 1, arena.Cart);
            Check.Eq(Mishap.Disguise, arena.Room.Clash);
            Check.Eq(true, arena.Crowd[0].TraitAt > 0, "first slacker triggered");
            Check.Eq(0, arena.Crowd[1].TraitAt, "second slacker must not stack on same tick");
            int firstStunEnd = arena.Room.Boss.Stunned;

            // Advance just past stun end (still inside BossTraitImmunity window) and start another boss windup.
            for (int t = 2; t <= firstStunEnd + 5; ++t)
                snap = bare.Step(new Frame(778, t));
            var wakeRoom = arena.Room;
            wakeRoom.Boss.Attack = Strike.Seal;
            wakeRoom.Boss.WindUp = snap.Tick;
            wakeRoom.Boss.Aim = arena.Team[1].Position;
            arena.Engine.PlaceCast(wakeRoom);
            arena.Engine.Step(snap, cmds, 1, arena.Cart);
            Check.Eq(0, arena.Crowd[1].TraitAt, "second slacker must respect boss trait immunity window");
            Check.Eq(Strike.Seal, arena.Room.Boss.Attack, "boss attack must not be cancelled during immunity window");
            Console.WriteLine("OK Slacker Disguise immunity prevents multi-slacker stacking");
        }

        private static void MonitorPhotoDoesNotSummonBoss()
        {
            var s = new Arena(d => d.Number != 3);
            var room = s.Room;
            room.Snitch = new Manager();
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Monitor, Body = ActorAt(12, 17.5, 3) };
            room.Right = new Deputy { Role = Role.Overtime, Body = new Manager() };
            s.Engine.PlaceCast(room);
            s.Team[0].Position = new PlanPoint(8, 17.5);
            // Wait for Monitor to wind up and take a photo of Player 0.
            while (!s.View.Kit(0).Hurt(s.Tick) && s.Tick < 150) s.Step();
            Check.Eq(true, s.View.Kit(0).Hurt(s.Tick), "Monitor photo should slow player");
            Check.Eq(Bulletin.Camera, s.View.Kit(0).Story);
            Check.Eq(0, s.Room.Boss.Maximum, "Monitor photo must NOT summon Boss");
            Check.Eq(false, s.Room.Boss.Alive);
            Console.WriteLine("OK Monitor camera slows player without summoning Boss");
        }

        private static void PodiumTicksResetOnFloorLeave()
        {
            var s = new Arena(d => d.Number == 16);
            var pad = s.Map.Annex.Feature(1);
            s.Team[0].Position = pad;
            s.Wait(10);
            Check.Eq(0, s.Room.FeatureAt, "10 ticks should not trigger 15-tick podium");
            // Leave floor via lift for 1 tick -> podiumTicks must reset.
            s.InLift[0] = true;
            s.Step();
            s.InLift[0] = false;
            // Stand 10 more ticks: if podiumTicks had not reset, 10 + 10 >= 15 would have triggered!
            s.Wait(10);
            Check.Eq(0, s.Room.FeatureAt, "podiumTicks must reset when leaving the floor");
            s.Wait(5);
            Check.Eq(true, s.Room.FeatureAt > 0, "15 uninterrupted ticks trigger podium");
            Console.WriteLine("OK 16F podiumTicks reset on floor leave");
        }

        private static double ReferenceWalkLength(PlanPoint start, PlanPoint home, FloorMap map)
        {
            const double radius = OfficeLayout.PassengerRadius;
            if (map.CanPass(start, home, radius)) return start.DistanceTo(home);
            var nodes = new List<PlanPoint> { start, home };
            const double pad = radius + .03;
            foreach (var b in map.Blocks)
            {
                var pts = new[]
                {
                    new PlanPoint(b.MinX - pad, b.MinY - pad),
                    new PlanPoint(b.MinX - pad, b.MaxY + pad),
                    new PlanPoint(b.MaxX + pad, b.MinY - pad),
                    new PlanPoint(b.MaxX + pad, b.MaxY + pad)
                };
                foreach (var pt in pts)
                    if (map.CanStand(pt, radius)) nodes.Add(pt);
            }
            var costs = new double[nodes.Count];
            var visited = new bool[nodes.Count];
            for (int i = 1; i < costs.Length; ++i) costs[i] = double.PositiveInfinity;
            for (int i = 0; i < nodes.Count; ++i)
            {
                int next = -1;
                for (int j = 0; j < nodes.Count; ++j)
                    if (!visited[j] && (next < 0 || costs[j] < costs[next])) next = j;
                if (next < 0 || double.IsInfinity(costs[next])) return double.PositiveInfinity;
                if (next == 1) return costs[1];
                visited[next] = true;
                for (int j = 0; j < nodes.Count; ++j)
                {
                    if (visited[j]) continue;
                    double cost = costs[next] + nodes[next].DistanceTo(nodes[j]);
                    if (cost >= costs[j] || !map.CanPass(nodes[next], nodes[j], radius)) continue;
                    costs[j] = cost;
                }
            }
            return costs[1];
        }

        private static double CachedWalkLength(PlanPoint start, PlanPoint home, FloorMap map)
        {
            var path = new WalkHome(start, home, map);
            var cur = start;
            double total = 0;
            PlanPoint next;
            int guard = 0;
            while (path.Next(cur, out next))
            {
                Check.Eq(true, map.CanPass(cur, next, OfficeLayout.PassengerRadius), "cached segment must pass");
                total += cur.DistanceTo(next);
                cur = next;
                Check.Eq(true, ++guard < 200, "path loop");
            }
            return cur.DistanceTo(home) < 1e-4 ? total : double.PositiveInfinity;
        }

        private static void WalkHomeCacheEquivalenceAndSpeed()
        {
            foreach (int num in new[] { 8, 38 })
            {
                var spec = new TowerFloor(num, 0, 0, num == 8 ? ToyKind.Fan : ToyKind.Belt, 0);
                var closed = DepartmentLayout.Build(spec, false);
                var open = DepartmentLayout.Build(spec, true);
                Check.Eq(false, ReferenceEquals(closed.GetWalkGraph(), open.GetWalkGraph()),
                    "unlocked FloorMap must build its own WalkGraph");
                Check.Eq(true, ReferenceEquals(closed.GetWalkGraph(), closed.GetWalkGraph()),
                    "repeated queries reuse cached WalkGraph");

                var pts = new List<PlanPoint>();
                foreach (var st in closed.Stations)
                    if (closed.CanStand(st, OfficeLayout.PassengerRadius)) pts.Add(st);
                pts.Add(new PlanPoint(12, 5.12));
                pts.Add(new PlanPoint(12, 17.5));
                pts.Add(new PlanPoint(3.75, 17.5));
                pts.Add(new PlanPoint(20.25, 17.5));

                var pairs = new List<PlanPoint[]>();
                for (int a = 0; a < pts.Count && pairs.Count < 20; ++a)
                for (int b = a + 1; b < pts.Count && pairs.Count < 20; ++b)
                    if (!closed.CanPass(pts[a], pts[b], OfficeLayout.PassengerRadius))
                        pairs.Add(new[] { pts[a], pts[b] });

                foreach (var map in new[] { closed, open })
                {
                    foreach (var pair in pairs)
                    {
                        double expected = ReferenceWalkLength(pair[0], pair[1], map);
                        double actual = CachedWalkLength(pair[0], pair[1], map);
                        Check.Eq(true, Math.Abs(expected - actual) < 1e-6,
                            "WalkHome length mismatch on " + num + "F: " + expected + " vs " + actual);
                    }
                }

                // Warm 20-rebuild timing sanity check.
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < pairs.Count; ++i)
                {
                    var p = new WalkHome(pairs[i][0], pairs[i][1], closed);
                    PlanPoint tmp;
                    p.Next(pairs[i][0], out tmp);
                }
                sw.Stop();
                Console.WriteLine("OK WalkHome cache {0}F: 20 pairs exact match, warm 20 rebuilds = {1:F2} ms",
                    num, sw.Elapsed.TotalMilliseconds);
            }
        }

        private static void CourierOutletNudgesWhenOccupied()
        {
            var outlet = new PlanPoint(12, 6.18);
            // 1. Blocked by another coworker at (12, 6.18).
            var byRider = new Arena(d => d.Number == 8, 2);
            int i = byRider.First;
            int blocker = i == 0 ? 1 : 0;
            byRider.Crowd[blocker].Floor = 0;
            byRider.Crowd[blocker].Active = true;
            byRider.Crowd[blocker].Position = outlet;
            byRider.Crowd[i].Position = byRider.Map.Annex.Feature(1);
            ChairSlide.Launch(ref byRider.Crowd[i], 1, 0, Math.PI);
            byRider.Step();
            Check.Eq(true, byRider.Map.CanStand(byRider.Crowd[i].Position, OfficeLayout.PassengerRadius));
            Check.Eq(true, byRider.Crowd[i].Position.DistanceTo(outlet) >= 2 * OfficeLayout.PassengerRadius,
                "courier outlet must nudge away from blocking coworker");

            // 2. Blocked by a player at (12, 6.18).
            var byPlayer = new Arena(d => d.Number == 8);
            int j = byPlayer.First;
            byPlayer.Team[0].Position = outlet;
            byPlayer.Crowd[j].Position = byPlayer.Map.Annex.Feature(1);
            ChairSlide.Launch(ref byPlayer.Crowd[j], 1, 0, Math.PI);
            byPlayer.Step();
            Check.Eq(true, byPlayer.Map.CanStand(byPlayer.Crowd[j].Position, OfficeLayout.PassengerRadius));
            Check.Eq(true, byPlayer.Crowd[j].Position.DistanceTo(outlet) >= OfficeLayout.PassengerRadius + OfficeLayout.PlayerRadius,
                "courier outlet must nudge away from blocking player");

            // 3. Blocked by the parked cart at (12, 6.18).
            var byCart = new Arena(d => d.Number == 8);
            int k = byCart.First;
            byCart.Cart.Floor = 0;
            byCart.Cart.Riding = false;
            byCart.Cart.Position = outlet;
            byCart.Crowd[k].Position = byCart.Map.Annex.Feature(1);
            ChairSlide.Launch(ref byCart.Crowd[k], 1, 0, Math.PI);
            byCart.Step();
            Check.Eq(true, byCart.Map.CanStand(byCart.Crowd[k].Position, OfficeLayout.PassengerRadius));
            Check.Eq(true, byCart.Crowd[k].Position.DistanceTo(outlet) >= OfficeLayout.PassengerRadius + OfficeLayout.CartRadius,
                "courier outlet must nudge away from blocking cart");

            Console.WriteLine("OK courier outlet nudges cleanly around coworker, player, and cart");
        }
    }
}
