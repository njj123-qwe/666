using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Play;

// Independent in-game pilot. One command per step, digital movement only,
// quantised mouse counts and no location, ownership or scoring shortcuts.
sealed class Leg {
    readonly OfficeSimulation sim;
    readonly int slot;
    readonly Func<int,WalkNet> grid;
    readonly string[] ids;
    bool pressed,muted;
    string pulling;
    readonly Queue<string> history=new Queue<string>();
    public Action<string> Note {get;set;}
    public int Lifts,Releases,Takes;
    public double Metres;
    public string Stage="";
    public Leg(OfficeSimulation s,int p,Func<int,WalkNet> getGrid,string[] list){
        sim=s;slot=p;grid=getGrid;ids=list;
    }
    public PlayerBody Me{get{return sim.Player(slot);}}
    Snapshot Now{get{return sim.Current;}}
    PlanPoint At{get{return Me.Position;}}
    public static double Wrap(double angle){return Math.Atan2(Math.Sin(angle),Math.Cos(angle));}
    public static double Bearing(PlanPoint v){return Math.Atan2(v.X,-v.Y);}
    public static string Pretty(PlanPoint p){return p.X.ToString("F2",CultureInfo.InvariantCulture)+":"+p.Y.ToString("F2",CultureInfo.InvariantCulture);}
    void Require(bool good,string why){
        if(!good)throw new Exception("p"+slot+" t="+Now.Tick+" floor="+Me.Floor+" xy="+Pretty(At)+" yaw="+Me.Yaw.ToString("F2")+" "+Stage+" "+why);
    }
    void Mark(string text){Stage=text;if(Note!=null)Note(text);}
    PlayerIntent Move(double yaw=0,double forward=0,double strafe=0,bool? grip=null,bool use=false,bool ride=false){
        bool before=pressed;
        if(grip.HasValue)pressed=grip.Value;
        var phone=Now.Incident;
        if(!muted&&phone.Hazard=="M"&&phone.Phase==IncidentPhase.Warning&&phone.Elapsed>=33&&Me.Focus.UseTarget==phone.Target){
            use=true;muted=true;
        }
        // Settings default to 0.0025 rad/count. Bound deliberate rotations
        // to 2.8 rad per second, including on the way round a corner.
        int dx=(int)Math.Max(-22,Math.Min(22,Math.Round(yaw/.0025)));
        return new PlayerIntent(Now.RoundId,slot,Now.Tick+1){
            Forward=forward,Strafe=strafe,YawDelta=dx*.0025,
            GrabPressed=!before&&pressed,GrabReleased=before&&!pressed,GrabHeld=pressed,
            UseHeld=use,LiftPressed=ride
        };
    }
    public IEnumerable<PlayerIntent> Face(double angle){
        for(int t=0;t<70;++t){
            double yaw=Wrap(angle-Me.Yaw);
            if(Math.Abs(yaw)<.0015)yield break;
            yield return Move(yaw);
        }
        Require(false,"cannot turn");
    }
    // Rotation is allowed between distinct corridors while moving the keys.
    // Approach the passenger along the last unobstructed segment.
    public IEnumerable<PlayerIntent> To(PlanPoint target,double stop,bool holdNorth=false){
        var graph=grid(Me.Floor);
        graph.To(target);
        var path=graph.From(At);
        // The middle of the cab has room for a trolley. Passengers leave
        // through a side berth in a team game, so first walk to the middle
        // using actual body width. Nothing changes the simulation pose.
        if(path==null&&pulling==null){
            var room=sim.Layout.For(Me.Floor);
            bool start=room.BlueLift.Contains(At),end=room.BlueLift.Contains(target);
            if(start||end){
                var middle=room.BlueArrival;
                Require((!start||room.CanPass(At,middle,.31))&&(!end||room.CanPass(middle,target,.31)),"bad berth");
                graph.To(end?middle:target);
                path=graph.From(start?middle:At);
                if(path!=null){
                    if(start)path.Insert(0,At);
                    if(end)path.Add(target);
                }
            }
        }
        Require(path!=null,"no route to "+Pretty(target));
        for(int i=1;i<path.Count;i++){
            bool last=i==path.Count-1;
            var point=path[i];
            int budget=105+(int)(point.DistanceTo(At)/.04);
            double epsilon=last?stop:.105;
            double face=holdNorth?0:Bearing(point-At);
            // Rotate before starting a sharp turn with someone in hand.
            // Backpedalling while spinning sweeps them behind furniture.
            if(pulling!=null&&Math.Abs(Wrap(face-Me.Yaw))>Math.PI*.42){
                foreach(var look in Face(face))yield return look;
            }
            while(point.DistanceTo(At)>epsilon){
                Require(--budget>0,"stuck routing "+Pretty(point)+" route "+WalkNet.Text(path));
                if(pulling!=null){
                    var body=sim.Passenger(Array.IndexOf(ids,pulling));
                    var floorMap=sim.Layout.For(Me.Floor);
                    bool clear=floorMap.Visible(At,body.Position);
                    double distance=At.DistanceTo(body.Position);
                    history.Enqueue(string.Join(" ",Now.Tick,Pretty(At),Me.Yaw.ToString("F3"),Pretty(body.Position),
                        distance.ToString("F3"),clear?"visible":"blocked"));
                    if(history.Count>16)history.Dequeue();
                    Require(Now.Holders.ContainsKey(slot)&&Now.Holders[slot]==pulling,"lost "+pulling+" to "+Pretty(point)+
                        " via "+WalkNet.Text(path)+"\n  "+string.Join("\n  ",history));
                }
                var heading=Wrap(face-Me.Yaw);
                var stepAngle=Math.Max(-22,Math.Min(22,Math.Round(heading/.0025)))*.0025;
                double direction=Wrap(Bearing(point-At)-Me.Yaw-stepAngle);
                int k=(int)Math.Round(4*direction/Math.PI);
                yield return Move(heading,Math.Round(Math.Cos(k*Math.PI/4)),Math.Round(Math.Sin(k*Math.PI/4)));
            }
        }
    }
    static readonly PlanPoint Gate=new PlanPoint(16.8,2.7),Panel=new PlanPoint(12,3.55);
    public IEnumerable<PlayerIntent> Travel(int floor){
        for(int count=0;Me.Floor!=floor;++count){
            Require(count<4,"missed stop");
            int from=Me.Floor;
            Mark("lift_"+from);
            foreach(var input in To(Gate,.14))yield return input;
            yield return Move(ride:true);
            int k=120;
            while((Me.Floor==from||Me.RideTicks>0)&&k-->0)yield return Move();
            Require(Me.Floor==(from+1)%4&&Me.RideTicks==0,"F failed, remaining "+Me.RideTicks);
            Lifts++;
            Mark("arrived_"+Me.Floor);
        }
    }
    public PlayerIntent Stay(){return Move();}
    public IEnumerable<PlayerIntent> Take(int index){
        string id=ids[index];var rider=sim.Passenger(index);
        Require(rider.Active&&rider.Floor==Me.Floor,"unavailable "+id);
        Mark("approach_"+id);
        foreach(var cmd in To(rider.Position,1.27))yield return cmd;
        foreach(var cmd in Face(Bearing(sim.Passenger(index).Position-At)))yield return cmd;
        if(Me.Focus.Target!=id){
            foreach(var cmd in To(sim.Passenger(index).Position,.65))yield return cmd;
            foreach(var cmd in Face(Bearing(sim.Passenger(index).Position-At)))yield return cmd;
        }
        Require(Me.Focus.Target==id,"bad aim got "+Me.Focus.Target+" looking for "+id+" at "+Pretty(sim.Passenger(index).Position));
        yield return Move(grip:true);
        Require(Now.Holders.ContainsKey(slot)&&Now.Holders[slot]==id,"cannot grasp "+id);
        Takes++;pulling=id;Mark("hold_"+id);
    }
    public IEnumerable<PlayerIntent> Deliver(int index){
        string id=ids[index];
        foreach(var cmd in Take(index))yield return cmd;
        foreach(var cmd in To(new PlanPoint(12,5.25),.11))yield return cmd;
        foreach(var cmd in Face(0))yield return cmd;
        foreach(var cmd in To(Panel,.09,true))yield return cmd;
        for(int i=0;i<125&&!Now.Delivered.Contains(id);i++)yield return Move();
        Require(Now.Delivered.Contains(id),"no stamp "+id+" at "+Pretty(sim.Passenger(index).Position));
        Releases++;pulling=null;Mark("stamp_"+id);
        yield return Move(grip:false);
    }
    public IEnumerable<PlayerIntent> Play(List<int> orders,bool clockOut){
        foreach(var id in orders){
            foreach(var cmd in Travel(sim.Passenger(id).Floor))yield return cmd;
            foreach(var cmd in Deliver(id))yield return cmd;
        }
        if(slot==0&&!Me.Focus.AtPanel){
            foreach(var cmd in To(Panel,.12,true))yield return cmd;
        }
        Mark("wait");
        while(!Now.Finished){
            bool ready=clockOut&&slot==0&&Now.Passed&&Me.Focus.AtPanel;
            yield return Move(use:ready);
        }
    }
    public void Observe(PlayerBody before){
        var p=Me;
        if(before.Floor==p.Floor&&before.RideTicks==0&&p.RideTicks==0){
            double segment=At.DistanceTo(before.Position);
            Metres+=segment;
            // 0.4 permits running shoes and a temporary haste buff at the same time.
            Require(segment<.141,"jump "+segment);
        }
    }
}
