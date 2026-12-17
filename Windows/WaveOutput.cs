using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace OffDuty.Desktop
{
    // Private waveOut stream. The device volume and all system preferences stay untouched.
    // CALLBACK_EVENT signals completions to one background thread, never the UI thread.
    // Automatically closes and reopens the default output device with backoff on error.
    internal sealed class WaveOutput : IDisposable
    {
        private const int Frames=960, Blocks=5;
        private const uint CallbackEvent=0x50000;
        private readonly GameMixer mix;
        private readonly Thread worker;
        private readonly AutoResetEvent ready=new AutoResetEvent(false);
        private readonly IntPtr[] headers=new IntPtr[Blocks];
        private short[] data;
        private readonly int headerBytes=Marshal.SizeOf(typeof(Header));
        private int prepared;
        private IntPtr output;
        private volatile bool stopping;
        private bool disposed;

        [StructLayout(LayoutKind.Sequential, Pack=2)]
        private struct WaveFormat
        {
            public ushort Format, Channels;
            public uint Rate, BytesPerSecond;
            public ushort Alignment, Bits, Extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            public IntPtr Buffer;
            public uint Length,Recorded;
            public IntPtr User;
            public uint Flags,Loops;
            public IntPtr Next,Reserved;
        }

        [DllImport("winmm")] private static extern int waveOutOpen(out IntPtr device,uint id,ref WaveFormat fmt,
            SafeWaitHandle signal,IntPtr instance,uint flags);
        [DllImport("winmm")] private static extern int waveOutPrepareHeader(IntPtr device,IntPtr header,int size);
        [DllImport("winmm")] private static extern int waveOutUnprepareHeader(IntPtr device,IntPtr header,int size);
        [DllImport("winmm")] private static extern int waveOutWrite(IntPtr device,IntPtr header,int size);
        [DllImport("winmm")] private static extern int waveOutReset(IntPtr device);
        [DllImport("winmm")] private static extern int waveOutClose(IntPtr device);

        internal WaveOutput(GameMixer mixer)
        {
            mix=mixer;
            worker=new Thread(Run) { IsBackground=true, Name="OffDuty audio", Priority=ThreadPriority.AboveNormal };
            worker.Start();
        }

        private bool OpenFormat(ushort channels)
        {
            var fmt=new WaveFormat {
                Format=1, Channels=channels, Rate=GameMixer.SampleRate,
                BytesPerSecond=(uint)(GameMixer.SampleRate*2*channels), Alignment=(ushort)(2*channels), Bits=16 };
            if(waveOutOpen(out output,uint.MaxValue,ref fmt,ready.SafeWaitHandle,IntPtr.Zero,CallbackEvent)!=0)
            {
                output=IntPtr.Zero;
                return false;
            }
            data=new short[Frames*channels];
            return true;
        }

        private bool Open()
        {
            // 20 ms x 5 blocks (~100 ms total buffer) on stereo or mono-only devices.
            if(!OpenFormat(2) && !OpenFormat(1)) return false;
            int bytes=data.Length*2;
            prepared=0;
            for(int i=0;i<Blocks;++i)
            {
                var h=headers[i]=Marshal.AllocHGlobal(headerBytes+bytes);
                var value=new Header {Buffer=IntPtr.Add(h,headerBytes),Length=(uint)bytes};
                Marshal.StructureToPtr(value,h,false);
                if(waveOutPrepareHeader(output,h,headerBytes)!=0) return false;
                ++prepared;
            }
            return true;
        }

        private void CloseDevice()
        {
            if(output!=IntPtr.Zero)
            {
                waveOutReset(output);
                for(int i=0;i<headers.Length;++i)
                {
                    if(headers[i]==IntPtr.Zero) continue;
                    if(i>=prepared || waveOutUnprepareHeader(output,headers[i],headerBytes)==0)
                    {
                        Marshal.FreeHGlobal(headers[i]);
                        headers[i]=IntPtr.Zero;
                    }
                }
                if(waveOutClose(output)==0) output=IntPtr.Zero;
            }
            else
            {
                for(int i=0;i<headers.Length;++i)
                {
                    if(headers[i]==IntPtr.Zero) continue;
                    Marshal.FreeHGlobal(headers[i]);
                    headers[i]=IntPtr.Zero;
                }
            }
            prepared=0;
        }

        private void WaitBackoff(int ms)
        {
            var watch=Stopwatch.StartNew();
            while(!stopping)
            {
                int left=ms-(int)watch.ElapsedMilliseconds;
                if(left<=0) return;
                ready.WaitOne(left);
            }
        }

        private void Wake() { ready.Set(); }

        private void Run()
        {
            mix.Flushed+=Wake;
            int backoff=500;
            int flags=Marshal.OffsetOf(typeof(Header),"Flags").ToInt32();
            try
            {
                while(!stopping)
                {
                    if(!Open())
                    {
                        CloseDevice();
                        ClientLog.WarnOnce("WaveOutput.Open","Audio device open failed; retrying with backoff.");
                        WaitBackoff(backoff);
                        backoff=Math.Min(2000,backoff*2);
                        continue;
                    }
                    backoff=500;
                    int next=0, flush=mix.Flush;
                    bool deviceFailed=false;
                    while(!stopping)
                    {
                        if(flush!=mix.Flush)
                        {
                            if(waveOutReset(output)!=0) { deviceFailed=true; break; }
                            next=0;
                            flush=mix.Flush;
                        }
                        var h=headers[next];
                        if((Marshal.ReadInt32(h,flags)&16)!=0) // WHDR_INQUEUE
                        {
                            ready.WaitOne(25);
                            continue;
                        }
                        int epoch=mix.Fill(data,data.Length==2*Frames);
                        if(epoch!=flush)
                        {
                            if(waveOutReset(output)!=0) { deviceFailed=true; break; }
                            next=0;
                            h=headers[0];
                            flush=epoch;
                        }
                        Marshal.Copy(data,0,IntPtr.Add(h,headerBytes),data.Length);
                        if(waveOutWrite(output,h,headerBytes)!=0) { deviceFailed=true; break; }
                        next=(next+1)%Blocks;
                    }
                    CloseDevice();
                    if(deviceFailed && !stopping)
                    {
                        ClientLog.WarnOnce("WaveOutput.DeviceLost","Audio output device error; attempting to reopen.");
                        WaitBackoff(backoff);
                        backoff=Math.Min(2000,backoff*2);
                    }
                }
            }
            catch(DllNotFoundException) {}
            catch(EntryPointNotFoundException) {}
            finally
            {
                mix.Flushed-=Wake;
                CloseDevice();
            }
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            stopping=true;
            ready.Set();
            worker.Join();
            ready.Dispose();
        }
    }
}
