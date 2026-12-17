using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Ring=CharacterMesh.Ring;
    public sealed partial class OfficeCast
    {
        internal int CollectorLevel;
        internal static readonly int[] Enamels={0x416260,0x24cdaf,0x4ea2ff,0xd193fa,0xffcf3c,0xff615b};
        private static void CollectorPin(CharacterMesh m,int id)
        {
            var j=Joint.Identity;
            int edge=id>=4?0xffc72a:0xfffaeb;
            m.Rod(j.Point(0,0,-.007),j.Point(0,0,.001),0x212845,.029,1,1,14);
            m.Rod(j.Point(0,0,0),j.Point(0,0,.0034),edge,.0275,1,1,16);
            m.Rod(j.Point(0,0,.0034),j.Point(0,0,.0049),Enamels[id],.023,1,1,16);
            m.Rod(j.Point(0,0,.005),j.Point(0,0,.0078),0x192644,.016,1,1,14);
            m.Rod(j.Point(-.009,0,.008),j.Point(-.003,-.006,.008),edge,.0027);
            m.Rod(j.Point(-.003,-.006,.008),j.Point(.009,.007,.008),edge,.0027);
            for(int n=0;n<id;++n)
            {
                var t=j.Lean((n-.5*(id-1))*.524);
                m.Oval(t.Move(0,.019,.005),0xfffac3,.0021,.0021,.002,6);
            }
        }

        private static void GoldPan(CharacterMesh m)
        {
            var j=Joint.Identity;
            const int bronze=0xb45512, black=0x251d31, gold=0xffbc22, white=0xffee8d;
            var t=j.Move(0,.014,.254);
            m.Loft(t,bronze,24,1,.41,new Ring(-.075,.127,.127),new Ring(-.047,.149,.149),new Ring(.019,.171,.171));
            m.Loft(t,gold,24,1,.52,new Ring(-.048,.151,.151),new Ring(.019,.176,.176),
                new Ring(.036,.177,.177),new Ring(.045,.167,.167));
            m.Loft(t,white,24,1,.53,new Ring(.025,.178,.178),new Ring(.037,.178,.178));
            m.Oval(t.Move(0,.04,0),black,.155,.018,.155,20);
            m.Oval(t.Move(0,.055,0),0x635260,.115,.008,.115,16);
            // An indignant fried egg, fixed to the pan even during flight.
            m.Oval(t.Move(-.011,.065,0),0xfffdcc,.094,.012,.088,18);
            m.Oval(t.Move(.058,.065,-.028),0xfffdcc,.046,.009,.06,10);
            m.Oval(t.Move(-.008,.072,0),0xff9017,.055,.029,.054,12);
            for(int s=-1;s<=1;s+=2)
            {
                m.Oval(t.Move(-.008+s*.022,.099,0),black,.006,.003,.009,8);
                m.Oval(t.Move(s*.089,-.072,-.075),white,.016,.009,.016,8);
            }
            m.Rod(t.Point(-.019,.096,-.019),t.Point(.004,.096,-.019),black,.0031);
            m.Rod(j.Point(0,0,-.137),j.Point(0,0,.131),gold,.035);
            m.Rod(j.Point(0,0,-.125),j.Point(0,0,.077),0x841d38,.041);
            for(int n=0;n<4;++n) m.Rod(j.Point(0,0,-.113+n*.053),j.Point(0,0,-.103+n*.053),gold,.043);
            m.Oval(j.Move(0,0,-.139),white,.038,.038,.018);
        }

        private static void SecretFile(CharacterMesh m,int index)
        {
            var j=Joint.Identity;
            int color=new[]{0xd15525,0x2a88b4,0x7752c2,0xd4373a,0xd64b8d,0x26875b}[index];
            m.SoftBox(j.Move(0,.033,-.027),0x814124,.48,.352,.039,.014);
            m.SoftBox(j.Move(-.135,.207,-.028),color,.18,.063,.036,.012);
            for(int i=0;i<3;i++)
                m.SoftBox(j.Move(.001,.036-.011*i,-.003+i*.007).Lean(.06-i*.068),0xfff9cd,.44,.315,.01,.004);
            m.SoftBox(j.Move(0,-.015,.026),0xffbd3d,.498,.31,.043,.012);
            m.SoftBox(j.Move(-.085,.06,.049),0xfff9e3,.237,.073,.014,.006);
            for(int i=0;i<3;++i)
                m.SoftBox(j.Move(-.123+i*.036,.061,.058),0x584138,.017,.041,.004,.001);
            for(int i=0;i<2;++i)
                m.SoftBox(j.Move(-.08,-.013-i*.042,.049),0xd17a1b,.225,.011,.006,.002);
            var seal=j.Move(.115,-.04,.057).Lean(-.22);
            m.Rod(seal.Point(0,0,0),seal.Point(0,0,.021),color,.087,1,1,18);
            m.Rod(seal.Point(0,0,.021),seal.Point(0,0,.027),0xfff1cc,.068,1,1,16);
            m.Rod(seal.Point(-.04,0,.029),seal.Point(-.019,-.026,.029),color,.013);
            m.Rod(seal.Point(-.019,-.026,.029),seal.Point(.038,.032,.029),color,.013);
        }
    }
}
