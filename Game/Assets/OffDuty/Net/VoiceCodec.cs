using System;

namespace OffDuty.Net
{
    // Lightweight 16 kHz mono 20 ms IMA-ADPCM voice frame codec (320 samples -> 163 bytes, ~8.2 KB/s).
    // Shared by real-time proximity voice transport and automated audio/network QA.
    public static class VoiceCodec
    {
        public const int SampleRate = 16000;
        public const int FrameSamples = 320;
        public const int PayloadBytes = 3 + ((FrameSamples - 1) + 1) / 2; // 163 bytes
        public const int PacketHeaderBytes = 16; // "ODVC"(4) + PasscodeToken(8) + Slot(1) + Seq(2) + Flags(1)
        public const int MaxPacketBytes = PacketHeaderBytes + PayloadBytes; // 179 bytes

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

        public static double ComputeRms(short[] pcm, int offset, int count)
        {
            if (pcm == null || count <= 0) return 0;
            double sum = 0;
            int end = Math.Min(pcm.Length, offset + count);
            int n = 0;
            for (int i = offset; i < end; ++i)
            {
                double v = pcm[i] / 32768.0;
                sum += v * v;
                ++n;
            }
            return n > 0 ? Math.Sqrt(sum / n) : 0;
        }

        public static int EncodeFrame(short[] pcm, int offset, byte[] dst, int dstOffset)
        {
            if (pcm == null || dst == null || offset + FrameSamples > pcm.Length || dstOffset + PayloadBytes > dst.Length)
                return 0;
            int predictor = pcm[offset];
            int stepIndex = 0;
            dst[dstOffset] = (byte)(predictor & 0xFF);
            dst[dstOffset + 1] = (byte)((predictor >> 8) & 0xFF);
            dst[dstOffset + 2] = 0;

            int pos = dstOffset + 3;
            bool hi = false;
            byte packed = 0;
            for (int i = 1; i < FrameSamples; ++i)
            {
                int sample = pcm[offset + i];
                int step = StepTable[stepIndex];
                int diff = sample - predictor;
                int code = 0;
                if (diff < 0) { code = 8; diff = -diff; }
                int delta = step >> 3;
                if (diff >= step) { code |= 4; diff -= step; delta += step; }
                if (diff >= (step >> 1)) { code |= 2; diff -= step >> 1; delta += step >> 1; }
                if (diff >= (step >> 2)) { code |= 1; delta += step >> 2; }

                predictor = (code & 8) != 0 ? predictor - delta : predictor + delta;
                if (predictor > 32767) predictor = 32767;
                else if (predictor < -32768) predictor = -32768;

                stepIndex += IndexTable[code];
                if (stepIndex < 0) stepIndex = 0;
                else if (stepIndex > 88) stepIndex = 88;

                if (!hi) { packed = (byte)(code & 0x0F); hi = true; }
                else { dst[pos++] = (byte)(packed | ((code & 0x0F) << 4)); hi = false; }
            }
            if (hi) dst[pos++] = packed;
            return pos - dstOffset;
        }

        public static int DecodeFrame(byte[] src, int srcOffset, int srcLen, short[] dst, int dstOffset)
        {
            if (src == null || dst == null || srcLen < 3 || srcOffset + srcLen > src.Length || dstOffset + FrameSamples > dst.Length)
                return 0;
            int predictor = (short)(src[srcOffset] | (src[srcOffset + 1] << 8));
            int stepIndex = src[srcOffset + 2];
            if (stepIndex < 0) stepIndex = 0;
            else if (stepIndex > 88) stepIndex = 88;
            dst[dstOffset] = (short)predictor;

            int pos = srcOffset + 3;
            int end = srcOffset + srcLen;
            bool hi = false;
            for (int i = 1; i < FrameSamples; ++i)
            {
                if (pos >= end) { dst[dstOffset + i] = (short)predictor; continue; }
                int code = hi ? ((src[pos++] >> 4) & 0x0F) : (src[pos] & 0x0F);
                hi = !hi;

                int step = StepTable[stepIndex];
                int delta = step >> 3;
                if ((code & 4) != 0) delta += step;
                if ((code & 2) != 0) delta += step >> 1;
                if ((code & 1) != 0) delta += step >> 2;

                predictor = (code & 8) != 0 ? predictor - delta : predictor + delta;
                if (predictor > 32767) predictor = 32767;
                else if (predictor < -32768) predictor = -32768;

                stepIndex += IndexTable[code];
                if (stepIndex < 0) stepIndex = 0;
                else if (stepIndex > 88) stepIndex = 88;

                dst[dstOffset + i] = (short)predictor;
            }
            return FrameSamples;
        }
    }
}
