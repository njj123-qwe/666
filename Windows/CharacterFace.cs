using System;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;

    // Face details follow the interpolated cheek profile. Hair and accessories
    // are part of the skull joint, so the spectacle arms stay above the ears.
    internal sealed partial class CharacterModel
    {
        private const int Ink=0x29191c;
        private static readonly Joint J=Joint.Identity;
        private readonly Ring[] Face={
            new Ring(-.193,.046,.069,.038),new Ring(-.177,.120,.128,.021),
            new Ring(-.138,.174,.165,.010),new Ring(-.073,.203,.18,.006),
            new Ring(.006,.195,.189),new Ring(.073,.188,.181),
            new Ring(.143,.163,.161,-.005),new Ring(.188,.112,.12,-.008),
            new Ring(.207,.051,.056,-.010)
        };

        private static V3 P(double x,double y,double z) { return new V3(x,y,z); }

        private void ShapeFace()
        {
            double jaw=Broad?1.18:Woman?.83:Id=="B"?.93:1;
            for (int i=0;i<4;i++)
            {
                var b=Face[i];
                Face[i]=new Ring(b.Y,b.W*(i==3?(1+jaw)*.5:jaw),b.D,b.Z);
            }
        }

        private V3 OnFace(double x,double y,double lift)
        {
            int k=1;
            while (k<Face.Length-1 && y>Face[k].Y) ++k;
            Ring a=Face[k-1],b=Face[k];
            double t=Math.Max(0,Math.Min(1,(y-a.Y)/(b.Y-a.Y)));
            double width=a.W+(b.W-a.W)*t, depth=a.D+(b.D-a.D)*t;
            double front=a.Z+(b.Z-a.Z)*t+depth*Math.Pow(Math.Max(0,1-Math.Pow(Math.Abs(x)/width,3)),1.0/3);
            return P(x,y,front+lift);
        }

        private void Skull(CharacterMesh m)
        {
            m.Loft(J,Skin,24,2.0/3,.88,Face);
            for (int s=-1;s<=1;s+=2)
            {
                var ear=J.Move(.197*s,-.064,.041).Turn(.42*s);
                m.Oval(ear,CharacterMesh.Tint(Skin,.91),.057,.058,.043);
                if (!m.Far) m.Oval(ear.Move(.007*s,.003,.035),CharacterMesh.Tint(Skin,.74),.029,.035,.01,8);
                if (Id=="D" || Id=="N2") m.Oval(ear.Move(.011*s,-.050,.042),0xffead5,.026,.027,.025);
                var cheek=Joint.From(OnFace(s*.123,-.058,-.0003)).Turn(.45*s);
                m.Oval(cheek,0xff895d,.033,.016,.005,8);
            }
            // Short bridge, warm angular tip.
            double nose=Woman?.65:Broad?1.12:1;
            m.Loft(J.Move(0,-.013,.196).Size(nose,nose,nose),0xf57b3e,12,.49,.30,new Ring(-.036,.030,.029,.012),
                new Ring(-.029,.036,.034,.012),new Ring(.008,.031,.029,.003),new Ring(.035,.019,.018,-.015));
            if (Laptop) Haircut(m);
            else Style(m);
            if (Laptop || Id=="D" || Id=="N3") Glasses(m);
        }

        private void Haircut(CharacterMesh m)
        {
            m.Loft(J,0x331f22,14,.87,.58,new Ring(-.145,.122,.069,-.106),
                new Ring(-.058,.201,.107,-.097),new Ring(.078,.220,.174,-.057),
                new Ring(.139,.202,.191,-.025),new Ring(.195,.145,.145,-.013),new Ring(.226,.069,.071));
            for (int side=-1;side<=1;side+=2)
            {
                // Sideburns, individual nape tufts and crown. Avoid a perfect radial cap.
                for (int n=0;n<4;n++)
                {
                    double y=.147-.074*n,z=.045-.035*n;
                    int c=n%2==0?0x472d28:0x362124;
                    m.Sweep(c,Joint.Front,new[] {P(side*.124,y,z),P(side*.197,y-.015,z),
                        P(side*(.245-.013*n),y-.07,z-.014),P(side*(.252-.019*n),y-.108,z-.02)},
                        new[] {.054,.061,.045,.009},1.63,.65);
                }
                m.Sweep(0x301c1d,Joint.Front,new[] {P(.171*side,.115,.091),P(.189*side,.050,.092),
                    P(.197*side,-.036,.065)},new[] {.039,.035,.021},1.2);
                for (int n=0;n<2;n++)
                {
                    double x=side*(.04+n*.07);
                    m.Sweep(Hair,Joint.Front,new[] {P(x,.117,-.147),P(x*1.25,-.019,-.16),
                        P(x*1.34,-.126,-.158),P(x*1.55,-.174,-.115)},new[] {.064,.072,.054,.013},1.02);
                }
            }
            m.Sweep(0x56352a,Joint.Front,new[] {P(.026,.183,.1),P(-.072,.199,.115),
                P(-.139,.155,.135),P(-.19,.098,.112)},new[] {.033,.043,.039,.012},1.03,.62);
            m.Sweep(0x472a24,Joint.Front,new[] {P(.044,.17,.086),P(.132,.176,.094),
                P(.186,.129,.072),P(.21,.079,.065)},new[] {.041,.051,.048,.014},1.35);
            m.Sweep(0x462924,Joint.Front,new[] {P(.006,.18,.058),P(-.072,.225,.038),
                P(-.148,.244,.017),P(-.214,.239,-.002)},new[] {.051,.055,.039,.005},1);
            m.Sweep(0x54342b,Joint.Front,new[] {P(.030,.18,.079),P(.018,.233,.085),
                P(-.011,.282,.076),P(-.075,.307,.054)},new[] {.032,.034,.024,.004},1.1);
            m.Sweep(0x613b2b,Joint.Front,new[] {P(.035,.179,.104),P(.089,.223,.090),
                P(.154,.242,.067)},new[] {.033,.030,.004},1.14);
        }

        private void Glasses(CharacterMesh m)
        {
            bool sharp=Id=="D";
            int frame=sharp?0xce251e:Id=="N3"?0x9c551d:0x241e25;
            for (int s=-1;s<=1;s+=2)
            {
                var rim=J.Move(.092*s,.018,.203).Turn(s*.125).Lean(sharp?.25*s:0);
                double w=.077,h=sharp?.046:.054;
                if (sharp) CharacterMesh.Triangle(rim.Point(w*s,h,-.005),rim.Point((w+.032)*s,h+.013,-.009),
                    rim.Point(w*s,-.029,-.006),frame,rim.Z);
                V3[] corner={rim.Point(-w,h-.014,0),rim.Point(-w+.004,h-.004,0),rim.Point(-w+.014,h,0),
                    rim.Point(w-.014,h,0),rim.Point(w-.004,h-.004,0),rim.Point(w,h-.014,0),
                    rim.Point(w,-h+.014,0),rim.Point(w-.004,-h+.004,0),rim.Point(w-.014,-h,0),
                    rim.Point(-w+.014,-h,0),rim.Point(-w+.004,-h+.004,0),rim.Point(-w,-h+.014,0),
                    rim.Point(-w,h-.014,0)};
                var radii=new double[corner.Length];
                for (int k=0;k<radii.Length;k++) radii[k]=sharp?.0085:.011;
                m.Sweep(frame,rim.Z,corner,radii,.88,.47,8);
                m.Sweep(frame,Joint.Up,new[] {rim.Point(.076*s,.024,0),P(.193*s,.042,.133),
                    P(.203*s,.008,.017),P(.205*s,-.029,-.006)},new[] {.010,.010,.009,.007},1.17,.54);
                if (!m.Far) m.SoftBox(rim.Move(s*.077,.026,.008),0x997e66,.013,.008,.005,.002);
            }
            m.SoftBox(J.Move(0,sharp?.021:.039,.212),frame,.048,.019,.016,.004);
        }

        private void Awake(CharacterMesh m,int mood)
        {
            bool alarm=mood==1,calm=mood==2;
            for (int s=-1;s<=1;s+=2)
            {
                var eye=Joint.From(OnFace(s*.083,.016,.0005)).Turn(.20*s);
                m.Oval(eye,0xfff3d9,.049,alarm?.041:.036,.012,12);
                m.Oval(eye.Move(-.006*s,0,.009),0x38201c,alarm?.016:.022,alarm?.022:.029,.006,12);
                m.Oval(eye.Move(-.006*s,.001,.013),0x1b141b,alarm?.012:.016,alarm?.016:.023,.004,10);
                if (!m.Far) m.Oval(eye.Move(-.011*s,.013,.017),0xffffef,.006,.007,.002,8);
                if (Woman && !alarm) m.Sweep(Ink,Joint.Front,new[] {OnFace(.038*s,.03,.008),OnFace(.082*s,.051,.005),
                    OnFace(.121*s,.041,.005),OnFace(.142*s,.052,.006)},new[] {.003,.006,.008,.002},.70);
                double brow=alarm || !Woman?.116:calm?.084:.076;
                m.Sweep(Hair,J.Z,new[] {OnFace(s*.041,brow,.007),OnFace(s*.094,alarm?.122:.106,.008),
                    OnFace(s*.131,.094,.007)},new[] {Woman?.008:.015,Woman?.010:.015,Woman?.003:.012},.6,.59);
            }
            if (alarm)
            {
                var mouth=Joint.From(OnFace(0,-.093,.002)).Nod(.183);
                m.Oval(mouth,0x62191e,.033,.039,.008,14);
                m.Oval(mouth.Move(0,-.017,.006),0xc4443c,.024,.011,.003,10);
                return;
            }
            if (calm) { Grin(m,.054); return; }
            int steps=m.Far?8:16;
            V3 upper=new V3(),lower=new V3(),tooth=new V3(),bottom=new V3();
            for (int i=0;i<=steps;i++)
            {
                double q=2.0*i/steps-1,x=.067*q,r=1-q*q,edge=-.056-.013*r;
                V3 a=OnFace(x,edge,.004),b=OnFace(x,edge-.016*r,.004);
                V3 c=OnFace(x,edge-.038*r,.004),d=OnFace(x,edge-.059*r,.004);
                if (i>0)
                {
                    CharacterMesh.Panel(upper,a,b,tooth,0xffebcc,J.Z);
                    CharacterMesh.Panel(tooth,b,c,lower,0x561419,J.Z);
                    CharacterMesh.Panel(lower,c,d,bottom,0xd64434,J.Z);
                }
                upper=a; tooth=b; lower=c; bottom=d;
            }
        }

        private void Grin(CharacterMesh m,double width)
        {
            m.Sweep(Woman?0xa73132:0x7d2825,J.Z,new[] {OnFace(-width,-.068,.005),
                OnFace(-width*.55,-.080,.005),OnFace(0,-.084,.005),OnFace(width*.55,-.080,.005),
                OnFace(width,-.068,.005)},new[] {.002,.007,.010,.007,.002},.58);
        }

        private void Asleep(CharacterMesh m)
        {
            for (int s=-1;s<=1;s+=2)
            {
                var lid=new V3[7];
                for (int i=0;i<lid.Length;i++)
                {
                    double q=(i-3)/3.0;
                    lid[i]=OnFace(s*(.087+.044*q),.006+.017*q*q,.004);
                }
                m.Sweep(Ink,Joint.Front,lid,new[] {.004,.007,.008,.008,.008,.007,.004},.75);
                if (Woman)
                {
                    m.Sweep(Ink,Joint.Front,new[] {lid[4],lid[6],OnFace(s*.146,.039,.007)},
                        new[] {.005,.007,.002},.77);
                    m.Sweep(0x402126,J.Z,new[] {OnFace(s*.034,.088,.007),OnFace(s*.101,.104,.007),
                        OnFace(s*.131,.096,.007)},new[] {.008,.010,.004},.54,.59);
                }
                else m.Sweep(0x382226,Joint.Front,new[] {OnFace(.036*s,.122,.009),
                    OnFace(.078*s,.117,.009),OnFace(.123*s,.101,.009)},new[] {.015,.015,.013},.47,.56);
            }
            if (Id=="N3")
                for (int s=-1;s<=1;s+=2)
                    m.Sweep(0x726474,J.Z,new[] {OnFace(0,-.053,.009),OnFace(s*.045,-.06,.009),
                        OnFace(s*.084,-.057,.008)},new[] {.013,.016,.003},.6);
            if (Woman || Id=="B" || Id=="N3")
            {
                double width=Id=="D"?.044:Id=="B"?.027:.057;
                if (Id=="B") m.Oval(Joint.From(OnFace(0,-.084,.003)),0x642325,.025,.025,.006);
                else Grin(m,width);
                return;
            }

            // Curved mouth insert. A raised lower tongue and droplet are modelled
            // separately so their contours survive the steep view over the handle.
            int steps=m.Far?10:20;
            V3 upper=new V3(),lower=new V3(),bottom=new V3();
            for (int i=0;i<=steps;i++)
            {
                double u=2.0*i/steps-1,x=.082*u;
                double round=Math.Sqrt(1-u*u), y=-.083+.012*u*u;
                double baseY=y-(Broad?.068:.046)*round;
                V3 a=OnFace(x,y+.017*round,.003),b=OnFace(x,baseY+.023*round*round*round,.0035);
                V3 c=OnFace(x,baseY,.003);
                if (i>0)
                {
                    CharacterMesh.Panel(upper,a,b,lower,0x62181a,Joint.Front);
                    CharacterMesh.Panel(lower,b,c,bottom,0xd64434,Joint.Front);
                }
                upper=a; lower=b; bottom=c;
            }
            double side=Broad?-1:1;
            m.Sweep(0xfffaf0,Joint.Front,new[] {OnFace(.041*side,-.118,.007),
                OnFace(.046*side,-.131,.009),OnFace(.047*side,-.155,.018)},new[] {.016,.011,.010},.76);
            m.Oval(Joint.From(OnFace(.047*side,-.157,.018)),0xf7f8fb,.012,.014,.011,8);
        }
    }
}
