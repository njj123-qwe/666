using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OffDuty.Rules
{
    // Each room owns one deck. Only opening the door calls Draw.
    public sealed class Deck
    {
        private readonly Roster roster;
        private readonly int seed;
        private readonly Random random;
        private readonly TowerDraw tower;
        private readonly bool soloPractice;
        public bool IsTower { get { return tower != null; } }
        private readonly List<string> remaining = new List<string>();
        private string previous = "";
        private string gears = "";

        public Deck(Roster roster, int seed) : this(roster, seed, false) { }

        private Deck(Roster roster, int seed, bool towerMode)
        {
            if (roster == null) throw new ArgumentNullException("roster");
            if (towerMode && !roster.Practice && roster.Revision != Roster.DefaultRevision)
            {
                // Custom record versions still require the original six valid shifts.
                var original = Roster.LoadOrPractice(roster.SourceCsv);
                if (original.Practice) roster = original;
            }
            this.roster = roster;
            this.seed = seed;
            random = new Random(seed);
            soloPractice = towerMode && roster.Practice;
            if (towerMode && !roster.Practice) tower = new TowerDraw(roster, random);
        }

        public static Deck ForTower(Roster roster, int seed)
        {
            return new Deck(roster, seed, true);
        }

        internal bool Uses(Roster content, bool towerMode = false)
        {
            return IsTower == towerMode && !roster.Practice && roster.Revision == content.Revision &&
                roster.SourceCsv == content.SourceCsv;
        }

        public Shift Draw(int players)
        {
            Quota.For(players);
            if (IsTower) return tower.Draw(players);
            if (soloPractice && players != 1) throw new InvalidOperationException("Practice is solo only");
            if (roster.Practice)
                return roster.Select("practice", "P", players, seed, remaining, previous, gears);
            if (remaining.Count == 0)
            {
                remaining.AddRange(roster.Keys);
                remaining.Sort(StringComparer.Ordinal);
            }

            var candidates = remaining.FindAll(key => CanPick(remaining, previous, key));
            string choice = candidates[random.Next(candidates.Count)];
            string gear = random.Next(2) == 0 ? "P" : "K";
            if (gears == "PP") gear = "K";
            if (gears == "KK") gear = "P";

            Shift shift = roster.Select(choice, gear, players, seed, remaining, previous, gears);
            remaining.Remove(choice);
            previous = shift.Hazard;
            gears = (gears.Length == 2 ? gears.Substring(1) : gears) + gear;
            return shift;
        }

        // Validate the recorded choice, never regenerate it or alter this room's state.
        public Shift Restore(string ticket)
        {
            if (IsTower) return TowerTicket.Read(ticket, tower.Revision);
            string[] fields = (ticket ?? "").Split('|');
            int savedSeed, players;
            if (fields.Length != 8 || fields[0] != roster.Revision ||
                !int.TryParse(fields[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out savedSeed) ||
                !int.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out players))
                throw new FormatException("Invalid ticket or revision");

            var bag = fields[2] == "" ? new List<string>() : new List<string>(fields[2].Split(','));
            string last = fields[3], history = fields[4], key = fields[5], gear = fields[6];
            if (roster.Practice)
            {
                if (soloPractice && players != 1) throw new FormatException("Practice is solo only");
                if (bag.Count != 0 || last != "" || history != "")
                    throw new FormatException("Practice ticket contains a draw");
            }
            else if (!ValidHistory(bag, last, history) || !bag.Contains(key) ||
                !CanPick(bag, last, key) || history == gear + gear)
                throw new FormatException("Impossible ticket");

            try
            {
                Shift result = roster.Select(key, gear, players, savedSeed, bag, last, history);
                if (result.Ticket != ticket) throw new FormatException("Noncanonical ticket");
                return result;
            }
            catch (ArgumentException error)
            {
                throw new FormatException("Invalid ticket selection", error);
            }
        }

        private bool ValidHistory(List<string> bag, string last, string history)
        {
            if (bag.Count == 0 || bag.Count > roster.Count) return false;
            var used = new List<string>(roster.Keys);
            for (int i = 0; i < bag.Count; ++i)
            {
                if (!used.Remove(bag[i])) return false;
                if (i > 0 && string.CompareOrdinal(bag[i - 1], bag[i]) >= 0) return false;
            }
            if (history.Length == 0) return used.Count == 0 && last == "";
            if (history.Length > 2 || (history.Length == 1 && used.Count != 1)) return false;
            foreach (char gear in history)
                if (gear != 'P' && gear != 'K') return false;
            if (!roster.Keys.Any(key => key.Substring(0, 1) == last)) return false;
            if (used.Count == 0) return true;

            // Reverse the consumed prefix. Its first card must match the recorded last event.
            string end = used.Find(key => key.Substring(0, 1) == last);
            return end != null && CanPick(used, "", end);
        }

        private static bool CanPick(List<string> bag, string previous, string key)
        {
            string hazard = key.Substring(0, 1);
            if (hazard == previous) return false;
            var rest = new List<string>(bag);
            return rest.Remove(key) && Roster.CanFinish(rest, hazard);
        }
    }
}
