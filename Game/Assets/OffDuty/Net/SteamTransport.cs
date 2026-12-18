using System;
using System.Globalization;

namespace OffDuty.Net
{
    // 1.0 P2 Steam Lobby & Relay transport adapter implementing IRoomTransport.
    // Bridges Steamworks overlay invites with direct/SDR join URIs while falling back
    // cleanly to LAN/Cross-Net invite codes when steam_api64.dll is unavailable.
    public sealed class SteamLobbyTransport : IRoomTransport
    {
        public readonly ulong LobbyId;
        public readonly string FallbackInvite;
        public bool Closed { get; private set; }
        public string Endpoint
        {
            get
            {
                return SteamPlatform.IsActive && LobbyId != 0
                    ? string.Format(CultureInfo.InvariantCulture, "steam://joinlobby/{0}/{1}", SteamPlatform.AppId, LobbyId)
                    : (FallbackInvite ?? "");
            }
        }

        public SteamLobbyTransport(ulong lobbyId, string fallbackInvite)
        {
            LobbyId = lobbyId;
            FallbackInvite = fallbackInvite ?? "";
        }

        public bool InviteFriends()
        {
            if (Closed) return false;
            return SteamPlatform.OpenFriendInviteOverlay(LobbyId);
        }

        public void Pump(double elapsedSeconds)
        {
            if (Closed) return;
            SteamPlatform.RunCallbacks();
        }

        public void Dispose()
        {
            Closed = true;
        }
    }
}
