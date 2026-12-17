using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class DepartmentArt
    {
        private void SteamKitchen(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.814,0xdd4d25,0xffdc92,.154);
            for(int s=-1;s<=1;s+=2)
            {
                var grill=stand.Place(0,.438,s*(b.Depth*.5-.022),s<0?Pi:0);
                for(int i=-8;i<=8;i++)
                {
                    var rib=grill.Place(i*.196,0,0);
                    rib.Box(0,0,0,.088,.471,.034,0xe98836);
                    rib.Panel(0,-.076,.019,.058,.227,0xffca4c,0xed7131);
                }
                Bento(stand.Place(-1.28,.815,s*.717,-s*.134),s<0);
                LunchTray(stand.Place(-1.28,.815,s*.198,s>0?0:Pi));
            }
            t.Contact(0,.005+.814,0,1.228,1.211,.8);
            t.Rod(new V3(0,.812,0),new V3(0,.962,0),.792,0x56333a,28,.918);
            t.Rod(new V3(0,.956,0),new V3(0,1.044,0),.984,0xe59933,32);
            t.Rod(new V3(0,1.042,0),new V3(0,1.084,0),.963,0xffffac,32);
            for(int i=0;i<2;++i)
            {
                var layer=t.Place(0,1.079+i*.315,0,i*.301);
                Basket(layer,.923,.312);
            }
            t.Rod(new V3(0,1.691,0),new V3(0,1.697,0),.854,0x91512d,28);
            Bao(t.Place(.004,1.696,-.315,.026),.475,false);
            Bao(t.Place(-.386,1.683,.336,-.046),.377,false);
            Bao(t.Place(.373,1.694,.353,.097),.432,true);
            // Brass support behind the buns holds up the skew lid.
            for(int s=-1;s<=1;s+=2)
                t.Rod(new V3(s*.416,1.61,-.605),new V3(s*.416,2.38+s*.127,-.58),
                    .031,0xbd6e26,8);
            var lid=t.Place(-.121,2.388,-.109).Tilt(.295);
            Basket(lid,.918,.178);
            lid.Rod(new V3(0,.008,0),new V3(0,-.011,0),.831,0xa65a28,28);
            for(int k=-5;k<=5;k++)
            {
                double x=k*.136,run=Math.Sqrt(.642-x*x);
                lid.Box(x,-.013,0,.13,.024,run*2,k%2==0?0xc57931:0xe49947);
            }
            Hoop(lid.Place(0,.171,.165),.218,.142,.094,0x9b4820,0xffbc53,0,Pi,12);
        }

        private static void Basket(OfficeMesh t,double r,double h)
        {
            const int n=36;
            t.Rod(new V3(0,0,0),new V3(0,h,0),r,0xf6a144,n);
            t.Rod(new V3(0,0,0),new V3(0,.033,0),r+.005,0xa95827,n);
            t.Rod(new V3(0,h-.039,0),new V3(0,h+.005,0),r+.019,0xffcf6c,n);
            t.Rod(new V3(0,.036,0),new V3(0,.051,0),r+.006,0xffb354,n);
            for(int i=0;i<6;i++)
            {
                var band=t.Place(0,0,0,i*Pi/3+.197).Place(0,0,r);
                band.Box(0,h*.53,0,.061,h*.921,.037,0xba6125);
                band.Panel(.017,h*.525,.021,.011,h*.874,0xffcd6f);
                for(int s=-1;s<=1;s+=2)
                {
                    band.Box(0,h*(.552+.226*s),.024,.12,.028,.034,0x783c27);
                    band.Disk(.033,h*(.552+.226*s),.043,.011,.011,0xffdb75,7);
                }
            }
        }

        private static readonly double[] BunR={.69,.963,1,.846,.569,.243,.063};
        private static readonly double[] BunY={0,.256,.523,.889,1.134,1.332,1.22};
        private static readonly int[] Dough={0xbf6d36,0xe5995a,0xffd797,0xffeac3,0xffedcd,0xfff8d7,0xb64d24};

        private static V3 Pleat(int i,int j)
        {
            double a=Pi*i/8,r=BunR[j]*(i%2==0?1:1-.006*j*j);
            return new V3(Math.Cos(a)*r,BunY[j]-(i%2==0?0:j*.016),Math.Sin(a)*r);
        }

        private static void Bao(OfficeMesh parent,double size,bool asleep)
        {
            var t=parent.Scale(size,size,size);
            for(int i=0;i<16;i++)
            {
                for(int j=0;j<6;j++)
                {
                    int lower=Dough[j],upper=Dough[j+1];
                    double fold=.024*j;
                    t.Quad(Pleat(i,j),Pleat(i+1,j),Pleat(i+1,j+1),Pleat(i,j+1),
                        OfficeMesh.Mix(lower,0xc96b31,i%2==0?0:fold),
                        OfficeMesh.Mix(lower,0xc96b31,i%2==0?fold:0),
                        OfficeMesh.Mix(upper,0xb45b31,i%2==0?fold*4:0),
                        OfficeMesh.Mix(upper,0xb45b31,i%2==0?0:fold*4));
                }
                t.Tri(Pleat(i,6),Pleat(i+1,6),new V3(0,1.187,0),0xc8763d);
            }
            if(!asleep) return;
            for(int s=-1;s<=1;s+=2)
            {
                var eye=t.Place(0,0,0,.358*s).Place(0,.622,.949);
                Hoop(eye.Place(0,.041,0),.152,.092,.057,0x632633,0x54283a,Pi+.296,Pi-.592,7);
                t.Place(0,0,0,.588*s).Disk(0,.436,.978,.115,.056,0xff9f74,12);
            }
            t.Disk(0,.402,.99,.074,.066,0x672c2c,9);
            Orb(t.Place(.029,.309,1.007),.04,.086,.049,0xbcebed,8);
        }

        // Two china-white steam curls rise out of the gap. A kink travels
        // upward rather than rotating the food or moving the whole viewport.
        private static void Steam(OfficeMesh t,int tick)
        {
            for(int i=0;i<2;i++)
            {
                var curl=t.Place(.599+i*.24,2.094-i*.028,.587-i*.035);
                V3 prev=new V3();
                for(int j=1;j<=12;j++)
                {
                    double a=j/12.0,phase=a*7.4-tick*.045+2.7*i;
                    var point=new V3(.088*Math.Sin(phase)*a+.073*a,a*(.778-.155*i),.063*a*Math.Cos(phase));
                    double r=.006+.053*Math.Sin(Pi*(a-.04));
                    curl.Rod(prev,point,r,0xffefd7,6,j==12?.003:r);
                    prev=point;
                }
            }
        }

        internal static void Bento(OfficeMesh t,bool closed)
        {
            t.Contact(0,.004,0,.459,.285,.72);
            t.SoftBox(0,.092,0,.654,.181,.393,0x117d85,.061);
            t.SoftBox(0,.161,0,.665,.049,.401,0x95ead2,.054);
            if(closed)
            {
                t.SoftBox(0,.198,0,.675,.075,.405,0x41bdb2,.048);
                t.Box(0,.218,0,.096,.043,.423,0xffc444);
                t.Box(0,.155,.211,.105,.086,.034,0xffca47);
                t.Panel(0,.151,.23,.053,.019,0x96422f);
                t.Tile(-.169,.237,0,.148,.141,0xfff4da);
            }
            else
            {
                t.Tile(0,.187,0,.611,.317,0xffdfa4);
                Orb(t.Place(-.13,.185,0),.134,.05,.119,0xfffaeb,10);
                Orb(t.Place(-.143,.224,0),.063,.043,.061,0xffaa14,9);
                for(int i=0;i<4;i++)
                    Orb(t.Place(.079+i%2*.123,.2,(i/2-.5)*.136),.062,.062,.066,
                        i==0?0x9db54c:i%2==0?0xdc4424:0x9f4d26,8);
            }
        }

        private static void LunchTray(OfficeMesh t)
        {
            t.Contact(0,.002,0,.44,.319,.65);
            t.SoftBox(0,.02,0,.744,.04,.438,0x773c2f,.052);
            t.Rod(new V3(-.119,.043,0),new V3(-.119,.201,0),.102,0xffead0,12,.19);
            t.Rod(new V3(-.119,.197,0),new V3(-.119,.211,0),.199,0xd66a31,12);
            t.Rod(new V3(-.119,.209,0),new V3(-.119,.214,0),.177,0xffab3d,12);
            for(int s=-1;s<=1;s+=2)
            {
                t.Rod(new V3(.239+s*.024,.062,-.18),new V3(.196+s*.022,.062,.18),
                    .013,0xf5c580,6,.007);
                Orb(t.Place(-.119+s*.072,.219,s*.073),.042,.011,.031,0x669437,7);
            }
        }

        private void SortingGate(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.71,0x324764,0xf6aa23,.062);
            for(int s=-1;s<=1;s+=2)
            {
                var side=stand.Place(0,.418,s*(b.Depth*.5-.025),s<0?Pi:0);
                Caution(side.Place(0,0,.005),2.58,.294);
                var cage=stand.Place(-1.095,.713,.662*s,s<0?Pi:0);
                cage.Box(0,.051,0,.645,.102,.946,0x2d3e56);
                for(int i=-1;i<=1;i+=2)
                {
                    cage.Box(i*.304,.359,0,.036,.69,.041,0xeaae39);
                    cage.Box(0,.679,i*.428,.62,.053,.046,0xeaae39);
                    for(int j=-2;j<=2;j++) cage.Box(i*.305,.377,.204*j,.029,.617,.026,0x8eacbf);
                    cage.Box(i*.302,.679,0,.063,.071,.913,0xffbb27);
                    Carton(cage.Place(0,.103,i*.223,.026),.492,.384,.395);
                }
            }
            Conveyor(t.Place(0,.707,.521),1.146,.746);
            SortingArch(t.Place(0,.708,.125),1.88);
            Carton(t.Place(-.116,.842,.689,.062),.415,.327,.326);
            var carton=LargeBox(t);
            carton.SoftBox(0,0,0,1.618,1.202,1.123,0xd49456,.061);
            for(int s=-1;s<=1;s+=2)
            {
                var side=carton.Place(0,0,s*.563,s<0?Pi:0);
                side.Panel(0,0,0,1.514,1.173,0xecad72,0xbd7044);
                side.Panel(0,.197,.005,1.569,.197,0xffda43,0xf69a11);
                side.Panel(0,.282,.008,1.566,.013,0xffef99);
                side.Panel(.093,0,.009,.246,1.177,0xffe563,0xf5aa0b);
                side.Panel(.173,0,.012,.014,1.161,0xffea65);
                var ticket=side.Place(-.44,-.231,.012).Tilt(.097);
                ticket.Box(0,0,0,.436,.338,.013,0xffebc3);
                Barcode(ticket.Place(0,-.079,.009));
                ticket.Panel(-.043,.081,.009,.279,.026,0x45323a);
                ticket.Panel(-.064,.031,.009,.24,.011,0x774538);
                // Twin fragile-goods emblems, plus two crooked inspection stamps.
                for(int k=0;k<2;k++)
                {
                    var stamp=side.Place(.371+k*.219,-.153-.14*k,.014).Tilt(-.182+.271*k);
                    Hoop(stamp,.123,.106,.017,0x993927,0xbd3517,0,2*Pi,16);
                    stamp.Panel(0,0,.011,.219,.039,0xb5341f);
                }
                var band=carton.Place(s*.81,.2,0,s*Pi*.5);
                band.Panel(0,0,0,1.021,.196,0xffda4a,0xdf7d22);
                band.Panel(0,-.542,0,.504,.161,0x834326,0x513242);
                band.Panel(0,-.56,.003,.48,.106,0x4c2633);
                carton.Tile(.093,.602*s,0,.246,1.072,0xffc722);
                carton.Tile(.093,.604*s,0,.009,1.05,0xd38428);
            }
            for(int i=0;i<2;i++)
            {
                var stop=t.Place((i==0?-.884:.894),1.393,.002);
                stop.SoftBox(0,0,0,.084,.122,.759,0xf3b823,.033);
            }
            for(int i=-3;i<=3;i++)
            {
                double x=i*.202;
                var wheel=t.Place(x,1.392-.085*x,.061);
                wheel.Rod(new V3(0,0,-.331),new V3(0,0,.332),.098,0x35455d,12);
                wheel.Disk(0,0,.334,.066,.066,0x7d93a7,12);
                wheel.Disk(0,0,.336,.025,.025,0x223447,8);
            }
        }

        private static OfficeMesh LargeBox(OfficeMesh t)
        {
            return t.Place(-.016,2.06,-.087,-.189).Tilt(-.131);
        }

        private static void Scanner(OfficeMesh t,int tick)
        {
            var box=LargeBox(t);
            double y=.422*Math.Sin(tick*.039);
            box.Panel(0,y,.594,1.566,.046,0xff643f,0xdd3728);
            box.Panel(0,y,.595,1.572,.019,0xffea8c);
            for(int s=-1;s<=1;s+=2)
            {
                var head=box.Place(.835*s,y,.531);
                head.Box(0,0,0,.096,.169,.257,0x273446);
                head.Panel(0,0,.131,.058,.087,0xffb533);
            }
        }

        private static void Barcode(OfficeMesh t)
        {
            for(int i=0;i<15;i++) t.Panel((i-7)*.021,0,0,i%5==1?.018:i%3==0?.014:.006,.094,0x482b2c);
        }

        internal static void Carton(OfficeMesh t,double w,double h,double d)
        {
            t.Contact(0,.002,0,w*.71,d*.72,.52);
            t.SoftBox(0,h*.5,0,w,h,d,0xcb8850,.024);
            t.Tile(0,h+.002,0,w*.21,d-.014,0xfacd65);
            t.Panel(0,h*.853,d*.5+.002,w*.21,h*.292,0xf7ba4f);
            t.Panel(-w*.208,h*.418,d*.5+.003,w*.364,h*.417,0xffdfae);
            for(int i=0;i<6;i++)
                t.Panel(w*(i*.046-.325),h*.394,d*.5+.005,w*(i%2==0?.02:.033),h*.152,0x604135);
        }

        private static void Caution(OfficeMesh face,double w,double h)
        {
            face.Panel(0,0,0,w,h,0xffcc37,0xf7a315);
            int n=(int)Math.Max(2,Math.Round(w/.32));
            double d=w/n;
            for(int i=0;i<n;++i)
            {
                double x=-w*.5+i*d;
                face.Quad(new V3(x,-h*.5,.003),new V3(x+d*.52,-h*.5,.003),
                    new V3(x+d,h*.5,.003),new V3(x+d*.48,h*.5,.003),0x212d43);
            }
        }

        private static void Conveyor(OfficeMesh t,double w,double d)
        {
            t.Box(0,.034,0,w,.068,d,0x27374f);
            for(int s=-1;s<=1;s+=2)
            {
                t.Box((w*.5-.074)*s,.079,0,.136,.154,d,0x3f5069);
                t.Box((w*.5-.072)*s,.159,0,.122,.019,d,0xffbe28);
            }
            int n=(int)Math.Ceiling(d/.117);
            for(int j=0;j<n;j++)
            {
                double z=d*((j+.5)/n-.5);
                t.Rod(new V3(.119-w*.5,.082,z),new V3(w*.5-.119,.082,z),.05,0xbad2d8,10);
            }
        }

        private static void SortingArch(OfficeMesh t,double w)
        {
            t.Box(0,.349,-.195,w,.666,.456,0x182739);
            t.SoftBox(0,.589,.006,w+.068,.149,.813,0x486076,.042);
            for(int s=-1;s<=1;s+=2)
            {
                var foot=t.Place(s*(w*.5-.171),.29,.116);
                foot.SoftBox(0,0,0,.34,.576,.574,0x233d55,.054);
                Caution(foot.Place(0,-.058,.29),.242,.388);
                t.Box(s*.394,.526,.452,.362,.049,.039,0xffc34f);
                t.Panel(s*.394,.522,.474,.298,.031,0xfff1b1);
            }
            for(int k=-2;k<=2;k++)
                t.Tile(k*.247,.509,.25,.189,.236,0xffcf55);
        }

        internal void PickupCounter(OfficeMesh t,double w,double d)
        {
            bool parcels=Number==8;
            t.SoftBox(0,.087,0,w-.11,.174,d-.104,0x303047,.063);
            t.SoftBox(0,.441,0,w-.047,.602,d-.049,Ink,.055);
            t.SoftBox(0,.774,0,w,.091,d,parcels?0xfab42c:0xffe6ae,.049);
            for(int s=-1;s<=1;s+=2)
            {
                var side=t.Place(s*(w*.5-.022),.423,0,s*Pi*.5);
                side.Panel(0,-.024,.005,d-.148,.402,Color,Ink);
                side.Panel(0,.231,.006,d-.098,.041,Light);
                var face=t.Place(0,0,s*(d*.5-.029),s<0?Pi:0);
                for(int i=-2;i<=2;i++)
                {
                    var door=face.Place(i*(w-.142)/5,.451,.013);
                    door.Panel(0,0,0,(w-.18)/5,.491,Color,OfficeMesh.Mix(Color,Ink,.53));
                    door.Box(0,.179,.008,.173,.027,.039,Ink);
                }
                if(parcels)
                {
                    var belt=face.Place(0,.819,-.669);
                    Conveyor(belt,2.573,1.31);
                    SortingArch(belt.Place(0,0,-.24),2.74);
                    Carton(belt.Place(-.655,.951-.819,.369,.084),.627,.364,.438);
                    Carton(belt.Place(.536,.133,.361,-.088),.571,.431,.477);
                    Caution(face.Place(0,.318,.041),w-.213,.139);
                    continue;
                }
                var kitchen=face.Place(0,.819,-.475);
                kitchen.Box(0,.599,-.461,w-.254,1.191,.089,0x562b32);
                for(int i=-1;i<=1;i++)
                {
                    var bay=kitchen.Place(i*(w-.164)/3,0,0);
                    for(int j=0;j<3;j++)
                    {
                        double y=j*.396;
                        if(j>0) bay.Box(0,y,-.089,1.047,.062,.676,0xb96834);
                        bay.Panel(0,y+.034,-.421,.984,.319,0x7c4031,0x8e452a);
                        bay.Box(0,y+.342,-.104,.832,.022,.071,0xffda69);
                        bay.Tile(0,y+.328,-.095,.755,.072,0xfff0ac);
                        if(i==0 && j==0) LunchTray(bay.Place(0,.002,.131));
                        else Bento(bay.Place(0,y+.034,-.069),j!=0);
                    }
                    bay.Box(-.521,.593,-.107,.046,1.168,.711,0xc47837);
                    bay.Panel(-.52,.648,.255,.027,1.05,0xffab43);
                }
                kitchen.Box(1.562,.593,-.107,.046,1.168,.711,0xc47837);
            }
        }

        private static void KitchenAwning(OfficeMesh t,double w)
        {
            t.SoftBox(0,2.043,-.748,w,.118,1.684,0xab381a,.06);
            t.Panel(0,2.043,.096,w-.118,.056,0xffc247);
            for(int i=-6;i<=6;i++)
            {
                int stripe=i%2==0?0xfd652a:0xffba57;
                var flap=t.Place(i*(w-.096)/13,1.961,.051);
                flap.Box(0,0,0,.246,.123,.064,stripe);
                flap.Disk(0,-.049,.035,.121,.064,stripe,12);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var lamp=t.Place(s*(w*.5-.147),2.386,-.04);
                lamp.Box(0,.389,0,.029,.751,.027,0x66323a);
                Orb(lamp,.182,.241,.177,0xf84622,12);
                lamp.Rod(new V3(0,-.227,0),new V3(0,.224,0),.086,0x70342e,10);
                lamp.Box(0,-.267,0,.066,.139,.058,0xffbe37);
            }
        }

        private static void Returns(OfficeMesh t)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var rail=t.Place(1.342*s,1.737,-.109);
                rail.Box(0,0,0,.14,.872,.169,0x283a54);
                rail.Panel(0,-.035,.089,.056,.526,0xf2bb36);
                // Carry the returns sign across the 42 mm gap below the canopy.
                t.Box(.471*s,2.065,0,.071,.104,.074,0x283a54);
                t.Box(.471*s,2.065,.038,.033,.074,.009,0x8194a2);
                t.Place(s*1.258,2.429,.115).Tilt(.22).Panel(0,0,0,.056,.466,0xfcb829);
            }
            t.Box(0,1.853,0,1.26,.352,.098,0x1e2f47);
            t.Box(0,2.019,0,1.343,.05,.106,0xffc441);
        }

        private static void ShadeLamp(OfficeMesh lamp)
        {
            lamp.Rod(new V3(0,.16,0),new V3(0,.924,0),.017,0x483947,6);
            lamp.Rod(new V3(0,.094,0),new V3(0,.214,0),.082,0x7d4237,10);
            lamp.Rod(new V3(0,-.153,0),new V3(0,.152,0),.328,0xff6e1d,18,.116);
            lamp.Rod(new V3(0,-.162,0),new V3(0,-.142,0),.334,0xffc049,18);
            lamp.Rod(new V3(0,-.167,0),new V3(0,-.161,0),.276,0xffea7a,18);
            Orb(lamp.Place(0,-.151,0),.181,.119,.181,0xfff0a6);
        }

        internal void DiningLamps(OfficeMesh t,double w,int seed)
        {
            t.Box(0,3.073,0,w*.574,.113,.1,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                ShadeLamp(t.Place(w*.242*s,2.266,0));
                var place=t.Place(.5*s,.798,.227*s,s<0?Pi:0);
                if(seed%2==0) Bento(place.Place(.054,0,0),s<0);
                else LunchTray(place);
            }
        }

        internal void FoodHall(OfficeMesh t,double w,double d)
        {
            t.SoftBox(0,.082,0,w-.076,.164,d-.093,Ink,.052);
            t.SoftBox(0,.495,0,w-.059,.688,d-.114,0xc04225,.039);
            t.SoftBox(0,.866,0,w,.093,d,0xffdb94,.044);
            t.SoftBox(0,1.124,0,w-.275,.422,.647,0x783932,.076);
            t.SoftBox(0,1.366,0,w-.239,.071,.743,0xeb7626,.063);
            for(int i=-2;i<=2;i++)
            {
                var bay=t.Place(i*w*.194,0,0);
                ShadeLamp(bay.Place(0,2.266,0));
                for(int s=-1;s<=1;s+=2)
                {
                    var side=bay.Place(0,0,0,s<0?Pi:0);
                    side.Panel(0,.49,d*.5-.049,w*.185,.596,Color,Ink);
                    side.Panel(0,1.12,.329,1.79,.315,0xd66c2d,0x803633);
                    side.Panel(0,1.277,.369,1.933,.031,0xffde81);
                    Bento(side.Place(-.492,.916,.616,-.066),i%2==0);
                    LunchTray(side.Place(.478,.916,.611,.084));
                }
            }
        }

        internal void ParcelLine(OfficeMesh t,double w,double d)
        {
            t.SoftBox(0,.068,0,w-.119,.136,d-.071,0x213341,.048);
            t.SoftBox(0,.393,0,w-.066,.543,d-.094,0x344962,.032);
            t.SoftBox(0,.666,0,w,.104,d,Color);
            Conveyor(t.Place(0,.718,0,Pi*.5),d-.259,w-.14);
            for(int s=-1;s<=1;s+=2)
            {
                var side=t.Place(0,0,0,s<0?Pi:0);
                side.Panel(0,.459,d*.5-.041,w-.225,.216,Ink);
                Caution(side.Place(0,.356,d*.5-.032),w-.335,.139);
                for(int i=-3;i<=3;i++)
                {
                    if(i==0 && s==1) continue;
                    var box=side.Place(i*1.042,.85,.58+.141*Math.Cos(i*4.9),i*.036);
                    Carton(box,i%2==0?.804:.621,.287+.126*((i+3)%3),.574);
                }
                var beam=t.Place(0,0,.974*s,s<0?Pi:0);
                beam.Box(0,2.452,0,w-.188,.216,.122,Ink);
                Caution(beam.Place(0,2.452,.064),w-.269,.124);
                for(int j=-1;j<=1;j+=2)
                {
                    var post=beam.Place(j*(w*.5-.212),0,0);
                    post.SoftBox(0,1.674,0,.225,1.795,.204,0x344d63);
                    post.Panel(0,1.671,.106,.093,1.589,0xffba39);
                    post.Box(0,2.633,0,.107,.144,.105,0xffbd3f);
                }
                beam.Box(.527,2.357,0,.62,.357,.22,0x44627a);
                beam.Panel(.526,2.318,.116,.273,.083,0xffda73);
            }
            // A sealed parcel held in the air between two rubber grippers.
            var claw=t.Place(.527,0,0);
            claw.Box(0,2.395,0,.328,.169,2.052,0xe89c21);
            claw.Rod(new V3(0,1.993,0),new V3(0,2.369,0),.083,0x67788c,10);
            claw.SoftBox(0,1.991,0,1.064,.152,.532,0xf5ab18);
            for(int s=-1;s<=1;s+=2)
            {
                claw.Box(.478*s,1.784,0,.108,.445,.294,Ink);
                claw.Box(.429*s,1.622,0,.079,.13,.257,0x885940);
            }
            Carton(claw.Place(0,1.415,0),.806,.482,.724);
        }
    }
}
