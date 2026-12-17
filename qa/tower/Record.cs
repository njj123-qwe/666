using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Play.Tests;

namespace OffDuty.Desktop.Tests
{
    // Independent installed-player probe. This assembly references OffDuty.exe
    // directly. It never contains a second copy of the game or opens a device.
    internal static partial class Record
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
                Console.OutputEncoding=new UTF8Encoding(false);
                if (TowerWitness.Child()) return 0;
                var app=typeof(OfficeWindow).Assembly;
                Check.That(app.Location==Path.GetFullPath("../Tower Windows/OffDuty.exe") &&
                    app.EntryPoint.DeclaringType.FullName=="OffDuty.Desktop.Program" &&
                    app.GetTypes().All(t=>t.Namespace==null || !t.Namespace.EndsWith(".Tests",StringComparison.Ordinal)),
                    "Not the installed public application");
                using (var sha=SHA256.Create())
                    Console.WriteLine("Installed {0} version={1} SHA256={2}",app.Location,
                        FileVersionInfo.GetVersionInfo(app.Location).ProductVersion,
                        BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(app.Location))).Replace("-",""));
                string test=args[0].ToUpperInvariant();
                string encoder=args.Length>1 && args[1].Length>0?args[1]:null;
                bool all=test=="ALL";
                int done=0;
                if (all || test=="PERFORMANCE") { TowerPerformanceCase.Benchmark(); ++done; }
                if (all || test=="ROUTE") { TowerRouteCase.Verify(OfficeAssets.Load().Roster,true); ++done; }
                if (all || test=="TRIP") { TowerTripCase.Run(); ++done; }
                if (all || test=="TOGETHER") { TowerTogetherCase.Run(); ++done; }
                if (all || test=="SHOWDOWN")
                {
                    ShowdownTogetherCase.Run();
                    ShowdownSceneCase.Run();
                    if(encoder!=null) Adventure(encoder);
                    ++done;
                }
                if (all || test=="LEAVE")
                {
                    LeaveSceneCase.Run();
                    if(encoder!=null) Adventure(encoder,true);
                    ++done;
                }
                if (all || test=="MOVIE" || test=="TRIP" || test=="TOGETHER")
                {
                    var assets=OfficeAssets.Load();
                    if (test!="TOGETHER") Take(assets,false,encoder);
                    if (test!="TRIP") Take(assets,true,encoder);
                    ++done;
                }
                Check.That(done>0,"No matching checks");
                Console.WriteLine("PASS {0} installed-player checks",done);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                File.WriteAllText("failure.txt",e.ToString());
                return 1;
            }
        }

        // First pass records real inputs and stereo PCM. The second uses only
        // the saved controls, checks the host step and PCM, and draws both
        // actual player views. Film frame 0 starts on the closed door/room.
        private static void Take(OfficeAssets assets,bool duo,string encoder)
        {
            string name=duo?"30-duo":"29-solo";
            int views=duo?2:1, width=duo?960:1920, height=duo?720:1080;
            Directory.CreateDirectory(name);
            var events=new List<string>();
            string input=Path.Combine(name,"input.csv");
            string audio=Path.Combine(name,"host.wav");
            using (var log=new StreamWriter(input))
            using (var timeline=new StreamWriter(Path.Combine(name,"events.csv")))
            using (var wav=new BinaryWriter(File.Create(audio)))
            {
                log.WriteLine("frame,step,seconds,enter,p0,p0dx,p0dy"+(duo?",p1,p1dx,p1dy":""));
                timeline.WriteLine("frame,step,seconds,events,points,delivered,floor0,floor1,reason");
                wav.Write(new byte[44]);
                var samples=new byte[3840];
                TowerFilm.Play(assets,duo,Path.Combine(name,"first"),delegate(TowerFilm f)
                {
                    int step=f.Party.Sim==null?-1:f.Party.State.Tick;
                    log.Write("{0},{1},{2:F2},{3}",f.Frame,step,f.Frame*.02,f.Events=="enter"?1:0);
                    foreach (var u in f.Input) log.Write(",{0},{1},{2}",(int)u.Held,u.X,u.Y);
                    log.WriteLine();
                    string line=Observation(f);
                    events.Add(line);
                    if (f.Events.Length!=0) timeline.WriteLine(line);
                    Buffer.BlockCopy(f.Pcm,0,samples,0,samples.Length);
                    wav.Write(samples);
                });
                int length=events.Count*3840;
                Check.That(wav.BaseStream.Length==44+length,"Audio length");
                wav.BaseStream.Position=0;
                wav.Write(0x46464952); wav.Write(36+length); wav.Write(0x45564157);
                wav.Write(0x20746d66); wav.Write(16); wav.Write((short)1); wav.Write((short)2);
                wav.Write(48000); wav.Write(192000); wav.Write((short)4); wav.Write((short)16);
                wav.Write(0x61746164); wav.Write(length);
            }
            var replay=File.ReadLines(input).Skip(1).Select((line,n)=>
            {
                var fields=line.Split(',');
                Check.That(int.Parse(fields[0])==n && fields.Length==4+views*3 &&
                    fields[2]==(n*.02).ToString("F2") && fields[3]==(events[n].Contains(",enter,")?"1":"0"),
                    "Broken control tape at "+n);
                return Enumerable.Range(0,views).Select(i=>new Controls((Button)int.Parse(fields[4+3*i]),
                    int.Parse(fields[5+3*i]),int.Parse(fields[6+3*i]))).ToArray();
            }).ToArray();
            using (var screen=new TowerScreen(assets,width,height,views))
            using (var render=new Capture(screen,views,name,encoder,audio))
            using (var wav=new BinaryReader(File.OpenRead(audio)))
            using (var timing=new StreamWriter(Path.Combine(name,"frames.csv")))
            {
                FrameCapture.CheckContext();
                Console.WriteLine("{0} per view {1}x{2} actual samples={3}",name,width,height,screen.Surface.Samples);
                timing.WriteLine("frame,step,seconds,hostMixAndStepMs,drawAndReadMs,viewsDrawn");
                wav.BaseStream.Position=44;
                var clock=new Stopwatch();
                var raw=new byte[3840];
                TowerFilm.Play(assets,duo,Path.Combine(name,"replay"),delegate(TowerFilm f)
                {
                    Check.That(events[f.Frame]==Observation(f),"Different host replay at frame "+f.Frame);
                    Buffer.BlockCopy(f.Pcm,0,raw,0,raw.Length);
                    Check.That(wav.ReadBytes(raw.Length).SequenceEqual(raw),"Stereo PCM mismatch at frame "+f.Frame);
                    bool save=f.Frame%100==0 || f.Events.Length>0 || f.Frame==events.Count-1;
                    bool draw=encoder!=null || save;
                    clock.Restart();
                    if (draw) render.Draw(f,save);
                    double ms=clock.Elapsed.TotalMilliseconds;
                    timing.WriteLine("{0},{1},{2:F2},{3:F5},{4:F5},{5}",f.Frame,
                        f.Party.Sim==null?-1:f.Party.State.Tick,f.Frame*.02,f.StepMs,ms,draw?views:0);
                },replay:replay);
                Check.That(wav.BaseStream.Position==wav.BaseStream.Length,"Unused audio samples");
                if (encoder!=null) Check.That(render.Frames==events.Count,"Incomplete clip");
                FrameCapture.CheckGl();
            }
            Check.That(File.ReadAllText(Path.Combine(name,"first","ticket.txt"))==
                File.ReadAllText(Path.Combine(name,"replay","ticket.txt")),"Replay ticket mismatch");
            Console.WriteLine("{0} frames={1} duration={2:F2}s 48k stereo frames={3} PCM and inputs replayed",
                name,events.Count,events.Count*.02,events.Count*960);
        }

        private static string Observation(TowerFilm f)
        {
            var sim=f.Party.Sim;
            var state=sim==null?null:sim.Current;
            return string.Format("{0},{1},{2:F2},{3},{4},{5},{6},{7},{8}",f.Frame,state==null?-1:state.Tick,
                f.Frame*.02,f.Events,state==null?0:state.Points,state==null?"":string.Join("/",state.Delivered),
                sim==null?-1:sim.Layout.For(sim.Player(0).Floor).Number,
                sim==null || f.Input.Length==1?-1:sim.Layout.For(sim.Player(1).Floor).Number,
                state==null?"":state.Reason.ToString());
        }

        // Pack side by side directly into one RGB buffer. The stride is
        // measured in pixels for OpenGL and bytes for GDI+. No desktop pixels,
        // crop, retiming, artificial captions or added sound are used.
        private sealed class Capture : IDisposable
        {
            [DllImport("opengl32")] private static extern IntPtr wglGetCurrentDC();
            [DllImport("user32")] private static extern IntPtr WindowFromDC(IntPtr dc);
            [DllImport("opengl32")] private static extern void glPixelStorei(uint parameter,int value);
            [DllImport("opengl32")] private static extern void glReadBuffer(uint buffer);
            [DllImport("opengl32")] private static extern void glReadPixels(int x,int y,int width,int height,
                uint format,uint type,IntPtr data);

            private readonly TowerScreen screen;
            private readonly int views, width, height;
            private readonly string name;
            private readonly byte[] bgra;
            private GCHandle pin;
            private readonly Process process;
            private readonly StringBuilder messages=new StringBuilder();
            internal int Frames {get; private set;}

            internal Capture(TowerScreen game,int count,string output,string encoder,string audio)
            {
                screen=game;
                views=count;
                name=output;
                width=game.Width*count;
                height=game.Height;
                bgra=new byte[checked(width*height*4)];
                if (encoder!=null)
                {
                    string arguments="-n -hide_banner -loglevel error -f rawvideo -video_size "+width+"x"+height+
                        " -pixel_format bgra -framerate 50 -i pipe:0 -i \""+audio+"\""+
                        " -map 0:v:0 -map 1:a:0 -vf vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p"+
                        " -c:v libx264 -preset fast -crf 16 -g 100 -threads 6"+
                        " -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv"+
                        " -c:a aac -ac 2 -b:a 224k -ar 48000 -movflags +faststart "+name+".mp4";
                    Console.WriteLine("Encoder {0} {1}",encoder,arguments);
                    process=new Process {StartInfo=new ProcessStartInfo(encoder,arguments) {
                        UseShellExecute=false, CreateNoWindow=true, WindowStyle=ProcessWindowStyle.Hidden,
                        RedirectStandardInput=true,RedirectStandardError=true }};
                    process.ErrorDataReceived+=(s,e)=>{if(e.Data!=null) lock(messages) messages.AppendLine(e.Data);};
                    if (!process.Start()) throw new IOException("Cannot start the supplied encoder");
                    process.BeginErrorReadLine();
                }
                pin=GCHandle.Alloc(bgra,GCHandleType.Pinned);
            }

            internal void Draw(TowerFilm f,bool save)
            {
                Draw(f.Party.Players,f.Frame,save);
            }

            internal void Draw(GameFlow[] players,int frame,bool save)
            {
                var pointer=pin.AddrOfPinnedObject();
                for (int i=0;i<views;++i)
                {
                    screen.Draw(players[i],i);
                    Check.That(WindowFromDC(wglGetCurrentDC())==screen.Window.Handle && !screen.Window.Visible,
                        "Only read the current private window");
                    glReadBuffer(0x0405);
                    glPixelStorei(0x0d02,width);
                    try
                    {
                        glReadPixels(0,0,screen.Width,height,0x80e1,0x1401,IntPtr.Add(pointer,i*screen.Width*4));
                    }
                    finally { glPixelStorei(0x0d02,0); }
                    FrameCapture.CheckGl();
                    screen.Surface.Present();
                }
                if (process!=null) process.StandardInput.BaseStream.Write(bgra,0,bgra.Length);
                if (save)
                    using (var bitmap=new Bitmap(width,height,-4*width,PixelFormat.Format32bppRgb,
                        IntPtr.Add(pointer,(height-1)*width*4)))
                        bitmap.Save(Path.Combine(name,"frame-"+frame.ToString("D6")+".png"),ImageFormat.Png);
                ++Frames;
            }

            public void Dispose()
            {
                if (pin.IsAllocated) pin.Free();
                if (process==null) return;
                using (process)
                {
                    process.StandardInput.Close();
                    if (!process.WaitForExit(60000))
                    {
                        process.Kill();
                        throw new TimeoutException("Local encoder did not finish");
                    }
                    process.WaitForExit();
                    Check.That(process.ExitCode==0 && Frames>0 && File.Exists(name+".mp4"),
                        "Encoder failed "+messages);
                }
            }
        }
    }
}
