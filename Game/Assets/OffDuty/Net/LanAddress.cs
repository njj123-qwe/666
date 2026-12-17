using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace OffDuty.Net
{
    public static class LanAddress
    {
        // Never resolve hostnames or accept the historical shorthand, hex
        // and octal formats that IPAddress.TryParse also understands.
        public static bool TryRead(string text, out IPEndPoint endpoint)
        {
            endpoint = null;
            if (string.IsNullOrEmpty(text) || text.Length > 64) return false;
            var parts = text.Trim().Split(':');
            IPAddress ip;
            int port;
            if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out ip) || ip.ToString() != parts[0] ||
                !TcpPeer.Allowed(ip) || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out port) ||
                port < 1 || port > 65535) return false;
            endpoint = new IPEndPoint(ip, port);
            return true;
        }

        // Reading interface addresses is local. No DNS, multicast or
        // connection probes. Ask the user to select if several NICs exist.
        public static IPAddress[] Local()
        {
            var addresses = new List<IPAddress>();
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var entry in adapter.GetIPProperties().UnicastAddresses)
                    {
                        var ip = entry.Address;
                        if (TcpPeer.Allowed(ip) && !IPAddress.IsLoopback(ip) && !addresses.Contains(ip))
                            addresses.Add(ip);
                    }
                }
            }
            catch (NetworkInformationException) { }
            catch (SocketException) { }
            catch (NotSupportedException) { }
            return addresses.ToArray();
        }
    }
}
