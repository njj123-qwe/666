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
        internal const byte View = 8, Goodbye = 9, Extended = 254;
        internal const byte TowerView = 10, TowerInput = 11, TowerRoom = 12, TowerReady = 13, TowerHands = 14;
        internal const byte ClassicProtocol = 3, TowerProtocol = 8;
        internal const int FrameHeaderBytes = 1, ExtendedHeaderBytes = 3;
        internal const int PulseBodyBytes = 1, GoodbyeBodyBytes = 1, RefusedBodyBytes = 2, ReadyBodyBytes = 2, RoomBodyBytes = 4;
        internal const int HelloHeaderBytes = 2, ContentHashBytes = 64, PasscodeTokenBytes = 8, MaxRevisionBytes = 32;
        internal const int HelloFixedBytes = HelloHeaderBytes + ContentHashBytes;
        internal const int TowerHelloFixedBytes = HelloFixedBytes + PasscodeTokenBytes;
        internal const int MinHelloBodyBytes = HelloFixedBytes + 1;
        internal const int MinTowerHelloBodyBytes = TowerHelloFixedBytes + 1;
        internal const int MaxClassicHelloBodyBytes = HelloFixedBytes + MaxRevisionBytes;
        internal const int MaxTowerHelloBodyBytes = TowerHelloFixedBytes + MaxRevisionBytes;
        internal const int MaxBody = MaxTowerHelloBodyBytes;
        internal const int ClassicInputBodyBytes = 46, TowerInputBodyBytes = 50, HandsBodyBytes = 18;
        internal const int MaxView = 4096;
        private static readonly byte[] ZeroPasscodeToken = new byte[PasscodeTokenBytes];
        internal static byte Protocol(Session content) { return content.IsTower ? TowerProtocol : ClassicProtocol; }
        internal static readonly string[] Targets = { null, "cart", "A", "B", "C", "D", "E", "N1", "N2", "N3" };

        internal static byte[] Greeting(Session content, string passcode = "")
        {
            byte protocol = Protocol(content);
            byte[] data = Encoding.ASCII.GetBytes(content.Revision + content.ContentHash);
            int tokenBytes = content.IsTower ? PasscodeTokenBytes : 0;
            var packet = new byte[FrameHeaderBytes + HelloHeaderBytes + data.Length + tokenBytes];
            packet[0] = (byte)(packet.Length - FrameHeaderBytes);
            packet[1] = Hello;
            packet[2] = protocol;
            data.CopyTo(packet, FrameHeaderBytes + HelloHeaderBytes);
            if (content.IsTower)
            {
                byte[] token = InviteCode.HashPasscode(passcode, protocol);
                Buffer.BlockCopy(token, 0, packet, FrameHeaderBytes + HelloHeaderBytes + data.Length, PasscodeTokenBytes);
            }
            return packet;
        }

        internal static bool Admit(Session lobby, byte[] body)
        {
            Refusal ignored;
            return Admit(lobby, body, null, out ignored);
        }

        internal static bool Admit(Session lobby, byte[] body, byte[] expectedPasscodeToken, out Refusal refusal)
        {
            refusal = Refusal.None;
            bool tower = lobby.IsTower;
            int fixedBytes = tower ? TowerHelloFixedBytes : HelloFixedBytes;
            int minBytes = tower ? MinTowerHelloBodyBytes : MinHelloBodyBytes;
            int maxBytes = tower ? MaxTowerHelloBodyBytes : MaxClassicHelloBodyBytes;
            if (body == null || body.Length < minBytes || body.Length > maxBytes ||
                body[0] != Hello || body[1] != Protocol(lobby))
            {
                refusal = lobby.Started ? Refusal.InProgress : lobby.Count >= 4 ? Refusal.Full : Refusal.Version;
                return false;
            }
            if (lobby.Started) { refusal = Refusal.InProgress; return false; }
            if (lobby.Count >= 4) { refusal = Refusal.Full; return false; }
            int revisionLength = body.Length - fixedBytes;
            string revision = Encoding.ASCII.GetString(body, HelloHeaderBytes, revisionLength);
            string hash = Encoding.ASCII.GetString(body, HelloHeaderBytes + revisionLength, ContentHashBytes);
            if (revision != lobby.Revision || hash != lobby.ContentHash)
            {
                refusal = Refusal.Version;
                return false;
            }
            if (tower)
            {
                byte[] expected = expectedPasscodeToken != null && expectedPasscodeToken.Length == PasscodeTokenBytes
                    ? expectedPasscodeToken : ZeroPasscodeToken;
                int offset = body.Length - PasscodeTokenBytes;
                int diff = 0;
                for (int i = 0; i < PasscodeTokenBytes; ++i)
                    diff |= body[offset + i] ^ expected[i];
                if (diff != 0)
                {
                    refusal = Refusal.Passcode;
                    return false;
                }
            }
            if (!lobby.Join(revision, hash))
            {
                refusal = lobby.Started ? Refusal.InProgress : lobby.Count >= 4 ? Refusal.Full : Refusal.Version;
                return false;
            }
            return true;
        }

        internal static byte[] Controls(PlayerIntent input, bool tower = false, int viewTick = 0)
        {
            // Neither slot nor target can be supplied on the wire.
            byte flags = (byte)((input.GrabPressed ? 1 : 0) | (input.GrabReleased ? 2 : 0) |
                (input.GrabHeld ? 4 : 0) | (input.TapMode ? 8 : 0) | (input.UseHeld ? 16 : 0) |
                (input.Brake ? 32 : 0) | (input.RecoverHeld ? 64 : 0) | (input.Cancel ? 128 : 0));
            int bodyLength = tower ? TowerInputBodyBytes : ClassicInputBodyBytes;
            var packet = new byte[FrameHeaderBytes + bodyLength];
            using (var writer = new BinaryWriter(new MemoryStream(packet)))
            {
                writer.Write((byte)bodyLength);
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
                    writer.Write((byte)(((int)input.Emote & 7) | (input.TossPressed ? 8 : 0) | (input.RerollPressed ? 16 : 0) | (input.DropPressed ? 32 : 0) | (input.GachaPressed ? 64 : 0)));
                }
            }
            return packet;
        }

        internal static bool ReadControls(byte[] body, int slot, out PlayerIntent input, bool tower = false)
        {
            input = default(PlayerIntent);
            int expected = tower ? TowerInputBodyBytes : ClassicInputBodyBytes;
            if (body.Length != expected || body[0] != (tower ? TowerInput : Input)) return false;
            using (var reader = new BinaryReader(new MemoryStream(body, 1, expected - 1)))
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
                    int extra = reader.ReadByte();
                    if (input.ViewTick > Quota.For(1).LimitTicks) return false;
                    input.LiftPressed = (edges & 1) != 0;
                    input.SlidePressed = (edges & 2) != 0;
                    input.Kit = (KitKeys)(edges >> 2);
                    input.Emote = (EmoteKind)(extra & 7);
                    input.TossPressed = (extra & 8) != 0;
                    input.RerollPressed = (extra & 16) != 0;
                    input.DropPressed = (extra & 32) != 0;
                    input.GachaPressed = (extra & 64) != 0;
                }
            }
            return HostBridge.Valid(input);
        }

        internal static byte[] Ownership(Snapshot state, bool tower = false)
        {
            var packet = new byte[FrameHeaderBytes + HandsBodyBytes];
            int mask = 0;
            foreach (int slot in state.Connected) mask |= 1 << slot;
            using (var writer = new BinaryWriter(new MemoryStream(packet)))
            {
                writer.Write((byte)HandsBodyBytes);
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
            if (body.Length != HandsBodyBytes || body[0] != (tower ? TowerHands : Hands)) return null;
            using (var reader = new BinaryReader(new MemoryStream(body, 1, HandsBodyBytes - 1)))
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
