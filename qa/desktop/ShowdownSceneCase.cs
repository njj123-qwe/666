using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class ShowdownSceneCase
    {
        private static GameFlow game;
        private static OfficeWindow window;
        private static GameScreen screen;
        private static readonly short[] mix=new short[1920];
        private static int peak,edges;
        private static int stamps;
        private static Action<GameFlow,short[]> recorder;
        private static OfficeSimulation Play { get {return game.Session.Simulation;} }
        private static int Tick { get {return Play.Current.Tick;} }
        private static void Press(Keys k) { game.Key(k,true); game.Key(k,false); }
        private static void Step(int n=1)
        {
            for(int i=0;i<n;++i)
            {
                game.Advance(TimeSpan.FromMilliseconds(20));
                game.Mixer.MixStereo(mix);
                for(int j=0;j<mix.Length;j+=2)
                {
                    peak=Math.Max(peak,Math.Abs((int)mix[j]));
                    if(mix[j]!=mix[j+1]) ++edges;
                }
                if(recorder!=null) recorder(game,mix);
            }
        }

        private static void Aim(PlanPoint to,double pitch)
        {
            var p=Play.Player(0);
            var d=to-p.Position;
            double yaw=Math.Atan2(d.X,-d.Y)-p.Yaw;
            game.Look((int)Math.Round(Math.Atan2(Math.Sin(yaw),Math.Cos(yaw))/.0025),
                (int)Math.Round((p.Pitch-pitch)/.0025));
            Step();
        }

        private static void Picture(string name)
        {
            if(screen==null) return;
            var size=window.ClientSize;
            screen.Draw(size.Width,size.Height,game);
            using(var photo=FrameCapture.Read(window,"SD-"+name+".png"))
                Check.That(photo.Width==size.Width,"No back buffer");
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try { Run(); return 0; }
            catch(Exception e) { Console.WriteLine(e); return 1; }
        }

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            string root=Path.GetFullPath("SD-profile-"+Guid.NewGuid().ToString("N"));
            string path=Path.Combine(root,"profiles","seat0");
            peak=edges=0;
            using(window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(screen=new GameScreen(canvas))
            using(game=new GameFlow(Deck.ForTower(assets.Roster,263),new PlayerProfile(path),new GameMixer(assets),assets.Csv))
            {
                FrameCapture.CheckContext();
                Picture("door");
                VerifyAlbumKey();
                Press(Keys.Enter);
                Step(2);
                Picture("open");
                game.Key(Keys.Tab,true); Picture("map"); game.Key(Keys.Tab,false);
                game.Key(Keys.B,true); Picture("clues"); game.Key(Keys.B,false);
                var a=Play.Layout.For(0).Annex;
                Aim(a.Armory,-.27);
                game.Key(Keys.W,true);
                Step(18);
                game.Key(Keys.W,false);
                Check.That(Play.Effects.Showdown.Kit(0).Weapon!=Weapon.Paper,"Armory failed");
                Aim(Play.Effects.Showdown.Floor(0).Snitch.Position,-.044);
                Picture("armed");
                while(Tick<380 && Play.Effects.Showdown.Floor(0).Snitch.Attack==Strike.Waiting) Step();
                Step(32); Aim(Play.Effects.Showdown.Floor(0).Snitch.Position,-.08);
                Picture("report");
                while(Tick<515 && !Play.Effects.Showdown.Floor(0).Boss.Alive) Step();
                Check.That(Play.Effects.Showdown.Floor(0).Boss.Alive,"Report did not summon boss");
                Aim(Play.Effects.Showdown.Floor(0).Boss.Position,-.059);
                Step(35);
                Picture("boss");
                while(Tick<790 && Play.Effects.Showdown.Floor(0).Boss.Attack==Strike.Waiting) Step();
                Step(40);
                Picture("attack");
                Press(Keys.RButton);
                Step(7);
                Check.That(Play.Effects.Showdown.Floor(0).Boss.Health<6,"No hit");
                Picture("shot");
                Spoils();
                Explore();
                VerifyActiveAlbum();
                stamps=game.AlbumMask;
                Console.WriteLine("Play tick {0} album {1} peak {2} stereo samples {3}",
                    Tick,StampBook.Size(stamps),peak,edges);
                Check.That(peak>1000 && peak<32767 && edges>120,"Silent or clipped");
                Check.That(!game.AlbumUnsaved,"Unable to save personal stamps");
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            var reloaded=new PlayerProfile(path);
            Check.That(reloaded.Album.Mask==stamps && reloaded.History.ReadTrip()==null,
                "Record should not be written but collectible progress must survive leaving");
            using(var fresh=new GameFlow(Deck.ForTower(assets.Roster,3),reloaded,new GameMixer(assets),assets.Csv))
            {
                fresh.Key(Keys.Enter,true);
                var kit=fresh.Session.Simulation.Effects.Showdown.Kit(0);
                Check.That(fresh.AlbumMask==stamps && kit.Album==0 && kit.Weapon==Weapon.Paper &&
                    kit.Wear==Workwear.None && kit.Item==Supply.None,"Stale kit or lost personal collection");
            }
            game=null;
            window=null;
            screen=null;
            Branches(assets,path);
            CollectEverything(assets,root,path);
            int samples=0;
            Record(assets,(g,buffer)=>{++samples;},"SD-direct-"+Guid.NewGuid().ToString("N"));
            Console.WriteLine("Playthrough verified "+samples+" frames");
        }
    }
}
