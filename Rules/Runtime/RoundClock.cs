using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    // The opening roster fixes the quota. Only the time allowance changes on departure.
    internal sealed class RoundClock
    {
        internal readonly Quota Opening;
        private readonly bool explore;
        internal ReadOnlyCollection<int> Connected { get; private set; }
        internal int Tick { get; private set; }
        internal int ExtraTicks { get; private set; }
        internal int Remaining { get { return explore ? Opening.LimitTicks : Opening.LimitTicks + ExtraTicks - Tick; } }
        internal int HoldTicks { get; private set; }
        internal int VoteRemaining { get; private set; }
        internal int CooldownRemaining { get; private set; }
        internal RoundEnd Reason { get; private set; }

        internal RoundClock(int players, bool explore = false, Quota customQuota = null)
        {
            this.explore = explore;
            Opening = customQuota ?? Quota.For(players);
            var slots = new List<int>();
            for (int i = 0; i < players; ++i) slots.Add(i);
            Connected = slots.AsReadOnly();
        }

        internal bool Begin(Frame frame, Ownership ownership)
        {
            ++Tick;
            if (frame.Disconnected.Count == 0) return true;
            if (frame.Disconnected.Contains(0))
            {
                foreach (int slot in Connected) ownership.Release(slot);
                Connected = new List<int>().AsReadOnly();
                Reason = RoundEnd.HostLeft;
                return false;
            }
            var slots = new List<int>(Connected);
            foreach (int slot in frame.Disconnected)
                if (slots.Remove(slot)) ownership.Release(slot);
            Connected = slots.AsReadOnly();
            ExtraTicks = Quota.For(slots.Count).LimitTicks - Opening.LimitTicks;
            return true;
        }

        internal void Complete(Score score, RoundInput[] inputs, bool mustRelease)
        {
            if (explore)
            {
                // Free-explore mode never times out and never auto-ends on AllHome;
                // players may still voluntarily clock out at any green lift panel.
                var host = inputs[0];
                HoldTicks = score.Passed && !mustRelease && host.UseHeld && host.AtPanel ? HoldTicks + 1 : 0;
                if (HoldTicks >= Round.ClockOutTicks) { HoldTicks = 0; Reason = RoundEnd.ClockOut; }
                return;
            }
            if (score.AllHome) Reason = RoundEnd.AllHome;
            else if (Remaining <= 0) Reason = RoundEnd.Timeout;
            else if (VoteRemaining > 0)
            {
                if (Connected.Count <= 1)
                {
                    VoteRemaining = 0;
                    Reason = RoundEnd.ClockOut;
                    return;
                }
                for (int i = 1; i < inputs.Length; ++i)
                {
                    if (!inputs[i].Cancel) continue;
                    VoteRemaining = 0;
                    CooldownRemaining = Round.CooldownTicks;
                    return;
                }
                if (--VoteRemaining == 0) Reason = RoundEnd.ClockOut;
            }
            else
            {
                if (CooldownRemaining > 0) --CooldownRemaining;
                var host = inputs[0];
                HoldTicks = score.Passed && !mustRelease && CooldownRemaining == 0 && host.UseHeld && host.AtPanel
                    ? HoldTicks + 1 : 0;
                if (HoldTicks < Round.ClockOutTicks) return;
                HoldTicks = 0;
                if (Connected.Count <= 1) Reason = RoundEnd.ClockOut;
                else VoteRemaining = Round.VoteTicks;
            }
        }
    }
}
