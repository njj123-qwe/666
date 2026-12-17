using OffDuty.Rules;
using System.Text;
using UnityEngine;

namespace OffDuty.Game
{
    public static class ShiftSource
    {
        internal static string Read(TextAsset source)
        {
            if (!source) return null;
            // Preserve the actual UTF-8 bytes for the same strict hash as Windows.
            try { return new UTF8Encoding(false, true).GetString(source.bytes); }
            catch (DecoderFallbackException) { return null; }
        }

        public static Roster Load(TextAsset source)
        {
            // Only a solo room may consume the safe fallback. The build checks
            // and LAN handshake use Roster.Parse and stay strict.
            return Roster.LoadOrPractice(Read(source));
        }
    }
}
