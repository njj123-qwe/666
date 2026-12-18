using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private static void TowerShell(OfficeMesh m,FloorMap map)
        {
            double left=map.MinX,right=map.MaxX,north=map.MinY,south=map.MaxY;
            double midX=(left+right)*.5;
            // Recess the north curtain wall behind the back of the two cabins.
            // Extend both sill and floor so there is no slit along the skirting.
            Glass(m.Place(left,0,north-.174),map.Width,(int)map.Width/2,false);
            m.Box(midX,.204,north-.095,map.Width,.407,.196,0xb79176);
            m.Box(midX,.434,north-.067,map.Width,.061,.163,0xffcd93);
            m.Box(midX,.08,north-.018,map.Width,.153,.083,0x443949);
            m.Box(midX,3.102,north-.07,map.Width,.207,.19,0x61565a);
            for (int s=-1;s<=1;s+=2)
                m.Box(s<0?left:right,1.598,north-.071,.233,3.196,.234,0x846253);
            Glass(m.Place(right,0,south,Math.PI),map.Width,(int)map.Width/2,false);
            Glass(m.Place(left,0,south,Math.PI*.5),map.Depth,(int)map.Depth/2,true);
            Glass(m.Place(right,0,north,-Math.PI*.5),map.Depth,(int)map.Depth/2,false);
            double h=OfficeLayout.Ceiling;
            // Cold, high-pressure Fortune-500 skyscraper exposed steel ceiling with sterile fluorescent light runs.
            for (double x=left;x<right;x+=4)
            {
                double d=x-left;
                int a=OfficeMesh.Mix(0x7c554d,0x1e2c38,Math.Min(1,d*.081));
                int b=OfficeMesh.Mix(0x7c554d,0x1e2c38,Math.Min(1,(d+4)*.081));
                m.Quad(new V3(x,h,north),new V3(x+4,h,north),new V3(x+4,h,south),
                    new V3(x,h,south),a,b,b,a);
                double start=x>=8 && x<=20 ? 5.86 : north;
                double length=south-start,center=(start+south)*.5;
                m.Box(x,h-.087,center,.174,.174,length,0x4c5c6b);
                m.Box(x,h-.176,center,.211,.041,length,0x7e8c96);
                m.Box(x+2,h-.029,center,.048,.048,length,0x5e6973);
                if (d%8!=0) continue;
                // Industrial red fire-sprinkler pipe running overhead across every bay
                m.Rod(new V3(x+.233,3.073,start),new V3(x+.233,3.073,south),.051,0xb0302c,8);
                for (double z=start+1;z<south;z+=4)
                    m.Box(x+.233,3.092,z,.118,.181,.052,0x919ba3);
            }
            m.Box(14,3.105,5.864,12.67,.184,.131,0x556470);
            // Iconic domestic Fortune-500 glowing red-trimmed LED propaganda & KPI clock board above the main lobby.
            var ticker=m.Place(14.4,2.85,5.864);
            for (int s=-1;s<=1;s+=2)
                ticker.Box(s*1.08,.18,0,.036,.24,.036,0x1c2733);
            ticker.SoftBox(0,0,0,2.86,.36,.11,0x121922,.025);
            for (int s=-1;s<=1;s+=2)
            {
                var face=ticker.Place(0,0,s*.058,s<0?Math.PI:0);
                face.Panel(0,0,0,2.76,.28,0x0c0a0e,0x1a0e12);
                face.Panel(0,.132,.003,2.74,.026,0xe62e2e);
                face.Panel(0,-.132,.003,2.74,.022,0xf59e0b);
            }
            for (double z=north;z<south;z+=2)
            {
                m.Box(midX,z<6?3.14:3.047,z,map.Width,.072,.062,0x6e7880);
                if ((z-north)%8==0)
                    m.Box(midX,3.114,z+.235,map.Width,.119,.311,0x455360);
            }
            for (double x=left+2;x<right;x+=4)
            for (double z=north+2;z<south;z+=4)
            {
                if (z<6.2 && x>9 && x<20) continue;
                var lamp=m.Place(x,0,z);
                // Cold sterile white-blue office fluorescent tubes contrasting starkly against Friday dusk sunset outside.
                int trim=x<1?0xf2ae6b:0x8ad8f0;
                for (int s=-1;s<=1;s+=2)
                {
                    lamp.Box(0,3.058,s*.622,.036,.265,.036,0x7d8994);
                    lamp.Box(0,2.911,s*.797,.29,.109,.056,0x1f2b36);
                }
                lamp.Box(0,2.921,0,.276,.099,1.552,0x556b78);
                lamp.Tile(0,2.867,0,.26,1.534,trim);
                lamp.Tile(0,2.864,0,.208,1.497,x<1?0xfff0c4:0xd8f4ff,0xf0fbff);
            }
            // High-pressure corporate efficiency corridor stripes (amber warning + crisp steel trim).
            for (int s=-1;s<=1;s+=2)
            {
                double x=map.Delivery.Center.X+s*1.451;
                m.Tile(x,.003,8.843,.098,11.115,0xf5a623,0xd97d18);
                m.Tile(x+s*.033,.004,8.843,.020,11.115,0xffe299,0xf5b842);
                m.Tile(x,.003,14.54,.098,.144,0xd92e2e);
                m.Tile(x,.003,14.812,.098,.144,0xf5a623);
            }
        }

        // Open-air 50F Chairman Rooftop Helipad: zero ceiling, midnight CBD skyscraper ring,
        // aviation parapet rails, corner red warning beacons, and giant yellow-white "H" pad!
        private static void RooftopShell(OfficeMesh m,FloorMap map)
        {
            double left=map.MinX,right=map.MaxX,north=map.MinY,south=map.MaxY;
            double midX=(left+right)*.5, midZ=(north+south)*.5;
            // Low rooftop concrete parapet curb + steel aviation safety rails on all 4 edges
            m.Box(midX,.44,north-.14,map.Width,.88,.24,0x273549);
            m.Box(midX,.90,north-.14,map.Width,.08,.28,0xf59e0b);
            m.Box(midX,.44,south+.12,map.Width,.88,.24,0x273549);
            m.Box(midX,.90,south+.12,map.Width,.08,.28,0xf59e0b);
            m.Box(left-.12,.44,midZ,.24,.88,map.Depth,0x273549);
            m.Box(left-.12,.90,midZ,.28,.08,map.Depth,0xf59e0b);
            m.Box(right+.12,.44,midZ,.24,.88,map.Depth,0x273549);
            m.Box(right+.12,.90,midZ,.28,.08,map.Depth,0xf59e0b);
            // Slim rooftop safety railing bars above concrete parapet (leaves skyline wide open!)
            for (double y=1.22; y<=1.62; y+=.38)
            {
                m.Box(midX,y,north-.14,map.Width,.04,.04,0x64748b);
                m.Box(midX,y,south+.12,map.Width,.04,.04,0x64748b);
                m.Box(left-.12,y,midZ,.04,.04,map.Depth,0x64748b);
                m.Box(right+.12,y,midZ,.04,.04,map.Depth,0x64748b);
            }
            // 4 Corner Rooftop Floodlight & Red Aviation Obstruction Towers
            double[] cx={left+.2,right-.2};
            double[] cz={north+.2,south-.2};
            foreach (double x in cx)
            foreach (double z in cz)
            {
                m.Box(x,1.65,z,.22,3.30,.22,0x1e293b);
                m.Box(x,3.38,z,.30,.24,.30,0xff2438);
                m.Box(x,2.95,z,.46,.14,.46,0xf59e0b);
            }
            // Lift core roof cap & glowing red-trimmed LED propaganda gantry (open sky behind!)
            m.Box(14,3.16,2.95,12.8,.22,6.0,0x1a2638);
            m.Box(14,3.30,5.88,12.8,.08,.18,0xf59e0b);
            var ticker=m.Place(14.4,2.85,5.864);
            for (int s=-1;s<=1;s+=2)
                ticker.Box(s*1.08,.18,0,.036,.24,.036,0x1c2733);
            ticker.SoftBox(0,0,0,2.86,.36,.11,0x121922,.025);
            for (int s=-1;s<=1;s+=2)
            {
                var face=ticker.Place(0,0,s*.058,s<0?Math.PI:0);
                face.Panel(0,0,0,2.76,.28,0x0c0a0e,0x1a0e12);
                face.Panel(0,.132,.003,2.74,.026,0xe62e2e);
                face.Panel(0,-.132,.003,2.74,.022,0xf59e0b);
            }
            // Giant yellow-white Helipad "H" markings painted right across the rooftop center!
            double hx=12.0, hz=14.8;
            m.Tile(hx-2.2,.005,hz,.48,5.6,0xfacc15,0xfef08a);
            m.Tile(hx+2.2,.005,hz,.48,5.6,0xfacc15,0xfef08a);
            m.Tile(hx,.005,hz,4.8,.48,0xfacc15,0xfef08a);
            for (int s=-1;s<=1;s+=2)
            {
                m.Tile(hx,.004,hz+s*3.75,7.2,.32,0xf8fafc);
                m.Tile(hx+s*3.75,.004,hz,.32,7.2,0xf8fafc);
            }
            // 360-degree Midnight Starry Sky Dome + Glowing Moon (radius 96m, well inside View.Far=180m)
            // Ensures zero uncovered clear pixels from every angle while framing the neon CBD skyline!
            double skyR=96.0, skyTop=74.0, skyBot=-24.0;
            int[] skyCols={0x060b16, 0x162447, 0x0d1b38, 0x070f24, 0x040814};
            double[] skyH={skyBot, 0.0, 14.0, 38.0, skyTop};
            for (int i=0;i<48;++i)
            {
                double a=i*(Math.PI*2/48), b=(i+1)*(Math.PI*2/48);
                double ax=midX-Math.Sin(a)*skyR, az=midZ-Math.Cos(a)*skyR;
                double bx=midX-Math.Sin(b)*skyR, bz=midZ-Math.Cos(b)*skyR;
                for (int k=1;k<skyH.Length;++k)
                    m.Quad(new V3(ax,skyH[k],az),new V3(bx,skyH[k],bz),
                        new V3(bx,skyH[k-1],bz),new V3(ax,skyH[k-1],az),
                        skyCols[k],skyCols[k],skyCols[k-1],skyCols[k-1]);
                m.Tri(new V3(ax,skyTop,az),new V3(bx,skyTop,bz),new V3(midX,skyTop,midZ),skyCols[4]);
                m.Tri(new V3(ax,skyBot,az),new V3(bx,skyBot,bz),new V3(midX,skyBot,midZ),skyCols[0]);
            }
            // Subtle crisp night stars + glowing golden-ivory full moon high over the south skyline
            var starRng=new Random(5050);
            for (int i=0;i<64;++i)
            {
                double sa=starRng.NextDouble()*Math.PI*2;
                double sy=22.0+starRng.NextDouble()*44.0;
                double sx=midX-Math.Sin(sa)*(skyR-2.0), sz=midZ-Math.Cos(sa)*(skyR-2.0);
                var sp=m.Place(sx,sy,sz,sa);
                double szStar=.26+starRng.NextDouble()*.28;
                int sCol=i%5==0?0xfef08a:i%3==0?0xbae6fd:0xf8fafc;
                sp.Panel(0,0,0,szStar,szStar,sCol);
            }
            var moon=m.Place(midX-Math.Sin(3.52)*(skyR-3.0),36.0,midZ-Math.Cos(3.52)*(skyR-3.0),3.52);
            moon.Disk(0,0,0,4.2,4.2,0xfff3c4,28);
            moon.Disk(0,0,.06,3.5,3.5,0xfffbeb,28);
            // 360-degree towering midnight Fortune-500 neon CBD skyline encircling the 50F rooftop!
            for (int i=0;i<24;++i)
            {
                double ang=i*(Math.PI*2/24)+.12;
                double dist=50.0+(i%3)*11.0;
                double tx=midX+Math.Cos(ang)*dist;
                double tz=midZ+Math.Sin(ang)*dist;
                double tw=6.4+(i%4)*2.5;
                double td=6.4+((i+2)%3)*2.3;
                double th=19.0+(i%5)*6.5;
                int bodyCol=i%2==0?0x0b1529:0x101d35;
                int winCol=i%4==0?0xf59e0b:i%4==1?0x38bdf8:i%4==2?0xffd166:0xef4444;
                m.Box(tx,th*.5-14,tz,tw,th+28,td,bodyCol);
                // Crisp midnight overtime office floor bands wrapping the distant skyscraper towers
                for (double wy=2.2; wy<th-1.8; wy+=2.6)
                {
                    if (((int)wy+i)%3==0) continue;
                    m.Box(tx,wy,tz,tw+.10,.36,td+.10,winCol);
                }
                // Skyscraper crown logo band + red aviation spire
                m.Box(tx,th-.5,tz,tw+.16,.55,td+.16,i%3==0?0xff2438:0xf59e0b);
                if (i%2==0)
                {
                    m.Rod(new V3(tx,th,tz),new V3(tx,th+5.6,tz),.14,0x64748b,6);
                    m.Box(tx,th+5.8,tz,.48,.48,.48,0xff2438);
                }
            }
        }

        private void RooftopGlow(FloorMap map)
        {
            GL.glBlendFunc(0x0302,1);
            // Glowing green & blue elevator portals + corner aviation warning glows + helipad perimeter lights!
            for (int i=0;i<2;++i)
            {
                var door=i==0?map.Delivery:map.BlueLift;
                double x=door.Center.X,z=i==0?3.01:door.MaxY;
                int tint=i==0 ? 0x54f8a0 : 0x49b6ff;
                Halo(x,2.801,z+.138,door.Width*.67,.446,tint,.26);
                Halo(x,1.926,.127,door.Width*.65,1.36,tint,.32);
                g.Shadow(x,.034,z,door.Width*.812,2.812,tint,.22);
            }
            double[] cx={map.MinX+.2,map.MaxX-.2};
            double[] cz={map.MinY+.2,map.MaxY-.2};
            foreach (double x in cx)
            foreach (double z in cz)
                Halo(x,3.45,z,.85,.85,0xff2438,.45);
            for (int k=0;k<8;++k)
            {
                double a=k*Math.PI/4;
                g.Shadow(12.0+Math.Cos(a)*4.4,.04,14.8+Math.Sin(a)*4.4,.42,.42,0xfacc15,.52);
            }
            GL.glBlendFunc(0x0302,0x0303);
        }

        private void TowerGlow(FloorMap map)
        {
            GlassGlints(map.MinX,map.MaxY,Math.PI*.5,(int)map.Depth/2,true);
            GlassGlints(map.MaxX,map.MinY,-Math.PI*.5,(int)map.Depth/2,false);
            GlassGlints(map.MinX,map.MinY-.174,0,(int)map.Width/2,false);
            GlassGlints(map.MaxX,map.MaxY,Math.PI,(int)map.Width/2,false);
            GL.glBlendFunc(0x0302,1);
            for (double x=map.MinX+2;x<map.MaxX;x+=4)
            for (double z=map.MinY+2;z<map.MaxY;z+=4)
            {
                if (z<6.2 && x>9 && x<20) continue;
                int glow=x<1 ? 0xffae5c : 0x7adcf0;
                g.Shadow(x,2.854,z,.682,1.279,glow,.21);
                g.Shadow(x,3.041,z,1.478,1.932,glow,.14);
                g.Shadow(x,.006,z,1.687,2.162,glow,.082);
            }
            for (int i=0;i<2;++i)
            {
                var door=i==0?map.Delivery:map.BlueLift;
                double x=door.Center.X,z=i==0?3.01:door.MaxY;
                int tint=i==0 ? 0x54f8a0 : 0x49b6ff;
                Halo(x,2.801,z+.138,door.Width*.67,.446,tint,.22);
                Halo(x,1.926,.127,door.Width*.65,1.36,tint,.29);
                g.Shadow(x,.034,z,door.Width*.812,2.812,tint,.171);
                g.Shadow(x,.014,z+1.125,door.Width*.744,2.871,tint,.15);
                for (int s=-1;s<=1;s+=2)
                {
                    double at=x+s*(door.Width*.5+.013);
                    Halo(at,1.41,z+.066,.235,1.582,tint,.48);
                    g.Shadow(at,.019,z+.302,.457,1.817,i==0?0xffad5c:0x68c8ff,.35);
                }
            }
            GL.glBlendFunc(0x0302,0x0303);
        }

        private void TowerFurniture(OfficeFurniture furniture,TowerLighting light,FloorMap map)
        {
            var art=DepartmentArt.For(map.Number);
            int seed=map.Number;
            var landing=DepartmentArt.FacingLift(map);
            furniture.Bake(g,light,m=>art.Canopy(m,landing));
            furniture.Bake(g,light,m=>AnnexTrim(m,map,art.Color));
            foreach(var block in map.Blocks)
            {
                if(block.Kind==BlockKind.Wall || block.Kind==BlockKind.LiftWall) continue;
                int index=++seed;
                furniture.Bake(g,light,m=>Furnish(m,map,art,landing,block,index));
            }
        }

        private static void Furnish(OfficeMesh m,FloorMap map,DepartmentArt art,
            FloorBlock landing,FloorBlock b,int seed)
        {
            int color=art.Color;
            bool across=b.Width>=b.Depth;
            double yaw=across ? (b.Center.Y>14?Math.PI:0) : (b.Center.X<12?1:-1)*Math.PI*.5;
            double width=across?b.Width:b.Depth,depth=across?b.Depth:b.Width;
            var t=m.Place(b.Center.X,0,b.Center.Y,yaw);
            switch (b.Kind)
            {
                case BlockKind.Archive:
                    if(map.Number==50) HelipadCargoBank(t,width,depth,b.Height,seed);
                    else FilingWall(t,width,depth,b.Height,color);
                    break;
                case BlockKind.Crate:
                    if(map.Number==50) HelipadCargoBank(t,width,depth,b.Height,seed+7);
                    else StackFreight(t,width,depth,b.Height,color);
                    break;
                case BlockKind.Cabinet:
                    if(map.Number==50) HelipadGearBank(t,width,depth,b.Height,seed);
                    else WallStorage(t,width,depth,b.Height,color,seed);
                    break;
                case BlockKind.Partition:
                    if(map.Number==1) art.ParkingBarrier(t,width,depth);
                    else if(map.Number==3) art.FoodHall(t,width,depth);
                    else if(map.Number==8) art.ParcelLine(t,width,depth);
                    else if(map.Number==23) art.StudioWall(t,width,depth,b.Height);
                    else if(map.Number==28) art.AtriumBridge(t,width,depth);
                    else if(map.Number==38) art.Trellis(t,width,depth);
                    else if(map.Number==50) art.HelipadFence(t,width,depth);
                    else Divider(t,width,depth,b.Height,color,seed,false);
                    break;
                case BlockKind.Stage:
                    if(map.Number==12) art.LinenService(t,width,depth);
                    else if(map.Number==16) art.Dais(t,width,depth);
                    else if(map.Number==23) art.StudioWall(t,width,depth,b.Height);
                    else if(map.Number==28) art.AtriumBridge(t,width,depth);
                    else Divider(t,width,depth,b.Height,color,seed,true);
                    break;
                case BlockKind.Pod:
                    Lounge(t,width,depth,b.Height,color,seed);
                    break;
                case BlockKind.Counter:
                    if(b.MinY==landing.MinY && b.MinX==landing.MinX && (map.Number==3 || map.Number==8))
                        art.PickupCounter(t,width,depth);
                    else CounterTop(t,width,depth,b.Height,color,seed,map.Number);
                    break;
                case BlockKind.Rack:
                    if(map.Number==50) HelipadCargoBank(t,width,depth,b.Height,seed+13);
                    else Stockroom(t,width,depth,b.Height,color,seed);
                    break;
                case BlockKind.Bench:
                    if (depth>2)
                    {
                        CommonTable(t,width,depth,color,seed);
                        art.DiningLamps(t,width,seed);
                    }
                    else Auditorium(t,width,depth,b.Height,color,seed);
                    break;
                case BlockKind.Meeting:
                    MeetingRoom(t.Scale(width/5.7,1,depth/2.5));
                    break;
                case BlockKind.Workstation:
                    if(map.Number==50) HelipadOpsDesk(t,width,depth,seed);
                    else ConsoleBank(t,width,depth,color,seed);
                    break;
                case BlockKind.Planter:
                    if(map.Number==50) HelipadBeaconPod(t,width,depth,seed);
                    else FlowerBox(t,width,depth,b.Height,color,seed);
                    break;
                case BlockKind.VoidGap:
                    VoidWell(t,width,depth,b.Height,map.Number);
                    break;
                case BlockKind.Landmark:
                    DepartmentArt.Landmark(m,map);
                    break;
                default:
                    ServiceBank(t,width,depth,b.Height,color,seed);
                    break;
            }
        }

        private static void HelipadGearBank(OfficeMesh t,double w,double d,double h,int seed)
        {
            // Rugged rooftop aviation equipment lockers & generator housings (zero indoor plants/drawers!)
            double bodyH=Math.Min(1.22,Math.Max(.78,h));
            int bays=Math.Max(2,(int)Math.Round(w/1.35));
            double span=(w-.08)/bays;
            t.SoftBox(0,.07,0,w-.06,.14,d-.06,0x0f172a,.02);
            t.Box(0,bodyH*.5+.04,0,w-.04,bodyH-.10,d-.06,0x1e293b);
            t.SoftBox(0,bodyH-.02,0,w,.06,d,0x334155,.02);
            // Yellow-black aviation hazard safety band along top front lip
            t.Panel(0,bodyH-.055,d*.5+.002,w-.04,.045,0xf59e0b);
            for (int i=0;i<bays;++i)
            {
                var bay=t.Place((i+.5-bays*.5)*span,0,0);
                int panelCol=(seed+i)%3==0?0x27364c:0x1e2b3d;
                bay.Box(0,bodyH*.5+.02,d*.5-.02,span-.06,bodyH-.24,.04,panelCol);
                // Louvered cooling vents + status LED
                for (int v=0;v<3;++v)
                    bay.Panel(0,.28+v*.13,d*.5+.004,span*.66,.035,0x0f172a);
                bay.Panel(span*.28,bodyH-.20,d*.5+.005,.12,.05,(seed+i)%2==0?0x38bdf8:0xfacc15);
                // Top mounted rugged tool chest or amber aviation marker
                if ((seed+i)%3==0)
                {
                    bay.SoftBox(0,bodyH+.14,0,span*.58,.24,d*.62,0xd97706,.02);
                    bay.Panel(0,bodyH+.14,d*.31+.003,span*.46,.04,0x0f172a);
                }
                else if ((seed+i)%4==1)
                {
                    bay.Rod(new V3(0,bodyH,0),new V3(0,bodyH+.32,0),.026,0x64748b,6);
                    bay.Box(0,bodyH+.35,0,.11,.10,.11,0xff2438);
                }
            }
        }

        private static void HelipadCargoBank(OfficeMesh t,double w,double d,double h,int seed)
        {
            // Heavy riveted steel air-freight containers & aviation fuel drums for 50F rooftop deck
            int cols=Math.Max(1,(int)Math.Round(w/1.45));
            double span=(w-.06)/cols;
            double bh=Math.Min(1.55,Math.Max(.95,h));
            t.Box(0,.05,0,w,.10,d,0x0f172a);
            for (int i=0;i<cols;++i)
            {
                var unit=t.Place((i+.5-cols*.5)*span,0,0);
                bool fuel=(seed+i)%3==0 && span>=1.0;
                if (fuel)
                {
                    // Twin industrial aviation fuel drums strapped to pallet
                    unit.Box(0,.10,0,span-.08,.12,d-.08,0x334155);
                    for (int s=-1;s<=1;s+=2)
                    {
                        double dx=s*Math.Min(.30,span*.24);
                        unit.Rod(new V3(dx,.16,0),new V3(dx,Math.Min(1.18,bh),0),Math.Min(.26,d*.36),
                            s<0?0xd97706:0x1d4ed8,10);
                        unit.Rod(new V3(dx,.52,0),new V3(dx,.64,0),Math.Min(.27,d*.37),0xfacc15,10);
                    }
                }
                else
                {
                    int col=(seed+i)%2==0?0x263448:0x1f2d3f;
                    unit.SoftBox(0,bh*.5+.04,0,span-.07,bh-.08,d-.06,col,.03);
                    // Corner steel bumpers & high-vis amber cargo band
                    unit.Box(0,bh-.06,0,span-.04,.07,d-.04,0x475569);
                    unit.Panel(0,bh*.55,d*.5-.028,span-.16,.11,0xf59e0b);
                    unit.Panel(0,bh*.55,-(d*.5-.028),span-.16,.11,0xf59e0b);
                    unit.Panel(0,bh*.32,d*.5-.028,span*.48,.05,0x38bdf8);
                }
            }
        }

        private static void HelipadBeaconPod(OfficeMesh t,double w,double d,int seed)
        {
            // Aviation rooftop hazard barrier & twin safety cones (replaces indoor flower boxes on 50F!)
            t.SoftBox(0,.22,0,w-.06,.40,d-.06,0x1e293b,.03);
            t.Panel(0,.24,d*.5-.026,w-.10,.10,0xf59e0b);
            t.Panel(0,.24,-(d*.5-.026),w-.10,.10,0xf59e0b);
            int cones=Math.Max(1,(int)Math.Round(w/1.1));
            for (int i=0;i<cones;++i)
            {
                double cx=(i+.5-cones*.5)*(w*.65/cones);
                t.Rod(new V3(cx,.42,0),new V3(cx,.84,0),.12,0xff5a1f,8);
                t.Rod(new V3(cx,.56,0),new V3(cx,.66,0),.13,0xf8fafc,8);
            }
        }

        private static void HelipadOpsDesk(OfficeMesh t,double w,double d,int seed)
        {
            // Rugged steel flight-ops terminal with radar display & comms antenna
            t.SoftBox(0,.44,0,w-.08,.82,d-.08,0x1e293b,.03);
            t.Box(0,.88,0,w,.07,d,0x334155);
            t.Panel(0,.84,d*.5+.002,w-.06,.04,0xf59e0b);
            t.Box(-.22,1.16,-.06,.62,.42,.08,0x0f172a);
            t.Panel(-.22,1.16,-.018,.54,.34,0x0c4a6e,0x075985);
            t.Panel(-.22,1.16,-.015,.36,.04,0x38bdf8);
            t.Rod(new V3(.35,.90,-.10),new V3(.35,1.62,-.10),.022,0x94a3b8,6);
            t.Box(.35,1.64,-.10,.09,.09,.09,(seed%2==0)?0x34d399:0xff2438);
        }

        private static void VoidWell(OfficeMesh t,double w,double d,double h,int number)
        {
            // Deep recessed glass-atrium / rooftop sky chasm framed by hazard curb & translucent railings.
            int abyss=number==50?0x1b3352:number==28?0x112d40:0x141d26;
            int railCol=number==50?0xffc63d:number==28?0x68f0ff:0xf2a629;
            t.Tile(0,.012,0,w-.16,d-.16,abyss);
            t.Tile(0,.018,0,w-.36,d-.36,0x08131d);
            // Yellow/cyan perimeter curb around the drop edge
            double curb=.10;
            t.Box(0,.07,d*.5-curb*.5,w,.14,curb,0x223242);
            t.Box(0,.07,-d*.5+curb*.5,w,.14,curb,0x223242);
            t.Box(w*.5-curb*.5,.07,0,curb,.14,d-curb*2,0x223242);
            t.Box(-w*.5+curb*.5,.07,0,curb,.14,d-curb*2,0x223242);
            t.Tile(0,.145,d*.5-curb*.5,w-.06,.06,railCol);
            t.Tile(0,.145,-d*.5+curb*.5,w-.06,.06,railCol);
            t.Tile(w*.5-curb*.5,.145,0,.06,d-.06,railCol);
            t.Tile(-w*.5+curb*.5,.145,0,.06,d-.06,railCol);
            // Corner stanchions & safety top rails up to ~1.05m
            double rh=Math.Min(1.08,Math.Max(.88,h));
            for(int sx=-1;sx<=1;sx+=2)
            for(int sz=-1;sz<=1;sz+=2)
                t.Rod(new V3(sx*(w*.5-.06),.12,sz*(d*.5-.06)),new V3(sx*(w*.5-.06),rh,sz*(d*.5-.06)),.032,0x374c5e,8);
            for(int sz=-1;sz<=1;sz+=2)
            {
                t.Rod(new V3(-w*.5+.06,rh,sz*(d*.5-.06)),new V3(w*.5-.06,rh,sz*(d*.5-.06)),.028,railCol,8);
                t.Rod(new V3(-w*.5+.06,rh*.55,sz*(d*.5-.06)),new V3(w*.5-.06,rh*.55,sz*(d*.5-.06)),.018,0x85dce8,6);
            }
            for(int sx=-1;sx<=1;sx+=2)
            {
                t.Rod(new V3(sx*(w*.5-.06),rh,-d*.5+.06),new V3(sx*(w*.5-.06),rh,d*.5-.06),.028,railCol,8);
                t.Rod(new V3(sx*(w*.5-.06),rh*.55,-d*.5+.06),new V3(sx*(w*.5-.06),rh*.55,d*.5-.06),.018,0x85dce8,6);
            }
        }

        private static void Lounge(OfficeMesh t,double w,double d,double h,int color,int seed)
        {
            double back=d*.5;
            int n=Math.Max(1,(int)Math.Round(w/1.53));
            double bay=(w-.08)/n;
            t.SoftBox(0,.098,0,w-.152,.185,d-.167,0x353455,.096);
            t.SoftBox(0,.241,0,w,.163,d,0xe2c6ae,.128);
            t.SoftBox(0,.66,-back+.127,w-.044,h-.254,.233,color,.081);
            t.Panel(0,.193,back+.002,w-.236,.019,0xffc97e);
            for (int i=0;i<n;++i)
            {
                var cot=t.Place((i+.5-n*.5)*bay,0,0);
                DepartmentArt.NightHood(cot,bay-.032,d,h,seed+i);
                int linen=i%2==0?0xc99fa7:0x9389ab;
                cot.SoftBox(0,.388,0,bay-.152,.128,d-.341,0x504863,.131);
                cot.SoftBox(0,.473,.029,bay-.169,.121,d-.384,linen,.118);
                cot.SoftBox(0,.538,d*.157,bay-.115,.144,d*.548,color,.117);
                cot.SoftBox(0,.606,-d*.101,bay-.201,.034,.081,0xffdcca,.034);
                cot.SoftBox(0,.544,d*.378,bay-.1,.149,.061,0xb4a1bf);
                var pillow=cot.Place(.048,.6,-d*.264,(i%2-.5)*.216);
                pillow.SoftBox(0,0,0,bay*.574,.155,d*.251,0xffd6b3,.14);
                pillow.SoftBox(0,.038,0,bay*.556,.126,d*.246,0xffebcc,.115);
                var strip=cot.Place(0,h-.096,-back+.252);
                strip.SoftBox(0,0,0,bay*.758,.072,.118,Ink);
                strip.Panel(0,-.013,.061,bay*.662,.036,0xffdf8d);
                strip.Tile(0,-.038,0,bay*.71,.098,0xffef99);
            }
            for (int i=0;i<=n;++i)
            {
                double x=(i-n*.5)*bay;
                var side=t.Place(x,0,0);
                side.SoftBox(0,h*.5+.086,-d*.118,.113,h-.179,d*.746,0xf5d9c2,.053);
                side.SoftBox(0,.488,0,.126,.391,d-.109,0xc3abc3,.056);
                side.SoftBox(0,.687,.31*d,.116,.057,d*.273,0xf5dcc7,.044);
                side.Panel(0,.52,d*.5-.052,.088,.097,Ink);
                side.Panel(0,.526,d*.5-.049,.043,.029,(seed+i)%3==0?0xff9764:0x8fe6ca);
            }
        }

        private static void WallStorage(OfficeMesh t,double w,double d,double h,int color,int seed)
        {
            double baseH=h>1.3?.836:h;
            int panels=Math.Max(3,(int)Math.Round(w/1.08));
            double span=(w-.096)/panels;
            t.SoftBox(0,.068,0,w-.104,.136,d-.093,Ink);
            t.Box(0,baseH*.5+.021,0,w-.039,baseH-.151,d-.083,0x624f54);
            t.SoftBox(0,baseH-.037,0,w,.074,d,0xffdfb8,.036);
            t.Panel(0,baseH-.072,d*.5+.001,w-.053,.018,0xf6be71);
            for (int i=0;i<panels;i++)
            {
                var bay=t.Place((i+.5-panels*.5)*span,0,0);
                int id=seed+i,tint=id%4==0 ? color : id%3==0 ? 0x597878 : 0xe9c9a6;
                if (i%3==0)
                    for (int j=0;j<3;j++)
                    {
                        double dh=(baseH-.184)/3;
                        Drawer(bay,0,.102+dh*(j+.5),d*.5-.027,span-.016,dh-.011,tint);
                    }
                else for (int s=-1;s<=1;s+=2)
                {
                    var door=bay.Place(s*span*.248,(baseH+.026)*.5,d*.5-.047);
                    door.Box(0,0,0,span*.48,baseH-.199,.044,tint);
                    door.Panel(0,0,.023,span*.471,baseH-.211,
                        OfficeMesh.Mix(tint,Ivory,.135),OfficeMesh.Mix(tint,Ink,.213));
                    door.Box(-s*span*.188,.064,.035,.023,.163,.029,0x45495a);
                    door.Panel(0,.192,.025,.146,.039,0xf2daac);
                }
                if (h>1.3)
                {
                    double rise=(h-baseH)*.5;
                    bay.Box(0,(h+baseH)*.5,-d*.5+.049,span,h-baseH,.058,0x503b47);
                    bay.Box(-span*.5,(h+baseH)*.5,0,.057,h-baseH,d-.027,0xe3b98d);
                    for (int j=0;j<2;j++)
                    {
                        double y=baseH+j*rise;
                        bay.Box(0,y+rise-.022,0,span,.043,d-.033,0xebb78c);
                        var shelf=bay.Place(0,y,0);
                        if ((j+id)%4==0)
                        {
                            shelf.SoftBox(0,rise*.351,-.004,span*.817,rise*.696,d*.78,tint,.023);
                            shelf.Panel(0,rise*.431,d*.39+.002,.217,.063,0xffe6c6);
                            shelf.Panel(0,rise*.421,d*.39+.004,.126,.022,0x6a4846);
                        }
                        else if (rise>.38)
                        {
                            Binders(shelf.Place(-.225,0,0),id);
                            if ((j+id)%3==0) Cup(shelf.Place(.17,0,.035),0xee7141);
                            else Papers(shelf.Place(.157,0,0),id+1);
                        }
                        else
                        {
                            Papers(shelf.Place(-.192,0,0),id);
                            if (j==0) Papers(shelf.Place(.166,0,0),id+1);
                        }
                    }
                }
                else if (i%3!=0)
                {
                    if (i%2==0) Plant(bay.Place(-.171,h,0),.591,id);
                    else Binders(bay.Place(.181,h,0),id);
                    if (i%4==1) Papers(bay.Place(-.216,h,0),id);
                }
            }
            if (h>1.3)
            {
                t.Box((w-.096)*.5,(h+baseH)*.5,0,.057,h-baseH,d-.027,0xe3b98d);
                t.SoftBox(0,h+.016,0,w,.041,d,0xf7cd9e);
            }
        }

        private static void Divider(OfficeMesh t,double w,double d,double h,int tint,int seed,bool stage)
        {
            // Heavy mobile partitions have a high, thin screen on a bank of
            // low lockers. Their ends, wheel housings and top lips show where
            // the blocked path resumes, even when approaching from the side.
            int count=Math.Max(1,(int)Math.Round(w/1.89));
            double step=(w-.12)/count,low=Math.Min(.714,h*.41);
            int edge=OfficeMesh.Mix(tint,Ink,.623);
            t.SoftBox(0,.087,0,w-.069,.151,d-.083,0x343448,.063);
            t.SoftBox(0,low*.5+.058,0,w-.049,low-.131,d-.056,edge,.041);
            t.SoftBox(0,low,0,w,.076,d,0xd7b490,.033);
            double top=h-low-.109;
            for (int i=0;i<count;i++)
            {
                var unit=t.Place((i+.5-count*.5)*step,0,0);
                unit.Box(0,low+top*.5+.043,0,step-.031,top,.158,edge);
                unit.SoftBox(0,h-.031,0,step-.012,.067,.196,Ink);
                for (int s=-1;s<=1;s+=2)
                {
                    var screen=unit.Place(0,low+top*.5+.043,.081*s,s<0?Math.PI:0);
                    screen.Panel(0,0,0,step-.101,top-.041,OfficeMesh.Mix(tint,Ivory,.186),tint);
                    screen.Panel(0,top*.422,.003,step-.153,.023,0xffcf86);
                    if ((i+seed)%3==1 && top>.622)
                    {
                        // High-pressure Fortune-500 "OKR 军令状 / KPI 冲刺作战板" with crimson top banner & red/amber deadline cards
                        var board=screen.Place(0,0,.009);
                        board.Box(0,0,0,step*.72,top*.76,.037,0x253240);
                        board.Panel(0,0,.02,step*.69,top*.72,0xf0f2f5,0xdce2e8);
                        board.Panel(0,top*.295,.022,step*.67,.068,0xc92626);
                        board.Panel(0,top*.295,.024,step*.42,.018,0xffe699);
                        int[] sticky = {0xff6b5c, 0xffd252, 0xf2f4f7, 0xff8c66, 0xffc749, 0xe64538};
                        for (int j=0;j<6;j++)
                        {
                            var memo=board.Place(((j%3)-1)*step*.19,(j<3?.06:-.14),.023+j*.002).Tilt(((j+seed)%5-2)*.045);
                            memo.Panel(0,0,0,.185,.170,sticky[(j+seed)%sticky.Length]);
                            memo.Panel(-.012,.036,.001,.11,.018,0x1d2733);
                            memo.Panel(.006,-.014,.001,.125,.014,0x495866);
                            memo.Disk(0,.070,.004,.012,.012,0xc92020,6);
                        }
                    }
                    else
                    {
                        for (int j=0;j<6;j++)
                            screen.Box((j-2.5)*step*.142,0,.011,.021,top*.724,.018,edge);
                    }
                    var basePanel=unit.Place(0,0,s*(d*.5-.024),s<0?Math.PI:0);
                    basePanel.Panel(0,low*.5+.044,.003,step-.018,low-.214,edge,Ink);
                    basePanel.Panel(0,low*.5+.058,.006,step-.071,.016,0xc19973);
                    if (stage)
                        basePanel.Panel(0,.174,.009,step-.109,.046,0xffcb85);
                    else
                    {
                        for (int side=-1;side<=1;side+=2)
                            basePanel.Box(side*step*.406,.086,0,.144,.139,.05,Ink);
                    }
                    if (d>=1.31 && !stage && (seed+i+s)%3==0)
                        Plant(unit.Place(.27,low+.038,d*.279*s),.677,seed+i);
                }
            }
            for (int s=-1;s<=1;s+=2)
            {
                var end=t.Place(s*(w*.5-.046),0,0,s*Math.PI*.5);
                end.Box(0,h*.5,0,.269,h,.086,Ink);
                end.Panel(0,h*.576,.046,.169,h*.598,0xf9cf94,0x925c45);
                end.Panel(0,h*.778,.048,.12,.037,0x5c3d4c);
                end.Box(0,.179,0,d-.046,.207,.087,edge);
            }
        }

        private static void CounterTop(OfficeMesh t,double w,double d,double h,int color,int seed,int number)
        {
            double y=Math.Min(1.026,h*.841);
            if (d>=1.8 && w>=4.2)
            {
                TeaRoom(t.Scale(w/6.62,y,d/2.01));
                return;
            }
            if (d<.65)
            {
                WallStorage(t,w,d,h,color,seed);
                return;
            }
            if (number==8)
            {
                Stockroom(t,w,d*.424,h-.234,color,seed);
                for(int s=-1;s<=1;s+=2)
                {
                    var bench=t.Place(0,0,s*d*.351,s==1?0:Math.PI);
                    bench.SoftBox(0,.109,0,w,.206,d*.296,Ink);
                    bench.SoftBox(0,.498,0,w-.096,.599,d*.258,0x546270);
                    bench.SoftBox(0,.817,0,w,.088,d*.298,color);
                    for(int i=0;i<3;i++)
                        Parcel(bench.Place((i-1)*w*.277,.862,0,i*.056),.512,.289+i*.115,.42,i+seed);
                    bench.Panel(0,.641,d*.129+.005,w-.246,.041,0xeeb15a);
                    for(int j=0;j<7;j++)
                        bench.Box((j-3)*w*.136,.402,d*.129+.008,.22,.077,.034,Ink);
                }
                return;
            }
            // Staff tea points around the serving island. The trays are on
            // the counter and leave the marked movement pads unobstructed.
            t.SoftBox(0,.081,0,w-.131,.149,d-.116,Ink,.065);
            t.SoftBox(0,y*.5+.039,0,w-.093,y-.173,d-.093,0x75463b,.064);
            t.SoftBox(0,y-.045,0,w,.09,d,0xffddb0,.069);
            for (int s=-1;s<=1;s+=2)
            {
                var side=t.Place(0,0,s*(d*.5-.043),s==1?0:Math.PI);
                int n=(int)Math.Round(w/.511);
                double dw=(w-.169)/n;
                for (int j=0;j<n;j++)
                {
                    var door=side.Place((j+.5-n*.5)*dw,0,0);
                    int face=j%4==0?0xd89853:color;
                    door.Panel(0,y*.5+.018,0,dw-.028,y-.299,face,OfficeMesh.Mix(face,Ink,.48));
                    door.Box(0,y-.243,.019,.164,.021,.029,0x613d41);
                }
                side.Panel(0,y-.126,.003,w-.181,.028,0xffc270);
                side.Panel(0,.138,.003,w-.183,.021,0xf39744);
                var end=t.Place(s*(w*.5-.042),0,0,s*Math.PI*.5);
                end.Panel(0,y*.5+.019,0,d-.193,y-.312,color,0x95543c);
                for (int j=-3;j<=3;j++)
                    end.Box(j*d*.101,y*.501,.009,.025,y-.393,.022,0xd99051);
            }
            for (int k=-1;k<=1;k++)
            {
                var tray=t.Place(k*w*.306,y,0);
                tray.Contact(0,.003,0,.527,.454,.51);
                tray.SoftBox(0,.031,0,w*.262,.062,.64,0x3f5158,.049);
                if (k==0)
                {
                    for (int i=0;i<4;i++)
                        Cup(tray.Place((i%2-.5)*.242,.062,(i/2-.5)*.251),Mugs[(seed+i)%Mugs.Length]);
                }
                else
                {
                    tray.Rod(new V3(0,.061,0),new V3(0,.427,0),.179,0xcac1ab,14);
                    tray.Rod(new V3(0,.132,0),new V3(0,.341,0),.185,k<0?Ink:color,14);
                    tray.Rod(new V3(0,.428,0),new V3(0,.476,0),.19,Ink,14,.122);
                    tray.Box(0,.487,0,.123,.039,.037,0xb87c49);
                    tray.Box(0,.319,-.195,.089,.073,.118,Ink);
                }
            }
        }

        private static void Stockroom(OfficeMesh t,double w,double d,double h,int color,int seed)
        {
            int levels=h<1.9?3:4,bays=Math.Max(1,(int)Math.Round(w/1.76));
            double rise=(h-.176)/levels,pitch=(w-.096)/bays;
            for (int j=0;j<=levels;j++)
            {
                double y=.121+rise*j;
                t.Box(0,y,0,w-.076,.065,d-.066,0x697588);
                for (int s=-1;s<=1;s+=2)
                {
                    var rail=t.Place(0,y,s*(d*.5-.028),s<0?Math.PI:0);
                    rail.Box(0,0,0,w-.06,.082,.046,color);
                    rail.Panel(0,.026,.025,w-.063,.011,0xffdb8a);
                    for (int k=0;k<bays;k++)
                    {
                        double x=(k+.5-bays*.5)*pitch;
                        rail.Panel(x,0,.026,.284,.064,0xfff0cc);
                        rail.Panel(x-.048,.003,.028,.123,.021,Ink);
                        rail.Panel(x+.081,.003,.028,.04,.034,0xb45635);
                    }
                }
            }
            for (int i=0;i<=bays;i++)
            {
                double x=(i-bays*.5)*pitch;
                for (int s=-1;s<=1;s+=2)
                {
                    var post=t.Place(x,0,s*(d*.5-.049),s<0?Math.PI:0);
                    post.Box(0,h*.5,0,.089,h,.099,0x314d67);
                    post.Box(0,.084,0,.099,.168,.11,Ink);
                    post.Panel(-.026,h*.5,.051,.011,h-.121,0x749296);
                    for (int j=0;j<levels*2;j++)
                        post.Panel(.012,.242+j*rise*.5,.053,.019,.036,0x1d2b42);
                    post.Contact(0,.006,0,.177,.153,.71);
                }
                if (i==0 || i==bays)
                    for (int s=-1;s<=1;s+=2)
                        t.Rod(new V3(x,.218,s*(d*.5-.074)),new V3(x,h-.16,-s*(d*.5-.074)),.022,0x536178,5);
            }
            for (int k=0;k<bays;k++)
            for (int j=0;j<levels;j++)
            for (int s=-1;s<=1;s+=2)
            {
                var bay=t.Place((k+.5-bays*.5)*pitch,.154+rise*j,s*d*.204,s<0?Math.PI:0);
                for (int i=0;i<2;i++)
                {
                    int n=seed+3*k+5*j+i+2*s;
                    if (n%6==0) continue;
                    double width=pitch*(.289+.039*(n%4)),height=rise*(.466+.055*(n%6));
                    var box=bay.Place((i-.5)*pitch*.432,0,(n%3-1)*.025,(n%5-2)*.028);
                    Parcel(box,width,height,d*.316,n);
                }
            }
        }

        private static void Parcel(OfficeMesh t,double w,double h,double d,int n)
        {
            int board=n%3==0 ? 0xb98251 : n%3==1 ? 0xe9b175 : 0xcd8c5c;
            int tape=n%4==0 ? 0xe49e29 : 0xeac498;
            t.Contact(0,.004,.014,w*.761,d*.843,.66);
            t.Box(0,h*.5,0,w,h,d,board);
            t.Panel(0,h*.5,d*.5+.002,w-.014,h-.014,OfficeMesh.Mix(board,Ivory,.117),board);
            t.Panel(0,h*.85,d*.5+.004,w*.142,h*.301,tape);
            t.Tile(0,h+.002,0,w*.142,d,tape);
            t.Tile(0,h+.003,0,.006,d,0xc69067);
            t.Panel(-w*.255,h*.518,d*.5+.005,w*.301,h*.427,0xffebc3);
            for (int i=0;i<5;i++)
                t.Panel(w*(-.36+.044*i),h*.456,d*.5+.007,i%2==0?.009:.017,h*.184,0x684d44);
            t.Panel(-w*.259,h*.637,d*.5+.007,w*.221,.014,0x866448);
        }

        private static void Auditorium(OfficeMesh t,double w,double d,double h,int color,int seed)
        {
            int count=Math.Max(2,(int)Math.Round((w-.12)/.802));
            double pitch=(w-.075)/count;
            t.SoftBox(0,.062,0,w-.074,.124,d-.085,0x463647,.054);
            t.Box(0,.127,0,w-.133,.018,d-.139,0x77605f);
            double offset=.436-d*.5;
            t.Box(0,.319,offset,w-.247,.113,.139,Ink);
            t.Panel(0,.075,-d*.5+.036,w-.171,.033,0xeca367);
            for (int i=0;i<count;i++)
            {
                var seat=t.Place((i+.5-count*.5)*pitch,0,offset,(i-count*.5+.5)*.045);
                seat.Box(0,.255,0,.139,.309,.29,0x493343);
                seat.SoftBox(0,.163,0,.217,.071,.352,Ink,.032);
                seat.Contact(0,.142,0,.328,.557,.62);
                seat.SoftBox(0,.434,.044,pitch*.798,.121,.537,0x623648,.078);
                seat.SoftBox(0,.487,.061,pitch*.76,.122,.494,color,.064);
                var back=seat.Place(0,(h+.439)*.5,-.206);
                back.SoftBox(0,0,0,pitch*.838,h-.434,.178,0x653140,.075);
                back.SoftBox(0,.021,.059,pitch*.751,h-.487,.157,color,.066);
                back.Panel(0,.079,.14,pitch*.616,.031,0xd66c61);
                back.Panel(0,.158,-.093,.16,.069,Ivory);
                back.Panel(0,.159,-.095,.079,.019,0x774555);
                back.SoftBox(0,-.077,-.093,pitch*.702,.251,.049,0x8c4048,.031);
                back.Panel(0,.032,-.119,pitch*.664,.016,0xe49168);
                if (i%2==0)
                    back.Place(.014,.064,-.096).Tilt(.086).Panel(0,0,0,.23,.084,0xffe6c6);
                for (int s=-1;s<=1;s+=2)
                {
                    var arm=seat.Place(s*pitch*.447,0,.033);
                    arm.Box(0,.449,0,.055,.337,.215,0x6a4940);
                    arm.SoftBox(0,.604,0,.069,.061,.434,0xd8b38f);
                }
            }
            if (d<1.3) return;
            var desk=t.Place(0,0,d*.5-.194);
            desk.SoftBox(0,.716,0,w-.032,.065,.37,0xf6d5aa,.05);
            desk.Box(0,.542,.111,w-.146,.305,.078,0x80483b);
            desk.Panel(0,.654,.152,w-.174,.022,0xda9a5d);
            for (int i=0;i<count;i++)
            {
                var place=desk.Place((i+.5-count*.5)*pitch,.752,0);
                place.Box(0,-.35,.105,.051,.628,.081,Ink);
                if (i%2==0) Cup(place.Place(-.203,0,0),Mugs[(seed+i)%Mugs.Length]);
                place.Tile(.057,.002,0,.272,.211,0xffedc4);
                place.Panel(.053,.047,.05,.223,.09,0xb33540);
                place.Panel(.053,.047,.053,.113,.018,Ivory);
            }
        }

        private static void CommonTable(OfficeMesh t,double w,double d,int color,int seed)
        {
            t.SoftBox(0,.754,0,w,.079,d*.429,0xedc892,.071);
            t.Box(0,.679,0,w-.143,.08,d*.37,0xa15a3b);
            for (int s=-1;s<=1;s+=2)
            {
                t.Box(s*w*.364,.364,0,.112,.652,d*.281,Ink);
                t.SoftBox(s*w*.364,.049,0,.228,.098,d*.784,Ink);
                var seat=t.Place(0,0,s*(d*.5-.304),s==1?Math.PI:0);
                seat.Box(0,.405,0,w-.091,.082,.409,0x984637);
                seat.SoftBox(0,.622,-.233,w-.096,.375,.104,color,.054);
                for (int i=0;i<4;i++)
                {
                    var place=seat.Place((i-1.5)*w*.235,0,0);
                    place.Box(0,.202,0,.099,.375,.21,Ink);
                    place.SoftBox(0,.462,0,w*.23,.094,.397,color,.034);
                    place.Tile(0,.797,.607,.543,.359,0xcb8550);
                    if (i!=1 && (i+seed+s)%3==0)
                    {
                        Cup(place.Place(.167,.802,.601),Mugs[(seed+i)%Mugs.Length]);
                        place.Rod(new V3(-.059,.801,.609),new V3(-.059,.843,.609),.103,0xffe6bf,12,.132);
                    }
                }
            }
        }

        private static void ConsoleBank(OfficeMesh t,double w,double d,int color,int seed)
        {
            bool island=d>=2.5;
            int count=Math.Max(1,(int)(w/1.52));
            double span=island?w-.78:w;
            for (int side=1;side>=(island?-1:1);side-=2)
            {
                var bank=t.Place(0,0,0,side>0?0:Math.PI);
                for (int i=0;i<count;i++)
                {
                    var desk=bank.Place((i+.5-count*.5)*span/count,0,island?.45:-.169);
                    Desk(desk.Scale(span/(1.6*count),.973,island?1.12:1.04),color,
                        Mugs[(seed+i)%Mugs.Length],seed+i);
                    if (!island) continue;
                    var seat=desk.Place(.054,0,.733,Math.PI+(i==0?.104:-.13)).Scale(.91,.935,.925);
                    seat.Kit("PR_Chair",p=>p.Material=="Teal"?0x664c64:-1);
                }
                if (island)
                {
                    // The wraparound electronics rack defines the true edge of
                    // this solid. Both consoles and chairs are inside it.
                    ServiceBank(bank.Place(0,0,d*.5-.199),w,.398,.921,0x47546f,seed+side);
                    bank.Box(0,.353,d*.5-.022,w-.132,.283,.048,0x21364c);
                    for (int i=0;i<13;i++)
                    {
                        double x=(i-6)*.282;
                        bank.Panel(x,.353,d*.5+.004,.25,.164,0x142536);
                        for(int j=0;j<4;j++) bank.Panel(x-.078+j*.042,.353,d*.5+.006,.018,.11,0x516063);
                        bank.Panel(x+.085,.374,d*.5+.008,.019,.027,i%3==0?0x86efc2:0xff9b58);
                    }
                    var end=t.Place(side*(w*.5-.196),0,0,side*Math.PI*.5);
                    ServiceBank(end,d-.811,.385,.949,color,seed+side+2);
                }
                else
                {
                    bank.SoftBox(0,.419,d*.5-.172,w-.056,.821,.33,Ink);
                    bank.SoftBox(0,.814,d*.5-.162,w,.076,.322,0xf5c49c);
                    for (int i=0;i<7;i++)
                        bank.Panel((i-3)*w/7,.457,d*.5,.133,.66,color,Ink);
                }
            }
        }

        private static void ServiceBank(OfficeMesh t,double w,double d,double h,int color,int seed,bool stock=true)
        {
            int count=Math.Max(1,(int)Math.Round(w/.715));
            double pitch=(w-.08)/count;
            t.SoftBox(0,.069,0,w-.091,.138,d-.092,0x302b3e,.026);
            t.SoftBox(0,(h+.053)*.5,0,w-.018,h-.166,d-.048,0xeac498,.029);
            t.SoftBox(0,h-.039,0,w,.078,d,0xffe2b9,.049);
            for (int s=-1;s<=1;s+=2)
            {
                var end=t.Place(s*(w*.5-.007),0,0,s*Math.PI*.5);
                end.Panel(0,h*.5,.002,d-.083,h-.263,color,OfficeMesh.Mix(color,Ink,.53));
                end.Panel(0,h-.24,.005,d-.121,.038,0xffc478);
                if (s<0 && d<.62) continue;
                var face=t.Place(0,0,s*(d*.5-.019),s==1?0:Math.PI);
                for (int i=0;i<count;i++)
                {
                    double x=(i+.5-count*.5)*pitch;
                    int tint=(seed+i)%3==0 ? 0xffe0b3 : color;
                    var door=face.Place(x,0,0);
                    door.Panel(0,(h+.037)*.5,0,pitch-.011,h-.228,0x343448);
                    door.Panel(0,(h+.037)*.5,.003,pitch-.025,h-.249,
                        OfficeMesh.Mix(tint,0xffe5ad,.197),OfficeMesh.Mix(tint,Ink,.292));
                    door.Box(0,h-.219,.014,.183,.068,.017,Ivory);
                    door.Panel(0,h-.217,.025,.137,.035,0x584d50);
                    door.Box(0,h-.333,.026,.148,.037,.034,Ink);
                }
            }
            if (!stock) return;
            for (int k=0;k<count;k+=3)
            {
                double x=(k+.5-count*.5)*pitch;
                var top=t.Place(x,h,0,.083*(k%5-2));
                switch ((seed+k)%5)
                {
                    case 0: Plant(top,d<.6?.57:.818,seed+k); break;
                    case 1: Papers(top,seed+k); break;
                    case 2: Binders(top,seed+k); break;
                    case 3: Pencils(top,seed+k); break;
                    case 4: Cup(top,Mugs[(seed+k)%Mugs.Length]); break;
                }
            }
        }

        private static void FlowerBox(OfficeMesh t,double w,double d,double h,int color,int seed)
        {
            double y=h*.42;
            t.SoftBox(0,.059,0,w-.109,.118,d-.109,Ink,.06);
            t.SoftBox(0,y*.5+.054,0,w-.04,y-.087,d-.04,0xffdfb8,.119);
            t.SoftBox(0,y-.078,0,w,.069,d,color,.095);
            t.Tile(0,y+.014,0,w-.23,d-.23,0x59423c,0x543539);
            int count=Math.Max(1,(int)Math.Round(w/.683));
            double spread=Math.Min(d*.44,.65);
            // End leaves can reach nearly .6 m. Inset the row rather than
            // extending a garden bed into the walking path at either end.
            double step=(w-2*spread)/Math.Max(1,count-1);
            for (int j=0;j<count;j++)
            {
                var stem=t.Place((j+.5-count*.5)*step,y+.021,0,seed+j*1.47);
                for (int i=0;i<12;i++)
                    Leaf(stem.Place(0,0,0,i*2.39),spread*(.754+.089*(i%4)),
                        (h-y)*(.535+.083*(i%5)),i%3==0,(j+i)%2==0);
            }
        }
    }
}
