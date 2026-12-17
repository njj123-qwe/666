using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class ToyCase
    {
        public static void Run()
        {
            SlideRequiresFloorEvidence();
            CallAndBoardingReachTheirOwnFloors();
            FinalChordRetainsItsStampFloor();
            ReleasedPassengersMoveButHandsStaySteady();
            AllPadsMoveOnlyFreeLocalBodies();
            BrakesWorkOnAllPads();
            WindWarningAndGustShareThePhysicsClock();
            AStationaryCatchAfterAPassiveRideStartsNoIncident();
            LoadedCartCanBrakeAndRecover();
            FacingPadsAndAWallCannotLoop();
            CooldownAlsoRequiresLeavingThePad();
        }

        private static Round OpenRound(TowerWalk w)
        {
            var origins = new SpawnPoint[w.State.Total];
            for (int i = 0; i < origins.Length; ++i)
            {
                var rider = w.Sim.Passenger(i);
                origins[i] = new SpawnPoint(rider.Position.X, rider.Position.Y, rider.Floor);
            }
            return new Round(w.Shift, 51, origins);
        }

        private static void SlideRequiresFloorEvidence()
        {
            foreach (var missing in new int[][] { null, new int[0] })
            {
                var round = OpenRound(new TowerWalk());
                var grab = new Frame(51, 1) { PlayerFloors = new[] { 0 } };
                grab.Passengers.Add(new PassengerSample("A", 10, 12, 0));
                grab.Inputs.Add(new RoundInput(0, HandAction.Grab, "A"));
                Check.Eq("A", round.Step(grab).Holders[0]);
                var send = new Frame(51, 2) { PlayerFloors = missing };
                send.Passengers.Add(new PassengerSample("A", 10, 12, 0));
                send.Inputs.Add(new RoundInput(0, HandAction.Slide, "A"));
                round.Step(send);
                Check.Eq(null, round.Slid(0), "unconfirmed floor cannot launch");
                Check.Eq("A", round.Current.Holders[0]);
                Check.Eq(IncidentPhase.Idle, round.Current.Incident.Phase);
            }
        }

        private static void CallAndBoardingReachTheirOwnFloors()
        {
            var w = new TowerWalk(2, "M");
            var round = OpenRound(w);
            var riders = new PassengerBody[w.State.Total];
            for (int i = 0; i < riders.Length; ++i) riders[i] = w.Sim.Passenger(i);
            var floors = new[] { 1, 0 };
            var grab = new Frame(51, 1) { PlayerFloors = floors };
            grab.Inputs.Add(new RoundInput(0, HandAction.Grab, "B"));
            grab.Inputs.Add(new RoundInput(1, HandAction.Grab, "A"));
            grab.Passengers.Add(riders[0].Sample());
            grab.Passengers.Add(riders[1].Sample());
            var cart = w.Sim.Cart;
            var tower = new TowerState(w.Sim.Layout, 3, riders, null);
            var previous = new OfficeEffects(round.Step(grab), "K", cart, riders, null, tower);
            var send = new Frame(51, 2) { PlayerFloors = floors };
            send.Inputs.Add(new RoundInput(0, HandAction.Slide, "B"));
            send.Inputs.Add(new RoundInput(1, HandAction.Seat, "A", 0));
            send.Passengers.Add(riders[0].Sample());
            send.Passengers.Add(riders[1].Sample());
            var state = round.Step(send);
            var fx = new OfficeEffects(state, "K", cart, riders, previous, tower.Update(3, state, riders));
            Check.Eq(Cue.Load | Cue.Recall, fx.Pulse.Flags);
            var hints = new PlayHints();
            var settings = new PlaySettings { Muted = true };
            hints.Present(state, new PlayerBody { Floor = 0 }, cart, fx, settings, 1);
            Check.Eq(true, hints.Caption.Contains("坐稳"), "the upstairs call hid local boarding");
            hints.Present(state, new PlayerBody { Floor = 1 }, cart, fx, settings, 0);
            Check.Eq(true, hints.Caption.Contains("开个短会"), "the downstairs cart hid the call");
            hints.Present(state, new PlayerBody { Floor = 2 }, cart, fx, settings);
            Check.Eq("", hints.Caption);
            for (int floor = 0; floor < 3; ++floor)
            {
                var reader = new CueReader(51);
                Cue heard = Cue.None;
                reader.Read(previous, null, floor: floor);
                reader.Read(fx, pulse => heard |= pulse.Flags, floor: floor);
                Check.Eq(floor == 0 ? Cue.Load : floor == 1 ? Cue.Recall : Cue.None, heard);
                reader.Read(fx, pulse => { throw new Exception("replayed same sound"); }, floor: floor);
            }
        }

        private static void ReleasedPassengersMoveButHandsStaySteady()
        {
            var w = new TowerWalk();
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(12, 18.9);
            w.Walk(6, 18.9);
            w.Wait(60);
            var start = w.Sim.Passenger(0).Position;
            w.Wait(30);
            var held = w.Sim.Passenger(0).Position;
            Check.Eq(true, w.Sim.Layout.For(0).Toys[0].Contains(held));
            Route.Near(0, held.DistanceTo(start), "held passenger");
            w.Sim.Tick(new[] { w.Release() });
            w.Wait(10);
            double free = w.Sim.Passenger(0).Position.X - held.X;
            Console.WriteLine("heldBeltDelta={0:F5} freeBeltDelta={1:F3}", held.DistanceTo(start), free);
            Check.Eq(true, free > .15, "the belt should push east after release");
        }

        private static void FinalChordRetainsItsStampFloor()
        {
            var w = new TowerWalk();
            var round = OpenRound(w);
            var riders = new PassengerBody[4];
            for (int i = 0; i < 4; ++i) riders[i] = w.Sim.Passenger(i);
            var tower = new TowerState(w.Sim.Layout, 15, riders, null);
            var previous = new OfficeEffects(round.Current, "K", w.Sim.Cart, riders, null, tower);
            for (int t = 1; t <= 50; ++t)
            {
                var frame = new Frame(51, t) { PlayerFloors = new[] { 1 } };
                for (int i = 0; i < 4; ++i)
                    frame.Passengers.Add(new PassengerSample(riders[i].Id, 12, 1.52, 0, true, i));
                round.Step(frame);
            }
            Check.Eq(RoundEnd.AllHome, round.Current.Reason);
            var fx = new OfficeEffects(round.Current, "K", w.Sim.Cart, riders, previous, tower);
            Check.Eq(4, fx.Pulse.DeliveredCount);
            var local = new CuePulse();
            new CueReader(51).Read(fx, pulse => local = pulse, floor: 1);
            Console.WriteLine("final stamps global={0} local={1} chord={2} chained={3} other={4}",
                fx.Pulse.DeliveredCount, fx.Pulse.ForFloor(1).DeliveredCount, local.DeliveredCount,
                local.ForFloor(1).DeliveredCount, fx.Pulse.ForFloor(1).ForFloor(2).DeliveredCount);
            Check.Eq(1, local.DeliveredCount);
            Check.Eq(1, local.ForFloor(1).DeliveredCount, "the final chord lost its originating floor");
            Check.Eq(Cue.None, local.ForFloor(2).Flags);
            Check.Eq(Cue.None, fx.Pulse.ForFloor(1).ForFloor(2).Flags, "local playback must stay local");
        }

        private static void AllPadsMoveOnlyFreeLocalBodies()
        {
            var w = new TowerWalk();
            var state = w.Wait(124);
            var layout = w.Sim.Layout;
            foreach (int floor in new[] { 0, 2, 3 })
            {
                var map = layout.For(floor);
                var pad = map.Toys[0];
                var people = new[] { new PlayerBody { Position = pad.Center, Floor = floor } };
                var walk = w.Input();
                walk.Forward = 1;
                GroundMotion.Walk(ref people[0], walk, false, map);
                Route.Near(0, people[0].Position.X - pad.Center.X, "walking on " + pad.Kind);
                Route.Near(-.09, people[0].Position.Y - pad.Center.Y);
                foreach (bool onChair in new[] { false, true })
                {
                    var rider = w.Sim.Passenger(floor);
                    rider.Position = pad.Center;
                    if (onChair) ChairSlide.Launch(ref rider, 124, 0, 0);
                    var motion = new PassengerMotion(4, layout);
                    var sample = motion.Move(floor, ref rider, state, w.Sim.Cart, people, new[] { true },
                        new[] { false }, false);
                    Check.Eq(true, pad.Direction.X * rider.Velocity.X > .5, pad.Kind + " free/chair " + onChair);
                    Check.Eq(true, sample.ExternalMotion);
                    Check.Eq(onChair, rider.OnChair);
                    Check.Eq(true, rider.Velocity.Length <= 13.01);
                    var away = w.Sim.Passenger(floor == 3 ? 0 : 1);
                    away.Position = pad.Center;
                    motion.Move(floor == 3 ? 0 : 1, ref away, state, w.Sim.Cart, people, new[] { true },
                        new[] { false }, false);
                    Route.Near(0, away.Position.DistanceTo(pad.Center), "no leaking between floors");
                }
            }
        }

        private static void BrakesWorkOnAllPads()
        {
            foreach (int floor in new[] { 0, 2, 3 })
            foreach (bool driving in new[] { false, true })
            {
                var w = new TowerWalk();
                w.Wait(124);
                var map = w.Sim.Layout.For(floor);
                var pad = map.Toys[0];
                var motor = new CartMotor("K");
                var cart = new CartBody { Floor = floor, Position = pad.Center };
                var people = new[] { new PlayerBody { Floor = floor, Position = cart.Trail } };
                var cmd = w.Input();
                cmd.Forward = driving ? .5 : 0;
                cart = motor.Move(cart, w.State, driving ? 0 : -1, people, cmd, map: map);
                Check.Eq(true, cart.Velocity.X * pad.Direction.X > 1, pad.Kind + " cart driving=" + driving);
                cmd.Forward = 0;
                cmd.Brake = true;
                for (int i = 0; i < 40; ++i)
                {
                    cart = motor.Move(cart, w.Wait(1), driving ? 0 : -1, people, cmd, map: map);
                    Check.Eq(true, cart.Velocity.Length <= 5.201);
                }
                Check.Eq(true, Math.Abs(cart.Speed) < .65 && cart.Velocity.Length < .65);
                Console.WriteLine("{0} driving={1} brakeSpeed={2:F3} travel={3:F3}",
                    pad.Kind, driving, cart.Velocity.Length, cart.Position.DistanceTo(pad.Center));
            }
        }

        private static void WindWarningAndGustShareThePhysicsClock()
        {
            var w = new TowerWalk();
            var map = w.Sim.Layout.For(3);
            var fan = map.Toys[0];
            var idle = new PlayerBody[0];
            var motor = new CartMotor("K");
            var cart = new CartBody { Floor = 3, Position = fan.Center };
            for (int tick = 1; tick <= 360; ++tick)
            {
                var phase = fan.Phase(tick);
                if (tick < 80) Check.Eq(ToyPhase.Idle, phase);
                if (tick >= 80 && tick < 120) Check.Eq(ToyPhase.Warning, phase);
                if (tick == 119) Check.Eq(1, fan.PhaseTicks(tick));
                if (tick >= 120 && tick < 180) Check.Eq(ToyPhase.Active, phase);
                Check.Eq(phase, fan.Phase(tick + 180));
                cart = motor.Move(cart, w.State, -1, idle, default(PlayerIntent), map: map);
                w.Wait(1);
                if (tick < 120) Route.Near(0, cart.Position.DistanceTo(fan.Center));
                if (tick == 120) Check.Eq(true, cart.Velocity.X < -2);
            }
            Check.Eq(120, motor.Toys.HitTick);
            Check.Eq(0d, cart.Velocity.Length);
        }

        private static void AStationaryCatchAfterAPassiveRideStartsNoIncident()
        {
            var w = new TowerWalk();
            var layout = w.Sim.Layout;
            foreach (int i in new[] { 0, 2, 3 })
            {
                var round = OpenRound(w);
                var motion = new PassengerMotion(4, layout);
                var rider = w.Sim.Passenger(i);
                var people = new[] { new PlayerBody { Floor = i } };
                var active = new[] { true };
                var blocked = new[] { false };
                var start = layout.For(i).Toys[0].Center;
                rider.Position = start;
                for (int tick = 1; tick <= 230; ++tick)
                {
                    var frame = new Frame(51, tick) { PlayerFloors = new[] { i } };
                    var sample = motion.Move(i, ref rider, round.Current, w.Sim.Cart, people, active, blocked, false);
                    frame.Passengers.Add(sample);
                    if (sample.Speed > 0) Check.Eq(true, sample.ExternalMotion);
                    if (tick == 230) frame.Inputs.Add(new RoundInput(0, HandAction.Grab, rider.Id));
                    round.Step(frame);
                    Check.Eq(IncidentPhase.Idle, round.Current.Incident.Phase);
                }
                Check.Eq(true, rider.Position.DistanceTo(start) > 1);
                Check.Eq(0d, rider.Velocity.Length);
                Check.Eq(0d, rider.SlideMetres);
                Check.Eq(rider.Id, round.Current.Holders[0]);
                Check.Eq(0, round.Current.Points);
            }
        }

        private static void LoadedCartCanBrakeAndRecover()
        {
            var roster = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));
            foreach (int seed in new[] { 14, 17, 0 })
            {
                var session = new LocalSession(Deck.ForTower(roster, seed));
                session.Open();
                var r = new Route(session);
                var rider = r.Sim.Passenger(0);
                r.Walk(12, 12);
                r.Grab(rider.Position);
                r.SeatFromWest(rider.Id);
                r.Drive();
                r.Roll(-1.6);
                var map = r.Sim.Layout.For(0);
                var pad = map.Toys[0];
                r.Pivot(-pad.Direction.X * Math.PI / 2);
                r.Roll(Math.Abs(pad.Center.X - r.Sim.Cart.Position.X));
                r.Pivot(Math.PI);
                r.Step((280 - r.State.Tick % 180) % 180);
                bool struck = false;
                for (int t = 0; t < 58; ++t)
                {
                    var before = r.Sim.Cart;
                    r.Step(1, .65);
                    var cart = r.Sim.Cart;
                    Check.Eq(true, map.CanPass(before.Position, cart.Position, OfficeLayout.CartRadius));
                    Check.Eq(true, map.CanPass(before.Trail, cart.Trail, OfficeLayout.PlayerRadius));
                    Check.Eq(true, cart.Velocity.Length <= 5.201);
                    if (!r.Sim.Effects.Tower.Feedback.Any(f => f.Tick == r.State.Tick && f.Id == "cart")) continue;
                    Check.Eq(false, r.State.CanUnload, "actual velocity includes sideways travel");
                    Check.Eq(true, cart.Velocity.X * pad.Direction.X > 1);
                    struck = true;
                    break;
                }
                Check.Eq(true, struck, "loaded " + pad.Kind);
                r.Step(40, brake: true);
                Route.Near(0, r.Sim.Cart.Velocity.Length);
                Check.Eq(true, r.State.CanUnload);
                Check.Eq(rider.Id, r.State.Seats[0]);
                r.Step(60, recover: true);
                Check.Eq(150, r.Sim.Cart.RecoveryCooldown);
                var dock = r.Sim.Cart.Position;
                r.Step(235);
                Check.Eq(rider.Id, r.State.Seats[0]);
                Route.Near(0, dock.DistanceTo(r.Sim.Cart.Position), "R must not re-launch the cart");
                Check.Eq(0, r.State.Points);
                Console.WriteLine("loaded {0} brake=0 R dock={1} stable=235", pad.Kind, dock);
            }
        }

        // Adversarial fixture only: point two opposing pads at each other,
        // then put a hard stop inside the first one. No production layout edits.
        private static void FacingPadsAndAWallCannotLoop()
        {
            foreach (bool wall in new[] { false, true })
            {
                var w = new TowerWalk();
                var center = new PlanPoint(7.6, 17.5);
                var pads = new[] { new ToyPad(ToyKind.Sofa, 0, center, new PlanPoint(1, 0)),
                    new ToyPad(ToyKind.Belt, 0, new PlanPoint(10.4, 17.5), new PlanPoint(-1, 0)) };
                var solid = wall ? new FloorBlock(BlockKind.Partition, 9.35, 14, 10, 21, 1)
                                 : new FloorBlock(BlockKind.Partition, 5, 14, 5.6, 21, 1);
                var map = new FloorMap(new TowerFloor(12, 0, 0, ToyKind.Belt, 0),
                    new[] { solid }, new PlanPoint[0], pads, new PlanPoint[0]);
                var motor = new CartMotor("K");
                var cart = new CartBody { Position = center };
                var idle = new PlayerBody[0];
                int hits = 0, stopped = 0;
                for (int tick = 1; tick <= 600; ++tick)
                {
                    var before = cart;
                    cart = motor.Move(cart, w.State, -1, idle, default(PlayerIntent), map: map);
                    w.Wait(1);
                    if (motor.Toys.HitTick == tick) ++hits;
                    if (cart.Velocity.Length > 0) stopped = tick;
                    Check.Eq(true, map.CanPass(before.Position, cart.Position, OfficeLayout.CartRadius));
                    Check.Eq(true, cart.Velocity.Length <= 5.201);
                }
                Check.Eq(wall ? 1 : 2, hits);
                Check.Eq(true, stopped > 0 && stopped < 120);
                Check.Eq(true, pads[0].Contains(cart.Position), "a body trapped on the first pad must rest");
                Console.WriteLine("opposing pads wall={0} hits={1} lastMove={2}/600", wall, hits, stopped);
            }
        }

        private static void CooldownAlsoRequiresLeavingThePad()
        {
            var map = new TowerWalk().Sim.Layout.For(0);
            var gate = new ToyMotion();
            var pad = map.Toys[0].Center;
            gate.Contact(map, pad, 1, true, true);
            Check.Eq(0, gate.HitPad);
            gate.Contact(map, pad, 90, true, true);
            Check.Eq(-1, gate.HitPad, "time alone cannot retrigger");
            gate.Contact(map, new PlanPoint(8, 17.5), 110, true, true);
            gate.Contact(map, pad, 130, true, true);
            Check.Eq(0, gate.HitPad);
            gate.Contact(map, new PlanPoint(8, 17.5), 142, true, true);
            gate.Contact(map, pad, 157, true, true);
            Check.Eq(-1, gate.HitPad, "leaving alone cannot retrigger");
        }
    }
}
