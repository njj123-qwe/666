using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    public sealed class HandState
    {
        public readonly long RoundId;
        public readonly int Tick, ConnectedMask;
        public readonly ReadOnlyDictionary<int, string> Holders;

        internal HandState(Snapshot state)
        {
            RoundId = state.RoundId;
            Tick = state.Tick;
            Holders = state.Holders;
            foreach (int slot in state.Connected) ConnectedMask |= 1 << slot;
        }

        internal HandState(long roundId, int tick, int mask, Dictionary<int, string> holders)
        {
            RoundId = roundId;
            Tick = tick;
            ConnectedMask = mask;
            Holders = new ReadOnlyDictionary<int, string>(holders);
        }
    }

    // One length byte, or Extended + UInt16 for host views only. Little endian.
    internal static class Wire
    {
        internal const byte Hello = 1, Room = 2, Ready = 3, Refused = 4, Pulse = 5, Input = 6, Hands = 7;
        internal const int MaxBody = 98, MaxView = 3072;
        internal const byte View = 8, Goodbye = 9, Extended = 254;
        internal const byte TowerView = 10, TowerInput = 11, TowerRoom = 12, TowerReady = 13, TowerHands = 14;
        private static byte Protocol(Session content) { return content.IsTower ? (byte)5 : (byte)3; }
        internal static readonly string[] Targets = { null, "cart", "A", "B", "C", "D", "E", "N1", "N2", "N3" };

        internal static byte[] Greeting(Session content)
        {
            byte[] data = Encoding.ASCII.GetBytes(content.Revision + content.ContentHash);
            var packet = new byte[3 + data.Length];
            packet[0] = (byte)(packet.Length - 1);
            packet[1] = Hello;
            packet[2] = Protocol(content);
            data.CopyTo(packet, 3);
            return packet;
        }

        internal static bool Admit(Session lobby, byte[] body)
        {
            if (body.Length < 67 || body.Length > MaxBody || body[0] != Hello || body[1] != Protocol(lobby))
                return false;
            return lobby.Join(Encoding.ASCII.GetString(body, 2, body.Length - 66),
                              Encoding.ASCII.GetString(body, body.Length - 64, 64));
        }

        internal static byte[] Controls(PlayerIntent input, bool tower = false, int viewTick = 0)
        {
            // Neither slot nor target can be supplied on the wire.
            byte flags = (byte)((input.GrabPressed ? 1 : 0) | (input.GrabReleased ? 2 : 0) |
                (input.GrabHeld ? 4 : 0) | (input.TapMode ? 8 : 0) | (input.UseHeld ? 16 : 0) |
                (input.Brake ? 32 : 0) | (input.RecoverHeld ? 64 : 0) | (input.Cancel ? 128 : 0));
            var packet = new byte[tower ? 50 : 47];
            using (var writer = new BinaryWriter(new MemoryStream(packet)))
            {
                writer.Write((byte)(packet.Length - 1));
                writer.Write(tower ? TowerInput : Input);
                writer.Write(input.RoundId);
                writer.Write(input.Sequence);
                writer.Write(input.Forward);
                writer.Write(input.Strafe);
                writer.Write(input.YawDelta);
                writer.Write(input.PitchDelta);
                writer.Write(flags);
                if (tower)
                {
                    writer.Write((ushort)viewTick);
                    writer.Write((byte)((input.LiftPressed ? 1 : 0) | (input.SlidePressed ? 2 : 0) | ((int)input.Kit << 2)));
                }
            }
            return packet;
        }

        internal static bool ReadControls(byte[] body, int slot, out PlayerIntent input, bool tower = false)
        {
            input = default(PlayerIntent);
            if (body.Length != (tower ? 49 : 46) || body[0] != (tower ? TowerInput : Input)) return false;
            using (var reader = new BinaryReader(new MemoryStream(body, 1, body.Length - 1)))
            {
                input = new PlayerIntent(reader.ReadInt64(), slot, reader.ReadInt32());
                input.Forward = reader.ReadDouble();
                input.Strafe = reader.ReadDouble();
                input.YawDelta = reader.ReadDouble();
                input.PitchDelta = reader.ReadDouble();
                byte flags = reader.ReadByte();
                input.GrabPressed = (flags & 1) != 0;
                input.GrabReleased = (flags & 2) != 0;
                input.GrabHeld = (flags & 4) != 0;
                input.TapMode = (flags & 8) != 0;
                input.UseHeld = (flags & 16) != 0;
                input.Brake = (flags & 32) != 0;
                input.RecoverHeld = (flags & 64) != 0;
                input.Cancel = (flags & 128) != 0;
                if (tower)
                {
                    input.ViewTick = reader.ReadUInt16();
                    int edges = reader.ReadByte();
                    if (edges > 31 || input.ViewTick > Quota.For(1).LimitTicks) return false;
                    input.LiftPressed = (edges & 1) != 0;
                    input.SlidePressed = (edges & 2) != 0;
                    input.Kit = (KitKeys)(edges >> 2);
                }
            }
            return HostBridge.Valid(input);
        }

        internal static byte[] Ownership(Snapshot state, bool tower = false)
        {
            var packet = new byte[19];
            int mask = 0;
            foreach (int slot in state.Connected) mask |= 1 << slot;
            using (var writer = new BinaryWriter(new MemoryStream(packet)))
            {
                writer.Write((byte)18);
                writer.Write(tower ? TowerHands : Hands);
                writer.Write(state.RoundId);
                writer.Write(state.Tick);
                writer.Write((byte)mask);
                for (int slot = 0; slot < 4; ++slot)
                {
                    string held;
                    state.Holders.TryGetValue(slot, out held);
                    writer.Write((byte)Array.IndexOf(Targets, held));
                }
            }
            return packet;
        }

        internal static HandState ReadOwnership(byte[] body, bool tower = false)
        {
            if (body.Length != 18 || body[0] != (tower ? TowerHands : Hands)) return null;
            using (var reader = new BinaryReader(new MemoryStream(body, 1, 17)))
            {
                long id = reader.ReadInt64();
                int tick = reader.ReadInt32();
                int mask = reader.ReadByte();
                if (id <= 0 || tick < 0 || mask > 15 || (mask & 1) == 0) return null;
                var holders = new Dictionary<int, string>();
                for (int slot = 0; slot < 4; ++slot)
                {
                    byte code = reader.ReadByte();
                    if (code == 0) continue;
                    if (code >= Targets.Length || (mask & (1 << slot)) == 0 ||
                        holders.ContainsValue(Targets[code])) return null;
                    holders.Add(slot, Targets[code]);
                }
                return new HandState(id, tick, mask, holders);
            }
        }
    }
}
