using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using OffDuty.Rules;
using OffDuty.Rules.Tests;
using OffDuty.Net;

namespace OffDuty.Play.Tests
{
    internal static partial class LeaveCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));
        private static PlanPoint P(double x, double y) { return new PlanPoint(x,y); }
        private static int largest;

        private static void Run()
        {
            Layouts();
            Acting();
            Draws();
            var session = new LocalSession(Deck.ForTower(Shifts,407));
            session.Rehearse();
            Check.Eq(true,session.Shift.Practice);
            var practice = new Trip(session.Simulation);
            practice.Sign();
            practice.Ride(0,false);
            session.ReturnToLobby();
            Check.Eq(Deck.ForTower(Shifts,407).Draw(1).Ticket,session.Open().Ticket,"rehearsal spent the next draw");
            foreach(int number in TowerFloor.Numbers)
            foreach(int plan in new[] {0,1})
            {
                var trip = Regular(number,plan);
                trip.Sign();
                if(number!=23) continue;
                trip.Ride(1,false,true);
                var sliding = Regular(number,plan);
                sliding.Sign();
                sliding.Ride(1,true,true);
            }
            Console.WriteLine("0.5 rehearsal delivered with real controls, largest view {0}",largest);
        }

        private static Trip Regular(int number,int layout,int n=1)
        {
            var floors=new[] {number==8?3:8,number}.Concat(TowerFloor.Numbers.Where(k=>k!=number && k!=8 && k!=3))
                .Take(4).Select(k=>new TowerFloor(k,layout,0,TowerFloor.MainFor(k)==ToyKind.Belt?ToyKind.Fan:ToyKind.Belt,1)).ToArray();
            var places=new[]{new TowerPlace(0,0),new TowerPlace(1,6),new TowerPlace(2,2),new TowerPlace(3,4),
                new TowerPlace(1,1),new TowerPlace(0,2),new TowerPlace(2,3)};
            var shift=TowerTicket.Create(Roster.TowerRevision,n,"K","W","ABCD",
                new TowerPlan(floors,places.Take(3+n).ToArray()));
            var t=new Trip(OfficeSimulation.Open(shift,874));
            t.Walk(P(12,5));
            t.Walk(P(16.8,5));
            t.Walk(P(16.8,2.4));
            var lift=t.Input();
            lift.LiftPressed=true;
            t.Next(lift);
            t.Wait(34);
            Check.Eq(1,t.Player.Floor);
            t.Walk(P(16.8,5));
            t.Walk(P(12,5));
            t.Walk(P(12,14.6));
            return t;
        }

        private static void Layouts()
        {
            int routes=0;
            foreach(int number in TowerFloor.Numbers)
            foreach(int plan in new[] {0,1})
            {
                var spec=new TowerFloor(number,plan,0,TowerFloor.MainFor(number)==ToyKind.Belt ? ToyKind.Fan : ToyKind.Belt,0);
                var closed=DepartmentLayout.Build(spec);
                var map=DepartmentLayout.Build(spec,true);
                var door=map.Annex.SideDoor;
                var entry=door-P(1,0); var exit=door+P(1,0);
                Check.Eq(false,closed.Visible(entry,exit));
                Check.Eq(true,map.CanPass(entry,exit,OfficeLayout.CartRadius),number+"F / "+plan+" gate");
                Check.Eq(true,map.CanStand(map.Annex.Form,AnnexPlan.SignRadius));
                var rail=map.Annex.Rail;
                if(number!=23) {Check.Eq(null,rail);continue;}
                Check.Eq(map.Stations[6],rail.Start);
                double clear=10;
                for(double m=0;m<rail.Length;m+=.02)
                {
                    var p=rail.At(m);
                    var next=rail.At(m+.25);
                    Check.Eq(true,map.CanPass(p,next,OfficeLayout.PassengerRadius),"blocked rail at "+p);
                    Check.Eq(true,p.DistanceTo(next)<=.250001,"speed spike");
                    foreach(var b in map.Blocks)
                    {
                        double x=Math.Max(0,Math.Max(b.MinX-p.X,p.X-b.MaxX));
                        double y=Math.Max(0,Math.Max(b.MinY-p.Y,p.Y-b.MaxY));
                        clear=Math.Min(clear,Math.Sqrt(x*x+y*y));
                    }
                }
                Check.Eq(true,clear>1.3);
                Console.WriteLine("23F dolly {0} length={1:F2} m clearance={2:F2} m",plan,rail.Length,clear);
                ++routes;
            }
            Check.Eq(2,routes);
        }

        private sealed class Trip
        {
            internal readonly OfficeSimulation Sim;
            internal int Tick {get{return Sim.Current.Tick;}}
            internal PlayerBody Player {get{return Sim.Player(0);}}
            internal FloorMap Map {get{return Sim.Layout.For(Player.Floor);}}
            internal DepartmentState Room {get{return Sim.Effects.Showdown.Floor(Player.Floor);}}
            internal StaffKit Kit {get{return Sim.Effects.Showdown.Kit(0);}}
            private RoomFrame known;
            internal Trip(OfficeSimulation sim) { Sim=sim; Verify(); }
            private void Verify()
            {
                var bytes=ViewWire.Write(new RoomFrame(Sim),new int[4]).Skip(3).ToArray();
                var view=ViewWire.Read(bytes,known);
                Check.Eq(true,view!=null,"rejected live view "+Tick+" at "+Player.Position);
                largest=Math.Max(largest,bytes.Length);
                var show=view.Effects.Showdown;
                Check.Eq(Room.SignedAt,show.Floor(Player.Floor).SignedAt);
                Check.Eq(Room.Left.Role,show.Floor(Player.Floor).Left.Role);
                Check.Eq(Room.Right.Role,show.Floor(Player.Floor).Right.Role);
                Check.Eq(Room.Clash,show.Floor(Player.Floor).Clash);
                Check.Eq(Room.Approved,view.Effects.Tower.Map(Player.Floor).SideOpen);
                Check.Eq(Kit.RailAt,show.Kit(0).RailAt);
                for(int i=0;i<Sim.Current.Total;++i)
                {
                    var r=Sim.Passenger(i);
                    if(!Sim.Effects.Tower.Visited(r.Floor))
                    { Check.Eq(Trait.None,view.Riders[i].Trait); continue; }
                    Check.Eq(r,view.Riders[i]);
                }
                known=view;
            }
            internal PlayerIntent Input()
            {
                return new PlayerIntent(Sim.Current.RoundId,0,Tick+1){GrabHeld=Sim.Current.Holders.ContainsKey(0)};
            }
            internal void Next(PlayerIntent input)
            {
                var before=Player;
                Sim.Tick(new[]{input});
                if(before.Floor==Player.Floor)
                    Check.Eq(true,Map.CanPass(before.Position,Player.Position,OfficeLayout.PlayerRadius),"walk chord "+Tick);
                Verify();
            }
            internal void Wait(int n=1) { for(int i=0;i<n;++i) Next(Input()); }
            internal void Walk(PlanPoint to,double stop=.035)
            {
                int start=Tick;
                while(Player.Position.DistanceTo(to)>stop)
                {
                    Check.Eq(true,Tick-start<700,"stuck "+Player.Position+" toward "+to);
                    var p=Player;
                    var d=to-p.Position;
                    var input=Input();
                    double scale=(input.GrabHeld?.052:.09)*Kit.Stride(Tick+1);
                    double divisor=Math.Max(scale,d.Length)*1.0000001;
                    input.Forward=(d.X*Math.Sin(p.Yaw)-d.Y*Math.Cos(p.Yaw))/divisor;
                    input.Strafe=(d.X*Math.Cos(p.Yaw)+d.Y*Math.Sin(p.Yaw))/divisor;
                    Next(input);
                }
            }
            internal void Sign()
            {
                var old=Sim.Effects.Tower;
                var site=Map.Annex;
                Check.Eq(false,Room.Approved);
                Walk(site.Form);
                int start=Tick;
                while(Room.Boss.Attack!=Strike.Seal || Room.Boss.Aim.DistanceTo(site.Form)>AnnexPlan.SignRadius)
                {
                    Check.Eq(true,Tick-start<550,"no call on "+Room.Number+"F");
                    Wait();
                }
                int impact=Room.Boss.ImpactAt;
                Walk(Room.Number==23 ? P(16.9,20.2) : P(12.85,17.1));
                Check.Eq(true,Player.Position.DistanceTo(Room.Boss.Aim)>2.45);
                if(Tick<impact) Wait(impact-Tick);
                Check.Eq(impact,Room.SignedAt,"late sign "+Room.Boss.Attack);
                Check.Eq(false,Room.Forged);
                Check.Eq(true,Kit.RushUntil>=impact+399 && Room.Found && Map.SideOpen);
                Check.Eq(false,old.Map(Player.Floor).SideOpen,"changed a prior snapshot");
                Check.Eq(true,Kit.HurtAt!=impact,"seal still hurt after dodge");
                Console.WriteLine("signed {0}F tick={1} from arrival on form={2} ticks",Room.Number,Tick,Tick-start);
            }
            internal void Ride(int index,bool soloChair,bool sync=false)
            {
                var rail=Map.Annex.Rail;
                Walk(P(17.1,25.8));
                Walk(P(16.85,30.74));
                Walk(rail.Start,1.42);
                var input=Input();
                var r=Sim.Passenger(index);
                var offset=r.Position-Player.Position;
                input.YawDelta=GroundMotion.Wrap(Math.Atan2(offset.X,-offset.Y)-Player.Yaw);
                input.GrabHeld=input.GrabPressed=true;
                Next(input);
                Check.Eq(r.Id,Sim.Current.Holders[0]);
                Wait(18);
                if(sync)
                {
                    int delay=rail.LensWait(Tick+1,Room.FeatureAt,soloChair);
                    Check.Eq(true,delay>=0);
                    Wait(delay);
                }
                input=Input();
                if(soloChair) input.SlidePressed=true;
                else input.UseHeld=true;
                int start=Tick;
                Next(input);
                if(soloChair) Wait();
                Check.Eq(true,soloChair ? Sim.Passenger(index).RailAt>0 : Kit.RailAt>0,"boarding");
                bool inside=false;
                while(soloChair ? Sim.Passenger(index).RailAt>0 : Kit.RailAt>0)
                {
                    var prior=Sim.Passenger(index);
                    Wait();
                    var after=Sim.Passenger(index);
                    if(after.Position.DistanceTo(Map.Annex.Locker)<1.55) inside=true;
                    Check.Eq(true,Tick-start<345 && after.Position.DistanceTo(prior.Position)<.261);
                    Check.Eq(true,Map.CanPass(prior.Position,after.Position,OfficeLayout.PassengerRadius));
                }
                var parked=Sim.Passenger(index);
                Check.Eq(true,inside && parked.Position.Y>3.3 && parked.Position.Y<5.45);
                Check.Eq(0,Sim.Current.Progress[r.Id]);
                Console.WriteLine("rail={0} seat-only={1} rideTicks={2} seat={3} lens={4} gear={5}",
                    Map.Layout,soloChair,Tick-start,parked.Position,Room.FeatureAt>start,Kit.Wear);
                if(sync) Check.Eq(true,Room.FeatureAt>start && Kit.GuardUntil>Tick,
                    "timed departure missed the moving lens");
                if(soloChair)
                {
                    Check.Eq(true,parked.OnChair && !parked.Rolling && Kit.Wear==Workwear.None);
                    return;
                }
                Check.Eq(Room.Wear,Kit.Wear);
                Check.Eq(true,Player.Position.DistanceTo(rail.End)<.01);
                Check.Eq(r.Id,Sim.Current.Holders[0]);
                Walk(P(12,3.15));
                Wait(75);
                Check.Eq(1,Sim.Current.Delivered.Count);
            }
        }
    }
}
