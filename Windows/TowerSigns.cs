using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class DepartmentArt
    {
        // Find the actual first island opposite the passenger lift. Use its
        // footprint and not the seed, avatar position or unvisited floor list.
        internal static FloorBlock FacingLift(FloorMap map)
        {
            FloorBlock result=default(FloorBlock);
            foreach(var b in map.Blocks)
            {
                if(b.MinY<=map.BlueLift.MaxY || b.MinY>=map.Depth*.5 ||
                    map.BlueArrival.X<b.MinX || map.BlueArrival.X>b.MaxX) continue;
                if(result.Width==0 || b.MinY<result.MinY) result=b;
            }
            return result;
        }

        // Two steel hangers take the load above the shorter islands. Every
        // face below the head clearance stays inside a real collision solid.
        internal void Canopy(OfficeMesh m,FloorBlock b)
        {
            if(b.Width==0) return;
            var t=m.Place(b.Center.X,0,b.MinY+.212,Pi);
            var board=t.Place(0,2.43,0);
            for(int s=-1;s<=1;s+=2)
            {
                var tie=t.Place(s*.904,2.938,0);
                tie.Box(0,0,0,.048,.431,.046,Ink);
                tie.Box(0,.132,0,.105,.113,.11,0xe29d63);
                tie.Box(0,-.153,0,.096,.139,.11,Color);
            }
            Plate(board,2.828,.688,.18,Number==12?.188:.076,Color);
            for(int side=-1;side<=1;side+=2)
            {
                var face=board.Place(0,0,.091*side,side<0?Pi:0);
                Plate(face,2.718,.615,.024,.062,Light);
                face.Panel(0,0,.014,2.602,.564,Ink,OfficeMesh.Mix(Ink,0x211c32,.32));
                for(int s=-1;s<=1;s+=2)
                {
                    if(Number==12)
                        Star(face.Place(s*1.168,.017,.021),.083,Light);
                    else
                        for(int i=-1;i<=1;i++)
                            face.Panel(s*1.179,i*.071,.02,.094-.014*Math.Abs(i),.024,Light);
                }
            }

            switch(Number)
            {
                case 1: ParkingGantry(t,b.Width); break;
                case 3: KitchenAwning(t,b.Width); break;
                case 8: Returns(t); break;
                case 12:
                    for(int s=-1;s<=1;s+=2)
                    {
                        var charm=t.Place(s*1.58,2.742,0);
                        charm.Box(0,0,0,.018,.712,.019,0x986047);
                        Star(charm.Place(0,-.39,0),.171,0xffcd6b);
                        Star(charm.Place(.194*s,-.136,0),.071,0xffeaaa);
                    }
                    break;
                case 16: Pennants(t,b.Width); break;
                case 23: ControlRoom(t,b.Width); break;
                case 28: AtriumSkybridge(t,b.Width); break;
                case 38: RoofIntake(t,b.Width); break;
                case 50: HelipadDeckLights(t,b.Width); break;
            }
        }

        private static void Pennants(OfficeMesh t,double width)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var flag=t.Place(s*(width*.5-.361),2.185,0);
                flag.Rod(new V3(0,.56,0),new V3(0,.943,0),.022,0xd19355,6);
                flag.Rod(new V3(-.337,.56,0),new V3(.337,.56,0),.041,0xe5ad58,8);
                flag.Box(0,.025,0,.543,1.044,.053,0x961935);
                flag.Panel(0,.038,.03,.472,1.015,0xcb3340,0x751033);
                for(int i=-1;i<=1;i+=2)
                {
                    flag.Panel(.237*i,.008,.033,.019,1.014,0xffd18c);
                    flag.Rod(new V3(.25*i,-.467,0),new V3(0,-.645,0),.032,0xf6b866,6);
                }
                flag.Tri(new V3(-.262,-.494,0),new V3(.262,-.494,0),new V3(0,-.646,0),0x961935);
                Hoop(flag.Place(0,.226,.031),.151,.131,.021,0xb05a3b,0xffdd94,0,2*Pi,20);
                Star(flag.Place(0,.224,.036),.105,0xffc767);
            }
            t.Box(0,2.047,0,2.858,.059,.178,0xf4a763);
            t.Box(0,2.01,0,2.701,.023,.174,0x792543);
        }
    }

    public sealed partial class OfficeScene
    {
        // Small pools of bounced light. These live in the room's own shading
        // list, never the common shell shared by all floors of the next trip.
        private void DepartmentGlow(FloorMap map)
        {
            var art=DepartmentArt.For(map.Number);
            int light=art.Light,tone=art.Color;
            var b=map.Landmark;
            GL.glBlendFunc(0x0302,1);
            if(b.Kind==BlockKind.Landmark)
            {
                var p=b.Center;
                g.Shadow(p.X+.28,3.015,p.Y,3.65,2.77,tone,.28);
                g.Shadow(p.X,.009,p.Y,3.79,3.32,light,.196);
                g.Shadow(b.MaxX,.01,p.Y,.703,1.289,light,.184);
                g.Push();
                g.Move(p.X+.49,0,p.Y-.092);
                g.RotateY(DepartmentArt.Front);
                switch(map.Number)
                {
                    case 1: Halo(0,2.28,.12,1.45,.68,0x4ae8ff,.22); Halo(0,1.25,.65,1.25,.35,0xffb636,.24); break;
                    case 3: Halo(.162,1.104,.982,1.228,.235,0xff963a,.264);break;
                    case 8: Halo(-.092,1.216,.491,1.123,.322,0xffbe45,.19);break;
                    case 12: Halo(-.528,1.699,.261,1.317,1.309,0xffbf54,.249);break;
                    case 16: Halo(.15,2.076,.432,1.382,.743,0xff3f27,.182);break;
                    case 23:
                        for(int i=0;i<12;i++)
                            Halo(.135+.896*Math.Cos(i*Math.PI/6),1.789+.896*Math.Sin(i*Math.PI/6),
                                .166,.478,.478,0xff8461,.218);
                        break;
                    case 28: Halo(.05,1.95,.25,1.65,1.15,0x88f7ff,.24); break;
                    case 38: Halo(.129,2.241,.416,1.41,.655,0xffbf4b,.118);break;
                    case 50: Halo(.08,2.10,.25,1.55,.88,0xff9a38,.25); break;
                }
                g.Pop();
            }
            var station=DepartmentArt.FacingLift(map);
            if(station.Width>0)
            {
                g.Shadow(station.Center.X,.009,station.MinY,2.842,2.457,light,.135);
                g.Shadow(station.Center.X,3.079,station.MinY,2.363,1.438,tone,.308);
                Halo(station.Center.X,2.156,station.MinY+.038,1.77,.361,light,.125);
            }
            foreach(var item in map.Blocks)
            {
                var p=item.Center;
                if(item.Kind==BlockKind.Bench && map.Number==3)
                {
                    g.Shadow(p.X,.009,p.Y,3.874,2.791,0xff9d42,.216);
                    g.Shadow(p.X,3.117,p.Y,2.869,2.156,0xff8030,.278);
                }
                if(item.Kind==BlockKind.Pod)
                {
                    g.Shadow(p.X,.009,p.Y,item.Width*.884,item.Depth*.93,0x765ae8,.358);
                    g.Shadow(p.X,3.034,p.Y,2.433,1.977,0x3c36ad,.257);
                }
                if(item.Kind==BlockKind.Stage || item.Kind==BlockKind.Partition)
                {
                    g.Shadow(p.X,.009,p.Y,.671*item.Width+1.24,.671*item.Depth+1.24,tone,.209);
                    g.Shadow(p.X,3.125,p.Y,.62*item.Width+1.19,.62*item.Depth+1.19,tone,.381);
                }
            }
            GL.glBlendFunc(0x0302,0x0303);
        }

        // Only geometry goes into display lists. Borrow the Chinese glyphs for
        // this frame, including when returning from another window or floor.
        private void DepartmentSigns(FloorMap map)
        {
            var shelf=DepartmentArt.FacingLift(map);
            if(shelf.Width>0)
            {
                for(int s=-1;s<=1;s+=2)
                    Plaque(SignPainter.Department(map.Number),shelf.Center.X,2.43,shelf.MinY+.212+s*.112,
                        .46,0xfff9dd,s<0?Math.PI:0,2.183);
                if(map.Number==8)
                    Plaque(Loc.T("RETURNS","退货区"),shelf.Center.X,1.854,shelf.MinY+.15,.24,0xffd354,Math.PI,1.152);
            }
            var b=map.Landmark;
            if(b.Kind!=BlockKind.Landmark) return;
            Plaque(Loc.FloorAside(map.Number),b.MaxX+.011,.435,b.Center.Y,.25,0xffe4ad,Math.PI*.5,b.Depth-.687);
            Plaque(Loc.FloorTitle(map.Number),b.MinX-.011,.435,b.Center.Y,.25,0xffe8b6,-Math.PI*.5,b.Depth-.667);
            if(map.Number==16)
            {
                const double a=DepartmentArt.Front;
                double x=b.Center.X+.164*b.Width-.247*Math.Cos(a),z=b.Center.Y-.047+.247*Math.Sin(a);
                for(int s=-1;s<=1;s+=2)
                    Plaque(Loc.T("BOSS'S \"1 MIN\"","领导的「一分钟」"),x+.091*s*Math.Sin(a),1.357,z+.091*s*Math.Cos(a),
                        .175,0xffdf91,s>0?a:a+Math.PI,1.08);
            }
        }
    }
}
