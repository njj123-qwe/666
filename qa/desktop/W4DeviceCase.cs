using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4DeviceCase
    {
        [DllImport("winmm")] private static extern int waveOutGetPosition(IntPtr device,ref Position position,int bytes);
        [StructLayout(LayoutKind.Sequential)] private struct Position { public uint Type,Value,Other; }

        private static T Field<T>(WaveOutput device,string name)
        {
            return (T)typeof(WaveOutput).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(device);
        }

        public static void Run()
        {
            // Normal suites never acquire an audio device. This explicit test may only send zeros.
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"W4Device")<0)
            {
                Console.WriteLine("SKIP hardware. Explicit -Case W4Device only.");
                return;
            }
            var mixer=new GameMixer(OfficeAssets.Load());
            mixer.Apply(new PlaySettings {Muted=true,Volume=0});
            for(int pass=0;pass<2;++pass)
            {
                var output=new WaveOutput(mixer);
                Thread worker=Field<Thread>(output,"worker");
                using(output)
                {
                    var clock=Stopwatch.StartNew();
                    int ms=0;
                    while(clock.ElapsedMilliseconds<2500 && worker.IsAlive && ms<95)
                    {
                        Thread.Sleep(15);
                        var handle=Field<IntPtr>(output,"output");
                        var position=new Position { Type=1 };
                        if(handle!=IntPtr.Zero && waveOutGetPosition(handle,ref position,12)==0)
                        {
                            if(position.Type==1) ms=(int)position.Value;
                            if(position.Type==2) ms=(int)position.Value/48;
                            if(position.Type==4) ms=(int)position.Value/96;
                        }
                    }
                    Console.WriteLine("Muted waveOut pass {0}, PCM {1} ms",pass+1,ms);
                    Check.That(ms>=95,"No silent output or failed stream");
                    foreach(short s in Field<short[]>(output,"data"))
                        Check.That(s==0,"Nonzero sample in silent stream");
                    mixer.Stop();
                }
                output.Dispose();
                Check.That(!worker.IsAlive,"Audio worker left active");
                Check.That(Field<IntPtr>(output,"output")==IntPtr.Zero,"Closed handle is still exposed");
                foreach(var ptr in Field<IntPtr[]>(output,"headers"))
                    Check.That(ptr==IntPtr.Zero,"Unreleased device block");
            }
        }
    }
}
