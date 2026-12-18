using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OffDuty.Desktop
{
    // Decodes the embedded studio audio bank (OffDuty.AudioPack, "ODAP" v1 IMA-ADPCM)
    // once at startup and upsamples 24 kHz mono clips to 48 kHz with 4-point Catmull-Rom
    // interpolation so shipped builds keep zero extra external files on disk.
    internal static class AudioPack
    {
        private const double HeadroomScale = 0.82;
        private static readonly int[] IndexTable = {
            -1, -1, -1, -1, 2, 4, 6, 8,
            -1, -1, -1, -1, 2, 4, 6, 8
        };
        private static readonly int[] StepTable = {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31,
            34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143,
            157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658,
            724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024,
            3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899,
            15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767
        };

        private struct TocEntry
        {
            public string Name;
            public int SampleRate;
            public int SampleCount;
            public int ByteOffset;
            public int ByteLength;
        }

        private static readonly Dictionary<string, short[]> Clips = Load();

        internal static int LoadedCount { get { return Clips.Count; } }

        internal static short[] Get(string name, short[] fallback)
        {
            short[] clip;
            if (!string.IsNullOrEmpty(name) && Clips.TryGetValue(name, out clip) && clip != null && clip.Length > 0)
                return clip;
            return fallback;
        }

        private static Dictionary<string, short[]> Load()
        {
            var map = new Dictionary<string, short[]>(StringComparer.Ordinal);
            using (var stream = typeof(AudioPack).Assembly.GetManifestResourceStream("OffDuty.AudioPack"))
            {
                if (stream == null) return map;
                using (var reader = new BinaryReader(stream, Encoding.ASCII))
                {
                    if (stream.Length < 8) return map;
                    byte[] magic = reader.ReadBytes(4);
                    if (magic.Length != 4 || magic[0] != 'O' || magic[1] != 'D' || magic[2] != 'A' || magic[3] != 'P')
                        return map;
                    ushort version = reader.ReadUInt16();
                    ushort count = reader.ReadUInt16();
                    if (version != 1 || count == 0 || count > 512) return map;

                    var entries = new TocEntry[count];
                    for (int i = 0; i < count; ++i)
                    {
                        byte nameLen = reader.ReadByte();
                        byte[] nameBytes = reader.ReadBytes(nameLen);
                        entries[i] = new TocEntry
                        {
                            Name = Encoding.ASCII.GetString(nameBytes),
                            SampleRate = (int)reader.ReadUInt32(),
                            SampleCount = (int)reader.ReadUInt32(),
                            ByteOffset = (int)reader.ReadUInt32(),
                            ByteLength = (int)reader.ReadUInt32()
                        };
                    }

                    long payloadStart = stream.Position;
                    for (int i = 0; i < count; ++i)
                    {
                        var e = entries[i];
                        if (e.SampleCount <= 0 || e.ByteLength < 3 || payloadStart + e.ByteOffset + e.ByteLength > stream.Length)
                            continue;
                        stream.Position = payloadStart + e.ByteOffset;
                        byte[] encoded = reader.ReadBytes(e.ByteLength);
                        short[] decoded = DecodeAdpcm(encoded, e.SampleCount);
                        short[] resampled = ResampleToMixer(decoded, e.SampleRate);
                        if (resampled.Length > 0) map[e.Name] = resampled;
                    }
                }
            }
            return map;
        }

        private static short[] DecodeAdpcm(byte[] data, int sampleCount)
        {
            var pcm = new short[sampleCount];
            if (sampleCount <= 0 || data.Length < 3) return pcm;
            int predictor = (short)(data[0] | (data[1] << 8));
            int stepIndex = data[2];
            if (stepIndex < 0) stepIndex = 0;
            else if (stepIndex > 88) stepIndex = 88;
            pcm[0] = (short)predictor;

            int pos = 3;
            bool hi = false;
            for (int s = 1; s < sampleCount; ++s)
            {
                if (pos >= data.Length)
                {
                    pcm[s] = (short)predictor;
                    continue;
                }
                int code = hi ? ((data[pos++] >> 4) & 0x0F) : (data[pos] & 0x0F);
                hi = !hi;

                int step = StepTable[stepIndex];
                int delta = step >> 3;
                if ((code & 4) != 0) delta += step;
                if ((code & 2) != 0) delta += step >> 1;
                if ((code & 1) != 0) delta += step >> 2;

                if ((code & 8) != 0) predictor -= delta;
                else predictor += delta;

                if (predictor > 32767) predictor = 32767;
                else if (predictor < -32768) predictor = -32768;

                stepIndex += IndexTable[code];
                if (stepIndex < 0) stepIndex = 0;
                else if (stepIndex > 88) stepIndex = 88;

                pcm[s] = (short)predictor;
            }
            return pcm;
        }

        private static short ClampShort(double v)
        {
            int iv = (int)Math.Round(v);
            if (iv > 32767) return 32767;
            if (iv < -32768) return -32768;
            return (short)iv;
        }

        private static short[] ResampleToMixer(short[] src, int srcRate)
        {
            int n = src.Length;
            if (n == 0) return src;
            int dstRate = GameMixer.SampleRate;
            if (srcRate == dstRate)
            {
                var scaled = new short[n];
                for (int i = 0; i < n; ++i) scaled[i] = ClampShort(src[i] * HeadroomScale);
                return scaled;
            }
            if (srcRate * 2 == dstRate)
            {
                // Exact 2x upsampling with 4-point Catmull-Rom midpoint interpolation
                // for crisp voice sibilants and metallic harmonics without stair-stepping.
                var dst = new short[n * 2];
                int last = n - 1;
                for (int i = 0; i < n; ++i)
                {
                    int a = src[i > 0 ? i - 1 : 0];
                    int b = src[i];
                    int c = src[i < last ? i + 1 : last];
                    int d = src[i + 2 <= last ? i + 2 : last];
                    double mid = (-a + 9.0 * b + 9.0 * c - d) * 0.0625;
                    dst[2 * i] = ClampShort(b * HeadroomScale);
                    dst[2 * i + 1] = ClampShort(mid * HeadroomScale);
                }
                return dst;
            }
            // General linear resampler fallback
            int outLen = Math.Max(1, (int)((long)n * dstRate / Math.Max(1, srcRate)));
            var result = new short[outLen];
            double ratio = (double)srcRate / dstRate;
            int maxIdx = n - 1;
            for (int i = 0; i < outLen; ++i)
            {
                double p = i * ratio;
                int idx = (int)p;
                double frac = p - idx;
                double s = idx >= maxIdx ? src[maxIdx] : src[idx] * (1.0 - frac) + src[idx + 1] * frac;
                result[i] = ClampShort(s * HeadroomScale);
            }
            return result;
        }
    }
}
