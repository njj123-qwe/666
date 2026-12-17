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
        // v0.3 and v0.4 have different layouts, generation and input rules.
        private const string TripFile = "last-tower-trip-05.txt";
        private readonly PlayerFiles files;
        internal RecordBook(PlayerFiles files) { this.files = files; }

        private static string Category(Shift shift)
        {
            if (shift.Tower != null)
                return string.Format(CultureInfo.InvariantCulture, "tower1|{0}|{1}|", shift.Revision, shift.Players);
            return string.Format(CultureInfo.InvariantCulture, "best1|{0}|{1}|{2}|{3}|",
                shift.Revision, shift.Key, shift.Gear, shift.Players);
        }

        // The results screen owns the timing of this separate local replay save.
        public bool WriteTrip(Shift shift)
        {
            return shift != null && shift.Tower != null && !shift.Practice && files.Write(TripFile, shift.Ticket);
        }

        public string ReadTrip()
        {
            FileRead ignored;
            return ReadTrip(out ignored);
        }

        internal string ReadTrip(out FileRead result)
        {
            string ticket = files.Read(TripFile, out result);
            if (ticket == null) return null;
            try { return TowerTicket.Read(ticket).Ticket; }
            catch (FormatException) { result = FileRead.Damaged; return null; }
        }

        // A revision is data, never a path. A fixed-size digest also preserves
        // distinct revision names on a case-insensitive Windows file system.
        private static string Leaf(string category)
        {
            using (var hash = SHA256.Create())
                return "best-" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(category)))
                    .Replace("-", "") + ".txt";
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
            string text = files.Read(Leaf(key), out result);
            if (text == null) return null;
            result = FileRead.Damaged;
            if (!text.StartsWith(key, StringComparison.Ordinal)) return null;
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
            result = FileRead.Valid;
            return new BestRun(ticks, points);
        }

        public bool Write(Shift shift, Snapshot state)
        {
            if (state == null || !state.Matches(shift)) return false;
            var old = Read(shift);
            int ticks = old == null ? state.Tick : Math.Min(old.FastestTicks, state.Tick);
            int points = old == null ? state.Points : Math.Max(old.HighScore, state.Points);
            if (old != null && old.FastestTicks == ticks && old.HighScore == points) return true;
            string key = Category(shift);
            string text = key + string.Format(CultureInfo.InvariantCulture, "{0}|{1}", ticks, points);
            if (shift.Tower != null) text += "|" + TowerTicket.Checksum(text);
            return files.Write(Leaf(key), text);
        }
    }
}
