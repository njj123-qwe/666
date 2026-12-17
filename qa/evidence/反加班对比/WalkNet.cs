using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OffDuty.Play;

// Independent coarse-grid visibility routing. Adjacent steps require a
// passable *segment*, including both diagonal directions. Endpoints connect
// through clear segments too. No teleportation to a cell centre.
sealed class WalkNet {
    readonly int w,h,n;
    readonly PlanPoint[] nodes;
    readonly int[] dir;
    readonly byte[] bits;
    readonly bool[] free;
    readonly double x0,step;
    readonly int[] link;
    readonly double[] dist;
    readonly Func<PlanPoint,PlanPoint,double,bool> can;
    readonly double radius;
    PlanPoint end;
    bool valid;
    public int OpenCells {get;private set;}
    public int Reachable {get;private set;}
    public double ClearArea {get{return Reachable*step*step;}}
    public WalkNet(Func<PlanPoint,PlanPoint,double,bool> sweep,double r,double minX=-12,double width=48,double depth=36,double resolution=.25){
        can=sweep;radius=r;step=resolution;x0=minX;
        w=(int)Math.Round(width/step)+1;h=(int)Math.Round(depth/step)+1;n=w*h;
        nodes=new PlanPoint[n];bits=new byte[n];free=new bool[n];
        dist=new double[n];link=new int[n];
        dir=new[]{1,w,w+1,w-1,-1,-w,-w-1,1-w};
        for(int i=0;i<n;++i){
            nodes[i]=new PlanPoint(x0+i%w*step,i/w*step);
            free[i]=can(nodes[i],nodes[i],r);if(free[i])OpenCells++;
        }
        for(int i=0;i<n;++i)if(free[i]){
            for(int d=0;d<4;++d){
                int j=i+dir[d];
                if(j>=n||!free[j]||Math.Abs(i%w-j%w)>1||!can(nodes[i],nodes[j],r))continue;
                bits[i]|=(byte)(1<<d);
                bits[j]|=(byte)(16<<d);
            }
        }
    }
    IEnumerable<int> Connect(PlanPoint p){
        int u=(int)Math.Round((p.X-x0)/step),v=(int)Math.Round(p.Y/step);
        int d=(int)Math.Ceiling(.84/step);
        for(int y=Math.Max(0,v-d);y<=Math.Min(h-1,v+d);y++)
        for(int x=Math.Max(0,u-d);x<=Math.Min(w-1,u+d);x++){
            int i=y*w+x;
            if(free[i]&&can(nodes[i],p,radius))yield return i;
        }
    }
    public void To(PlanPoint p){
        valid=true;end=p;
        var q=new Queue<int>();var inQueue=new bool[n];
        for(int i=0;i<n;++i){dist[i]=double.PositiveInfinity;link[i]=-1;}
        foreach(int i in Connect(p)){dist[i]=nodes[i].DistanceTo(p);q.Enqueue(i);inQueue[i]=true;}
        while(q.Count>0){
            int i=q.Dequeue();inQueue[i]=false;
            for(int d=0;d<8;d++)if((bits[i]&(1<<d))!=0){
                int j=i+dir[d];
                double value=dist[i]+((d&2)==0?step:step*1.414213562373095);
                if(value+1e-8>=dist[j])continue;
                dist[j]=value;link[j]=i;
                if(!inQueue[j]){q.Enqueue(j);inQueue[j]=true;}
            }
        }
        Reachable=dist.Count(a=>!double.IsInfinity(a));
    }
    public List<PlanPoint> From(PlanPoint p){
        if(!valid)throw new InvalidOperationException("Set target first");
        if(can(p,end,radius))return new List<PlanPoint>{p,end};
        double best=double.PositiveInfinity;int closest=-1;
        foreach(int i in Connect(p)){
            double score=dist[i]+nodes[i].DistanceTo(p);
            if(score<best){best=score;closest=i;}
        }
        if(closest<0)return null;
        var route=new List<PlanPoint>{p};
        for(int k=closest;k>=0;k=link[k])route.Add(nodes[k]);
        route.Add(end);
        var shortRoute=new List<PlanPoint>{p};
        for(int a=0;a<route.Count-1;){
            int b=route.Count-1;
            while(b>a&&!can(route[a],route[b],radius))--b;
            if(b==a)throw new InvalidOperationException("Asymmetric route");
            shortRoute.Add(route[b]);a=b;
        }
        return shortRoute;
    }
    public static double Length(List<PlanPoint> route){
        if(route==null)return double.PositiveInfinity;
        double metres=0;
        for(int i=1;i<route.Count;i++)metres+=route[i].DistanceTo(route[i-1]);
        return metres;
    }
    public static string Text(List<PlanPoint> path){
        return string.Join(" ",path.Select(p=>p.X.ToString("0.###",CultureInfo.InvariantCulture)+":"+p.Y.ToString("0.###",CultureInfo.InvariantCulture)));
    }
}
