using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public enum SessionStage { Door, Playing, Results }

    // The rules already order true highlights and supply a neutral fallback.
    // No reroll and no speculative story on the results screen.
    public sealed class RoundSummary
    {
        public readonly int Ticks, Points, Delivered, Total, Need, Returns, Drops, ExtraTicks;
        public readonly bool Passed, Recordable;
        public readonly string Story;
        public string BonusNotice
        {
            get { return ExtraTicks == 0 ? "" : "本班补时 " + ExtraTicks / Round.TicksPerSecond + " 秒 · 不计纪录"; }
        }

        internal RoundSummary(Snapshot final, int returns, int drops)
        {
            Ticks = final.Tick;
            ExtraTicks = final.ExtraTicks;
            Points = final.Points;
            Delivered = final.Delivered.Count;
            Total = final.Total;
            Need = final.Need;
            Passed = final.Passed;
            Recordable = final.Recordable;
            Story = final.Story;
            Returns = returns;
            Drops = drops;
        }
    }

    // Owned by the room, not by a scene redraw. It owns neither a second clock
    // nor a save path. A host and solo player both advance the B2 simulation.
    public sealed class LocalSession
    {
        private readonly Deck deck;
        private long lastRound;
        private int returns, drops;

        public SessionStage Stage { get; private set; }
        public bool Paused { get; private set; }
        public Shift Shift { get; private set; }
        public OfficeSimulation Simulation { get; private set; }
        public RoundSummary Summary { get; private set; }

        public LocalSession(Deck deck)
        {
            if (deck == null) throw new ArgumentNullException("deck");
            this.deck = deck;
        }

        internal bool Uses(Roster content, bool towerMode = false) { return deck.Uses(content, towerMode); }

        public Shift Open(int players = 1)
        {
            if (Stage != SessionStage.Door) return Stage == SessionStage.Playing ? Shift : null;
            Begin(deck.Draw(players), checked(lastRound + 1));
            return Shift;
        }

        public void Rehearse()
        {
            if (deck.IsTower && Stage == SessionStage.Door)
                Begin(TowerPlan.StudioRehearsal(), checked(lastRound + 1));
        }

        public void Explore()
        {
            if (deck.IsTower && Stage == SessionStage.Door)
                Begin(TowerPlan.FreeExplore(), checked(lastRound + 1));
        }

        public void StartSlice()
        {
            if (deck.IsTower && Stage == SessionStage.Door)
                Begin(TowerPlan.VerticalSlice(), checked(lastRound + 1));
        }

        public void StartCampaign(int stage, int players = 1, CampaignLoadout[] carry = null)
        {
            if (deck.IsTower && Stage == SessionStage.Door)
            {
                Begin(TowerPlan.Campaign(stage, players), checked(lastRound + 1));
                if (Simulation != null && carry != null) Simulation.ApplyCampaignLoadout(carry);
            }
        }

        // Explicit host openings use the room's already confirmed selection.
        internal void Begin(Shift shift, long id)
        {
            if (Stage != SessionStage.Door || shift == null || (shift.Practice && !shift.IsCampaign && shift.Players != 1)) return;
            Simulation = OfficeSimulation.Open(shift, id);
            lastRound = Math.Max(lastRound, id);
            Shift = shift;
            Stage = SessionStage.Playing;
        }

        public Snapshot Tick(PlayerIntent[] intents, int[] disconnected = null)
        {
            if (Simulation == null) return null;
            if (Paused || Stage != SessionStage.Playing) return Simulation.Current;
            var state = Simulation.Tick(intents, disconnected);
            var pulse = Simulation.Effects.Pulse;
            if ((pulse.Flags & Cue.Return) != 0) ++returns;
            if ((pulse.Flags & Cue.Drop) != 0) ++drops;
            if (state.Finished)
            {
                Summary = new RoundSummary(state, returns, drops);
                Stage = SessionStage.Results;
            }
            return state;
        }

        public bool Pause()
        {
            if (Stage != SessionStage.Playing || Shift.Players != 1 || Paused) return false;
            Paused = true;
            return true;
        }

        public bool Resume()
        {
            if (!Paused) return false;
            Paused = false;
            return true;
        }

        public bool Rematch()
        {
            return Stage == SessionStage.Results && ReturnToLobby();
        }

        public bool ReturnToLobby()
        {
            if (Stage == SessionStage.Door) return false;
            Shift = null;
            Simulation = null;
            Summary = null;
            Paused = false;
            returns = drops = 0;
            Stage = SessionStage.Door;
            return true;
        }
    }
}
