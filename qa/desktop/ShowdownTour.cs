using System;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class ShowdownSceneCase
    {
        private static PlayerBody Me {get{return Play.Player(0);}}
        private static StaffKit Kit {get{return Play.Effects.Showdown.Kit(0);}}
        private static DepartmentState Floor {get{return Play.Effects.Showdown.Floor(Me.Floor);}}
        private static AnnexPlan Room {get{return Play.Layout.For(Me.Floor).Annex;}}
        private static void VerifyAlbumKey()
        {
            game.Key(Keys.B,true);
            Press(Keys.Enter);
            Check.That(game.AlbumOpen && game.Page==GamePage.Door && game.AlbumMask==0,
                "B leaked a menu action or a department");
            game.Focus(false);
            Check.That(!game.AlbumOpen,"Book survived a focus change");
            game.Focus(true);
            game.Key(Keys.B,false);
        }

        private static void VerifyActiveAlbum()
        {
            int before=Kit.FiredAt;
            var here=Me.Position;
            game.Key(Keys.Tab,true);
            game.Key(Keys.W,true);
            game.Key(Keys.B,true);
            Press(Keys.RButton);
            Step(2);
            Check.That(Me.Position.DistanceTo(here)<.001,"Reading an album walked blindly into an attack");
            game.Key(Keys.W,false);
            Check.That(!game.MapOpen && game.AlbumOpen && before==Kit.FiredAt,
                "The map or weapon fired through the book");
            Picture("album");
            game.Key(Keys.Tab,false);
            game.Key(Keys.B,false);
            Press(Keys.Escape);
            int tick=Tick;
            game.Key(Keys.B,true);
            Step(5);
            Check.That(!game.Playing && game.AlbumOpen && tick==Tick,"Pause must also stop the book clock");
            game.Key(Keys.B,false);
            Picture("pause");
            Press(Keys.Escape);
            Step();
            Check.That(game.Playing,"Did not resume after reading album");
        }

        private static double Wrap(double angle) {return Math.Atan2(Math.Sin(angle),Math.Cos(angle));}

        private static void LookAt(PlanPoint target,double pitch=-.13,int duration=0)
        {
            var d=target-Me.Position;
            double first=Me.Yaw,angle=Wrap(Math.Atan2(d.X,-d.Y)-first);
            double vertical=Me.Pitch;
            if(duration==0) duration=6+(int)(Math.Abs(angle)*12);
            for(int i=1;i<=duration;++i)
            {
                double k=.5-.5*Math.Cos(Math.PI*i/duration);
                double yaw=first+k*angle;
                double look=vertical+k*(pitch-vertical);
                game.Look((int)Math.Round(Wrap(yaw-Me.Yaw)/.0025),(int)Math.Round((Me.Pitch-look)/.0025));
                Step();
            }
        }

        private static void WalkTo(PlanPoint target,double pitch=-.15,double stop=.075,bool face=true)
        {
            if(face) LookAt(target,pitch);
            for(int t=0;t<620;++t)
            {
                var d=target-Me.Position;
                bool moving=d.Length>stop;
                double angle=Math.Round(Wrap(Math.Atan2(d.X,-d.Y)-Me.Yaw)*4/Math.PI)*Math.PI/4;
                game.Key(Keys.W,moving && Math.Cos(angle)>.5);
                game.Key(Keys.S,moving && Math.Cos(angle)<-.5);
                game.Key(Keys.A,moving && Math.Sin(angle)<-.5);
                game.Key(Keys.D,moving && Math.Sin(angle)>.5);
                if(!moving) return;
                Step();
            }
            throw new InvalidOperationException("Tour stuck t="+Tick+" from "+Me.Position+" to "+target);
        }

        private static void Spoils()
        {
            for(int i=0;i<5 && Floor.Boss.Alive;++i)
            {
                while(Kit.ReadyAt>Tick) Step();
                if(!Floor.Boss.Alive) break;
                LookAt(Floor.Boss.Position,-.047,4);
                Press(Keys.RButton);
                Step(19);
            }
            Check.That(!Floor.Boss.Alive,"Boss did not retreat");
            Step(33);
            var drop=Floor.Boss.Position;
            LookAt(drop,-.217);
            Picture("drop");
            Step(19);
            WalkTo(drop,-.24,1.15,false);
            Check.That(Kit.Weapon==Weapon.Pan && Kit.Has(StampBook.Boss),"Missing boss weapon");
            if(Floor.Snitch.Alive) LookAt(Floor.Snitch.Position,-.088,16);
            else LookAt(new PlanPoint(12,1),-.086);
            Step(34);
            Picture("pan");
            Press(Keys.RButton);
            Step(4);
            Picture("throw");
            Step(61);
            Check.That(!Floor.Snitch.Alive,"Pan missed the reporter");
            Press(Keys.D1);
            Step(4);
            Check.That(Kit.Weapon==Weapon.Paper,"1 did not cycle back to paper");
            Press(Keys.RButton);
            Step(21);
            Press(Keys.D1);
            Step(4);
            Check.That(Kit.Weapon==Weapon.Stapler,"1 did not recall the first blue gun");
            WalkTo(Room.Tool,-.21,1);
            Check.That(Kit.Item==Supply.Remote,"Missing remote");
            Step(40);
            Picture("tool");
            Press(Keys.G);
            Step(3);
            Check.That(Kit.Item==Supply.None,"G did not spend the remote");
            LookAt(Play.Passenger(0).Position,-.16);
            Step(30);
            Picture("call");
            // Keep the delivery loop in the same take as the fight and loot.
            game.Key(Keys.LButton,true);
            Step(8);
            Check.That(Play.Current.Holders.ContainsKey(0) && Play.Current.Holders[0]==Play.Passenger(0).Id,
                "Failed to catch the returning chair");
            LookAt(new PlanPoint(12,1),-.23);
            WalkTo(new PlanPoint(12,3.37),-.23,.095,false);
            LookAt(new PlanPoint(12,1),-.23,8);
            for(int wait=0;wait<100 && Play.Current.Delivered.Count==0;++wait) Step();
            game.Key(Keys.LButton,false);
            Step(7);
            Check.That(Play.Current.Delivered.Count==1,"First delivery missed green elevator");
            Picture("delivery");
            Step(48);
        }

        private static void Explore()
        {
            double x=Room.HiddenDoor.X;
            WalkTo(new PlanPoint(12,16));
            WalkTo(new PlanPoint(12,23.72));
            WalkTo(new PlanPoint(x,23.72));
            LookAt(Room.HiddenDoor,-.09);
            Check.That(!Floor.Found,"Archive disclosed before approach");
            Picture("cabinet");
            Step(24);
            WalkTo(Room.HiddenDoor,-.013,3.98,false);
            Check.That(Floor.Found,"Door failed to respond");
            Step(5);
            Picture("sliding");
            Step(32);
            WalkTo(Room.HiddenDoor,-.105,1.81);
            Step(6);
            Picture("secret");
            Step(40);
            WalkTo(Room.File,-.216,1.06);
            Check.That(Kit.Has(17+StampBook.Department(Floor.Number)),"Archive record was not collected");
            LookAt(Room.Locker,-.221);
            Picture("file");
            Step(68);
            WalkTo(Room.Locker,-.204,.92,false);
            Step(7);
            Check.That(Kit.Wear!=Workwear.None,"No passive gear in hidden room");
            LookAt(Room.Spare,-.19);
            Picture("gear");
            Step(46);
            WalkTo(Room.Spare,-.21,.84,false);
            Check.That(Kit.Item!=Supply.None,"Missing hidden backup");
            LookAt(Room.HiddenDoor,-.21);
            Step(24);
            game.Key(Keys.Tab,true);
            Picture("found");
            Step(24);
            game.Key(Keys.Tab,false);
            Step(2);
        }

        internal static void Record(OfficeAssets assets,Action<GameFlow,short[]> sample,string path)
        {
            recorder=sample;
            try
            {
                using(game=new GameFlow(Deck.ForTower(assets.Roster,263),new PlayerProfile(Path.GetFullPath(path)),
                    new GameMixer(assets),assets.Csv))
                {
                    Step(62);
                    Press(Keys.Enter);
                    Step(23);
                    WalkTo(Room.Armory,-.27,.79);
                    Step(9);
                    LookAt(Floor.Snitch.Position,-.085);
                    while(Tick<380 && Floor.Snitch.Attack==Strike.Waiting) Step();
                    Check.That(Floor.Snitch.Attack==Strike.Report,"no report");
                    while(Tick<440 && !Floor.Boss.Alive) Step();
                    Check.That(Floor.Boss.Alive,"no boss");
                    LookAt(Floor.Boss.Position,-.072);
                    while(Tick<560 && Floor.Boss.Attack==Strike.Waiting) Step();
                    Step(41);
                    Press(Keys.RButton);
                    Step(7);
                    Spoils();
                    Explore();
                    game.Key(Keys.B,true);
                    Step(147);
                    game.Key(Keys.B,false);
                    Step(21);
                }
            }
            finally { recorder=null; game=null; }
        }
    }
}
