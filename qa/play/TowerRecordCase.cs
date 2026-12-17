using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TowerRecordCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");
        private static readonly Roster Shifts = Roster.Parse(Csv);

        public static void Run()
        {
            string root = Path.GetFullPath(Environment.CurrentDirectory);
            string folder = Path.Combine(root, "tower-profile-" + Guid.NewGuid().ToString("N"));
            if (Path.GetDirectoryName(folder) != root || Directory.Exists(folder))
                throw new InvalidOperationException("Bad test folder");
            Directory.CreateDirectory(folder);
            try
            {
                SameCountSharesIndependentBests(Path.Combine(folder, "bests"));
                RejectUnfinishedLostPracticeOrExtendedRounds(Path.Combine(folder, "ineligible"));
                CannotClaimAnotherTripEvenWithTheSameKeyAndGear(Path.Combine(folder, "other"));
                LastTripSurvivesReopeningAndDoesNotReplaceBests(Path.Combine(folder, "trip"));
                DamagedScoreDigitsDoNotBecomeBests(Path.Combine(folder, "damaged"));
            }
            finally { Directory.Delete(folder, true); }
        }

        // Real delivery sensors and a voluntary exit let the fastest and highest differ.
        private static Snapshot Finish(Shift shift, bool all = true, bool peerLeaves = false, int wait = 0)
        {
            var round = new Round(shift, 17);
            var ids = shift.Ids;
            for (int tick = 1; tick <= wait + 300 && !round.Current.Finished; ++tick)
            {
                var frame = new Frame(17, tick);
                if (peerLeaves && tick == 1) frame.Disconnected.Add(1);
                if (tick > wait)
                {
                    for (int i = 0; i < ids.Length - (all ? 0 : 1); ++i)
                        frame.Passengers.Add(new PassengerSample(ids[i], 12, 1, 0));
                    if (!all) frame.Inputs.Add(new RoundInput(0) { UseHeld = true, AtPanel = true });
                }
                round.Step(frame);
            }
            Check.Eq(all ? RoundEnd.AllHome : RoundEnd.ClockOut, round.Current.Reason);
            Check.Eq(true, round.Current.Passed);
            return round.Current;
        }

        private static void SameCountSharesIndependentBests(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var deck = Deck.ForTower(Shifts, 30917);
            var first = deck.Draw(2);
            var second = deck.Draw(2);
            for (int i = 0; i < 50 && (first.Gear == second.Gear ||
                !first.Ids.Except(second.Ids).Any() ||
                first.Tower.Floors[0].Number == second.Tower.Floors[0].Number); ++i)
                second = deck.Draw(2);
            Check.Eq(true, first.Gear != second.Gear && first.Ids.Except(second.Ids).Any());
            Check.Eq(false, first.Tower.Floors[0].Number == second.Tower.Floors[0].Number);
            Snapshot a = Finish(first, false);
            Snapshot b = Finish(second, wait: 300);
            Check.Eq(true, a.Tick < b.Tick && a.Points < b.Points);
            Check.Eq(true, history.Write(first, a));
            Check.Eq(true, history.Read(second) != null, "same player count should share bests");
            Check.Eq(true, history.Write(second, b));
            Check.Eq(true, history.Write(first, a));
            var best = new PlayerProfile(folder).History.Read(first);
            Check.Eq(Math.Max(a.Points, b.Points), best.HighScore);
            Check.Eq(Math.Min(a.Tick, b.Tick), best.FastestTicks);
            Check.Eq(null, history.ReadTrip(), "writing a record must not publish the itinerary");
            foreach (var file in Directory.GetFiles(folder))
                Check.Eq(false, File.ReadAllText(file).Contains(second.Ticket));

            foreach (var other in new[] {
                deck.Draw(1), deck.Draw(3), deck.Draw(4),
                Deck.ForTower(Roster.Parse(Csv, "next"), 30917).Draw(2),
                Shifts.Create("M1", first.Gear, 2), Roster.Parse(Csv, "0.3").Create("M1", first.Gear, 2)
            })
            {
                Check.Eq(null, history.Read(other));
                Check.Eq(false, history.Write(other, a));
                Check.Eq(true, history.Write(other, Finish(other)));
                Check.Eq(50, history.Read(other).FastestTicks);
                Check.Eq(a.Tick, history.Read(first).FastestTicks);
            }
            Console.WriteLine("Shared duo bests: {0} ticks and {1} points. Six other buckets stayed separate.",
                best.FastestTicks, best.HighScore);
        }

        private static void RejectUnfinishedLostPracticeOrExtendedRounds(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var shift = Deck.ForTower(Shifts, 1).Draw(2);
            var round = new Round(shift, 43);
            Check.Eq(false, history.Write(shift, round.Current));
            for (int i = 1; i <= 7250; ++i) round.Step(new Frame(43, i));
            Check.Eq(RoundEnd.Timeout, round.Current.Reason);
            Check.Eq(false, history.Write(shift, round.Current));
            var extended = Finish(shift, peerLeaves: true);
            Check.Eq(true, extended.ExtraTicks > 0);
            Check.Eq(false, history.Write(shift, extended));
            var practice = Deck.ForTower(Roster.LoadOrPractice("bad"), 2).Draw(1);
            Check.Eq(false, history.Write(practice, Finish(practice)));
            Check.Eq(false, history.WriteTrip(practice));
            Check.Eq(false, history.WriteTrip(null));
            Check.Eq(false, history.WriteTrip(Shifts.Create("M1", "K", 1)));
            Check.Eq(false, Directory.Exists(folder));
        }

        private static void CannotClaimAnotherTripEvenWithTheSameKeyAndGear(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var deck = Deck.ForTower(Shifts, 19);
            var original = deck.Draw(2);
            var result = Finish(original);
            var other = deck.Draw(2);
            for (int i = 0; i < 10000 && (other.Key != original.Key || other.Gear != original.Gear ||
                other.Tower.Floors[0].Number == original.Tower.Floors[0].Number); ++i)
                other = deck.Draw(2);
            Check.Eq(original.Key, other.Key);
            Check.Eq(original.Gear, other.Gear);
            Check.Eq(false, other.Tower.Floors[0].Number == original.Tower.Floors[0].Number);
            Check.Eq(false, history.Write(other, result));
            Check.Eq(null, history.Read(original));
            Check.Eq(true, history.Write(original, result));
        }

        private static void LastTripSurvivesReopeningAndDoesNotReplaceBests(string folder)
        {
            var profile = new PlayerProfile(folder);
            var history = profile.History;
            var deck = Deck.ForTower(Shifts, 13);
            var first = deck.Draw(1);
            var second = deck.Draw(1);
            Check.Eq(null, history.ReadTrip());
            Check.Eq(true, history.Write(first, Finish(first)));
            var bestFile = Directory.GetFiles(folder).Single();
            var saved = File.ReadAllText(bestFile);
            Check.Eq(true, history.WriteTrip(first));
            Check.Eq(first.Ticket, new PlayerProfile(folder).History.ReadTrip());
            Check.Eq(true, history.WriteTrip(second));
            Check.Eq(second.Ticket, deck.Restore(new PlayerProfile(folder).History.ReadTrip()).Ticket);
            Check.Eq(saved, File.ReadAllText(bestFile));
            var tripFile = Directory.GetFiles(folder).Single(f => f != bestFile && !f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase));
            Check.Eq(true, File.Exists(tripFile + ".bak"), "trip overwrite keeps .bak");
            using (File.Open(tripFile, FileMode.Open, FileAccess.Read, FileShare.None))
                Check.Eq(false, history.WriteTrip(first));
            Check.Eq(second.Ticket, history.ReadTrip());
            // Single-file corruption recovers from .bak; double corruption returns null and quarantines on write.
            File.WriteAllText(tripFile, second.Ticket + "!");
            Check.Eq(first.Ticket, history.ReadTrip(), "corrupt trip recovers from .bak");
            File.WriteAllText(tripFile + ".bak", "corrupt-bak");
            Check.Eq(null, history.ReadTrip());
            Check.Eq(50, history.Read(second).FastestTicks);
            File.WriteAllBytes(bestFile, new byte[] { 255, 254, 192, 175 });
            Check.Eq(null, history.Read(second));
            Check.Eq(true, history.WriteTrip(first));
            Check.Eq(true, history.Write(second, Finish(second)));
            Check.Eq(first.Ticket, history.ReadTrip());
            Check.Eq(50, history.Read(first).FastestTicks);
            Check.Eq(0, Directory.GetFiles(folder, "*.tmp").Length, "no pending writes");
        }

        private static void DamagedScoreDigitsDoNotBecomeBests(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var shift = Deck.ForTower(Shifts, 5).Draw(1);
            var result = Finish(shift);
            Check.Eq(500, result.Points);
            Check.Eq(true, history.Write(shift, result));
            string path = Directory.GetFiles(folder).Single();
            string text = File.ReadAllText(path);
            int amount = text.IndexOf("|500", StringComparison.Ordinal);
            Check.Eq(true, amount >= 0);
            char[] digits = text.ToCharArray();
            digits[amount + 1] = '9';
            File.WriteAllText(path, new string(digits));
            Check.Eq(null, history.Read(shift), "a damaged digit must not turn 500 into 900");
            Check.Eq(true, history.Write(shift, result));
            Check.Eq(500, history.Read(shift).HighScore);
        }
    }
}
