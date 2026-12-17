using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4bMixCase
    {
        private static readonly Cue[] Edges = {Cue.OffDuty,Cue.Load,Cue.Skid,Cue.Recall,Cue.Delivered,Cue.Wax,Cue.Train};
        private static readonly HashSet<Cue> seen = new HashSet<Cue>();
        private static int failures;

        private sealed class Tape
        {
            private readonly GameFlow game;
            private readonly OfficeAssets assets;
            private readonly GameMixer dry, split;
            private readonly List<short> actual = new List<short>(), original = new List<short>();
            private readonly short[] reference = new short[960], block = new short[480];
            private readonly List<KeyValuePair<Cue,int>> hits = new List<KeyValuePair<Cue,int>>();
            private int different, worst;

            internal Tape(GameFlow flow, OfficeAssets content)
            {
                game = flow;
                assets = content;
                dry = new GameMixer(assets);
                split = new GameMixer(assets);
                foreach (var mixer in new[]{dry,split})
                {
                    mixer.Apply(game.Settings);
                    mixer.Open(game.Session.Simulation.Current.RoundId);
                }
                Observe();
            }

            private void Observe()
            {
                var sim = game.Session.Simulation;
                var effects = sim.Effects;
                var state = sim.Current;
                dry.Present(state,effects,0,game.Brake);
                // Repeated presentation and the real device block size
                // must match one 20 ms production call sample for sample.
                for (int i = 0; i < 2; ++i)
                    split.Listen(state,effects,0,game.Brake,true,sim.Player(0),sim.Cart,default(PassengerBody));
                foreach (var cue in Edges)
                    if ((effects.Pulse.Flags & cue) != 0)
                        hits.Add(new KeyValuePair<Cue,int>(cue,actual.Count));
            }

            internal void CheckBlock(short[] samples)
            {
                Observe();
                dry.Mix(reference);
                actual.AddRange(samples);
                original.AddRange(reference);
                for (int i = 0; i < 2; ++i)
                {
                    split.Mix(block);
                    for (int j = 0; j < block.Length; ++j)
                    {
                        int delta = Math.Abs(samples[i * block.Length + j] - block[j]);
                        if (delta != 0) ++different;
                        worst = Math.Max(delta,worst);
                    }
                }
            }

            internal void Finish(string key)
            {
                var data = actual.ToArray();
                W4bPcm.Save("trip-" + key,data);
                int peak = W4bPcm.Peak(data);
                int clips = data.Count(s => Math.Abs((int)s) >= 32767);
                int audible = 0;
                for (int j = 0; j < data.Length; j += 960)
                    if (W4bPcm.Rms(data,j,960) >= 32) ++audible;
                Console.WriteLine("{0} frames {1}/{2} above -60 dBFS, peak {3} clip {4} split mismatch {5} max {6}",
                    key,audible,data.Length/960,peak,clips,different,worst);
                if (different != 0 || peak >= 32000 || peak < 10000 || clips != 0) ++failures;
                foreach (var hit in hits) Analyse(hit.Key,hit.Value);
            }

            private void Analyse(Cue cue, int start)
            {
                double signal = 0, actualPower = 0, source = 0, difference = 0;
                double dot = 0, direct = 0;
                using (var wav = new BinaryReader(File.OpenRead(assets.Sound(cue.ToString()))))
                {
                    wav.BaseStream.Position = 44;
                    for (int i = start; i < start + 5760; ++i)
                    {
                        double mixed = actual[i], bare = original[i], sample = wav.ReadInt16();
                        signal += bare * bare;
                        actualPower += mixed * mixed;
                        source += sample * sample;
                        difference += (mixed - bare) * (mixed - bare);
                        dot += bare * mixed;
                        direct += sample * mixed;
                    }
                }
                double raw = direct / Math.Sqrt(actualPower * source);
                double correlation = dot / Math.Sqrt(actualPower * signal);
                double ratio = difference == 0 ? double.PositiveInfinity : 10 * Math.Log10(signal / difference);
                Console.WriteLine("  {0} t={1} waveform={2:F4}, original mix={3:F5}, original/added {4}",
                    cue,start / 960,raw,correlation,difference==0?"identical":ratio.ToString("F1")+" dB");
                if (!(correlation >= .98 && ratio >= 16)) ++failures;
                if (raw >= .60) seen.Add(cue);
            }
        }

        public static void Run()
        {
            failures = 0;
            seen.Clear();
            var assets = OfficeAssets.Load();
            using (var game = W4InputCase.Make(assets,"W4b-scores"))
            {
                game.Settings.Volume = 100;
                game.Mixer.Apply(game.Settings);
                for (int i = 0; i < 3; ++i)
                {
                    C1Case.Press(game,Keys.Enter);
                    if (i > 0) W4InputCase.Wait(game,15);
                    var shift = game.Session.Shift;
                    var tape = new Tape(game,assets);
                    var ride = new W4Ride(game,delegate{});
                    ride.EndFrame = () => tape.CheckBlock(ride.FrameAudio);
                    ride.Play();
                    tape.Finish(shift.Key+shift.Gear);
                }
            }
            Check.That(seen.SetEquals(Edges),"Waveforms without a clear occurrence: " + string.Join(",",Edges.Except(seen)));
            Check.That(failures == 0,"Full-volume mix failures " + failures);
        }
    }
}
