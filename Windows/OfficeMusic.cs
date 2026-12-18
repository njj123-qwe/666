using System;

namespace OffDuty.Desktop
{
    // Studio-grade procedural 48 kHz Corporate Heist Funk-Jazz-Rock OST.
    // Features an evolving 8-bar progression (Dm9 -> Gm9 -> C13 -> A7#9 -> Bbmaj7 -> Gm7 -> Em7b5 -> A7alt)
    // with FM slap bass, stereo detuned Rhodes electric piano, punchy brass/clavinet melody hook,
    // acoustic kick/snare/ghost-notes/tom-fills, and stereo studio early-reflection glue.
    // Smoothly shifts from 124 BPM heist groove to 146 BPM (+1 semitone) overtime overdrive in the final 30s
    // or during the 50F Chairman Mech finale.
    internal sealed class OfficeMusic
    {
        private const double Tau = Math.PI * 2.0;
        private const int SampleRate = GameMixer.SampleRate;
        private const int StepsPerBar = 16;
        private const int Bars = 8;
        private const int PatternSteps = StepsPerBar * Bars; // 128 steps = 8 bars

        // 8-bar funky slap-bassline (Hz; 0 = rest)
        private static readonly double[] BassHz = {
            // Bar 0: Dm9
            73.42, 0, 73.42, 87.31, 98.00, 0, 110.00, 0,
            73.42, 0, 65.41, 73.42, 87.31, 0, 98.00, 87.31,
            // Bar 1: Gm9
            98.00, 0, 98.00, 110.00, 116.54, 0, 130.81, 0,
            98.00, 0, 87.31, 98.00, 116.54, 0, 110.00, 98.00,
            // Bar 2: C13
            65.41, 0, 65.41, 82.41, 98.00, 0, 116.54, 0,
            65.41, 0, 73.42, 82.41, 98.00, 0, 110.00, 98.00,
            // Bar 3: A7#9 turnaround
            55.00, 0, 55.00, 69.30, 82.41, 0, 98.00, 0,
            110.00, 0, 98.00, 82.41, 69.30, 73.42, 82.41, 0,
            // Bar 4: Bbmaj7 (B-section heist lift)
            58.27, 0, 58.27, 73.42, 87.31, 0, 110.00, 0,
            58.27, 0, 73.42, 87.31, 110.00, 0, 98.00, 87.31,
            // Bar 5: Gm7
            98.00, 0, 98.00, 87.31, 73.42, 0, 98.00, 116.54,
            130.81, 0, 116.54, 110.00, 98.00, 0, 87.31, 0,
            // Bar 6: Em7b5 (tension climb)
            82.41, 0, 82.41, 98.00, 116.54, 0, 146.83, 0,
            82.41, 0, 98.00, 116.54, 130.81, 0, 116.54, 98.00,
            // Bar 7: A7alt explosive turnaround
            110.00, 0, 82.41, 0, 110.00, 130.81, 146.83, 0,
            110.00, 98.00, 82.41, 69.30, 55.00, 65.41, 69.30, 0
        };

        // 8-bar jazzy stereo Rhodes chord voicings (4 voices per bar)
        private static readonly double[,] ChordsHz = {
            { 293.66, 349.23, 440.00, 523.25 }, // Bar 0: Dm7/9
            { 293.66, 349.23, 392.00, 466.16 }, // Bar 1: Gm7
            { 261.63, 329.63, 466.16, 587.33 }, // Bar 2: C9/13
            { 277.18, 329.63, 392.00, 523.25 }, // Bar 3: A7#9
            { 233.08, 293.66, 349.23, 440.00 }, // Bar 4: Bbmaj7
            { 293.66, 349.23, 392.00, 466.16 }, // Bar 5: Gm7
            { 293.66, 329.63, 392.00, 466.16 }, // Bar 6: Em7b5
            { 277.18, 392.00, 466.16, 659.25 }  // Bar 7: A7alt
        };

