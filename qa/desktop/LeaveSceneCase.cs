using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class LeaveSceneCase
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try { Run(); return 0; }
            catch(Exception e) { Console.WriteLine(e);return 1; }
        }

        public static void Run() { ShowdownSceneCase.VerifiedLesson(); }
    }

    internal static partial class ShowdownSceneCase
    {
        internal static void VerifiedLesson()
        {
            var assets=OfficeAssets.Load();
            string root=Path.GetFullPath("Leave-profile-"+Guid.NewGuid().ToString("N"));
            peak=edges=0;
            using(window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(screen=new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                using(game=new GameFlow(Deck.ForTower(assets.Roster,79),new PlayerProfile(Path.Combine(root,"tap")),
                    new GameMixer(assets),assets.Csv))
                {
                    game.Click(true,836,472,1280,720);
                    game.Click(false,300,460,1280,720);
                    Check.That(!game.Playing,"dragged off practice");
                    game.Pointer(836,472,1280,720);
                    game.Click(true,836,472,1280,720);
                    game.Click(false,836,472,1280,720);
                    Check.That(game.Playing && game.Session.Shift.Practice && Floor.Number==23,"practice click");
                    Press(Keys.Escape); Picture("lesson-pause");
                    Press(Keys.Escape);
                }
                int frames=0;
                Lesson(assets,(g,b)=>++frames,Path.Combine(root,"tour"));
                FrameCapture.CheckGl();
                Console.WriteLine("PASS 0.5 real keys + pointer rehearsal, {0} frames, peak {1}, stereo {2}",frames,peak,edges);
            }
            screen=null; window=null;
            FrameCapture.CheckReleased();
        }

        internal static void Lesson(OfficeAssets assets,Action<GameFlow,short[]> sample,string path)
        {
            recorder=sample;
            try
            {
                using(game=new GameFlow(Deck.ForTower(assets.Roster,79),new PlayerProfile(Path.GetFullPath(path)),
                    new GameMixer(assets),assets.Csv))
                {
                    Step(64);
                    Picture("start");
                    Press(Keys.V);
                    Step(4);
                    Check.That(game.Session.Shift.Practice && Floor.Number==23,"V did not start rehearsal");
                    Picture("slip");
                    Step(42);
                    WalkTo(Room.Form,-.327,.11);
                    var locked=Play.Effects.Tower;
                    while(Tick<410 && Floor.Boss.Attack!=Strike.Seal) Step();
                    Check.That(Floor.Boss.Attack==Strike.Seal && Floor.Boss.Aim.DistanceTo(Room.Form)<.3,"wrong stamp target");
                    int hit=Floor.Boss.ImpactAt;
                    Step(7);
                    Picture("marked");
                    WalkTo(new PlanPoint(17,20.56),-.25,.139,false);
                    LookAt(Room.Form,-.319,23);
                    Picture("dodge");
                    if(Tick<hit) Step(hit-Tick);
                    Step(10);
                    Console.WriteLine("t={0} approval {1} {2}/{3} last hit {4} gag {5}",
                        Tick,Floor.SignedAt,Floor.Left.Role,Floor.Right.Role,Kit.HurtAt,Floor.Clash);
                    Check.That(Floor.SignedAt==hit && !Floor.Forged && Kit.HurtAt!=hit &&
                        !locked.Map(0).SideOpen && Play.Effects.Tower.Map(0).SideOpen,"bad stamp");
                    Picture("sign");
                    Step(23);
                    Picture("yes");
                    Step(26);
                    game.Key(Keys.Tab,true); Step(9);
                    Picture("route");
                    Step(71); game.Key(Keys.Tab,false);
                    WalkTo(new PlanPoint(17.16,25.9),-.104,.128);
                    LookAt(Room.Rail.Start,-.081,13);
                    Picture("aisle");
                    WalkTo(new PlanPoint(17.24,30.84),-.12,.13,false);
                    WalkTo(Room.Rail.Start,-.132,1.314);
                    Step(9);
                    Picture("seat");
                    game.Key(Keys.LButton,true);
                    Step(24);
                    Check.That(Play.Current.Holders.ContainsKey(0),"missed rear desk at "+Me.Position);
                    LookAt(Room.Rail.At(5.5),-.19,21);
                    int delay=Room.Rail.LensWait(Tick+1,Floor.FeatureAt,false);
                    Step(delay);
                    Picture("board");
                    Press(Keys.E);
                    Step();
                    int board=Tick;
                    Check.That(Kit.RailAt>0,"not on track");
                    while(Kit.RailAt>0 && Tick-board<340)
                    {
                        int n=Tick-board;
                        // Hands off the mouse. Test the actual assisted camera and horizon.
                        Step();
                        if(n==21) Picture("sidegate");
                        if(n==56) Picture("dolly");
                        if(n==93) Picture("curve");
                        if(n==141) Picture("rail");
                        if(n==217) Picture("camera");
                    }
                    Console.WriteLine("dolly {0}..{1}, gear {2}, reflector {3}, kit {4}",board,Tick,Kit.Wear,Kit.GuardUntil,Kit.Weapon);
                    Check.That(Kit.RailAt==0 && Kit.Wear==Floor.Wear && Kit.GuardUntil>Tick &&
                        Floor.FeatureAt>board && Play.Current.Holders.ContainsKey(0) && Play.Current.Points==0,
                        "rail failed to gear up, reflect or stop outside");
                    Picture("arrived");
                    Step(25);
                    WalkTo(OfficeSimulation.Panel,-.203,.132);
                    game.Key(Keys.LButton,false);
                    Step(28);
                    Picture("stamping");
                    Step(58);
                    Picture("home");
                    Check.That(Play.Current.Points==100 && game.AlbumMask==0 && !Play.Current.Recordable,"practice reward leak");
                    Step(34);
                    Console.WriteLine("Sent {0} hitTick={1} boardDelay={2} points={3} persistent album={4}",
                        Play.Current.Tick,hit,delay,Play.Current.Points,game.AlbumMask);
                }
            }
            finally { recorder=null; game=null; }
        }
    }
}
