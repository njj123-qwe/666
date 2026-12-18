using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;

    internal sealed partial class RivalCostume
    {
        private static readonly int[] Suit = {
            0,0xde6525,0xd03181,0x354cab,0x156866,0x205486,0xc53222,0x5b358d,0xaa2336,0x16294a
        };
        internal static readonly int[] Accent = {
            0xffe6a1,0xffd535,0xff84ba,0x889bff,0x54f6cb,0x64edff,0xff7c36,0xb98bff,0xff6548,0xff2e76
        };

        private static void Heart(CharacterMesh m,Joint q,double size,int red)
        {
            for(int s=-1;s<=1;s+=2)
                m.Oval(q.Move(s*size*.39,.002,0).Lean(.68*s),red,size*.64,size*1.05,size*.35,10);
        }

        private static void Lens(CharacterMesh m,Joint at,double k)
        {
            var a=at.Size(k,k,k);
            m.SoftBox(a,0x17334a,.396,.297,.221,.042);
            m.SoftBox(a.Move(0,.162,0),0x46688a,.216,.072,.149,.022);
            m.SoftBox(a.Move(.118,.108,.122),0xff3946,.071,.036,.032,.01);
            m.Rod(a.Point(0,0,.076),a.Point(0,0,.194),Ink,.139*k);
            m.Rod(a.Point(0,0,.197),a.Point(0,0,.225),0x65ffff,.112*k);
            m.Oval(a.Move(0,0,.214),0x095c88,.089,.089,.038,14);
            m.Oval(a.Move(0,0,.237),0x0e233f,.065,.065,.026);
            m.Oval(a.Move(-.037,.041,.258),Ivory,.024,.024,.009,8);
        }

        private static void Skillet(CharacterMesh m,Joint a)
        {
            m.Loft(a,0x242238,18,.96,.58,new Ring(0,.198,.198),new Ring(.035,.255,.255),
                new Ring(.115,.294,.294),new Ring(.137,.304,.304));
            m.Rod(a.Point(0,.119,0),a.Point(0,.14,0),0xcbe8f9,.309,1,.97,18);
            m.Rod(a.Point(0,.144,0),a.Point(0,.15,0),0x4c5076,.28,1,.97,18);
            m.Rod(a.Point(.21,.089,0),a.Point(.49,.125,0),0xb3cded,.038);
            m.SoftBox(a.Move(.518,.133,0).Lean(.14),0xde4432,.294,.074,.094,.023);
            m.Rod(a.Point(.603,.164,0),a.Point(.603,.18,0),Gold,.025);
        }

        private void Headgear(CharacterMesh m)
        {
            var hat=J.Move(0,.222,0);
            for(int s=-1;s<=1;s+=2)
                m.Oval(hat.Move(.147*s,-.033,.166).Lean(.42*s),Ink,.173,.089,.126,12);
            switch(job)
            {
                case Role.Credit:
                    var crown=hat.Move(-.064,.079,.095).Lean(.20);
                    m.Rod(crown.Point(0,0,0),crown.Point(0,.088,0),Gold,.227,1,.85,16);
                    m.Rod(crown.Point(0,.018,0),crown.Point(0,.048,0),0xfff78f,.23,1,.85,16);
                    for(int i=0;i<7;++i)
                    {
                        var pin=crown.Turn(i*Math.PI*2/7);
                        m.SoftBox(pin.Move(0,.109,.195).Lean(.78),Gold,.138,.138,.048,.014);
                        m.Oval(pin.Move(0,.194,.201),0xff5436,.042,.044,.042,8);
                    }
                    break;
                case Role.Flatter:
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Oval(hat.Move(.217*s,.033,-.006),0x682048,.182,.176,.214,14);
                        m.Oval(hat.Move(.148*s,.138,.015),0x812452,.179,.154,.193,14);
                        Heart(m,hat.Move(.303*s,.168,.117).Lean(-.36*s),.108,0xf33f85);
                        m.Oval(J.Move(.189*s,-.102,.273).Turn(.35*s),0xff6273,.062,.032,.012,8);
                    }
                    break;
                case Role.Blame:
                    Skillet(m,hat.Move(.039,.156,.003).Lean(-.195).Nod(Math.PI));
                    m.SoftBox(J.Move(0,-.262,.18),Ink,.136,.096,.105,.032);
                    break;
                case Role.Meeting:
                    m.Oval(hat.Move(0,.157,-.102),0x302339,.185,.17,.176,14);
                    m.Rod(hat.Point(0,.094,-.095),hat.Point(0,.132,-.095),trim,.191);
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Rod(P(s*.235,.255,0),P(s*.32,.013,0),Ink,.042);
                        m.Oval(J.Move(s*.329,.002,.025),0x09464d,.072,.114,.122);
                        m.Oval(J.Move(s*.381,.002,.025),trim,.036,.072,.086);
                    }
                    m.Rod(P(.346,.01,.049),P(.284,-.15,.282),Ink,.017);
                    m.Rod(P(.284,-.15,.282),P(.073,-.16,.33),Ink,.017);
                    m.Oval(J.Move(.08,-.161,.33),Ink,.065,.039,.037);
                    break;
                case Role.Monitor:
                    m.Oval(hat,0x113352,.346,.149,.316,16);
                    m.SoftBox(hat.Move(0,-.047,.209),0x347898,.649,.058,.337,.026);
                    Lens(m,hat.Move(0,.146,.134),.83);
                    m.Rod(P(.263,.171,0),P(.336,.434,0),0x153851,.019);
                    m.Oval(J.Move(.336,.43,0),0xff413f,.04,.04,.04);
                    break;
                case Role.Overtime:
                    for(int i=-2;i<=2;++i)
                    {
                        double u=i*.103;
                        m.Sweep(0x59202b,J.X,new[]{P(u,.216,.141),P(u,.342,.052),P(u+.057,.518-i*i*.032,-.102)},
                            new[]{.114,.09,.003},.9);
                    }
                    m.Rod(P(0,.108,0),P(0,.196,0),0xfff4d2,.339,.926,.84,18);
                    m.Rod(P(0,.132,0),P(0,.161,0),0xe23423,.344,.926,.84,18);
                    for(int s=-1;s<=1;s+=2)
                        m.SoftBox(hat.Move(.265,.063*s,-.433).Nod(s*.34).Turn(-.45),0xff4c28,.104,.047,.45,.014);
                    break;
            }
        }

        private void Prop(CharacterMesh m,bool left)
        {
            if(job==Role.Flatter)
            {
                m.Rod(P(0,0,0),P(0,.204,0),Gold,.022);
                Heart(m,J.Move(0,.251,0),.147,0xff427a);
                m.Oval(J.Move(-.066,.301,.043),0xffdaee,.043,.027,.012);
            }
            else if(job==Role.Overtime)
            {
                if(left)
                {
                    m.SoftBox(J,Ink,.104,.156,.064,.023);
                    m.SoftBox(J.Move(0,.011,.036),0x6fffff,.089,.092,.012,.005);
                }
                else
                {
                    var q=J.Move(0,.081,.017);
                    m.SoftBox(q.Move(0,.173,0),Gold,.076,.056,.059,.009);
                    m.Rod(q.Point(0,0,-.045),q.Point(0,0,.043),Ink,.167,1,1,16);
                    m.Rod(q.Point(0,0,.044),q.Point(0,0,.058),Ivory,.136,1,1,16);
                    m.Rod(q.Point(0,0,.061),q.Point(-.077,.071,.061),Ink,.013);
                    m.Rod(q.Point(0,0,.065),q.Point(.083,.059,.065),0xff4122,.012);
                }
            }
            else if(!left && job==Role.Blame)
            {
                Skillet(m,J.Move(-.067,.056,.03).Nod(1.49).Lean(-.217));
            }
            else if(!left && job==Role.Monitor) Lens(m,J,1.08);
            else if(!left && job==Role.Meeting)
            {
                var horn=J.Move(0,.099,.075).Nod(Math.PI*.5);
                m.Loft(horn,0xff6442,14,1,.65,new Ring(-.165,.07,.07),new Ring(-.081,.099,.099),
                    new Ring(.16,.199,.199),new Ring(.197,.209,.209));
                m.Rod(horn.Point(0,.166,0),horn.Point(0,.197,0),Ivory,.215,1,1,16);
                m.Rod(horn.Point(0,.198,0),horn.Point(0,.202,0),0x702d46,.171,1,1,16);
                m.Oval(horn.Move(0,.206,0),Gold,.072,.077,.072);
            }
            else if(!left && job==Role.Credit)
            {
                m.SoftBox(J,Ink,.239,.102,.169,.02);
                m.Rod(P(0,.04,0),P(0,.267,0),Gold,.054);
                m.Loft(J,Gold,16,.91,.85,new Ring(.146,.041,.041),new Ring(.196,.13,.13),
                    new Ring(.251,.157,.157),new Ring(.418,.172,.172));
                m.Rod(P(0,.382,0),P(0,.414,0),0xffef79,.185);
                for(int s=-1;s<=1;s+=2)
                    m.Sweep(Gold,J.Z,new[]{P(s*.135,.343,0),P(s*.237,.352,0),P(s*.215,.242,0),P(s*.091,.22,0)},
                        new[]{.031,.03,.027,.016},.91);
                m.SoftBox(J.Move(0,.297,.167).Lean(.78),0xff5727,.102,.102,.036,.009);
            }
            else
            {
                m.SoftBox(J,0x51304d,.319,.405,.054,.021);
                m.SoftBox(J.Move(0,0,.03),Ivory,.289,.376,.023,.009);
                m.SoftBox(J.Move(0,.164,.049),trim,.276,.058,.018,.006);
                for(int i=0;i<4;i++) m.SoftBox(J.Move(-.018,.084-i*.044,.045),Ink,.178,.014,.009,.003);
                m.Oval(J.Move(.067,-.104,.053),0xef392c,.054,.051,.011);
            }
        }
    }
}
