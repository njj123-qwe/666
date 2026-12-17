using System;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Exercise the new controls through the same TCP input queue as a player.
    // No synthetic snapshots or direct mutations of the authority.
    internal static class ShowdownTogetherCase
    {
        private static void Walk(TowerParty p, int slot, double x, double y)
        {
            var game=p.Players[slot];
            var end=new PlanPoint(x,y);
            var pilot=new W4bTrip(game,p.Sim,p.Step);
            var heading=end-pilot.Me.Position;
            pilot.Face(Math.Atan2(heading.X,-heading.Y));
            pilot.Wait(3);
            for(int i=0;i<520;i++)
            {
                var me=p.Sim.Player(slot);
                var d=end-me.Position;
                var angle=Math.Round((Math.Atan2(d.X,-d.Y)-me.Yaw)*4/Math.PI)*Math.PI/4;
                bool moving=d.Length>.21;
                game.Key(Keys.W,moving && Math.Cos(angle)>.5);
                game.Key(Keys.S,moving && Math.Cos(angle)<-.5);
                game.Key(Keys.A,moving && Math.Sin(angle)<-.5);
                game.Key(Keys.D,moving && Math.Sin(angle)>.5);
                p.Step();
                if(!moving) return;
            }
            throw new Exception("Stuck "+p.Sim.Player(slot).Position+" to "+end+" on "+p.Sim.Player(slot).Floor);
        }

        private static ShowdownFrame Sync(TowerParty p,int steps=4)
        {
            for(int i=0;i<steps;i++) p.Step();
            // The public host sends full views at ticks 5k and 5k+3.
            while(p.State.Tick%5!=0 && p.State.Tick%5!=3 && !p.State.Finished) p.Step();
            p.Wait(()=>p.Guest.Room.Frame.State.Tick==p.State.Tick);
            var view=p.Guest.Room.Frame.Effects.Showdown;
            for(int i=0;i<p.Players.Length;i++)
            {
                var k=view.Kit(i);
                var live=p.Sim.Effects.Showdown.Kit(i);
                Check.That(live.Weapon==k.Weapon && live.Wear==k.Wear && live.Album==k.Album &&
                    live.FiredAt==k.FiredAt && live.Item==k.Item && k.Album==p.Players[i].AlbumMask,
                    "Guest view or local album diverged at "+p.State.Tick+" slot "+i);
            }
            return view;
        }

        private static Workwear Locker(TowerParty p, int floor)
        {
            var a=p.Sim.Layout.For(floor).Annex;
            Console.WriteLine("Locker "+floor+" number "+a.Number+" at "+a.Locker);
            Walk(p,1,12,16);
            // The sleeping pods span the centre aisle. Follow the front of
            // the stage to reach the side passage on the second stop.
            double aisle=a.Number==12 ? 19.65 : 23.72;
            Walk(p,1,12,aisle);
            Walk(p,1,a.HiddenDoor.X,aisle);
            var before=Sync(p);
            Check.That(!before.Floor(floor).Found && before.Floor(floor).Wear==Workwear.None &&
                before.Floor(floor).Spare==Supply.None,"Room contents leaked before discovery");
            Walk(p,1,a.HiddenDoor.X,27.2);
            var opened=Sync(p,32).Floor(floor);
            Check.That(opened.Found && opened.Wear!=Workwear.None && opened.Spare!=Supply.None,
                "Guest did not open the door");
            Walk(p,1,a.Locker.X,a.Locker.Y);
            var after=Sync(p);
            var wear=after.Kit(1).Wear;
            Check.That(after.Floor(floor).LockerMask==2 && wear==opened.Wear &&
                after.Kit(0).Wear==Workwear.None,"Gear applied to another player");
            return wear;
        }

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            string folder=Path.GetFullPath("SD-LAN-"+Guid.NewGuid().ToString("N"));
            int first,second;
            using(var p=new TowerParty(assets,2,14,folder))
            {
                p.Open();
                var a=p.Sim.Layout.For(0).Annex;
                var initial=Sync(p);
                var gun=initial.Floor(0).Weapon;
                var item=initial.Floor(0).Item;
                Check.That(initial.Floor(1).Number==0 && initial.Floor(0).Wear==Workwear.None,
                    "Unvisited office visible");
                Walk(p,1,a.Armory.X,a.Armory.Y);
                var who=Sync(p);
                Check.That(who.Floor(0).WeaponMask==2 && who.Kit(1).Weapon==gun &&
                    who.Kit(0).Weapon==Weapon.Paper,"Guest weapon affected host");
                C1Case.Press(p.Guest,Keys.D1);
                Check.That(Sync(p).Kit(1).Weapon==Weapon.Paper,"Switch-to-paper edge lost or repeated");
                C1Case.Press(p.Guest,Keys.D1,Keys.RButton);
                who=Sync(p);
                Check.That(who.Kit(1).Weapon==gun && who.Kit(1).FiredAt>0 && who.Kit(0).FiredAt==0,
                    "Guest switch and shot were not applied together");
                Walk(p,0,a.Armory.X,a.Armory.Y);
                who=Sync(p);
                Check.That(who.Floor(0).WeaponMask==3 && who.Kit(0).Weapon==gun,"Rack must be shared");
                Walk(p,1,12,9);
                Walk(p,1,a.Tool.X,a.Tool.Y);
                who=Sync(p);
                Check.That(who.Kit(1).Item==item && who.Kit(0).Item==Supply.None,"Wrong owner on tool");
                if(item==Supply.Tape)
                {
                    Walk(p,1,12,11);
                    var pilot=new W4bTrip(p.Guest,p.Sim,p.Step);
                    pilot.Face(0);
                }
                C1Case.Press(p.Guest,Keys.G);
                who=Sync(p);
                Check.That(who.Kit(1).Item==Supply.None && who.Floor(0).ItemMask==2,
                    "Guest G did not consume the tool "+item);
                var gear=Locker(p,0);
                Walk(p,1,a.HiddenDoor.X,23.72);
                Walk(p,1,12,23.72);
                Walk(p,1,12,5);
                Walk(p,1,16.8,5);
                Walk(p,1,16.8,2.1);
                C1Case.Press(p.Guest,Keys.F);
                Sync(p,43);
                Check.That(p.Sim.Player(0).Floor==0 && p.Sim.Player(1).Floor==1,"Lost observer on floor change");
                Walk(p,1,16.8,5);
                Walk(p,1,12,5);
                var other=Locker(p,1);
                Check.That(gear!=other,"Equipment bag repeated early");
                C1Case.Press(p.Guest,Keys.D2);
                who=Sync(p,11);
                Check.That(who.Kit(1).Wear==gear && who.Kit(0).Wear==Workwear.None,
                    "Guest 2 did not re-equip the first wearable");
                first=p.Host.AlbumMask;
                second=p.Guest.AlbumMask;
                Check.That(first!=second,"Crossed collections");
                Console.WriteLine("PASS loopback: guest {0} + {1}; two stops {2}/{3}; tick {4}; personal album {5}/{6}",
                    gun,item,gear,other,p.State.Tick,StampBook.Size(first),StampBook.Size(second));
            }
            Check.That(new PlayerProfile(Path.Combine(folder,"seat0")).Album.Mask==first &&
                new PlayerProfile(Path.Combine(folder,"seat1")).Album.Mask==second,
                "Reopening a profile mixed the two collections");
        }
    }
}
