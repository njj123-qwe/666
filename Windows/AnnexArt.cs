using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private Canvas3D.DrawList filingDoor;
        private static void FilingWall(OfficeMesh m,double w,double d,double h,int color)
        {
            m.Box(0,h*.5,0,w,h,d-.05,0x243b51);
            int columns=(int)Math.Max(2,Math.Round(w/.96));
            double bay=w/columns, z=d*.5;
            for(int i=0;i<columns;++i)
            {
                double x=(i+.5-columns*.5)*bay;
                int tint=i%2==0?0x456372:0x536e76;
                m.Box(x,h*.48,z-.031,bay-.025,h-.25,.054,tint);
                m.Panel(x,h-.41,z+.004,bay-.094,.319,color);
                m.Panel(x,h-.41,z+.006,bay*.32,.113,0xf2e5b7);
                for(int n=0;n<6;++n)
                {
                    double y=.306+.373*n;
                    m.Panel(x,y,z+.004,bay-.074,.348,OfficeMesh.Mix(tint,0xffebcb,.32),tint);
                    m.Panel(x,y+.039,z+.005,.301,.127,0x223345);
                    m.Panel(x,y+.046,z+.007,.258,.079,0xf4deaf);
                    m.Box(x,y-.064,z+.018,.283,.029,.045,0x1e3741);
                    m.Panel(x,y-.06,z+.042,.254,.012,0xf7ba6a);
                    if((i*3+n)%5==0) m.Panel(x+bay*.35,y,z+.006,.042,.267,0xffc64a);
                }
            }
            m.Box(0,.082,0,w-.017,.161,d,0x283544);
            m.Box(0,h-.091,0,w-.01,.175,d+.008,0x384554);
            m.Panel(0,h-.082,z+.009,w-.09,.038,0xffd17a);
            m.Panel(0,.234,-z-.01,w-.1,.104,color);
        }

        private static void StackFreight(OfficeMesh m,double w,double depth,double h,int c)
        {
            int across=Math.Max(1,(int)Math.Round(w/.96));
            int layers=h>1.3?3:2;
            m.Box(0,.066,0,w,.128,depth,0x4c3a45);
            for(int i=0;i<across;i++)
            for(int k=0;k<layers;k++)
            {
                double d=depth-.062, bh=(h-.137)/layers, bw=w/across-.034;
                int col=(i+k)%3==0?c:(k==1?0xc27d45:0xe9a266);
                var t=m.Place((i+.5-across*.5)*w/across,.127+(k+.5)*bh,0);
                t.SoftBox(0,0,0,bw,bh-.016,d,col,.025);
                t.Tile(0,bh*.5-.006,0,.138,d-.062,0xffd168);
                for (int j=-1;j<=1;j+=2)
                {
                    var q=t.Place(0,0,d*.5*j,j==1?0:Math.PI);
                    q.Panel(0,0,.002,.138,bh-.045,0xffbb4f);
                    q.Panel(.23*bw,.017,.005,bw*.323,bh*.435,0xfff0cc);
                    for(int n=0;n<6;n++) q.Panel((.133+n*.034)*bw,.018,.009,.013,.081,Ink);
                    q.Panel(-.263*bw,-.03,.004,.064,.175,Ink);
                    q.Tri(new V3(-.263*bw-.086,.034,.007),new V3(-.263*bw+.086,.034,.007),
                        new V3(-.263*bw,.138,.007),Ink);
                }
            }
        }

        private static void AnnexTrim(OfficeMesh m,FloorMap map,int color)
        {
            var a=map.Annex;
            var p=a.HiddenDoor;
            var door=m.Place(p.X,0,p.Y,Math.PI);
            door.Box(0,2.966,0,3.98,.406,.64,0x1e3746);
            door.Box(0,2.811,0,3.897,.039,.693,0xffb948);
            door.Panel(0,2.97,.322,3.64,.261,0x385169);
            for(int s=-1;s<2;s+=2)
            {
                door.Box(1.957*s,1.42,.275,.08,2.84,.12,0x25384a);
                door.Panel(1.957*s,1.5,.341,.029,2.31,0xffb733);
                door.Tile(1.88*s,.006,2.18,.076,4.24,0xffbf4c);
                for(int i=0;i<7;i++)
                    door.Place(1.78*s,.009,.646+i*.535,s*.49).Tile(0,0,0,.36,.19,0x173846);
            }
            // Warm return lane and cool archival-room carpet lead through both spaces.
            m.Tile(p.X,.006,32.1,10.48,6.99,0x304355);
            m.Tile(p.X,.007,32.05,9.98,6.63,0x176563);
            m.Tile(p.X,.009,32.05,9.77,6.45,0x2d4556);
            for(int s=-1;s<=1;s+=2)
            {
                m.Tile(p.X+2.06*s,.011,31.9,.044,6.7,0x3a9e8c);
                var sign=door.Place(s*3.48,2.32,-6.85);
                // Iconic red-and-gold Fortune-500 corporate culture wall slogan plaques
                sign.Box(0,0,0,2.06,.82,.072,0x252c36);
                sign.Panel(0,0,.04,1.94,.72,0x1a141c,0x2b1720);
                sign.Panel(0,.315,.043,1.92,.062,0xd92626);
                sign.Panel(0,-.315,.043,1.92,.032,0xf5a623);
            }
            var back=door.Place(0,2.341,-6.96);
            back.Box(0,0,0,4.299,.656,.137,Ink);
            back.Panel(0,0,.07,4.064,.51,0x106561,0x1d3f52);
            back.Panel(0,-.294,.075,4.103,.026,0x6bffcf);
            for(int i=-3;i<=3;i++)
            {
                var bolt=m.Place(12+i*2.7,.013,32.9,Math.PI*.5*(p.X<12?-1:1));
                for(int side=-1;side<=1;side+=2)
                    bolt.Place(side*.133,0,0,-side*.49).Tile(0,0,0,.103,.461,0xe89c41);
            }
            for(int s=-1;s<=1;s+=2)
            {
                double x=12+s*21.22;
                m.Tile(x,.006,15.92,.094,25.9,0x207c86);
                m.Tile(x+s*.12,.008,15.92,.057,25.9,0xffc668);
                for(int k=0;k<6;k++)
                    for(int d=-1;d<=1;d+=2)
                        m.Place(x+d*.133,.011,5+k*3.8,-d*.56).Tile(0,0,0,.096,.426,0xffdba8);
            }
            VendingMachine(m);
            if(map.Number==50) ExecutiveVault(m,a.Locker);
        }

        private static string ArchiveRoomTitle(int number)
        {
            return Loc.ArchiveRoom(number);
        }

        private void DrawAnnex(FloorMap map,OfficeEffects fx,int floor,int viewer,bool reduced)
        {
            var scene=fx.Showdown;
            var a=map.Annex;
            var d=scene.Floor(floor);
            int tick=fx.Tick, bit=1<<Math.Max(0,viewer);
            if(scene.SliceMode)
            {
                DrawSliceEffects(map,scene,d,tick,reduced);
                DrawShotEffects(scene,floor,tick,reduced);
                return;
            }
            var p=a.HiddenDoor;
            if(filingDoor==null) filingDoor=Bake(m=>FilingWall(m,1.941,.334,2.786,0x377c79));
            double progress=d.Found?(reduced?1:Math.Min(1,(tick-d.DoorTick+1)*.09)):0;
            if(progress<1)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    g.Push();g.Move(p.X+(.971+1.995*progress*progress*(3-2*progress))*s,0,p.Y+.018*progress);
                    g.RotateY(Math.PI);filingDoor.Draw();g.Pop();
                }
            }
            Plaque(d.Found?Loc.T("UNLOCKED  /  STAFF ONLY","已解锁   /   员工专用"):Loc.T("RESTRICTED  ·  STAFF ONLY","内部资料   ·   闲人免进"),
                p.X,2.969,27.92,.23,0xffde90,Math.PI,3.42);
            Plaque(ArchiveRoomTitle(d.Number),p.X,2.35,35.13,.46,0xffea9f,Math.PI,3.84);
            DrawVendingFloor(map,tick,reduced);
            if(!d.Found)
            {
                for(int i=1;i<=3;i++)
                {
                    int c=reduced||tick/12%3==i-1?0xffdc75:0xcb742d;
                    GroundChevron(p+new PlanPoint(0,-2.162-i*.494),Math.PI,.56,.035,c,.88);
                }
            }
            if((d.WeaponMask&bit)==0) SupplySign(a.Armory,(int)d.Weapon,0x57eaff,tick,reduced);
            if((d.ItemMask&bit)==0) SupplySign(a.Tool,6+(int)d.Item,0xffcc48,tick,reduced);
            var kit=scene.Kit(Math.Max(0,viewer));
            if(d.Prize(tick) && !kit.Has(StampBook.Boss))
                SupplySign(d.Boss.Position,StampBook.Boss,0xffd238,tick,reduced);
            if(d.Found)
            {
                int dept=StampBook.Department(d.Number);
                if(dept>=0)
                {
                    int file=17+dept;
                    if(!kit.Has(file)) SupplySign(a.File,file,0xffbd9e,tick,reduced);
                }
                if((d.LockerMask&bit)==0) SupplySign(a.Locker,3+(int)d.Wear,0x77ffd1,tick,reduced);
                if((d.SpareMask&bit)==0) SupplySign(a.Spare,6+(int)d.Spare,0xffcc48,tick,reduced);
            }
            RequestSlip(map,d,tick,reduced);
            ShowFeature(d,map,tick,reduced);
            Plot(d.Left,map,tick,reduced);
            Plot(d.Right,map,tick,reduced);
            if(d.Applause(tick)) RingAt(d.Boss.Position,1.06,.091,.063,0xff6fa4,.96,32,3,reduced?0:tick*.051);
            Burst(d.ClashHere,d.ClashAt,tick,0xff90bc,reduced);
            for(int i=0;i<scene.Count;++i)
            {
                var strip=scene.Strip(i);
                if(strip.Until<=tick || strip.Floor!=floor) continue;
                g.Push();g.Move(V3.At(strip.Center,.05));g.Face(strip.Yaw);
                GroundRect(-.83,-1.94,1.66,3.88,0x163746,.88,.008);
                for(int s=-1;s<=1;s+=2)
                    GroundRect(s*.76-.064,-1.94,.128,3.88,0xffc528,.94,.01);
                for(int j=0;j<5;j++)
                    GroundChevron(new PlanPoint(0,-1.56+.704*j+(reduced?0:tick%20*.023)),Math.PI,.55,.018,
                        0xffc642,.95);
                g.Pop();
            }
            Threat(map,d.Snitch,false,tick,reduced);
            Threat(map,d.Boss,true,tick,reduced,d.SignedAt);
            if(scene.DirectorFloor==floor && scene.Director.Maximum>0)
                Threat(map,scene.Director,true,tick,reduced,0,true);
            DrawShotEffects(scene,floor,tick,reduced);
            DrawChaosProps(scene,floor,tick,reduced);
            Burst(d.Effect,d.EffectAt,tick,0xffe684,reduced);
            Burst(d.Impact,d.ImpactAt,tick,0xff753d,reduced);
            if(viewer>=0 && viewer<scene.Count)
            {
                var heldItem=scene.Kit(viewer).Item;
                var eye=g.Camera.Eye;
                var from=new PlanPoint(eye.X,eye.Z);
                double yaw=g.Camera.Yaw;
                if(heldItem==Supply.Tape)
                {
                    bool ok=TapeStrip.Fits(map,from,yaw);
                    int ink=ok?0xffdb62:0xff775c;
                    for(int j=1;j<=4;j++)
                    {
                        var dest=from+PlanPoint.Forward(yaw)*j;
                        if(!map.Visible(from,dest)) break;
                        GroundChevron(dest,yaw,.396,.061,ink,.74);
                    }
                }
                else if(heldItem==Supply.Microwave || heldItem==Supply.CoffeeSpill)
                {
                    // Live 3D parabolic throw-arc & landing impact ring so players aim tosses precisely!
                    bool micro=heldItem==Supply.Microwave;
                    double maxRange=micro?5.6:4.4;
                    var dir=PlanPoint.Forward(yaw);
                    double dist=maxRange;
                    if(!map.Visible(from,from+dir*maxRange))
                    {
                        double lo=.6, hi=maxRange;
                        for(int b=0;b<8;++b)
                        {
                            double mid=(lo+hi)*.5;
                            if(map.Visible(from,from+dir*mid)) lo=mid; else hi=mid;
                        }
                        dist=Math.Max(.6,lo-.35);
                    }
                    var land=from+dir*dist;
                    int arcCol=micro?0xff6a38:0xffcc48;
                    int ringCol=micro?0xff382c:0xd97706;
                    double blastR=micro?4.6:ShowdownTuning.CoffeeSpillRadius;
                    // Dotted 3D parabolic trajectory beads from left hand to landing zone
                    var side=PlanPoint.Right(yaw);
                    for(int s=1;s<=8;++s)
                    {
                        double u=s/9.0;
                        var pt=from+dir*(dist*u)-side*(.28*(1-u));
                        double h=1.08*(1-u)+Math.Sin(u*Math.PI)*1.18+.06;
                        double r=.045+(1-u)*.022;
                        g.Shadow(pt.X,h,pt.Y,r,r,arcCol,.68);
                    }
                    // Subtle dashed impact radius + crisp center landing target
                    double pulse=reduced?.55:.42+.22*Math.Sin(tick*.18);
                    RingAt(land,.42,.07,.055,arcCol,.88,20,2,reduced?0:tick*.06);
                    RingAt(land,blastR,.07,.045,ringCol,.32+.20*pulse,40,4,reduced?0:-tick*.025);
                }
            }
        }
    }
}
