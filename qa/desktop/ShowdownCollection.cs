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
        // Keep one profile through all runs. The only write to its album is
        // GameFlow observing the player's own authoritative round state.
        private static GameFlow StartShift(OfficeAssets assets,string path,int seed)
        {
            game=new GameFlow(Deck.ForTower(assets.Roster,seed),new PlayerProfile(path),new GameMixer(assets),assets.Csv);
            Press(Keys.Enter);
            Step(2);
            return game;
        }

        private static int Collected(string path)
        {
            var book=new PlayerProfile(path).Album;
            Check.That(!book.Unsaved,"Reading fresh album failed");
            return book.Mask;
        }

        private static void AllFiles(OfficeAssets assets,string path)
        {
            foreach(int number in new[]{3,8,12,16,23,38})
            for(int j=0;j<2;j++)
            {
                int seed=Roll(assets,number,j,null);
                using(StartShift(assets,path,seed))
                {
                    WalkTo(Room.Armory,-.2,.6);
                    Check.That(Kit.Weapon==Floor.Weapon,"Missed weapon shelf");
                    Picture("gun-"+Kit.Weapon);
                    WalkTo(Room.Tool,-.16,.65);
                    Check.That(Kit.Item==Floor.Item,"Missed tool");
                    WalkTo(new PlanPoint(12,5));
                    foreach(var next in OffDuty.Play.Tests.TowerRouteCase.Route(Play.Layout.For(0),Room.HiddenDoor))
                        if(Me.Position.DistanceTo(next)>.4) WalkTo(next,-.18,.16);
                    Check.That(Floor.Found,"Did not discover the cabinets");
                    WalkTo(Room.File,-.22,.84);
                    LookAt(Room.Locker,-.273);
                    Step(3);
                    Check.That(Kit.Has(17+StampBook.Department(number)),"No physical file "+number);
                    if(j==0) Picture("archive-"+number);
                    WalkTo(Room.Locker,-.3,1.05);
                    Check.That(Kit.Wear==Floor.Wear,"Missing gear "+number);
                    Console.WriteLine("Shelf {0}F layout {1} {2} {3} {4} album {5}",
                        number,j,Kit.Weapon,Kit.Item,Kit.Wear,StampBook.Size(game.AlbumMask));
                }
            }
        }

        private static void Tricks(OfficeAssets assets,string path)
        {
            int shield=Roll(assets,3,1,r=>r.Item==Supply.Bubble);
            using(StartShift(assets,path,shield))
            {
                WalkTo(Room.Tool,-.2,.83);
                LookAt(Floor.Snitch.Position,-.123);
                for(int i=0;i<320 && Floor.Snitch.Attack==Strike.Waiting;++i) Step();
                Press(Keys.G);
                for(int i=0;i<150 && !Kit.Has(StampBook.Reflect);++i) Step();
                Check.That(Kit.Has(StampBook.Reflect) && !Floor.Boss.Alive,"Did not reflect report");
                Picture("bounce");
            }
            int chair=Roll(assets,3,1,null);
            using(StartShift(assets,path,chair))
            {
                Grip();
                LookAt(Floor.Snitch.Position,-.156);
                Step(19);
                Press(Keys.RButton);
                Step(3);
                game.Key(Keys.LButton,false);
                for(int i=0;i<90 && !Kit.Has(StampBook.Chair);++i) Step();
                Check.That(Kit.Has(StampBook.Chair),"A real launch missed the reporting employee");
                Picture("chair-hit");
            }
        }

        private static void DodgeSeal(OfficeAssets assets,string path)
        {
            using(StartShift(assets,path,14))
            {
                while(Tick<380 && Floor.Boss.Attack!=Strike.Seal) Step();
                Check.That(Floor.Boss.Attack==Strike.Seal,"No close-range seal");
                int hit=Floor.Boss.ImpactAt;
                var aim=Floor.Boss.Aim;
                Aim(aim,-.352);
                WalkTo(new PlanPoint(12,18.55),-.34,.15,false);
                Aim(aim,-.217);
                Check.That(hit>Tick && Me.Position.DistanceTo(aim)>2.45,"Insufficient time to leave the red circle");
                Picture("stamp-warning");
                Step(hit-Tick+1);
                Picture("slam");
                Check.That(Floor.Boss.Impact==hit && !Kit.Hurt(Tick),"Dodged seal still slowed player");
                Step(22);
                Picture("seal");
                Console.WriteLine("PASS seal dodged by backing up, ink at "+aim+" tick "+hit);
            }
        }

        private static void AllHome(OfficeAssets assets,string folder)
        {
            using(var p=new TowerParty(assets,1,14,Path.Combine(folder,"profiles")))
            {
                p.Open();
                var pilot=new TourPilot(p,0);
                foreach(var sample in pilot.Jobs(new[]{0,1,2,3}))
                {
                    var c=sample;
                    if(pilot.Carrying) c.Held|=Button.Left;
                    c.Send(p.Host);
                    p.Step();
                    if(p.State.Finished) break;
                }
                Check.That(p.State.Reason==RoundEnd.AllHome && p.State.Delivered.Count==4 &&
                    (p.Host.AlbumMask&(1<<StampBook.Sweep))!=0,"Solo sweep not credited");
            }
        }

        private static void Partner(OfficeAssets assets,string folder)
        {
            int seed=Roll(assets,3,1,r=>r.Item==Supply.Coffee);
            using(var p=new TowerParty(assets,2,seed,Path.Combine(folder,"profiles")))
            {
                p.Open();
                var a=p.Sim.Layout.For(0).Annex;
                var me=new W4bTrip(p.Host,p.Sim,p.Step);
                me.Walk(a.Tool.X,a.Tool.Y,0);
                me.Walk(12,2.38,0);
                Check.That(p.Sim.Effects.Showdown.Kit(0).Item==Supply.Coffee,"No coffee for rescue");
                for(int i=0;i<480 && !p.Sim.Effects.Showdown.Kit(1).Hurt(p.State.Tick);++i) p.Step();
                Check.That(p.Sim.Effects.Showdown.Kit(1).Hurt(p.State.Tick),"No slow to cure");
                C1Case.Press(p.Host,Keys.G);
                me.Wait(10);
                Check.That(!p.Sim.Effects.Showdown.Kit(1).Hurt(p.State.Tick) &&
                    p.Sim.Effects.Showdown.Kit(0).Has(StampBook.Rescue),"Cooperative rescue did not count");
            }
            TowerFilm.Play(assets,true,folder);
        }

        private static void CollectEverything(OfficeAssets assets,string folder,string path)
        {
            using(window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(screen=new GameScreen(canvas))
            {
                DodgeSeal(assets,path);
                AllFiles(assets,path);
                Tricks(assets,path);
                AllHome(assets,folder);
                int solo=StampBook.Valid&~((1<<StampBook.Rescue)|(1<<StampBook.Relay));
                Check.That(Collected(path)==solo,"Solo collection missing bits "+(solo^Collected(path)));
                Console.WriteLine("PASS 28/30 stamps by solo play");
                Partner(assets,folder);
                Check.That(Collected(path)==StampBook.Valid,"Unreachable collection entries");
                using(StartShift(assets,path,14))
                {
                    Check.That(game.NewStamps==0 && Kit.Weapon==Weapon.Paper && Kit.Wear==Workwear.None,
                        "Permanent power or stale stamp notification");
                    Step(15);
                    Picture("full-badge");
                    game.Key(Keys.B,true);
                    Picture("complete");
                    game.Key(Keys.B,false);
                    Press(Keys.RButton);
                    Step(3);
                    Check.That(game.NewStamps==0 && StampBook.Level(game.AlbumMask)==5,
                        "Repeat item earned a second stamp");
                }
                Console.WriteLine("PASS 30/30 on one reopened profile via keyboard/mouse + two LAN stamps");
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            game=null;
            window=null;
            screen=null;
        }
    }
}
