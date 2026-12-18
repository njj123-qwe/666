using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    // This test and PackCase are compiled against a disposable copy of OffDuty.exe.
    // Never call Program.Main, PlayerProfile.ForCurrentUser or OfficeWindow.Show.
    internal static class InstalledRelease
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                var app = typeof(OfficeWindow).Assembly;
                Check.That(app.Location == Path.GetFullPath(args[1]) &&
                    app.EntryPoint.DeclaringType.FullName == "OffDuty.Desktop.Program" &&
                    app.GetTypes().All(t => t.Namespace == null || !t.Namespace.EndsWith(".Tests",StringComparison.Ordinal)),
                    "Wrong public application or developer code included");
                var method = typeof(OfficeWindow).GetMethod("Attach", Internal, null,
                    new[] { typeof(OfficeAssets), typeof(PlayerProfile) }, null);
                // Guard against accidentally switching Main back to the public classic-only Attach overload.
                var il = app.EntryPoint.GetMethodBody().GetILAsByteArray();
                Check.That(method != null && Enumerable.Range(0,il.Length-4).Any(i =>
                    (il[i] == 0x28 || il[i] == 0x6f) && BitConverter.ToInt32(il,i+1) == method.MetadataToken),
                    "Entry point does not call the profiled Attach overload");
                string profile = Path.GetFullPath("profile-" + args[0]);
                Check.That(!Directory.Exists(profile) && !Directory.Exists("Data"), "Expected an isolated working directory");
                var assets = OfficeAssets.Load();
                bool normal = args[0] == "normal";
                if (normal) PackCase.Run();
                using (var window = new OfficeWindow {ShowInTaskbar=false, ClientSize=new Size(1280,720)})
                {
                    method.Invoke(window, new object[] {assets, new PlayerProfile(profile)});
                    var game = (GameFlow)typeof(OfficeWindow).GetProperty("Game",Internal).GetValue(window,null);
                    FrameCapture.CheckContext();
                    Check.That(game.Room == null && game.Page == GamePage.Door &&
                        game.Tower == normal && assets.Roster.Practice != normal, "Incorrect initial mode");
                    Shot(window,args[0]+"-door");
                    if (normal)
                    {
                        Solo(window,game);
                        Check.That(!Directory.Exists(profile) || Directory.GetFiles(profile).All(
                            file=>Path.GetFileName(file)=="staff-album-v1.txt") &&
                            new PlayerProfile(profile).Album.Mask==game.AlbumMask,
                            "Aborted rounds can retain personal stamps only");
                        RejectClassic(game,assets);
                    }
                    else
                    {
                        Check.That(!game.Host(IPAddress.Loopback,0) && !game.Join(IPAddress.Loopback,1) &&
                            game.Room == null, "Invalid roster admitted a network session");
                        Tap(window,Keys.Enter);
                        Check.That(game.Playing && game.Session.Shift.Practice &&
                            !game.Session.Shift.Recordable && game.Session.Simulation.Layout == null,
                            "Missing solo-only practice fallback");
                        Shot(window,args[0]+"-open");
                        for (int i=0; i<1800; ++i) game.Advance(TimeSpan.FromMilliseconds(100));
                        Check.That(game.Page == GamePage.Results && !game.Session.Summary.Recordable &&
                            !Directory.Exists(profile), "Practice produced a record");
                        Console.WriteLine("PASS {0} roster, offline practice, LAN blocked, no save",args[0]);
                    }
                    FrameCapture.CheckGl();
                }
                FrameCapture.CheckReleased();
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static void Tap(OfficeWindow window, Keys key)
        {
            foreach (int id in new[] {0x100,0x101})
            {
                var message = Message.Create(window.Handle,id,(IntPtr)key,IntPtr.Zero);
                Check.That(window.PreProcessMessage(ref message), "Hidden game missed "+key);
            }
        }

        private static void Shot(OfficeWindow window,string name)
        {
            Check.That(!window.Visible && !window.ContainsFocus && !window.Capture, "Unexpected active window");
            Check.That((bool)typeof(OfficeWindow).GetMethod("Render",Internal).Invoke(window,null),
                "Could not render the installed player");
            using (FrameCapture.Read(window,name+".png")) { }
        }

        private static void Solo(OfficeWindow window, GameFlow game)
        {
            int[] previous = null;
            for (int n=0; n<12; ++n)
            {
                Check.That(game.Page == GamePage.Door && game.Room == null && game.Session.Shift == null &&
                    game.Session.Simulation == null && game.Best == null && !game.MapOpen &&
                    game.Hints.Gear == "" && game.Hints.Caption == "" && game.Hints.Prompt == "",
                    "Pre-open information or stale game state");
                Tap(window,Keys.Enter);
                var shift = game.Session.Shift;
                var sim = game.Session.Simulation;
                Check.That(game.Playing && !shift.Practice && shift.Revision == "0.9" &&
                    sim.Layout != null && sim.Current.Need == 3 && sim.Current.Total == 4 &&
                    sim.Current.Remaining == 9000 && sim.Current.Points == 0,
                    "Default launch did not open a fresh four-floor solo round");
                int[] floors = shift.Tower.Floors.Select(f=>f.Number).ToArray();
                Check.That(floors.Length == 4 && floors.Distinct().Count() == 4 &&
                    floors.All(f=>new[] {1,3,8,12,16,23,28,38,50}.Contains(f)), "Invalid departments");
                Check.That(previous == null || (previous[0] != floors[0] && floors.Except(previous).Any()),
                    "Consecutive draws repeated the first department or the whole set");
                previous = floors;
                var view = sim.Effects.Tower;
                Check.That(view.VisitedMask == 1 && view.Number(0) == floors[0] &&
                    Enumerable.Range(1,3).All(i=>view.Number(i)==0 && view.Map(i)==null && view.Remaining(i)==1),
                    "Revealed a hidden floor or lost its head count");
                game.Advance(TimeSpan.FromMilliseconds(20));
                if (n==0) Shot(window,"normal-open");
                game.Key(Keys.Tab,true);
                Check.That(game.MapOpen, "Directory failed to open");
                if (n==0) Shot(window,"normal-map");
                Tap(window,Keys.Escape);
                game.Key(Keys.Tab,false);
                Tap(window,Keys.End);
                Tap(window,Keys.Enter);
                if (n==0) Shot(window,"normal-return");
            }
            Console.WriteLine("PASS 12 blind door openings, four distinct departments, consecutive draws, reset");
        }

        private static void RejectClassic(GameFlow host,OfficeAssets assets)
        {
            Check.That(host.Host(IPAddress.Loopback,0), "Cannot start local test room");
            var classic = new Session(assets.Csv);
            Check.That(!classic.IsTower && classic.Revision == "0.2", "Expected original roster protocol");
            using (var guest = LanClient.Connect(classic,IPAddress.Loopback,host.Room.Port))
            {
                var timer = Stopwatch.StartNew();
                while (!guest.Closed && !guest.Joined && timer.ElapsedMilliseconds < 3000)
                {
                    guest.Pump();
                    host.Advance(TimeSpan.Zero);
                }
                Check.That(guest.Refused && guest.Reason == Refusal.Version && guest.Frame == null &&
                    host.Room.Count == 1 && host.Session.Shift == null, "0.2 client did not receive a version refusal");
                Console.WriteLine("PASS loopback 0.5 host rejects 0.2 handshake before draw");
            }
        }
    }
}
