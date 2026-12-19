using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public struct SliceState
    {
        public bool Active;
        public byte BossState;        // 0 = Patrol, 1 = Investigate, 2 = Alert
        public int BossStateAt;       // Tick of last state transition
        public int BossStunAt;        // Tick when Boss was stunned by thrown coworker / cart
        public PlanPoint BossTarget;  // Current investigate / chase interest point
        public int MeetingIndex;      // Passenger index locked in Boss's "Meeting Escort" (-1 if none)
        public int MeetingUntil;      // Tick when Meeting Lock expires
        public int MeetingAt;         // Tick when Meeting Lock started
        public PlanPoint MeetingPos;  // Live position of Meeting-locked coworker for diegetic tether
        public PlanPoint DecoyPos;    // Landed distraction paper position
        public int DecoyAt;           // Tick when distraction paper was thrown
        public int DecoyUntil;        // Tick when distraction paper expires
        public byte DoorState;        // 0 = Open, 1 = ClosingWarning, 2 = Closed
        public double DoorOpen;       // 0.0 (closed) .. 1.0 (open)
        public int DoorRemainTicks;   // Ticks left in current door phase
        public int DoorChangedAt;     // Tick when DoorState last changed
        public bool DoorCalling;      // True while player holds E at panel during Closed phase
    }

    // Pure deterministic 50 Hz rules for the single-floor Vertical Slice ("Extraction Slice"):
    // - 6 living coworkers with distinct autonomous behaviors
    // - Physical side-carry, energetic throw (stuns Boss!), and empty-handed paper distraction
    // - Patrolling vision-cone Boss ("Pull into Meeting" catch, zero bullet-sponge HP fight)
    // - Auto-cycling Green Exit Elevator doors with interactive Call Button
    internal sealed class SliceRules
    {
        internal const byte BossPatrol = 0;
        internal const byte BossInvestigate = 1;
        internal const byte BossAlert = 2;

        internal const byte DoorOpenState = 0;
        internal const byte DoorWarnState = 1;
        internal const byte DoorClosedState = 2;

        internal const double VisionRange = 9.5;
        internal const double VisionHalfAngle = 0.5934; // ~34 degrees
        internal const double DecoyHearRange = 14.5;
        internal const double CatchRange = 1.55;
        internal const double ThrowBossHitRange = 1.22;

        internal const int DoorOpenTicks = 900;    // 18s
        internal const int DoorWarnTicks = 200;    // 4s
        internal const int DoorClosedTicks = 400;  // 8s
        internal const int BossStunTicks = 150;    // 3s
        internal const int MeetingLockTicks = 200; // 4s
        internal const int DecoyLifeTicks = 220;   // 4.4s
        internal const int SleeperSlipTicks = 225; // 4.5s continuous carry

        // Verified straight-line collision-free patrol loop on 16F Conference (Layout 0).
        private static readonly PlanPoint[] PatrolPoints = {
            new PlanPoint(12.0, 7.8),
            new PlanPoint(21.5, 7.8),
            new PlanPoint(22.6, 16.5),
            new PlanPoint(12.0, 16.8),
            new PlanPoint(1.6, 16.5),
            new PlanPoint(1.6, 7.8)
        };

        private static readonly Trait[] CastTraits = {
            Trait.Workaholic, Trait.Lost, Trait.Sleeper, Trait.Shy, Trait.Racer, Trait.Clinger
        };

        private readonly TowerLayout layout;
        private readonly PlayerBody[] people;
        private readonly PassengerBody[] riders;
        private readonly Pursuit bossPath = new Pursuit();
        private readonly Pursuit[] coworkerPaths;
        private readonly int[] carryTicks;
        private readonly int[] freeTicks;
        private readonly int[] lastThrowBash;

        private int now;
        private int patrolIndex = 1;
        private int pauseUntil;
        private double pauseBaseYaw;
        private int alertLostTicks;
        private int lastCartHitTick = -999;

        private SliceState state;
        internal SliceState Snapshot { get { return state; } }
        internal bool ExitClosed { get { return state.DoorState == DoorClosedState; } }

        internal SliceRules(TowerLayout layout, PlayerBody[] people, PassengerBody[] riders)
        {
            this.layout = layout;
            this.people = people;
            this.riders = riders;
            coworkerPaths = new Pursuit[riders.Length];
            carryTicks = new int[riders.Length];
            freeTicks = new int[riders.Length];
            lastThrowBash = new int[riders.Length];
            for (int i = 0; i < riders.Length; ++i)
            {
                coworkerPaths[i] = new Pursuit();
                riders[i].Trait = i < CastTraits.Length ? CastTraits[i] : Trait.Workaholic;
                riders[i].Yaw = i == 0 ? 0.35 : (i * 1.1) % (Math.PI * 2) - Math.PI;
            }
            state = new SliceState
            {
                Active = true,
                BossState = BossPatrol,
                BossTarget = PatrolPoints[1],
                MeetingIndex = -1,
                DoorState = DoorOpenState,
                DoorOpen = 1.0,
                DoorRemainTicks = DoorOpenTicks
            };
        }

        internal static Manager CreateBoss()
        {
            return new Manager
            {
                Position = PatrolPoints[0],
                Aim = PatrolPoints[1],
                Yaw = Math.PI * 0.5, // Facing East down the lobby corridor on tick 0
                Health = 999,
                Maximum = 999,
                Wakes = 1,
                Ready = 1
            };
        }

        internal bool IsMeetingLocked(string id)
        {
            if (state.MeetingIndex < 0 || state.MeetingIndex >= riders.Length || now >= state.MeetingUntil)
                return false;
            return riders[state.MeetingIndex].Id == id;
        }

        internal bool IsConcealed(Snapshot snap, int slot)
        {
            string held;
            if (!snap.Holders.TryGetValue(slot, out held)) return false;
            for (int i = 0; i < riders.Length; ++i)
                if (riders[i].Id == held && riders[i].Trait == Trait.Shy && riders[i].Showing(now))
                    return true;
            return false;
        }

        internal bool CanSee(FloorMap map, Manager boss, PlanPoint target)
        {
            var delta = target - boss.Position;
            double dist = delta.Length;
            if (dist > VisionRange) return false;
            if (dist > 0.25)
            {
                double bearing = Math.Atan2(delta.X, -delta.Y);
                if (Math.Abs(GroundMotion.Wrap(bearing - boss.Yaw)) > VisionHalfAngle) return false;
            }
            return map.Visible(boss.Position, target);
        }

        internal void Step(Snapshot snap, PlayerIntent[] commands, bool[] blocked, CartBody cart,
            ref DepartmentState room, ref StaffKit kit, Action<int, PlanPoint, double> spawnPaperShot)
        {
            now = snap.Tick + 1;
            var map = layout.For(0);

            // 1. Auto-cycling Green Elevator Doors (+ interactive E Call Button when Closed)
            StepDoors(commands);

            // 2. Enforce physical closed-door barrier on players & cart approach
            EnforceDoorBarrierOnPlayers();

            // 3. Empty-handed Distraction Paper throw (RMB while empty-handed & not driving)
            StepPaperDecoy(snap, commands, map, ref kit, spawnPaperShot);

            // 4. Thrown coworker / fast cart impact -> STUNS Boss!
            StepBossHits(snap, map, cart, ref room.Boss, ref kit);

            // 5. Patrolling Vision-Cone Boss + "Pull into Meeting" catch
            StepBoss(snap, map, blocked, ref room.Boss);

            // 6. Living Coworker timers (Sleeper slip, Shy cardboard box, free-walk timers)
            StepCoworkerTimers(snap, map, blocked, room.Boss);
            if (state.MeetingIndex >= 0 && state.MeetingIndex < riders.Length && now < state.MeetingUntil)
                state.MeetingPos = riders[state.MeetingIndex].Position;
        }

        private void StepDoors(PlayerIntent[] commands)
        {
            bool calling = false;
            if (state.DoorState == DoorClosedState && commands != null && commands.Length > 0 &&
                commands[0].UseHeld && people[0].Position.DistanceTo(OfficeSimulation.Panel) <= 2.6)
            {
                calling = true;
            }
            state.DoorCalling = calling;
            int step = calling ? 3 : 1;
            state.DoorRemainTicks = Math.Max(0, state.DoorRemainTicks - step);

            if (state.DoorState == DoorOpenState)
            {
                state.DoorOpen = 1.0;
                if (state.DoorRemainTicks <= 0)
                {
                    state.DoorState = DoorWarnState;
                    state.DoorRemainTicks = DoorWarnTicks;
                    state.DoorChangedAt = now;
                }
            }
            else if (state.DoorState == DoorWarnState)
            {
                double frac = state.DoorRemainTicks / (double)DoorWarnTicks;
                // Eases from 1.0 down to 0.22 during closing warning for dramatic last-second throws!
                state.DoorOpen = 0.22 + 0.78 * frac;
                if (state.DoorRemainTicks <= 0)
                {
                    state.DoorState = DoorClosedState;
                    state.DoorRemainTicks = DoorClosedTicks;
                    state.DoorOpen = 0.0;
                    state.DoorChangedAt = now;
                    state.DoorCalling = false;
                }
            }
            else
            {
                state.DoorOpen = 0.0;
                if (state.DoorRemainTicks <= 0)
                {
                    state.DoorState = DoorOpenState;
                    state.DoorRemainTicks = DoorOpenTicks;
                    state.DoorOpen = 1.0;
                    state.DoorChangedAt = now;
                    state.DoorCalling = false;
                }
            }
        }

        private void EnforceDoorBarrierOnPlayers()
        {
            if (state.DoorState != DoorClosedState) return;
            for (int i = 0; i < people.Length; ++i)
            {
                var p = people[i].Position;
                // Keep players outside the sealed green doorway (X: 10.65..13.35, doorway line Y = 3.05)
                if (p.X >= 10.60 && p.X <= 13.40 && p.Y > 2.85 && p.Y < 3.42)
                {
                    people[i].Position = new PlanPoint(p.X, 3.42);
                    if (people[i].Velocity.Y < 0)
                        people[i].Velocity = new PlanPoint(people[i].Velocity.X, 0);
                }
            }
        }

        internal void EnforceDoorBarrierOnRider(ref PassengerBody rider)
        {
            if (state.DoorState != DoorClosedState || !rider.Active) return;
            var p = rider.Position;
            if (p.X >= 10.60 && p.X <= 13.40 && p.Y > 2.85 && p.Y < 3.45)
            {
                rider.Position = new PlanPoint(p.X, 3.45);
                if (rider.Velocity.Y < 0)
                {
                    // Comedic bounce off the closed steel elevator doors!
                    rider.Velocity = new PlanPoint(rider.Velocity.X * 0.65, Math.Abs(rider.Velocity.Y) * 0.45);
                    rider.TossTicks = Math.Min(rider.TossTicks, 4);
                }
            }
        }

        private void StepPaperDecoy(Snapshot snap, PlayerIntent[] commands, FloorMap map,
            ref StaffKit kit, Action<int, PlanPoint, double> spawnPaperShot)
        {
            if (commands == null || commands.Length == 0) return;
            var cmd = commands[0];
            if (!cmd.SlidePressed || snap.Holders.ContainsKey(0) || cmd.GrabPressed || now < kit.ReadyAt)
                return;

            var from = people[0].Position;
            double yaw = people[0].Yaw;
            var dir = PlanPoint.Forward(yaw);
            double maxDist = 6.8;
            double dist = maxDist;
            if (!map.Visible(from, from + dir * maxDist))
            {
                double lo = 0.6, hi = maxDist;
                for (int b = 0; b < 9; ++b)
                {
                    double mid = (lo + hi) * 0.5;
                    if (map.Visible(from, from + dir * mid)) lo = mid; else hi = mid;
                }
                dist = Math.Max(0.6, lo - 0.45);
            }
            var land = from + dir * dist;
            if (!map.CanStand(land, OfficeLayout.PassengerRadius))
            {
                for (double s = 0.85; s >= 0.25; s -= 0.15)
                {
                    var probe = from + dir * (dist * s);
                    if (map.CanStand(probe, OfficeLayout.PassengerRadius)) { land = probe; break; }
                }
            }

            state.DecoyPos = land;
            state.DecoyAt = now;
            state.DecoyUntil = now + DecoyLifeTicks;
            kit.FiredAt = now;
            kit.ReadyAt = now + 35;
            if (spawnPaperShot != null) spawnPaperShot(0, from + dir * 0.35, yaw);
        }

        private void StepBossHits(Snapshot snap, FloorMap map, CartBody cart, ref Manager boss, ref StaffKit kit)
        {
            if (!boss.Alive) return;

            // Thrown coworker hitting Boss -> 3-second comedic KO stun!
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active || !r.OnChair || r.Velocity.Length < 2.2) continue;
                if (lastThrowBash[i] == r.SlideTick) continue;
                if (r.Position.DistanceTo(boss.Position) > ThrowBossHitRange) continue;
                if (!map.Visible(r.Position, boss.Position)) continue;

                lastThrowBash[i] = r.SlideTick;
                StunBoss(map, r.Position, ref boss, ref kit);
                // Deflect thrown coworker slightly so they don't clip through the stunned Boss
                riders[i].Velocity = riders[i].Velocity * -0.28;
                riders[i].TossTicks = 0;
                return;
            }

            // High-speed Cart ramming Boss -> also stuns Boss briefly!
            if (cart.Speed > 3.2 && now - lastCartHitTick > 100 &&
                cart.Position.DistanceTo(boss.Position) < 1.35 && map.Visible(cart.Position, boss.Position))
            {
                lastCartHitTick = now;
                StunBoss(map, cart.Position, ref boss, ref kit);
            }
        }

        private void StunBoss(FloorMap map, PlanPoint from, ref Manager boss, ref StaffKit kit)
        {
            boss.Stunned = now + BossStunTicks;
            boss.HitAt = now;
            boss.Walking = false;
            boss.Attack = Strike.Waiting;
            kit.HitAt = now;

            var push = boss.Position - from;
            double len = push.Length;
            if (len > 1e-4)
            {
                boss.Position = GroundMotion.Slide(boss.Position, push * (0.65 / len),
                    OfficeLayout.PassengerRadius, map);
            }
            state.BossStunAt = now;
            state.BossState = BossPatrol;
            state.BossStateAt = now;
            alertLostTicks = 0;
            // Stunning Boss immediately breaks any active Meeting Lock!
            if (state.MeetingIndex >= 0)
            {
                state.MeetingIndex = -1;
                state.MeetingUntil = 0;
            }
        }

        private void StepBoss(Snapshot snap, FloorMap map, bool[] blocked, ref Manager boss)
        {
            boss.Walking = false;
            boss.Attack = Strike.Waiting;
            if (state.MeetingIndex >= 0 && (now >= state.MeetingUntil ||
                state.MeetingIndex >= riders.Length || !riders[state.MeetingIndex].Active))
            {
                state.MeetingIndex = -1;
                state.MeetingUntil = 0;
            }
            if (!boss.Alive || boss.Stunned > now) return;

            var playerPos = people[0].Position;
            string held;
            bool carryingCoworker = snap.Holders.TryGetValue(0, out held) && held != Reach.Handle;
            bool playerSheltered = map.Delivery.Contains(playerPos) || IsConcealed(snap, 0);
            bool seesPlayer = !playerSheltered && CanSee(map, boss, playerPos);
            bool decoyFresh = state.DecoyUntil > now && state.DecoyAt > 0 &&
                boss.Position.DistanceTo(state.DecoyPos) <= DecoyHearRange;

            // Meeting Escort: right after catching a carrier, Boss marches with the coworker toward desk for 1.6s
            if (state.MeetingIndex >= 0 && now < state.MeetingAt + 80)
            {
                var escortGoal = layout.Home(state.MeetingIndex);
                MoveBossToward(map, ref boss, escortGoal, 2.85);
                return;
            }

            // State Transitions
            if (carryingCoworker && seesPlayer && now >= boss.Ready)
            {
                if (state.BossState != BossAlert)
                {
                    state.BossState = BossAlert;
                    state.BossStateAt = now;
                    // Brief 0.28s reaction beat so player sees/hears '!' before instant catch!
                    boss.Ready = now + 14;
                }
                state.BossTarget = playerPos;
                alertLostTicks = 0;
            }
            else if (state.BossState == BossAlert)
            {
                if (carryingCoworker && !playerSheltered && boss.Position.DistanceTo(playerPos) <= 4.2 &&
                    map.Visible(boss.Position, playerPos))
                {
                    // Close-range peripheral awareness while already Alert
                    state.BossTarget = playerPos;
                    alertLostTicks = 0;
                }
                else
                {
                    ++alertLostTicks;
                    if (!carryingCoworker && alertLostTicks > 35 || alertLostTicks > 135)
                    {
                        state.BossState = BossInvestigate;
                        state.BossStateAt = now;
                        pauseUntil = now + 95;
                        pauseBaseYaw = boss.Yaw;
                    }
                }
            }
            else
            {
                // Not currently Alert: listen for Distraction Paper or close empty-handed intrusion
                if (decoyFresh && state.DecoyAt > state.BossStateAt)
                {
                    state.BossState = BossInvestigate;
                    state.BossStateAt = now;
                    state.BossTarget = state.DecoyPos;
                    pauseUntil = 0;
                }
                else if (seesPlayer && boss.Position.DistanceTo(playerPos) < 4.8 && state.BossState == BossPatrol)
                {
                    // Suspicious glance if empty-handed player walks right into Boss's face
                    state.BossState = BossInvestigate;
                    state.BossStateAt = now;
                    state.BossTarget = playerPos;
                    pauseUntil = 0;
                }
            }

            // Execute active Boss state
            if (state.BossState == BossAlert)
            {
                MoveBossToward(map, ref boss, state.BossTarget, 3.75);
                // Catch check: if close to carrier with LOS -> force drop + Meeting Lock!
                if (carryingCoworker && !playerSheltered && now >= boss.Ready &&
                    boss.Position.DistanceTo(playerPos) <= CatchRange && map.Visible(boss.Position, playerPos))
                {
                    int idx = -1;
                    for (int i = 0; i < riders.Length; ++i)
                        if (riders[i].Id == held) { idx = i; break; }
                    if (idx >= 0)
                    {
                        blocked[0] = true;
                        state.MeetingIndex = idx;
                        state.MeetingAt = now;
                        state.MeetingUntil = now + MeetingLockTicks;
                        state.BossState = BossPatrol;
                        state.BossStateAt = now;
                        boss.Ready = now + 110; // 2.2s breather after catch
                        // Gentle comedic pushback on player
                        var away = playerPos - boss.Position;
                        double d = away.Length;
                        if (d > 1e-4)
                            people[0].Position = GroundMotion.Slide(playerPos, away * (0.75 / d),
                                OfficeLayout.PlayerRadius, map);
                    }
                }
                return;
            }

            if (state.BossState == BossInvestigate)
            {
                if (boss.Position.DistanceTo(state.BossTarget) > 0.85)
                {
                    MoveBossToward(map, ref boss, state.BossTarget, 2.75);
                    pauseUntil = now + 110;
                    pauseBaseYaw = boss.Yaw;
                }
                else
                {
                    // Look around suspiciously at the paper decoy / last seen spot
                    double elapsed = (110 - Math.Max(0, pauseUntil - now)) * 0.065;
                    boss.Yaw = GroundMotion.Wrap(pauseBaseYaw + Math.Sin(elapsed) * 0.95);
                    if (now >= pauseUntil)
                    {
                        state.BossState = BossPatrol;
                        state.BossStateAt = now;
                    }
                }
                return;
            }

            // Patrol Loop
            var wp = PatrolPoints[patrolIndex];
            if (boss.Position.DistanceTo(wp) <= 0.55)
            {
                if (pauseUntil <= now)
                {
                    pauseUntil = now + 45;
                    pauseBaseYaw = boss.Yaw;
                }
                else
                {
                    double t = (45 - (pauseUntil - now)) * 0.11;
                    boss.Yaw = GroundMotion.Wrap(pauseBaseYaw + Math.Sin(t) * 0.72);
                    if (pauseUntil - now <= 1)
                    {
                        patrolIndex = (patrolIndex + 1) % PatrolPoints.Length;
                        state.BossTarget = PatrolPoints[patrolIndex];
                        pauseUntil = 0;
                    }
                }
            }
            else
            {
                pauseUntil = 0;
                MoveBossToward(map, ref boss, wp, 2.30);
            }
        }

        private void MoveBossToward(FloorMap map, ref Manager boss, PlanPoint goal, double speed)
        {
            var before = boss.Position;
            var next = bossPath.Move(map, before, goal, speed, now);
            var moved = next - before;
            boss.Position = next;
            boss.Aim = goal;
            if (moved.Length > 1e-5)
            {
                boss.Walking = true;
                double targetYaw = Math.Atan2(moved.X, -moved.Y);
                boss.Yaw = GroundMotion.Wrap(boss.Yaw + GroundMotion.Wrap(targetYaw - boss.Yaw) * 0.22);
            }
        }

        private void StepCoworkerTimers(Snapshot snap, FloorMap map, bool[] blocked, Manager boss)
        {
            for (int i = 0; i < riders.Length; ++i)
            {
                var r = riders[i];
                if (!r.Active) { carryTicks[i] = freeTicks[i] = 0; continue; }

                int owner = Reach.Owner(snap, r.Id);
                bool seated = snap.Seats.Contains(r.Id);

                // Shy (D): automatically ducks into cardboard box whenever Boss is nearby!
                if (r.Trait == Trait.Shy && boss.Alive && boss.Stunned <= now &&
                    r.Position.DistanceTo(boss.Position) < 9.0)
                {
                    if (r.TraitAt == 0 || now - r.TraitAt > 60)
                        riders[i].TraitAt = now;
                }

                if (owner >= 0)
                {
                    freeTicks[i] = 0;
                    ++carryTicks[i];
                    // Sleeper (C): drowsy bubbles & slips out if carried > 4.5s continuously!
                    if (r.Trait == Trait.Sleeper)
                    {
                        if (r.TraitAt == 0 || now - r.TraitAt > 85)
                            riders[i].TraitAt = now;
                        if (carryTicks[i] >= SleeperSlipTicks)
                        {
                            blocked[owner] = true;
                            carryTicks[i] = 0;
                            riders[i].TraitAt = now;
                            // Gentle limp roll forward when slipping out of grip
                            riders[i].Velocity = PlanPoint.Forward(people[owner].Yaw) * 3.8;
                        }
                    }
                    // Workaholic (A): visual sweat/struggle cue periodically while carried
                    else if (r.Trait == Trait.Workaholic && (r.TraitAt == 0 || now - r.TraitAt > 110))
                    {
                        riders[i].TraitAt = now;
                    }
                }
                else
                {
                    carryTicks[i] = 0;
                    if (!seated && !r.OnChair && !map.Delivery.Contains(r.Position))
                        ++freeTicks[i];
                    else
                        freeTicks[i] = 0;
                }
            }
        }

        // Autonomous coworker movement executed inside PassengerMotion.Move (returns true if handled).
        internal bool GuideCoworker(int i, ref PassengerBody rider, Snapshot snap)
        {
            var map = layout.For(0);
            if (!rider.Active) return false;
            if (Reach.Owner(snap, rider.Id) >= 0 || snap.Seats.Contains(rider.Id) || rider.OnChair)
                return false;

            // 1. Meeting Escort Lock: Boss marches coworker straight back toward their desk!
            if (state.MeetingIndex == i && now < state.MeetingUntil)
            {
                var home = layout.Home(i);
                var before = rider.Position;
                if (before.DistanceTo(home) > 0.45)
                {
                    rider.Position = coworkerPaths[i].Move(map, before, home, 3.10, now);
                    rider.Velocity = (rider.Position - before) * Round.TicksPerSecond;
                    if (rider.Velocity.Length > 0.05)
                        rider.Yaw = Math.Atan2(rider.Velocity.X, -rider.Velocity.Y);
                }
                else
                {
                    rider.Velocity = new PlanPoint();
                }
                return true;
            }

            // Never pull someone out of the Green Exit once they landed safely inside it!
            if (map.Delivery.Contains(rider.Position)) return false;

            // Brief grace pause right after dropping/landing before autonomous AI resumes
            if (freeTicks[i] < 45) return false;

            PlanPoint goal;
            double speed;
            switch (rider.Trait)
            {
                case Trait.Workaholic:
                    goal = layout.Home(i);
                    if (rider.Position.DistanceTo(goal) <= 0.65) return false;
                    speed = 2.35;
                    break;
                case Trait.Lost:
                    goal = map.BlueArrival;
                    if (rider.Position.DistanceTo(goal) <= 0.85) return false;
                    speed = 2.15;
                    break;
                case Trait.Clinger:
                    if (state.BossState == BossAlert) return false;
                    var p = people[0].Position;
                    double d = rider.Position.DistanceTo(p);
                    if (d > 6.8 || d <= 1.55 || !map.Visible(rider.Position, p)) return false;
                    goal = p;
                    speed = 2.65;
                    break;
                default:
                    return false;
            }

            var start = rider.Position;
            var moved = coworkerPaths[i].Move(map, start, goal, speed, now);
            rider.Position = moved;
            rider.Velocity = (moved - start) * Round.TicksPerSecond;
            if (rider.Velocity.Length > 0.05)
                rider.Yaw = Math.Atan2(rider.Velocity.X, -rider.Velocity.Y);
            return true;
        }
    }
}
