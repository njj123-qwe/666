using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    internal sealed class RoundEvents
    {
        // Keep the five original wire indices stable for the classic room.
        internal enum Story { LastStamp, Returned, Rescue, Chairs, Pair, WindStamp, BounceStamp, Relay, Catch }
        private static readonly string[] Text = {
            "最后一刻盖章", "收到后跑回工位", "小叶扶住一人", "椅子让路", "一次送达两位",
            "顺风打卡，头发乱了", "沙发一弹，准点下班", "两个机关接力送人", "队友半路接住了"
        };
        internal static int StoryIndex(string text) { return Array.IndexOf(Text, text); }
        internal static string StoryText(int index) { return Text[index]; }
        private readonly bool[] seen = new bool[Text.Length];
        internal static readonly ReadOnlyDictionary<string, ReturnState> NoReturns =
            new ReadOnlyDictionary<string, ReturnState>(new Dictionary<string, ReturnState>());
        private readonly Incident incident;
        private readonly string hazard;
        private readonly string[] ids, carried;
        private readonly bool[] sent, wasHeld;
        private readonly bool tower;
        private Effect effect;
        private int returnStart;
        internal ReadOnlyDictionary<string, ReturnState> Returns { get; private set; }
        internal ReadOnlyCollection<string> Highlights { get; private set; }
        internal bool MustRelease { get; private set; }

        internal RoundEvents(Shift shift, string[] ids)
        {
            this.ids = ids;
            tower = shift.Tower != null;
            hazard = shift.Hazard;
            incident = new Incident(hazard);
            carried = new string[shift.Players];
            sent = new bool[shift.Players];
            wasHeld = new bool[shift.Players];
            Returns = NoReturns;
            Highlights = Array.AsReadOnly(new[] { "本班 " + ids.Length + " 人" });
        }

        // Keep the hand that crossed the line even if released in this step.
        // Wait until stamps are final before starting any incident.
        internal void Observe(int slot, string held, bool seatedOrSlid)
        {
            carried[slot] = held;
            sent[slot] = seatedOrSlid;
        }

        // Story order reflects the result screen's priority, not arrival time.
        internal void Record(Story story)
        {
            if (seen[(int)story]) return;
            seen[(int)story] = true;
            var history = new List<string>();
            for (int i = 0; i < seen.Length; ++i)
                if (seen[i]) history.Add(Text[i]);
            Highlights = history.AsReadOnly();
        }

        internal void UpdateReturn(int tick, ExitMeter exit)
        {
            if (Returns.Count == 0) return;
            SetReturn(tick, exit, Returns[incident.Target].Walking);
        }

        private void SetReturn(int tick, ExitMeter exit, bool wasWalking)
        {
            int elapsed = tick - returnStart;
            string id = incident.Target;
            bool home = exit.FromSpawn(Array.IndexOf(ids, id)) <= (tower ? 1e-6 : .5);
            // The longest tower detours outlast the classic six-second walk.
            // Only the first two seconds lock the returning passenger.
            bool walking = wasWalking && !home && (tower || elapsed < Round.ReturnWalkTicks);
            int locked = Math.Max(0, Round.ReturnLockTicks - elapsed);
            ReturnState previous;
            if (Returns.TryGetValue(id, out previous) &&
                previous.Walking == walking && previous.LockTicks == locked && walking) return;
            Returns = walking || locked > 0
                ? new ReadOnlyDictionary<string, ReturnState>(new Dictionary<string, ReturnState>
                    { { id, new ReturnState(locked, walking) } })
                : NoReturns;
        }

        internal bool Locked(string id)
        {
            ReturnState state;
            return id != null && Returns.TryGetValue(id, out state) && state.LockTicks > 0;
        }

        internal void Caught(string id)
        {
            if (Returns.ContainsKey(id)) Returns = NoReturns;
        }

        private void StartIfEligible(int tick, ExitMeter exit)
        {
            for (int slot = 0; slot < carried.Length && incident.Phase == IncidentPhase.Idle; ++slot)
            {
                int index = Array.IndexOf(ids, carried[slot]);
                if (index >= 0)
                    incident.TryStart(tick, ids[index], exit.FromSpawn(index), sent[slot],
                        sent[slot] || exit.MovedByHand(index));
            }
        }

        private void Advance(int tick, bool stamped, RoundInput[] inputs)
        {
            if (!inputs[0].UseHeld) MustRelease = false;
            bool interact = false, host = false;
            string target = hazard == "T" ? RoundInput.Train : incident.Target;
            foreach (var input in inputs)
            {
                if (input.UseHeld && !wasHeld[input.Slot] && target != null && target == input.InteractWith)
                {
                    interact = true;
                    if (input.Slot == 0) host = true;
                }
                wasHeld[input.Slot] = input.UseHeld;
            }
            effect = incident.Advance(tick, stamped, interact);
            if (host && effect == Effect.Cancelled) MustRelease = true;
        }

        internal void Resolve(int tick, ExitMeter exit, ReadOnlyCollection<string> stamped,
            Ownership ownership, RoundInput[] inputs, bool allHome)
        {
            bool callerDelivered = hazard == "M" && incident.Phase == IncidentPhase.Warning &&
                stamped.Contains(incident.Target);
            if (callerDelivered && tick - incident.StartTick >= Incident.WarningTicks - Round.TicksPerSecond)
                Record(Story.LastStamp);
            if (allHome)
            {
                effect = callerDelivered ? incident.Advance(tick, true, false) : Effect.None;
                return;
            }
            StartIfEligible(tick, exit);
            Advance(tick, stamped.Contains(incident.Target), inputs);
            if (hazard == "T" && effect == Effect.Cancelled) Record(Story.Chairs);
            if (effect == Effect.Return)
            {
                string id = incident.Target;
                ownership.Detach(id);
                exit.Advance(Array.IndexOf(ids, id), true);
                returnStart = tick;
                SetReturn(tick, exit, true);
                Record(Story.Returned);
            }
        }

        internal IncidentState Status(int tick, RoundEnd reason)
        {
            return new IncidentState(incident, hazard, tick,
                reason == RoundEnd.HostLeft ? Effect.None : effect, reason != RoundEnd.None);
        }
    }
}
