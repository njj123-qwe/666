using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class ProfileCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");
        private static readonly Roster Shifts = Roster.Parse(Csv);

        public static void Run()
        {
            string root = Path.GetFullPath(Environment.CurrentDirectory);
            string scratch = Path.GetFullPath(Path.Combine(root, "profile-" + Guid.NewGuid().ToString("N")));
            if (Path.GetDirectoryName(scratch) != root) throw new InvalidOperationException("Bad test folder");
            Directory.CreateDirectory(scratch);
            try
            {
                SettingsRoundTripEvenAtTheLimits(Path.Combine(scratch, "设置"));
                MissingOrDamagedSettingsRecoverToDefaults(Path.Combine(scratch, "broken"));
                InvalidAndBusyPathsNeverFallBackToAnotherFolder(scratch);
                OnlyFinishedPassingRegularRunsWriteFiles(Path.Combine(scratch, "eligibility"));
                SeparateFastestAndHighestPersistAcrossRematches(Path.Combine(scratch, "records"));
                ScoresCannotBeRelabelledAsAnotherShift(Path.Combine(scratch, "identity"));
            }
            finally
            {
                Directory.Delete(scratch, true);
            }
        }

        private static void Defaults(PlaySettings settings)
        {
            Check.Eq(85, settings.HorizontalFov);
            Check.Eq(80, settings.Volume);
            Check.Eq(100, settings.Sensitivity);
            Check.Eq(true, settings.Subtitles);
            Check.Eq(false, settings.Muted || settings.TapMode || settings.ReducedMotion);
        }

        private static void SettingsRoundTripEvenAtTheLimits(string folder)
        {
            var profile = new PlayerProfile(folder);
            var p = profile.Load();
            p.HorizontalFov = 5;
            p.Volume = -45;
            p.Sensitivity = 0;
            p.Subtitles = false;
            p.TapMode = p.ReducedMotion = p.Muted = true;
            Check.Eq(75, p.HorizontalFov);
            Check.Eq(0, p.Volume);
            Check.Eq(25, p.Sensitivity);
            Check.Eq(true, profile.Save(p));
            var copy = new PlayerProfile(folder).Load();
            Check.Eq(true, copy.Muted && copy.TapMode && copy.ReducedMotion);
            Check.Eq(false, copy.Subtitles);
            Check.Eq(75, copy.HorizontalFov);
            Check.Eq(0, copy.Volume);
            Check.Eq(25, copy.Sensitivity);
            p.HorizontalFov = 179;
            p.Volume = 200;
            p.Sensitivity = 999;
            Check.Eq(true, profile.Save(p));
            copy = new PlayerProfile(folder).Load();
            Check.Eq(105, copy.HorizontalFov);
            Check.Eq(100, copy.Volume);
            Check.Eq(250, copy.Sensitivity);
            p.Reset();
            Check.Eq(true, profile.Save(p));
            Defaults(new PlayerProfile(folder).Load());
        }

        private static void MissingOrDamagedSettingsRecoverToDefaults(string folder)
        {
            var profile = new PlayerProfile(folder);
            Defaults(profile.Load());
            Check.Eq(false, Directory.Exists(folder), "first read must not create data");
            Check.Eq(true, profile.Save(new PlaySettings { TapMode = true, Volume = 30 }));
            string filename = Directory.GetFiles(folder).Single();
            string usable = File.ReadAllText(filename);
            foreach (string invalid in new[] { "", usable + "|more", usable.Replace("30", "-30"),
                usable.Replace("30", "101"), "damaged1|85|30|100|0|1|1|0", "prefs1|85|30|100|0|2|1|0",
                usable.Replace("30", "999999999999"), new string('x', 8192), "../other-profile" })
            {
                File.WriteAllText(filename, invalid);
                Defaults(profile.Load());
                Check.Eq(invalid, File.ReadAllText(filename), "reads never overwrite a recovered file");
            }
            File.WriteAllBytes(filename, new byte[] { 0xc3, 0x28, 0xff });
            Defaults(profile.Load());
            Check.Eq(true, profile.Save(new PlaySettings { Volume = 56 }));
            Check.Eq(56, profile.Load().Volume);
            Check.Eq(0, Directory.GetFiles(folder, "*.tmp").Length, "no temporary files after replacement");
            Check.Eq(1, Directory.GetFiles(folder, "*.damaged-*").Length, "corrupt settings quarantined on save");
            // Second clean save creates .bak; corrupting primary recovers from .bak.
            Check.Eq(true, profile.Save(new PlaySettings { Volume = 72 }));
            Check.Eq(true, File.Exists(filename + ".bak"), "backup created on replace");
            File.WriteAllText(filename, "corrupt-settings");
            Check.Eq(56, profile.Load().Volume, "settings recovered from .bak");
            File.WriteAllText(filename + ".bak", "corrupt-bak");
            Defaults(profile.Load());
            Check.Eq(0, Directory.GetFiles(folder, "*.tmp").Length, "no temporary files after recovery");
        }

        private static void InvalidAndBusyPathsNeverFallBackToAnotherFolder(string scratch)
        {
            string unknown = Path.Combine(scratch, "other.txt");
            File.WriteAllText(unknown, "keep");
            foreach (var bad in new[] { null, "", " ", "relative", unknown, "x\0y",
                Path.Combine(scratch, "..", "untrusted"), Path.GetPathRoot(scratch) })
            {
                var invalid = new PlayerProfile(bad);
                Defaults(invalid.Load());
                Check.Eq(false, invalid.Save(new PlaySettings()), "refuse unusable profile");
            }
            Check.Eq("keep", File.ReadAllText(unknown));
            string folder = Path.Combine(scratch, "busy");
            var profile = new PlayerProfile(folder);
            Check.Eq(true, profile.Save(new PlaySettings { Volume = 15 }));
            string filename = Directory.GetFiles(folder).Single();
            using (File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Defaults(profile.Load());
                Check.Eq(false, profile.Save(new PlaySettings { Volume = 99 }));
            }
            Check.Eq(15, profile.Load().Volume);
            Check.Eq(1, Directory.GetFiles(folder).Length);
        }

        // A6 sensor fixtures distinguish time from score. The main result
        // comes from the actual control path in RevealCase.CompleteByHand.
        private static Snapshot AllHome(Shift shift, int wait = 0, bool peerLeaves = false)
        {
            var round = new Round(shift, 500);
            for (int tick = 1; tick <= wait + 50; ++tick)
            {
                var frame = new Frame(500, tick);
                if (peerLeaves && tick == 1) frame.Disconnected.Add(1);
                if (tick > wait) foreach (var id in shift.Ids)
                    frame.Passengers.Add(new PassengerSample(id, 12, 1, 0));
                round.Step(frame);
            }
            Check.Eq(RoundEnd.AllHome, round.Current.Reason);
            return round.Current;
        }

        private static void OnlyFinishedPassingRegularRunsWriteFiles(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var shift = Shifts.Create("M1", "K", 1);
            var round = new Round(shift, 10);
            Check.Eq(false, history.Write(shift, round.Current));
            var practice = new Deck(Roster.LoadOrPractice("broken"), 12).Draw(1);
            Check.Eq(false, history.Write(practice, AllHome(practice)));
            var duo = Shifts.Create("M1", "K", 2);
            Check.Eq(false, history.Write(duo, AllHome(duo, peerLeaves: true)));
            var abandoned = new Frame(10, 1);
            abandoned.Disconnected.Add(0);
            Check.Eq(false, history.Write(shift, round.Step(abandoned)));
            round = new Round(shift, 11);
            for (int t = 1; t <= 9000; ++t) round.Step(new Frame(11, t));
            Check.Eq(RoundEnd.Timeout, round.Current.Reason);
            Check.Eq(false, history.Write(shift, round.Current));
            Check.Eq(null, history.Read(shift));
            Check.Eq(false, Directory.Exists(folder), "no files for ineligible games");
        }

        private static void SeparateFastestAndHighestPersistAcrossRematches(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var room = RevealCase.CompleteByHand();
            var shift = room.Shift;
            Check.Eq(true, history.Write(shift, room.Simulation.Current));
            Check.Eq(300, history.Read(shift).HighScore);
            int fastest = room.Summary.Ticks;
            Check.Eq(true, room.Rematch());
            var again = Shifts.Create("M1", "K", 1);
            Check.Eq(false, shift.Ticket == again.Ticket);
            Check.Eq(true, history.Write(again, AllHome(again, 2500)));
            var saved = new PlayerProfile(folder).History.Read(again);
            Check.Eq(500, saved.HighScore);
            Check.Eq(fastest, saved.FastestTicks);
            Check.Eq(true, history.Write(again, AllHome(again, 1000)));
            Check.Eq(1050, history.Read(shift).FastestTicks);
            Check.Eq(500, history.Read(shift).HighScore);
            var file = Directory.GetFiles(folder).Single(f => !f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase));
            Check.Eq(false, File.ReadAllText(file).Contains(shift.Ticket));
            Check.Eq(true, File.Exists(file + ".bak"), "best-run backup exists after overwrite");
            File.WriteAllText(file, "corrupt");
            Check.Eq(500, history.Read(shift).HighScore, "corrupt primary best recovers from .bak");
            File.WriteAllText(file + ".bak", "corrupt-bak");
            Check.Eq(null, history.Read(shift));
            Check.Eq(true, history.Write(shift, AllHome(shift)));
            Check.Eq(50, history.Read(shift).FastestTicks);
            Check.Eq(0, Directory.GetFiles(folder, "*.tmp").Length, "no temporary files left");
            Console.WriteLine("Independent bests: {0} ticks and 500 points, then 1050 ticks. Backup and double-corruption recovered.", fastest);
        }

        private static void ScoresCannotBeRelabelledAsAnotherShift(string folder)
        {
            var history = new PlayerProfile(folder).History;
            var room = RevealCase.CompleteByHand();
            var original = room.Simulation.Current;
            var samePeople = Shifts.Create("T1", "K", 1);
            var otherGear = Shifts.Create("M1", "P", 1);
            var otherCount = Shifts.Create("M1", "K", 2);
            var update = Roster.Parse(Csv, "0.3").Create("M1", "K", 1);
            Check.Eq(true, history.Write(room.Shift, original));
            foreach (var other in new[] { samePeople, otherGear, otherCount, update })
            {
                Check.Eq(false, history.Write(other, original));
                Check.Eq(null, history.Read(other));
                Check.Eq(true, history.Write(other, AllHome(other, 25)));
                Check.Eq(75, history.Read(other).FastestTicks);
                Check.Eq(300, history.Read(room.Shift).HighScore);
            }
        }
    }
}
