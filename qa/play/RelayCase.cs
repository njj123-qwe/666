using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class RelayCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));
        private static int SeedFor(Func<Shift, bool> match)
        {
            for (int seed = 0; seed < 2000; ++seed)
                if (match(Deck.ForTower(Shifts, seed).Draw(1))) return seed;
            throw new InvalidOperationException("No matching tower seed");
        }
        private static readonly int SeedBeltSofa = SeedFor(s =>
            s.Tower.Floors[0].Number == 3 && s.Tower.Floors[0].MainKind == ToyKind.Belt &&
            s.Tower.Floors[0].SecondKind == ToyKind.Sofa && s.Hazard != "M");
        private static readonly int SeedFan = SeedFor(s =>
            s.Tower.Floors[0].SecondKind == ToyKind.Fan && s.Tower.Floors[0].MainKind == ToyKind.Sofa &&
            s.Hazard != "M");
        private static readonly int SeedSofaBelt = SeedFor(s =>
            s.Tower.Floors[0].MainKind == ToyKind.Sofa && s.Tower.Floors[0].SecondKind == ToyKind.Belt &&
            s.Hazard != "M");
        private static readonly int SeedFanMain = SeedFor(s =>
            s.Tower.Floors[0].MainKind == ToyKind.Fan && s.Hazard != "M");
        private static readonly int SeedRecallFan = SeedFor(s =>
            s.Tower.Floors[0].SecondKind == ToyKind.Sofa && s.Hazard == "M");

        public static void Run()
        {
            OneThrowCanChangeDirectionInTheHall();
            NorthboundThrowCanReachGreen();
            FacingAwayCanBankOffTheSofa();
            AllNinetySixLayoutsSupportAContinuousRelay();
            BufferedInputsAndFreshTicksAgree();
            MissedTimingAndBadAnglesAreRealMisses();
            OnlyAnotherPlayerCanEarnACatch();
            InterruptedTripsCannotClaimTheLaterStamp();
            SummaryKeepsAnEarnedStoryAndRematchClearsIt();
            ClosingTheRoomDiscardsUnplayedCues();
        }

        private static LocalSession LineUp(int seed, bool across, int players = 1)
        {
            var session = new LocalSession(Deck.ForTower(Shifts, seed));
            session.Open(players);
            return LineUp(session, across);
        }

        private static LocalSession LineUp(LocalSession session, bool across)
        {
            var r = new Route(session);
            var main = r.Sim.Layout.For(0).Toys[0];
            r.Walk(12, 12);
            Check.Eq(r.Sim.Passenger(0).Id, r.Grab(new PlanPoint(10, 12)).Holders[0]);
            r.Face(0);
            r.Walk(12, across ? 17.5 : 19.1);
            if (across)
            {
                r.Face(main.Direction.X * Math.PI / 2);
                r.Walk(main.Center.X - main.Direction.X * 1.72, 17.5);
            }
            r.Step(50);
            Check.Eq(r.Sim.Passenger(0).Id, r.State.Holders[0]);
            Check.Eq(true, r.Sim.Layout.For(0).Toys[across ? 0 : 1].Contains(r.Sim.Passenger(0).Position));
            return session;
        }

        private static void Throw(LocalSession session, int phase, double degrees = 0)
        {
            var r = new Route(session);
            r.Step((phase + 180 - r.State.Tick % 180) % 180);
            var input = r.Intent();
            input.YawDelta = degrees * Math.PI / 180;
            input.SlidePressed = true;
            session.Tick(new[] { input });
            Check.Eq(true, r.Sim.Passenger(0).Rolling);
        }

        private static void OneThrowCanChangeDirectionInTheHall()
        {
            var session = LineUp(SeedBeltSofa, true);
            Throw(session, 125);
            var r = new Route(session);
            var launch = r.Sim.Effects;
            bool turned = false;
            for (int i = 0; i < 80; ++i)
            {
                r.Step();
                if (i == 32) CheckDelayedViewer(launch, r);
                var rider = r.Sim.Passenger(0);
                if (r.Sim.Layout.For(0).Toys[1].Contains(rider.Position) && rider.Velocity.Y < -1)
                    turned = true;
            }
            Check.Eq(true, turned, "03F belt to sofa must turn a single chair north");
            Check.Eq(0, r.State.Points);
            Check.Eq(true, r.State.Highlights.Any(h => h.Contains("接力")), "recognize a continuous relay");
            r.Step(145);
            Check.Eq(100, r.State.Points, "the banked two-toy route pays for just one delivery");
            Check.Eq(true, r.State.Story.Contains("沙发"));
            Console.WriteLine("03F banked relay stop={0} oneStampPoints={1}", r.Sim.Passenger(0).Position, r.State.Points);
        }

        private static void CheckDelayedViewer(OfficeEffects launch, Route r)
        {
            var frame = r.Sim.Effects;
            var reader = new ToyReader(r.State.RoundId);
            var events = new List<ToyFeedback>();
            reader.Read(frame, 0, events.Add);
            reader.Read(launch, 0, events.Add);
            reader.Read(frame, 0, events.Add);
            Check.Eq(4, events.Count, "gaps, duplicates and late frames");
            Check.Eq(ToyCue.Launch, events[0].Kind);
            Check.Eq(ToyCue.Belt, events[1].Kind);
            Check.Eq(ToyCue.Sofa, events[2].Kind);
            Check.Eq(ToyCue.Relay, events[3].Kind);
            Check.Eq(0, events[1].Pad);
            Check.Eq(1, events[2].Pad);
            Check.Eq(true, events[1].Tick < events[2].Tick);
            Check.Eq(events[2].Tick, events[3].Tick);
            foreach (var e in events)
            {
                Check.Eq(0, e.Sender);
                Check.Eq(-1, e.Catcher);
                Check.Eq(launch.Tick, e.SlideTick);
                Check.Eq(r.Sim.Passenger(0).Id, e.Id);
                Check.Eq(0, e.Floor);
            }
            new ToyReader(r.State.RoundId).Read(frame, 1, e => { throw new Exception("upstairs sound"); });
            Check.Eq(1, launch.Tower.Feedback.Count, "old frame was changed");
            var list = (IList<ToyFeedback>)frame.Tower.Feedback;
            try { list[0] = default(ToyFeedback); throw new Exception("mutable feedback"); }
            catch (NotSupportedException) { }
            Check.Eq(false, ((ICollection)list).SyncRoot is ToyFeedback[], "exposed backing array");
            var hints = new PlayHints();
            var settings = new PlaySettings { Muted = true };
            hints.Present(r.State, r.Player, r.Sim.Cart, frame, settings);
            Check.Eq(true, hints.Caption.Contains("接力"));
            hints.Present(r.State, new PlayerBody { Floor = 1 }, r.Sim.Cart, frame, settings);
            Check.Eq("", hints.Caption);
            settings.Subtitles = false;
            hints.Present(r.State, r.Player, r.Sim.Cart, frame, settings);
            Check.Eq("", hints.Caption);
            Console.WriteLine("03F slide={0} belt={1} sofa={2} relay={3} distinctToysOnOneSlide=2 chainBonus={4}",
                launch.Tick, events[1].Tick, events[2].Tick, events[3].Tick, r.State.Points);
        }

        private static void NorthboundThrowCanReachGreen()
        {
            foreach (int seed in new[] { SeedBeltSofa, SeedFan })
            {
                var session = LineUp(seed, false);
                Throw(session, 125);
                var r = new Route(session);
                var launch = r.State.Tick;
                int first = 0, stamps = 0;
                for (int i = 0; i < 220; ++i)
                {
                    r.Step();
                    var rider = r.Sim.Passenger(0);
                    if (first == 0 && r.State.Progress[rider.Id] > 0) first = r.State.Tick;
                    if (!r.State.Stamped.Contains(rider.Id)) continue;
                    ++stamps;
                    Check.Eq(50, r.State.Tick - first + 1);
                    var e = r.Sim.Effects.Tower.Feedback.Single(f => f.Tick == r.State.Tick);
                    Check.Eq(seed == SeedBeltSofa ? ToyCue.BounceStamp : ToyCue.WindStamp, e.Kind);
                    Check.Eq(launch, e.SlideTick);
                    Check.Eq(rider.Id, e.Id);
                    Check.Eq(1, e.Pad);
                    Console.WriteLine("seed={0} slide={1} firstSlow={2} stamp={3} cue={4}",
                        seed, launch, first, e.Tick, e.Kind);
                }
                Console.WriteLine("seed={0} north stop={1} points={2}", seed, r.Sim.Passenger(0).Position, r.State.Points);
                Check.Eq(1, stamps);
                Check.Eq(100, r.State.Points, "the pad must bridge the gap to green");
                string earned = seed == SeedBeltSofa ? "沙发" : "顺风";
                Check.Eq(true, r.State.Highlights.Any(h => h.Contains(earned)), "show an assisted stamp");
            }
        }

        private static LocalSession FirstFloor(TowerFloor first)
        {
            var floors = new List<TowerFloor> { first };
            foreach (int number in new[] { 3, 8, 12, 16 })
                if (number != first.Number && floors.Count < 4)
                    floors.Add(new TowerFloor(number, 0, 0, ToyKind.Fan, 0));
            var places = new[] { new TowerPlace(0, 0), new TowerPlace(1, 1),
                new TowerPlace(2, 1), new TowerPlace(3, 1) };
            var session = new LocalSession(Deck.ForTower(Shifts, 14));
            session.Begin(TowerTicket.Create(Roster.TowerRevision, 1, "K", "W", "ABCD",
                new TowerPlan(floors.ToArray(), places)), 98);
            return LineUp(session, true);
        }

        private static void FacingAwayCanBankOffTheSofa()
        {
            var session = LineUp(SeedBeltSofa, false);
            var r = new Route(session);
            r.Face(Math.PI);
            r.Walk(12, 16.3);
            r.Step(45);
            Throw(session, r.State.Tick % 180);
            Check.Eq(true, r.Sim.Passenger(0).Velocity.Y > 9, "throw away from green");
            r.Step();
            Check.Eq(true, r.Sim.Passenger(0).Velocity.Y < -11, "spring reverses the shot");
            r.Step(215);
            Check.Eq(100, r.State.Points);
            Check.Eq(true, r.State.Story.Contains("沙发"));
            Console.WriteLine("03F facing south -> north bounce stop={0} points={1}",
                r.Sim.Passenger(0).Position, r.State.Points);
        }

        private static void AllNinetySixLayoutsSupportAContinuousRelay()
        {
            int count = 0;
            foreach (int number in TowerFloor.Numbers)
            for (int layout = 0; layout <= 1; ++layout)
            for (int primary = 0; primary <= 1; ++primary)
            for (int variant = 0; variant <= 1; ++variant)
            foreach (ToyKind second in Enum.GetValues(typeof(ToyKind)))
            {
                if (second == TowerFloor.MainFor(number)) continue;
                var session = FirstFloor(new TowerFloor(number, layout, primary, second, variant));
                var r = new Route(session);
                var map = r.Sim.Layout.For(0);
                Check.Eq(0, r.Sim.Effects.Tower.Feedback.Count, "holding through the hall");
                Throw(session, 125);
                int hits = 0, relays = 0, launch = r.State.Tick;
                for (int i = 0; i < 46; ++i)
                {
                    var before = r.Sim.Passenger(0);
                    r.Step();
                    var after = r.Sim.Passenger(0);
                    Check.Eq(true, map.CanPass(before.Position, after.Position, .32));
                    Check.Eq(launch, after.SlideTick);
                    Check.Eq(true, after.Rolling && after.Velocity.Length <= 13);
                    foreach (var e in r.Sim.Effects.Tower.Feedback)
                    {
                        if (e.Tick != r.State.Tick) continue;
                        if (e.Kind == ToyCue.Relay) { ++relays; continue; }
                        Check.Eq(hits, e.Pad, "distinct pads, in order");
                        Check.Eq(true, map.Toys[hits].Contains(before.Position));
                        Check.Eq(false, map.Toys[1 - hits].Contains(before.Position));
                        if (hits == 0) Check.Eq(true, after.Velocity.X * map.Toys[0].Direction.X > 10);
                        else Check.Eq(true, after.Velocity.Y < -1);
                        ++hits;
                    }
                }
                Check.Eq(2, hits, number + "F " + primary + " to " + second + variant);
                Check.Eq(1, relays);
                Check.Eq(0, r.State.Points);
                ++count;
            }
            Console.WriteLine("live relays through both pads, swept paths={0}", count);
            Check.Eq(144, count);
        }

        private static void MissedTimingAndBadAnglesAreRealMisses()
        {
            foreach (int seed in new[] { SeedSofaBelt, SeedFanMain, SeedBeltSofa })
            {
                var session = LineUp(seed, true);
                var map = session.Simulation.Layout.For(0);
                double dir = map.Toys[0].Direction.X;
                double turn = map.Toys[1].Center.Y >= map.Toys[0].Center.Y ? -32 : 32;
                Throw(session, 125, dir > 0 ? turn : -turn);
                var r = new Route(session);
                r.Step(190);
                Check.Eq(false, r.Sim.Passenger(0).Rolling);
                Check.Eq(false, r.State.Highlights.Any(h => h.Contains("接力")), seed + " angled throw");
                Check.Eq(0, r.State.Points);
            }
            foreach (int phase in new[] { 20, 125 })
            {
                var session = LineUp(SeedFan, false);
                Throw(session, phase, phase == 20 ? 0 : 23);
                var r = new Route(session);
                r.Step(200);
                Check.Eq(0, r.State.Points);
                var rider = r.Sim.Passenger(0);
                Check.Eq(false, rider.Rolling);
                Check.Eq(false, r.State.Highlights.Any(h => h.Contains("顺风")));
                Console.WriteLine("Fan phase={0} yaw={1} stop={2}", phase, phase == 20 ? 0 : 23, rider.Position);
                if (phase == 20) Route.Near(8.1, rider.Position.Y);
                else Check.Eq(true, rider.Position.X > 14.5);
            }
        }

        private static void BufferedInputsAndFreshTicksAgree()
        {
            foreach (int seed in new[] { SeedSofaBelt, SeedBeltSofa, SeedFan })
            {
                var session = LineUp(seed, true);
                var copy = LineUp(seed, true);
                var r = new Route(session);
                var other = new Route(copy);
                var held = r.Sim.Passenger(0).Position;
                int wait = 180 + (305 - r.State.Tick % 180) % 180;
                r.Step(wait);
                other.Step(wait);
                Route.Near(0, held.DistanceTo(r.Sim.Passenger(0).Position), "no gust or spring pulls a held rider");
                Check.Eq(0, r.Sim.Effects.Tower.Feedback.Count);
                var buffer = new IntentBuffer();
                buffer.SetSlide(true);
                buffer.SetSlide(false);
                var stream = new ToyReader(r.State.RoundId);
                var chunked = new ToyReader(other.State.RoundId);
                var one = new List<ToyFeedback>();
                var many = new List<ToyFeedback>();
                for (int step = 0; step < 240; )
                {
                    int count = Math.Min(240 - step, 1 + (step * 5 + 13) % 17);
                    var batch = new PlayerIntent[count];
                    for (int i = 0; i < count; ++i)
                        batch[i] = buffer.Read(other.State.RoundId, 0, other.State.Tick + i + 1);
                    foreach (var sample in batch)
                    {
                        var input = r.Intent();
                        input.SlidePressed = step++ == 0;
                        session.Tick(new[] { input });
                        copy.Tick(new[] { sample });
                        stream.Read(r.Sim.Effects, 0, one.Add);
                        Check.Eq(r.Sim.Passenger(0).Position, other.Sim.Passenger(0).Position);
                        Check.Eq(r.Sim.Passenger(0).Velocity, other.Sim.Passenger(0).Velocity);
                        Check.Eq(r.State.Points, other.State.Points);
                    }
                    chunked.Read(other.Sim.Effects, 0, many.Add);
                }
                Check.Eq(true, one.SequenceEqual(many), "batched edges " + seed);
                Check.Eq(1, one.Count(f => f.Kind == ToyCue.Relay));
            }
        }

        private static void OnlyAnotherPlayerCanEarnACatch()
        {
            foreach (int slot in new[] { 0, 1 })
            {
                var w = new TowerWalk(2);
                w.Walk(12, 12);
                w.Grab(0);
                w.Face(0);
                w.Walk(12, 14.96);
                w.Walk(12, 7, 1);
                var send = w.Input();
                send.SlidePressed = true;
                int launch = w.Sim.Tick(new[] { send }).Tick;
                if (slot == 1) w.Wait(31);
                w.Grab(0, slot);
                var caught = w.Sim.Effects.Tower.Feedback.Where(f => f.Kind == ToyCue.Catch).ToList();
                Check.Eq(slot, caught.Count);
                Check.Eq(slot == 1, w.State.Story.Contains("队友"));
                Check.Eq(0, w.State.Points);
                if (slot == 0) continue;
                Check.Eq(launch, caught[0].SlideTick);
                Check.Eq(0, caught[0].Sender);
                Check.Eq(1, caught[0].Catcher);
            }
        }

        private static void InterruptedTripsCannotClaimTheLaterStamp()
        {
            foreach (bool recalled in new[] { false, true })
            {
                var session = LineUp(recalled ? SeedRecallFan : SeedFan, false);
                var r = new Route(session);
                if (recalled) r.Step(r.State.Incident.WarningRemaining - 10);
                Throw(session, recalled ? r.State.Tick % 180 : 125);
                r.Step();
                Check.Eq(true, r.Sim.Passenger(0).Velocity.Length > 11, "the interruption must follow a boost");
                if (recalled)
                {
                    r.Step(8);
                    Check.Eq(Effect.Return, r.State.Incident.Effect);
                    r.Step(170);
                    r.Walk(12, 12);
                }
                var id = r.Sim.Passenger(0).Id;
                Check.Eq(id, r.Grab(r.Sim.Passenger(0).Position).Holders[0]);
                r.Face(0);
                r.Walk(12, 3.15);
                r.Step(70);
                Check.Eq(100, r.State.Points);
                Check.Eq(false, r.State.Highlights.Any(h => h.Contains("顺风") || h.Contains("沙发")));
                Check.Eq(0, r.Sim.Effects.Tower.Feedback.Count);
            }
        }

        private static void SummaryKeepsAnEarnedStoryAndRematchClearsIt()
        {
            var session = LineUp(SeedFan, false);
            Throw(session, 125);
            while (session.Stage == SessionStage.Playing) session.Tick(null);
            Check.Eq(true, session.Summary.Story.Contains("顺风"));
            Check.Eq(100, session.Summary.Points);
            Check.Eq(false, session.Summary.Recordable);
            Check.Eq(true, session.Rematch());
            session.Open();
            Check.Eq(0, session.Simulation.Effects.Tower.Feedback.Count);
            Check.Eq(false, session.Simulation.Current.Story.Contains("顺风"));
        }

        private static void ClosingTheRoomDiscardsUnplayedCues()
        {
            var session = LineUp(SeedBeltSofa, true);
            Throw(session, 125);
            new Route(session).Step(3);
            var old = session.Simulation.Effects;
            Check.Eq(2, old.Tower.Feedback.Count);
            var end = session.Tick(null, new[] { 0 });
            Check.Eq(RoundEnd.HostLeft, end.Reason);
            Check.Eq(0, session.Simulation.Effects.Tower.Feedback.Count);
            Check.Eq(2, old.Tower.Feedback.Count, "clearing must not mutate previous frames");
            Check.Eq(0, end.Points);
            Check.Eq(false, end.Story.Contains("接力"));
        }
    }
}
