using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One entry per public floor number. Only pass a number the team has seen.
    // Tower layout indices (0..3) are never valid department identifiers.
    internal sealed partial class DepartmentArt
    {
        internal readonly int Number,Color,Ink,Light,TileTone;
        internal readonly string Code,Name,Title,Aside;
        internal const double Front=.80;
        private const double Pi=Math.PI;
        private static readonly DepartmentArt[] Directory={
            new DepartmentArt(1,"总部地下车库","晚九点免停车 · 漂移逃生",0xe09624,0x1c2633,0x58e2ff,0x52606c),
            new DepartmentArt(2,"云机房物流仓","P0 封版期 · 叉车高速巡逻",0xd97324,0x1a222c,0x6be8ff,0x56606b),
            new DepartmentArt(3,"加班夜宵食堂","20:00 免费夜宵 · 吃完继续改",0xeb6e26,0x8c2a1b,0xffa838,0xa36e56),
            new DepartmentArt(8,"行政快递枢纽","离职交接区 · 拒收新需求",0xf2b022,0x1a2e45,0xffc852,0x55667d),
            new DepartmentArt(12,"加班折叠床区","行军床小憩 · 随时响应告警",0x6b5cb0,0x2b204a,0xffb080,0x4e447d),
            new DepartmentArt(16,"361 复盘会场","最后再对齐一下颗粒度",0xb52b3f,0x59182c,0xff9e54,0x854d55),
            new DepartmentArt(23,"大促战情直播间","峰值护航 · 全员坐镇大促",0xe8485c,0x781e3a,0xff8282,0x99506e),
            new DepartmentArt(28,"500 强玻璃中庭","高管巡楼专线 · 禁止早退",0x1e96a8,0x143847,0x8ef2ff,0x7e999c),
            new DepartmentArt(38,"P9 高管氧吧台","卷完 Q4 再来喘口气",0x2e855f,0x124538,0xb8de62,0x4e7866),
            new DepartmentArt(50,"董事长停机坪","18:00 强行锁梯 · 突围下班",0xe06024,0x241f36,0xffcf54,0x706875)
        };

        private DepartmentArt(int number,string name,string aside,int color,int ink,int light,int tileTone)
        {
            Number=number;
            Name=name;
            Code=number==1?"B1":number==2?"B2":number.ToString("00")+"F";
            Title=Code+"  "+Name;
            Aside=aside;
            Color=color;
            Ink=ink;
            Light=light;
            TileTone=tileTone;
        }

        internal static DepartmentArt For(int number)
        {
            foreach(var entry in Directory) if(entry.Number==number) return entry;
            throw new ArgumentOutOfRangeException("number");
        }

        // Hero sculptures all look diagonally into the landing. The square base
        // stays flush with the solid, even where an angled exhibit sits on top.
        private static OfficeMesh Hero(OfficeMesh m,FloorBlock b,int number)
        {
            double x=number==1?0:number==28?.32:number==50?.22:number==8?.415:b.Width*.164;
            double z=number==1||number==28||number==50?0:number==8?-.292:number==12?-.478:-.047;
            return m.Place(x,0,z,Front);
        }

        internal static void Landmark(OfficeMesh m,FloorMap map)
        {
            var b=map.Landmark;
            if(b.Kind!=BlockKind.Landmark) return;
            var stand=m.Place(b.Center.X,0,b.Center.Y);
            var hero=Hero(stand,b,map.Number);
            var art=For(map.Number);
            switch(map.Number)
            {
                case 1: art.ParkingBuggy(stand,hero,b); break;
                case 2: art.ParkingBuggy(stand,hero,b); break;
                case 3: art.SteamKitchen(stand,hero,b); break;
                case 8: art.SortingGate(stand,hero,b); break;
                case 12: art.MoonBed(stand,hero,b); break;
                case 16: art.Rostrum(stand,hero,b); break;
                case 23: art.CameraSet(stand,hero,b); break;
                case 28: art.AtriumSculpture(stand,hero,b); break;
                case 38: art.Conservatory(stand,hero,b); break;
                case 50: art.HelipadChopper(stand,hero,b); break;
            }
        }

        // Transform from the same world origin as Landmark. Tick zero is the
        // resting pose. Never use a wall clock or a previous floor's animation.
        internal static void Motion(OfficeMesh m,FloorMap map,int tick)
        {
            var b=map.Landmark;
            if(b.Kind!=BlockKind.Landmark) return;
            var stand=m.Place(b.Center.X,0,b.Center.Y);
            var hero=Hero(stand,b,map.Number);
            switch(map.Number)
            {
                case 1: ParkingBeacon(hero,tick); break;
                case 2: ParkingBeacon(hero,tick); break;
                case 3: Steam(hero,tick); break;
                case 8: Scanner(hero,tick); break;
                case 12: Mobile(hero,tick); break;
                case 16: Countdown(hero,tick); break;
                case 23: StudioMeter(hero,tick); break;
                case 28: AtriumPrism(hero,tick); break;
                case 38: Sway(hero,tick); break;
                case 50: ChopperRotor(stand,hero,tick); break;
            }
        }

        // Inlaid pictograms share the direction frame of the real pad (local
        // +Z is forward). No scenery or opaque item in the middle of the lane.
        internal static void PadTrim(OfficeMesh floor,ToyKind kind,int number)
        {
            bool food=number==3;
            bool parking=number==1;
            for(int s=-1;s<=1;s+=2)
            {
                var art=floor.Place(s*.801,.001,0,Pi*.5).Tilt(-Pi*.5)
                    .Place(0,0,0,-Pi*.5).Tilt(Pi);
                for(int j=-3;j<=3;j++)
                {
                    if(Math.Abs(j)<2) continue;
                    int color=kind==ToyKind.Sofa?0xe48168:food?0x89d7c3:parking?0x58e9ff:0xfcc23e;
                    art.Panel(0,j*.252,0,.29,.097,color);
                    art.Panel(0,j*.252-.038,.001,.293,.032,0x644050);
                }
                if(kind==ToyKind.Sofa)
                {
                    // Soft bolster, seat and zigzag spring. Ordinary chairs
                    // have none of the peach trim of these in-floor cushions.
                    art.Disk(0,.067,0,.219,.208,0xff9b58,16);
                    art.Panel(0,.042,.001,.418,.213,0xf07451);
                    art.Panel(0,.131,.002,.274,.118,0xffbf78);
                    for(int i=-1;i<=1;i+=2)
                        art.Disk(i*.169,.011,.003,.065,.09,0xffcf8a,10);
                    for(int k=0;k<3;k++)
                        art.Place(0,-.116-k*.057,.001).Tilt(k%2==0?.291:-.291)
                            .Panel(0,0,0,.239,.038,0xffc883);
                }
                else if(food)
                {
                    art.Panel(0,.031,0,.435,.301,0xffe6a3);
                    art.Panel(0,.039,.001,.393,.256,0x2baf9d);
                    art.Disk(-.105,.056,.002,.079,.081,0xfff4da,12);
                    art.Disk(-.109,.054,.003,.037,.04,0xffa434,10);
                    art.Panel(.058,.046,.002,.024,.218,0xffedc4);
                    art.Panel(0,-.177,0,.383,.026,0xffd77f);
                    art.Panel(0,-.239,0,.383,.024,0xf1a149);
                }
                else if(parking)
                {
                    // Underground drift bay chevrons & cyan electric charge stripe.
                    art.Panel(0,0,0,.38,.36,0x223040);
                    art.Panel(0,.105,.001,.36,.075,0xffc732);
                    art.Panel(0,-.105,.001,.36,.075,0xffc732);
                    art.Panel(0,0,.002,.34,.065,0x58efff);
                    for(int i=-1;i<=1;i+=2)
                        art.Place(i*.10,0,.003).Tilt(i*.45).Panel(0,0,0,.045,.26,0x1a2634);
                }
                else
                {
                    art.Panel(0,0,0,.374,.363,0xe29b57);
                    art.Panel(0,.106,.001,.373,.063,0xffcf36);
                    art.Panel(.043,0,.002,.071,.362,0xffdf5c);
                    art.Panel(-.087,-.066,.003,.148,.116,0xfff4c8);
                    for(int i=0;i<4;i++) art.Panel(-.13+.027*i,-.069,.004,.013,.072,0x4c2831);
                }
            }
        }

        // A low toe kick, the upper lip and its narrow light leak delineate
        // the footprint from a distance. Side panels take replaceable type.
        private void Plinth(OfficeMesh t,FloorBlock b,double height,int body,int surface,double radius)
        {
            double w=b.Width,d=b.Depth;
            t.SoftBox(0,.067,0,w-.147,.134,d-.147,0x25203b,radius);
            t.SoftBox(0,.14,0,w-.09,.06,d-.09,Light,radius);
            t.SoftBox(0,height*.5+.021,0,w-.046,height-.251,d-.046,body,radius);
            t.SoftBox(0,height-.103,0,w-.02,.046,d-.02,Ink,radius);
            t.SoftBox(0,height-.044,0,w,.088,d,surface,radius);
            for(int s=-1;s<=1;s+=2)
            {
                var side=t.Place(s*(w*.5-.024),0,0,s*Pi*.5);
                side.Panel(0,.151,.002,d-2*radius,.027,Light);
                side.Panel(0,height-.091,.017,d-2*radius,.019,0xffdd9b);
                Plate(side.Place(0,.435,.009),d-.43,.352,.027,.052,Ink);
                side.Panel(0,.435,.024,d-.535,.294,Ink,OfficeMesh.Mix(Ink,0x251939,.37));
                for(int j=-1;j<=1;j+=2) side.Disk(j*(d*.5-.297),.435,.027,.019,.019,Light,8);
                var run=t.Place(0,0,s*(d*.5-.024),s<0?Pi:0);
                run.Panel(0,.146,.008,w-2*radius,.018,Light);
                run.Panel(0,height-.102,.018,w-2*radius,.021,0xffdf9f);
            }
        }

        // Rotate a rounded XZ profile into the vertical plane. Positive Z
        // points out of the face; the chamfer picks up the sky on the rim.
        private static void Plate(OfficeMesh t,double w,double h,double d,double edge,int rgb)
        {
            t.Place(0,0,0,Pi*.5).Tilt(Pi*.5).SoftBox(0,0,0,h,d,w,rgb,edge);
        }

        private static V3 Polar(double a,double radius,double z)
        {
            return new V3(Math.Cos(a)*radius,Math.Sin(a)*radius,z);
        }

        // An open aperture, with a bright front bevel, darker throat and
        // shadowed back rim. Quarter arcs can be mounted on straight pillars.
        private static void Hoop(OfficeMesh m,double outer,double inner,double depth,
            int housing,int face,double start=0,double length=2*Pi,int count=40)
        {
            double cut=Math.Min(depth*.22,(outer-inner)*.18),h=.5*depth;
            for(int i=0;i<count;i++)
            {
                double a=start+length*i/count,b=start+length*(i+1)/count;
                double sun=(1+Math.Sin(a+.35))*.5;
                int edge=OfficeMesh.Mix(housing,0xffefb5,.13+.53*sun);
                int side=OfficeMesh.Mix(0x28213c,housing,.37+.56*sun);
                int shade=OfficeMesh.Mix(housing,0x211c35,.42+.32*sun);
                V3 u=Polar(a,outer,h-cut),v=Polar(b,outer,h-cut);
                V3 x=Polar(a,outer-cut,h),y=Polar(b,outer-cut,h);
                V3 l=Polar(a,inner,h),r=Polar(b,inner,h);
                V3 p=Polar(a,outer,-h),q=Polar(b,outer,-h);
                V3 e=Polar(a,inner,-h),f=Polar(b,inner,-h);
                m.Quad(u,v,q,p,side);
                m.Quad(u,x,y,v,edge);
                m.Quad(x,y,r,l,face);
                m.Quad(l,r,f,e,shade);
                m.Quad(p,e,f,q,side);
            }
        }

        // Smooth toy vinyl. The highlights are baked into the vertex colours.
        private static void Orb(OfficeMesh m,double rx,double ry,double rz,int rgb,int sides=12)
        {
            for(int i=0;i<sides;i++)
            {
                double a=2*Pi*i/sides,b=2*Pi*(i+1)/sides;
                V3 p=new V3(0,-ry,0),q=p;
                int ca=OfficeMesh.Mix(rgb,0x301c45,.48),cb=ca;
                for(int j=1;j<=6;j++)
                {
                    double y=-Math.Cos(j*Pi/6),r=Math.Sin(j*Pi/6);
                    V3 u=new V3(rx*r*Math.Cos(a),ry*y,rz*r*Math.Sin(a));
                    V3 v=new V3(rx*r*Math.Cos(b),ry*y,rz*r*Math.Sin(b));
                    int cu=Glaze(rgb,y,r,a),cv=Glaze(rgb,y,r,b);
                    if(j==1) m.Tri(p,u,v,OfficeMesh.Mix(cu,ca,.5));
                    else if(j==6) m.Tri(p,u,q,OfficeMesh.Mix(cu,ca,.5));
                    else m.Quad(p,u,v,q,ca,cu,cv,cb);
                    p=u;q=v;ca=cu;cb=cv;
                }
            }
        }

        private static int Glaze(int rgb,double y,double r,double angle)
        {
            double k=.57*y-.32*r*Math.Cos(angle)+.07*r*Math.Sin(angle)-.056;
            return k<0?OfficeMesh.Mix(rgb,0x351b42,-k*.84):OfficeMesh.Mix(rgb,0xfff7cb,k*.84);
        }
    }
}
