using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private void GroundChevron(PlanPoint p,double yaw,double width,double y,int color,double alpha)
        {
            var f=PlanPoint.Forward(yaw);
            var side=PlanPoint.Right(yaw);
            for(int s=-1;s<=1;s+=2)
            {
                var left=p+side*(width*s);
                g.Quad(V3.At(p+f*(.36*width),y),V3.At(left-f*(.13*width),y),
                    V3.At(left-f*(.43*width),y),V3.At(p+f*(.06*width),y),color,alpha);
            }
        }

        private void RingAt(PlanPoint p,double radius,double band,double h,int color,double alpha,
            int parts=36,int skip=0,double spin=0)
        {
            var center=V3.At(p,h);
            var last=new V3(Math.Cos(spin),0,Math.Sin(spin));
            for(int i=1;i<=parts;++i)
            {
                double angle=i*2*Math.PI/parts+spin;
                var next=new V3(Math.Cos(angle),0,Math.Sin(angle));
                if(skip==0 || i%skip!=0)
                    g.Quad(center+last*radius,center+next*radius,center+next*(radius-band),
                        center+last*(radius-band),color,alpha);
                last=next;
            }
        }

        private void WorldTag(PlanPoint p,string text,double y,int accent,double width,double height)
        {
            g.Push();
            g.Move(V3.At(p,y));
            g.RotateY(-g.Camera.Yaw);
            g.Quad(new V3(-width*.5,height*.5,0),new V3(width*.5,height*.5,0),
                new V3(width*.5,-height*.5,0),new V3(-width*.5,-height*.5,0),0x112539,.94);
            g.Quad(new V3(-width*.5,height*.5,.003),new V3(width*.5,height*.5,.003),
                new V3(width*.5,height*.41,.003),new V3(-width*.5,height*.41,.003),accent);
            g.Triangle(new V3(-height*.19,-height*.5,0),new V3(height*.19,-height*.5,0),
                new V3(0,-height*.731,0),accent);
            Plaque(text,0,-height*.025,.011,height*.82,accent,0,width-.109);
            g.Pop();
        }

        private double Range(PlanPoint p)
        {
            double x=g.Camera.Eye.X-p.X, z=g.Camera.Eye.Z-p.Y;
            return Math.Sqrt(x*x+z*z);
        }

        private void SupplySign(PlanPoint p,int id,int color,int tick,bool reduce)
        {
            double range=Range(p);
            if(range>25) return;
            RingAt(p,.591,.565,.025,0x184053,.78,18);
            RingAt(p,.61,.082,.027,color,.99,24);
            RingAt(p,.775,.043,.027,color,.95,24,3,reduce?0:tick*.032);
            g.Shadow(p.X,.026,p.Y,1.12,1.12,color,.31);
            if(range<1.46) return;
            double size=Math.Min(1.05,Math.Max(.64,range*.16));
            if(range<9.6) WorldTag(p,StampBook.Title(id),1.551,color,1.43*size,.36*size);
            for(int i=0;i<5;++i)
            {
                double a=(i*4.74)+(reduce?0:tick*.032);
                double height=reduce?.37+i*.065:.1+((tick+i*23)%74)*.009;
                var d=new PlanPoint(p.X+Math.Cos(a)*.32,p.Y+Math.Sin(a)*.32);
                g.Shadow(d.X,height,d.Y,.072,.072,color,.7);
            }
        }

        private static string FeatureTitle(int number)
        {
            int dept=StampBook.Department(number);
            if(dept>=0) return StampBook.Title(11+dept);
            return number==1?"漂移充电桩":number==28?"跨层滑道":number==50?"停机坪强风":"部门机关";
        }

        private void ShowFeature(DepartmentState d,FloorMap map,int tick,bool reduce)
        {
            var p=map.Annex.Feature(tick);
            bool on=d.Ready(tick);
            int tint=d.Number==1?0x4aefff:d.Number==3?0xffb03f:d.Number==8?0xff9148:d.Number==12?0x9ea0ff:
                d.Number==16?0xff514a:d.Number==23?0xff74ab:d.Number==28?0x58f7ff:d.Number==50?0xffc448:0x42f1b1;
            int color=on||d.Wind(tick)?tint:0x6a8491;
            double spin=reduce?0:tick*.026;
            double radius=d.Number==23?1.88:d.Number==28?1.45:d.Number==8?1.38:1.215;
            if(d.Number==1) DrawDriftCharger(map,d,tick,reduce);
            if(d.Number==28)
            {
                DrawChuteProp(map,d,tick,reduce);
                if(Range(p)>1.85 && Range(p)<13)
                    WorldTag(p,!on?"滑道冷却中":"跨层滑道 · 滑椅直降",1.65,on?0x89f9ff:0xb8c3c0,2.24,.40);
                return;
            }
            if(d.Number==3)
            {
                var last=new PlanPoint(18.75,15.6);
                for(int i=1;i<=56;i++)
                {
                    double a=i*Math.PI/28;
                    var next=new PlanPoint(12+6.75*Math.Cos(a),15.6+.9*Math.Sin(a));
                    g.Quad(V3.At(last,.017),V3.At(next,.017),V3.At(next+new PlanPoint(0,.068),.017),
                        V3.At(last+new PlanPoint(0,.068),.017),0xffcf75,.89);
                    last=next;
                }
            }
            if(d.Number==8)
            {
                var to=new PlanPoint(12,6.18);
                RingAt(to,.825,.115,.049,color,.93,24,4,spin);
                GroundChevron(to,0,.49,.055,color,1);
                if(Range(to)>1.85 && Range(to)<6.5)
                    WorldTag(to,"签收口",.55,0xffdb94,1.064,.34);
            }
            if(d.Number==23 && on)
            {
                for(int i=0;i<16;++i)
                {
                    var v=p+PlanPoint.Forward(i*Math.PI/8)*radius;
                    var q=p+PlanPoint.Forward((i+1)*Math.PI/8)*radius;
                    g.Triangle(V3.At(p,2.966),V3.At(v,.05),V3.At(q,.05),color,.062);
                }
            }
            if(d.Wind(tick))
            {
                for(int i=0;i<7;i++)
                    GroundChevron(new PlanPoint(12,18.55-i*1.95-(reduce?0:tick%22*.074)),0,.94,.062,color,.81);
            }
            RingAt(p,radius,radius*.997,.042,0x102e45,.69,36);
            RingAt(p,radius,.089,.047,color,1);
            RingAt(p,radius-.143,.042,.049,color,.82,32,4,spin);
            if(d.Number==12)
            {
                RingAt(p,.627,.619,.055,0xffde80,1);
                RingAt(p+new PlanPoint(.221,-.152),.519,.518,.058,0x312c5a,1);
            }
            else if(d.Number==16)
            {
                GroundRect(p.X-.55,p.Y-.356,1.1,.71,0xff5660,1,.053);
                for(int j=0;j<3;j++) GroundRect(p.X-.38,p.Y-.18+.166*j,.73,.079,0xffecb6,1,.057);
            }
            else if(d.Number==23)
            {
                for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                {
                    GroundRect(p.X+i*.82-.219,p.Y+j*.627,.425,.085,color,1,.055);
                    GroundRect(p.X+i*1.004-.036,p.Y+j*.504-.149,.073,.384,color,1,.057);
                }
            }
            else GroundChevron(p,0,.625,.057,color,.94);
            if(Range(p)>1.85 && Range(p)<11)
                WorldTag(p,!on&&!d.Wind(tick)?"冷却中":FeatureTitle(d.Number),
                    d.Number==3?1.19:.528,on||d.Wind(tick)?0xffefb5:0xb8c3c0,1.62,.407);
        }

        // A fired seal leaves a brief receipt at the original aim point,
        // never at a dodging player's new position. No active hazard here.
        private void OvertimePrint(Manager boss,int tick,bool reduced)
        {
            int age=tick-boss.Impact;
            if(boss.Impact==0 || age<0 || age>=43 ||
                boss.Impact-boss.WindUp!=Manager.Duration(Strike.Seal)) return;
            var p=boss.Aim;
            double fade=Math.Min(1,(43-age)/17.0);
            RingAt(p,1.56,1.556,.082,0xf9dfb1,.76*fade);
            RingAt(p,1.55,.102,.087,0xb02b2d,.98*fade);
            RingAt(p,1.34,.04,.088,0xca3036,.97*fade);
            if(!reduced && age<14) RingAt(p,1.46+age*.068,.10,.079,0xffd074,1-age/14.0,40,5);
            g.Push();
            g.Move(V3.At(p,.097));
            g.RotateY(.19);
            var ink=g.Label("加班",96,true);
            g.Image(ink,new V3(-1.04,0,-.619),new V3(1.04,0,-.619),
                new V3(1.04,0,.619),new V3(-1.04,0,.619),0xb81e26,fade);
            for(int s=-1;s<=1;s+=2)
            {
                double z=s*.875;
                GroundRect(-.68,z-.034,1.36,.068,0xbf2931,.93*fade,0);
                GroundRect(-.096,z+s*.181-.067,.192,.134,0xbf2931,.93*fade,0);
            }
            g.Pop();
        }

        private void Threat(FloorMap map,Manager foe,bool boss,int tick,bool reduced,int signedAt=0)
        {
            if(boss && signedAt!=foe.Impact) OvertimePrint(foe,tick,reduced);
            if(!foe.Alive) return;
            var p=foe.Position;
            int tint=boss?0xff502e:0xf052ab;
            bool asleep=foe.Stunned>tick;
            if(asleep) tint=0x94cfff;
            RingAt(p,boss?.829:.571,.066,.059,tint,.86,32,4,reduced?0:tick*.019);
            if(asleep && Range(p)>1.75)
                WorldTag(p,"Z z z",boss?2.54:1.94,tint,.72,.338);
            if(foe.Attack==Strike.Waiting) return;
            double time=Math.Min(1,(tick-foe.WindUp)/(double)Manager.Duration(foe.Attack));
            double pulse=reduced?.83:.79+.2*Math.Cos(tick*.346);
            if(foe.Attack==Strike.Seal)
            {
                RingAt(foe.Aim,2.45,2.449,.067,0xfe251c,.22);
                RingAt(foe.Aim,2.45,.128,.071,0xff3738,1);
                RingAt(foe.Aim,2.45-.18,.06,.073,0xffda73,pulse,48,4);
                RingAt(foe.Aim,Math.Max(.14,2.45*(1-time)),.12,.074,0xffeba8,.94);
                for(int s=-1;s<=1;s+=2)
                {
                    GroundRect(foe.Aim.X+s*.654-.08,foe.Aim.Y-.66,.16,1.32,0xffdec1,.91,.08);
                    GroundRect(foe.Aim.X-.66,foe.Aim.Y+s*.654-.08,1.32,.16,0xffdec1,.91,.08);
                }
                return;
            }
            if(!boss)
            {
                Halo(p.X,1.486,p.Y,.62,.49,0xff3333,pulse*.59);
                WorldTag(p,"正在拍照",2.029,0xff81ab,1.42,.327);
            }
            int multi=boss && foe.Health*2<=foe.Maximum?1:0;
            for(int i=-multi;i<=multi;i++)
            {
                double yaw=foe.Yaw+.27*i;
                var dir=PlanPoint.Forward(yaw);
                var side=PlanPoint.Right(yaw);
                double len=boss?16:13;
                // Clip the center line against actual furniture, never an
                // undiscovered floor or a different copy of the layout.
                if(!map.Visible(p,p+dir*len))
                {
                    double lo=0,hi=len;
                    for(int j=0;j<10;j++)
                    {
                        double m=(lo+hi)*.5;
                        if(map.Visible(p,p+dir*m)) lo=m; else hi=m;
                    }
                    len=lo;
                }
                var end=p+dir*len;
                double start=boss?.77:.84, far=boss?.77:.84+.096*len;
                g.Quad(V3.At(p-side*start,.07),V3.At(p+side*start,.07),V3.At(end+side*far,.07),
                    V3.At(end-side*far,.07),tint,.21);
                for(int s=-1;s<=1;s+=2)
                    g.Quad(V3.At(p+side*(s*start),.073),V3.At(p+side*(s*(start-.08)),.073),
                        V3.At(end+side*(s*(far-.08)),.073),V3.At(end+side*(s*far),.073),0xff3729,.98);
                for(double u=.95+(reduced?0:tick%17*.09);u<len;u+=1.75)
                    GroundChevron(p+dir*u,yaw,.49,.073,0xffdf8f,pulse);
            }
        }

        private void Burst(PlanPoint p,int start,int tick,int color,bool reduced)
        {
            if(start==0 || tick-start>=19) return;
            double f=(tick-start)/19.0;
            RingAt(p,.156+.572*f,.052,.09,color,1-f,20);
            if(reduced) return;
            for(int i=0;i<8;i++)
            {
                var q=p+PlanPoint.Forward(i*.7854)*(.071+.64*f);
                double h=1.27+(.3+(i%3)*.14)*Math.Sin(f*Math.PI)-f*.77;
                g.Push();g.Move(V3.At(q,h));g.RotateY(-g.Camera.Yaw);g.RotateZ(i*.62+f*3.13);
                g.Quad(new V3(-.052,-.026,0),new V3(.055,-.026,0),new V3(.055,.027,0),
                    new V3(-.052,.027,0),i%2==0?color:0xfff1bc,1-f);
                g.Pop();
            }
        }
    }
}