        // Catchy 8-bar syncopated brass/clavinet Corporate Heist melody hook (0 = rest)
        private static readonly double[] LeadHz = {
            // Bar 0: signature heist motif
            587.33, 0, 698.46, 0, 880.00, 0, 783.99, 698.46,
            0, 587.33, 0, 523.25, 587.33, 0, 0, 0,
            // Bar 1: playful answer
            783.99, 0, 698.46, 0, 587.33, 0, 466.16, 0,
            523.25, 0, 587.33, 698.46, 0, 0, 0, 0,
            // Bar 2: C13 upward bounce
            659.25, 0, 783.99, 0, 880.00, 0, 1046.50, 0,
            880.00, 783.99, 659.25, 0, 587.33, 0, 0, 0,
            // Bar 3: brass punch turnaround
            554.37, 0, 0, 659.25, 0, 0, 783.99, 0,
            880.00, 0, 783.99, 659.25, 554.37, 0, 0, 0,
            // Bar 4: Bbmaj7 soaring hook
            880.00, 0, 932.33, 0, 1046.50, 0, 880.00, 0,
            698.46, 0, 587.33, 698.46, 880.00, 0, 0, 0,
            // Bar 5: funky syncopated slide
            783.99, 0, 698.46, 587.33, 0, 698.46, 783.99, 0,
            932.33, 0, 880.00, 0, 783.99, 0, 0, 0,
            // Bar 6: Em7b5 suspense climb
            659.25, 0, 783.99, 0, 932.33, 0, 1174.66, 0,
            1046.50, 0, 932.33, 0, 783.99, 0, 659.25, 0,
            // Bar 7: triumphant heist stabs!
            880.00, 0, 0, 880.00, 0, 932.33, 880.00, 0,
            659.25, 0, 554.37, 0, 440.00, 0, 0, 0
        };

        // Urgent overtime high-energy synth arpeggio (D minor pentatonic overdrive)
        private static readonly double[] ArpHz = {
            587.33, 698.46, 880.00, 1046.50, 880.00, 698.46, 783.99, 698.46,
            587.33, 523.25, 587.33, 698.46, 880.00, 1046.50, 1174.66, 1046.50
        };

        private bool active, urgent;
        private double stepPos, env;
        private double bassPhase, leadPhase, leadDetunePhase, arpPhase, kickPhase, snarePhase, tomPhase;
        private readonly double[] chordPhaseL = new double[4];
        private readonly double[] chordPhaseR = new double[4];
        private double bassFreq, leadFreq, arpFreq, tomFreq;
        private double bassAccent = 1.0, snareLevel = 1.0, hatDecay = 82.0, hatLevel = 0.16;
        private double bassAge = 10, chordAge = 10, leadAge = 10, arpAge = 10;
        private double kickAge = 10, snareAge = 10, hatAge = 10, tomAge = 10;
        private double bassLp, leadLp, snareLp, hatPrev;
        private int barIndex;
        private uint rng = 0x51a7c3u;

        // Lightweight fixed stereo studio early-reflection delay buffers (~26ms L, ~37ms R)
        private readonly double[] revL = new double[1248];
        private readonly double[] revR = new double[1776];
        private int revPosL, revPosR;

