using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static partial class ShowdownCase
    {
        // A live quota and host clock, and a separate arena with controlled
        // contact positions. Production methods own all drops, paths and damage.
        private sealed class Scene
        {
            internal readonly OfficeSimulation Clock;
            internal readonly PlayerBody[] Team;
            internal readonly PassengerBody[] Crowd;
            internal readonly ShowdownPlay Engine;
            internal readonly bool[] InLift, Active;
            internal CartBody Trolley;
            internal int Tick { get {return Clock.Current.Tick;} }
            internal ShowdownFrame View {get {return Engine.Frame();}}
            internal DepartmentState Room {get {return View.Floor(0);}}
            internal FloorMap Map {get {return Clock.Layout.For(0);}}
            internal StaffKit Me {get {return View.Kit(0);}}
            internal int First {get {return Array.FindIndex(Crowd,p=>p.Floor==0);}}
            internal Scene(Func<DepartmentState,bool> target,int crew=1)
            {
                var deck=Deck.ForTower(Shifts,971);
                for(int seed=1;seed<900;seed++)
                {
                    var game=OfficeSimulation.Open(deck.Draw(crew),seed);
                    if(!target(game.Effects.Showdown.Floor(0))) continue;
                    Clock=game;
                    Team=Enumerable.Range(0,crew).Select(game.Player).ToArray();
                    Crowd=Enumerable.Range(0,game.Current.Total).Select(game.Passenger).ToArray();
                    InLift=new bool[crew];
                    Active=Enumerable.Repeat(true,crew).ToArray();
                    Trolley=game.Cart;
                    Engine=new ShowdownPlay(game.Layout,Team,Crowd,Active,InLift);
                    return;
                }
                throw new InvalidOperationException("No fixture for this supply");
            }
            internal void Next(KitKeys key=KitKeys.None,bool fire=false,int mask=1)
            {
                var cmd=new PlayerIntent[Team.Length];
                cmd[0].Kit=key;
                cmd[0].SlidePressed=fire;
                Engine.Step(Clock.Current,cmd,mask,Trolley);
                Clock.Tick(null);
            }
            internal void Wait(int count)
            {
                for(int i=0;i<count;++i) Next();
            }
            internal void Face(PlanPoint point)
            {
                var d=point-Team[0].Position;
                Team[0].Yaw=Math.Atan2(d.X,-d.Y);
            }
        }

        private static void RunKit()
        {
            var s=new Scene(d=>StampBook.Department(d.Number)>=0,4);
            var a=s.Map.Annex;
            Check.Eq(48.0,s.Map.Width);
            Check.Eq(36.0,s.Map.Depth);
            for(int i=0;i<4;i++) s.Team[i].Position=a.Armory;
            s.Next();
            var gun=s.Room.Weapon;
            Check.Eq(15,s.Room.WeaponMask);
            Check.Eq(gun,s.View.Kit(3).Weapon);
            s.Next(KitKeys.Weapon);
            Check.Eq(Weapon.Paper,s.Me.Weapon);
            s.Next(KitKeys.Weapon);
            Check.Eq(gun,s.Me.Weapon);
            s.Team[0].Position=a.Tool;
            s.Next();
            Check.Eq(1,s.Room.ItemMask);
            Check.Eq(s.Room.Item,s.Me.Item);
            s.Team[0].Position=a.HiddenDoor-new PlanPoint(0,4.7);
            s.Next();
            Check.Eq(false,s.Room.Found);
            s.Team[0].Position=a.HiddenDoor-new PlanPoint(0,4.1);
            s.Next();
            Check.Eq(true,s.Room.Found);
            Check.Eq(Workwear.None,s.Me.Wear);
            s.Team[0].Position=a.Locker;
            s.Next();
            Check.Eq(s.Room.Wear,s.Me.Wear);
            Check.Eq(true,s.Me.Has(3+(int)s.Room.Wear));
            Check.Eq(false,s.Me.Has(17+StampBook.Department(s.Room.Number)));
            s.Team[0].Position=a.File;
            s.Next();
            Check.Eq(true,s.Me.Has(17+StampBook.Department(s.Room.Number)));
            Check.Eq(Bulletin.Archive,s.Me.Story);
            s.Team[0].Position=a.Spare;
            s.Next();
            Check.Eq(0,s.Room.SpareMask,"a full bag keeps the spare in the world");
            Check.Eq(s.Room.Item,s.Me.Item);
            Check.Eq(1,s.Room.LockerMask);
            var saved=s.Me;
            s.Team[0].Floor=1;
            s.Team[0].Position=new PlanPoint(16.8,2.1);
            s.Next(KitKeys.None,false,3);
            Check.Eq(saved.Item,s.Me.Item);
            Check.Eq(saved.Wear,s.Me.Wear);
            Check.Eq(saved.Weapon,s.Me.Weapon);
            for(int n=1;n<4;++n)
            {
                s.Team[0].Floor=n;
                var annex=s.Clock.Layout.For(n).Annex;
                s.Team[0].Position=annex.Armory;
                s.Next(KitKeys.None,false,(1<<(n+1))-1);
                s.Team[0].Position=annex.HiddenDoor;
                s.Next(KitKeys.None,false,(1<<(n+1))-1);
                s.Team[0].Position=annex.Locker;
                s.Next(KitKeys.None,false,(1<<(n+1))-1);
                if(n==2)
                {
                    Check.Eq(126,s.Me.Album&126,"first three stations offer all guns and passive gear");
                    var before=s.Me;
                    s.Next(KitKeys.Weapon|KitKeys.Wear,false,7);
                    Check.Eq(false,before.Weapon==s.Me.Weapon || before.Wear==s.Me.Wear);
                }
            }
            Check.Eq(4,Enumerable.Range(0,4).Select(f=>s.View.Floor(f).Item).Distinct().Count());
            var cart=new Scene(d=>true);
            cart.Trolley.Position=cart.Map.Annex.HiddenDoor-new PlanPoint(0,3.54);
            cart.Next();
            Check.Eq(true,cart.Room.Found);
            var chair=new Scene(d=>true);
            chair.Crowd[chair.First].Position=chair.Map.Annex.HiddenDoor-new PlanPoint(0,3.85);
            ChairSlide.Launch(ref chair.Crowd[chair.First],1,0,Math.PI);
            chair.Next();
            Check.Eq(true,chair.Room.Found);
            Console.WriteLine("OK inventory · 4 personal pickups · 3 approaches · 4 floors");
        }

        private static void RunRooms()
        {
            foreach(int n in new[]{1,3,8,12,16,23,28,38,50})
            {
                var s=new Scene(d=>d.Number==n);
                var a=s.Map.Annex;
                var p=a.Feature(1);
                int i=s.First;
                if(n==8 || n==23 || n==28)
                {
                    s.Crowd[i].Position=p;
                    ChairSlide.Launch(ref s.Crowd[i],1,0,Math.PI);
                }
                else s.Team[0].Position=p;
                if(n==38 || n==50)
                {
                    s.Crowd[i].Position=new PlanPoint(12,14);
                    ChairSlide.Launch(ref s.Crowd[i],1,0,Math.PI);
                }
                s.Next();
                if(n==1)
                {
                    Check.Eq(true,s.Engine.Scale(0,s.Tick)>1.5);
                    Check.Eq(true,s.Me.HasMod(ComboMod.JetCart));
                    Check.Eq(Bulletin.DriftPad,s.Me.Story);
                    Check.Eq(true,s.Me.Coins>=25);
                }
                if(n==16)
                {
                    Check.Eq(0,s.Room.FeatureAt);
                    s.Wait(14);
                    Check.Eq(true,s.Engine.Called(i));
                    double old=s.Crowd[i].Position.Y;
                    Check.Eq(true,s.Engine.Guide(i,ref s.Crowd[i]));
                    Check.Eq(true,old>s.Crowd[i].Position.Y);
                }
                if(n==3) Check.Eq(true,s.Engine.Scale(0,s.Tick)>1.3);
                if(n==8)
                {
                    Check.Eq(6.18,s.Crowd[i].Position.Y);
                    Check.Eq(-6.55,s.Crowd[i].Velocity.Y);
                    for(int t=0;t<100;t++) ChairSlide.Move(ref s.Crowd[i],s.Map);
                    Check.Eq(true,s.Map.Delivery.Contains(s.Crowd[i].Position),"chute is usable");
                }
                if(n==12) Check.Eq(s.Tick+310,s.Room.Snitch.Stunned);
                if(n==23) Check.Eq(s.Tick+285,s.Me.GuardUntil);
                if(n==28)
                {
                    Check.Eq(1,s.Crowd[i].Floor,"28F chute teleports coworker to next floor");
                    Check.Eq(Bulletin.ChuteSend,s.Me.Story);
                    Check.Eq(Mishap.Chute,s.Room.Clash);
                    Check.Eq(true,s.Me.Coins>=ShowdownTuning.CoinChuteDrop);
                }
                if(n==38) Check.Eq(-11.9,s.Crowd[i].Velocity.Y);
                if(n==50)
                {
                    Check.Eq(true,s.Crowd[i].Velocity.Y<=-12.5,"50F rotor pushes chairs north");
                    Check.Eq(Bulletin.RotorWind,s.Me.Story);
                }
                Check.Eq(s.Tick,s.Room.FeatureAt,"department "+n);
                Check.Eq(false,s.Room.Ready(s.Tick+1));
                Check.Eq(true,s.Room.Ready(s.Tick+601));
                int deptIdx=StampBook.Department(n);
                if(deptIdx>=0) Check.Eq(true,s.Me.Has(11+deptIdx));
            }
            Console.WriteLine("OK all nine department actions");
        }
    }
}
