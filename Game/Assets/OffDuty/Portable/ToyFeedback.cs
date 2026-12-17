using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public enum ToyCue { Launch, Belt, Fan, Sofa, Catch, Relay, WindStamp, BounceStamp }

    // Public, immutable edges carry identity and the ORIGINAL tick. A client
    // never has to guess a contact from an interpolated chair position.
    public struct ToyFeedback
    {
        public readonly ToyCue Kind;
        public readonly int Tick, Floor, Pad, SlideTick, Sender, Catcher;
        public readonly string Id;

        internal ToyFeedback(ToyCue kind, int tick, int floor, string id, int pad = -1,
            int slideTick = 0, int sender = -1, int catcher = -1)
        {
            Kind = kind;
            Tick = tick;
            Floor = floor;
            Id = id;
            Pad = pad;
            SlideTick = slideTick;
            Sender = sender;
            Catcher = catcher;
        }

        public string Caption
        {
            get
            {
                switch (Kind)
                {
                    case ToyCue.Belt: return "传送带搭了把手";
                    case ToyCue.Fan: return "呼！起风了";
                    case ToyCue.Sofa: return "噗！沙发回弹";
                    case ToyCue.Catch: return "队友接住了！";
                    case ToyCue.Relay: return "两个机关，接力！";
                    case ToyCue.WindStamp: return "顺风打卡！";
                    case ToyCue.BounceStamp: return "沙发弹进电梯！";
                    default: return "";
                }
            }
        }
    }

    public sealed class ToyReader
    {
        private readonly long round;
        private int through = -1;

        public ToyReader(long roundId) { round = roundId; }

        public void Read(OfficeEffects frame, int floor, Action<ToyFeedback> onEvent)
        {
            if (frame == null || frame.Tower == null || frame.RoundId != round || frame.Tick <= through) return;
            int previous = through;
            through = frame.Tick;
            if (onEvent == null) return;
            foreach (var item in frame.Tower.Feedback)
                if (item.Tick > previous && item.Floor == floor && (!frame.Finished ||
                    item.Kind == ToyCue.WindStamp || item.Kind == ToyCue.BounceStamp)) onEvent(item);
        }
    }

    // This state lives only inside OfficeSimulation. A route ends on pickup,
    // return or stopping outside the lift. Parking for a stamp keeps it alive.
    internal sealed class ToyJournal
    {
        private struct Trip
        {
            internal int Tick, Sender, Pad;
        }

        private readonly Trip[] trips;
        private readonly List<ToyFeedback> fresh = new List<ToyFeedback>();
        private readonly TowerLayout layout;
        private ReadOnlyCollection<ToyFeedback> recent = TowerState.NoFeedback;

        internal ToyJournal(TowerLayout layout, int count)
        {
            this.layout = layout;
            trips = new Trip[count];
        }

        private void Hit(ToyMotion motion, int floor, string id, Trip trip)
        {
            int pad = motion.HitPad;
            var kind = layout.For(floor).Toys[pad].Kind;
            var cue = kind == ToyKind.Belt ? ToyCue.Belt : kind == ToyKind.Fan ? ToyCue.Fan : ToyCue.Sofa;
            fresh.Add(new ToyFeedback(cue, motion.HitTick, floor, id, pad, trip.Tick,
                trip.Tick == 0 ? -1 : trip.Sender));
        }

        private void Rider(Round round, PassengerBody rider, ToyMotion motion, ref Trip trip)
        {
            var state = round.Current;
            if (rider.SlideTick == state.Tick)
                trip = new Trip { Tick = state.Tick, Sender = rider.SlideSlot, Pad = -1 };
            if (motion.HitTick == state.Tick && motion.HitPad >= 0)
            {
                Hit(motion, rider.Floor, rider.Id, trip);
                if (trip.Tick > 0 && trip.Pad >= 0 && trip.Pad != motion.HitPad)
                {
                    fresh.Add(new ToyFeedback(ToyCue.Relay, state.Tick, rider.Floor, rider.Id,
                        motion.HitPad, trip.Tick, trip.Sender));
                    round.RecordMotion(RoundEvents.Story.Relay);
                }
                trip.Pad = motion.HitPad;
            }
            if (trip.Tick == 0) return;
            if (trip.Pad >= 0 && state.Stamped.Contains(rider.Id))
            {
                var kind = layout.For(rider.Floor).Toys[trip.Pad].Kind;
                if (kind == ToyKind.Fan || kind == ToyKind.Sofa)
                {
                    bool wind = kind == ToyKind.Fan;
                    fresh.Add(new ToyFeedback(wind ? ToyCue.WindStamp : ToyCue.BounceStamp, state.Tick,
                        rider.Floor, rider.Id, trip.Pad, trip.Tick, trip.Sender));
                    round.RecordMotion(wind ? RoundEvents.Story.WindStamp : RoundEvents.Story.BounceStamp);
                }
            }
            if (!rider.OnChair || !rider.Rolling && state.Progress[rider.Id] == 0) trip = default(Trip);
        }

        internal ReadOnlyCollection<ToyFeedback> Collect(Round round, int visited, PassengerBody[] riders,
            PassengerMotion motion, CartBody cart, ToyMotion cartMotion, List<ChairAction> chairs)
        {
            int tick = round.Current.Tick;
            fresh.Clear();
            if (cartMotion.HitTick == tick && cartMotion.HitPad >= 0)
                Hit(cartMotion, cart.Floor, Reach.Handle, default(Trip));
            for (int i = 0; i < riders.Length; ++i)
                if ((visited & (1 << riders[i].Floor)) != 0)
                    Rider(round, riders[i], motion.Motion(i), ref trips[i]);
            if (chairs != null)
                foreach (var action in chairs)
                {
                    if (action.Catcher == action.Sender) continue;
                    bool caught = action.Catcher >= 0;
                    fresh.Add(new ToyFeedback(caught ? ToyCue.Catch : ToyCue.Launch, action.Tick,
                        action.Floor, action.Id, -1, action.SlideTick, action.Sender, action.Catcher));
                    if (caught) round.RecordMotion(RoundEvents.Story.Catch);
                }
            int first = 0;
            while (first < recent.Count && tick - recent[first].Tick >= OfficeEffects.KeepTicks) ++first;
            if (first == 0 && fresh.Count == 0) return recent;
            if (first == recent.Count && fresh.Count == 0) return recent = TowerState.NoFeedback;
            var copy = new List<ToyFeedback>(recent.Count - first + fresh.Count);
            for (int i = first; i < recent.Count; ++i) copy.Add(recent[i]);
            copy.AddRange(fresh);
            return recent = copy.AsReadOnly();
        }
    }
}
