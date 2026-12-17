using System;

namespace OffDuty.Desktop
{
    // Tiny, deterministic instruments. The immutable samples are shared by
    // listeners. No oscillator, randomness or allocation in the audio callback.
    internal static class FoleySounds
    {
        private const int Rate = GameMixer.SampleRate;
        private const double Tau = Math.PI * 2;
        internal static readonly short[][] Shoes = {
            Shoe(103,.052,87), Shoe(118,.047,193), Shoe(109,.054,205), Shoe(115,.049,38)
        };
        internal static readonly short[][] Hurry = { Shoe(152,.028,791), Shoe(169,.032,137) };
        internal static readonly short[][] Clock = { Escapement(1300), Escapement(1050) };
        internal static readonly short[] Wheel = Casters();

        private static double Noise(ref uint seed)
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return seed / 2147483648.0 - 1;
        }

        private static double Decay(double t, double time)
        {
            return t <= 0 ? 0 : Math.Min(1,t * 800) * Math.Exp(-t / time);
        }

        // Rubber heel, then a smaller toe impact and the brush of the sole.
        // Change the resonances, spacing and texture between left and right.
        private static short[] Shoe(double hz, double toe, uint seed)
        {
            var wave = new short[(int)((toe + .109) * Rate)];
            double wood = 0, cloth = 0, floor = 0;
            for (int i = 0; i < wave.Length; ++i)
            {
                double t = (double)i / Rate, u = t - toe;
                double white = Noise(ref seed);
                cloth += .32 * (white - cloth);
                wood += .078 * (white - wood);
                floor += .015 * (white - floor);
                double heel = Decay(t,.027) * (.68 * Math.Sin(Tau * hz * t + 1 - Math.Exp(-175*t)) +
                    .29 * Math.Sin(Tau * hz * 2.37 * t) + 2.2 * (wood - floor));
                double sole = Decay(u,.022) * (.39 * Math.Sin(Tau * hz * .87 * u) + 1.65 * (wood - floor));
                double brush = (cloth - wood) * (.68 * Decay(t,.012) + .58 * Decay(u,.031));
                wave[i] = (short)(4650 * (heel + sole + brush) * Math.Min(1,(wave.Length-i)/480.0));
            }
            return wave;
        }

        // A pair of light mechanical taps. Silence between ticks comes from
        // the menu clock, with no simulation or deck behind the closed door.
        private static short[] Escapement(int hz)
        {
            var wave = new short[Rate / 13];
            uint seed = (uint)hz;
            for (int i = 0; i < wave.Length; ++i)
            {
                double t = (double)i / Rate;
                double click = Decay(t,.006) + .54 * Decay(t-.022,.008);
                wave[i] = (short)(click * (490 * Math.Sin(Tau*hz*t) + 570 * Noise(ref seed)));
            }
            return wave;
        }

        // Four little casters on office tiles. Colour the running surface,
        // add the front and back contacts at seams, crossfade the loop joint.
        private static short[] Casters()
        {
            const int length = Rate * 6 / 5, overlap = Rate / 16;
            var wave = new short[length];
            double deep = 0, low = 0, mid = 0, high = 0;
            uint seed = 16984;
            for (int i = 0; i < length + overlap; ++i)
            {
                double white = Noise(ref seed);
                deep += .003 * (white - deep);
                low += .027 * (white - low);
                mid += .076 * (white - mid);
                high += .24 * (white - high);
                double t = (double)i / Rate;
                double rumble = 6.8 * (low-deep) + 2.0 * (mid-low) + .47 * (high-mid);
                double tread = 1 + .21 * Math.Sin(Tau * 8.7*t) + .13 * Math.Sin(Tau * 15.4*t);
                double seam = t % .30;
                double clack = Decay(seam,.013) + .57 * Decay(seam-.063,.010);
                double value = 1250 * (tread * rumble + clack * (Math.Sin(Tau*256*t) + 3.2*(high-low)));
                if (i < length) wave[i] = (short)value;
                else
                {
                    int j = i-length;
                    double blend = (double)j / overlap;
                    wave[j] = (short)(wave[j]*blend + value*(1-blend));
                }
            }
            return wave;
        }
    }
}
