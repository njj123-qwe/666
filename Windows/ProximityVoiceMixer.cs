using System;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Real-time 48 kHz 3D Proximity Voice Chat DSP mixer.
    // Applies inverse-distance attenuation, head-relative stereo panning, instant elevator-door
    // cutoff across floors/rides, and a comedic 520 Hz groggy muffle when a teammate is 996 Downed!
    internal sealed class ProximityVoiceMixer
    {
        private const int Upsample = GameMixer.SampleRate / VoiceCodec.SampleRate; // 3x (16 kHz -> 48 kHz)
        private const int RingSize = 960 * 12; // 240 ms jitter buffer @ 48 kHz per speaker
        private const double FullGainDistance = 2.4;
        private const double MaxAudibleDistance = 17.0;

        private sealed class Channel
        {
            public readonly short[] Ring = new short[RingSize];
            public int Read, Write, Count;
            public short LastIn;
            public double Gain, TargetGain, Pan, TargetPan, Muffle, TargetMuffle;
            public double Lowpass, TremoloPhase;
            public int ActiveSamples;
            public double Level;

            public void Clear()
            {
                Array.Clear(Ring, 0, Ring.Length);
                Read = Write = Count = ActiveSamples = 0;
                LastIn = 0;
                Gain = TargetGain = Pan = TargetPan = Muffle = TargetMuffle = 0;
                Lowpass = TremoloPhase = Level = 0;
            }
        }

        private readonly Channel[] channels = { new Channel(), new Channel(), new Channel(), new Channel() };
        internal bool Enabled { get; set; }

        internal int SpeakingMask
        {
            get
            {
                int mask = 0;
                for (int i = 0; i < channels.Length; ++i)
                    if (channels[i].ActiveSamples > 0 && channels[i].Level > 0.02) mask |= 1 << i;
                return mask;
            }
        }

        internal double SlotLevel(int slot)
        {
            return slot >= 0 && slot < channels.Length ? channels[slot].Level : 0;
        }

        internal void Clear()
        {
            for (int i = 0; i < channels.Length; ++i) channels[i].Clear();
        }

        internal void PushFrame(int slot, short[] pcm16k)
        {
            if (!Enabled || slot < 0 || slot >= channels.Length || pcm16k == null || pcm16k.Length < VoiceCodec.FrameSamples)
                return;
            var ch = channels[slot];
            // Linear 3x upsample (16 kHz -> 48 kHz) into ring buffer
            short prev = ch.LastIn;
            for (int i = 0; i < VoiceCodec.FrameSamples; ++i)
            {
                short cur = pcm16k[i];
                for (int k = 0; k < Upsample; ++k)
                {
                    if (ch.Count >= RingSize)
                    {
                        ch.Read = (ch.Read + 1) % RingSize;
                        --ch.Count;
                    }
                    double f = (k + 1) / (double)Upsample;
                    ch.Ring[ch.Write] = (short)(prev + (cur - prev) * f);
                    ch.Write = (ch.Write + 1) % RingSize;
                    ++ch.Count;
                }
                prev = cur;
            }
            ch.LastIn = prev;
            ch.ActiveSamples = GameMixer.SampleRate / 4; // 250 ms speaking HUD hang-time
        }

        internal void Observe(Snapshot state, OfficeEffects fx, int listenerSlot, PlayerBody listener, PlayerBody[] people)
        {
            if (!Enabled || state == null || people == null)
            {
                for (int i = 0; i < channels.Length; ++i) channels[i].TargetGain = 0;
                return;
            }
            var right = PlanPoint.Right(listener.Yaw);
            for (int i = 0; i < channels.Length; ++i)
            {
                var ch = channels[i];
                if (i == listenerSlot || i >= people.Length || !state.Connected.Contains(i))
                {
                    ch.TargetGain = 0;
                    continue;
                }
                var peer = people[i];
                // Instant elevator-door cutoff when on different floors or riding inside sealed lift!
                if (listener.RideTicks > 0 || peer.Floor != listener.Floor)
                {
                    ch.TargetGain = 0;
                    ch.Gain = 0;
                    ch.TargetMuffle = 1.0;
                    continue;
                }
                double liftScale = 1.0;
                double muffle = 0.0;
                if (peer.RideTicks > 0)
                {
                    // Brief muffled comedic fade while elevator door closes, then total silence!
                    if (peer.RideTicks <= LiftRide.Opening) { liftScale = 0.14; muffle = 1.0; }
                    else { ch.TargetGain = 0; ch.Gain = 0; ch.TargetMuffle = 1.0; continue; }
                }
                var diff = peer.Position - listener.Position;
                double dist = diff.Length;
                if (dist >= MaxAudibleDistance)
                {
                    ch.TargetGain = 0;
                    continue;
                }
                double prox = dist <= FullGainDistance ? 1.0
                    : Math.Pow((MaxAudibleDistance - dist) / (MaxAudibleDistance - FullGainDistance), 2.0);
                double pan = dist < 0.25 ? 0.0 : 0.82 * (diff.X * right.X + diff.Y * right.Y) / dist;

                // 996 Burnout Downed teammates sound groggy & muffled!
                if (fx != null && fx.Showdown != null && i < fx.Showdown.Count && fx.Showdown.Kit(i).Downed(state.Tick))
                    muffle = 1.0;

                ch.TargetGain = prox * liftScale;
                ch.TargetPan = pan;
                ch.TargetMuffle = muffle;
            }
        }

        internal void Add(int[] centre, int[] side, int n, double volume, out bool anyAudible)
        {
            anyAudible = false;
            if (!Enabled || volume <= 0) return;
            for (int c = 0; c < channels.Length; ++c)
            {
                var ch = channels[c];
                if (ch.ActiveSamples > 0) ch.ActiveSamples = Math.Max(0, ch.ActiveSamples - n);
                if (ch.Count == 0)
                {
                    ch.Level *= 0.82;
                    continue;
                }
                double peak = 0;
                for (int i = 0; i < n; ++i)
                {
                    if (ch.Count == 0) break;
                    short s = ch.Ring[ch.Read];
                    ch.Read = (ch.Read + 1) % RingSize;
                    --ch.Count;

                    ch.Gain += 0.008 * (ch.TargetGain - ch.Gain);
                    ch.Pan += 0.01 * (ch.TargetPan - ch.Pan);
                    ch.Muffle += 0.008 * (ch.TargetMuffle - ch.Muffle);
                    if (ch.Gain < 0.0005) continue;

                    double sample = s;
                    // 520 Hz 1-pole lowpass + groggy 6 Hz tremolo when 996 Downed or behind closing lift door
                    ch.Lowpass += 0.068 * (sample - ch.Lowpass);
                    if (ch.Muffle > 0.01)
                    {
                        ch.TremoloPhase += (2.0 * Math.PI * 6.0) / GameMixer.SampleRate;
                        if (ch.TremoloPhase > 2.0 * Math.PI) ch.TremoloPhase -= 2.0 * Math.PI;
                        double groggy = ch.Lowpass * (0.80 + 0.20 * Math.Sin(ch.TremoloPhase));
                        sample = sample * (1.0 - ch.Muffle) + groggy * ch.Muffle;
                    }

                    double level = sample * ch.Gain * volume * 0.92;
                    double abs = Math.Abs(level) / 24000.0;
                    if (abs > peak) peak = abs;
                    int val = (int)level;
                    centre[i] += val;
                    side[i] += (int)(val * ch.Pan);
                    anyAudible = true;
                }
                ch.Level = Math.Min(1.0, Math.Max(ch.Level * 0.72, peak));
            }
        }
    }
}
