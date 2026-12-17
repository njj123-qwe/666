using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Client = OffDuty.Desktop.Tests.C1ProcessCase.ClientProcess;

namespace OffDuty.Desktop.Tests
{
    // Transparent to game endpoints. Read each complete length-prefixed
    // message, including extended views. A failed transfer blocks following
    // bytes on that stream until its retry. Never edit or drop a TCP fragment.
    internal sealed class C2Cable : IDisposable
    {
        private sealed class Direction
        {
            private readonly NetworkStream source, destination;
            private readonly Queue<KeyValuePair<int, byte[]>> queue = new Queue<KeyValuePair<int, byte[]>>();
            private readonly int phase;
            private int tail;
            internal int Messages, Retries;

            internal Direction(TcpClient from, TcpClient to, int offset)
            {
                source = from.GetStream();
                destination = to.GetStream();
                phase = offset;
            }

            internal void Receive(int now, bool expected = false)
            {
                if (expected && !source.DataAvailable)
                {
                    var clock = Stopwatch.StartNew();
                    while (!source.DataAvailable && clock.ElapsedMilliseconds < 400) Thread.Yield();
                    Check.That(source.DataAvailable, "Missing local TCP frame at " + now);
                }
                while (source.DataAvailable)
                {
                    int prefix = source.ReadByte();
                    Check.That(prefix > 0, "Invalid TCP length");
                    int size = prefix;
                    int header = 1;
                    if (prefix == 254)
                    {
                        int lo = source.ReadByte(), hi = source.ReadByte();
                        size = lo | (hi << 8);
                        header = 3;
                    }
                    Check.That(size > 0 && size <= 2048, "Unexpected room frame size");
                    var packet = new byte[header + size];
                    packet[0] = (byte)prefix;
                    if (header == 3)
                    {
                        packet[1] = (byte)size;
                        packet[2] = (byte)(size >> 8);
                    }
                    for (int i = header; i < packet.Length;)
                    {
                        int n = source.Read(packet, i, packet.Length - i);
                        if (n <= 0) throw new Exception("Partial game message");
                        i += n;
                    }
                    if (now < 0)
                    {
                        // Lobby and setup are excluded from the gameplay clock.
                        destination.Write(packet, 0, packet.Length);
                        continue;
                    }
                    bool retry = (++Messages + phase) % 50 == 0;
                    if (retry) ++Retries;
                    tail = Math.Max(tail, now + 50 + (retry ? 100 : 0));
                    Check.That(queue.Count < 32, "Test queue overflow");
                    queue.Enqueue(new KeyValuePair<int, byte[]>(tail, packet));
                }
            }

            internal void Deliver(int now)
            {
                while (queue.Count > 0 && queue.Peek().Key <= now)
                {
                    byte[] data = queue.Dequeue().Value;
                    destination.Write(data, 0, data.Length);
                }
            }
        }

        private readonly TcpClient player, office;
        private readonly Direction up, down;
        internal readonly Client Process;
        internal bool Active { get; private set; }
        private bool closing;
        internal int Messages { get { return up.Messages + down.Messages; } }
        internal int Retries { get { return up.Retries + down.Retries; } }
        internal int Slot { get; private set; }

        internal C2Cable(int hostPort, int slot, int round, Action pumpLobby)
        {
            Slot = slot;
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                // The first four-person run waits for a late fourth player.
                bool slowJoin = round == 6 && slot == 3;
                Process = new Client(((IPEndPoint)listener.LocalEndpoint).Port, slot, false, true, slowJoin);
                var timer = Stopwatch.StartNew();
                while (!listener.Pending())
                {
                    Process.CheckLive();
                    pumpLobby();
                    Check.That(timer.ElapsedMilliseconds < 9000, "Guest failed to initialize");
                    Thread.Sleep(1);
                }
                player = listener.AcceptTcpClient();
                office = new TcpClient(AddressFamily.InterNetwork);
                office.Connect(IPAddress.Loopback, hostPort);
                foreach (var socket in new[] { player, office })
                {
                    socket.NoDelay = true;
                    socket.ReceiveTimeout = 1000;
                    socket.SendTimeout = 1000;
                }
                up = new Direction(player, office, (13 * slot + 3 * round) % 50);
                down = new Direction(office, player, (37 * slot + 7 * round) % 50);
                Active = true;
            }
            catch { Dispose(); throw; }
            finally { listener.Stop(); }
        }

        internal void Lobby()
        {
            Process.PumpLobby();
            up.Receive(-1);
            down.Receive(-1);
        }

        internal void ToGuest(int now)
        {
            if (Active) down.Deliver(now);
        }

        internal void FromGuest(int now)
        {
            if (Active) up.Receive(now);
        }

        internal void ToHost(int now)
        {
            if (Active || closing) up.Deliver(now);
        }

        internal void FromHost(int now)
        {
            if (Active) down.Receive(now, true);
        }

        internal void Disconnect(int now, bool deliberate)
        {
            Active = false;
            if (deliberate)
            {
                Process.Ask("leave");
                Process.Expect("ok");
                up.Receive(now, true);
                closing = true;
            }
            else
            {
                // Both private sockets vanish. Neither game sends a goodbye.
                player.Close();
                office.Close();
                Process.Ask("loss");
                Process.Expect("ok");
            }
        }

        public void Dispose()
        {
            if (player != null) player.Close();
            if (office != null) office.Close();
            if (Process != null) Process.Dispose();
        }
    }
}
