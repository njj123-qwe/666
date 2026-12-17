using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Mounted along the two edges of the traversable mat. +Z points in the
    // direction of the impulse. All phase comes from the fixed game clock.
    internal static class ToyArt
    {
        private const double Tau=2*Math.PI;
        private const int Ink=0x20354b;
        private static double Ease(double x)
        {
            x=Math.Max(0,Math.Min(1,x));
            return x*x*(3-2*x);
        }

        internal static void Draw(OfficeMesh m,FloorMap map,int index,OfficeEffects fx,int floor,bool reduced)
        {
            var pad=map.Toys[index];
            if(pad.Kind==ToyKind.Fan) Fan(m,pad,fx.Tick,reduced,map.Number);
            else if(pad.Kind==ToyKind.Belt) Belt(m,fx.Tick,reduced,map.Number);
            else
            {
                int age=100;
                foreach(var e in fx.Tower.Feedback)
                    if(e.Floor==floor && e.Pad==index && e.Kind==ToyCue.Sofa)
                        age=fx.Tick-e.Tick;
                Sofa(m,age,reduced);
            }
        }

        private static void Belt(OfficeMesh m,int tick,bool reduced,int number)
        {
            bool food=number==3;
            int edge=food?0x2ac3a8:0xffb521;
            int cycle=reduced?176:78;
            for(int s=-1;s<=1;s+=2)
            {
                var rail=m.Place(s*.792,0,0);
                rail.SoftBox(0,.019,0,.444,.045,1.916,Ink,.038);
                // The indexing stripe on each cylinder rolls at the same
                // surface speed as the load passing over it.
                double angle=1.96*tick/(cycle*.05);
                for(int i=-8;i<=8;i++)
                {
                    double z=i*.11;
                    rail.Rod(new V3(-.194,.031,z),new V3(.194,.031,z),.05,food?0x1da7ad:0x9b8062,10);
                    double a=angle+i*.75;
                    var u=new V3(0,.031+.051*Math.Cos(a),z+.051*Math.Sin(a));
                    var v=new V3(0,.031+.051*Math.Cos(a+.61),z+.051*Math.Sin(a+.61));
                    var dx=new V3(.188,0,0);
                    rail.Quad(u+dx,u-dx,v-dx,v+dx,food?0x96eddf:0xffdd94);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    rail.Box(k*.202,.047,0,.033,.083,1.853,edge);
                    for(int i=-3;i<=3;i++)
                        rail.Tile(k*.202,.09,i*.252,.033,.081,Ink);
                }
                for(int k=0;k<2;k++)
                {
                    double t=((double)tick/cycle+k*.5+(s<0?.25:0)+.5)%1;
                    // Items rise from the infeed slot and drop back through
                    // the matching slot. Keep both ends inside the pad.
                    double pop=Ease(Math.Min(t,1-t)/.148);
                    if(pop<.003) continue;
                    var tray=rail.Place(0,.083,1.91*(t-.5),Math.PI).Scale(1,pop,pop);
                    if(food) DepartmentArt.Bento(tray.Scale(.526,.526,.526),true);
                    else DepartmentArt.Carton(tray,.338,.202,.274);
                }
            }
        }

        private static void Sofa(OfficeMesh m,int age,bool reduced)
        {
            double squash=age<=3?Ease((age+1)/4.0):
                age<=8?1-1.30*Ease((age-3)/5.0):age<23?-.30*Math.Cos((age-8)*.58)*(1-Ease((age-8)/15.0)):0;
            if(reduced) squash*=.59;
            double height=.177-.113*squash;
            for(int s=-1;s<=1;s+=2)
            {
                var basePlate=m.Place(.796*s,0,0);
                basePlate.SoftBox(0,.018,0,.439,.046,.968,0x582e4e,.08);
                basePlate.SoftBox(0,.041,0,.397,.018,.912,0xee7455,.082);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=new V3(.105,.046,j*.26);
                    for(int i=1;i<=27;i++)
                    {
                        double a=i*Tau/9;
                        var q=new V3(.105*Math.Cos(a),.046+(height-.031)*i/27,j*.26+.105*Math.Sin(a));
                        basePlate.Rod(p,q,.019,0xffcf77,6);
                        p=q;
                    }
                }
                var pad=basePlate.Place(0,height+.01,0).Scale(1+.065*squash,1-.21*squash,1+.12*squash);
                pad.SoftBox(0,.026,0,.392,.052,.894,0x87333f,.081);
                pad.SoftBox(0,.109,.016,.41,.154,.923,0xf56b44,.13);
                pad.SoftBox(0,.12,.016,.421,.018,.928,0xffd471,.128);
                pad.SoftBox(0,.237,-.34,.414,.216,.226,0xfe8554,.096);
                pad.SoftBox(0,.312,-.334,.387,.059,.197,0xffab5f,.087);
                for(int i=0;i<2;i++)
                    pad.SoftBox(0,.19,-.046+i*.296,.37,.056,.282,0xff9358,.064);
                for(int j=-1;j<=1;j+=2)
                    pad.SoftBox(j*.167,.201,.04,.08,.102,.755,0xfead63,.039);
            }
        }

        private static void Fan(OfficeMesh m,ToyPad pad,int tick,bool reduced,int number)
        {
            var phase=pad.Phase(tick);
            bool active=phase==ToyPhase.Active,warning=phase==ToyPhase.Warning;
            int left=pad.PhaseTicks(tick);
            int trim=active?0x81faff:warning?0xffbe47:0x9caecb;
            int paint=number==23?0xe45165:number==38?0x18a091:0x338bc2;
            double lift=active?1:warning?.19+.52*Ease(1-left/40.0):0;
            double angle=active?.524*(60-left):warning?.079*(40-left):0;
            if(reduced) angle*=.18;
            for(int s=-1;s<=1;s+=2)
            {
                var track=m.Place(s*.79,0,0);
                var vent=track.Place(0,.25,-.775);
                vent.SoftBox(0,-.191,0,.415,.114,.331,Ink,.043);
                vent.SoftBox(0,-.158,0,.392,.052,.316,paint,.043);
                vent.Rod(new V3(0,0,-.10),new V3(0,0,.10),.218,paint,18);
                vent.Disk(0,0,.103,.193,.193,Ink,18);
                vent.Disk(0,0,-.103,.193,.193,Ink,18);
                for(int i=0;i<5;i++)
                {
                    var blade=vent.Tilt(i*Tau/5+angle);
                    blade.SoftBox(.026,.102,.109,.086,.13,.024,trim,.038);
                    blade.SoftBox(.026,.102,-.109,.086,.13,.024,trim,.038);
                }
                for(int j=-2;j<=2;j++)
                {
                    double z=Math.Sqrt(.195*.195-j*j*.073*.073);
                    vent.Box(j*.073,0,.129,.015,z*2,.021,0x274251);
                }
                vent.Rod(new V3(0,0,-.137),new V3(0,0,.148),.063,paint,10);
                vent.Disk(0,0,.150,.04,.04,trim,10);
                for(int i=0;i<4;i++)
                {
                    bool lit=active || warning && left<=40-i*10;
                    track.Tile(0,.003,.01+i*.215,.32,.067,lit?trim:0x52667b);
                }
                // A fixed telltale at the top first droops, then points
                // out along the blast before the impulse can take effect.
                var start=new V3(0,.442,-.642);
                vent.Box(0,.18,.124,.139,.058,.061,Ink);
                for(int i=1;i<=7;i++)
                {
                    double t=i/7.0;
                    double wave=Math.Sin(t*7-tick*(reduced?.067:.39)+s);
                    var end=new V3(0,.442+t*((-.32+.4*lift)+wave*lift*(reduced?.02:.083)),
                        -.642+t*(.098+.72*lift));
                    var w=new V3(.064,0,0);
                    track.Quad(start+w,start-w,end-w,end+w,i%2==0?0xff7954:0xffee9e);
                    start=end;
                }
                if(!active && !warning) continue;
                for(int j=0;j<(reduced?1:3);j++)
                {
                    double flight=active?((60-left)/(reduced?60.0:26)+j*.34+(s<0?.18:0))%1:
                        .22+j*.24;
                    double amplitude=active?Math.Sin(flight*Math.PI):lift*.54;
                    double h=.039+amplitude*(.51+.12*Math.Sin(.1*tick+j));
                    var sheet=track.Place(.082*Math.Sin(8*flight),h,-.484+flight*1.286)
                        .Tilt(amplitude*Math.Sin(tick*(reduced?.119:.417)+j)*.63);
                    int paper=j==0?0xffda55:j==1?0xfff8de:0xff8367;
                    sheet.Tile(0,0,0,.171,.187,paper);
                    sheet.Quad(new V3(-.085,0,.093),new V3(.085,0,.093),new V3(.085,.056,.157),
                        new V3(-.085,.056,.157),0xffecb2);
                    for(int i=-1;i<=1;i++) sheet.Tile(.009,.002,i*.037,.106,.011,Ink);
                }
            }
        }
    }
}
