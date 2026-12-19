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
            double w=width*.82, h=height*.80;
            g.Push();
            g.Move(V3.At(p,y));
            g.RotateY(-g.Camera.Yaw);
            g.Quad(new V3(-w*.5,h*.5,0),new V3(w*.5,h*.5,0),
                new V3(w*.5,-h*.5,0),new V3(-w*.5,-h*.5,0),0x0c1e2e,.82);
            g.Quad(new V3(-w*.5,h*.5,.003),new V3(w*.5,h*.5,.003),
                new V3(w*.5,h*.40,.003),new V3(-w*.5,h*.40,.003),accent);
            g.Triangle(new V3(-h*.16,-h*.5,0),new V3(h*.16,-h*.5,0),
                new V3(0,-h*.68,0),accent);
            Plaque(text,0,-h*.02,.011,h*.76,accent,0,w-.09);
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
            double size=Math.Min(.96,Math.Max(.62,range*.15));
            if(range<7.8) WorldTag(p,Loc.StampTitle(id),1.52,color,1.42*size,.35*size);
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
            return Loc.FeatureName(number);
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
            if(d.Number==2) DrawWarehouseMachines(d,tick,reduce);
            if(d.Number==28)
            {
                DrawChuteProp(map,d,tick,reduce);
                if(Range(p)>1.85 && Range(p)<11.5)
                    WorldTag(p,!on?Loc.T("CHUTE COOLDOWN","滑道冷却中"):Loc.T("EXPRESS CHUTE","跨层滑道 · 直降"),
                        1.60,on?0x89f9ff:0xb8c3c0,2.10,.38);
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
                    WorldTag(to,Loc.T("MAIL DROP","签收口"),.55,0xffdb94,1.12,.34);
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
            if(Range(p)>1.85 && Range(p)<9.5)
                WorldTag(p,!on&&!d.Wind(tick)?Loc.T("COOLDOWN","冷却中"):FeatureTitle(d.Number),
                    d.Number==3?1.19:.528,on||d.Wind(tick)?0xffefb5:0xb8c3c0,1.62,.38);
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
            if(age<26) PaperStorm(p,age,26,14,reduced);
            g.Push();
            g.Move(V3.At(p,.097));
            g.RotateY(.19);
            var ink=g.Label(Loc.T("OVERTIME","加班"),96,true);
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

        private void StunTapeCoils(PlanPoint p,double baseHeight,double radius,int tick,bool reduced)
        {
            double spin=reduced?0:tick*.09;
            for(int k=0;k<3;++k)
            {
                double h=baseHeight+k*.27;
                double r=radius+.025*Math.Sin(k*1.6+spin);
                RingAt(p,r,.075,h,0xffdf40,.96,22,0,spin+k*.7);
                RingAt(p,r+.012,.024,h+.012,0x203244,.88,22,3,-spin);
            }
            if(reduced) return;
            for(int i=0;i<4;++i)
            {
                double a=spin*1.4+i*Math.PI*.5;
                var q=p+PlanPoint.Forward(a)*(radius+.14);
                g.Shadow(q.X,baseHeight+.32+.12*Math.Sin(tick*.2+i),q.Y,.065,.065,i%2==0?0x66f7ff:0xffe454,.86);
            }
        }

        private void DrawShotEffects(ShowdownFrame scene,int floor,int tick,bool reduced)
        {
            for(int i=0;i<scene.ShotCount;++i)
            {
                var ball=scene.Shot(i);
                if(ball.Floor!=floor) continue;
                var dir=PlanPoint.Forward(ball.Yaw);
                var p=ball.Position+dir*(ball.Speed*RenderAlpha/50.0);
                var side=PlanPoint.Right(ball.Yaw);
                double y=ball.Laser?1.36:1.34;
                if(ball.Laser)
                {
                    var head=p+dir*.58;
                    var tail=p-dir*.95;
                    g.Quad(V3.At(tail-side*.095,y),V3.At(tail+side*.095,y),
                        V3.At(head+side*.075,y),V3.At(head-side*.075,y),0xff1f68,.88);
                    g.Quad(V3.At(tail-side*.04,y+.012),V3.At(tail+side*.04,y+.012),
                        V3.At(head+side*.03,y+.012),V3.At(head-side*.03,y+.012),0xffd8f4,.98);
                    g.Shadow(p.X,y,p.Y,.28,.28,0xff2b7d,.72);
                }
                else if(ball.Stun)
                {
                    var head=p+dir*.36;
                    var tail=p-dir*.78;
                    g.Quad(V3.At(tail-side*.065,y),V3.At(tail+side*.065,y),
                        V3.At(head+side*.045,y),V3.At(head-side*.045,y),0x5cf7ff,.86);
                    g.Quad(V3.At(tail-side*.026,y+.01),V3.At(tail+side*.026,y+.01),
                        V3.At(head+side*.02,y+.01),V3.At(head-side*.02,y+.01),0xffe957,.96);
                    g.Shadow(p.X,y,p.Y,.22,.22,0x63f5ff,.68);
                }
                else if(ball.Ricochet)
                {
                    var tail=p-dir*1.15;
                    g.Quad(V3.At(tail-side*.05,y),V3.At(tail+side*.05,y),
                        V3.At(p+side*.13,y),V3.At(p-side*.13,y),0xffd94a,.74);
                    RingAt(p,.32,.055,y,0xffe878,.9,18,3,reduced?0:tick*.26);
                    if(!reduced)
                    {
                        for(int s=0;s<3;++s)
                        {
                            double a=tick*.42+s*2.09;
                            var sp=p+PlanPoint.Forward(a)*.26;
                            g.Shadow(sp.X,y+.06*Math.Sin(a),sp.Y,.06,.06,0xfff3a1,.84);
                        }
                    }
                }
                else if(!ball.Pie)
                {
                    // Crisp velocity ribbon trails for ALL standard weapons so every shot pops visually!
                    int col=ball.Weapon==Weapon.Stapler?0xffe066:ball.Weapon==Weapon.Cannon?0xff5c38:
                        ball.Weapon==Weapon.Shredder?0xc084fc:ball.Weapon==Weapon.Pan?0xfacc15:0xf1f5f9;
                    double len=ball.Weapon==Weapon.Cannon?1.10:ball.Weapon==Weapon.Pan?.95:.72;
                    double w=ball.Weapon==Weapon.Cannon?.11:ball.Weapon==Weapon.Pan?.12:.048;
                    var tail=p-dir*len;
                    g.Quad(V3.At(tail-side*(w*.25),y),V3.At(tail+side*(w*.25),y),
                        V3.At(p+side*w,y),V3.At(p-side*w,y),col,.62);
                    g.Shadow(p.X,y,p.Y,w*1.6,w*1.6,col,.42);
                }
            }
        }

        private void Threat(FloorMap map,Manager foe,bool boss,int tick,bool reduced,int signedAt=0,bool director=false)
        {
            if(boss && !director && signedAt!=foe.Impact) OvertimePrint(foe,tick,reduced);
            if(director && foe.Impact>0 && tick-foe.Impact>=0 && tick-foe.Impact<28 &&
                foe.Impact-foe.WindUp==Manager.Duration(Strike.Audit))
            {
                double f=(tick-foe.Impact)/28.0;
                RingAt(foe.Aim,.6+f*4.2,.18*(1-f*.5),.09,0xff2e86,1-f,40);
                RingAt(foe.Aim,.4+f*3.6,.09,.095,0xffdf6a,(1-f)*.9,36,4);
                PaperStorm(foe.Aim,tick-foe.Impact,28,16,reduced);
            }
            if(!foe.Alive) return;
            var p=foe.Position;
            int tint=director?0xff2e76:boss?0xff502e:0xf052ab;
            bool asleep=foe.Stunned>tick;
            if(asleep) tint=0x94cfff;
            RingAt(p,director?.92:boss?.829:.571,.066,.059,tint,.86,32,4,reduced?0:tick*.019);
            if(asleep)
            {
                StunTapeCoils(p,.74,director?.46:boss?.44:.36,tick,reduced);
                if(Range(p)>1.75) WorldTag(p,Loc.T("STUNNED!","定身中！"),boss?2.50:1.92,0xffe354,1.15,.34);
            }
            if(foe.Attack==Strike.Waiting) return;
            double time=Math.Min(1,(tick-foe.WindUp)/(double)Manager.Duration(foe.Attack));
            double pulse=reduced?.83:.79+.2*Math.Cos(tick*.346);
            if(foe.Attack==Strike.Audit)
            {
                double rad=4.2;
                RingAt(foe.Aim,rad,rad-.01,.067,0x9c1c7e,.24,44);
                RingAt(foe.Aim,rad,.14,.071,0xff2a85,1,44);
                RingAt(foe.Aim,rad-.22,.06,.073,0xffdf6a,pulse,44,4,reduced?0:tick*.035);
                RingAt(foe.Aim,Math.Max(.2,rad*(1-time)),.13,.075,0xfff0b2,.94,40);
                if(Range(foe.Aim)>1.6 && Range(foe.Aim)<16)
                    WorldTag(foe.Aim,Loc.T("AUDIT WAVE!","KPI 审计冲击波！"),1.2,0xff62ab,1.95,.36);
                return;
            }
            if(foe.Attack==Strike.Laser)
            {
                for(int i=-1;i<=1;++i)
                {
                    double yaw=foe.Yaw+.24*i;
                    var dir=PlanPoint.Forward(yaw);
                    var side=PlanPoint.Right(yaw);
                    double len=18;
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
                    g.Quad(V3.At(p-side*.28,.07),V3.At(p+side*.28,.07),V3.At(end+side*.34,.07),
                        V3.At(end-side*.34,.07),0xff1e6c,.24);
                    g.Quad(V3.At(p-side*.06,.075),V3.At(p+side*.06,.075),V3.At(end+side*.06,.075),
                        V3.At(end-side*.06,.075),0xff9be2,pulse);
                    for(double u=1.1+(reduced?0:tick%15*.11);u<len;u+=1.9)
                        GroundChevron(p+dir*u,yaw,.38,.077,0xffd86b,pulse);
                }
                return;
            }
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
                WorldTag(p,Loc.T("SNAPPING!","正在拍照"),2.02,0xff81ab,1.40,.32);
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

        // Diegetic, text-free 3D feedback for Vertical Slice:
        // - 24-ray LOS-clipped Boss vision cone (walls & furniture cast real shadows)
        // - Geometric floating 3D '?' (Investigate) and '!' (Alert) above Boss head
        // - Crumpled paper decoy + expanding acoustic sound ripples
        // - Pulsing crimson Meeting Lock ring + tether when Boss catches a carrier
        private void DrawSliceEffects(FloorMap map,ShowdownFrame scene,DepartmentState d,int tick,bool reduced)
        {
            var slice=scene.Slice;
            var boss=d.Boss;
            if(boss.Alive && boss.Maximum>0)
            {
                var bp=boss.Position;
                bool stunned=boss.Stunned>tick;
                if(stunned)
                {
                    RingAt(bp,.86,.07,.055,0x63f5ff,.88,28,3,reduced?0:tick*.05);
                    StunTapeCoils(bp,.82,.45,tick,reduced);
                }
                else
                {
                    int state=slice.BossState;
                    double pulse=reduced?.85:.74+.26*Math.Sin(tick*(state==2?.34:.14));
                    int fillCol=state==2?0xff2438:state==1?0xff8c24:0xffcf40;
                    int rimCol=state==2?0xff5c68:state==1?0xffb547:0xffe878;
                    double fillAlpha=state==2?.26*pulse:state==1?.22:.17;
                    double rimAlpha=state==2?.96:state==1?.90:.78;

                    // 24-ray LOS-clipped ground vision cone fan (9.5m, +-34 degrees)
                    const int rays=24;
                    double maxRange=9.5;
                    double halfAng=0.5934;
                    PlanPoint prevPt=bp;
                    for(int r=0;r<=rays;++r)
                    {
                        double frac=-1.0+2.0*r/rays;
                        double ang=boss.Yaw+frac*halfAng;
                        var dir=PlanPoint.Forward(ang);
                        double len=maxRange;
                        if(!map.Visible(bp,bp+dir*len))
                        {
                            double lo=0.25, hi=len;
                            for(int b=0;b<8;++b)
                            {
                                double m=(lo+hi)*.5;
                                if(map.Visible(bp,bp+dir*m)) lo=m; else hi=m;
                            }
                            len=lo;
                        }
                        var pt=bp+dir*len;
                        if(r>0)
                        {
                            g.Triangle(V3.At(bp,.045),V3.At(prevPt,.045),V3.At(pt,.045),fillCol,fillAlpha);
                            // Bright outer arc rim segment
                            var edge=pt-prevPt;
                            double el=edge.Length;
                            if(el>1e-4)
                            {
                                var nrm=new PlanPoint(-edge.Y/el,edge.X/el)*.055;
                                g.Quad(V3.At(prevPt-nrm,.052),V3.At(prevPt+nrm,.052),
                                    V3.At(pt+nrm,.052),V3.At(pt-nrm,.052),rimCol,rimAlpha*.82);
                            }
                        }
                        if(r==0 || r==rays)
                        {
                            var side=PlanPoint.Right(ang)*.048;
                            g.Quad(V3.At(bp-side,.054),V3.At(bp+side,.054),
                                V3.At(pt+side,.054),V3.At(pt-side,.054),rimCol,rimAlpha);
                        }
                        prevPt=pt;
                    }
                    RingAt(bp,.78,.068,.058,rimCol,.90,28,4,reduced?0:tick*(state==2?.07:.025));

                    // Pure geometric floating 3D overhead state icon (ZERO text!)
                    if(state==1 || state==2)
                    {
                        double bob=reduced?0:Math.Sin(tick*(state==2?.32:.16))*.07;
                        g.Push();
                        g.Move(bp.X,2.42+bob,bp.Y);
                        g.RotateY(-g.Camera.Yaw);
                        if(state==2)
                        {
                            // Bold pulsing crimson '!' (bar + dot)
                            g.Box(0,.22,0,.11,.36,.07,0xff2438);
                            g.Box(0,-.08,0,.11,.11,.07,0xffe468);
                        }
                        else
                        {
                            // Crisp amber-orange '?' (hook + dot)
                            g.Box(0,.34,0,.22,.08,.07,0xff9e2c);
                            g.Box(.08,.24,0,.08,.14,.07,0xff9e2c);
                            g.Box(0,.14,0,.14,.08,.07,0xff9e2c);
                            g.Box(0,.06,0,.08,.10,.07,0xff9e2c);
                            g.Box(0,-.08,0,.10,.10,.07,0xffe878);
                        }
                        g.Pop();
                    }
                }
            }

            // 3D Paper Decoy + expanding acoustic sound ripples!
            if(slice.DecoyUntil>tick && slice.DecoyAt>0)
            {
                var dp=slice.DecoyPos;
                int age=Math.Max(0,tick-slice.DecoyAt);
                double fade=Math.Min(1.0,(slice.DecoyUntil-tick)/35.0);
                // Crumpled 3D white memo ball resting on floor
                g.Oval(dp.X,.10,dp.Y,.13,.10,.13,0xf8fafc);
                g.Shadow(dp.X,.028,dp.Y,.34,.34,0x0b1622,.45*fade);
                // Two staggered expanding concentric acoustic rings
                for(int k=0;k<2;++k)
                {
                    double phase=((age+k*26)%52)/52.0;
                    double rad=0.32+phase*3.4;
                    double a=(1.0-phase)*.88*fade;
                    RingAt(dp,rad,.08,.05+k*.004,k==0?0x5ef8ff:0xffd84a,a,32,3,reduced?0:tick*.03);
                }
            }

            // 3D Crimson Meeting Lock tether & ring on Boss-captured coworker!
            if(slice.MeetingIndex>=0 && slice.MeetingUntil>tick)
            {
                var mp=slice.MeetingPos;
                double fade=Math.Min(1.0,(slice.MeetingUntil-tick)/25.0);
                double pulse=reduced?.85:.65+.35*Math.Sin(tick*.30);
                RingAt(mp,.84,.095,.065,0xff2438,.95*fade*pulse,28,3,reduced?0:-tick*.08);
                RingAt(mp,.58,.055,.072,0xffd84a,.88*fade,24,4,reduced?0:tick*.10);
                if(boss.Alive)
                {
                    var diff=mp-boss.Position;
                    double len=diff.Length;
                    if(len>.25 && len<14)
                    {
                        var side=new PlanPoint(-diff.Y/len,diff.X/len)*.05;
                        g.Quad(V3.At(boss.Position-side,1.05),V3.At(boss.Position+side,1.05),
                            V3.At(mp+side,1.05),V3.At(mp-side,1.05),0xff3b3b,.52*fade*pulse);
                    }
                }
            }
        }

        private void DrawWarehouseMachines(DepartmentState d,int tick,bool reduced)
        {
            // Dual Heavy Conveyor Belts: West lane (northbound) & East lane (southbound).
            for(int side=0;side<2;++side)
            {
                double cx=side==0?-7.6:31.6;
                double dirYaw=side==0?0:Math.PI;
                GroundRect(cx-2.1,5.5,4.2,19.0,0x1d2b36,.88,.014);
                GroundRect(cx-2.25,5.5,.16,19.0,0xf2b530,.95,.018);
                GroundRect(cx+2.09,5.5,.16,19.0,0xf2b530,.95,.018);
                double scroll=reduced?0:(tick*.08)%2.0;
                for(double y=6.5;y<24.0;y+=2.0)
                {
                    double cy=side==0?y-scroll:y+scroll;
                    if(cy<5.8 || cy>24.2) continue;
                    GroundChevron(new PlanPoint(cx,cy),dirYaw,.85,.022,side==0?0x58f0ff:0xffb848,.90);
                }
            }
            // Automated Patrol Forklift moving along y=13.8!
            bool turbo=d.FeatureAt>0 && tick-d.FeatureAt<180;
            var fp=ShowdownPlay.ForkliftPosition(tick,turbo);
            double fyaw=ShowdownPlay.ForkliftYaw(tick,turbo);
            g.Push();
            g.Move(fp.X,0,fp.Y);
            g.RotateY(-fyaw);
            int body=turbo?0xff6c28:0xf2b724;
            int dark=0x1e2b38;
            // Four chunky black rubber wheels
            for(int sx=-1;sx<=1;sx+=2)
            for(int sz=-1;sz<=1;sz+=2)
            {
                double wx=sx*.56, wz=sz*.46;
                g.Quad(new V3(wx-.09,.36,wz+.22),new V3(wx+.09,.36,wz+.22),new V3(wx+.09,.02,wz+.22),new V3(wx-.09,.02,wz+.22),dark);
                g.Quad(new V3(wx+.09,.36,wz-.22),new V3(wx-.09,.36,wz-.22),new V3(wx-.09,.02,wz-.22),new V3(wx+.09,.02,wz-.22),dark);
                g.Quad(new V3(wx-.09,.36,wz-.22),new V3(wx-.09,.36,wz+.22),new V3(wx-.09,.02,wz+.22),new V3(wx-.09,.02,wz-.22),0x141e27);
                g.Quad(new V3(wx+.09,.36,wz+.22),new V3(wx+.09,.36,wz-.22),new V3(wx+.09,.02,wz-.22),new V3(wx+.09,.02,wz+.22),0x141e27);
            }
            // Lower body chassis + rear heavy counterweight
            g.Quad(new V3(-.54,.76,.68),new V3(.54,.76,.68),new V3(.54,.22,.68),new V3(-.54,.22,.68),dark);
            g.Quad(new V3(.54,.76,-.68),new V3(-.54,.76,-.68),new V3(-.54,.22,-.68),new V3(.54,.22,-.68),body);
            g.Quad(new V3(-.54,.76,-.68),new V3(-.54,.76,.68),new V3(-.54,.22,.68),new V3(-.54,.22,-.68),body);
            g.Quad(new V3(.54,.76,.68),new V3(.54,.76,-.68),new V3(.54,.22,-.68),new V3(.54,.22,.68),body);
            g.Quad(new V3(-.54,.76,-.68),new V3(.54,.76,-.68),new V3(.54,.76,.68),new V3(-.54,.76,.68),0xffd966);
            // Driver seat + 4 dark roll-cage pillars + overhead roof guard
            g.Quad(new V3(-.24,1.12,.38),new V3(.24,1.12,.38),new V3(.24,.76,.38),new V3(-.24,.76,.38),dark);
            for(int sx=-1;sx<=1;sx+=2)
            for(int sz=-1;sz<=1;sz+=2)
            {
                double px=sx*.46, pz=sz*.38;
                g.Quad(new V3(px-.035,1.64,pz+.035),new V3(px+.035,1.64,pz+.035),new V3(px+.035,.76,pz+.035),new V3(px-.035,.76,pz+.035),dark);
                g.Quad(new V3(px+.035,1.64,pz-.035),new V3(px-.035,1.64,pz-.035),new V3(px-.035,.76,pz-.035),new V3(px+.035,.76,pz-.035),dark);
            }
            g.Quad(new V3(-.50,1.65,-.42),new V3(.50,1.65,-.42),new V3(.50,1.65,.42),new V3(-.50,1.65,.42),dark);
            // Glowing amber warning beacon atop cab + additive bloom halo!
            int beaconCol=(tick/6)%2==0?0xffe866:0xff5a2c;
            g.Box(0,1.76,0,.20,.20,.20,beaconCol);
            if(!reduced)
            {
                GL.glBlendFunc(0x0302,1);
                g.Shadow(0,1.76,0,.62,.62,beaconCol,.55);
                GL.glBlendFunc(0x0302,0x0303);
            }
            // Front vertical dual lift mast + horizontal crossbar + steel forks
            for(int s=-1;s<=1;s+=2)
            {
                g.Quad(new V3(s*.32-.045,1.88,-.72),new V3(s*.32+.045,1.88,-.72),new V3(s*.32+.045,.14,-.72),new V3(s*.32-.045,.14,-.72),0x374c5e);
                g.Quad(new V3(s*.26-.055,.15,-.72),new V3(s*.26+.055,.15,-.72),
                    new V3(s*.26+.055,.15,-1.62),new V3(s*.26-.055,.15,-1.62),0xd8e4ed);
            }
            g.Quad(new V3(-.36,.52,-.74),new V3(.36,.52,-.74),new V3(.36,.38,-.74),new V3(-.36,.38,-.74),0xffc83b);
            g.Pop();
            RingAt(fp,turbo?1.75:1.42,.10,.04,turbo?0xff4d2e:0xffcc38,.92,28,3,reduced?0:tick*.08);
            if(Range(fp)<18)
                WorldTag(fp,turbo?Loc.T("TURBO FORKLIFT!","暴走叉车！"):Loc.T("FORKLIFT","巡逻叉车"),2.05,turbo?0xff5c38:0xffd04a,1.55,.34);
        }

        private void DrawChaosProps(ShowdownFrame scene,int floor,int tick,bool reduced)
        {
            if(floor>=0 && floor<scene.FloorCount)
            {
                var room=scene.Floor(floor);
                if(scene.CampaignStage>0 && floor==0 && room.Boss.Maximum>0 && room.Boss.Alive)
                {
                    // Hard Campaign Keycard Laser Barrier across Green Exit doorway until floor Boss is defeated!
                    double pulse=reduced?.72:.55+.40*Math.Sin(tick*.26);
                    for(int b=0;b<3;++b)
                    {
                        double ly=.68+b*.66;
                        g.Quad(new V3(10.65,ly+.055,2.95),new V3(13.35,ly+.055,2.95),
                            new V3(13.35,ly-.055,2.95),new V3(10.65,ly-.055,2.95),0xff2438,.78*pulse);
                        g.Quad(new V3(10.65,ly+.02,2.97),new V3(13.35,ly+.02,2.97),
                            new V3(13.35,ly-.02,2.97),new V3(10.65,ly-.02,2.97),0xffd0d6,.92*pulse);
                    }
                    RingAt(new PlanPoint(12,3.15),1.25,.10,.05,0xff2438,.85*pulse,24,3,reduced?0:tick*.05);
                    if(Range(new PlanPoint(12,3.0))<14.5)
                        WorldTag(new PlanPoint(12,3.0),Loc.T("KEYCARD LOCKED · KO BOSS!","门禁锁定 · 干翻 Boss 夺卡！"),2.05,0xff3b3b,2.15,.34);
                }
                if(room.Number==50) DrawEvacHelicopter(room,tick,reduced);
                if(room.BossArchetype==BossKind.CeoMech && room.Boss.Alive)
                {
                    var bp=room.Boss.Position;
                    int phase=room.Boss.Health*3<=room.Boss.Maximum?3:room.Boss.Health*3<=room.Boss.Maximum*2?2:1;
                    int auraCol=phase==3?0xff1e38:phase==2?0xf59e0b:0xd97706;
                    double spin=reduced?0:tick*(phase==3?.08:.04);
                    RingAt(bp,1.38,.12,.048,auraCol,.92,36,4,spin);
                    RingAt(bp,1.72,.065,.045,0xffdf6a,.78,36,6,-spin*1.3);
                    if(phase>=2)
                    {
                        // Phase 2/3 Golden 996 Overdrive Shield Cage (crack with Microwave/RotorWind/Pan!)
                        RingAt(bp,1.18,.10,1.25,0xfacc15,.85,12,2,spin*1.4);
                        RingAt(bp,1.18,.10,2.05,phase==3?0xff2438:0xf59e0b,.85,12,2,-spin*1.4);
                    }
                    if(!reduced)
                    {
                        for(int k=0;k<6;++k)
                        {
                            double a=spin*1.6+k*1.047;
                            var sp=bp+PlanPoint.Forward(a)*(1.18+.22*Math.Sin(tick*.18+k));
                            double sh=.45+((tick*2+k*19)%70)*.032;
                            g.Shadow(sp.X,sh,sp.Y,.10,.10,k%2==0?0xff4d2e:0xffe468,.80);
                        }
                    }
                    double ceoDist=Range(bp);
                    if(ceoDist>10.5 && ceoDist<26)
                        WorldTag(bp,phase==3?Loc.T("CEO MECH · 996 SHIELD!","董事长机甲 · 996 护盾暴走！"):
                            phase==2?Loc.T("CEO MECH · SHIELD UP!","董事长机甲 · 开启 996 护盾！"):
                            Loc.T("CHAIRMAN MECH (996)","终极加班董事长机甲"),3.55,auraCol,2.35,.40);
                }
                else if(room.BossArchetype==BossKind.CeoMech && !room.Boss.Alive && room.Boss.Maximum>0)
                {
                    // Stage 5 Finale: Chairman Mech defeated -> Emerald Evac Chopper Sky Beacon!
                    var evac=new PlanPoint(12,2.2);
                    double spin=reduced?0:tick*.06;
                    RingAt(evac,2.15,.16,.055,0x34d399,.95,36,4,spin);
                    RingAt(evac,1.52,.10,.060,0xffd84a,.90,32,4,-spin*1.4);
                    for(int i=0;i<8;++i)
                    {
                        var v=evac+PlanPoint.Forward(i*Math.PI/4+spin*.3)*1.65;
                        var q=evac+PlanPoint.Forward((i+1)*Math.PI/4+spin*.3)*1.65;
                        g.Triangle(V3.At(evac,6.8),V3.At(v,.08),V3.At(q,.08),0x34d399,.14);
                    }
                    if(Range(evac)<28)
                        WorldTag(evac,Loc.T("EVAC CHOPPER READY!","撤离直升机就位 · 全员登机！"),2.45,0x34d399,2.55,.42);
                }
            }
            for(int i=0;i<scene.PropCount;++i)
            {
                var pr=scene.Prop(i);
                if(pr.Floor!=floor) continue;
                var p=pr.Position;
                if(pr.Kind==ChaosPropKind.Microwave)
                {
                    int left=Math.Max(0,pr.FuseUntil-tick);
                    double urgent=1.0-Math.Min(1.0,left/(double)ShowdownTuning.MicrowaveFuseTicks);
                    double pulse=reduced?.85:.55+.45*Math.Sin(tick*(.25+urgent*.75));
                    double rad=4.6;
                    RingAt(p,rad,.12,.06,0xff3a2c,.35+.55*pulse,44,3,reduced?0:tick*.04);
                    RingAt(p,Math.Max(.35,rad*(1-urgent)),.10,.065,0xffe162,.85,36);
                    // 3D Retro Overloaded Microwave Box
                    double wobble=reduced?0:Math.Sin(tick*(.5+urgent*1.2))*.045;
                    double bounce=reduced?0:Math.Abs(Math.Sin(tick*.35))*(.08+urgent*.12);
                    double cy=.24+bounce;
                    double w=.34, h=.23, d=.24;
                    g.Push();
                    g.Move(p.X,cy,p.Y);
                    g.RotateY(wobble*3.0);
                    int bodyCol=pulse>.75?0xff6d4d:0xf0f4f8;
                    // Front/Back/Sides/Top quads
                    g.Quad(new V3(-w,h,d),new V3(w,h,d),new V3(w,-h,d),new V3(-w,-h,d),bodyCol);
                    g.Quad(new V3(w,h,-d),new V3(-w,h,-d),new V3(-w,-h,-d),new V3(w,-h,-d),0xcfd8e2);
                    g.Quad(new V3(-w,h,-d),new V3(-w,h,d),new V3(-w,-h,d),new V3(-w,-h,-d),0xd8e0e8);
                    g.Quad(new V3(w,h,d),new V3(w,h,-d),new V3(w,-h,-d),new V3(w,-h,d),0xd8e0e8);
                    g.Quad(new V3(-w,h,-d),new V3(w,h,-d),new V3(w,h,d),new V3(-w,h,d),0xffffff);
                    // Glowing yellow-orange window on front face
                    g.Quad(new V3(-w*.72,h*.62,d+.008),new V3(w*.28,h*.62,d+.008),
                        new V3(w*.28,-h*.58,d+.008),new V3(-w*.72,-h*.58,d+.008),0xffb938,.95);
                    g.Pop();
                    if(!reduced)
                    {
                        GL.glBlendFunc(0x0302,1);
                        g.Shadow(p.X,cy+.08,p.Y,.95+urgent*.45,.95+urgent*.45,0xff9a2e,.38+.24*pulse);
                        for(int k=0;k<4;++k)
                        {
                            double a=tick*.35+k*1.57;
                            var sp=p+PlanPoint.Forward(a)*(.38+urgent*.25);
                            g.Shadow(sp.X,cy+.22+.12*Math.Sin(a*2),sp.Y,.09,.09,k%2==0?0xfff176:0xff5533,.92);
                        }
                        GL.glBlendFunc(0x0302,0x0303);
                    }
                    double distToMicro=Range(p);
                    if(distToMicro>1.8 && distToMicro<16)
                        WorldTag(p,Loc.T("DING! ","即将爆炸 ")+((left+49)/50)+"s",0.92,0xffdf40,1.08,.29);
                }
                else if(pr.Kind==ChaosPropKind.BlastWave)
                {
                    int age=Math.Max(0,tick-pr.Born);
                    int dur=Math.Max(1,pr.FuseUntil-pr.Born);
                    double f=Math.Min(1.0,age/(double)dur);
                    double rad=.7+f*4.6;
                    // Charred office scorch crater decal right at explosion epicenter!
                    g.Shadow(p.X,.034,p.Y,1.95,1.95,0x0b0f16,(1-f*.55)*.68);
                    g.Shadow(p.X,.038,p.Y,1.15,1.15,0x2a140d,(1-f*.75)*.58);
                    RingAt(p,rad,.32*(1-f*.6),.10,0xff6828,(1-f)*.95,44);
                    RingAt(p,rad*.76,.20*(1-f*.5),.14,0xffe468,(1-f)*.95,36,3);
                    RingAt(p,rad*.45,.45*(1-f*.4),.08,0xffffff,(1-f)*.70,28);
                    // Blazing additive fire-core bloom at explosion epicenter!
                    if(!reduced && f<.55)
                    {
                        double bf=1-f/.55;
                        GL.glBlendFunc(0x0302,1);
                        g.Shadow(p.X,.55+f*.8,p.Y,2.4*bf+.4,2.4*bf+.4,0xff9c38,.78*bf);
                        g.Shadow(p.X,.45+f*.6,p.Y,1.35*bf+.2,1.35*bf+.2,0xfff3a8,.92*bf);
                        GL.glBlendFunc(0x0302,0x0303);
                    }
                    if(!reduced)
                    {
                        for(int k=0;k<10;++k)
                        {
                            double a=k*.628+f*1.4;
                            var q=p+PlanPoint.Forward(a)*(rad*.82);
                            double h=.4+Math.Sin(f*Math.PI)*(1.1+(k%3)*.45);
                            g.Shadow(q.X,h,q.Y,.16*(1-f*.5),.16*(1-f*.5),k%2==0?0xff8c2e:0xfff08a,1-f);
                        }
                    }
                    PaperStorm(p,age,dur,26,reduced);
                    HardwareDebris(p,age,dur,reduced);
                }
                else if(pr.Kind==ChaosPropKind.CoffeeSpill)
                {
                    double fade=Math.Min(1.0,(pr.FuseUntil-tick)/50.0);
                    double r=ShowdownTuning.CoffeeSpillRadius;
                    RingAt(p,r,r-.02,.032,0x3a2012,.76*fade,32);
                    RingAt(p,r*.82,r*.78,.036,0x5c3318,.82*fade,28);
                    RingAt(p,r,.09,.040,0xffc94a,.88*fade,32,4,reduced?0:tick*.02);
                    if(!reduced)
                    {
                        for(int k=0;k<4;++k)
                        {
                            double a=tick*.04+k*1.57;
                            var st=p+PlanPoint.Forward(a)*(r*.42);
                            double sh=.18+((tick+k*17)%45)*.015;
                            g.Shadow(st.X,sh,st.Y,.10,.10,0xf8e5c8,.32*fade);
                        }
                    }
                    if(Range(p)<11) WorldTag(p,Loc.T("WET COFFEE!","咖啡渍打滑！"),.62,0xffcc48,1.35,.30);
                }
                else if(pr.Kind==ChaosPropKind.DeliveryCrate)
                {
                    int age=Math.Max(0,tick-pr.Born);
                    bool shared=Math.Abs(pr.Target.Y-35.77)<0.05;
                    bool greed=Math.Abs(pr.Target.Y-35.88)<0.05;
                    if(greed)
                    {
                        bool goldDrive=(int)Math.Round(pr.Target.X)==1;
                        double gy=.72+(reduced?0:Math.Sin(tick*.12)*.14);
                        double spin=reduced?0:tick*.07;
                        RingAt(p,1.35,.10,.045,goldDrive?0xfacc15:0xff5a2c,.95,32,4,spin);
                        RingAt(p,.92,.08,.055,0xff2438,.90,28,3,-spin*1.4);
                        g.Push();
                        g.Move(p.X,gy,p.Y);
                        g.RotateY(spin);
                        if(goldDrive)
                        {
                            // Floating Chairman's Encrypted Gold Vault Hard Drive
                            HeliBox(0,0,0,.64,.40,.42,0xfef08a,0xf59e0b,0xb45309);
                            HeliBox(0,.02,0,.68,.10,.46,0xff2438,0xdc2626,0x991b1b);
                            HeliBox(0,.25,0,.28,.08,.08,0x1e293b,0x0f172a,0x090f18);
                        }
                        else
                        {
                            // Floating Overclocked 996 Nitro Americano Canister
                            HeliBox(0,0,0,.44,.64,.44,0xffa638,0xd9480f,0x7c2d12);
                            HeliBox(0,.06,0,.48,.18,.48,0xfef08a,0xfacc15,0xb45309);
                            HeliBox(0,.38,0,.32,.12,.32,0x38bdf8,0x0284c7,0x0369a1);
                        }
                        g.Pop();
                        if(Range(p)>1.4 && Range(p)<18)
                        {
                            string gtag=goldDrive
                                ?Loc.T("★ GREED: +250c (RISKY!)","★ 加密金砖 +250 币（高危！）")
                                :Loc.T("★ 996 NITRO: +200c (CHAOS!)","★ 过期冰美式 +200 币（暴走！）");
                            WorldTag(p,gtag,1.55,goldDrive?0xfacc15:0xff6b3d,2.15,.36);
                        }
                        continue;
                    }
                    bool falling=!shared && age<40;
                    double cy=falling?5.2*(1.0-age/40.0)+.34:.30+(reduced?0:Math.Sin(tick*.16)*.05);
                    if(falling)
                    {
                        double f=age/40.0;
                        RingAt(p,2.1,.11,.05,0xff5938,.85,32,3);
                        RingAt(p,Math.Max(.2,2.1*(1-f)),.09,.06,0xffe466,.95,28);
                    }
                    else
                    {
                        RingAt(p,1.15,.09,.04,shared?0x34d399:0x58ffd2,.94,28,4,reduced?0:tick*.06);
                    }
                    double s=shared?.28:.36;
                    int cFront=shared?0x10b981:0xe89c42;
                    int cBack=shared?0x047857:0xc97e2c;
                    int cSide=shared?0x059669:0xd88e36;
                    int cTop=shared?0xffd24c:0xffd268;
                    g.Push();
                    g.Move(p.X,cy,p.Y);
                    if(shared && !reduced) g.RotateY(tick*.05);
                    g.Quad(new V3(-s,s,s),new V3(s,s,s),new V3(s,-s,s),new V3(-s,-s,s),cFront);
                    g.Quad(new V3(s,s,-s),new V3(-s,s,-s),new V3(-s,-s,-s),new V3(s,-s,-s),cBack);
                    g.Quad(new V3(-s,s,-s),new V3(-s,s,s),new V3(-s,-s,s),new V3(-s,-s,-s),cSide);
                    g.Quad(new V3(s,s,s),new V3(s,s,-s),new V3(s,-s,-s),new V3(s,-s,s),cSide);
                    g.Quad(new V3(-s,s,-s),new V3(s,s,-s),new V3(s,s,s),new V3(-s,s,s),cTop);
                    g.Pop();
                    if(!falling && Range(p)>1.65 && Range(p)<14)
                    {
                        string tag=shared
                            ? Loc.T("SHARE: ","共享：")+Loc.ToolShort((Supply)Math.Max(1,Math.Min((int)Supply.Grapple,(int)Math.Round(pr.Target.X))))
                            : Loc.T("LOOT DROP!","盲盒补给！");
                        WorldTag(p,tag,1.18,shared?0x34d399:0x58ffd2,1.55,.32);
                    }
                }
                else if(pr.Kind==ChaosPropKind.GrappleBeam)
                {
                    var from=pr.Position;
                    var to=pr.Target;
                    var diff=to-from;
                    double len=diff.Length;
                    if(len>.05)
                    {
                        double fade=Math.Max(0,(pr.FuseUntil-tick)/(double)Math.Max(1,pr.FuseUntil-pr.Born));
                        var side=new PlanPoint(-diff.Y/len,diff.X/len)*.055;
                        double y=1.18;
                        g.Quad(V3.At(from-side,y),V3.At(from+side,y),V3.At(to+side,y),V3.At(to-side,y),0x5ef8ff,.92*fade);
                        RingAt(to,.52,.10,y,0xffe466,.95*fade,20);
                    }
                }
            }
        }

        // True OpenGL-lit 3D box (proper normals + specular highlights!) replacing flat unlit quads!
        private void HeliBox(double cx,double cy,double cz,double sx,double sy,double sz,int top,int side,int bot,double alpha=1)
        {
            g.Box(cx,cy,cz,sx,sy,sz,OfficeMesh.Mix(side,top,.38),alpha);
        }

        private void DrawEvacHelicopter(DepartmentState room,int tick,bool reduced)
        {
            bool cleared=!room.Boss.Alive && room.Boss.Maximum>0;
            double t=reduced?0:tick;
            double hx=12.0+(reduced?0:Math.Sin(t*.018)*1.75);
            double hz=cleared?7.6:31.5+(reduced?0:Math.Cos(t*.018)*1.15);
            double hy=cleared?4.15:5.15+(reduced?0:Math.Sin(t*.055)*.18);
            double yaw=(cleared?-.32:2.28)+(reduced?0:Math.Sin(t*.015)*.14);
            double pitchTilt=reduced?0:Math.Sin(t*.04)*.05;
            double rollTilt=reduced?0:Math.Cos(t*.035)*.06;
            int hullTop=0x527399, hullSide=0x334e6e, hullBot=0x1d2f47;
            int stripeCol=cleared?0x34d399:0xfacc15;

            g.Push();
            g.Move(hx,hy,hz);
            g.RotateY(yaw);
            g.RotateX(pitchTilt);
            g.RotateZ(rollTilt);

            // Twin angled tubular landing skids + diagonal steel struts (real cylindrical rods!)
            for(int s=-1;s<=1;s+=2)
            {
                g.Rod(new V3(s*.92,-.92,-1.45),new V3(s*.92,-.92,1.65),.055,0x64748b);
                g.Rod(new V3(s*.92,-.92,-1.45),new V3(s*.92,-.76,-1.74),.052,0x94a3b8);
                g.Rod(new V3(s*.92,-.92,-.55),new V3(s*.58,-.42,-.52),.044,0x475569);
                g.Rod(new V3(s*.92,-.92,.78),new V3(s*.58,-.42,.75),.044,0x475569);
            }

            // Sleek sculpted fuselage + tapered aerodynamic nose cone + angled panoramic cockpit!
            HeliBox(0,.02,.25,1.58,1.22,2.90,hullTop,hullSide,hullBot);
            // Tapered multi-step aerodynamic nose
            HeliBox(0,-.14,-1.48,1.38,.84,.92,hullTop,hullSide,hullBot);
            HeliBox(0,-.26,-2.05,1.02,.52,.62,hullTop,hullSide,hullBot);
            g.Oval(0,-.28,-2.32,.46,.22,.28,0x1e293b); // Nose weather radar radome
            // Sloped gleaming cyan panoramic cockpit canopy (pitched forward 28 degrees!)
            g.Push();
            g.Move(0,.28,-1.42);
            g.RotateX(.48);
            g.Box(0,0,0,1.32,.18,1.10,0x7dd3fc);
            g.Box(0,.06,0,1.18,.08,.96,0xbae6fd);
            g.Pop();
            // Twin roof-mounted jet turbine engines + intakes + glowing amber exhaust nozzles
            HeliBox(0,.72,.28,1.08,.36,2.10,0x334155,0x1e293b,0x0f172a);
            for(int s=-1;s<=1;s+=2)
            {
                g.Rod(new V3(s*.36,.78,-.88),new V3(s*.36,.78,1.18),.19,0x475569);
                g.Oval(s*.36,.78,-.90,.16,.16,.08,0x0f172a);
                g.Oval(s*.36,.78,1.22,.15,.15,.08,0xff7a2e);
            }
            // Golden/Emerald "18:00 EVAC" high-contrast side racing stripes, windows & wingtip pylons
            for(int s=-1;s<=1;s+=2)
            {
                HeliBox(s*.80,-.08,.18,.07,.24,2.78,stripeCol,stripeCol,stripeCol);
                HeliBox(s*.81,.28,.45,.06,.38,.96,0x7dd3fc,0x38bdf8,0x0284c7);
                HeliBox(s*1.12,-.10,.16,.74,.14,.56,0x334155,0x1e293b,0x0f172a);
                int nav=s<0?0xff2438:0x22c55e;
                g.Oval(s*1.50,-.08,.16,.09,.09,.09,nav);
                if(!reduced)
                {
                    GL.glBlendFunc(0x0302,1);
                    g.Shadow(s*1.50,-.08,.16,.44,.44,nav,.62);
                    GL.glBlendFunc(0x0302,0x0303);
                }
            }
            // Underside searchlight housing + glowing lens
            g.Oval(0,-.62,-1.52,.22,.16,.24,0x334155);
            g.Oval(0,-.68,-1.56,.14,.10,.14,cleared?0x6ee7b7:0xfff3a1);

            // Tapered cylindrical tail boom + horizontal winglet stabilizers + swept vertical tail fin
            g.Rod(new V3(0,.18,1.52),new V3(0,.26,4.28),.22,hullSide);
            HeliBox(0,.24,3.58,1.72,.08,.44,stripeCol,hullSide,hullBot);
            g.Push();
            g.Move(0,.78,4.24);
            g.RotateX(-.24);
            HeliBox(0,0,0,.15,1.26,.72,stripeCol,hullSide,hullBot);
            g.Pop();
            // Blinking red tail strobe + additive bloom halo
            bool strobeOn=reduced || (tick/8)%2==0;
            int strobe=strobeOn?0xff2438:0x7f1d1d;
            g.Oval(0,1.42,4.42,.11,.11,.11,strobe);
            if(strobeOn && !reduced)
            {
                GL.glBlendFunc(0x0302,1);
                g.Shadow(0,1.42,4.42,.52,.52,0xff2438,.68);
                GL.glBlendFunc(0x0302,0x0303);
            }

            // Spinning 4-blade tail rotor inside circular safety shroud
            g.Push();
            g.Move(-.18,.82,4.34);
            g.RotateX(reduced?.4:t*.85);
            HeliBox(0,0,0,.05,.12,1.34,0xfacc15,0xe2e8f0,0x475569);
            HeliBox(0,0,0,.05,1.34,.12,0xfacc15,0xe2e8f0,0x475569);
            g.Pop();

            // Top rotor hub mast + 4-blade spinning main rotor + translucent motion-blur disc!
            g.Rod(new V3(0,.92,.12),new V3(0,1.38,.12),.12,0x94a3b8);
            g.Oval(0,1.40,.12,.22,.10,.22,0x334155);
            g.Push();
            g.Move(0,1.38,.12);
            g.RotateY(reduced?.55:t*.68);
            HeliBox(0,0,0,7.5,.05,.24,0x64748b,0x475569,0x1e293b);
            HeliBox(0,0,0,.24,.05,7.5,0x64748b,0x475569,0x1e293b);
            // High-visibility yellow blade tips
            HeliBox(3.56,.01,0,.52,.06,.26,0xfef08a,0xfacc15,0xd97706);
            HeliBox(-3.56,.01,0,.52,.06,.26,0xfef08a,0xfacc15,0xd97706);
            HeliBox(0,.01,3.56,.26,.06,.52,0xfef08a,0xfacc15,0xd97706);
            HeliBox(0,.01,-3.56,.26,.06,.52,0xfef08a,0xfacc15,0xd97706);
            g.Pop();
            if(!reduced)
            {
                GL.glBlendFunc(0x0302,1);
                g.Shadow(0,1.39,.12,3.82,3.82,cleared?0x6ee7b7:0xbae6fd,.28);
                GL.glBlendFunc(0x0302,0x0303);
            }
            g.Pop();

            // Translucent twin searchlight cone + additive rooftop downwash wind rings!
            double beamTargetX=hx+Math.Sin(yaw)*(cleared?.4:2.4);
            double beamTargetZ=cleared?hz-Math.Cos(yaw)*.4:24.8+(reduced?0:Math.Sin(t*.02)*1.6);
            int beamCol=cleared?0x34d399:0xffe484;
            double beamR=cleared?2.35:1.85;
            var apex=new V3(hx,hy-.66,hz);
            GL.glBlendFunc(0x0302,1);
            for(int i=0;i<8;++i)
            {
                double a0=i*Math.PI/4+(reduced?0:t*.02);
                double a1=(i+1)*Math.PI/4+(reduced?0:t*.02);
                var b0=new V3(beamTargetX+Math.Cos(a0)*beamR,.06,beamTargetZ+Math.Sin(a0)*beamR);
                var b1=new V3(beamTargetX+Math.Cos(a1)*beamR,.06,beamTargetZ+Math.Sin(a1)*beamR);
                g.Triangle(apex,b0,b1,beamCol,cleared?.16:.10);
            }
            g.Shadow(beamTargetX,.05,beamTargetZ,beamR,beamR,beamCol,cleared?.48:.30);
            GL.glBlendFunc(0x0302,0x0303);
            // Swirling rooftop rotor downwash wind rings below the chopper!
            if(!reduced)
            {
                double w1=((tick%36)/36.0);
                double w2=(((tick+18)%36)/36.0);
                RingAt(new PlanPoint(hx,Math.Min(28.0,hz)),1.2+w1*3.4,.08,.07,0xbae6fd,(1-w1)*.32,28,3,t*.05);
                RingAt(new PlanPoint(hx,Math.Min(28.0,hz)),1.2+w2*3.4,.08,.07,0xbae6fd,(1-w2)*.32,28,3,-t*.04);
            }
        }

        private void HardwareDebris(PlanPoint p,int age,int duration,bool reduced)
        {
            if(reduced || age<0 || age>=duration) return;
            double f=age/(double)Math.Max(1,duration);
            double alpha=Math.Min(1.0,(1.0-f)*1.45);
            // 10 flying 3D office hardware chunks: mechanical keyboards, cracked BSOD monitors & shattered boxes!
            for(int k=0;k<10;++k)
            {
                double a=k*.628+.31+f*.45;
                double reach=.55+(2.35+(k%3)*.95)*Math.Pow(f,.72);
                var q=p+PlanPoint.Forward(a)*reach;
                double peak=1.75+(k%4)*.42;
                double h=Math.Max(.10,.28+Math.Sin(f*Math.PI)*peak);
                g.Push();
                g.Move(V3.At(q,h));
                g.RotateY(a+f*(5.6+(k%3)*2.1));
                g.RotateX(f*(7.2+k*.8));
                g.RotateZ(f*(4.4+k*.6));
                if(k%3==0)
                {
                    // Tumbling mechanical keyboard (charcoal chassis + bright white keycap cluster + red ESC)
                    HeliBox(0,0,0,.44,.045,.16,0x1e293b,0x0f172a,0x090f18,alpha);
                    g.Quad(new V3(-.19,.026,-.055),new V3(.19,.026,-.055),new V3(.19,.026,.055),new V3(-.19,.026,.055),0xe2e8f0,alpha);
                    g.Quad(new V3(-.19,.029,-.055),new V3(-.13,.029,-.055),new V3(-.13,.029,-.01),new V3(-.19,.029,-.01),0xef4444,alpha);
                }
                else if(k%3==1)
                {
                    // Spinning cracked Blue-Screen-Of-Death (BSOD) corporate monitor!
                    HeliBox(0,0,0,.46,.32,.07,0x1e293b,0x0f172a,0x090f18,alpha);
                    g.Quad(new V3(-.20,.13,.038),new V3(.20,.13,.038),new V3(.20,-.13,.038),new V3(-.20,-.13,.038),0x2563eb,alpha);
                    g.Quad(new V3(-.14,.05,.041),new V3(.12,.05,.041),new V3(.12,.02,.041),new V3(-.14,.02,.041),0xf8fafc,alpha);
                    g.Quad(new V3(-.14,-.03,.041),new V3(.06,-.03,.041),new V3(.06,-.06,.041),new V3(-.14,-.06,.041),0x93c5fd,alpha);
                }
                else
                {
                    // Shattered cardboard shipping crate chunk + amber hazard tape
                    HeliBox(0,0,0,.28,.22,.05,0xd98e3e,0xb86f24,0x8a4e16,alpha);
                    g.Quad(new V3(-.14,.04,.028),new V3(.14,.04,.028),new V3(.14,-.04,.028),new V3(-.14,-.04,.028),0xfacc15,alpha);
                }
                g.Pop();
            }
        }

        private void PaperStorm(PlanPoint p,int age,int duration,int count,bool reduced)
        {
            if(reduced || age<0 || age>=duration) return;
            double f=age/(double)Math.Max(1,duration);
            double alpha=Math.Min(1.0,(1.0-f)*1.35);
            for(int k=0;k<count;++k)
            {
                double a=k*(6.283185/count)+((k%5)-2)*.14+f*.55;
                double reach=.45+(1.85+(k%4)*.95)*Math.Pow(f,.68);
                var q=p+PlanPoint.Forward(a)*reach;
                double peak=1.55+(k%5)*.46;
                double h=Math.Max(.06,.22+Math.Sin(f*Math.PI)*peak+Math.Sin(f*7.2+k)*.14*(1-f));
                int tint=k%6==0?0xfecaca:k%6==1?0xfef08a:k%6==2?0xe0f2fe:0xf8fafc;
                g.Push();
                g.Move(V3.At(q,h));
                g.RotateY(a+f*(4.8+(k%3)*2.2));
                g.RotateX(f*(6.4+(k%4)*1.9)+k);
                g.RotateZ(f*(3.7+k*.4));
                if(k%9==0)
                {
                    // Tumbling spilled corporate coffee mug
                    g.Quad(new V3(-.06,.08,.06),new V3(.06,.08,.06),new V3(.06,-.08,.06),new V3(-.06,-.08,.06),0xffffff,alpha);
                    g.Quad(new V3(-.06,.08,-.06),new V3(.06,.08,-.06),new V3(.06,-.08,-.06),new V3(-.06,-.08,-.06),0xdc2626,alpha);
                }
                else
                {
                    // Tumbling A4 office sheet with KPI red header stripe
                    double pw=.13, ph=.17;
                    g.Quad(new V3(-pw,-ph,0),new V3(pw,-ph,0),new V3(pw,ph,0),new V3(-pw,ph,0),tint,alpha);
                    g.Quad(new V3(-pw*.75,ph*.55,.004),new V3(pw*.75,ph*.55,.004),
                        new V3(pw*.75,ph*.76,.004),new V3(-pw*.75,ph*.76,.004),k%3==0?0xdc2626:0x334155,alpha);
                }
                g.Pop();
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
