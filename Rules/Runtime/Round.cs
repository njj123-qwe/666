using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    public sealed class Round
    {
        public const int TicksPerSecond = 50;
        public const int DeliveryTicks = TicksPerSecond;
        public const int ClockOutTicks = TicksPerSecond;
        public const int VoteTicks = 3 * TicksPerSecond;
        public const int CooldownTicks = 5 * TicksPerSecond;
        public const int ReturnLockTicks = 2 * TicksPerSecond;
        public const int ReturnWalkTicks = 6 * TicksPerSecond;
        private static readonly ReadOnlyCollection<string> Empty = Array.AsReadOnly(new string[0]);
        private readonly long roundId;
        private readonly RoundClock clock;
        private readonly CartRisk risk;
        private readonly RoundEvents events;
        private readonly string[] ids;
        private readonly ExitMeter exit;
        private readonly Score score;
        private readonly Shift shift;
        private readonly Ownership ownership;
        private readonly RoundInput[] inputs;
        private readonly string[] slides;
        private readonly HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
        private ReadOnlyCollection<string> delivered = Empty, stamped = Empty;
        private int points;
        private Slip slip;

        // Tick zero is the untouched opening. Motion and inputs start at tick one.
        public Snapshot Current { get; private set; }

        // Impulses belong to one Step call. Rejected frames have no new launches.
        public string Slid(int slot)
        {
            return slot >= 0 && slot < slides.Length ? slides[slot] : null;
        }

        // The host can confirm a catch or bank only after the step has settled
        // ownership, recalls and stamps. No input or score path calls this.
        internal void RecordMotion(RoundEvents.Story story)
        {
            if (shift.Tower == null || story < RoundEvents.Story.WindStamp ||
                story > RoundEvents.Story.Catch || Current.Reason == RoundEnd.HostLeft) return;
            events.Record(story);
            if (events.Highlights != Current.Highlights) Current = Publish();
        }

        // Authoritative cross-floor transfer (e.g. 28F Atrium chute).
        // Unsolicited out-of-floor PassengerSamples remain rejected by ExitMeter.
        internal void RelocatePassenger(string id, int floor, double x, double y)
        {
            if (shift.Tower == null || Current.Finished || Current.Delivered.Contains(id)) return;
            exit.Relocate(id, floor, x, y);
        }

        public Round(Shift shift, long roundId) : this(shift, roundId, null) { }

        public Round(Shift shift, long roundId, SpawnPoint[] origins)
        {
            if (shift == null) throw new ArgumentNullException("shift");
            this.roundId = roundId;
            this.shift = shift;
            clock = new RoundClock(shift.Players, shift.Explore, shift.CustomQuota);
            risk = new CartRisk(shift.Gear);
            ids = shift.Ids;
            events = new RoundEvents(shift, ids);
            exit = new ExitMeter(ids, origins, shift.Tower != null ? shift.Tower.FloorCount : 4);
            if (origins != null && shift.Tower != null)
                for (int i = 0; i < ids.Length; ++i)
                    if (exit.FloorOf(ids[i]) != shift.Tower.Places[i].Floor)
                        throw new ArgumentException("Wrong floor", "origins");
            score = new Score(ids, clock.Opening.Need);
            ownership = new Ownership(ids);
            inputs = new RoundInput[shift.Players];
            slides = new string[shift.Players];
            Current = Publish();
        }

        public Snapshot Step(Frame frame)
        {
            Array.Clear(slides, 0, slides.Length);
            // Stale, skipped and repeated frames cannot consume time or replay actions.
            if (Current.Finished || frame == null || frame.RoundId != roundId || frame.Tick != clock.Tick + 1)
                return Current;
            stamped = Empty;
            slip = default(Slip);
            if (!clock.Begin(frame, ownership)) return Current = Publish();
            exit.Read(frame.Passengers);
            events.UpdateReturn(clock.Tick, exit);
            ApplyInputs(frame);

            // A stamp wins ties with the phone, slip, timeout and voluntary finish.
            Deliver(frame.ExitClosed);
            if (score.AllHome) points += 100;
            events.Resolve(clock.Tick, exit, stamped, ownership, inputs, score.AllHome);
            // A live phone can reclaim a passenger on precisely the release tick.
            // Publish an impulse only after both stamping and recall are decided.
            for (int i = 0; i < slides.Length; ++i)
                if (slides[i] != null && (events.Returns.ContainsKey(slides[i]) || stamped.Contains(slides[i])))
                    slides[i] = null;
            slip = risk.Step(frame.CartSpeed, frame.YawRadians, ownership.Occupant(0), ownership.Occupant(1));
            if (slip.DroppedId != null) ownership.Detach(slip.DroppedId);
            if (slip.SavedId != null) events.Record(RoundEvents.Story.Rescue);
            clock.Complete(score, inputs, events.MustRelease);
            return Current = Publish();
        }

        private bool CanSlide(RoundInput input)
        {
            if (shift.Tower == null || !ownership.CanSlide(input.Slot, input.Target)) return false;
            int index = Array.IndexOf(ids, input.Target);
            return Current.Progress[input.Target] == 0 && !exit.Locked(index) &&
                !double.IsNaN(exit.FromSpawn(index)) && !events.Returns.ContainsKey(input.Target);
        }

        private void ApplyInputs(Frame frame)
        {
            ownership.UpdateCart(frame.CartSpeed);
            for (int i = 0; i < inputs.Length; ++i) inputs[i] = new RoundInput(i);
            foreach (var input in frame.Inputs)
            {
                if (!clock.Connected.Contains(input.Slot)) continue;
                var local = input;
                // A stale or locked hand target must not discard a valid E or Q.
                if (input.Hand == HandAction.Slide && (frame.PlayerFloors == null || !CanSlide(input)))
                    local = input.WithoutHand();
                if (frame.PlayerFloors != null)
                {
                    if (input.Slot >= frame.PlayerFloors.Length) continue;
                    int floor = frame.PlayerFloors[input.Slot];
                    int maxFloor = shift.Tower != null ? shift.Tower.FloorCount : 4;
                    if (floor < 0 || floor >= maxFloor) continue;
                    bool cartHere = floor == frame.CartFloor && !frame.CartRiding;
                    bool onFloor = input.Target == "cart" ? cartHere : floor == exit.FloorOf(input.Target);
                    if (local.Hand == HandAction.Slide && !onFloor) local = local.WithoutHand();
                    if (input.Hand == HandAction.Grab && !onFloor ||
                        input.Hand == HandAction.Take && (!cartHere || !onFloor) ||
                        input.Hand == HandAction.Seat && (!cartHere || floor != exit.FloorOf(ownership.Held(input.Slot))))
                        continue;
                    if (local.InteractWith != null && floor != exit.FloorOf(Current.Incident.Target))
                        local.InteractWith = null;
                }
                inputs[input.Slot] = inputs[input.Slot].Merge(local);
            }
            changed.Clear();
            foreach (var input in inputs)
            {
                string held = ownership.Held(input.Slot);
                bool seated = false;
                switch (input.Hand)
                {
                    case HandAction.Grab:
                        if (!delivered.Contains(input.Target) && !changed.Contains(input.Target) &&
                            (shift.Tower == null || !Stamping(input.Target)) &&
                            !events.Locked(input.Target) && ownership.Grab(input.Slot, input.Target))
                        {
                            events.Caught(input.Target);
                            changed.Add(input.Target);
                        }
                        break;
                    case HandAction.Slide:
                        slides[input.Slot] = held;
                        goto case HandAction.Release;
                    case HandAction.Release:
                        ownership.Release(input.Slot);
                        if (held != null) changed.Add(held);
                        break;
                    case HandAction.Seat:
                        seated = ownership.Seat(input.Slot, input.Seat);
                        if (seated) changed.Add(held);
                        break;
                    case HandAction.Take:
                        int index = Array.IndexOf(ids, input.Target);
                        if (index >= 0 && !changed.Contains(input.Target) &&
                            ownership.Occupant(input.Seat) == input.Target &&
                            ownership.Take(input.Slot, input.Seat, exit.Locked(index)))
                            changed.Add(input.Target);
                        break;
                }
                events.Observe(input.Slot, held ?? ownership.Held(input.Slot), seated || slides[input.Slot] != null);
            }
        }

        private bool Stamping(string target)
        {
            int index = Array.IndexOf(ids, target);
            return index >= 0 && exit.Locked(index) && !events.Returns.ContainsKey(target);
        }

        private void Deliver(bool exitClosed)
        {
            List<string> now = null;
            int seated = 0;
            for (int i = 0; i < ids.Length; ++i)
            {
                if (!exit.Advance(i, exitClosed || events.Returns.ContainsKey(ids[i])) || !score.Stamp(ids[i])) continue;
                if (ownership.Occupant(0) == ids[i] || ownership.Occupant(1) == ids[i]) ++seated;
                ownership.Detach(ids[i]);
                if (now == null) now = new List<string>();
                now.Add(ids[i]);
                points += 100;
            }
            if (now == null) return;
            if (seated == 2)
            {
                points += 30;
                events.Record(RoundEvents.Story.Pair);
            }
            now.Sort(StringComparer.Ordinal);
            stamped = now.AsReadOnly();
            var history = new List<string>(delivered);
            history.AddRange(now);
            delivered = history.AsReadOnly();
        }

        private ReadOnlyDictionary<int, string> PublishHands()
        {
            if (Current != null)
            {
                bool same = true;
                for (int i = 0; i < shift.Players; ++i)
                {
                    string previous;
                    Current.Holders.TryGetValue(i, out previous);
                    if (previous != ownership.Held(i)) { same = false; break; }
                }
                if (same) return Current.Holders;
            }
            var hands = new Dictionary<int, string>();
            for (int i = 0; i < shift.Players; ++i)
                if (ownership.Held(i) != null) hands.Add(i, ownership.Held(i));
            return new ReadOnlyDictionary<int, string>(hands);
        }

        private Snapshot Publish()
        {
            string left = ownership.Occupant(0), right = ownership.Occupant(1);
            var seats = Current != null && Current.Seats[0] == left && Current.Seats[1] == right
                ? Current.Seats : Array.AsReadOnly(new[] { left, right });
            return new Snapshot(roundId, clock, points, score, shift, ownership.CanUnload, PublishHands(),
                seats, exit.Publish(), delivered, stamped, events, slip);
        }
    }
}
