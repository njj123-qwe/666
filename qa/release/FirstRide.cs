using OffDuty.Rules;
using OffDuty.Play;
using System;

using System.Linq;

using System.Collections.Generic;

// One uncut solo action route. Use only WASD, whole mouse counts, mouse 1,
// E and Space. Coordinates help walk to destinations, never set any bodies.
internal sealed class FirstRide {
    const double StepPx=.0025;
    const double West=-Math.PI*.5,East=Math.PI*.5;
    readonly OfficeSimulation sim;
    readonly Shift shift;
    readonly IntentBuffer keys=new IntentBuffer();
    readonly List<PlayerIntent> tape=new List<PlayerIntent>();
    readonly List<string> info=new List<string>();
    public string Markers {get{return string.Join(" ",info);}}
    PlayerBody Viewer {get{return sim.Player(0);}}
    Snapshot Now {get{return sim.Current;}}
    string held {get{string id;return Now.Holders.TryGetValue(0,out id)?id:null;}}
    bool down,brake,muted;
    double maxYaw,maxPitch;
    static double Angle(double n){return Math.Atan2(Math.Sin(n),Math.Cos(n));}
    static double Ease(double x){return x*x*(3-2*x);}
    static double Mouse(double v){return Math.Round(v/StepPx)*StepPx;}
    static string XY(PlanPoint p){return p.X.ToString("F2")+","+p.Y.ToString("F2");}
    public FirstRide(Shift s,long round){sim=OfficeSimulation.Open(s,round);shift=s;}
    void Mark(string moment){info.Add(moment+"@"+Now.Tick);}
    void Require(bool good,string reason){
        if(!good)throw new InvalidOperationException(shift.Key+shift.Gear+" t="+Now.Tick+" player "+XY(Viewer.Position)+" yaw="+(Viewer.Yaw*180/Math.PI).ToString("F1")+" hand="+(held??"-")+" focus="+(Viewer.Focus.Target??"-")+" trolley "+XY(sim.Cart.Position)+" yaw="+sim.Cart.Yaw.ToString("F3")+" "+reason+" "+Markers);
    }
    void Step(int w=0,int d=0,double dx=0,double dy=0,bool use=false){
        var incident=Now.Incident;
        if(!muted&&incident.Hazard=="M"&&incident.Phase==IncidentPhase.Warning&&incident.Elapsed>=51){
            use=muted=true;Mark("silence");
        }
        var p=Viewer;
        keys.Forward=w;
        keys.Strafe=d;
        keys.Look(Mouse(dx),Mouse(dy));
        keys.SetGrab(down);
        keys.SetBrake(brake);
        keys.SetUse(use);
        var cmd=keys.Read(Now.RoundId,0,Now.Tick+1);
        Require(cmd.ValidAxes&&cmd.Target==null,"invalid input");
        tape.Add(cmd);
        sim.Tick(new[]{cmd});
        maxYaw=Math.Max(maxYaw,Math.Abs(Angle(Viewer.Yaw-p.Yaw)));
        maxPitch=Math.Max(maxPitch,Math.Abs(Viewer.Pitch-p.Pitch));
        if(sim.Cart.Nudge!=0)Mark("nudge");
        if(Now.Incident.StartTick==Now.Tick)Mark("alert");
        if(Now.Stamped.Count>0)Mark("sent"+Now.Delivered.Count);
        Require(tape.Count==Now.Tick,"boundary");
    }
    void Wait(int n){for(int i=0;i<n;++i)Step();}
    void Rotate(double yaw,double pitch,int n,PlanPoint? goal=null){
        var v=Viewer;
        double arc=Angle(yaw-v.Yaw);
        n=Math.Max(n,(int)Math.Ceiling(Math.Abs(arc)*1.5/.044));
        for(int i=1;i<=n;++i){
            double t=Ease((double)i/n);
            double dx=Angle(v.Yaw+arc*t-Viewer.Yaw),dy=v.Pitch+t*(pitch-v.Pitch)-Viewer.Pitch;
            if(goal!=null)WalkStep(goal.Value,dx,dy);else Step(dx:dx,dy:dy);
        }
    }
    void WalkStep(PlanPoint dest,double dx=0,double dy=0){
        var v=Viewer;
        var gap=dest-v.Position;
        if(gap.Length<(held==null?.07:.042)){Step(dx:dx,dy:dy);return;}
        int turn=(int)Math.Round(4*Angle(Math.Atan2(gap.X,-gap.Y)-v.Yaw-dx)/Math.PI);
        Step((int)Math.Round(Math.Cos(turn*Math.PI*.25)),(int)Math.Round(Math.Sin(turn*Math.PI*.25)),dx,dy);
    }
    void Walk(double x,double y){
        var dest=new PlanPoint(x,y);
        for(int k=0;k<330;k++){
            if(dest.DistanceTo(Viewer.Position)<.071)return;
            WalkStep(dest);
        }
        Require(false,"walk to "+XY(dest));
    }
    void StartCart(bool loadOnly=false){
        Wait(27);
        Rotate(West*.5,-.195,24);
        for(int i=0;i<14;i++)Step(1);
        Wait(13);
        Mark("grab");down=true;Step();Require(held=="A","lost A");
        Wait(17);
        Rotate(East,-.268,87);
        Walk(12.436,13.798);Wait(14);
        Require(Viewer.Focus.Seat>=0,"cannot board");
        down=false;Step();Mark("load");Require(Now.Seats.Contains("A"),"missed seat");
        Wait(22);
        if(loadOnly)return;
        Rotate(0,-.478,59,sim.Cart.Trail);
        Walk(sim.Cart.Trail.X,sim.Cart.Trail.Y);
        Wait(12);Mark("drive");down=true;Step();
        Require(held=="cart","cannot steer");
        Rotate(0,-.133,18);
        for(int i=0;i<10;i++)Step(0,-1);
        for(int i=0;i<110&&sim.Cart.Position.X>12.28;i++)Step(1);
        for(int i=0;i<10;i++)Step(1,1);
        Require(Math.Abs(sim.Cart.Yaw)<.02&&Math.Abs(sim.Cart.Position.X-12)<.2,"not centred");
        Mark("aisle");
    }
    void ChairLook(int throttle,bool stop){
        var point=sim.Effects.Chair(sim.Effects.Leader<0?0:sim.Effects.Leader).Position;
        var dir=point-Viewer.Position;
        double yaw=Math.Max(-1.28,Math.Min(1.28,Math.Atan2(dir.X+1.00,-dir.Y)));
        double pitch=Math.Atan2(-.49,Math.Max(dir.Length,1.4));
        Step(w:throttle,dx:Math.Max(-.038,Math.Min(.038,Angle(yaw-Viewer.Yaw))),dy:Math.Max(-.012,Math.Min(.012,pitch-Viewer.Pitch)),use:stop);
    }
    void StopAt(double y){
        double stop=shift.Gear=="K"?1.125:1.50;
        bool watch=y>5&&shift.Hazard=="T";
        for(int i=0;i<180&&sim.Cart.Position.Y>y+stop;i++)if(watch)ChairLook(1,false);else Step(1);
        brake=true;
        for(int i=0;i<55&&sim.Cart.Speed>.0001;i++)if(watch)ChairLook(0,false);else Step();
        Require(Math.Abs(sim.Cart.Position.Y-y)<.15,"brake at "+y);
    }
    void First(){
        StartCart();
        if(shift.Hazard=="T"){
            StopAt(8.08);Mark("hold-"+Now.Incident.Elapsed);
            for(int i=0;i<250&&Now.Incident.Phase!=IncidentPhase.Cancelled;++i){
                bool can=Viewer.Focus.UseTarget!=null&&Now.Incident.Elapsed>=309;
                ChairLook(0,can);
            }
            Require(Now.Incident.Phase==IncidentPhase.Cancelled,"missed chair");
            Mark("train-stop");
            Rotate(0,-.138,38);
            for(int i=0;i<10&&Math.Abs(sim.Cart.Yaw)>.024;i++)Step(0,-Math.Sign(sim.Cart.Yaw));
            Rotate(0,-.135,10);
        }else if(shift.Hazard=="W"){
            StopAt(8.08);
            Rotate(1.18,-.347,46);Wait(24);Rotate(0,-.135,46);
        }
        brake=false;
        StopAt(1.915);
        for(int i=0;i<75&&Now.Delivered.Count==0;++i)Step();
        Require(Now.Delivered.SequenceEqual(new[]{"A"}),"no first stamp");
        Wait(18);brake=false;down=false;Step();
        Wait(14);
    }
    void LastTwo(){
        Walk(12,4.14);
        foreach(int slot in new[]{1,3}){
            double dir=slot==1?West:East;
            var target=sim.Passenger(slot);
            var spot=new PlanPoint(slot==1?5.585:19.1,4.035);
            Rotate(dir,-.145,65);
            Walk(spot.X,spot.Y);
            Rotate(dir,-.24,17);Wait(12);
            down=true;Step();Require(held==target.Id,"aim "+target.Id);
            Mark("took"+target.Id);
            Wait(14);
            Walk(12,4.07);
            Rotate(0,-.157,62);
            Walk(12,3.575);
            for(int i=0;i<100&&!Now.Delivered.Contains(target.Id);i++)Step();
            Require(Now.Delivered.Contains(target.Id),"no delivery of "+target.Id);
            Wait(18);down=false;Step();
            if(slot==1)Walk(12,4.095);
        }
        Wait(19);
        Require(Viewer.Focus.AtPanel&&Now.Passed&&!Now.Delivered.Contains(shift.Ids[2]),"clock out free pick");
        Mark("panel");
        for(int t=0;t<80&&!Now.Finished;t++)Step(use:true);
        Require(Now.Finished&&Now.Points==300&&Now.Reason==RoundEnd.ClockOut,"did not end");
    }
    public PlayerIntent[] Route(){
        First();
        LastTwo();
        info.Add("turn_peak="+(maxYaw*50*180/Math.PI).ToString("F1")+" pitch_peak="+(maxPitch*50*180/Math.PI).ToString("F1")+" deg/s");
        Require(maxYaw<.058&&maxPitch<.04,"abrupt camera");
        return tape.ToArray();
    }
}
