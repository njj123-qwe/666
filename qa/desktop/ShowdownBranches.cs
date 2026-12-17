using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class ShowdownSceneCase
    {
        private static int Roll(OfficeAssets assets,int n,int layout,Func<DepartmentState,bool> condition)
        {
            for(int seed=1;seed<9000;seed++)
            {
                var shift=Deck.ForTower(assets.Roster,seed).Draw(1);
                var room=shift.Tower.Floors[0];
                if(room.Number!=n || room.Layout!=layout || shift.Hazard=="M") continue;
                if(condition==null || condition(OfficeSimulation.Open(shift,1).Effects.Showdown.Floor(0))) return seed;
            }
            throw new Exception("Unavailable office");
        }

        private static void Grip()
        {
            WalkTo(new PlanPoint(11.13,13.13));
            LookAt(Play.Passenger(0).Position,-.16);
            game.Key(Keys.LButton,true);
            Step(4);
            Check.That(Play.Current.Holders.ContainsKey(0) && Play.Current.Holders[0]==Play.Passenger(0).Id,"Missed coworker in "+Floor.Number);
            LookAt(new PlanPoint(Me.Position.X,2),-.19);
        }

        private static void Branches(OfficeAssets assets,string path)
        {
            using(window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(screen=new GameScreen(canvas))
            {
                int count=0;
                foreach(int room in new[]{3,8,12,16,23,38})
                for(int arrangement=0;arrangement<=1;++arrangement)
                {
                    int seed=Roll(assets,room,arrangement,null);
                    string prefix="floor-"+room+"-"+arrangement;
                    using(game=new GameFlow(Deck.ForTower(assets.Roster,seed),new PlayerProfile(path),new GameMixer(assets),assets.Csv))
                    {
                        Press(Keys.Enter);
                        Step(2);
                        Check.That(Floor.Number==room && Play.Layout.For(0).Layout==arrangement,"Wrong route");
                        int badge=11+StampBook.Department(room);
                        if(room==3)
                        {
                            WalkTo(new PlanPoint(12,15.57),-.23);
                            for(int t=0;t<270 && !Kit.Has(badge);t++) Step();
                        }
                        if(room==8)
                        {
                            Grip();
                            WalkTo(new PlanPoint(12,20.48),-.2,.065,false);
                            Step(19);
                            Picture(prefix+"-inlet");
                            Press(Keys.RButton);
                            Step(3);
                            game.Key(Keys.LButton,false);
                        }
                        if(room==12 || room==16 || room==38)
                        {
                            LookAt(Room.Switch,-.28);
                            Step(3);
                            if(arrangement==0) Picture(prefix+"-pad");
                            WalkTo(Room.Switch,-.17);
                            Step(20);
                            if(room==16)
                            {
                                LookAt(Play.Passenger(0).Position,-.17);
                                Step(45);
                                Check.That(Play.Passenger(0).Position.Y<10,"Coworker did not approach the lift");
                            }
                            if(room==38)
                            {
                                Grip();
                                WalkTo(new PlanPoint(12,13.5),-.18,.065,false);
                                Step(12);
                                Check.That(Floor.Wind(Tick),"Too late for the gust");
                                Press(Keys.RButton);
                                Step(6);
                                game.Key(Keys.LButton,false);
                                Check.That(Play.Passenger(0).Velocity.Y<-10,"No wind acceleration");
                            }
                        }
                        if(room==23)
                        {
                            Grip();
                            WalkTo(new PlanPoint(12,9.43),-.22,.065,false);
                            for(int t=0;t<335 && !Kit.Has(badge);t++) Step();
                        }
                        if(arrangement==0) Picture(prefix+"-effect");
                        Check.That(Kit.Has(badge) && Floor.FeatureAt>0,"No action "+room+" seed "+seed);
                        if(room==8 || room==38)
                        {
                            Step(160);
                            Check.That(Play.Current.Delivered.Count>0,"Launch failed to reach green elevator "+room);
                        }
                        Console.WriteLine("Department {0}/{1} seed {2} tick {3} effect {4} stamps {5}",
                            room,arrangement,seed,Tick,Floor.FeatureAt,Play.Current.Delivered.Count);
                        ++count;
                    }
                }
                Console.WriteLine("PASS {0} keyboard department runs",count);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            game=null;
            window=null;
            screen=null;
        }
    }
}
