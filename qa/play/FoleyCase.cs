using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class FoleyCase
    {
        private const string Root = "../../Game/Assets/OffDuty/";

        public static void Run()
        {
            var wax = Read("Wax");
            var train = Read("Train");
            Check.Eq(false, wax.SequenceEqual(train.Take(wax.Length)), "train cue copied from brush sweep");
            var scene = File.ReadAllText(Root + "Scenes/Floor16.unity");
            var ids = new HashSet<string>();
            foreach (var cue in new[] { "OffDuty", "Load", "Skid", "Recall", "Delivered", "Wax", "Train" })
            {
                string folder = cue == "Wax" || cue == "Train" ? "Foley" : "Sounds";
                string path = Root + "Art/" + folder + "/SFX_" + cue + ".wav";
                var meta = File.ReadAllText(path + ".meta");
                var guid = Regex.Match(meta, @"guid:\s*([a-f0-9]{32})").Groups[1].Value;
                Check.Eq(32, guid.Length);
                Check.Eq(true, ids.Add(guid), "shared clip GUID");
                Check.Eq(1, Regex.Matches(scene, @"fileID:\s*8300000,\s*guid:\s*" + guid).Count, cue);
            }
            Console.WriteLine("7 distinct AudioClip references in Floor16");
        }

        private static short[] Read(string name)
        {
            var path = Root + "Art/Foley/SFX_" + name + ".wav";
            Check.Eq(true, File.Exists(path), name + " cue unavailable");
            using (var wav = new BinaryReader(File.OpenRead(path), Encoding.ASCII))
            {
                Check.Eq("RIFF", new string(wav.ReadChars(4)));
                Check.Eq(wav.BaseStream.Length - 8, (long)wav.ReadInt32());
                Check.Eq("WAVEfmt ", new string(wav.ReadChars(8)));
                Check.Eq(16, wav.ReadInt32());
                Check.Eq(1, (int)wav.ReadInt16(), "PCM");
                Check.Eq(1, (int)wav.ReadInt16(), "mono");
                Check.Eq(48000, wav.ReadInt32());
                Check.Eq(96000, wav.ReadInt32());
                Check.Eq(2, (int)wav.ReadInt16());
                Check.Eq(16, (int)wav.ReadInt16());
                Check.Eq("data", new string(wav.ReadChars(4)));
                var audio = new short[wav.ReadInt32() / 2];
                Check.Eq(true, audio.Length > 12000 && audio.Length < 96000, "short incident cue");
                for (int i = 0; i < audio.Length; ++i) audio[i] = wav.ReadInt16();
                Check.Eq(wav.BaseStream.Length, wav.BaseStream.Position);
                int peak = audio.Max(x => Math.Abs((int)x));
                Check.Eq(true, audio.Take(1440).Any(x => Math.Abs((int)x) > 500), "late attack");
                Check.Eq(true, peak > 11000 && peak <= 27000, "peak level");
                Check.Eq(true, Math.Abs(audio[0]) < 3 && Math.Abs(audio.Last()) < 3, "hard cut");
                Check.Eq(true, audio.Skip(audio.Length - 144).All(x => Math.Abs((int)x) < 280), "release tail");
                Console.WriteLine("SFX_{0} 48kHz mono PCM16 {1:F3}s peak {2}", name, audio.Length / 48000.0, peak);
                return audio;
            }
        }
    }
}
