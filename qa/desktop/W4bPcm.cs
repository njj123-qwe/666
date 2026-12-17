using System;
using System.IO;

namespace OffDuty.Desktop.Tests
{
    // Audio evidence comes directly from the production mixer. No waveOut,
    // microphone, desktop capture, system settings or playback are involved.
    internal static class W4bPcm
    {
        internal const int Tick = 960;

        internal static short[] Take(GameFlow game, int ticks, int group = 1, int block = Tick)
        {
            var data = new short[ticks * Tick];
            var chunk = new short[block];
            Check.That(ticks % group == 0 && group * Tick % block == 0, "Invalid QA sample grouping");
            for (int i = 0; i < ticks; i += group)
            {
                game.Advance(TimeSpan.FromMilliseconds(20 * group));
                for (int j = 0; j < Tick * group; j += block)
                {
                    game.Mixer.Mix(chunk);
                    Array.Copy(chunk, 0, data, i * Tick + j, block);
                }
            }
            return data;
        }

        internal static int Peak(short[] data)
        {
            int peak = 0;
            foreach (short s in data) peak = Math.Max(peak, Math.Abs((int)s));
            return peak;
        }

        internal static double Rms(short[] data, int first = 0, int length = -1)
        {
            if (length == -1) length = data.Length - first;
            long energy = 0;
            for (int i = first; i < first + length; ++i) energy += data[i] * data[i];
            return Math.Sqrt((double)energy / length);
        }

        // Distinct thuds separated by at least 60 ms of quiet.
        internal static int Hits(short[] data, double threshold = 55)
        {
            int hits = 0, silent = 6;
            for (int i = 0; i + 480 <= data.Length; i += 480)
            {
                if (Rms(data,i,480) < threshold) { ++silent; continue; }
                if (silent >= 6) ++hits;
                silent = 0;
            }
            return hits;
        }

        internal static void Save(string key, params short[][] spans)
        {
            int size = 0;
            foreach (var span in spans) size += span.Length * 2;
            using (var file = new BinaryWriter(File.Create("W4b-" + key + ".wav")))
            {
                file.Write(0x46464952); file.Write(size + 36); file.Write(0x45564157);
                file.Write(0x20746d66); file.Write(16); file.Write((short)1); file.Write((short)1);
                file.Write(48000); file.Write(96000); file.Write((short)2); file.Write((short)16);
                file.Write(0x61746164); file.Write(size);
                foreach (var span in spans) foreach (short s in span) file.Write(s);
            }
        }
    }
}
