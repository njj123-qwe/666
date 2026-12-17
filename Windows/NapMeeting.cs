using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class DepartmentArt
    {
        private void MoonBed(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.704,0x44387f,0xb7a5e5,.203);
            for(int s=-1;s<=1;s+=2)
            {
                var front=stand.Place(0,.419,s*(b.Depth*.5-.024),s<0?Pi:0);
                for(int i=-3;i<=3;i++)
                    Star(front.Place(i*.416,.054*Math.Sin(i*2.39),.008).Tilt(i*.4),
                        i%2==0?.106:.054,0xf5c384);
                var edge=stand.Place(.317,.776,s*1.052,s>0?0:Pi);
                edge.SoftBox(0,0,0,2.369,.155,.788,0x7763af,.13);
                for(int i=-1;i<=1;i++) Pillow(edge.Place(.595*i,.123,0,i*.178),i==0?0xffab7e:0xd9b7d9);
            }
            var quilt=stand.Place(-1.106,.711,0);
            quilt.SoftBox(0,.077,0,1.014,.159,2.583,0xeecbd1,.129);
            for(int s=-1;s<=1;s+=2)
            {
                var bed=quilt.Place(0,.156,.60*s,s<0?Pi:0);
                Pillow(bed.Place(0,.064,.128),0xffd883);
                Alarm(bed.Place(0,.422,.307));
                bed.SoftBox(0,.149,.47,1.054,.297,.471,0x574996,.113);
                bed.SoftBox(0,.239,.361,1.079,.217,.301,0x998ad9,.115);
                bed.SoftBox(0,.304,.274,1.027,.158,.147,0xffdbb1,.064);
            }
            t.SoftBox(0,.817,0,1.53,.237,.739,0x9084be,.154);
            t.SoftBox(0,.946,0,1.191,.113,.586,0x362758,.111);
            var anchor=t.Place(0,1.854,0);
            Crescent(anchor,.962,.708,.517,.718);
            for(int i=-1;i<=1;i+=2)
            {
                var moon=anchor.Place(0,0,i*.169,i<0?Pi:0);
                // Closed eye and a soft cheek on both porcelain faces.
                Hoop(moon.Place(-.563*i,.021,.006),.127,.087,.016,
                    0x7d4237,0x743c36,Pi+.22,Pi-.44,10);
                moon.Disk(-.606*i,-.153,.008,.103,.057,0xff9967,16);
                Hoop(moon.Place(-.386*i,-.131,.004),.058,.039,.019,
                    0x8e4328,0x884433,Pi+.6,Pi-1.2,6);
                double x=i<0?-.608:-.245;
                t.Rod(new V3(x,2.55,0),new V3(x,3.124,0),.011,0xb77944,6);
                t.Rod(new V3(x,2.881,0),new V3(x,2.96,0),.037,0xf2bd7a,8);
            }
        }

        // Two intersecting circular arcs form a real concave volume. The
        // inside arc, brass edge and back face remain visible from the beds.
        private static void Crescent(OfficeMesh m,double r,double cut,double gap,double angle)
        {
            double a=Math.Acos((r*r+gap*gap-cut*cut)/(2*gap*r));
            double b=Math.Acos((r*r-gap*gap-cut*cut)/(2*gap*cut));
            var center=Polar(angle,gap,0);
            var back=new V3(0,0,.329);
            for(int i=0;i<32;i++)
            {
                double u=i/32.0,v=(i+1)/32.0;
                V3 p=Polar(angle+a+(2*Pi-2*a)*u,r,.164);
                V3 q=Polar(angle+a+(2*Pi-2*a)*v,r,.164);
                V3 s=center+Polar(angle+b+(2*Pi-2*b)*u,cut,.164);
                V3 t=center+Polar(angle+b+(2*Pi-2*b)*v,cut,.164);
                int ca=OfficeMesh.Mix(0xffbf55,0xfff8b4,.56+.42*p.Y);
                int cb=OfficeMesh.Mix(0xffbf55,0xfff8b4,.56+.42*q.Y);
                m.Quad(p,q,t,s,ca,cb,0xfffbc3,0xfffbc3);
                m.Quad(p-back,s-back,t-back,q-back,ca,0xffef99,0xffef99,cb);
                m.Quad(p,p-back,q-back,q,0xffd667,0xde8b46,0xdc8a44,0xffd96a);
                m.Quad(s,t,t-back,s-back,0xfff5aa,0xfff5aa,0xffbf4f,0xffbf4f);
                if(i%4==0 && i!=0) m.Rod(p,s,.004,0xffd473,5);
            }
        }

        private static void Mobile(OfficeMesh t,int tick)
        {
            for(int i=0;i<3;i++)
            {
                double phase=.038*tick+2.39*i;
                var mount=t.Place(i==0?.411:i==1?.856:-.921,2.954,.122);
                mount.Box(0,.098,0,.022,.261,.023,0xb27540);
                var wire=mount.Tilt(Math.Sin(phase)*(i==0?.113:.051));
                double drop=i==0?.856:i==1?.438:.792;
                wire.Rod(new V3(),new V3(0,-drop,0),.009,0xb27540,5);
                Star(wire.Place(0,-drop,0).Tilt(.12*Math.Cos(phase)),i==0?.216:.114,
                    i==0?0xffdc57:0xffeba7);
            }
        }

        private static void Star(OfficeMesh m,double r,int rgb)
        {
            for(int k=0;k<8;k++)
            {
                var p=Polar(k*Pi*.25,k%2==0?r:.4*r,0);
                var q=Polar((k+1)*Pi*.25,k%2==0?.4*r:r,0);
                m.Tri(p,q,new V3(0,0,r*.3),k%2==0?rgb:OfficeMesh.Mix(rgb,0xfff7ce,.69));
                m.Tri(q,p,new V3(0,0,-r*.3),k%2==0?0xe59244:rgb);
            }
        }

        private static void Pillow(OfficeMesh t,int color)
        {
            t.Contact(0,.008,0,.464,.281,.52);
            t.SoftBox(0,.078,0,.724,.191,.469,color,.133);
            t.SoftBox(0,.087,0,.746,.028,.47,0xffebc6,.138);
            Orb(t.Place(0,.142,0),.353,.103,.238,color);
        }

        private static void Alarm(OfficeMesh t)
        {
            t.Rod(new V3(0,0,-.177),new V3(0,0,.127),.299,0xf38252,18);
            Hoop(t.Place(0,0,.13),.297,.254,.052,0xe17537,0xffb961,0,2*Pi,24);
            t.Disk(0,0,.145,.257,.257,0xffe6ac,24);
            for(int i=0;i<12;i++)
                t.Tilt(i*Pi/6).Panel(0,.225,.148,.014,.028,0x7b343d);
            t.Panel(0,.014,.152,.025,.342,0x642e38);
            t.Disk(0,0,.154,.032,.032,0xf5804d,8);
            for(int s=-1;s<=1;s+=2)
            {
                var bell=t.Tilt(s*.619);
                bell.Box(0,.281,0,.031,.128,.062,0xbb682b);
                Orb(bell.Place(0,.345,0),.117,.067,.117,0xffaa4d,10);
            }
        }

        internal static void NightHood(OfficeMesh t,double w,double d,double h,int id)
        {
            double r=.296,left=.5*w-r;
            double run=d*.647,front=d*.164;
            int shell=id%3==0?0x8476be:0x564f97;
            var roof=t.Place(0,h-.107,front-run*.5);
            roof.Box(0,.247,0,2*left,.097,run,shell);
            roof.Box(0,.152,-run*.5+.046,w-.292,.209,.081,0x44376e);
            roof.Box(0,.219,.016,2*left-.034,.068,run-.066,0x392952);
            roof.Box(0,.154,-run*.268,w*.487,.077,.089,0xffac5e);
            roof.Tile(0,.113,-run*.268,w*.452,.093,0xffedb5);
            for(int s=-1;s<=1;s+=2)
            {
                var turn=roof.Place(s*left,0,0);
                double angle=s<0?Pi*.5:0;
                Hoop(turn,r,r-.107,run,shell,0xffcc98,angle,Pi*.5,6);
                var side=roof.Place(s*(.5*w-.049),-.222,0);
                side.Box(0,0,0,.098,.452,run,shell);
                side.Panel(0,-.013,run*.5+.003,.096,.477,0xffd0ac);
                side.Box(0,-.017,-run*.469,.156,.483,.064,0x67508b);
            }
            roof.Panel(0,.245,run*.5+.006,left*2,.098,0xffd0ac);
            roof.Panel(0,.228,run*.5+.009,w*.294,.021,0xfffaab);
            if(id%3!=0)
            {
                var fringe=roof.Place(-left+.092,-.002,run*.5-.043);
                fringe.Box(0,0,0,.148,.429,.027,0x7569a7);
                fringe.Panel(0,-.173,.017,.127,.065,0xfcac75);
            }
        }

        private void Rostrum(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.703,0x7a263e,0xd18c60,.076);
            for(int s=-1;s<=1;s+=2)
            {
                var trim=stand.Place(0,.42,s*(b.Depth*.5-.024),s<0?Pi:0);
                for(int i=-12;i<=12;i++)
                    trim.Box(.153*i,0,0,.103,.417,.027,0x9c3547);
                trim.Panel(0,-.148,.021,3.941,.031,0xf4af62);
                trim.Panel(0,.183,.022,3.973,.013,0xffd598);
                var papers=stand.Place(-1.422,.712,s*.49,s<0?Pi:0);
                for(int i=0;i<8;i++)
                {
                    var pile=papers.Place(.074*Math.Cos(i*4.3),.028+.058*i,0,.156*Math.Sin(i*2.3));
                    pile.Box(0,0,0,.681,.056,.478,i%2==0?0xffe7be:0xdfbe99);
                    pile.Panel(0,.003,.241,.668,.015,0xcea581);
                    pile.Box(0,.023,0,.707,.015,.481,i%3==0?0x9c3246:0xfff1cc);
                }
            }
            // The broad countdown is double-sided. Neither the clock nor its
            // supporting columns hang over the aisle beside the lectern.
            for(int s=-1;s<=1;s+=2)
            {
                var post=t.Place(.852*s,1.086,0);
                post.SoftBox(0,0,0,.142,.771,.205,0x502039,.052);
                post.Box(0,.033,.098,.057,.695,.032,0xefaf6c);
                post.SoftBox(0,-.359,0,.264,.063,.369,0xffcb82,.049);
            }
            var clock=t.Place(0,2.074,0);
            Plate(clock,2.383,1.304,.358,.229,0x5d1c35);
            for(int s=-1;s<=1;s+=2)
            {
                var panel=clock.Place(0,0,.154*s,s<0?Pi:0);
                Plate(panel,2.341,1.266,.138,.222,0xe6a45f);
                Plate(panel.Place(0,0,.04),2.25,1.173,.094,.181,0xffdda2);
                Plate(panel.Place(0,0,.069),2.086,.979,.088,.124,0x481e33);
                panel.Panel(0,0,.115,1.9,.885,0x481627,0x1e1324);
                for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2)
                    panel.Disk(i*.983,j*.467,.089,.021,.021,0x985434,8);
                var fins=clock.Place(s*1.211,0,0);
                for(int i=-2;i<=2;i++)
                    fins.SoftBox(0,i*.12,0,.197-.019*Math.Abs(i),.064,.246,0xe7a454,.021);
            }
            Plate(t.Place(-.247,1.357,0),1.198,.209,.167,.041,Ink);
            var desk=t.Place(.582,.705,.511);
            desk.SoftBox(0,.059,0,.662,.118,.518,0x792339,.049);
            desk.SoftBox(0,.294,0,.531,.437,.39,0x923245,.046);
            desk.Panel(0,.31,.197,.379,.337,0xffcd86,0xd08150);
            desk.SoftBox(0,.563,0,.787,.118,.491,0x643339,.064);
            desk.Panel(0,.569,.248,.635,.019,0xffc167);
            for(int i=-1;i<=1;i+=2)
            {
                desk.Rod(new V3(.275*i,.612,-.079),new V3(.181*i,.776,-.127),.016,0x202136,6);
                desk.Rod(new V3(.181*i,.776,-.127),new V3(.092*i,.804,-.138),.033,0x2a2335,8);
            }
        }

        private static readonly int[] Segments={63,6,91,79,102,109,125,7,127,111};

        private static void Countdown(OfficeMesh t,int tick)
        {
            // Management's "just a minute" comfortably outlasts the shift.
            int seconds=18*60-(tick/50)%(18*60);
            int colon=OfficeMesh.Mix(0xff5d3b,0xffdf8d,.5+.5*Math.Cos(tick*Pi/50));
            for(int s=-1;s<=1;s+=2)
            {
                var face=t.Place(0,2.074,.271*s,s<0?Pi:0);
                Digit(face.Place(-.722,0,0),seconds/600);
                Digit(face.Place(-.289,0,0),seconds/60%10);
                Digit(face.Place(.289,0,0),seconds%60/10);
                Digit(face.Place(.722,0,0),seconds%10);
                for(int k=-1;k<=1;k+=2)
                {
                    face.Disk(0,k*.148,0,.062,.062,0xb03026,8);
                    face.Disk(0,k*.148,.002,.048,.048,colon,8);
                }
            }
        }

        private static void Digit(OfficeMesh t,int digit)
        {
            int mask=Segments[digit];
            for(int k=0;k<7;k++)
            {
                bool on=(mask&(1<<k))!=0;
                bool upright=k==1 || k==2 || k==4 || k==5;
                double x=upright?(k<3?.149:-.149):0;
                double y=k==0?.348:k==3?-.348:k==6?0:(k==1||k==5?.174:-.174);
                var d=t.Place(x+.071*y,y,0);
                if(upright)d=d.Tilt(Pi*.5-.071);
                double w=(upright?.16:.146);
                int tint=on?0xff452e:0x471928;
                d.Panel(0,0,0,2*w-.057,.072,tint);
                for(int s=-1;s<=1;s+=2)
                    d.Tri(new V3(s*w,0,0),new V3(s*(w-.029),.036,0),new V3(s*(w-.029),-.036,0),tint);
                if(on) d.Panel(0,0,.002,2*w-.044,.038,0xff9768,0xff6e43);
            }
        }

        internal void LinenService(OfficeMesh t,double w,double d)
        {
            t.SoftBox(0,.092,0,w-.071,.184,d-.119,Ink,.136);
            t.SoftBox(0,.386,0,w-.042,.513,d-.053,Color,.164);
            t.SoftBox(0,.671,0,w,.116,d,0xf6c0a3,.112);
            for(int i=-2;i<=2;i++)
            {
                var cot=t.Place(i*w*.194,0,0);
                for(int s=-1;s<=1;s+=2)
                {
                    var end=cot.Place(0,0,0,s<0?Pi:0);
                    end.Panel(0,.38,d*.5-.021,1.238,.323,0x68509f,0x2a2248);
                    end.Panel(0,.492,d*.5-.018,.257,.069,0xffd692);
                    if(i==0)
                    {
                        Alarm(end.Place(0,1.014,.548));
                        continue;
                    }
                    for(int j=0;j<2+(i+s)%2;j++)
                    {
                        var linen=end.Place(.072*Math.Sin(i*2.7+j),.734+j*.184,.552,.102*Math.Cos(4.2*j));
                        Pillow(linen.Scale(1.34,1,1.29),j%2==0?0xfdc690:0x9b85be);
                    }
                }
                if(i==0) continue;
                double height=2.139+.186*Math.Sin(i*i);
                var star=cot.Place(0,height,0);
                star.Rod(new V3(),new V3(0,3.2-height,0),.014,0xb28764,6);
                Star(star.Tilt(i*.191),.286,0xffc257);
            }
            // Light-up cloud pillow above the linen bank.
            t.Box(0,2.781,0,.027,.677,.041,Ink);
            for(int i=-2;i<=2;i++)
                Orb(t.Place(.346*i,2.276-.056*Math.Abs(i),0),.421,.419-.08*Math.Abs(i),.229,0x9a8cdd);
            for(int s=-1;s<=1;s+=2)
                for(int k=-1;k<=1;k+=2)
                    Hoop(t.Place(k*.249,2.315,.226*s,s<0?Pi:0),.084,.055,.022,
                        0x613761,0x472046,Pi+.285,Pi-.57,7);
        }

        internal void Dais(OfficeMesh t,double w,double d)
        {
            t.SoftBox(0,.121,0,w,.242,d,0x4c2639,.074);
            t.SoftBox(0,.251,0,w-.089,.069,d-.141,0xd18c52,.076);
            t.Panel(0,.172,d*.5+.002,w-.184,.029,0xffc365);
            t.Box(0,1.297,-.324,w-.219,2.024,.206,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                var valance=t.Place(0,1.458,-.324,s<0?Pi:0);
                valance.Panel(0,.019,.106,w-.224,1.997,0x8e2632,0x441935);
                for(int i=-1;i<=1;i+=2)
                {
                    var curtain=valance.Place(i*w*.352,0,.175);
                    for(int j=-4;j<=4;j++)
                    {
                        double x=j*.216;
                        curtain.Box(x,-.069,0,.222,2.139,j%2==0?.23:.158,j%2==0?0xae1934:0x7d1731);
                        curtain.Panel(x,-.226,.119,.218,.074,0xf2ab59);
                    }
                    curtain.Box(.946*i,0,0,.081,2.164,.284,0xe3aa65);
                    curtain.Box(.946*i,.914,0,.143,.253,.313,0xffc471);
                }
                var screen=valance.Place(0,.093,.149);
                Plate(screen,3.193,1.357,.093,.093,0xd59361);
                screen.Panel(0,0,.048,3.041,1.201,0xfbdbac,0xe9a56d);
                for(int i=0;i<8;i++)
                {
                    double h=.113+.069*i;
                    screen.Panel(-1.237+.162*i,-.37+h*.5,.051,.131,h,i<5?0x773447:0xb84639);
                }
                // One full pie chart, every slice devoted to meetings.
                screen.Panel(.673,.046,.054,.824,.598,0xf6c489);
                screen.Disk(.647,.055,.057,.393,.393,0x922444,28);
                screen.Disk(.647,.055,.059,.214,.214,0xffdb9c,24);
                screen.Panel(0,-.409,.053,2.654,.027,Ink);
            }
            t.Box(0,2.539,-.324,w-.138,.144,.423,0x621c36);
            t.Panel(0,2.549,-.109,w-.18,.054,0xf0af6e);
            for(int i=-2;i<=2;i++)
            {
                var post=t.Place(i*1.392,2.686,-.326);
                post.Box(0,.145,0,.041,.588,.059,0xbb8b63);
                post.Box(0,-.241,.252,.281,.128,.178,0x44202f);
                post.Panel(0,-.267,.345,.228,.057,0xffeb9f);
            }
            var table=t.Place(0,.286,.752);
            table.SoftBox(0,.356,0,w-.454,.712,.914,0x5d2635,.067);
            table.SoftBox(0,.754,0,w-.366,.096,.997,0xf3c38c,.052);
            for(int k=-2;k<=2;k++)
            {
                var seat=table.Place(k*1.393,0,0);
                seat.Panel(0,.367,.46,1.346,.619,0x9d4234,0x581926);
                seat.Panel(0,.134,.463,1.238,.024,0xfcac65);
                seat.Box(0,.904,.297,.391,.189,.067,0xb42337);
                seat.Panel(0,.916,.333,.226,.031,0xffdb9d);
                seat.Rod(new V3(.448,.803,.129),new V3(.448,1.026,.129),.08,0xffe6bc,12,.091);
                seat.Rod(new V3(.448,1.028,.129),new V3(.448,1.062,.129),.103,0xfcac65,10);
                seat.Tile(0,.805,-.039,.323,.269,0xffe5bf);
                seat.Rod(new V3(-.292,.8,-.091),new V3(-.124,1.114,-.194),.016,0x342739,6);
                seat.Rod(new V3(-.127,1.111,-.194),new V3(-.038,1.121,-.207),.043,0x452a37,8);
            }
        }
    }
}