        internal void Clear()
        {
            active = false;
            urgent = false;
            env = 0;
            stepPos = 0;
            bassAge = chordAge = leadAge = arpAge = kickAge = snareAge = hatAge = tomAge = 10;
            bassLp = leadLp = snareLp = hatPrev = 0;
            Array.Clear(revL, 0, revL.Length);
            Array.Clear(revR, 0, revR.Length);
            revPosL = revPosR = 0;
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
            barIndex = (idx / StepsPerBar) & 7;

            // 1. Slap Electric Bass (extra slap-pop accent on downbeats & syncopated peaks)
            double b = BassHz[idx];
            if (b > 0)
            {
                bassFreq = b * pitchMult;
                bassAccent = (local == 0 || local == 6 || local == 10 || local == 14) ? 1.15 : 0.78;
                bassAge = 0;
            }

            // 2. Syncopated stereo Rhodes chord stabs
            if (local == 0 || local == 2 || local == 7 || local == 10 || (urgent && local == 14))
                chordAge = 0;

            // 3. Catchy Brass/Clavinet Lead Melody Hook
            double l = LeadHz[idx];
            if (l > 0)
            {
                leadFreq = l * pitchMult;
                leadAge = 0;
            }

            // 4. Punchy Acoustic Kick (funk pocket: 0, 6, 8, 14; urgent four-on-the-floor drive)
            if (local == 0 || local == 6 || local == 8 || local == 14 || (urgent && (local == 4 || local == 12)))
            {
                kickAge = 0;
                kickPhase = 0;
            }

            // 5. Crisp Acoustic Snare on 4 & 12 + lively funk ghost notes on 7 & 15
            if (local == 4 || local == 12)
            {
                snareAge = 0;
                snarePhase = 0;
                snareLevel = 1.0;
            }
            else if ((local == 7 || local == 15) && (barIndex != 3 && barIndex != 7))
            {
                snareAge = 0;
                snarePhase = 0;
                snareLevel = 0.30;
            }

            // 6. Bar 3 & Bar 7 descending tom turnaround fill!
            if ((barIndex == 3 || barIndex == 7) && local >= 13)
            {
                tomFreq = (local == 13 ? 196.0 : local == 14 ? 152.0 : 112.0) * pitchMult;
                tomAge = 0;
                tomPhase = 0;
            }

            // 7. 16th Hi-Hat & Shaker pocket (open-hat lift on step 14)
            if (local == 14)
            {
                hatAge = 0;
                hatDecay = 18.0;
                hatLevel = urgent ? 0.23 : 0.18;
            }
            else if ((local & 1) == 1 || (local & 3) == 0 || urgent)
            {
                hatAge = 0;
                hatDecay = (local & 1) == 1 ? 68.0 : 105.0;
                hatLevel = (local & 1) == 1 ? (urgent ? 0.21 : 0.16) : 0.09;
            }

            // 8. Urgent Overtime High-Energy Synth Arpeggio
            if (urgent)
            {
                arpFreq = ArpHz[local] * pitchMult;
                arpAge = 0;
            }
        }

