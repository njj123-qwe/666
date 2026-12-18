using System;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    public sealed class Session
    {
        public readonly string ContentHash, Revision;
        public readonly bool IsTower;
        private readonly Roster roster;
        private Deck deck;
        public int Count { get; private set; }
        public bool Started { get; private set; }
        internal int VoluntaryMask { get; private set; }

        public Session(string csv, string revision = Roster.DefaultRevision) : this(csv, revision, false) { }

        public static Session ForTower(string csv)
        {
            return new Session(csv, Roster.DefaultRevision, true);
        }

        private Session(string csv, string revision, bool tower)
        {
            roster = Roster.Parse(csv, revision);
            if (revision.Length > Wire.MaxRevisionBytes) throw new ArgumentOutOfRangeException("revision");
            IsTower = tower;
            Revision = tower ? Roster.TowerRevision : roster.Revision;
            // Version the authored department set separately from the six
            // classic shifts. Never hash a particular round or replay ticket.
            string content = tower ? "tower|" + Revision + "|" + csv : csv;
            using (var sha = SHA256.Create())
                ContentHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(content))).Replace("-", "");
            Count = 1;
        }

        // Each listener owns its lobby and deck even if several endpoints
        // were created with the same immutable content.
        internal Session(Session source, LocalSession local)
        {
            if (local != null && !local.Uses(source.roster, source.IsTower))
                throw new FormatException("Host deck does not match advertised roster");
            roster = source.roster;
            IsTower = source.IsTower;
            Revision = source.Revision;
            ContentHash = source.ContentHash;
            Count = 1;
        }

        internal void Leave(int slot, bool voluntary)
        {
            --Count;
            if (Started && voluntary) VoluntaryMask |= 1 << slot;
        }

        internal OfficeSimulation Open(LocalSession local, int campaignStage = 0, CampaignLoadout[] carry = null)
        {
            if (Started || local.Stage != SessionStage.Door) return null;
            Shift shift;
            if (IsTower && campaignStage >= 1 && campaignStage <= 5)
            {
                local.StartCampaign(campaignStage, Count, carry);
                shift = local.Shift;
            }
            else
            {
                shift = local.Open(Count);
            }
            if (shift == null || (shift.Practice && !shift.IsCampaign) || shift.Revision != Revision)
            {
                local.ReturnToLobby();
                return null;
            }
            Started = true;
            return local.Simulation;
        }

        internal void CloseDoor()
        {
            Started = false;
            VoluntaryMask = 0;
        }

        public bool Join(string revision, string contentHash)
        {
            if (Started || Count >= 4 || revision != Revision || contentHash != ContentHash) return false;
            ++Count;
            return true;
        }

        public OfficeSimulation Open(long roundId)
        {
            if (Started) throw new InvalidOperationException("The door is already open.");
            if (roundId <= 0) throw new ArgumentOutOfRangeException("roundId");
            if (deck == null) deck = IsTower ? Deck.ForTower(roster, Environment.TickCount) :
                new Deck(roster, Environment.TickCount);
            var shift = deck.Draw(Count);
            Started = true;
            return new OfficeSimulation(shift, roundId);
        }
    }
}
