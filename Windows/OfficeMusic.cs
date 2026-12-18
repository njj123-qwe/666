using System;

namespace OffDuty.Desktop
{
    // Zero-asset procedural 48 kHz High-Pressure Office-Escape Funk-Synth BGM.
    // Shifts smoothly from 122 BPM corporate heist groove into 146 BPM +1 semitone
    // overtime panic overdrive in the final 30s or during the 50F Chairman Mech battle.
    internal sealed class OfficeMusic
    {
        private const double Tau = Math.PI * 2.0;
        private const int SampleRate = GameMixer.SampleRate;
        private const int StepsPerBar = 16;
        private const int PatternSteps = 64; // 4 bars

        // 4-bar D-minor funk bassline (Hz; 0 = rest)
        private static readonly double[] BassHz = {
            73.42, 0, 73.42, 87.31, 98.00, 0, 110.00, 0,
            73.42, 0, 65.41, 73.42, 87.31, 0, 98.00, 87.31,
            98.00, 0, 98.00, 110.00, 116.54, 0, 130.81, 0,
            65.41, 0, 73.42, 0, 110.00, 98.00, 87.31, 82.41,
            73.42, 0, 73.42, 87.31, 98.00, 0, 110.00, 130.81,
            116.54, 0, 110.00, 98.00, 87.31, 0, 73.42, 0,
            98.00, 0, 110.00, 0, 130.81, 0, 116.54, 110.00,
            110.00, 0, 82.41, 0, 110.00, 130.81, 146.83, 0
        };

        // Syncopated electric-piano / synth stab roots per bar (Dm7, Gm7, C9, A7)
        private static readonly double[,] ChordsHz = {
            { 293.66, 349.23, 440.00, 523.25 },
            { 293.66, 349.23, 440.00, 523.25 },
            { 261.63, 329.63, 392.00, 466.16 },
            { 220.00, 277.18, 329.63, 392.00 }
        };

        // Urgent overtime panic synth arpeggio (D minor pentatonic high pulse)
        private static readonly double[] ArpHz = {
            587.33, 698.46, 880.00, 1046.50, 880.00, 698.46, 783.99, 698.46,
            587.33, 523.25, 587.33, 698.46, 880.00, 1046.50, 1174.66, 880.00
        };

        private bool active, urgent;
        private double stepPos, env, bassPhase, arpPhase, kickPhase;
        private readonly double[] chordPhase = new double[4];
        private double bassFreq, arpFreq;
        private double bassAge = 10, chordAge = 10, arpAge = 10, kickAge = 10, hatAge = 10, rimAge = 10;
        private int barIndex;
        private uint rng = 0x51a7c3u;

        internal void Clear()
        {
            active = false;
            urgent = false;
            env = 0;
            stepPos = 0;
            bassAge = chordAge = arpAge = kickAge = hatAge = rimAge = 10;
        }

        internal void Observe(bool playing, bool panic)
        {
            active = playing;
            urgent = panic;
        }

        private void TriggerStep(int step, double pitchMult)
        {
            int idx = step % PatternSteps;
            int local = step % StepsPerBar;
            barIndex = (idx / StepsPerBar) & 3;

            double b = BassHz[idx];
            if (b > 0)
            {
                bassFreq = b * pitchMult;
                bassAge = 0;
            }

            // Syncopated funky Rhodes stabs on off-beats (2, 7, 10, 14)
            if (local == 2 || local == 7 || local == 10 || (urgent && local == 14))
                chordAge = 0;

            // Punchy kick on 0, 6, 8, 14 (and extra urgent pulse on 12)
            if (local == 0 || local == 6 || local == 8 || local == 14 || (urgent && local == 12))
            {
                kickAge = 0;
                kickPhase = 0;
            }

            // Crisp corporate clock rim-click on backbeats 4 and 12
            if (local == 4 || local == 12)
                rimAge = 0;

            // Tight 16th hi-hat groove (louder on off-beats)
            if ((local & 1) == 1 || urgent)
                hatAge = 0;

            // Urgent overtime high synth pulse
            if (urgent)
            {
                arpFreq = ArpHz[local] * pitchMult;
                arpAge = 0;
            }
        }

