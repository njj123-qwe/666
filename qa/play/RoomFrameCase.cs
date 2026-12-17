using System;
using System.IO;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class RoomFrameCase
    {
        public static void Run()
        {
            foreach (string key in new[] { "M1", "W2", "T1" })
            {
                var route = new Route(key, "P", 4);
                RoomFrame frame = Read(route, null);
                Check.Eq(7, frame.State.Total);
                Check.Eq(5250, frame.State.Remaining);
                Check.Eq("", frame.State.Incident.Hazard);
                Check.Eq(Cue.OffDuty, frame.Effects.Pulse.Flags);
                Check.Eq(4, frame.People.Length);
                route.FirstPickup();
                frame = Read(route, frame);
                Check.Eq("A", frame.State.Holders[0]);
                route.SeatFromWest("A");
                frame = Read(route, frame);
                Check.Eq("A", frame.State.Seats[0]);
                Check.Eq(key.Substring(0, 1), frame.State.Incident.Hazard);
                route.Drive();
                frame = Read(route, frame);
                Check.Eq("cart", frame.State.Holders[0]);
                for (int i = 0; i < 250; ++i)
                {
                    route.Step();
                    frame = Read(route, frame);
                }
                route.Sim.Tick(null, new[] { 2 });
                frame = Read(route, frame);
                Check.Eq(750, frame.State.ExtraTicks);
                Check.Eq(3, frame.State.Connected[2]);
                Check.Eq(4, frame.People.Length);
                route.Step(frame.State.Remaining);
                frame = Read(route, frame);
                Check.Eq(RoundEnd.Timeout, frame.State.Reason);
                Check.Eq(false, frame.State.Recordable);
            }
            var packet = ViewWire.Write(new RoomFrame(new Route(players:4).Sim), new int[4]);
            Check.Eq(true, packet.Length < 2048);
            for (int count = 0; count <= packet.Length - 4; ++count)
            {
                var partial = new byte[count];
                Buffer.BlockCopy(packet, 3, partial, 0, count);
                Check.Eq(null, ViewWire.Read(partial, null), "truncated view at " + count);
            }
            var oversized = new byte[packet.Length - 2];
            Buffer.BlockCopy(packet, 3, oversized, 0, packet.Length - 3);
            Check.Eq(null, ViewWire.Read(oversized, null));
            Console.WriteLine("Four-player view {0} bytes. Missing bytes, bad numbers and trailing data rejected.", packet.Length);
            var malformed = new byte[packet.Length - 3];
            Buffer.BlockCopy(packet, 3, malformed, 0, malformed.Length);
            malformed[15] = 2;
            Check.Eq(null, ViewWire.Read(malformed, null), "an active player cannot be labelled as departed");
            Buffer.BlockCopy(packet, 3, malformed, 0, malformed.Length);
            for (int i = 0; i < 8; ++i) malformed[malformed.Length - i - 1] = 255;
            Check.Eq(null, ViewWire.Read(malformed, null), "non-finite final angle");
        }

        private static RoomFrame Read(Route route, RoomFrame previous)
        {
            byte[] data = ViewWire.Write(new RoomFrame(route.Sim), new int[4]);
            Check.Eq((byte)254, data[0]);
            Check.Eq(data.Length - 3, (int)BitConverter.ToUInt16(data, 1));
            var body = new byte[data.Length - 3];
            Buffer.BlockCopy(data, 3, body, 0, body.Length);
            var frame = ViewWire.Read(body, previous);
            Check.Eq(true, frame != null, "view at " + route.State.Tick);
            var state = frame.State;
            Check.Eq(route.State.Tick, state.Tick);
            Check.Eq(route.State.Remaining, state.Remaining);
            Check.Eq(route.State.Points, state.Points);
            Check.Eq(route.State.Incident, state.Incident);
            Check.Eq(route.State.Highlights[0], state.Highlights[0]);
            Check.Eq(route.State.Returns.Count, state.Returns.Count);
            Check.Eq(route.Sim.Cart.Position, frame.Cart.Position);
            Check.Eq(route.Sim.Effects.Message, frame.Effects.Message);
            for (int i = 0; i < state.Total; ++i) Check.Eq(route.Sim.Passenger(i), frame.Riders[i]);
            for (int i = 0; i < 4; ++i) Check.Eq(route.Sim.Player(i), frame.People[i]);
            return frame;
        }
    }
}
