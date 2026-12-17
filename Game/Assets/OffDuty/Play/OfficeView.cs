using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Game
{
    // One source of poses for all Unity visuals. A guest has no simulation.
    internal sealed class OfficeView
    {
        private readonly OfficeSimulation local;
        private readonly LanRoom room;

        internal OfficeView(OfficeSimulation local, LanRoom room)
        {
            this.local = local;
            this.room = room;
        }

        internal int Slot => room?.Slot ?? 0;
        internal LanRoom Room => room;
        internal bool Online => room != null;
        internal Snapshot Current => room == null ? local.Current : room.Frame.State;
        internal OfficeEffects Effects => room == null ? local.Effects : room.Frame.Effects;
        internal CartBody Cart => room == null ? local.Cart : room.View.Cart;
        internal PlayerBody Player(int slot) => room == null ? local.Player(slot) : room.View.People[slot];
        internal PassengerBody Passenger(int index) => room == null ? local.Passenger(index) : room.View.Riders[index];
    }
}
