using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace OffDuty.Net
{
    public struct VoiceFrame
    {
        public int Slot;
        public ushort Sequence;
        public short[] Samples; // 320 samples @ 16 kHz mono
    }

    public struct CrewProfile
    {
        public byte Headgear;
        public byte Perk;
        public byte CartSkin;
        public string Name;
        public bool Valid;
    }

    // Non-blocking UDP sidecar relay for real-time 3D proximity voice chat.
    // Shares the host's IP:Port in the independent UDP port space with passcode-token
    // authentication, keeping zero interference with the authoritative TCP Wire v3/v8 stream.
    public sealed class VoiceRelay : IDisposable
    {
        private readonly Socket socket;
        private readonly bool isHost;
        private readonly byte[] token;
        private readonly IPEndPoint hostEndpoint;
        private readonly IPEndPoint[] peerEndpoints = new IPEndPoint[4];
        private readonly long[] peerSeenMs = new long[4];
        private readonly CrewProfile[] profiles = new CrewProfile[4];
        private readonly Queue<VoiceFrame> incoming = new Queue<VoiceFrame>();
        private readonly byte[] recvBuf = new byte[VoiceCodec.MaxPacketBytes + 16];
        private readonly byte[] sendBuf = new byte[VoiceCodec.MaxPacketBytes];
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly object gate = new object();
        private ushort txSeq;
        private long lastPingMs;
        private bool disposed;

        public bool Available { get { return socket != null && !disposed; } }
        public int Port { get; private set; }
        public int LocalSlot { get; private set; }

        private VoiceRelay(bool host, IPAddress address, int port, int localSlot, byte[] passcodeToken)
        {
            isHost = host;
            LocalSlot = localSlot;
            token = passcodeToken != null && passcodeToken.Length == Wire.PasscodeTokenBytes
                ? passcodeToken : InviteCode.HashPasscode("", Wire.TowerProtocol);
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Blocking = false;
                // Disable Windows UDP SIO_UDP_CONNRESET ICMP port-unreachable socket exceptions.
                try { socket.IOControl(unchecked((int)0x9800000C), new byte[] { 0 }, null); }
                catch { }
                if (host)
                {
                    socket.Bind(new IPEndPoint(address, port));
                    Port = ((IPEndPoint)socket.LocalEndPoint).Port;
                }
                else
                {
                    socket.Bind(new IPEndPoint(IPAddress.IsLoopback(address) ? IPAddress.Loopback : IPAddress.Any, 0));
                    Port = ((IPEndPoint)socket.LocalEndPoint).Port;
                    hostEndpoint = new IPEndPoint(address, port);
                    SendHelloPing();
                }
            }
            catch
            {
                if (socket != null) { try { socket.Close(); } catch { } socket = null; }
            }
        }

        public static VoiceRelay Host(IPAddress address, int port, string passcode = "")
        {
            byte[] hash = InviteCode.HashPasscode(passcode, Wire.TowerProtocol);
            return new VoiceRelay(true, address, port, 0, hash);
        }

        public static VoiceRelay Join(IPAddress hostAddress, int hostPort, int slot, string passcode = "")
        {
            byte[] hash = InviteCode.HashPasscode(passcode, Wire.TowerProtocol);
            return new VoiceRelay(false, hostAddress, hostPort, slot, hash);
        }

        public void SetLocalSlot(int slot)
        {
            if (slot >= 0 && slot < 4) LocalSlot = slot;
        }

        public CrewProfile Profile(int slot)
        {
            lock (gate)
            {
                return slot >= 0 && slot < 4 ? profiles[slot] : default(CrewProfile);
            }
        }

        private int BuildProfilePacket(byte[] buf, int slot, CrewProfile prof)
        {
            WriteHeader(buf, slot, ++txSeq, 2);
            buf[16] = prof.Headgear;
            buf[17] = prof.Perk;
            buf[18] = prof.CartSkin;
            byte[] nameBytes = string.IsNullOrEmpty(prof.Name) ? new byte[0] : Encoding.UTF8.GetBytes(prof.Name);
            int nLen = Math.Min(24, nameBytes.Length);
            buf[19] = (byte)nLen;
            if (nLen > 0) Buffer.BlockCopy(nameBytes, 0, buf, 20, nLen);
            return 20 + nLen;
        }

        public bool BroadcastProfile(int slot, int headgear, int perk, int cartSkin, string name)
        {
            if (slot < 0 || slot >= 4) return false;
            var prof = new CrewProfile
            {
                Headgear = (byte)Math.Max(0, Math.Min(15, headgear)),
                Perk = (byte)Math.Max(0, Math.Min(15, perk)),
                CartSkin = (byte)Math.Max(0, Math.Min(15, cartSkin)),
                Name = string.IsNullOrEmpty(name) ? "" : (name.Length > 16 ? name.Substring(0, 16) : name),
                Valid = true
            };
            lock (gate)
            {
                profiles[slot] = prof;
                if (!Available) return false;
                int total = BuildProfilePacket(sendBuf, slot, prof);
                if (isHost)
                {
                    long now = clock.ElapsedMilliseconds;
                    for (int i = 1; i < 4; ++i)
                    {
                        if (peerEndpoints[i] == null || now - peerSeenMs[i] > 12000) continue;
                        try { socket.SendTo(sendBuf, total, SocketFlags.None, peerEndpoints[i]); }
                        catch (SocketException) { }
                    }
                    return true;
                }
                if (hostEndpoint == null) return false;
                try { socket.SendTo(sendBuf, total, SocketFlags.None, hostEndpoint); return true; }
                catch (SocketException) { return false; }
            }
        }

        private void WriteHeader(byte[] buf, int slot, ushort seq, byte flags)
        {
            buf[0] = (byte)'O'; buf[1] = (byte)'D'; buf[2] = (byte)'V'; buf[3] = (byte)'C';
            Buffer.BlockCopy(token, 0, buf, 4, Wire.PasscodeTokenBytes);
            buf[12] = (byte)slot;
            buf[13] = (byte)(seq & 0xFF);
            buf[14] = (byte)((seq >> 8) & 0xFF);
            buf[15] = flags;
        }

        private bool VerifyHeader(byte[] buf, int len, out int slot, out ushort seq, out byte flags)
        {
            slot = -1; seq = 0; flags = 0;
            if (len < VoiceCodec.PacketHeaderBytes) return false;
            if (buf[0] != 'O' || buf[1] != 'D' || buf[2] != 'V' || buf[3] != 'C') return false;
            int diff = 0;
            for (int i = 0; i < Wire.PasscodeTokenBytes; ++i) diff |= buf[4 + i] ^ token[i];
            if (diff != 0) return false;
            slot = buf[12];
            if (slot < 0 || slot >= 4) return false;
            seq = (ushort)(buf[13] | (buf[14] << 8));
            flags = buf[15];
            return true;
        }

        private void SendHelloPing()
        {
            if (!Available || isHost || hostEndpoint == null) return;
            lastPingMs = clock.ElapsedMilliseconds;
            var ping = new byte[VoiceCodec.PacketHeaderBytes];
            WriteHeader(ping, LocalSlot, 0, 0);
            try { socket.SendTo(ping, ping.Length, SocketFlags.None, hostEndpoint); }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }

        public bool SendSpeech(short[] pcm16k, int offset = 0)
        {
            if (!Available || pcm16k == null || offset + VoiceCodec.FrameSamples > pcm16k.Length) return false;
            lock (gate)
            {
                if (!Available) return false;
                ushort seq = ++txSeq;
                WriteHeader(sendBuf, LocalSlot, seq, 1);
                int encoded = VoiceCodec.EncodeFrame(pcm16k, offset, sendBuf, VoiceCodec.PacketHeaderBytes);
                if (encoded <= 0) return false;
                int total = VoiceCodec.PacketHeaderBytes + encoded;
                if (isHost)
                {
                    long now = clock.ElapsedMilliseconds;
                    for (int i = 1; i < 4; ++i)
                    {
                        if (peerEndpoints[i] == null || now - peerSeenMs[i] > 12000) continue;
                        try { socket.SendTo(sendBuf, total, SocketFlags.None, peerEndpoints[i]); }
                        catch (SocketException) { }
                    }
                    return true;
                }
                if (hostEndpoint == null) return false;
                try { socket.SendTo(sendBuf, total, SocketFlags.None, hostEndpoint); return true; }
                catch (SocketException) { return false; }
            }
        }

        public void Pump()
        {
            if (!Available) return;
            lock (gate)
            {
                if (!Available) return;
                long now = clock.ElapsedMilliseconds;
                if (!isHost && now - lastPingMs >= 2000) SendHelloPing();
                for (int iter = 0; iter < 32; ++iter)
                {
                    int n;
                    EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    try
                    {
                        if (!socket.Poll(0, SelectMode.SelectRead)) break;
                        n = socket.ReceiveFrom(recvBuf, 0, recvBuf.Length, SocketFlags.None, ref remote);
                    }
                    catch (SocketException) { break; }
                    catch (ObjectDisposedException) { break; }

                    int slot;
                    ushort seq;
                    byte flags;
                    if (!VerifyHeader(recvBuf, n, out slot, out seq, out flags)) continue;
                    var ipEnd = remote as IPEndPoint;
                    if (isHost && slot > 0 && slot < 4 && ipEnd != null)
                    {
                        bool freshPeer = peerEndpoints[slot] == null || !peerEndpoints[slot].Equals(ipEnd);
                        peerEndpoints[slot] = ipEnd;
                        peerSeenMs[slot] = now;
                        if (freshPeer)
                        {
                            // Push all cached crew profiles (Host + existing teammates) to the newly registered peer!
                            for (int p = 0; p < 4; ++p)
                            {
                                if (!profiles[p].Valid) continue;
                                int pLen = BuildProfilePacket(sendBuf, p, profiles[p]);
                                try { socket.SendTo(sendBuf, pLen, SocketFlags.None, ipEnd); }
                                catch (SocketException) { }
                            }
                        }
                    }
                    if (flags == 2 && n >= 20)
                    {
                        int nLen = Math.Min(24, Math.Min(recvBuf[19], n - 20));
                        string nm = nLen > 0 ? Encoding.UTF8.GetString(recvBuf, 20, nLen) : "";
                        profiles[slot] = new CrewProfile
                        {
                            Headgear = recvBuf[16],
                            Perk = recvBuf[17],
                            CartSkin = recvBuf[18],
                            Name = nm,
                            Valid = true
                        };
                        if (isHost)
                        {
                            for (int i = 1; i < 4; ++i)
                            {
                                if (i == slot || peerEndpoints[i] == null || now - peerSeenMs[i] > 12000) continue;
                                try { socket.SendTo(recvBuf, n, SocketFlags.None, peerEndpoints[i]); }
                                catch (SocketException) { }
                            }
                        }
                        continue;
                    }
                    if ((flags & 1) == 0 || n < VoiceCodec.PacketHeaderBytes + 3) continue;

                    // Host relays received voice packets to all other active peers.
                    if (isHost)
                    {
                        for (int i = 1; i < 4; ++i)
                        {
                            if (i == slot || peerEndpoints[i] == null || now - peerSeenMs[i] > 12000) continue;
                            try { socket.SendTo(recvBuf, n, SocketFlags.None, peerEndpoints[i]); }
                            catch (SocketException) { }
                        }
                    }

                    if (slot == LocalSlot) continue;
                    var pcm = new short[VoiceCodec.FrameSamples];
                    if (VoiceCodec.DecodeFrame(recvBuf, VoiceCodec.PacketHeaderBytes, n - VoiceCodec.PacketHeaderBytes, pcm, 0) > 0)
                    {
                        while (incoming.Count >= 24) incoming.Dequeue();
                        incoming.Enqueue(new VoiceFrame { Slot = slot, Sequence = seq, Samples = pcm });
                    }
                }
            }
        }

        public bool TryDequeue(out VoiceFrame frame)
        {
            lock (gate)
            {
                if (incoming.Count > 0) { frame = incoming.Dequeue(); return true; }
            }
            frame = default(VoiceFrame);
            return false;
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                if (socket != null) { try { socket.Close(); } catch { } }
                incoming.Clear();
            }
        }
    }
}
