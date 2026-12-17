using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Play;

// Matched solo runs against an unmodified copy of the Windows build.
// Fixed driver. No attacks or slides. Only the two remote tests use G. Draws match the
// 0.3 survey. Paired per ticket, one example per distinct floor order.
static class OfficeComparison {
    static readonly Dictionary<int,WalkNet> graphs=new Dictionary<int,WalkNet>();
    static readonly int[] jobs = {0,1,2};
    static StreamWriter overview, traces, geometry;
    static WalkNet Net(FloorMap m) {
        int key=m.Number*10+m.Layout;
        WalkNet g;
        if(!graphs.TryGetValue(key,out g)) {
            graphs.Add(key,g=new WalkNet(m.CanPass,.79));
            foreach(var b in m.Blocks)
                geometry.WriteLine(string.Join(",",key,b.Kind,b.MinX,b.MinY,b.MaxX,b.MaxY));
        }
        return g;
    }
    static IEnumerable<PlayerIntent> Drive(OfficeSimulation sim,Leg pilot,string tag) {
        // Separate follow-up. For every itinerary with the meeting floor
        // second, use the existing dismissal button before collecting rider 2.
        if(tag=="podium") {
            foreach(var u in pilot.Deliver(0)) yield return u;
            foreach(var u in pilot.Travel(1)) yield return u;
            var stage=sim.Layout.For(1).Annex.Switch;
            foreach(var u in pilot.To(stage,.2)) yield return u;
            for(int t=0;t<45&&sim.Effects.Showdown.Floor(1).FeatureAt==0;t++)yield return pilot.Stay();
            int hit=sim.Effects.Showdown.Floor(1).FeatureAt;
            Check(hit>0,"podium not triggered");
            foreach(var u in pilot.To(new PlanPoint(12,3.55),.11)) yield return u;
            var aim=new PlanPoint(12,5.12);
            while(sim.Current.Tick<hit+282 && sim.Passenger(1).Position.DistanceTo(aim)>.27)
                yield return pilot.Stay();
            foreach(var u in pilot.Play(new List<int>{1,2},true)) yield return u;
            yield break;
        }
        if(tag=="locker"||tag=="bonus") {
            var site=sim.Layout.For(0).Annex;
            foreach(var u in pilot.To(site.Locker,.66)) yield return u;
            Check(sim.Effects.Showdown.Kit(0).Wear!=Workwear.None,"missing gear");
            if(tag=="bonus") {
                if(sim.Effects.Showdown.Kit(0).Item!=Supply.Remote)
                    foreach(var u in pilot.To(site.Spare,.65)) yield return u;
                Check(sim.Effects.Showdown.Kit(0).Item==Supply.Remote,"missing remote in first locker room");
            }
        }
        if(tag=="remote"||tag=="bonus") {
            foreach(var u in pilot.Deliver(0)) yield return u;
            if(sim.Effects.Showdown.Kit(0).Item!=Supply.Remote) {
                foreach(var u in pilot.To(sim.Layout.For(0).Annex.Tool,.67)) yield return u;
            }
            Check(sim.Effects.Showdown.Kit(0).Item==Supply.Remote,"remote not acquired");
            foreach(var u in pilot.Travel(1)) yield return u;
            foreach(var u in pilot.To(new PlanPoint(12,5.25),.11)) yield return u;
            var press = pilot.Stay();
            press.Kit=KitKeys.Tool;
            yield return press;
            Check(sim.Effects.Showdown.Kit(0).Item==Supply.None,"remote not used");
            for(int i=0;i<395;++i) {
                if(i>=2 && sim.Passenger(1).Position.DistanceTo(pilot.Me.Position)<1.17 &&
                    sim.Passenger(1).Velocity.Length<.01) break;
                yield return pilot.Stay();
            }
            foreach(var u in pilot.Play(new List<int>{1,2},true)) yield return u;
            yield break;
        }
        foreach(var u in pilot.Play(jobs.ToList(),true)) yield return u;
    }
    static void Check(bool success,string label) { if(!success)throw new Exception(label); }
    static void Test(Shift shift,int index,int serial,string tag) {
        var sim=OfficeSimulation.Open(shift,51070+index);
        var pilot=new Leg(sim,0,f=>Net(sim.Layout.For(f)),shift.Ids);
        var input=Drive(sim,pilot,tag).GetEnumerator();
        int t1=0,t3=0,slow=0,hits=0,go=0,open=0,walkWing=0,active=0,stamps=0,gunTime=0;
        var rooms=shift.Tower.Floors;
        var map=sim.Layout.For(0);
        var site=map.Annex;
        var start=sim.Effects.Showdown.Floor(0);
        var trace=new StringBuilder();
        var second=new StringBuilder();
        int t2=0,arrive=0,call=0,take=0;
        while(!sim.Current.Finished) {
            var before=pilot.Me;
            Check(input.MoveNext(),"driver stopped");
            var u=input.Current;
            Check(!u.SlidePressed&&(u.Kit==KitKeys.None||(tag=="remote"||tag=="bonus")&&u.Kit==KitKeys.Tool)&&Math.Abs(u.YawDelta)<=.0550001&&
                Math.Abs(u.Forward)%1==0&&Math.Abs(u.Strafe)%1==0,"unexpected control");
            var next=sim.Tick(new[]{u});
            pilot.Observe(before);
            var view=sim.Effects.Showdown;
            var kit=view.Kit(0);
            var r=view.Floor(0);
            var p=pilot.Me;
            var v=p.Position;
            int now=next.Tick;
            if(kit.Hurt(now))++slow;
            if(kit.HurtAt==now&&kit.Hurt(now))++hits;
            if(next.Stamped.Count>0) {
                ++stamps;
                if(stamps==1)t1=now;
                if(stamps==2)t2=now;
                if(stamps==3)t3=now;
            }
            if(r.Found&&open==0)open=now;
            if(kit.Wear!=Workwear.None&&go==0)go=now;
            if(kit.Weapon!=Weapon.Paper&&gunTime==0)gunTime=now;
            if(p.RideTicks==0) {
                ++active;
                if(v.X < -8 || v.X > 32 || v.Y > 28)++walkWing;
            }
            if(p.Floor==1 && p.RideTicks==0 && t2==0) {
                if(arrive==0)arrive=now;
                if(u.Kit==KitKeys.Tool)call=now;
                if(u.GrabPressed)take=now;
                if((now-arrive)%6==0||u.GrabPressed||u.Kit==KitKeys.Tool) {
                    var q=sim.Passenger(1).Position;
                    second.AppendFormat("{0}:{1}:{2}:{3}:{4} ",now,(int)Math.Round(v.X*100),(int)Math.Round(v.Y*100),
                        (int)Math.Round(q.X*100),(int)Math.Round(q.Y*100));
                }
            }
            if(p.Floor==0 && p.RideTicks==0 && (now%6==0||now==1||next.Stamped.Count>0||now==go||now==open))
                trace.AppendFormat("{0}:{1}:{2} ",now,(int)Math.Round(v.X*100),(int)Math.Round(v.Y*100));
        }
        var end=sim.Current;
        Check(stamps==3&&end.Passed&&end.Reason==RoundEnd.ClockOut&&end.Points==300&&
            end.Recordable&&pilot.Takes==3&&pilot.Lifts==2&&end.Remaining>0&&
            sim.Passenger(3).Active&&end.Tick+end.Remaining==9000,"invalid finish");
        var result=sim.Effects.Showdown;
        var rr=jobs.Select(f=>result.Floor(f)).ToArray();
        Check(result.Floor(3).Number==0,"unexpected visit");
        Check(arrive>0&&take>arrive&&take<t2&&t2<t3&&((tag=="remote"||tag=="bonus")==(call>0)),"second stop");
        traces.WriteLine("{0},{1},{2},{3}",serial,tag,trace.ToString().Trim(),second.ToString().Trim());
        overview.WriteLine(string.Join(",",serial,index,tag,
            string.Join(".",rooms.Select(x=>x.Number)),string.Join(".",rooms.Select(x=>x.Layout)),
            string.Join(".",shift.Tower.Places.Select(x=>x.Station)),string.Join(".",shift.Ids),
            shift.Hazard,shift.Gear,t1,t3,end.Tick,end.Points,pilot.Metres.ToString("F2"),active,walkWing,
            slow,hits,open,go,gunTime,rr.Count(r=>r.Found),rr.Count(r=>r.LockerMask!=0),
            rr.Count(r=>r.WeaponMask!=0),rr.Count(r=>r.ItemMask!=0||r.SpareMask!=0),
            rr.Count(r=>r.FeatureAt>0),rr.Count(r=>r.Boss.Maximum!=0),result.Kit(0).Album,
            string.Join(".",rr.Select(x=>x.FeatureAt>0?x.Number:0)),
            start.Wear,start.Weapon,start.Item,start.Spare,site.Locker.X,site.Locker.Y,
            site.Armory.X,site.Armory.Y,site.Tool.X,site.Tool.Y,arrive,call,take,t2));
    }
    public static int Main(string[] args) {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        int n=int.Parse(args[0]);
        bool hall=args.Length>1 && args[1]=="podium";
        int succeeded=0, failed=0, eligible=0;
        var deck=Deck.ForTower(Roster.Parse(File.ReadAllText("Data/shifts.csv")),914077);
        var routes=new HashSet<string>();
        using(overview=new StreamWriter("runs.csv"))
        using(traces=new StreamWriter("traces.csv"))
        using(geometry=new StreamWriter("geometry.csv")) {
            overview.WriteLine("order,index,mode,route,layout,stations,actors,event,cart,first,third,finish,points,metres,active,wing,slow,hits,open,wear,gun,openedRooms,lockers,arms,tools,features,bosses,album,actions,firstWear,firstGun,firstTool,spare,xLocker,yLocker,xGun,yGun,xTool,yTool,arrival,call,take,second");
            geometry.WriteLine("map,kind,x1,y1,x2,y2");
            traces.WriteLine("order,mode,path,second");
            for(int i=0;i<16000&&routes.Count<n;i++) {
                var s=deck.Draw(1);
                var key=string.Join(".",s.Tower.Floors.Select(x=>x.Number));
                if(!routes.Add(key))continue;
                int id=routes.Count;
                var opening=OfficeSimulation.Open(s,51070+i).Effects.Showdown.Floor(0);
                var modes=new List<string>{"direct","locker"};
                if(opening.Item==Supply.Remote) {++eligible;modes.Add("remote");}
                if(opening.Spare==Supply.Remote) {++eligible;modes.Add("bonus");}
                if(hall) {
                    if(s.Tower.Floors[1].Number!=16)continue;
                    modes=new List<string>{"podium"};
                }
                foreach(string tag in modes) {
                    try {
                        Test(s,i,id,tag);
                        ++succeeded;
                    } catch(Exception e) {
                        ++failed;
                        if(failed<9)Console.WriteLine("FAIL {0} {1} {2} {3}",id,key,tag,e.Message);
                    }
                }
                if(id%30==0) {overview.Flush();Console.WriteLine("Processed {0} pairs, {1} failed",id,failed);}
            }
        }
        Console.WriteLine("{0} route orders, {1} valid, {2} failed",routes.Count,succeeded,failed);
        return (failed==0 && (hall?succeeded==60:succeeded==n*2+eligible))?0:1;
    }
}
