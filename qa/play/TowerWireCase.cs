using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TowerWireCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            OnlyTheLiftCanChangeFloors();
            TripsCanSkipFramesStopOrLoseTheCart();
            UnvisitedNamesAndDesksArePrivate();
            RequireTheSameModeVersionAndBytes();
            BlindDoorBytesAreIndependentOfTheDraw();
            RoundTripEveryArrival();
            RejectBadFieldsAndTruncation();
            IncidentAndFeedbackAreConfirmedByTheHost();
            TowerControlsOnlySendInput();
            ContradictoryVisibleEventsAreRejected();
            ConfirmedToyStoriesOutliveTheShortHistory();
        }

        private static void Expect(TcpClient peer, Action pump, params byte[] expected)
        {
            var elapsed = Stopwatch.StartNew();
            while (peer.Available < expected.Length)
            {
                if (elapsed.ElapsedMilliseconds > 2000) throw new Exception("Missing lobby bytes");
                pump();
            }
            byte[] data = new BinaryReader(peer.GetStream()).ReadBytes(peer.Available);
            Check.Eq(true, expected.SequenceEqual(data), "unexpected lobby payload");
        }

        private static void BlindDoorBytesAreIndependentOfTheDraw()
        {
            var content = Session.ForTower(Csv);
            byte[] greeting = Wire.Greeting(content);
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                using (var guest = LanRoom.Join(content, IPAddress.Loopback, port))
                using (var wire = listener.AcceptTcpClient())
                {
                    Expect(wire, () => guest.Pump(), greeting);
                    Check.Eq(null, guest.Frame);
                }
            }
            finally { listener.Stop(); }
            var roster = Roster.Parse(Csv);
            string events = "", names = "";
            int sentBeforeReveal = 0, acceptedOld = 0;
            for (int seed = 0; seed < 12; ++seed)
            {
                var sample = Deck.ForTower(roster, seed).Draw(2);
                events += sample.Hazard;
                names += sample.Ids[0];
                var local = new LocalSession(Deck.ForTower(roster, seed));
                using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
                using (var wire = new TcpClient())
                {
                    wire.NoDelay = true;
                    wire.Connect(IPAddress.Loopback, host.Port);
                    wire.Client.Send(greeting);
                    Expect(wire, () => host.Pump(), 4, 12, 1, 2, 1);
                    wire.Client.Send(new byte[] { 2, 13, 1 });
                    Expect(wire, () => host.Pump(), 4, 12, 1, 2, 3);
                    Check.Eq(true, host.ReadyToOpen);
                    Check.Eq(null, local.Shift);
                    host.Pump();
                    sentBeforeReveal += wire.Available;
                }
            }
            Check.Eq(3, events.Distinct().Count());
            Check.Eq(true, names.Distinct().Count() > 1);
            foreach (byte version in new byte[] { 1, 2, 3, 4, 5, 6, 7, 9 })
            using (var host = LanHost.Listen(content, IPAddress.Loopback, 0))
            using (var wire = new TcpClient())
            {
                wire.Connect(IPAddress.Loopback, host.Port);
                greeting[2] = version;
                wire.Client.Send(greeting);
                Expect(wire, host.Pump, 2, 4, 1);
                acceptedOld += host.Count - 1;
            }
            Check.Eq(0, sentBeforeReveal);
            Check.Eq(0, acceptedOld);
            Console.WriteLine("12 actual pre-open TCP lobbies: sentBeforeReveal={0} acceptedOld={1}", sentBeforeReveal, acceptedOld);
        }

        private static void ContradictoryVisibleEventsAreRejected()
        {
            var walk = new TowerWalk(4);
            var opening = Body(walk.Sim);
            Action<int, byte> reject = (offset, value) =>
            {
                var malformed = (byte[])opening.Clone();
                malformed[offset] = value;
                Check.Eq(null, ViewWire.Read(malformed, null), "invalid opening field at " + offset);
            };
            // v6, four players, no stamps. Byte 50 is the start of the
            // ushort history, byte 323 the floor directory after all poses.
            reject(51, 1);    // no team catch before the first tick
            reject(51, 2);    // unassigned story bit
            reject(58, 1);    // cannot skid with nobody on board at the door
            reject(323, 5);   // skipped the second floor
            reject(324, 1);   // contradicts the two visible passengers
            reject(328, 4);   // department outside the roster
            reject(329, 2);   // invalid corridor
            reject(331, 0);   // two identical pads
            reject(333, 2);   // invalid side gate
            reject(334, 4);   // fifth floor
            reject(335, 1);   // cart in transit without driver
            reject(346, 99);  // unbounded reason text
            walk.Walk(12, 12);
            walk.Grab(0);
            var launch = walk.Input();
            launch.SlidePressed = true;
            walk.Sim.Tick(new[] { launch });
            byte[] packet = Body(walk.Sim);
            Check.Eq(1, walk.Sim.Effects.Tower.Feedback.Count);
            var noCue = packet.Take(packet.Length - 6).ToArray();
            noCue[noCue.Length - 1] = 0;
            Check.Eq(null, ViewWire.Read(noCue, null), "visible launch must retain its feedback");
            for (int i = 1; i <= 7; ++i)
            {
                var malformed = (byte[])packet.Clone();
                malformed[malformed.Length - i] = 255;
                Check.Eq(null, ViewWire.Read(malformed, null), "invalid history field " + i);
            }
        }

        private static byte[] Body(OfficeSimulation sim)
        {
            var packet = ViewWire.Write(new RoomFrame(sim), new int[4]);
            Check.Eq((byte)254, packet[0]);
            Check.Eq(packet.Length - 3, (int)BitConverter.ToUInt16(packet, 1));
            return packet.Skip(3).ToArray();
        }

        private static void UnvisitedNamesAndDesksArePrivate()
        {
            var a = new TowerWalk(4);
            var b = new TowerWalk(4, "M");
            var floors = b.Shift.Tower.Floors.ToArray();
            floors[2] = new TowerFloor(16, 0, 1, ToyKind.Fan, 1);
            var places = b.Shift.Tower.Places.ToArray();
            places[1] = new TowerPlace(1, 2);
            var changed = OfficeSimulation.Open(TowerTicket.Create(Roster.TowerRevision, 4, "K",
                "T", "ACBE", new TowerPlan(floors, places)), a.State.RoundId);
            Check.Eq(true, Body(a.Sim).SequenceEqual(Body(b.Sim)), "hidden event");
            Check.Eq(true, Body(a.Sim).SequenceEqual(Body(changed)), "hidden people, desks and maps");
            var frame = ViewWire.Read(Body(a.Sim), null);
            Check.Eq(2, frame.State.Progress.Count, "only A and N1 on floor zero");
            Check.Eq(1, frame.Effects.Tower.VisitedMask);
            Check.Eq(null, frame.Effects.Tower.Map(2));
            Check.Eq(2, frame.Effects.Tower.Remaining(2));
            Check.Eq(-1, frame.Riders[1].Floor);
            Check.Eq(null, frame.Riders[1].Id);
            Check.Eq(false, frame.Riders[1].Active);
            foreach (var walk in new[] { a, b })
            {
                walk.Walk(12, 12);
                walk.Grab(0);
            }
            Check.Eq(true, Body(a.Sim).SequenceEqual(Body(b.Sim)), "hand cannot reveal the next event");
            Check.Eq(false, Encoding.ASCII.GetString(Body(a.Sim)).Contains(a.Shift.Key));
            Check.Eq(false, Encoding.ASCII.GetString(Body(a.Sim)).Contains(a.Shift.Ticket));
        }

        private static void RejectHost(Session content, Deck deck)
        {
            var local = new LocalSession(deck);
            LanRoom room = null;
            bool refused = false;
            try { room = LanRoom.Host(content, local, IPAddress.Loopback, 0); }
            catch (FormatException) { refused = true; }
            finally { if (room != null) room.Dispose(); }
            Check.Eq(true, refused, "reject at Host, before listening and opening");
            Check.Eq(null, local.Shift);
        }

        private static void RequireTheSameModeVersionAndBytes()
        {
            var otherBytes = Csv.Replace("\r\n", "\n");
            if (otherBytes == Csv) otherBytes = Csv.Replace("\n", "\r\n");
            var tower = Session.ForTower(Csv);
            var classic = new Session(Csv);
            Check.Eq(Roster.TowerRevision, tower.Revision);
            Check.Eq(false, tower.ContentHash == classic.ContentHash);
            var greeting = Wire.Greeting(tower);
            Check.Eq(Wire.TowerProtocol, greeting[2]);
            Check.Eq(Wire.FrameHeaderBytes + Wire.TowerHelloFixedBytes + tower.Revision.Length, greeting.Length);
            var old = greeting.Skip(1).ToArray();
            old[1] = 3;
            Check.Eq(false, Wire.Admit(tower, old));
            Check.Eq(false, Wire.Admit(tower, Wire.Greeting(classic).Skip(1).ToArray()));
            Check.Eq(false, Wire.Admit(classic, greeting.Skip(1).ToArray()));
            Check.Eq(false, Wire.Admit(tower, Wire.Greeting(Session.ForTower(otherBytes)).Skip(1).ToArray()));
            Check.Eq(1, tower.Count, "no rejected slot reserved");
            var roster = Roster.Parse(Csv);
            var deck = Deck.ForTower(roster, 51);
            RejectHost(tower, new Deck(roster, 51));
            RejectHost(classic, deck);
            RejectHost(tower, Deck.ForTower(Roster.Parse(Csv, "test"), 51));
            RejectHost(tower, Deck.ForTower(Roster.Parse(otherBytes), 51));
            RejectHost(tower, Deck.ForTower(Roster.LoadOrPractice("bad"), 51));
            var local = new LocalSession(deck);
            using (var host = LanRoom.Host(tower, local, IPAddress.Loopback, 0))
            {
                Check.Eq(null, local.Shift);
                Check.Eq(true, host.Open());
                Check.Eq(Deck.ForTower(roster, 51).Draw(1).Ticket, local.Shift.Ticket,
                    "the room must spend precisely the host's first draw");
            }
            Check.Eq(true, tower.Open(921).Layout != null, "standalone host also opens a tower");
        }

        private static RoomFrame Read(OfficeSimulation sim, RoomFrame before)
        {
            var body = Body(sim);
            Check.Eq(true, body.Length <= Wire.MaxView);
            var frame = ViewWire.Read(body, before);
            Check.Eq(true, frame != null, "tower pose " + sim.Current.Tick);
            Check.Eq(sim.Current.Tick, frame.State.Tick);
            Check.Eq(sim.Current.Points, frame.State.Points);
            Check.Eq(sim.Current.Incident, frame.State.Incident);
            Check.Eq(sim.Current.Story, frame.State.Story);
            Check.Eq(sim.Effects.IncidentFloor, frame.Effects.IncidentFloor);
            Check.Eq(true, frame.Effects.Tower.Feedback.SequenceEqual(sim.Effects.Tower.Feedback));
            Check.Eq(true, frame.Effects.ChairActions.SequenceEqual(sim.Effects.ChairActions));
            Check.Eq(sim.Cart, frame.Cart);
            for (int i = 0; i < frame.People.Length; ++i) Check.Eq(sim.Player(i), frame.People[i]);
            for (int i = 0; i < frame.Riders.Length; ++i)
            {
                var rider = sim.Passenger(i);
                if (sim.Effects.Tower.Visited(rider.Floor)) Check.Eq(rider, frame.Riders[i]);
                else
                {
                    Check.Eq(null, frame.Riders[i].Id);
                    Check.Eq(false, frame.State.Progress.ContainsKey(rider.Id));
                }
            }
            for (int i = 0; i < 4; ++i)
            {
                var tower = frame.Effects.Tower;
                Check.Eq(sim.Effects.Tower.Remaining(i), tower.Remaining(i));
                Check.Eq(sim.Effects.Tower.Number(i), tower.Number(i));
                if (!tower.Visited(i)) Check.Eq(null, tower.Map(i));
                else
                {
                    var map = sim.Layout.For(i);
                    Check.Eq(map.Layout, tower.Map(i).Layout);
                    Check.Eq(true, map.Toys.SequenceEqual(tower.Map(i).Toys));
                    if (before != null && before.Effects.Tower.Visited(i))
                        Check.Eq(before.Effects.Tower.Map(i), tower.Map(i), "reuse a known floor");
                }
            }
            return frame;
        }

        private static RoomFrame Decode(RoomFrame sample, RoomFrame before)
        {
            return ViewWire.Read(ViewWire.Write(sample, new int[4]).Skip(3).ToArray(), before);
        }

        private static void OnlyTheLiftCanChangeFloors()
        {
            var walk = new TowerWalk(2);
            walk.Blue();
            walk.Blue(1);
            walk.Ride(1);
            var before = Read(walk.Sim, null);
            walk.Wait(1);
            // Both maps are public and both lifts share these coordinates.
            var fake = new RoomFrame(walk.Sim);
            fake.People[0].Floor = 1;
            Check.Eq(null, Decode(fake, before), "idle walker jumped to an already open floor");
            fake.People[0] = walk.Sim.Player(0);
            var cart = fake.Cart;
            cart.Floor = 1;
            var moved = new RoomFrame(fake.State, fake.Effects, cart, fake.People, fake.Riders, null, 0, 0);
            Check.Eq(null, Decode(moved, before), "unattended cart changed floors");

            int refused = 0;
            RoomFrame lastClosing = null;
            for (int step = 1; step <= LiftRide.Duration; ++step)
            {
                before = Read(walk.Sim, null);
                if (step == 1) walk.Sim.Tick(new[] { walk.Press() });
                else walk.Wait(1);
                var now = Read(walk.Sim, before);
                if (step == LiftRide.Duration - LiftRide.Opening)
                {
                    lastClosing = before;
                    // This is a decoder fixture. Keep the old pose in the
                    // known lift, with an explicit failure to find a berth.
                    fake = new RoomFrame(walk.Sim);
                    fake.People[0] = before.People[0];
                    fake.People[0].RideTicks = 0;
                    fake.People[0].LiftReason = LiftRide.Blocked;
                    Check.Eq(true, Decode(fake, before) != null, "blocked exit can terminate the countdown");
                }
                if (step == LiftRide.Duration - LiftRide.Opening + 1)
                {
                    fake = new RoomFrame(walk.Sim);
                    fake.People[0] = lastClosing.People[0];
                    fake.People[0].RideTicks = 0;
                    Check.Eq(null, Decode(fake, lastClosing), "skipping one frame cannot hide a missing transfer");
                    fake.People[0].LiftReason = LiftRide.Blocked;
                    Check.Eq(true, Decode(fake, lastClosing) != null, "blocked exit survives a skipped frame");
                }
                for (int floor = 0; floor < 2; ++floor)
                for (int remaining = 0; remaining < LiftRide.Duration; ++remaining)
                {
                    if (floor == now.People[0].Floor && remaining == now.People[0].RideTicks) continue;
                    if (step == 1 && floor == 0 && remaining == 0) continue; // F was never pressed
                    fake = new RoomFrame(walk.Sim);
                    fake.People[0].Floor = floor;
                    fake.People[0].RideTicks = remaining;
                    Check.Eq(null, Decode(fake, before), "bad lift step " + step + ", floor " + floor +
                        ", remaining " + remaining);
                    ++refused;
                }
            }
            Console.WriteLine("Tower lift: {0} impossible adjacent poses refused", refused);
        }

        private static void TripsCanSkipFramesStopOrLoseTheCart()
        {
            var walk = new TowerWalk(2);
            walk.Blue(1);
            var idle = Read(walk.Sim, null);
            walk.Sim.Tick(new[] { walk.Press(1) });
            var closing = Read(walk.Sim, idle);
            walk.Wait(23);
            var almost = Read(walk.Sim, closing);
            walk.Wait(1);
            var opening = Read(walk.Sim, almost);
            Read(walk.Sim, idle);
            var fake = new RoomFrame(walk.Sim);
            fake.People[1].RideTicks = 0;
            Check.Eq(null, Decode(fake, idle), "doors cannot close and reopen in 25 ticks");
            fake.People[1] = idle.People[1];
            Check.Eq(null, Decode(fake, idle), "a new map must have a visitor");
            fake.People[1] = walk.Sim.Player(1);
            fake.People[1].RideTicks = 9;
            Check.Eq(null, Decode(fake, closing), "opening countdown cannot run ahead after a gap");
            walk.Wait(10);
            Read(walk.Sim, opening);
            Read(walk.Sim, idle);
            walk.Sim.Tick(new[] { walk.Input(1) });
            walk.Ride(1);
            Read(walk.Sim, closing);

            foreach (int arrival in new[] { 24, 25, 26 })
            {
                walk = new TowerWalk(2);
                walk.ParkInBlue(1);
                walk.Sim.Tick(new[] { walk.Press(1) });
                closing = Read(walk.Sim, null);
                walk.Wait(arrival - 2);
                var before = Read(walk.Sim, closing);
                walk.Sim.Tick(new[] { walk.Release(1) });
                var after = Read(walk.Sim, before);
                Check.Eq(arrival > 25 ? 1 : 0, after.Cart.Floor);
                Check.Eq(false, after.Cart.Riding);
                if (arrival == 25)
                {
                    var cart = after.Cart;
                    cart.Floor = 1;
                    var moved = new RoomFrame(after.State, after.Effects, cart, after.People, after.Riders, null, 0, 0);
                    Check.Eq(null, Decode(moved, before), "released cart cannot cross without its driver");
                }
                walk.Wait(1);
                Read(walk.Sim, after);
                Read(walk.Sim, closing);

                walk = new TowerWalk(2);
                walk.ParkInBlue(1);
                walk.Sim.Tick(new[] { walk.Press(1) });
                closing = Read(walk.Sim, null);
                walk.Wait(arrival - 2);
                before = Read(walk.Sim, closing);
                walk.Sim.Tick(null, new[] { 1 });
                after = Read(walk.Sim, before);
                Check.Eq(0, after.People[1].RideTicks);
                Check.Eq(before.Cart.Floor, after.Cart.Floor);
                Read(walk.Sim, closing);

                walk = new TowerWalk(2);
                walk.Blue(1);
                walk.Wait(walk.State.Remaining - arrival);
                idle = Read(walk.Sim, null);
                walk.Sim.Tick(new[] { walk.Press(1) });
                walk.Wait(arrival - 2);
                before = Read(walk.Sim, idle);
                walk.Wait(1);
                after = Read(walk.Sim, before);
                Check.Eq(true, after.State.Finished);
                Check.Eq(arrival >= 25 ? 1 : 0, after.People[1].Floor);
                Read(walk.Sim, idle);
            }
        }

        private static void RoundTripEveryArrival()
        {
            var walk = new TowerWalk(4);
            RoomFrame frame = Read(walk.Sim, null);
            walk.Sim.Tick(new[] { walk.Press(1) });
            frame = Read(walk.Sim, frame);
            Check.Eq(true, frame.People[1].LiftReason.Length > 0);
            walk.Blue(1);
            frame = Read(walk.Sim, frame);
            for (int floor = 0; floor < 4; ++floor)
            {
                walk.Sim.Tick(new[] { walk.Press(1) });
                for (int tick = 1; tick <= 35; ++tick)
                {
                    if (tick > 1) walk.Sim.Tick(new[] { walk.Input(1) });
                    frame = Read(walk.Sim, frame);
                    Check.Eq(tick < 25 ? floor : (floor + 1) % 4, frame.People[1].Floor);
                    Check.Eq(35 - tick, frame.People[1].RideTicks);
                }
            }
            Check.Eq(-6.0, frame.Riders[1].Position.X);
            Check.Eq(32.65, frame.Riders[6].Position.Y);
            Check.Eq(15, frame.Effects.Tower.VisitedMask);
            var cart = new TowerWalk(2);
            cart.ParkInBlue(1);
            frame = Read(cart.Sim, null);
            cart.Sim.Tick(new[] { cart.Press(1) });
            frame = Read(cart.Sim, frame);
            Check.Eq(true, frame.Cart.Riding);
            cart.Wait(24);
            frame = Read(cart.Sim, frame);
            Check.Eq(1, frame.Cart.Floor);
            cart.Wait(10);
            Check.Eq(false, Read(cart.Sim, frame).Cart.Riding);
        }

        private static void RejectBadFieldsAndTruncation()
        {
            var walk = new TowerWalk(4);
            var body = Body(walk.Sim);
            for (int i = 0; i < body.Length; ++i)
                Check.Eq(null, ViewWire.Read(body.Take(i).ToArray(), null), "short by " + (body.Length - i));
            Check.Eq(null, ViewWire.Read(body.Concat(new byte[] { 0 }).ToArray(), null));
            Check.Eq(null, ViewWire.Read(new byte[Wire.MaxView + 1], null));
            var sample = new RoomFrame(walk.Sim);
            Action bad = () => Check.Eq(null, ViewWire.Read(ViewWire.Write(sample, new int[4]).Skip(3).ToArray(), null));
            sample.People[1].Floor = 4;
            bad();
            sample.People[1].Floor = 1;
            bad();
            sample.People[1].Floor = 0;
            sample.People[1].RideTicks = 35;
            bad();
            sample.People[1] = walk.Sim.Player(1);
            foreach (double x in new[] { -12.1, 36.1, double.NaN, double.PositiveInfinity })
            {
                sample.People[1].Position = new PlanPoint(x, 12);
                bad();
            }
            sample.People[1] = walk.Sim.Player(1);
            sample.Riders[0].SlideTick = 1;
            bad();
            sample.Riders[0] = walk.Sim.Passenger(0);
            sample.Riders[0].Id = "N1";
            bad();
            var known = Read(walk.Sim, null);
            var other = new TowerWalk(4, "W", 1);
            other.Wait(1);
            Check.Eq(null, ViewWire.Read(Body(other.Sim), known), "map cannot change under us");
            Check.Eq(null, ViewWire.Read(body, known), "duplicate tick");
            walk.Blue(1);
            walk.Ride(1);
            var early = Body(walk.Sim);
            BitConverter.GetBytes(1).CopyTo(early, 9);
            Check.Eq(null, ViewWire.Read(early, known), "a new map cannot precede the first lift opening");
            Console.WriteLine("Tower opening {0} bytes, all truncations and invalid bodies refused", body.Length);
        }

        private static void IncidentAndFeedbackAreConfirmedByTheHost()
        {
            foreach (string hazard in new[] { "M", "W", "T" })
            {
                var walk = new TowerWalk(2, hazard);
                walk.Walk(12, 12);
                walk.Grab(0);
                var frame = Read(walk.Sim, null);
                var input = walk.Input();
                input.SlidePressed = true;
                walk.Sim.Tick(new[] { input });
                frame = Read(walk.Sim, frame);
                Check.Eq(hazard, frame.State.Incident.Hazard);
                Check.Eq(0, frame.Effects.IncidentFloor);
                Check.Eq(1, frame.Effects.ChairActions.Count);
                Check.Eq(ToyCue.Launch, frame.Effects.Tower.Feedback.Single().Kind);
                walk.Wait(15);
                frame = Read(walk.Sim, frame);
                walk.Wait(185);
                frame = Read(walk.Sim, frame);
                Check.Eq(0, frame.Effects.Tower.Feedback.Count);
                walk.Wait(400);
                Read(walk.Sim, frame);
            }
        }

        private static void TowerControlsOnlySendInput()
        {
            var command = new PlayerIntent(7, 1, 48) { LiftPressed = true, SlidePressed = true, Kit = KitKeys.Tool | KitKeys.Weapon | KitKeys.Wear };
            byte[] data = Wire.Controls(command, true, 44).Skip(1).ToArray();
            PlayerIntent got;
            Check.Eq(false, Wire.ReadControls(data, 1, out got));
            Check.Eq(false, Wire.ReadControls(Wire.Controls(command).Skip(1).ToArray(), 1, out got, true));
            Check.Eq(true, Wire.ReadControls(data, 2, out got, true));
            Check.Eq(2, got.Slot, "network slot wins");
            Check.Eq(true, got.SlidePressed && got.LiftPressed);
            Check.Eq(command.Kit, got.Kit);
            Check.Eq(null, got.Target);
            Check.Eq(false, Wire.ReadControls(data.Take(data.Length - 1).ToArray(), 1, out got, true));
            Check.Eq(false, Wire.ReadControls(data.Concat(new byte[] { 2 }).ToArray(), 1, out got, true));
            data[data.Length - 2] = 32;
            Check.Eq(true, Wire.ReadControls(data, 1, out got, true), "Shop1 bit is valid in v8");
            Check.Eq(KitKeys.Shop1, got.Kit);
            data[data.Length - 1] = 27; // Emote=3 (Boss) | TossPressed(8) | RerollPressed(16)
            Check.Eq(true, Wire.ReadControls(data, 1, out got, true), "v8 extra byte decodes Emote/Toss/Reroll");
            Check.Eq(EmoteKind.Boss, got.Emote);
            Check.Eq(true, got.TossPressed && got.RerollPressed);
            data[data.Length - 4] = 0xff;
            data[data.Length - 3] = 0xff;
            Check.Eq(false, Wire.ReadControls(data, 1, out got, true), "out-of-range viewTick rejected");
            command.Forward = double.NaN;
            Check.Eq(false, Wire.ReadControls(Wire.Controls(command, true, 44).Skip(1).ToArray(), 2, out got, true));
        }

        private static void ConfirmedToyStoriesOutliveTheShortHistory()
        {
            foreach (int seed in new[] { 177, 13 })
            {
                var session = new LocalSession(Deck.ForTower(Roster.Parse(Csv), seed));
                session.Open();
                var route = new Route(session);
                route.Walk(12, 12);
                route.Grab(new PlanPoint(10, 12));
                route.Face(0);
                route.Walk(12, seed == 177 ? 17.5 : 19.1);
                if (seed == 177)
                {
                    route.Face(Math.PI / 2);
                    route.Walk(route.Sim.Layout.For(0).Toys[0].Center.X - 1.72, 17.5);
                }
                route.Step(50);
                route.Step((125 + 180 - route.State.Tick % 180) % 180);
                var frame = Read(route.Sim, null);
                var input = route.Intent();
                input.SlidePressed = true;
                session.Tick(new[] { input });
                var reader = new ToyReader(route.State.RoundId);
                var offFloor = new ToyReader(route.State.RoundId);
                var cues = new System.Collections.Generic.List<ToyCue>();
                for (int i = 0; i < 245; ++i)
                {
                    frame = Read(route.Sim, frame);
                    if (i % 19 == 0)
                    {
                        reader.Read(frame.Effects, 0, e => cues.Add(e.Kind));
                        reader.Read(frame.Effects, 0, e => cues.Add(e.Kind));
                        offFloor.Read(frame.Effects, 1, e => { throw new Exception("cross-floor feedback"); });
                    }
                    route.Step();
                }
                Check.Eq(0, frame.Effects.Tower.Feedback.Count);
                Check.Eq(100, frame.State.Points);
                Check.Eq(seed == 177 ? "Launch,Belt,Sofa,Relay,BounceStamp" : "Launch,Fan,WindStamp",
                    string.Join(",", cues));
                Check.Eq(true, frame.State.Story.Contains(seed == 177 ? "沙发" : "顺风"));
                Console.WriteLine("Toy replay {0}, delivered=1, unique feedback {1}", seed, string.Join(",", cues));
            }
        }
    }
}
