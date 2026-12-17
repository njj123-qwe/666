using System;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;

    internal sealed partial class CharacterModel
    {
        private void Style(CharacterMesh m)
        {
            int dark=CharacterMesh.Tint(Hair,.77),light=CharacterMesh.Tint(Hair,1.22);
            if (Broad)
            {
                // Widely spaced temple curls on a mostly bare crown.
                m.Oval(J.Move(0,.012,-.129),dark,.195,.145,.093);
                for (int s=-1;s<=1;s+=2)
                {
                    m.Sweep(Hair,J.Z,new[] {P(.151*s,.123,-.079),P(.188*s,.068,-.063),
                        P(.190*s,-.042,-.041)},new[] {.053,.050,.038},2.19);
                    m.Sweep(dark,J.Z,new[] {P(.171*s,.068,.084),P(.191*s,.04,.063),
                        P(.196*s,-.037,.051)},new[] {.024,.025,.014},1.13);
                    for (int k=0;k<4;k++)
                    {
                        double u=k*.355+.13;
                        m.Oval(J.Move(.190*s*Math.Sin(u),.186*Math.Cos(u)+.016,-.024)
                            .Lean(s*(.29-u)),k%2==0?Hair:light,.051,.035,.086,8);
                    }
                }
                return;
            }
            m.Loft(J,dark,16,.91,.52,new Ring(-.144,.139,.079,-.102),
                new Ring(-.045,.207,.118,-.090),new Ring(.07,.217,.167,-.06),
                new Ring(.147,.197,.191,-.017),new Ring(.196,.146,.146,-.007),new Ring(.218,.086,.090));
            for (int s=-1;s<=1;s+=2)
            {
                m.Sweep(dark,J.Z,new[] {P(.161*s,.112,.096),P(.184*s,.067,.088),
                    P(.191*s,-.044,.070)},new[] {.040,.031,.013},1.15);
                for (int k=0;k<3;k++)
                {
                    double x=s*(.038+.062*k);
                    m.Sweep(k%2==0?Hair:dark,J.Z,new[] {P(x,.139,-.143),P(x*1.14,.017,-.163),
                        P(x*1.17,-.109,-.126),P(x*1.23,-.163,-.093)},new[] {.053,.061,.041,.018},1.31);
                }
            }

            if (Id=="N1")
            {
                for (int i=0;i<8;i++)
                {
                    double t=i*.47-1.68;
                    m.Oval(J.Move(.162*Math.Sin(t),.163+.036*Math.Cos(3*t),.127*Math.Cos(t)),
                        i%2==0?Hair:light,.070,.073,.078,8);
                }
                Headphones(m);
            }
            else if (Id=="N2")
            {
                Fringe(m);
                m.Sweep(Hair,J.X,new[] {P(-.034,.163,-.131),P(-.101,.246,-.217),P(-.126,.196,-.305),
                    P(-.184,.063,-.309),P(-.247,-.091,-.231)},new[] {.058,.104,.121,.10,.018},1.12,.92);
                m.Loft(J.Move(0,.030,-.008),0xffcac0,20,.69,.66,new Ring(.097,.229,.226),
                    new Ring(.117,.229,.227),new Ring(.142,.214,.218));
                m.SoftBox(J.Move(.168,.163,.104).Lean(.42),0xffdf84,.083,.045,.029,.012);
            }
            else if (Id=="E")
            {
                Fringe(m);
                for (int s=-1;s<=1;s+=2)
                {
                    m.Sweep(Hair,J.Z,new[] {P(.129*s,.15,.046),P(.201*s,.081,.012),P(.217*s,-.066,-.019),
                        P(.179*s,-.148,-.011)},new[] {.074,.065,.052,.026},1.51);
                    m.Sweep(light,J.Z,new[] {P(.151*s,.162,.09),P(.204*s,.098,.064),
                        P(.228*s,.018,.036)},new[] {.044,.037,.008},1.17);
                }
                m.Sweep(Hair,J.Z,new[] {P(-.045,.188,0),P(-.062,.263,.004),
                    P(-.128,.285,-.002),P(-.152,.254,.015)},new[] {.029,.024,.016,.005},.73);
                Leaf(m,J.Move(.16,.131,.194).Turn(.57),1.26);
                m.SoftBox(J.Move(.163,.093,.13).Turn(.47).Lean(.49),0xffcf41,.071,.016,.021,.005);
            }
            else
            {
                // Swept part, with a second layer over the larger side.
                double s=Id=="B"?-1:1;
                m.Sweep(Hair,J.Z,new[] {P(.076*s,.157,.109),P(-.03*s,.188,.106),P(-.141*s,.142,.118),
                    P(-.205*s,.026,.067)},new[] {.039,.066,.059,.012},1.17);
                m.Sweep(light,J.Z,new[] {P(.076*s,.187,.055),P(-.047*s,.217,.074),P(-.159*s,.172,.074),
                    P(-.228*s,.086,.023)},new[] {.042,.053,.045,.008},1.03);
                m.Sweep(Hair,J.Z,new[] {P(.1*s,.186,.08),P(.175*s,.135,.087),
                    P(.202*s,.04,.071)},new[] {.047,.045,.014},1.31);
                if (Id=="D")
                {
                    m.Oval(J.Move(-.037,.235,-.096).Lean(.16),0xd97c38,.117,.048,.095);
                    m.Oval(J.Move(-.043,.300,-.116).Lean(.17),Hair,.126,.118,.123,14);
                    m.Sweep(light,J.Z,new[] {P(-.141,.288,-.062),P(-.108,.353,-.028),
                        P(-.03,.389,-.05),P(.054,.354,-.089)},new[] {.018,.027,.02,.005},1);
                    m.Sweep(Hair,J.Z,new[] {P(-.177,.066,-.027),P(-.222,-.051,-.049),
                        P(-.228,-.127,-.043),P(-.192,-.189,-.011)},new[] {.026,.034,.024,.004},1.7);
                }
                if (Crew)
                {
                    for (int j=-1;j<=1;j+=2)
                    for (int k=0;k<3;k++)
                    {
                        double z=.02-k*.076;
                        m.Sweep(k%2==0?Hair:light,J.Z,new[] {P(.113*j,.173,z),P(.208*j,.077,z),
                            P(.240*j,-.046,z),P(.28*j,-.123,z),P(.246*j,-.161,z)},
                            new[] {.055,.056,.067,.046,.006},1.07);
                    }
                    m.Sweep(Hair,J.Z,new[] {P(-.17,.102,.107),P(-.219,.008,.058),
                        P(-.195,-.113,.065),P(-.164,-.175,.017)},new[] {.042,.035,.027,.008},1.12);
                }
            }
        }

        private void Fringe(CharacterMesh m)
        {
            for (int i=-2;i<=2;i++)
            {
                double x=i*.069;
                m.Sweep(i%2==0?Hair:CharacterMesh.Tint(Hair,1.12),J.Z,
                    new[] {P(x*.51,.198,.04),P(x*.86,.168,.126),
                        P(x,.12,.166-x*x*1.78),P(x-.021,.101-.012*Math.Cos(1.7*i),.171-x*x*1.53)},
                    new[] {.045,.051,.041,.005},.77,.68);
            }
        }

        private void Headphones(CharacterMesh m)
        {
            V3[] dots=new V3[13];
            double[] widths=new double[dots.Length];
            for (int i=0;i<dots.Length;i++)
            {
                double theta=Math.PI*i/12;
                dots[i]=P(.241*Math.Cos(theta),.272*Math.Sin(theta)-.011,-.014);
                widths[i]=.018;
            }
            m.Sweep(0x283345,J.Z,dots,widths,1.85,.56);
            for (int s=-1;s<=1;s+=2)
            {
                var j=J.Move(.222*s,-.043,.008).Turn(.5*Math.PI*s);
                m.Oval(j,0x23233a,.093,.108,.056);
                m.Oval(j.Move(0,.003,.038),Trim,.079,.084,.034);
                m.Oval(j.Move(0,.003,.062),0x25516e,.049,.054,.019);
                if (!m.Far) m.SoftBox(j.Move(0,.003,.081).Lean(-.45),0xffce67,.021,.059,.01,.004);
            }
        }
    }
}