        internal void Add(int[] centre, int[] side, int n, double volume, int priority, int foreground)
        {
            if (volume <= 0 || (!active && env < 0.0004)) return;
            double bpm = urgent ? 146.0 : 124.0;
            double stepsPerSample = (bpm / 60.0) * 4.0 / SampleRate;
            double pitchMult = urgent ? 1.059463 : 1.0; // +1 semitone overdrive tension
            const double dt = 1.0 / SampleRate;
            const double baseLevel = 3350.0;

            for (int i = 0; i < n; ++i)
            {
                double targetEnv = active ? 1.0 : 0.0;
                env += (targetEnv - env) * (active ? 0.00022 : 0.0028);
                if (env < 0.0002 && !active)
                {
                    env = 0;
                    Array.Clear(revL, 0, revL.Length);
                    Array.Clear(revR, 0, revR.Length);
                    break;
                }

                int prevStep = (int)Math.Floor(stepPos);
                stepPos += stepsPerSample;
                int curStep = (int)Math.Floor(stepPos);
                if (curStep != prevStep || (prevStep == 0 && stepPos - stepsPerSample == 0))
                    TriggerStep(curStep, pitchMult);

                // 1. FM Slap Electric Bass with resonant lowpass sweep
                double bass = 0;
                if (bassAge < 0.30)
                {
                    bassPhase += Tau * bassFreq * dt;
                    if (bassPhase > Tau) bassPhase -= Tau;
                    double slapMod = 1.45 * bassAccent * Math.Exp(-bassAge * 48.0);
                    double rawBass = 0.72 * Math.Sin(bassPhase + slapMod * Math.Sin(bassPhase * 2.0))
                        + 0.28 * Math.Sin(bassPhase * 2.0);
                    double bEnv = Math.Min(1.0, bassAge * 320.0) * Math.Exp(-bassAge * 10.5);
                    double cutoff = 0.12 + 0.36 * Math.Exp(-bassAge * 26.0);
                    bassLp += cutoff * (rawBass - bassLp);
                    bass = Math.Tanh(bassLp * 1.45) * bEnv * bassAccent;
                    bassAge += dt;
                }
                else bassLp *= 0.99;

                // 2. Warm Stereo Detuned Rhodes Electric Piano (tine attack + chorus shimmer)
                double chordL = 0, chordR = 0;
                if (chordAge < 0.42)
                {
                    double cEnv = Math.Min(1.0, chordAge * 210.0) * Math.Exp(-chordAge * 7.6);
                    double tine = Math.Exp(-chordAge * 38.0) * 0.24;
                    for (int k = 0; k < 4; ++k)
                    {
                        double f = ChordsHz[barIndex, k] * pitchMult;
                        chordPhaseL[k] += Tau * (f - 0.38) * dt;
                        chordPhaseR[k] += Tau * (f + 0.38) * dt;
                        if (chordPhaseL[k] > Tau) chordPhaseL[k] -= Tau;
                        if (chordPhaseR[k] > Tau) chordPhaseR[k] -= Tau;
                        double vL = (Math.Sin(chordPhaseL[k]) + tine * Math.Sin(chordPhaseL[k] * 4.0)) * 0.21;
                        double vR = (Math.Sin(chordPhaseR[k]) + tine * Math.Sin(chordPhaseR[k] * 4.0)) * 0.21;
                        double panW = (k & 1) == 0 ? 0.68 : 0.32;
                        chordL += vL * panW + vR * (1.0 - panW);
                        chordR += vR * panW + vL * (1.0 - panW);
                    }
                    chordL *= cEnv;
                    chordR *= cEnv;
                    chordAge += dt;
                }

                // 3. Punchy Brass / Clavinet Heist Melody Hook (stereo detuned saw-brass)
                double leadL = 0, leadR = 0;
                if (leadAge < 0.34)
                {
                    leadPhase += Tau * leadFreq * dt;
                    leadDetunePhase += Tau * (leadFreq * 1.0038) * dt;
                    if (leadPhase > Tau) leadPhase -= Tau;
                    if (leadDetunePhase > Tau) leadDetunePhase -= Tau;
                    double lEnv = Math.Min(1.0, leadAge * 190.0) * Math.Exp(-leadAge * 9.2);
                    double bright = Math.Exp(-leadAge * 14.0);
                    double brassA = 0.62 * Math.Sin(leadPhase) + (0.28 + 0.16 * bright) * Math.Sin(leadPhase * 2.0)
                        + (0.14 * bright) * Math.Sin(leadPhase * 3.0);
                    double brassB = 0.62 * Math.Sin(leadDetunePhase) + (0.28 + 0.16 * bright) * Math.Sin(leadDetunePhase * 2.0)
                        + (0.14 * bright) * Math.Sin(leadDetunePhase * 3.0);
                    double lRaw = (brassA + brassB) * 0.5;
                    leadLp += (0.18 + 0.34 * bright) * (lRaw - leadLp);
                    double lTone = Math.Tanh(leadLp * 1.35) * lEnv * (urgent ? 0.44 : 0.38);
                    leadL = lTone * 0.88 + (brassA - brassB) * lEnv * 0.12;
                    leadR = lTone * 0.88 - (brassA - brassB) * lEnv * 0.12;
                    leadAge += dt;
                }
                else leadLp *= 0.99;

                // 4. Layered Acoustic Kick (sub-body + beater click)
                double kick = 0;
                if (kickAge < 0.16)
                {
                    double kFreq = 46.0 + 112.0 * Math.Exp(-kickAge * 48.0);
                    kickPhase += Tau * kFreq * dt;
                    double body = Math.Sin(kickPhase) * Math.Exp(-kickAge * 21.0);
                    double beater = Math.Sin(Tau * 2100.0 * kickAge) * Math.Exp(-kickAge * 280.0) * 0.32;
                    kick = Math.Tanh((body + beater) * 1.25) * 0.64;
                    kickAge += dt;
                }

                // 5. Acoustic Snare + Ghost Notes + Hi-Hat + Tom Turnaround Fill
                double percL = 0, percR = 0;
                if (hatAge < 0.085 || snareAge < 0.12 || tomAge < 0.16)
                {
                    rng = unchecked(1664525u * rng + 1013904223u);
                    double white = (rng / 2147483648.0) - 1.0;
                    double hpNoise = white - hatPrev;
                    hatPrev = white * 0.72;

                    if (hatAge < 0.085)
                    {
                        double sheen = Math.Sin(Tau * 3920.0 * hatAge) * 0.24;
                        double hat = (hpNoise * 0.82 + sheen) * Math.Exp(-hatAge * hatDecay) * hatLevel;
                        percL += hat * 0.76;
                        percR += hat * 1.18;
                        hatAge += dt;
                    }
                    if (snareAge < 0.12)
                    {
                        double sFreq = 142.0 + 62.0 * Math.Exp(-snareAge * 65.0);
                        snarePhase += Tau * sFreq * dt;
                        snareLp += 0.34 * (white - snareLp);
                        double wires = (white - snareLp * 0.65) * Math.Exp(-snareAge * 36.0) * 0.56;
                        double shell = Math.Sin(snarePhase) * Math.Exp(-snareAge * 48.0) * 0.54;
                        double sn = Math.Tanh((shell + wires) * 1.2) * 0.42 * snareLevel;
                        percL += sn * 1.05;
                        percR += sn * 0.95;
                        snareAge += dt;
                    }
                    if (tomAge < 0.16)
                    {
                        double tFreq = tomFreq * (0.72 + 0.52 * Math.Exp(-tomAge * 32.0));
                        tomPhase += Tau * tFreq * dt;
                        double tom = Math.Sin(tomPhase) * Math.Exp(-tomAge * 19.0) * 0.46;
                        percL += tom * 1.15;
                        percR += tom * 0.85;
                        tomAge += dt;
                    }
                }

                // 6. Urgent Overtime High-Energy Synth Arpeggio
                double arpL = 0, arpR = 0;
                if (urgent && arpAge < 0.14)
                {
                    arpPhase += Tau * arpFreq * dt;
                    if (arpPhase > Tau) arpPhase -= Tau;
                    double aEnv = Math.Min(1.0, arpAge * 260.0) * Math.Exp(-arpAge * 19.0);
                    double aVal = (0.68 * Math.Sin(arpPhase) + 0.32 * Math.Sin(arpPhase * 3.0)) * aEnv * 0.26;
                    arpL = aVal * 1.18;
                    arpR = aVal * 0.82;
                    arpAge += dt;
                }

                // Stereo bus mix + studio early-reflection room glue
                double dryL = bass * 0.64 + chordL * 0.56 + leadL + kick + percL + arpL;
                double dryR = bass * 0.64 + chordR * 0.56 + leadR + kick + percR + arpR;

                double wetL = revL[revPosL];
                double wetR = revR[revPosR];
                double sendL = chordL * 0.36 + leadL * 0.42 + percL * 0.22 + arpL * 0.30;
                double sendR = chordR * 0.36 + leadR * 0.42 + percR * 0.22 + arpR * 0.30;
                revL[revPosL] = sendL + wetR * 0.16;
                revR[revPosR] = sendR + wetL * 0.16;
                if (++revPosL >= revL.Length) revPosL = 0;
                if (++revPosR >= revR.Length) revPosR = 0;

                double outL = Math.Tanh((dryL + wetL * 0.22) * 0.92);
                double outR = Math.Tanh((dryR + wetR * 0.22) * 0.92);

                double duck = i < priority ? 0.34 : i < foreground ? 0.56 : 1.0;
                double gain = volume * env * duck * baseLevel;
                double mid = (outL + outR) * 0.5 * gain;
                double stereoSide = (outR - outL) * 0.5 * gain;
                centre[i] += (int)mid;
                side[i] += (int)stereoSide;
            }
        }
    }
}
