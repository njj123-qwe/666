using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private void FloorInk(string text,double x,double z,double w,double h,int color,double y)
        {
            var label=g.Label(text,80,true);
            g.Image(label,new V3(x-w*.5,y,z-h*.5),new V3(x+w*.5,y,z-h*.5),
                new V3(x+w*.5,y,z+h*.5),new V3(x-w*.5,y,z+h*.5),color);
        }

        private void RequestSlip(FloorMap map,DepartmentState d,int tick,bool reduce)
        {
            var site=map.Annex;
            var p=site.Form;
            bool signed=d.Approved;
            int gold=signed?0x59fac2:0xffcb45,ink=0x143245;
            if(Range(p)<29)
            {
                double spin=reduce?0:tick*.013;
                RingAt(p,1.56,.094,.035,ink,.88,40);
                RingAt(p,AnnexPlan.SignRadius,.102,.038,gold,1,40,4,spin);
                g.Push();
                g.Move(V3.At(p,.04));
                g.RotateY(-2.219);
                GroundRect(-1.09,-1.23,2.18,2.51,0x552d2e,.28,.001);
                GroundRect(-1.066,-1.27,2.132,2.5,ink,1,.003);
                GroundRect(-.98,-1.187,1.96,2.33,0xf8cb80,1,.005);
                GroundRect(-.934,-1.132,1.868,2.198,0xfff1cc,1,.008);
                GroundRect(-.411,-1.287,.822,.247,0x53727a,1,.011);
                GroundRect(-.303,-1.21,.606,.102,gold,1,.013);
                FloorInk(Loc.T("PTO LEAVE FORM","全员请假单"),0,-.726,1.62,.36,ink,.015);
                GroundRect(-.807,-.458,1.614,.038,0x8c5142,1,.014);
                for(int i=0;i<3;i++)
                {
                    double z=-.303+i*.245;
                    GroundRect(-.75,z,.136,.132,0x995d40,1,.014);
                    GroundRect(-.72,z+.03,.076,.072,0xffeca7,1,.015);
                    GroundRect(-.49,z+.039,.595-i*.08,.042,0x92624a,1,.015);
                    if(signed) GroundRect(-.75,z,.136,.132,0x138866,1,.016);
                }
                var cross=new PlanPoint(.449,.499);
                RingAt(cross,.36,.038,.015,0xc25646,1,26,3);
                FloorInk(Loc.T("STAMP","盖章"),cross.X,cross.Y,.54,.22,0xc25646,.018);
                if(signed)
                {
                    g.RotateY(2.415);
                    RingAt(new PlanPoint(),.893,.064,.023,0xd72b34,1,36);
                    RingAt(new PlanPoint(),.779,.027,.023,0xd72b34,1,36);
                    GroundRect(-.822,-.341,1.644,.682,0xffefbf,.946,.024);
                    FloorInk(Loc.T("APPROVED","批准"),0,0,1.44,.52,0xc12226,.026);
                }
                g.Pop();
                if(Range(p)>(signed?3.5:5.2) && Range(p)<13 && (!signed || tick-d.SignedAt>85))
                    WorldTag(p,signed?Loc.T("PTO APPROVED","批准下班"):d.Boss.OutAt>0?Loc.T("FORGE WITH PAN","甩锅代签"):Loc.T("LEAVE FORM","站上请假单"),
                        .826,gold,signed?1.95:1.65,.36);
                if(signed && tick-d.SignedAt<48 && !reduce)
                {
                    double f=(tick-d.SignedAt)/48.0;
                    RingAt(p,.72+f*2.7,.157,.1,gold,1-f,36,3);
                    for(int i=0;i<24;i++)
                    {
                        double u=i*2.4;
                        var pos=p+PlanPoint.Forward(u)*(.3+(1.6+i%3*.45)*f);
                        g.Push();g.Move(V3.At(pos,.19+Math.Sin(f*Math.PI)*(1.2+i%4*.49)));
                        g.RotateY(u+9*f);g.RotateZ(u+f*7.9);
                        g.Quad(new V3(-.052,-.117,0),new V3(.052,-.117,0),new V3(.052,.117,0),
                            new V3(-.052,.117,0),i%3==0?0xffcc48:i%3==1?0x81ffda:0xff5353,1-f*.78);
                        g.Pop();
                    }
                }
            }

            var gate=site.SideDoor;
            double sign=gate.X>12?1:-1;
            if(Range(gate)<18)
            {
                if(!signed)
                {
                    g.Push();g.Move(V3.At(gate,1.62));g.RotateY(-sign*Math.PI*.5);
                    g.Quad(new V3(-1.48,.46,.318),new V3(1.48,.46,.318),
                        new V3(1.48,-.46,.318),new V3(-1.48,-.46,.318),0x143143);
                    Plaque(Loc.T("SHORTCUT / LOCKED","侧门 / 等待批假"),0,.168,.323,.30,0xffd972,0,2.75);
                    Plaque(Loc.T("LURE BOSS TO STAMP PTO","请老板在走廊盖章"),0,-.201,.323,.21,0xffebce,0,2.72);
                    g.Pop();
                }
                else
                {
                    for(int i=-1;i<=1;i+=2)
                        GroundRect(gate.X-.728,gate.Y+1.512*i-.069,1.456,.138,gold,.99,.058);
                    if(Range(gate)>4 && Range(gate)<8.6) WorldTag(gate,Loc.T("SHORTCUT OPEN","已批准 · 近路"),2.55,gold,2.2,.40);
                }
            }
            if(site.Rail!=null) StudioTrack(site.Rail,d,tick,reduce);
        }

        private void StudioTrack(CameraRail path,DepartmentState d,int tick,bool reduce)
        {
            bool open=d.Approved;
            var start=path.Start;
            int hue=open?0x57ffcf:0xffdc6a;
            if(Range(start)<25)
            {
                RingAt(start,1.64,1.632,.028,0x132d3b,.66,32);
                RingAt(start,1.65,.133,.037,hue,1,32,4,reduce?0:-tick*.019);
                if(Range(start)>2.4)
                    WorldTag(start,open?Loc.T("CAMERA RAIL [E]","摄影滑轨 E"):Loc.T("UNLOCK VIA PTO","批假解锁滑轨"),2.45,hue,2.35,.40);
            }
            if(!open) return;
            var points=path.Path;
            for(int i=1;i<points.Count;++i)
            {
                var a=points[i-1];var b=points[i];
                var v=b-a;
                var side=new PlanPoint(v.Y,-v.X)*(1.0/v.Length);
                for(int j=-1;j<=1;j+=2)
                {
                    var q=side*(j*.505);
                    var r=side*(j*.596);
                    g.Quad(V3.At(a+q,.026),V3.At(a+r,.026),V3.At(b+r,.026),V3.At(b+q,.026),0x123d4c,.89);
                    var k=side*(j*.552);
                    g.Quad(V3.At(a+q,.029),V3.At(a+k,.029),V3.At(b+k,.029),V3.At(b+q,.029),hue,.97);
                }
            }
            double offset=reduce?0:tick%32*.072;
            for(double m=offset;m<path.Length-.51;m+=2.304)
            {
                var p=path.At(m);
                if(Range(p)>24) continue;
                var dir=path.At(m+.22)-p;
                GroundChevron(p,Math.Atan2(dir.X,-dir.Y),.363,.035,0x155955,.96);
                GroundChevron(p,Math.Atan2(dir.X,-dir.Y),.291,.037,0x7affdb,1);
            }
        }

        private static string StageName(Role role)
        {
            switch(role)
            {
                case Role.Monitor:return Loc.T("SPY CAM!","拍照举报");
                case Role.Meeting:return Loc.T("MEETING!","全体开会");
                case Role.Overtime:return Loc.T("CHARGING!","冲刺");
                case Role.Blame:return Loc.T("REFLECT!","准备甩锅");
                case Role.Flatter:return Loc.T("SHIELDING!","鼓掌护驾");
                default:return Loc.T("STEALING!","抢功");
            }
        }

        private void Plot(Deputy a,FloorMap map,int tick,bool reduce)
        {
            var b=a.Body;
            if(!b.Alive) return;
            var p=b.Position;
            int color=RivalCostume.Accent[(int)a.Role];
            double range=Range(p);
            bool sign=b.Attack==Strike.Trick;
            bool action=a.Working(tick);
            bool stun=b.Stunned>tick;
            bool camera=a.Role==Role.Monitor;
            if(range<14.5 && range>1.47)
            {
                string name=stun?"Z z z":sign || action && !camera?StageName(a.Role):Loc.RoleName(a.Role);
                double size=Math.Min(1.22,Math.Max(.74,range*.145));
                WorldTag(p,name,a.Role==Role.Meeting?2.50:2.20,stun?0xa9d2fa:sign?0xffafa3:color,1.45*size,.33*size);
            }
            if(range<24) RingAt(p,.55,.051,.056,stun?0x82b9ff:color,.9,28,4,reduce?0:tick*.024);
            if(stun) StunTapeCoils(p,.70,.35,tick,reduce);
            if(stun || !sign && !action) return;
            int red=0xff4a43;
            if(camera || a.Role==Role.Meeting)
            {
                double radius=camera?Deputy.CameraRadius:6.5;
                RingAt(b.Aim,radius,radius-.003,.053,red,.106,40);
                RingAt(b.Aim,radius,.105,.061,red,.94,40,4,reduce?0:tick*.013);
                RingAt(b.Aim,radius-.184,.046,.062,color,.95);
                if(camera)
                {
                    RingAt(b.Aim,.652,.085,.064,red,1);
                    if(action)
                    {
                        g.Push();g.Move(V3.At(b.Aim,0));g.RotateY(-g.Camera.Yaw);
                        for(int i=0;i<3;i++)
                        {
                            double t=i*Math.PI*2/3;
                            g.Rod(new V3(Math.Cos(t)*.43,.04,Math.Sin(t)*.43),new V3(0,.697,0),.032,0x243b53);
                        }
                        g.Box(0,.797,0,.462,.346,.283,0x1c4866);
                        g.Rod(new V3(0,.774,.14),new V3(0,.774,.211),.147,0x092239);
                        g.Rod(new V3(0,.774,.211),new V3(0,.774,.24),.108,0x5bddff);
                        g.Oval(.163,.899,.15,.035,.035,.025,0xff4432);
                        g.Pop();
                    }
                }
                else for(int i=0;i<10;i++)
                    GroundChevron(p+PlanPoint.Forward(i*.628)*(radius-.7),i*.628+Math.PI,.414,.068,color,1);
            }
            else if(a.Role==Role.Overtime)
            {
                var dir=PlanPoint.Forward(b.Yaw);
                var edge=PlanPoint.Right(b.Yaw)*1.01;
                double length=.5;
                while(length<10.6 && map.CanPass(p,p+dir*(length+.45),.32)) length+=.45;
                var end=p+dir*length;
                g.Quad(V3.At(p+edge,.062),V3.At(p-edge,.062),V3.At(end-edge,.062),V3.At(end+edge,.062),red,.31);
                for(double m=1.1;m<length;m+=1.38)
                    GroundChevron(p+dir*m,b.Yaw,.78,.063,0xffdd64,.91);
            }
            else RingAt(p,.84,.131,.062,color,1,28,3,reduce?0:tick*.057);
        }
    }
}
