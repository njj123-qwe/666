using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;
    using Mesh = Canvas3D.DrawList;

    // Separate silhouettes and palettes keep hostile staff readable behind a
    // desk. All pieces are baked once at two distances on the active canvas.
    internal sealed partial class RivalCostume
    {
        internal readonly Mesh Jacket, Head, Frown, Surprise, Doze, Thigh, Shin, Shoe,
            UpperArm, Cuff, Hand, Tie, Clipboard, Pie, Phone, Stamp;
        private readonly bool chief, director;
        private readonly Role job;
        private readonly BossKind archetype;
        private readonly int suit, trim, skin;
        private const int Ink=0x291e34, Gold=0xffbc40, Ivory=0xfff1d2;
        private static readonly Joint J=Joint.Identity;
        private static V3 P(double x,double y,double z) { return new V3(x,y,z); }

        internal RivalCostume(Role part, bool far, Func<bool,Action<CharacterMesh>,Mesh> bake,
            BossKind bossKind = BossKind.Classic)
        {
            job=part;
            archetype=part==Role.Boss ? bossKind : BossKind.Classic;
            chief=job==Role.Boss;
            director=job==Role.Director;
            bool boss=chief || director;
            suit=ArchetypeSuit(job,archetype);
            trim=ArchetypeTrim(job,archetype);
            skin=archetype==BossKind.CeoMech?0x242c3d:director?0xf6c39c:chief?0xffa263:job==Role.Overtime?0xcd7243:job==Role.Meeting?0xf08d59:0xffbd83;
            Jacket=bake(far,Tailor);
            Head=bake(far,Face);
            Frown=bake(far,m=>Mood(m,0));
            Surprise=bake(far,m=>Mood(m,1));
            Doze=bake(far,m=>Mood(m,2));
            Thigh=bake(far,m=>Limb(m,Ink,.101,.087));
            Shin=bake(far,m=>Limb(m,0x382648,.093,.069));
            UpperArm=bake(far,m=>Limb(m,suit,.125,.093));
            Cuff=bake(far,m=>{
                Limb(m,suit,.096,.088);
                m.Rod(P(0,.224,0),P(0,.24,0),Gold,.091);
                m.Rod(P(0,.272,0),P(0,.311,0),Ivory,.081);
            });
            Shoe=bake(far,m=>{
                m.SoftBox(J.Move(0,.046,.039),0x241d2c,.191,.081,.346,.024);
                m.Loft(J,0x402034,10,.63,.55,new Ring(.06,.099,.171,.045),
                    new Ring(.115,.096,.164,.044),new Ring(.14,.08,.105),new Ring(.19,.072,.077,-.02));
                m.SoftBox(J.Move(0,.145,.081).Nod(.37),Gold,.124,.018,.036,.007);
            });
            Hand=bake(far,m=>{
                m.Oval(J,skin,.093,.091,.099);
                for (int i=0;i<3;i++) m.Oval(J.Move(.043*(i-1),.027,.058),skin,.03,.046,.049,8);
                m.Oval(J.Move(.073,.021,-.015),skin,.034,.057,.043,8);
                if (boss) m.SoftBox(J.Move(-.042,.059,.093),Gold,.037,.033,.026,.008);
            });
            Tie=bake(far,m=>{
                int mainTie=director?0xd9235c:chief?0xffbd2b:0x73fae4;
                int knotTie=director?0xff4d86:chief?0xff9926:0x00b7bf;
                m.Loft(J,mainTie,8,.35,.1,new Ring(-.355,.008,.007,.084),
                    new Ring(-.312,.064,.017,.087),new Ring(-.157,.035,.012,.043),new Ring(0,.027,.014));
                m.SoftBox(J,knotTie,.09,.078,.052,.017);
                m.SoftBox(J.Move(0,-.183,.072).Lean(.15),director?Gold:Ivory,.093,.021,.009,.004);
            });
            if (director)
            {
                Stamp=bake(far,LaserPointerShape);
                Pie=bake(far,KpiTabletShape);
            }
            else if (boss)
            {
                Stamp=bake(far,ArchetypeStamp);
                Pie=bake(far,ArchetypePie);
            }
            else
            {
                if(job!=Role.Snitch)
                {
                    Phone=bake(far,m=>Prop(m,false));
                    Clipboard=bake(far,m=>Prop(m,true));
                    return;
                }
                Phone=bake(far,m=>{
                    m.SoftBox(J,Ink,.175,.316,.044,.019);
                    m.SoftBox(J.Move(0,0,.022),0x18b6b1,.158,.3,.012,.005);
                    m.SoftBox(J.Move(-.031,.083,.038),0x11223a,.085,.115,.033,.013);
                    m.Oval(J.Move(-.032,.094,.056),0x68f9ff,.034,.034,.008);
                    m.Oval(J.Move(-.032,.094,.063),Ink,.023,.023,.008);
                    m.Oval(J.Move(.038,.106,.036),Ivory,.018,.018,.008);
                    m.SoftBox(J.Move(.015,-.046,.034).Lean(.12),0xffcf6d,.095,.089,.009,.003);
                    m.SoftBox(J.Move(.015,-.035,.04).Lean(.12),0xef5640,.071,.015,.006,.003);
                    m.SoftBox(J.Move(0,0,-.022),0x82e6f4,.14,.278,.008,.004);
                });
                Clipboard=bake(far,m=>{
                    m.SoftBox(J,0x763551,.345,.422,.044,.021);
                    m.SoftBox(J.Move(0,0,.023),Ivory,.304,.389,.023,.01);
                    m.SoftBox(J.Move(0,.191,.044),Gold,.14,.078,.017,.007);
                    for(int i=0;i<4;i++) m.SoftBox(J.Move(-.04,.101-i*.052,.037),0x854664,.152,.013,.008,.003);
                    m.Oval(J.Move(.071,-.116,.038),0xff4439,.062,.047,.01);
                });
            }
        }

        private static void Limb(CharacterMesh m,int c,double a,double b)
        {
            m.Loft(J,c,10,.78,.62,new Ring(-.039,a*.63,a*.63),new Ring(.01,a,a),
                new Ring(.258,b,b),new Ring(.322,b*.85,b*.85));
        }

        private void Tailor(CharacterMesh m)
        {
            m.Loft(J,suit,18,.68,.58,
                new Ring(-.105,.316,.194),new Ring(-.088,.36,.226),new Ring(.126,.377,.245,.02),
                new Ring(.376,.35,.219,.008),new Ring(.535,.392,.218),
                new Ring(.589,.308,.162),new Ring(.638,.114,.125));
            m.Loft(J.Move(0,.016,.024),Ivory,12,.73,.66,new Ring(.108,.076,.24),
                new Ring(.387,.15,.22),new Ring(.564,.165,.194),new Ring(.647,.145,.129));
            m.Rod(P(0,.58,0),P(0,.78,0),skin,.112);
            for (int s=-1;s<=1;s+=2)
            {
                int lapel=director?0x0d1b33:chief?0x611c32:0x382851;
                CharacterMesh.Panel(P(.152*s,.628,.144),P(.297*s,.519,.161),
                    P(.238*s,.424,.226),P(0,.088,.273),lapel,J.Z);
                CharacterMesh.Triangle(P(.25*s,.465,.225),P(.306*s,.387,.18),P(0,.086,.275),trim,J.Z);
                CharacterMesh.Triangle(P(.158*s,.636,.154),P(0,.556,.221),P(.115*s,.45,.245),Ivory,J.Z);
                m.Rod(P(.14*s,.584,.202),P(.03*s,.142,.278),Gold,.008);
                for (int i=0;i<2;++i) m.Oval(J.Move(.114*s,.107-i*.108,.261-i*.021),Gold,.024,.024,.012);
                m.SoftBox(J.Move(.258*s,.04,.205).Turn(.42*s).Lean(.08*s),lapel,.131,.034,.029,.008);
            }
            var badge=J.Move(.266,.328,.172).Turn(.48).Lean(-.15);
            m.SoftBox(badge,chief||director?Gold:0x29cec9,.139,.114,.032,.011);
            m.SoftBox(badge.Move(0,0,.021),director?0x182b47:Ivory,.109,.066,.015,.005);
            m.SoftBox(badge.Move(0,0,.029),director?0xff2e76:Ink,.065,.013,.009,.003);
            if(!chief && !director) m.SoftBox(badge.Move(0,-.121,.023),0xef4e71,.083,.115,.031,.011);
            if(chief && archetype!=BossKind.Classic) BossJacketExtras(m);
        }

        private void Face(CharacterMesh m)
        {
            m.Loft(J,skin,22,.71,.86,
                new Ring(-.287,chief?.135:.073,.147,.061),new Ring(-.262,.222,.216,.045),
                new Ring(-.164,chief?.328:.284,.287,.021),new Ring(.01,.31,.291),
                new Ring(.164,.297,.255,-.018),new Ring(.251,.231,.196,-.019),
                new Ring(.27,.118,.123,-.017));
            for (int s=-1;s<=1;s+=2)
            {
                m.Oval(J.Move(s*.31,-.069,.016),skin,.064,.083,.044);
                m.Oval(J.Move(s*.331,-.067,.049),0xdd683d,.031,.038,.015,8);
                m.Oval(J.Move(.201*s,-.112,.251).Turn(.64*s),0xf37759,.048,.024,.01,8);
                if (chief) m.Oval(J.Move(.28*s,.079,-.04),0xada5a2,.046,.145,.17,12);
            }
            m.Oval(J.Move(0,-.065,.299),chief?0xe46731:0xf0854d,.064,.049,.051);
            m.Oval(J.Move(-.018,-.044,.342),0xffbb79,.021,.01,.004,8);
            int hair=director?0x1a2030:chief?0x302133:0x301e4f;
            m.Loft(J,hair,18,.72,.68,new Ring(-.165,.229,.127,-.144),
                new Ring(.038,.315,.207,-.093),new Ring(.187,.32,.249,-.049),
                new Ring(.277,.257,.242),new Ring(.313,.16,.152));
            if (director)
            {
                // Slicked silver-black executive hair + gold-rim glasses.
                for(int i=-2;i<=2;++i)
                {
                    var q=J.Move(i*.095,.265-Math.Abs(i)*.012,.065).Nod(-.32);
                    m.Oval(q,Math.Abs(i)==2?0xb2bfd0:hair,.088,.11,.19,12);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    m.Oval(J.Move(.278*s,.082,-.02),0xc4d0de,.045,.135,.16,10);
                    var gl=J.Move(.132*s,.012,.298).Turn(.18*s);
                    m.SoftBox(gl,Gold,.196,.126,.024,.009);
                    m.SoftBox(gl.Move(0,0,.012),0x8ff4ff,.168,.098,.012,.004);
                    m.Rod(gl.Point(.094*s,.024,0),P(.305*s,.022,.02),Gold,.011);
                }
                m.SoftBox(J.Move(0,.024,.312),Gold,.11,.02,.018,.006);
            }
            else if (chief)
            {
                if(archetype!=BossKind.Classic)
                {
                    BossHeadgear(m);
                }
                else
                {
                    for(int i=0;i<5;i++)
                    {
                        var q=J.Move(-.225+.111*i,.226+i*.012,.127).Lean(-.52).Nod(.36);
                        m.Oval(q,i<2?0x3e2841:hair,.111,.152,.153,12);
                        if(!m.Far) m.Oval(q.Move(-.022,.03,.135),0x634059,.018,.058,.013);
                    }
                    m.Oval(J.Move(-.21,.246,.13).Lean(-.6).Nod(.25),hair,.123,.193,.144,14);
                    for(int s=-1;s<=1;s+=2)
                        m.Oval(J.Move(.066*s,-.115,.314).Lean(-.14*s),0x4b2831,.072,.024,.018,10);
                }
            }
            else if(job!=Role.Snitch) Headgear(m);
            else
            {
                m.Oval(J.Move(-.089,.202,.171).Lean(-.19),hair,.244,.092,.137,14);
                m.Oval(J.Move(.184,.187,.178).Lean(.43),0x3f2755,.137,.099,.129,12);
                m.Sweep(hair,J.Z,new[]{P(.081,.261,.036),P(.14,.372,0),P(.232,.42,-.01),P(.286,.40,.015)},
                    new[]{.067,.051,.035,.005},.65);
                m.SoftBox(J.Move(0,.012,.313),0x38234a,.154,.027,.026,.009);
                for(int s=-1;s<=1;s+=2)
                {
                    var q=J.Move(.138*s,.003,.284).Turn(.21*s);
                    m.SoftBox(q,0x241937,.242,.195,.047,.021);
                    m.SoftBox(q.Move(0,0,.024),0xbffff8,.208,.163,.022,.01);
                    m.Rod(q.Point(.105*s,.036,0),P(.32*s,.021,0),0x28213e,.013);
                }
            }
        }

        private void Mood(CharacterMesh m,int state)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var j=J.Move((chief?.123:.135)*s,.007,chief?.279:job==Role.Snitch?.313:.272).Turn((chief?.29:.21)*s);
                var brow=j.Move(0,state==1?.118:.09,.019).Lean(s*(state==0?.34:-.14));
                m.SoftBox(brow,Ink,.181,.045,.045,.016);
                if (state==2)
                {
                    m.SoftBox(j.Move(0,-.006,.04).Lean(-.12*s),Ink,.133,.026,.023,.01);
                    continue;
                }
                double h=state==1?.073:.052;
                m.Oval(j,Ivory,.086,h,.033,12);
                var eye=j.Move(-.024*s,-.006,.032);
                if(job==Role.Flatter && state==0) { Heart(m,eye,.047,0xed205b); continue; }
                m.Oval(eye,0x332139,.032,h*.81,.016);
                m.Oval(eye.Move(-.008,.013,.014),Ivory,.011,.014,.006,8);
                if (!chief) m.Oval(j.Move(.068*s,.028,.029).Lean(-.42),0xffffff,.013,.033,.006,8);
            }
            var lip=J.Move(0,-.177,.306).Nod(.37);
            if (state!=0) m.Oval(lip,0x70222d,state==2?.048:.067,.058,.017,12);
            else
            {
                m.SoftBox(lip.Lean(chief?0:.18),0x77263b,.208,.07,.025,.012);
                m.SoftBox(lip.Move(.002,.011,.015).Lean(chief?0:.18),Ivory,.176,.033,.012,.004);
                m.SoftBox(lip.Move(.043,-.021,.013).Lean(chief?0:.18),0xff7570,.076,.019,.01,.004);
            }
        }

        internal static void StampShape(CharacterMesh m)
        {
            m.SoftBox(J.Move(0,-.161,0),0x8c1f35,.49,.078,.4,.028);
            m.SoftBox(J.Move(0,-.093,0),0xff4942,.464,.082,.376,.029);
            m.SoftBox(J.Move(0,-.053,0),Gold,.391,.019,.315,.009);
            m.Loft(J,0xb32c37,12,.96,.58,new Ring(-.05,.157,.128),new Ring(.032,.067,.067),
                new Ring(.16,.055,.055),new Ring(.224,.105,.099),new Ring(.285,.089,.084),new Ring(.308,.045,.046));
            m.Rod(P(0,.137,0),P(0,.155,0),Gold,.065);
            m.SoftBox(J.Move(0,-.10,.192),Ivory,.175,.032,.016,.008);
        }

        internal static void Pizza(CharacterMesh m)
        {
            m.Loft(J,0xe68c37,20,1,.42,new Ring(-.037,.203,.203),new Ring(.004,.25,.25),
                new Ring(.046,.239,.239),new Ring(.054,.22,.22));
            m.Rod(P(0,.056,0),P(0,.063,0),0xffcf5a,.214,1,1,20);
            for(int i=0;i<7;i++)
            {
                var j=J.Turn(i*.8976);
                m.Oval(j.Move(0,.066,.151),0xe44138,.041,.009,.041,8);
                m.SoftBox(j.Move(.041,.071,.068).Turn(i),0x42903d,.018,.009,.055,.004);
            }
        }

        internal static void KpiTabletShape(CharacterMesh m)
        {
            // Floating executive KPI clipboard / glowing tablet.
            m.SoftBox(J,0x14253d,.38,.48,.045,.018);
            m.SoftBox(J.Move(0,0,.026),0x1de4ff,.33,.41,.015,.006);
            m.SoftBox(J.Move(0,.21,.036),Gold,.16,.065,.02,.007);
            double[] heights={.08,.14,.20,.26};
            for(int i=0;i<4;++i)
            {
                double h=heights[i];
                m.SoftBox(J.Move(-.105+i*.07,-.14+h*.5,.038),i==3?0xff2e76:Gold,.045,h,.012,.003);
            }
            m.SoftBox(J.Move(0,.12,.038),0xff2e76,.26,.024,.012,.004);
        }

        internal static void LaserPointerShape(CharacterMesh m)
        {
            // Glowing crimson-gold executive laser pointer.
            m.Rod(P(0,0,-.12),P(0,0,.22),0x253247,.034,1,1,12);
            m.Rod(P(0,0,.02),P(0,0,.08),Gold,.039,1,1,12);
            m.Rod(P(0,0,.20),P(0,0,.28),Gold,.042,1,1,12);
            m.Rod(P(0,0,.28),P(0,0,.35),0xff1f68,.034,1,1,12);
            m.Oval(J.Move(0,0,.36),0xffb8ec,.042,.042,.042,10);
        }
    }
}
