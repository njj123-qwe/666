using System;
using System.Security.Cryptography;
using System.Text;

namespace OffDuty.Net
{
    // Transport abstraction preparing multiplayer rooms for future Steam P2P
    // or relay backends alongside the built-in TCP LAN / cross-network transport.
    public interface IRoomTransport : IDisposable
    {
        bool Closed { get; }
        string Endpoint { get; }
        void Pump(double elapsedSeconds);
    }

    // Formats and parses shareable invite strings ("host:port" or "host:port#passcode")
    // and hashes optional room passcodes with SHA-256 before handshake transmission.
    public static class InviteCode
    {
        public const int MaxPasscodeLength = 8;

        public static string NormalizePasscode(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < raw.Length && sb.Length < MaxPasscodeLength; ++i)
            {
                char c = raw[i];
                if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                    sb.Append(char.ToUpperInvariant(c));
            }
            return sb.ToString();
        }

        public static string Format(string address, string passcode)
        {
            string clean = NormalizePasscode(passcode);
            return string.IsNullOrEmpty(clean) ? (address ?? "") : (address ?? "") + "#" + clean;
        }

        public static void Split(string invite, out string address, out string passcode)
        {
            if (string.IsNullOrEmpty(invite)) { address = ""; passcode = ""; return; }
            string trimmed = invite.Trim();
            int hash = trimmed.IndexOf('#');
            if (hash < 0)
            {
                address = trimmed;
                passcode = "";
                return;
            }
            address = trimmed.Substring(0, hash).Trim();
            passcode = NormalizePasscode(trimmed.Substring(hash + 1));
        }

        // 8-byte truncated SHA-256 digest of the room passcode + protocol salt.
        // Empty passcode hashes to an all-zero 8-byte token so open rooms keep zero friction.
        public static byte[] HashPasscode(string passcode, byte protocol)
        {
            var token = new byte[8];
            string clean = NormalizePasscode(passcode);
            if (clean.Length == 0) return token;
            using (var sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes("offduty-room-v" + protocol + ":" + clean));
                Array.Copy(digest, 0, token, 0, 8);
            }
            return token;
        }
    }
}
