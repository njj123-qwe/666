using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    // One complete display sample. Never gives a guest a simulation or a
    // reference to a shift. Arrays are copies in original slot/spawn order.
    // An undiscovered guest rider is inactive with null Id and Floor -1.
    public sealed class RoomFrame
    {
        public readonly Snapshot State;
        public readonly OfficeEffects Effects;
        public readonly CartBody Cart;
        public readonly PlayerBody[] People;
        public readonly PassengerBody[] Riders;
        internal readonly int[] Acknowledged;
        internal readonly int TapMask, VoluntaryMask;

        internal static bool RideChanged(PlayerBody a, PlayerBody b)
        {
            return a.Floor != b.Floor || (a.RideTicks > 0) != (b.RideTicks > 0);
        }

        internal bool TowerChanged(RoomFrame previous)
        {
            if (Effects.Tower == null) return false;
            var feedback = Effects.Tower.Feedback;
            if (Effects.ChairActions.Count > 0 || feedback.Count != 0 && feedback[feedback.Count - 1].Tick == State.Tick ||
                State.Returns.Count != previous.State.Returns.Count || Cart.Riding != previous.Cart.Riding ||
                Cart.Floor != previous.Cart.Floor) return true;
            for (int i = 0; i < People.Length; ++i)
                if (RideChanged(People[i], previous.People[i]) ||
                    !string.Equals(People[i].LiftReason ?? "", previous.People[i].LiftReason ?? "")) return true;
            for (int i = 0; i < Riders.Length; ++i)
                if (Riders[i].Floor != previous.Riders[i].Floor) return true;
            var nowShow = Effects.Showdown;
            var prevShow = previous.Effects.Showdown;
            if (nowShow != null && prevShow != null &&
                (nowShow.BigEvent != prevShow.BigEvent || nowShow.DirectorFloor != prevShow.DirectorFloor))
                return true;
            return false;
        }

        internal RoomFrame(OfficeSimulation sim, int voluntaryMask = 0)
        {
            VoluntaryMask = voluntaryMask;
            State = sim.Current;
            Effects = sim.Effects;
            Cart = sim.Cart;
            People = new PlayerBody[State.Total - 3];
            Riders = new PassengerBody[State.Total];
            for (int i = 0; i < People.Length; ++i)
            {
                People[i] = sim.Player(i);
                if (sim.TapMode(i)) TapMask |= 1 << i;
            }
            for (int i = 0; i < Riders.Length; ++i) Riders[i] = sim.Passenger(i);
        }

        internal RoomFrame(Snapshot state, OfficeEffects effects, CartBody cart, PlayerBody[] people,
            PassengerBody[] riders, int[] acknowledged, int tapMask, int voluntaryMask)
        {
            State = state;
            Effects = effects;
            Cart = cart;
            People = people;
            Riders = riders;
            Acknowledged = acknowledged;
            TapMask = tapMask;
            VoluntaryMask = voluntaryMask;
        }
    }
}
