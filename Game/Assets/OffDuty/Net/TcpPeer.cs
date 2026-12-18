using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace OffDuty.Net
{
    // Single-threaded and polled by the caller. A missing peer, incomplete
    // packet or slow reader must never stall physics or create worker threads.
    internal sealed class TcpPeer : IDisposable
    {
        private readonly Socket socket;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly byte[] incoming;
        private readonly bool client;
        private readonly Queue<byte[]> outgoing = new Queue<byte[]>();
        private long receivedAt, sentAt = -1;
        private int received, sent;
        private bool connected;
        internal bool Closed { get; private set; }
        internal bool SaidGoodbye { get; private set; }
        internal readonly IPAddress RemoteAddress;
        internal int Slot;
        internal bool Ready;

        // The shorter active timeout starts at the blind door opening.
        // Rendering or waiting for the team in the lobby cannot consume it.
        internal void BeginPlay() { receivedAt = clock.ElapsedMilliseconds; }

        internal static bool Allowed(IPAddress ip)
        {
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            return b[0] == 127 || b[0] == 10 || (b[0] == 192 && b[1] == 168) ||
                (b[0] == 172 && b[1] >= 16 && b[1] <= 31);
        }

        // Cross-network peer / connect-target filter: rejects non-IPv4, 0.0.0.0/8,
        // multicast (224.0.0.0/4) and reserved/broadcast (240.0.0.0/4).
        internal static bool AllowedPeer(IPAddress ip, bool allowPublic)
        {
            if (!allowPublic) return Allowed(ip);
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            return b[0] != 0 && b[0] < 224;
        }

        // Host bind address filter: when allowPublic is true, also permits IPAddress.Any (0.0.0.0).
        internal static bool AllowedBind(IPAddress ip, bool allowPublic)
        {
            if (!allowPublic) return Allowed(ip);
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork) return false;
            return IPAddress.Any.Equals(ip) || AllowedPeer(ip, true);
        }

        internal TcpPeer(Socket socket, IPEndPoint target = null)
        {
            this.socket = socket;
            client = target != null;
            incoming = new byte[client ? Wire.ExtendedHeaderBytes + Wire.MaxView : Wire.FrameHeaderBytes + Wire.MaxBody];
            if (target != null) RemoteAddress = target.Address;
            else
            {
                try { RemoteAddress = ((IPEndPoint)socket.RemoteEndPoint).Address; }
                catch (SocketException) { }
            }
            try
            {
                socket.Blocking = false;
                socket.NoDelay = true;
                if (target != null) socket.Connect(target);
                connected = true;
            }
            catch (SocketException e)
            {
                if (target == null || !Pending(e)) Dispose();
            }
        }

        private static bool Pending(SocketException e)
        {
            return e.SocketErrorCode == SocketError.WouldBlock || e.SocketErrorCode == SocketError.InProgress ||
                e.SocketErrorCode == SocketError.AlreadyInProgress;
        }

        internal bool Queue(byte[] frame)
        {
            if (outgoing.Count >= 32) Dispose();
            if (Closed) return false;
            outgoing.Enqueue(frame);
            return true;
        }

        internal void Flush()
        {
            if (Closed || !connected) return;
            try
            {
                for (int i = 0; i < 16 && outgoing.Count > 0; ++i)
                {
                    var frame = outgoing.Peek();
                    int count = socket.Send(frame, sent, frame.Length - sent, SocketFlags.None);
                    if (count == 0) { Dispose(); return; }
                    sentAt = clock.ElapsedMilliseconds;
                    sent += count;
                    if (sent < frame.Length) return;
                    outgoing.Dequeue();
                    sent = 0;
                }
            }
            catch (SocketException e) { if (!Pending(e)) Dispose(); }
        }

        internal void Pump(Func<byte[], bool> accept, bool activePlayer = false)
        {
            if (Closed) return;
            long now = clock.ElapsedMilliseconds;
            // Active peers on the host time out in 1.3 s for timely handoff.
            // A joined guest tolerates a multi-second host stall before dropping.
            int timeout = activePlayer ? 1300 : client && Slot != 0 ? 6000 : 3000;
            try
            {
                if (!connected)
                {
                    if (socket.Poll(0, SelectMode.SelectError)) { Dispose(); return; }
                    if (!socket.Poll(0, SelectMode.SelectWrite))
                    {
                        if (now - receivedAt >= timeout) Dispose();
                        return;
                    }
                    connected = true;
                }
                // Each framed packet takes two Receive iterations (length prefix + body).
                // Allow draining up to 512 packets in one Pump after a multi-second stall.
                for (int i = 0; i < 1024 && socket.Poll(0, SelectMode.SelectRead); ++i)
                {
                    int prefix = received == 0 || incoming[0] != Wire.Extended ? Wire.FrameHeaderBytes : Wire.ExtendedHeaderBytes;
                    int size = received < prefix ? 0 : prefix == Wire.FrameHeaderBytes ? incoming[0] : incoming[1] | incoming[2] << 8;
                    int remaining = prefix + size - received;
                    int n = socket.Receive(incoming, received, remaining, SocketFlags.None);
                    if (n == 0 || incoming[0] == 0 || (incoming[0] > Wire.MaxBody &&
                        (!client || incoming[0] != Wire.Extended))) { Dispose(); return; }
                    received += n;
                    if (received == Wire.ExtendedHeaderBytes && prefix == Wire.ExtendedHeaderBytes)
                    {
                        int expected = incoming[1] | incoming[2] << 8;
                        if (expected <= Wire.MaxBody || expected > Wire.MaxView) { Dispose(); return; }
                    }
                    if (size == 0 || received < prefix + size) continue;
                    var body = new byte[size];
                    Buffer.BlockCopy(incoming, prefix, body, 0, size);
                    received = 0;
                    if (Slot != 0 && size == Wire.GoodbyeBodyBytes && body[0] == Wire.Goodbye)
                    {
                        SaidGoodbye = true;
                        Dispose();
                        return;
                    }
                    if (!accept(body)) { Dispose(); return; }
                    receivedAt = now;
                }
                // A delayed render callback can find a complete heartbeat
                // already waiting. Only complete, accepted messages count.
                if (now - receivedAt >= timeout) { Dispose(); return; }
                // A slow greeting may span several heartbeat periods. The
                // first outbound host packet still has to be admission.
                if (Slot != 0 && sentAt >= 0 && now - sentAt >= 500 && outgoing.Count == 0)
                    Queue(new byte[] { Wire.PulseBodyBytes, Wire.Pulse });
                Flush();
            }
            catch (SocketException e) { if (!Pending(e)) Dispose(); }
        }

        internal void Leave()
        {
            // Best effort, ordered after any final score. A broken or
            // congested link still falls back to the normal loss path.
            if (Slot != 0 && Queue(new byte[] { Wire.GoodbyeBodyBytes, Wire.Goodbye })) Flush();
            if (!Closed && connected)
            {
                try { socket.Shutdown(SocketShutdown.Send); }
                catch (SocketException) { }
            }
            Dispose();
        }

        public void Dispose()
        {
            if (Closed) return;
            Closed = true;
            socket.Close();
            outgoing.Clear();
        }
    }
}