        internal void Add(int[] centre, int[] side, int n, double volume, int priority, int foreground)
        {
            if (volume <= 0 || (!active && env < 0.0004)) return;
            double bpm = urgent ? 146.0 : 122.0;
            double stepsPerSample = (bpm / 60.0) * 4.0 / SampleRate;
            double pitchMult = urgent ? 1.059463 : 1.0; // +1 semitone overdrive tension
            const double dt = 1.0 / SampleRate;
            const double baseLevel = 3450.0;

            for (int i = 0; i < n; ++i)
            {
                double targetEnv = active ? 1.0 : 0.0;
                env += (targetEnv - env) * (active ? 0.00018 : 0.0022);
                if (env < 0.0002 && !active) { env = 0; break; }

                int prevStep = (int)Math.Floor(stepPos);
                stepPos += stepsPerSample;
                int curStep = (int)Math.Floor(stepPos);
                if (curStep != prevStep || (prevStep == 0 && stepPos - stepsPerSample == 0))
                    TriggerStep(curStep, pitchMult);

                // 1. Warm slap-bass (fundamental + punchy 2nd harmonic)
                double bass = 0;
                if (bassAge < 0.28)
                {
                    bassPhase += Tau * bassFreq * dt;
                    if (bassPhase > Tau) bassPhase -= Tau;
                    double bEnv = Math.Min(1.0, bassAge * 260.0) * Math.Exp(-bassAge * 11.5);
                    bass = (0.76 * Math.Sin(bassPhase) + 0.24 * Math.Sin(bassPhase * 2.0)) * bEnv;
                    bassAge += dt;
                }

                // 2. Crisp Rhodes / electric-piano minor-7 chord stab (slight stereo shimmer)
                double chordL = 0, chordR = 0;
                if (chordAge < 0.34)
                {
                    double cEnv = Math.Min(1.0, chordAge * 180.0) * Math.Exp(-chordAge * 9.5);
                    for (int k = 0; k < 4; ++k)
                    {
                        chordPhase[k] += Tau * ChordsHz[barIndex, k] * pitchMult * dt;
                        if (chordPhase[k] > Tau) chordPhase[k] -= Tau;
                        double voice = Math.Sin(chordPhase[k]) * 0.23;
                        if ((k & 1) == 0) chordL += voice; else chordR += voice;
                    }
                    chordL *= cEnv;
                    chordR *= cEnv;
                    chordAge += dt;
                }

                // 3. Punchy kick drum (132 Hz -> 46 Hz)
                double kick = 0;
                if (kickAge < 0.14)
                {
                    double kFreq = 46.0 + 88.0 * Math.Exp(-kickAge * 42.0);
                    kickPhase += Tau * kFreq * dt;
                    kick = Math.Sin(kickPhase) * Math.Exp(-kickAge * 24.0) * 0.62;
                    kickAge += dt;
                }

                // 4. Crisp hi-hat & office rim-tick percussion
                double perc = 0;
                if (hatAge < 0.045 || rimAge < 0.055)
                {
                    rng = unchecked(1664525u * rng + 1013904223u);
                    double white = (rng / 2147483648.0) - 1.0;
                    if (hatAge < 0.045)
                    {
                        perc += white * Math.Exp(-hatAge * 92.0) * (urgent ? 0.22 : 0.16);
                        hatAge += dt;
                    }
                    if (rimAge < 0.055)
                    {
                        perc += (Math.Sin(Tau * 920.0 * rimAge) * 0.55 + white * 0.35) * Math.Exp(-rimAge * 68.0) * 0.26;
                        rimAge += dt;
                    }
                }

                // 5. Overtime Panic Synth Arpeggio pulse
                double arp = 0;
                if (urgent && arpAge < 0.14)
                {
                    arpPhase += Tau * arpFreq * dt;
                    if (arpPhase > Tau) arpPhase -= Tau;
                    double aEnv = Math.Min(1.0, arpAge * 240.0) * Math.Exp(-arpAge * 18.0);
                    arp = (0.7 * Math.Sin(arpPhase) + 0.3 * Math.Sin(arpPhase * 3.0)) * aEnv * 0.28;
                    arpAge += dt;
                }

                double duck = i < priority ? 0.34 : i < foreground ? 0.66 : 1.0;
                double gain = volume * env * duck * baseLevel;
                double mid = (bass * 0.68 + (chordL + chordR) * 0.52 + kick + perc + arp) * gain;
                double stereoSide = ((chordR - chordL) * 0.38 + (arp * 0.24)) * gain;
                centre[i] += (int)mid;
                side[i] += (int)stereoSide;
            }
        }
    }
}
