using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace OffDuty.Rules
{
    // Local replay only. The checksum catches damage, it is not a network credential.
    // revision|players|gear|event|four names|4 x NNLMKV|one FS per passenger|SHA256
    // NN = department, L = layout, M = main variant, K/V = secondary kind/variant.
    // F/S = floor index and station. Additional names are always N1, N2, N3 in order.
    internal static class TowerTicket
    {
        internal static string Checksum(string text)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
        }

        internal static Shift Create(string revision, int players, string gear, string hazard,
            string names, TowerPlan plan)
        {
            var body = new StringBuilder();
            body.Append(revision).Append('|').Append(players).Append('|').Append(gear).Append('|')
                .Append(hazard).Append('|').Append(names).Append('|');
            foreach (var f in plan.Floors)
            {
                body.Append(f.Number.ToString("00", CultureInfo.InvariantCulture))
                    .Append(f.Layout).Append(f.MainVariant).Append("BFS"[(int)f.SecondKind]).Append(f.SecondVariant);
            }
            body.Append('|');
            foreach (var p in plan.Places) body.Append(p.Floor).Append(p.Station);
            string payload = body.ToString();
            string ticket = payload + "|" + Checksum(payload);
            return new Shift(hazard + names, names, gear, players, revision, false, ticket, plan);
        }

        private static bool ValidRevision(string revision)
        {
            if (revision == Roster.TowerRevision) return true;
            string prefix = Roster.TowerRevision + "-";
            return revision.StartsWith(prefix, StringComparison.Ordinal) && revision.Length <= prefix.Length + 32 &&
                Roster.ValidRevision(revision.Substring(prefix.Length));
        }

        private static int Digit(char c)
        {
            if (c < '0' || c > '9') throw new FormatException("Invalid ticket digit");
            return c - '0';
        }

        internal static Shift Read(string ticket, string expectedRevision = null)
        {
            if (ticket == null || ticket.Length > 160) throw new FormatException("Invalid tower ticket length");
            string[] fields = ticket.Split('|');
            if (fields.Length != 8 || !ValidRevision(fields[0]) ||
                (expectedRevision != null && fields[0] != expectedRevision) ||
                fields[1].Length != 1 || (fields[2] != "P" && fields[2] != "K") ||
                (fields[3] != "M" && fields[3] != "W" && fields[3] != "T") ||
                fields[4].Length != 4 || fields[4].Any(c => c < 'A' || c > 'E') || fields[4].Distinct().Count() != 4 ||
                fields[5].Length != 24 || fields[7].Length != 64)
                throw new FormatException("Invalid tower ticket fields");

            int players = Digit(fields[1][0]);
            if (players < 1 || players > 4 || fields[6].Length != 2 * Quota.For(players).Total)
                throw new FormatException("Invalid tower passenger count");
            try
            {
                var floors = new TowerFloor[4];
                string data = fields[5];
                for (int i = 0; i < floors.Length; ++i)
                {
                    int at = 6 * i;
                    int number = Digit(data[at]) * 10 + Digit(data[at + 1]);
                    var kind = (ToyKind)"BFS".IndexOf(data[at + 4]);
                    floors[i] = new TowerFloor(number, Digit(data[at + 2]), Digit(data[at + 3]),
                        kind, Digit(data[at + 5]));
                }
                var places = new TowerPlace[fields[6].Length / 2];
                for (int i = 0; i < places.Length; ++i)
                    places[i] = new TowerPlace(Digit(fields[6][2 * i]), Digit(fields[6][2 * i + 1]));
                var shift = Create(fields[0], players, fields[2], fields[3], fields[4], new TowerPlan(floors, places));
                if (ticket != shift.Ticket) throw new FormatException("Damaged or noncanonical tower ticket");
                return shift;
            }
            catch (ArgumentException error)
            {
                throw new FormatException("Invalid tower plan", error);
            }
        }
    }
}
