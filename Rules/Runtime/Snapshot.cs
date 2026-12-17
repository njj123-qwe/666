using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("OffDuty.Game")]

namespace OffDuty.Rules
{
    public enum RoundEnd { None, AllHome, Timeout, ClockOut, HostLeft }

    public struct IncidentState
    {
        public readonly string Hazard, Target;
        public readonly IncidentPhase Phase;
        public readonly Effect Effect;
        public readonly int StartTick, Elapsed, WarningRemaining;

        internal IncidentState(string hazard, string target, int start, int now, IncidentPhase phase, Effect effect)
        {
            Hazard = hazard;
            Target = target;
            StartTick = start;
            Phase = phase;
            Effect = effect;
            Elapsed = target == null ? 0 : now - start;
            WarningRemaining = phase == IncidentPhase.Warning ? Math.Max(0, Incident.WarningTicks - Elapsed) : 0;
        }

        internal IncidentState(Incident incident, string hazard, int tick, Effect effect, bool finished)
        {
            Target = incident.Target;
            Hazard = Target == null ? "" : hazard;
            StartTick = incident.StartTick;
            Elapsed = Target == null ? 0 : tick - StartTick;
            Phase = incident.Phase;
            Effect = effect;
            if (finished && (Phase == IncidentPhase.Warning || Phase == IncidentPhase.Active))
            {
                Phase = IncidentPhase.Done;
                Effect = Effect.None;
            }
            WarningRemaining = Phase == IncidentPhase.Warning ? Math.Max(0, Incident.WarningTicks - Elapsed) : 0;
        }
    }

    public struct ReturnState
    {
        public readonly int LockTicks;
        public readonly bool Walking;

        internal ReturnState(int lockTicks, bool walking)
        {
            LockTicks = lockTicks;
            Walking = walking;
        }
    }

    // All collections are frozen. Stamped contains only this tick's new deliveries.
    public sealed class Snapshot
    {
        public readonly long RoundId;
        public readonly int Tick, Remaining, Points, Need, Total;
        public readonly int ExtraTicks, HoldTicks, VoteRemaining, CooldownRemaining;
        public readonly ReadOnlyCollection<int> Connected;
        public readonly RoundEnd Reason;
        public readonly bool Passed, Recordable, MustRelease;
        // Parking gate only. A rider accruing a stamp still cannot be unloaded.
        public readonly bool CanUnload;
        public bool Finished { get { return Reason != RoundEnd.None; } }
        public readonly ReadOnlyDictionary<int, string> Holders;
        public readonly ReadOnlyCollection<string> Seats;
        public readonly ReadOnlyDictionary<string, int> Progress;
        public readonly ReadOnlyCollection<string> Delivered, Stamped;
        public readonly ReadOnlyCollection<string> Highlights;
        // Keep classic history ordering. In a tower, feature an earned trick
        // ahead of a generic incident, even if a remote view rebuilt the list.
        public string Story
        {
            get
            {
                for (int i = (int)RoundEvents.Story.WindStamp; i <= (int)RoundEvents.Story.Catch; ++i)
                    if (Highlights.Contains(RoundEvents.StoryText(i))) return RoundEvents.StoryText(i);
                return Highlights[0];
            }
        }
        public readonly IncidentState Incident;
        public readonly Slip Slip;
        public readonly ReadOnlyDictionary<string, ReturnState> Returns;

        // Only a completed, eligible result has a category. Neither a ticket
        // nor a reference to the original deck or shift enters the snapshot.
        private readonly string recordCategory;
        private static string Category(Shift shift)
        {
            // Sharing a leaderboard must not let a different itinerary claim this result.
            if (shift.Tower != null) return "tower|" + TowerTicket.Checksum(shift.Ticket);
            return shift.Revision + "|" + shift.Key + "|" + shift.Gear + "|" + shift.Players;
        }

        public bool Matches(Shift shift)
        {
            return Recordable && shift != null && shift.Recordable && recordCategory == Category(shift);
        }

        // A validated view of a remote game cannot be turned into a local
        // record. In particular it never contains a shift key or category.
        internal Snapshot(long roundId, int tick, int players, List<int> connected,
            int points, RoundEnd reason, int hold, int vote, int cooldown, bool mustRelease, bool canUnload,
            Dictionary<int, string> holders, string[] seats, Dictionary<string, int> progress,
            List<string> delivered, List<string> stamped, List<string> highlights,
            IncidentState incident, Slip slip, Dictionary<string, ReturnState> returns, int extraTicks = -1)
        {
            var opening = Quota.For(players);
            RoundId = roundId;
            Tick = tick;
            Connected = connected.AsReadOnly();
            ExtraTicks = extraTicks >= 0 ? extraTicks :
                connected.Count == 0 ? 0 : Quota.For(connected.Count).LimitTicks - opening.LimitTicks;
            Remaining = opening.LimitTicks + ExtraTicks - Tick;
            Total = opening.Total;
            Need = opening.Need;
            Points = points;
            Passed = delivered.Count >= Need && reason != RoundEnd.HostLeft;
            Reason = reason;
            HoldTicks = hold;
            VoteRemaining = vote;
            CooldownRemaining = cooldown;
            MustRelease = mustRelease;
            CanUnload = canUnload;
            Holders = new ReadOnlyDictionary<int, string>(holders);
            Seats = Array.AsReadOnly(seats);
            Progress = new ReadOnlyDictionary<string, int>(progress);
            Delivered = delivered.AsReadOnly();
            Stamped = stamped.AsReadOnly();
            Highlights = highlights.AsReadOnly();
            Incident = incident;
            Slip = slip;
            Returns = new ReadOnlyDictionary<string, ReturnState>(returns);
        }

        internal Snapshot(long roundId, RoundClock clock, int points,
            Score score, Shift shift, bool canUnload, ReadOnlyDictionary<int, string> holders,
            ReadOnlyCollection<string> seats,
            ReadOnlyDictionary<string, int> progress, ReadOnlyCollection<string> delivered,
            ReadOnlyCollection<string> stamped, RoundEvents events, Slip slip)
        {
            RoundId = roundId;
            Tick = clock.Tick;
            Remaining = clock.Remaining;
            ExtraTicks = clock.ExtraTicks;
            Connected = clock.Connected;
            Reason = clock.Reason;
            VoteRemaining = Finished ? 0 : clock.VoteRemaining;
            CooldownRemaining = Finished ? 0 : clock.CooldownRemaining;
            HoldTicks = Finished ? 0 : clock.HoldTicks;
            Points = points;
            Total = clock.Opening.Total;
            Need = clock.Opening.Need;
            Passed = score.Passed && Reason != RoundEnd.HostLeft;
            Recordable = Finished && Passed && shift.Recordable && ExtraTicks == 0;
            if (Recordable) recordCategory = Category(shift);
            Holders = holders;
            CanUnload = canUnload;
            Seats = seats;
            Progress = progress;
            Delivered = delivered;
            Stamped = stamped;
            Highlights = events.Highlights;
            Incident = events.Status(Tick, Reason);
            Returns = Finished ? RoundEvents.NoReturns : events.Returns;
            MustRelease = events.MustRelease && !Finished;
            Slip = slip;
        }
    }
}
