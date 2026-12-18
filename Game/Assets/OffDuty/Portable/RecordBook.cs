using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public sealed class BestRun
    {
        public readonly int FastestTicks, HighScore;

        internal BestRun(int fastestTicks, int highScore)
        {
            FastestTicks = fastestTicks;
            HighScore = highScore;
        }
    }

    public sealed class RecordBook
    {
        // v0.9 adds 3 departments, vending economy, combos, big events and KPI director.
        private const string TripFile = "last-tower-trip-09.txt";
        private readonly PlayerFiles files;
        internal RecordBook(PlayerFiles files) { this.files = files; }

        private static string Category(Shift shift)
        {
            if (shift.Tower != null)
                return string.Format(CultureInfo.InvariantCulture, "tower1|{0}|{1}|", shift.Revision, shift.Players);
            return string.Format(CultureInfo.InvariantCulture, "best1|{0}|{1}|{2}|{3}|",
                shift.Revision, shift.Key, shift.Gear, shift.Players);
        }

        private static string ParseTrip(string ticket)
        {
            if (ticket == null) return null;
            try { return TowerTicket.Read(ticket).Ticket; }
            catch (FormatException) { return null; }
        }

        // The results screen owns the timing of this separate local replay save.
        public bool WriteTrip(Shift shift)
        {
            if (shift == null || shift.Tower == null || shift.Practice) return false;
            FileRead status;
            string text = files.Read(TripFile, out status);
            if (status == FileRead.Damaged || (status == FileRead.Valid && ParseTrip(text) == null))
                files.Quarantine(TripFile);
            return files.Write(TripFile, shift.Ticket);
        }

        public string ReadTrip()
        {
            FileRead ignored;
            return ReadTrip(out ignored);
        }

        internal string ReadTrip(out FileRead result)
        {
            string ticket = files.Read(TripFile, out result);
            if (result == FileRead.Valid)
            {
                string parsed = ParseTrip(ticket);
                if (parsed != null) return parsed;
                result = FileRead.Damaged;
            }
            if (result == FileRead.Damaged || result == FileRead.Missing)
            {
                FileRead bakStatus;
                string bak = ParseTrip(files.ReadBackup(TripFile, out bakStatus));
                if (bakStatus == FileRead.Valid && bak != null) return bak;
            }
            return null;
        }

        // A revision is data, never a path. A fixed-size digest also preserves
        // distinct revision names on a case-insensitive Windows file system.
        private static string Leaf(string category)
        {
            using (var hash = SHA256.Create())
                return "best-" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(category)))
                    .Replace("-", "") + ".txt";
        }

        private static BestRun ParseBest(Shift shift, string key, string text)
        {
            if (text == null || !text.StartsWith(key, StringComparison.Ordinal)) return null;
            var fields = text.Substring(key.Length).Split('|');
            // Detect accidental edits to a score or time that still parse as valid integers.
            if (shift.Tower != null)
            {
                if (fields.Length != 3 || fields[2] != TowerTicket.Checksum(key + fields[0] + "|" + fields[1]))
                    return null;
            }
            else if (fields.Length != 2) return null;
            int ticks, points;
            if (!int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out ticks) ||
                !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out points) ||
                ticks < Round.DeliveryTicks || ticks > Quota.For(shift.Players).LimitTicks || points <= 0) return null;
            return new BestRun(ticks, points);
        }

        public BestRun Read(Shift shift)
        {
            FileRead ignored;
            return Read(shift, out ignored);
        }

        internal BestRun Read(Shift shift, out FileRead result)
        {
            result = FileRead.Missing;
            if (shift == null || !shift.Recordable) return null;
            string key = Category(shift);
            string leaf = Leaf(key);
            string text = files.Read(leaf, out result);
            if (result == FileRead.Valid)
            {
                var parsed = ParseBest(shift, key, text);
                if (parsed != null) return parsed;
                result = FileRead.Damaged;
            }
            if (result == FileRead.Damaged || result == FileRead.Missing)
            {
                FileRead bakStatus;
                var bak = ParseBest(shift, key, files.ReadBackup(leaf, out bakStatus));
                if (bakStatus == FileRead.Valid && bak != null) return bak;
            }
            return null;
        }

        public bool Write(Shift shift, Snapshot state)
        {
            if (state == null || !state.Matches(shift)) return false;
            FileRead status;
            var old = Read(shift, out status);
            int ticks = old == null ? state.Tick : Math.Min(old.FastestTicks, state.Tick);
            int points = old == null ? state.Points : Math.Max(old.HighScore, state.Points);
            if (status == FileRead.Valid && old != null && old.FastestTicks == ticks && old.HighScore == points) return true;
            string key = Category(shift);
            string leaf = Leaf(key);
            if (status == FileRead.Damaged) files.Quarantine(leaf);
            string text = key + string.Format(CultureInfo.InvariantCulture, "{0}|{1}", ticks, points);
            if (shift.Tower != null) text += "|" + TowerTicket.Checksum(text);
            return files.Write(leaf, text);
        }
    }
}
