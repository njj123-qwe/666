using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class DepartmentArt
    {
        private void CameraSet(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.704,0xbb395d,0xffaaa0,.177);
            for(int s=-1;s<=1;s+=2)
            {
                var trim=stand.Place(0,.423,s*(b.Depth*.5-.024),s<0?Pi:0);
                trim.Panel(0,-.153,.014,b.Width-.526,.033,0xffb899);
                for(int j=-7;j<=7;j++)
                    trim.Panel(.178*j,.025,.014,.101,.083+.136*Math.Abs(Math.Sin(j*.677)),
                        j%3==0?0xfd7581:0xff9a81,0xd9516d);
            }
            // A stool is giving its very first solo interview, complete with
            // an illuminated prompt and its own microphone on a boom.
            var chair=stand.Place(-1.053,.709,.269,.532);
            chair.Contact(0,.004,0,.517,.467,.76);
            chair.Rod(new V3(),new V3(0,.074,0),.333,0x391f3d,18,.227);
            chair.Rod(new V3(0,.071,0),new V3(0,.513,0),.061,0xf5c38e,10);
            chair.SoftBox(0,.506,0,.644,.122,.568,0xd64162,.156);
            chair.SoftBox(0,.573,0,.627,.081,.542,0xff8884,.138);
            chair.Box(0,.709,-.239,.209,.242,.079,0x7d3057);
            Plate(chair.Place(0,.834,-.227),.583,.382,.137,.126,0xea4065);
            Plate(chair.Place(0,.839,-.164),.486,.306,.044,.087,0xff8a94);
            chair.Rod(new V3(.367,0,.117),new V3(.367,.812,.117),.018,0x39263e,6);
            chair.Rod(new V3(.366,.812,.117),new V3(.193,1.016,.138),.019,0x2e273b,6);
            chair.Rod(new V3(.2,.996,.133),new V3(.118,1.057,.154),.05,0x693758,8);
            chair.SoftBox(.346,.026,.117,.127,.052,.164,0x4c263f);
            var prompt=stand.Place(-.567,.71,-.696,1.674);
            prompt.SoftBox(0,.037,0,.633,.074,.345,0x352539);
            prompt.Rod(new V3(0,.07,0),new V3(0,1.017,0),.037,0x592e4e,9);
            Plate(prompt.Place(0,1.029,0),.707,.484,.063,.058,0x341e39);
            prompt.Panel(0,1.029,.034,.625,.406,0x1d1b32);
            for(int i=-2;i<=2;i++)
            {
                double w=.338+.082*Math.Cos(4.2*i);
                prompt.Panel(w*.5-.253,1.032+.066*i,.038,w,.024,i==0?0xffab68:0xc0adcc);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var arm=t.Place(s*.406,.715,0);
                arm.SoftBox(0,.027,0,.314,.054,.349,0x522141,.043);
                arm.Rod(new V3(0,.028,0),new V3(s*.183,.543,0),.039,0xeb6673,8);
            }
            var ring=t.Place(0,1.789,0);
            Hoop(ring,.985,.797,.172,0xa52d5a,0xff8b61,0,Pi*2,48);
            for(int s=-1;s<=1;s+=2)
            {
                var side=ring.Place(0,0,s*.081,s<0?Pi:0);
                Hoop(side,.938,.839,.051,0xffb47f,0xfffddc,0,Pi*2,48);
            }
            var tripod=t.Place(0,.711,.191);
            for(int i=0;i<3;i++)
            {
                var leg=tripod.Place(0,0,0,i*Pi*2/3);
                leg.Rod(new V3(0,.024,.401),new V3(0,.54,.041),.04,0x38283f,7);
                leg.Rod(new V3(0,.114,.34),new V3(0,.327,.19),.046,0x6a5368,7);
                leg.SoftBox(0,.037,.406,.099,.074,.151,0x42283f);
            }
            tripod.SoftBox(0,.584,0,.326,.153,.279,0x24203a,.04);
            tripod.Box(0,.693,0,.063,.142,.094,0xd6ac91);
            Camera(tripod.Place(0,.962,0,-.226));
        }

        private static void Camera(OfficeMesh t)
        {
            t.SoftBox(0,0,0,.549,.437,.542,0x33263d,.066);
            t.SoftBox(0,.207,-.064,.232,.097,.219,0x412b46,.027);
            t.SoftBox(0,.276,-.057,.211,.065,.132,0xe5394c);
            t.Panel(0,.279,.011,.158,.036,0xff9a67);
            t.SoftBox(-.278,.011,.031,.125,.297,.385,0x191c2f,.052);
            t.Rod(new V3(0,0,.171),new V3(0,0,.432),.185,0x17192b,20,.213);
            Hoop(t.Place(0,0,.313),.207,.19,.021,0xd09c73,0xed4062,0,Pi*2,20);
            Hoop(t.Place(0,0,.431),.22,.173,.06,0x553950,0x85506a,0,Pi*2,20);
            t.Disk(0,0,.435,.169,.169,0x190f25,20);
            t.Disk(0,0,.439,.132,.132,0x35435d,18);
            t.Disk(-.017,.008,.441,.104,.104,0x182439,16);
            t.Disk(-.071,.084,.444,.051,.041,0xc0ffff,12);
            t.Disk(.074,-.067,.444,.019,.019,0x77aecc,8);
            t.Panel(0,0,-.274,.418,.268,0x211e38,0xac3e57);
            t.Panel(0,0,-.276,.276,.138,0xff98a6,0xff6647);
            t.Panel(0,.116,-.278,.08,.019,0xffbe64);
        }

        private static void StudioMeter(OfficeMesh t,int tick)
        {
            // Animated audio meter on the camera's clapper slate, not a HUD bar.
            var board=t.Place(.581,1.586,.414);
            board.Box(0,0,0,.392,.261,.052,0x261d39);
            for(int i=0;i<6;i++)
            {
                double h=.059+.109*(.5+.5*Math.Sin(i*2.7+tick*(.093+i*.01)));
                board.Panel((i-2.5)*.053,h*.5-.093,.029,.035,h,0xffcc66,0xe83e5d);
            }
            var clap=board.Place(-.183,.132,0).Tilt(.22+.22*Math.Cos(tick*.069));
            clap.Box(.182,0,0,.397,.063,.058,0x312138);
            for(int i=0;i<4;i++)clap.Place(.029+.093*i,0,.031).Tilt(-.25).Panel(0,0,0,.048,.061,0xffebcc);
            board.Box(-.134,-.517,0,.028,.788,.029,0x302336);
        }

        private static void ControlRoom(OfficeMesh t,double w)
        {
            t.Box(0,2.073,-.052,w-.094,.082,.122,0x501b3c);
            for(int s=-1;s<=1;s+=2)
            {
                var mount=t.Place(s*(w*.5-.236),2.289,-.102);
                mount.Box(0,.271,0,.045,1.142,.044,0x67324a);
                mount.Box(0,0,0,.344,.281,.12,0x462139);
                Hoop(mount.Place(0,0,.082),.156,.116,.106,0x331836,0xda647f,0,2*Pi,16);
                mount.Disk(0,0,.114,.117,.117,0xffddb4,16);
            }
            for(int i=-1;i<=1;i++)
            {
                var monitor=t.Place(i*1.012,1.707,-.121,-i*.146);
                monitor.Box(0,.296,-.106,.108,.445,.11,0x35203c);
                Plate(monitor,.942,.567,.115,.056,0x2d1f39);
                monitor.Panel(0,0,.061,.877,.485,0xa05477,0x3f254a);
                if(i==0)
                {
                    monitor.Disk(0,.056,.069,.077,.081,0xffe6be,12);
                    monitor.Disk(0,-.116,.068,.134,.093,0x381e3f,12);
                    for(int s=-1;s<=1;s+=2)
                        monitor.Panel(.271*s,0,.065,.016,.372,0xffb697);
                }
                else for(int j=0;j<12;j++)
                {
                    double h=.059+.257*Math.Abs(Math.Sin(i+j*.749));
                    monitor.Panel((j-5.5)*.064,h*.5-.169,.066,.037,h,0xffb058,0xf8627f);
                }
                monitor.Panel(.304,.186,.069,.15,.033,0xffdae4);
            }
        }

        // This is a fixed greenhouse air intake behind a screen, without any
        // directional markings or moving streamers like the actual floor toy.
        private static void RoofIntake(OfficeMesh t,double width)
        {
            var shaft=t.Place(0,1.338,-.429);
            Plate(shaft,1.722,1.742,.543,.251,0x296153);
            shaft.Disk(0,0,.274,.813,.813,0x102e35,32);
            Hoop(shaft.Place(0,0,.323),.833,.716,.121,0x689976,0xffe8b3,0,2*Pi,32);
            for(int i=0;i<4;i++)
            {
                var fin=shaft.Place(0,0,.307).Tilt(i*Pi*.5+.462);
                fin.Quad(new V3(-.052,.124,0),new V3(.057,.142,.017),new V3(.193,.605,.006),
                    new V3(-.035,.689,0),0x726159,0xffcd94,0xffe4ba,0xb99875);
            }
            for(int i=0;i<4;i++)
                Hoop(shaft.Place(0,0,.351),.696-i*.134,.682-i*.134,.018,0xa9a698,0xa3a991,0,Pi*2,28);
            for(int i=0;i<6;i++)
                shaft.Tilt(i*Pi/6).Box(0,0,.367,.019,1.46,.017,0x9caba3);
            shaft.Rod(new V3(0,0,.311),new V3(0,0,.411),.142,0x9b805f,14,.111);
            for(int s=-1;s<=1;s+=2)
            {
                var post=t.Place(s*(width*.5-.369),1.032,-.531);
                post.Rod(new V3(0,-.416,0),new V3(0,.967,0),.059,0x24604d,9);
                for(int i=0;i<11;i++)
                    Blade(post.Place(0,.052*i,0,i*2.39),.112,.33,.298+.082*(i%4),i+2);
                Bloom(post.Place(0,.911,.084),.122);
            }
        }

        private void Conservatory(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.719,0x328068,0xffe6bc,.147);
            for(int s=-1;s<=1;s+=2)
            {
                var apron=stand.Place(0,.436,s*(b.Depth*.5-.022),s<0?Pi:0);
                apron.Panel(0,0,0,b.Width-.38,.392,0x36996c,0x235444);
                for(int i=-7;i<=7;i++)
                    apron.Box(i*.23,0,0,.119,.36,.025,0x449d72);
            }
            stand.Tile(0,.721,0,b.Width-.221,b.Depth-.208,0x513334,0x533c2a);
            for(int i=-1;i<=1;i++)
            {
                var bed=stand.Place(-1.217,.725,i*.638,i*1.35);
                for(int k=0;k<8;k++)
                    Blade(bed.Place(0,0,0,k*2.41),.154,.218+.033*(k%5),.391+.125*(k%4),k);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var beam=t.Place(.972*s,1.149,0);
                beam.SoftBox(0,0,0,.142,.873,.256,0x23614d,.042);
                beam.Box(0,0,.126,.041,.846,.017,0xffdd8d);
                beam.SoftBox(0,-.34,0,.294,.179,.331,0xcdb283,.073);
                for(int i=0;i<5;i++)
                {
                    var knot=beam.Place(0,(i-2)*.164,0,1.96*i);
                    Blade(knot,.11,.203,.286,i+1);
                    Blade(knot.Place(0,0,0,Pi),.106,.198,.177,i+2);
                }
            }
            var arch=t.Place(0,1.566,0);
            Hoop(arch,1.068,.875,.242,0x185246,0x418c5a,0,Pi,26);
            Hoop(arch.Place(0,0,.114),.948,.898,.046,0xd19751,0xffec94,0,Pi,26);
            for(int i=0;i<23;i++)
            {
                var branch=arch.Tilt(i*Pi/22-Pi*.5).Place(0,1.017,0);
                for(int s=-1;s<=1;s+=2)
                {
                    var leaf=branch.Place(0,0,0,s<0?Pi:0).Tilt(.5*Math.Cos(i*.84));
                    Blade(leaf,.138,.26,.151,i+3);
                    Blade(leaf.Place(0,0,.031,.453),.112,.275,-.139,i+2);
                }
                if(i%5==1) Bloom(branch.Place(0,-.047,.236),.079);
            }
            // A single very conscientious pot plant wears a company lanyard.
            t.Contact(0,.73,0,.677,.456,.84);
            t.Rod(new V3(0,.738,0),new V3(0,1.189,0),.302,0xffc073,14,.431);
            t.Rod(new V3(0,1.137,0),new V3(0,1.259,0),.467,0xe56934,14);
            t.Rod(new V3(0,1.256,0),new V3(0,1.271,0),.413,0x653a2b,14);
            for(int s=-1;s<=1;s+=2)
            {
                t.Rod(new V3(s*.269,1.249,.379),new V3(0,1.039,.479),.026,0x136472,7);
                t.Rod(new V3(s*.562,.739,.011),new V3(s*.562,1.047,.011),.049,0x213c43,8);
                Orb(t.Place(.562*s,1.081,.011),.093,.103,.093,0xffdb70,9);
            }
            Plate(t.Place(0,.971,.497),.342,.221,.039,.033,0xfff4d0);
            t.Panel(0,1.038,.521,.309,.041,0xf58448);
            t.Disk(-.079,.956,.521,.048,.048,0x297670,9);
            t.Panel(.042,.971,.521,.124,.019,0x35455c);
            t.Panel(.046,.927,.521,.104,.013,0x35455c);
        }

        private static void Sway(OfficeMesh t,int tick)
        {
            double phase=(tick%150)*(2*Pi/150);
            var bush=t.Place(0,1.264,0).Tilt(.082*Math.Sin(phase));
            for(int i=0;i<9;i++)
                Blade(bush.Place(0,0,0,i*2.39),.152,.361+.083*(i%3),.064+.048*i,i);
            var stem=bush.Place(0,0,.03).Tilt(.049*Math.Cos(phase+.2));
            stem.Rod(new V3(),new V3(.034,.842,.031),.024,0x548130,6);
            // This employee is paid to face the sun. Keep the whole corolla
            // above the leaf tips, including the lowest point of the sway.
            var head=stem.Place(.034,.845,.035).Tilt(.123*Math.Sin(phase-.4));
            for(int i=0;i<8;i++)
            {
                var petal=head.Tilt(i*Pi*.25);
                for(int j=0;j<8;j++)
                {
                    double a=j*Pi*.25,b=a+Pi*.25;
                    var p=new V3(.073*Math.Cos(a),.154+.096*Math.Sin(a),0);
                    var q=new V3(.073*Math.Cos(b),.154+.096*Math.Sin(b),0);
                    int color=j<4?0xffbe38:0xfd7b24;
                    petal.Tri(p,q,new V3(0,.15,.049),color);
                    petal.Tri(q,p,new V3(0,.15,-.049),color);
                }
            }
            head.Rod(new V3(0,0,-.051),new V3(0,0,.051),.134,0xde5e1b,16);
            for(int s=-1;s<=1;s+=2)
            {
                var face=head.Place(0,0,s*.053,s<0?Pi:0);
                face.Disk(0,0,0,.119,.119,0xffdb5d,16);
                for(int k=-1;k<=1;k+=2) face.Disk(k*.05,.026,.004,.013,.024,0x793933,7);
                Hoop(face.Place(0,-.005,.004),.044,.027,.008,0x833933,0x873230,Pi+.25,Pi-.5,6);
            }
        }

        private static void Bloom(OfficeMesh m,double r)
        {
            for(int i=0;i<7;i++)
            {
                var petal=m.Tilt(2*Pi*i/7);
                petal.Disk(0,r*.58,.011,r*.279,r*.465,i%2==0?0xff8c43:0xffb93c,8);
            }
            m.Rod(new V3(0,0,-.027),new V3(0,0,.043),.419*r,0xc36226,12);
            m.Disk(0,0,.045,r*.368,r*.368,0xffda49,12);
        }

        private static readonly int[] Foliage={0x8dbf33,0x438541,0x418b55,0xbcc849,0x71ae37,0x19624b};

        private static void Blade(OfficeMesh t,double w,double length,double rise,int k)
        {
            int leaf=Foliage[k%Foliage.Length];
            var mid=new V3(0,rise*.801+.096,length*.46);
            var tip=new V3(0,rise,length);
            for(int s=-1;s<=1;s+=2)
            {
                int light=OfficeMesh.Mix(leaf,0xe7ee72,s==1?.11:.53);
                var edge=mid+new V3(w*s,-.073,-.049);
                var next=mid+new V3(w*.817*s,.037,.104);
                t.Tri(new V3(),edge,mid,OfficeMesh.Mix(leaf,0x073650,.35));
                t.Quad(mid,edge,next,tip,leaf,light,light,leaf);
            }
        }

        internal void StudioWall(OfficeMesh t,double w,double d,double height)
        {
            double half=d*.5;
            t.SoftBox(0,.134,0,w,.268,d,0x54243f,.079);
            t.SoftBox(0,.277,0,w-.061,.084,d-.042,Color,.063);
            t.Box(0,(height+.321)*.5,0,w-.11,height-.306,.123,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                var scene=t.Place(0,0,0,s<0?Pi:0);
                scene.Panel(0,.19,half+.003,w-.268,.035,0xff8677);
                scene.Panel(0,(height+.312)*.5,.065,w-.17,height-.311,0xe83963,0xff9a73);
                // Sweep the coloured stage into the wall with a rounded cove.
                double r=Math.Min(.451,half-.148);
                for(int i=0;i<7;i++)
                {
                    double a=i*Pi/14,b=(i+1)*Pi/14;
                    double y=.323+r*(1-Math.Sin(a)),z=.068+r*(1-Math.Cos(a));
                    double v=.323+r*(1-Math.Sin(b)),u=.068+r*(1-Math.Cos(b));
                    int ca=OfficeMesh.Mix(0xff896d,0xc44869,i/7.0);
                    int cb=OfficeMesh.Mix(0xff896d,0xc44869,(i+1)/7.0);
                    double end=.5*w-.085;
                    scene.Quad(new V3(-end,y,z),new V3(end,y,z),new V3(end,v,u),new V3(-end,v,u),ca,ca,cb,cb);
                }
                if(height<1.6)
                {
                    for(int i=-2;i<=2;i++)
                    {
                        var display=scene.Place(i*w*.188,.926,half*.48);
                        Plate(display,.86,.481,.072,.054,0x342040);
                        display.Box(0,-.441,0,.064,.412,.092,Ink);
                        display.Panel(0,0,.039,.773,.391,0x482240,0xb63b60);
                        display.Disk(.257,.107,.041,.046,.046,0xff6952,9);
                        display.Panel(-.121,-.086,.041,.417,.027,0xffbb95);
                        display.Panel(-.175,.041,.041,.328,.04,0xffdfac);
                    }
                    continue;
                }
                var lens=scene.Place(0,1.371,.112);
                Hoop(lens,.601,.542,.079,0xbf3655,0xffdfab,0,Pi*2,36);
                lens.Disk(0,0,.042,.483,.483,0x922547,32);
                lens.Tri(new V3(-.14,.242,.051),new V3(-.14,-.242,.051),new V3(.263,0,.051),0xfff0cc);
                for(int j=-1;j<=1;j+=2)
                {
                    var end=scene.Place(j*w*.439,1.371,.076);
                    for(int k=-1;k<=1;k+=2)
                    {
                        end.Panel(-j*.17,.505*k,0,.34,.033,0xffddaa);
                        end.Panel(0,.363*k,0,.033,.316,0xffddaa);
                    }
                    for(int i=0;i<11;i++)
                    {
                        double x=j*(.827+i*(w*.434-1.071)/11);
                        double h=.094+.496*Math.Abs(Math.Sin(i*1.814+.37));
                        scene.Panel(x,1.386,.079,.053,h,0xffdba8,0xffae86);
                    }
                }
            }
            if(height<1.6) return;
            t.Box(0,height+.027,0,w,.089,.215,0x46213d);
            t.Box(0,2.658,0,w-.088,.077,.157,0x452542);
            int n=(int)Math.Round(w/.631);
            for(int i=0;i<n;i++)
            {
                double x=w*((i+.5)/n-.5),halfStep=w/(2*n);
                int s=i%2==0?1:-1;
                t.Rod(new V3(x-halfStep*s,height,0),new V3(x+halfStep*s,2.658,0),.029,0x9b5766,5);
            }
            for(int i=-1;i<=1;i++)
            {
                var light=t.Place(i*w*.348,2.437,0);
                light.Box(0,.203,0,.104,.23,.112,0x612343);
                light.Box(0,.403,0,.041,.639,.053,0x52314a);
                for(int s=-1;s<=1;s+=2)
                {
                    var unit=light.Place(0,0,s*.269,s<0?Pi:0);
                    unit.Box(0,0,-.122,.482,.244,.391,0x2d233b);
                    unit.Panel(0,0,.076,.42,.195,0xffcd85,0xfff1d8);
                    unit.Panel(0,.165,-.024,.118,.049,0xff3752);
                }
            }
        }

        internal void Trellis(OfficeMesh t,double w,double d)
        {
            t.SoftBox(0,.061,0,w-.089,.122,d-.087,0x283739,.042);
            t.SoftBox(0,.302,0,w-.043,.391,d-.043,0xf5c289,.106);
            t.SoftBox(0,.467,0,w,.128,d,Ink,.074);
            t.Tile(0,.533,0,w-.129,d-.164,0x4c3431);
            double pitch=(w-.216)/4;
            for(int i=0;i<=4;i++)
            {
                var trunk=t.Place((i-2)*pitch,.532,0);
                trunk.SoftBox(0,.863,0,.163,1.726,.207,0x20503d,.043);
                trunk.Box(0,.886,.098,.039,1.606,.019,0xc69e5d);
                if(i==4) continue;
                for(int j=0;j<4;j++)
                {
                    double x=pitch*j/4;
                    int s=j%2==0?1:-1;
                    trunk.Rod(new V3(x,.045,0),new V3(x+pitch*.25,1.687,0),.031,0x4e8456,5);
                    trunk.Rod(new V3(x,1.687,0),new V3(x+pitch*.25,.045,0),.031,0x2c5a4d,5);
                    var plant=trunk.Place(.461+j*(pitch-.922)/3,0,s*.373);
                    for(int k=0;k<8;k++)
                        Blade(plant.Place(0,0,0,k*2.39),.139,.354+.082*(k%3),.253+.087*(k%5),i+k);
                    if(j==1)
                    {
                        plant.Rod(new V3(),new V3(0,.775,0),.014,0x638d37,5);
                        Bloom(plant.Place(0,.775,0),.146);
                    }
                }
                var pendant=trunk.Place(.5*pitch,1.526,.072);
                pendant.Rod(new V3(0,.015,0),new V3(0,.296,0),.019,Ink,6);
                Orb(pendant,.119,.155,.119,0xffda73,10);
            }
            t.SoftBox(0,2.324,0,w,.178,.483,0x34604c,.064);
            for(int i=0;i<28;i++)
            {
                double x=(i-13.5)*(w-.747)/27;
                var leaf=t.Place(x,2.34,0,.176*Math.Sin(i));
                for(int s=-1;s<=1;s+=2)
                {
                    var vine=leaf.Place(0,0,0,s<0?Pi:0);
                    Blade(vine,.269,.481,.081+.18*Math.Sin(i*2.965),i+2);
                    Blade(vine.Place(.046,.018,0,.398),.191,.481,-.221,i+1);
                }
            }
        }
    }
}
