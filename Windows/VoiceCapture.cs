using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using OffDuty.Net;

namespace OffDuty.Desktop
{
    // Non-blocking WinMM microphone capture (16 kHz mono 16-bit PCM, 20 ms frames).
    // Supports Push-to-Talk [Z] or Open Mic with automatic noise gate and graceful
    // zero-error fallback when no microphone hardware is attached.
    internal sealed class VoiceCapture : IDisposable
    {
        private const int Frames = VoiceCodec.FrameSamples; // 320 samples = 20 ms @ 16 kHz
        private const int Blocks = 4;
        private const uint CallbackEvent = 0x50000;
        private const double NoiseGateRms = 0.014;

        private readonly Action<short[]> onFrame;
        private readonly AutoResetEvent ready = new AutoResetEvent(false);
        private readonly IntPtr[] headers = new IntPtr[Blocks];
        private readonly short[] temp = new short[Frames];
        private readonly int headerBytes = Marshal.SizeOf(typeof(Header));
        private Thread worker;
        private IntPtr input;
        private int prepared, hangFrames;
        private volatile bool stopping, enabled, pttHeld, openMic, transmitting, micAvailable;
        private volatile float inputLevel;
        private bool disposed;

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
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
            public uint Length, Recorded;
            public IntPtr User;
            public uint Flags, Loops;
            public IntPtr Next, Reserved;
        }

        [DllImport("winmm")] private static extern int waveInOpen(out IntPtr device, uint id, ref WaveFormat fmt,
            SafeWaitHandle signal, IntPtr instance, uint flags);
        [DllImport("winmm")] private static extern int waveInPrepareHeader(IntPtr device, IntPtr header, int size);
        [DllImport("winmm")] private static extern int waveInUnprepareHeader(IntPtr device, IntPtr header, int size);
        [DllImport("winmm")] private static extern int waveInAddBuffer(IntPtr device, IntPtr header, int size);
        [DllImport("winmm")] private static extern int waveInStart(IntPtr device);
        [DllImport("winmm")] private static extern int waveInReset(IntPtr device);
        [DllImport("winmm")] private static extern int waveInClose(IntPtr device);

        internal bool MicAvailable { get { return micAvailable; } }
        internal bool Transmitting { get { return transmitting; } }
        internal float InputLevel { get { return inputLevel; } }

        internal VoiceCapture(Action<short[]> onSpeechFrame)
        {
            onFrame = onSpeechFrame;
        }

        internal void Configure(bool enable, bool open, bool pushToTalkHeld)
        {
            enabled = enable;
            openMic = open;
            pttHeld = pushToTalkHeld;
            if (!enable)
            {
                transmitting = false;
                inputLevel = 0;
            }
            else if (worker == null && !disposed)
            {
                worker = new Thread(Run) { IsBackground = true, Name = "OffDuty mic" };
                worker.Start();
            }
            ready.Set();
        }

        private bool Open()
        {
            var fmt = new WaveFormat
            {
                Format = 1,
                Channels = 1,
                Rate = VoiceCodec.SampleRate,
                BytesPerSecond = VoiceCodec.SampleRate * 2,
                Alignment = 2,
                Bits = 16
            };
            if (waveInOpen(out input, uint.MaxValue, ref fmt, ready.SafeWaitHandle, IntPtr.Zero, CallbackEvent) != 0)
            {
                input = IntPtr.Zero;
                micAvailable = false;
                return false;
            }
            int bytes = Frames * 2;
            prepared = 0;
            for (int i = 0; i < Blocks; ++i)
            {
                var h = headers[i] = Marshal.AllocHGlobal(headerBytes + bytes);
                var value = new Header { Buffer = IntPtr.Add(h, headerBytes), Length = (uint)bytes };
                Marshal.StructureToPtr(value, h, false);
                if (waveInPrepareHeader(input, h, headerBytes) != 0) return false;
                ++prepared;
                if (waveInAddBuffer(input, h, headerBytes) != 0) return false;
            }
            if (waveInStart(input) != 0) return false;
            micAvailable = true;
            return true;
        }

        private void CloseDevice()
        {
            transmitting = false;
            inputLevel = 0;
            if (input != IntPtr.Zero)
            {
                waveInReset(input);
                for (int i = 0; i < headers.Length; ++i)
                {
                    if (headers[i] == IntPtr.Zero) continue;
                    if (i >= prepared || waveInUnprepareHeader(input, headers[i], headerBytes) == 0)
                    {
                        Marshal.FreeHGlobal(headers[i]);
                        headers[i] = IntPtr.Zero;
                    }
                }
                if (waveInClose(input) == 0) input = IntPtr.Zero;
            }
            else
            {
                for (int i = 0; i < headers.Length; ++i)
                {
                    if (headers[i] == IntPtr.Zero) continue;
                    Marshal.FreeHGlobal(headers[i]);
                    headers[i] = IntPtr.Zero;
                }
            }
            prepared = 0;
        }

        private void Run()
        {
            int flagsOff = Marshal.OffsetOf(typeof(Header), "Flags").ToInt32();
            int recOff = Marshal.OffsetOf(typeof(Header), "Recorded").ToInt32();
            try
            {
                while (!stopping)
                {
                    if (!enabled)
                    {
                        CloseDevice();
                        ready.WaitOne(120);
                        continue;
                    }
                    if (input == IntPtr.Zero && !Open())
                    {
                        CloseDevice();
                        ready.WaitOne(2000);
                        continue;
                    }
                    bool got = false;
                    for (int i = 0; i < Blocks && !stopping; ++i)
                    {
                        var h = headers[i];
                        if (h == IntPtr.Zero) continue;
                        int flags = Marshal.ReadInt32(h, flagsOff);
                        if ((flags & 1) == 0) continue; // WHDR_DONE
                        got = true;
                        int bytes = Marshal.ReadInt32(h, recOff);
                        if (bytes >= Frames * 2 && enabled && (pttHeld || openMic))
                        {
                            Marshal.Copy(IntPtr.Add(h, headerBytes), temp, 0, Frames);
                            double rms = VoiceCodec.ComputeRms(temp, 0, Frames);
                            inputLevel = (float)Math.Min(1.0, rms * 6.5);
                            bool gateOpen = pttHeld || rms >= NoiseGateRms;
                            if (gateOpen) hangFrames = 9; // ~180 ms smooth voice tail
                            else if (hangFrames > 0) --hangFrames;
                            bool send = pttHeld || hangFrames > 0;
                            transmitting = send;
                            if (send && onFrame != null) onFrame(temp);
                        }
                        else
                        {
                            transmitting = false;
                            inputLevel = 0;
                            hangFrames = 0;
                        }
                        if (waveInAddBuffer(input, h, headerBytes) != 0) { CloseDevice(); break; }
                    }
                    if (!got) ready.WaitOne(25);
                }
            }
            catch (DllNotFoundException) { micAvailable = false; }
            catch (EntryPointNotFoundException) { micAvailable = false; }
            finally { CloseDevice(); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            stopping = true;
            enabled = false;
            ready.Set();
            if (worker != null) worker.Join();
            ready.Dispose();
        }
    }
}
