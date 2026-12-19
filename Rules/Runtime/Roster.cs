using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OffDuty.Rules
{
    public sealed class Shift
    {
        private readonly string[] ids;
        public readonly string Key, Hazard, Gear, Revision, Ticket;
        public readonly TowerPlan Tower;
        public readonly int Players, CampaignStage;
        public readonly bool Practice, Explore, Slice;
        internal readonly Quota CustomQuota;
        public bool IsCampaign { get { return CampaignStage > 0; } }
        public bool Recordable { get { return !Practice; } }
        public string[] Ids { get { return (string[])ids.Clone(); } }

        internal Shift(string key, string slots, string gear, int players, string revision, bool practice, string ticket,
            TowerPlan tower = null, bool explore = false, int campaignStage = 0, bool slice = false, Quota customQuota = null)
        {
            var quota = customQuota ?? Quota.For(players);
            ids = new string[quota.Total];
            for (int i = 0; i < slots.Length && i < ids.Length; ++i) ids[i] = slots[i].ToString();
            for (int i = slots.Length; i < ids.Length; ++i) ids[i] = "N" + (i - slots.Length + 1);
            Key = key;
            Hazard = practice ? "" : key.Substring(0, 1);
            Gear = gear;
            Players = players;
            Revision = revision;
            Practice = practice;
            Explore = explore;
            Slice = slice;
            CustomQuota = customQuota;
            CampaignStage = campaignStage;
            Ticket = ticket;
            Tower = tower;
        }
    }

    public sealed class Roster
    {
        public const string DefaultRevision = "0.2";
        public const string TowerRevision = "0.9";
        private static readonly string[] Columns = { "key", "near", "west", "east", "north", "hazard" };
        // Published keys keep their meaning. Later revisions can introduce new keys.
        private static readonly Dictionary<string, string> ReleaseSlots = new Dictionary<string, string>
        {
            { "M1", "ABCD" }, { "M2", "ADEC" }, { "W1", "ABCE" },
            { "W2", "ADBC" }, { "T1", "ABCD" }, { "T2", "AECB" }
        };
        private readonly Dictionary<string, string> slots = new Dictionary<string, string>();
        // Keep the original text so a host can match its deck to the exact
        // bytes advertised to peers, including line endings, before drawing.
        internal readonly string SourceCsv;
        public readonly string Revision;
        public readonly ReadOnlyCollection<string> Keys;
        public int Count { get { return Keys.Count; } }
        public bool Practice { get { return Count == 0; } }

        private Roster(string revision, List<string> keys, string sourceCsv = null)
        {
            Revision = revision;
            Keys = keys.AsReadOnly();
            SourceCsv = sourceCsv;
        }

        public static Roster Parse(string csv)
        {
            return Parse(csv, DefaultRevision);
        }

        public static Roster LoadOrPractice(string csv, string revision = DefaultRevision)
        {
            try { return Parse(csv, revision); }
            catch (FormatException)
            {
                return new Roster(ValidRevision(revision) ? revision : DefaultRevision, new List<string>());
            }
        }

        internal static bool ValidRevision(string revision)
        {
            return !string.IsNullOrEmpty(revision) && Regex.IsMatch(revision, @"\A[A-Za-z0-9][A-Za-z0-9_.-]*\z");
        }

        public static Roster Parse(string csv, string revision)
        {
            if (!ValidRevision(revision))
                throw new FormatException("line 1, revision: invalid version");
            if (string.IsNullOrEmpty(csv)) throw Invalid(1, "", 0, "missing roster");
            string[] lines = csv.Replace("\r\n", "\n").Split('\n');
            int length = lines.Length;
            if (lines[length - 1] == "") --length;
            string[] header = Fields(lines[0], 1);
            for (int i = 0; i < Columns.Length; ++i)
                if (header[i] != Columns[i]) throw Invalid(1, "", i, "invalid header");
            var keys = new List<string>();
            var roster = new Roster(revision, keys, csv);
            for (int row = 1; row < length; ++row)
            {
                int line = row + 1;
                string[] fields = Fields(lines[row], line);
                string key = fields[0];
                if (row > ReleaseSlots.Count) throw Invalid(line, key, 0, "extra shift");
                if (!Regex.IsMatch(key, @"\A[MWT][1-9][0-9]*\z") || roster.slots.ContainsKey(key))
                    throw Invalid(line, key, 0, "invalid or duplicate key");
                if (fields[5] != key.Substring(0, 1))
                    throw Invalid(line, key, 5, "expected one matching event");
                if (fields[1] != "A") throw Invalid(line, key, 1, "A must be nearest");

                var ids = new HashSet<string>();
                for (int i = 1; i <= 4; ++i)
                    if (fields[i].Length != 1 || !"ABCDE".Contains(fields[i]) || !ids.Add(fields[i]))
                        throw Invalid(line, key, i, "invalid or duplicate passenger");
                string order = string.Concat(fields[1], fields[2], fields[3], fields[4]);
                string expected;
                if (ReleaseSlots.TryGetValue(key, out expected))
                {
                    for (int i = 0; i < expected.Length; ++i)
                        if (order[i] != expected[i]) throw Invalid(line, key, i + 1, "wrong release slot");
                }
                else if (revision == DefaultRevision)
                    throw Invalid(line, key, 0, "unknown release key");
                keys.Add(key);
                // In an even-sized bag a fourth identical event cannot be separated.
                if (keys.FindAll(k => k[0] == key[0]).Count > ReleaseSlots.Count / 2)
                    throw Invalid(line, key, 5, "no complete event order");
                roster.slots.Add(key, order);
            }
            if (keys.Count < ReleaseSlots.Count)
            {
                string missing = revision == DefaultRevision ? string.Join(",", ReleaseSlots.Keys.Except(keys)) : "";
                throw Invalid(length + 1, missing, 0, "missing shift");
            }
            return roster;
        }

        private static string[] Fields(string row, int line)
        {
            if (row == "") throw Invalid(line, "", 0, "empty row");
            string[] fields = row.Split(',');
            if (fields.Length != Columns.Length)
                throw Invalid(line, fields[0], Math.Min(fields.Length, Columns.Length - 1), "wrong column count");
            return fields;
        }

        private static FormatException Invalid(int line, string key, int column, string reason)
        {
            return new FormatException(string.Format("line {0} ({1}), {2}: {3}", line, key, Columns[column], reason));
        }

        // The small search is bounded by the six keys. Stop on the first complete suffix.
        internal static bool CanFinish(List<string> remaining, string previous)
        {
            if (remaining.Count == 0) return true;
            foreach (string key in remaining)
            {
                string hazard = key.Substring(0, 1);
                if (hazard == previous) continue;
                var rest = new List<string>(remaining);
                rest.Remove(key);
                if (CanFinish(rest, hazard)) return true;
            }
            return false;
        }

        public Shift Create(string key, string gear, int players)
        {
            // Direct selections have no room history. Treat them as a fresh bag with seed zero.
            return Select(key, gear, players, 0, new SortedSet<string>(Keys, StringComparer.Ordinal), "", "");
        }

        internal Shift Select(string key, string gear, int players, int seed,
            IEnumerable<string> bag, string previous, string gears)
        {
            string order;
            if (Practice && key == "practice" && gear == "P") order = "ABCD";
            else if (key == null || !slots.TryGetValue(key, out order))
                throw new ArgumentException("Unknown key", "key");
            if (gear != "P" && gear != "K") throw new ArgumentException("Unknown gear", "gear");
            string ticket = string.Join("|", Revision, seed.ToString(CultureInfo.InvariantCulture),
                string.Join(",", bag), previous, gears, key, gear, players.ToString(CultureInfo.InvariantCulture));
            return new Shift(key, order, gear, players, Revision, Practice, ticket);
        }
    }
}
