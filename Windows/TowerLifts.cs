using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private const int DeliveryLight=0xa9ffbf,TravelLight=0xb9edff;
        private const double BellOffset=.366, BellY=2.065, BellZ=2.95;

        private static void TowerLifts(OfficeMesh m,FloorMap map)
        {
            // The gap *between* these two cabins is walkable right up to the
            // window. No filler wall, plant pot or signpost across that gap.
            foreach (var b in map.Blocks)
            {
                if (b.Kind!=BlockKind.LiftWall) continue;
                m.Box(b.Center.X,OfficeLayout.Ceiling*.5,b.Center.Y,b.Width,OfficeLayout.Ceiling,b.Depth,Ink);
            }
            Cab(m,map,map.Delivery,false);
            Cab(m,map,map.BlueLift,true);
            // Keep the recall loudspeaker on the opposite post from the reader.
            var bell=m.Place(map.Delivery.MinX-BellOffset,BellY,BellZ);
            bell.Box(0,.775,-.057,.05,.79,.06,0x96684d);
            bell.Box(.169,.232,-.069,.514,.116,.067,0x354549);
            bell.Kit("PR_Speaker",p=>Is(p,"light_") ? 0x744245 : -1);
            // At the narrowest live opening the actual second door falls past
            // the right edge. Hang the blue direction flag above the west aisle.
            Wayfinder(m.Place(9.26,0,4.64),true);
            Wayfinder(m.Place(20.37,0,4.64),false);
        }

        private static void TickMark(OfficeMesh m,double scale,int color)
        {
            var t=m.Scale(scale,scale,scale);
            t.Place(-.258,-.119,0).Tilt(-.79).Panel(0,0,0,.574,.203,color);
            t.Place(.174,.035,0).Tilt(.79).Panel(0,0,0,1.006,.203,color);
        }

        private static void UpDown(OfficeMesh m,double scale,int tint)
        {
            var t=m.Scale(scale,scale,scale);
            Up(t.Place(-.28,.116,0),.55,tint);
            t.Panel(-.28,-.189,0,.22,.394,tint);
            Up(t.Place(.28,-.116,0).Tilt(Math.PI),.55,tint);
            t.Panel(.28,.189,0,.22,.394,tint);
        }

        private static void Wayfinder(OfficeMesh t,bool blue)
        {
            int light=blue ? TravelLight : DeliveryLight;
            int baseTone=blue ? 0x126dc4 : 0x0b875a;
            for (int s=-1;s<=1;s+=2)
            {
                t.Box(.794*s,3.012,0,.031,.376,.032,Ink);
                t.Box(.794*s,2.994,0,.088,.085,.098,0xc99c67);
            }
            t.SoftBox(0,2.691,0,2.278,.577,.118,Ink,.052);
            for (int s=-1;s<=1;s+=2)
            {
                var face=t.Place(0,2.691,s*.061,s<0?Math.PI:0);
                double dir=blue ? s : -s;
                face.Panel(0,0,0,2.205,.514,baseTone,blue?0x143c83:0x15474b);
                face.Panel(0,.239,.002,2.184,.021,light);
                face.Panel(0,-.238,.003,2.184,.017,light);
                var icon=face.Place(-.782*dir,0,.006);
                if (blue) UpDown(icon,.39,0xffffff);
                else TickMark(icon,.351,0xffffff);
                Up(face.Place(.79*dir,0,.007).Tilt(-dir*Math.PI/2),.342,0xffffff);
                face.Panel(.628*dir,0,.007,.166,.134,0xffffff);
            }
        }

        private static void Cab(OfficeMesh m,FloorMap map,FloorBlock zone,bool blue)
        {
            double x=zone.Center.X,w=zone.Width,half=w*.5;
            double front=zone.MaxY,back=zone.MinY;
            foreach (var b in map.Blocks)
                if (b.Kind==BlockKind.LiftWall && Math.Abs(b.MaxX-zone.MinX)<.001) front=b.MaxY;
                else if (b.Kind==BlockKind.LiftWall && Math.Abs(b.Center.X-x)<.001) back=b.MaxY;
            double length=front-back;
            int light=blue ? TravelLight : DeliveryLight;
            int pale=blue ? 0xf0fbff : 0xf5ffd9;
            int mid=blue ? 0x208bfa : 0x23be78;
            int bright=blue ? 0x90dfff : 0x86ffbe;
            int deep=blue ? 0x183e89 : 0x106347;
            int trim=blue ? 0x5587b2 : 0x438075;
            var t=m.Place(x,0,front);
            // Brushed rear wall, contrasting seams, foot guard, continuous
            // handrail and a call display seen even from inside the cabin.
            var rear=t.Place(0,0,-length+.012);
            rear.Panel(0,1.304,0,w,2.607,bright,deep);
            rear.Panel(0,.125,.006,w,.228,mid,Ink);
            rear.Panel(0,2.435,.008,w,.04,light);
            for (int s=-1;s<=1;s+=2)
            {
                rear.Panel(s*w*.277,1.307,.008,.021,2.245,mid,Ink);
                rear.Panel(s*w*.277+.018,1.307,.009,.012,2.245,pale,mid);
                rear.Box(s*(half-.24),.934,.046,.078,.073,.105,Ink);
            }
            rear.Rod(new V3(-half+.08,.933,.096),new V3(half-.08,.933,.096),.033,0xfee3be,8);
            rear.Panel(0,.939,.133,w-.178,.016,0xffefb5);
            rear.SoftBox(0,1.727,.031,blue?1.652:1.074,.607,.059,deep,.044);
            rear.Panel(0,1.72,.064,blue?1.57:1.007,.522,Ink,deep);
            if (!blue) TickMark(rear.Place(0,1.729,.07),.521,pale);
            else UpDown(rear.Place(-.53,1.72,.071),.389,pale);
            // Ceiling light wells and the bronze / aluminium reveal.
            t.Box(0,2.834,-length*.5,w+.37,.649,length-.015,trim);
            t.Tile(0,2.504,-length*.5,w,length,Ink,0x1e4950);
            for (int j=0;j<3;j++)
            for (int k=-1;k<=1;k++)
            {
                double d=-length*(j+.5)/3, px=k*w*.303;
                t.Tile(px,2.501,d,w*.18,.515,mid);
                t.Tile(px,2.495,d,w*.154,.461,pale,light);
            }
            for (int s=-1;s<=1;s+=2)
            {
                var side=t.Place(s*(half-.005),0,-length*.5,-s*Math.PI*.5);
                side.Panel(0,1.262,0,length,2.524,mid,deep);
                side.Panel(0,.097,.005,length,.194,trim,Ink);
                side.Panel(0,2.42,.006,length,.027,light);
                for (int i=-1;i<=1;i++)
                    side.Panel(i*length*.274,1.301,.008,.019,2.227,bright,deep);
                side.Rod(new V3(-length*.5+.15,.93,.079),new V3(length*.5-.15,.93,.079),.031,0xcad3ca,8);
                side.Panel(0,.935,.112,length-.31,.013,pale);
                for (int k=-1;k<=1;k++) side.Box(k*.971,.927,.042,.044,.058,.081,Ink);
                // Seen from the parallel walk and from the narrow central gap.
                var outer=t.Place(s*(half+.204),0,-length*.5,s*Math.PI*.5);
                outer.Panel(0,1.603,0,length,3.19,Ink,trim);
                outer.Panel(0,.17,.004,length,.34,trim,Ink);
                outer.Panel(0,1.756,.006,length,.86,mid,deep);
                outer.Panel(0,2.15,.011,length,.044,light);
                outer.Panel(0,1.325,.011,length,.018,light);
                for (int j=-1;j<=1;j++)
                {
                    if (j==0) continue;
                    outer.Box(j*1.245,1.578,.014,.028,3.143,.029,0xd0b899);
                }
                if (blue) UpDown(outer.Place(-.714,1.744,.016),.55,pale);
                else TickMark(outer.Place(-.714,1.744,.016),.54,pale);
                var post=t.Place(s*(half+.1),0,.014);
                post.Box(0,1.263,0,.202,2.526,.072,0xb4a898);
                int[] bands=blue ? new[]{0x7283a2,0xaed8fc,0x4c719d,0xc3e5ff,0xffe6c1,0x6393c3} :
                    new[]{0x9a5c43,0xffc96f,0x91554c,0xffad59,0xfff3bd,0x9c5e47};
                double[] edges={0,.67,1.27,1.58,1.80,2.559};
                for (int i=1;i<edges.Length;i++)
                    post.Panel(0,(edges[i]+edges[i-1])*.5,.04,.194,edges[i]-edges[i-1],bands[i],bands[i-1]);
                post.Panel(-s*.082,1.271,.045,.041,2.542,light,bright);
                post.Panel(s*.083,1.271,.045,.013,2.542,pale);
                post.Box(0,.094,.049,.21,.188,.056,Ink);
            }
            var fascia=t.Place(0,2.798,.046);
            fascia.Box(0,0,-.027,w+.428,.662,.169,deep);
            fascia.Panel(0,0,.064,w+.37,.609,mid,deep);
            fascia.Panel(0,.282,.069,w+.352,.043,light);
            fascia.Panel(0,-.281,.069,w+.352,.035,light);
            if (blue) UpDown(fascia.Place(-.717,0,.075),.517,pale);
            else TickMark(fascia.Place(-.681,.019,.075),.481,pale);
            var reader=t.Place(half+.097,1.438,.095);
            reader.SoftBox(0,0,0,.318,.611,.125,0x132c40);
            reader.Panel(0,.056,.066,.284,.421,deep,Ink);
            reader.Panel(0,.255,.07,.232,.021,light);
            reader.Panel(0,-.268,.07,.219,.034,bright);
            reader.Panel(0,-.125,.071,.165,.026,mid);
            if (blue) reader.Panel(0,-.174,.07,.22,.022,0x384759);

            // True entry apron. Keep the blue mat flush so an empty trolley
            // and its caster shadows sit at the ordinary floor height.
            double y=blue?.002:.024;
            double z=zone.Center.Y;
            m.Tile(x,y,z,w,zone.Depth,light,bright);
            m.Tile(x,y+.001,z,w-.132,zone.Depth-.142,deep,mid);
            m.Tile(x,y+.002,zone.MaxY-.073,w-.034,.069,pale);
            if (!blue)
            {
                m.Tile(x,y+.002,z+.49,.28,1.153,pale);
                m.Tri(new V3(x-.545,y+.002,z-.063),new V3(x+.545,y+.002,z-.063),
                    new V3(x,y+.002,z-.73),pale);
            }
            else
            {
                for (int i=-1;i<=1;i+=2)
                    for (int k=-2;k<=2;k++)
                        m.Tile(x+i*1.193,y+.002,z+.462*k,.093,.259,pale);
                for (int s=-1;s<=1;s+=2)
                {
                    double cx=x+s*.32;
                    m.Tile(cx,y+.002,z-s*.129,.161,.87,pale);
                    m.Tri(new V3(cx-.288,y+.002,z+s*.294),new V3(cx+.288,y+.002,z+s*.294),
                        new V3(cx,y+.002,z+s*.69),pale);
                }
            }
        }

        private void TowerSigns(FloorMap map,TowerState tower,int floor,Snapshot state)
        {
            int count=Math.Max(1,tower.FloorCount);
            int next=(floor+1)%count;
            string dest=tower.Visited(next)?DepartmentArt.For(tower.Number(next)).Code:"?";
            dest+=" · "+tower.Remaining(next);
            for (int i=0;i<2;i++)
            {
                bool blue=i==1;
                var area=blue?map.BlueLift:map.Delivery;
                string name=blue?Loc.T("LIFT","换楼"):Loc.T("CLOCK OUT","下班打卡");
                double x=area.Center.X,z=blue?map.BlueLift.MaxY:3.01;
                Plaque(name,x+(blue?.215:.33),2.806,z+.126,blue?.48:.40,0xffffef,0,blue?1.72:1.52);
                Plaque(blue?"F":"E",area.MaxX+.097,1.516,z+.172,.385,0xffffff);
                for (int s=-1;s<=1;s+=2)
                    Plaque(name,x+s*(area.Width*.5+.224),1.747,z*.5,.48,
                        0xffffff,s*Math.PI*.5,1.68);
                double at=blue?9.26:20.37;
                Plaque(name,at,2.702,4.711,.42,0xffffff,0,1.55);
                Plaque(name,at,2.702,4.569,.42,0xffffff,Math.PI,1.55);
            }
            Plaque(dest,map.BlueLift.Center.X+.225,1.732,.191,.32,0xeaffff,0,1.04);
            Plaque(Loc.T("BADGE","刷卡"),map.Delivery.MaxX+.097,1.251,3.182,.12,0xffefbd);
            // Iconic domestic Fortune-500 glowing red-amber overhead LED slogan & clock banner.
            bool urgent=state!=null && state.Remaining<=30*Round.TicksPerSecond;
            string clock=state!=null ? Loc.CorporateClockShort(state.Remaining) : "17:57";
            string ticker=urgent
                ? clock+" · "+Loc.T("18:00 OVERTIME LOCKDOWN!","18:00 即将锁死下班电梯！")
                : Loc.T("FRI ","周五 ")+clock+" · "+Loc.FloorSlogan(map.Number);
            int tickerTint=urgent ? 0xff5e52 : 0xffcf6e;
            Plaque(ticker,14.4,2.85,5.936,.185,tickerTint,0,2.60);
            Plaque(ticker,14.4,2.85,5.792,.185,tickerTint,Math.PI,2.60);
            // Flanking domestic Fortune-500 corporate propaganda posters on the south annex back wall.
            double px=map.Annex.HiddenDoor.X, py=map.Annex.HiddenDoor.Y+6.79;
            Plaque(Loc.T("SYNERGY · ALIGN · 996","赋能 · 抓手 · 闭环 · 落地"),px+3.48,2.32,py,.18,0xffe28a,Math.PI,1.80);
            Plaque(Loc.T("8PM SUPPER · 9PM TAXI","20点夜宵 · 21点免打车"),px-3.48,2.32,py,.18,0xff9982,Math.PI,1.80);
        }

        private void TowerFeedback(Snapshot state,OfficeEffects fx,int floor,bool reduced)
        {
            var target=fx.Tower.Map(floor).Delivery;
            double x=target.Center.X;
            int lane=0;
            foreach (var item in state.Progress)
            {
                if (item.Value<=0 || item.Value>=Round.DeliveryTicks || fx.Tower.FloorOf(item.Key)!=floor) continue;
                double amount=item.Value/(double)Round.DeliveryTicks;
                double y=2.308-lane*.15;
                g.Box(x,y,.176,1.73,.112,.037,Ink);
                g.Box(x-.842+.842*amount,y,.203,1.684*amount,.083,.01,0xdaff89);
                double z=target.MaxY-.123-lane*.135;
                GroundRect(target.MinX+.062,z,target.Width-.124,.102,Ink,1,.028);
                GroundRect(target.MinX+.065,z,(target.Width-.13)*amount,.094,0xe8ff91,1,.03);
                ++lane;
            }
            var stamp=fx.Latest(Cue.Delivered,floor);
            if (stamp.DeliveredCount>0)
            {
                double glow=reduced?.7:Math.Max(0,1-(fx.Tick-stamp.Tick)/40.0);
                Halo(x,1.746,.174,1.047,.791,0x99ff9e,.58*glow);
                g.Shadow(x,.035,2.36,1.415,2.286,0xc7ff8b,.72*glow);
                if (glow>.2)
                    Plaque(Loc.T("BADGE OUT OK!","刷卡下班！"),x,2.24,3.12,.22,0xaaffc8,0,1.55);
            }
            if (fx.IncidentFloor==floor && fx.Incident.Hazard=="M" && fx.Incident.Phase==IncidentPhase.Warning)
            {
                double pulse=reduced?.8:.76+.22*Math.Cos(fx.Tick*.122);
                double sx=target.MinX-BellOffset;
                Halo(sx,BellY+.205,BellZ+.164,.46,.39,0xff3727,.51*pulse);
                Halo(sx+.191,BellY+.30,BellZ+.168,.196,.206,0xff3a2f,pulse);
                g.Box(sx+.191,BellY+.30,BellZ+.179,.087,.047,.018,0xffd197);
                for (int i=0;i<3;i++)
                {
                    double edge=sx-.366-.087*i,dy=.068+.03*i;
                    g.Rod(new V3(edge,BellY+.20-dy,BellZ),new V3(edge,BellY+.20+dy,BellZ),
                        .023,0xff5943,pulse);
                }
            }
            if (fx.Showdown!=null && fx.Showdown.SliceMode && floor==0)
                DrawSliceElevatorDoors(fx.Tower.Map(floor),fx.Showdown.Slice,fx.Tick,reduced);
        }

        // Animated twin brushed-steel 3D sliding doors + overhead LED status bar on the Green Exit!
        private void DrawSliceElevatorDoors(FloorMap map,SliceState slice,int tick,bool reduced)
        {
            var zone=map.Delivery;
            double cx=zone.Center.X;
            double half=zone.Width*.5; // 1.05m per side
            double frontZ=3.01;
            double open=Math.Max(0,Math.Min(1,slice.DoorOpen));
            double leafW=half*(1.0-open*0.92);
            double doorH=2.48;

            // Twin sliding brushed-emerald metallic leaves
            if(leafW>0.04)
            {
                int leafCol=slice.DoorState==2?0x26444a:slice.DoorState==1?0x295952:0x1f6e59;
                int seamCol=slice.DoorState==2?0xff4747:slice.DoorState==1?0xffc438:0x5ef5b8;
                for(int s=-1;s<=1;s+=2)
                {
                    double edgeX=cx+s*half;
                    double leafCx=edgeX-s*(leafW*.5);
                    g.Box(leafCx,doorH*.5,frontZ,leafW,doorH,.09,leafCol);
                    // Bright metallic leading edge trim
                    double innerX=edgeX-s*(leafW-.025);
                    g.Box(innerX,doorH*.5,frontZ+.048,.045,doorH-.04,.025,seamCol);
                    // Mid-height glass vision slit + safety bumper stripe
                    if(leafW>0.26)
                    {
                        g.Box(leafCx,1.58,frontZ+.048,leafW*.62,.54,.018,0x0c1e28);
                        g.Box(leafCx,.84,frontZ+.048,leafW*.86,.10,.018,slice.DoorState==2?0xd93838:0xffcf40);
                    }
                }
            }

            // Overhead glowing diegetic LED status light bar right below the elevator fascia!
            bool blink=!reduced && ((tick/6)%2==0);
            int ledCol=slice.DoorState==0?0x34d399:
                slice.DoorState==1?(blink?0xff4d38:0xffca3a):
                slice.DoorCalling?(blink?0xfacc15:0xff9e2c):0xef4444;
            g.Box(cx,2.50,frontZ+.095,zone.Width+.16,.09,.04,ledCol);
            // Glowing door-threshold light strip on floor apron
            GroundRect(zone.MinX+.04,frontZ+.02,zone.Width-.08,.11,ledCol,
                slice.DoorState==1?(blink?.96:.45):.88,.029);
            // Subtle Call Button glow on the badge reader post when doors are Closed!
            if(slice.DoorState==2)
            {
                double btnX=zone.MaxX+.097;
                g.Box(btnX,1.35,frontZ+.165,.18,.18,.04,slice.DoorCalling?0x34d399:(blink?0xfacc15:0xff9428));
            }
        }
    }
}
