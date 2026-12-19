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

        private static int ArchetypeSuit(Role job, BossKind kind)
        {
            if (job != Role.Boss || kind == BossKind.Classic) return Suit[(int)job];
            switch (kind)
            {
                case BossKind.SecurityChief: return 0x1a3154;
                case BossKind.HeadChef: return 0xf1f5f9;
                case BossKind.StreamProducer: return 0x2b1b47;
                case BossKind.KpiAuditor: return 0x1e2c42;
                case BossKind.CeoMech: return 0x141b29;
                default: return Suit[(int)job];
            }
        }

        private static int ArchetypeTrim(Role job, BossKind kind)
        {
            if (job != Role.Boss || kind == BossKind.Classic) return Accent[(int)job];
            switch (kind)
            {
                case BossKind.SecurityChief: return 0xfacc15;
                case BossKind.HeadChef: return 0xdc2626;
                case BossKind.StreamProducer: return 0xf43f5e;
                case BossKind.KpiAuditor: return 0x22d3ee;
                case BossKind.CeoMech: return 0xf59e0b;
                default: return Accent[(int)job];
            }
        }

        private void BossJacketExtras(CharacterMesh m)
        {
            switch (archetype)
            {
                case BossKind.SecurityChief:
                    // Hi-vis patrol sash + twin red/blue flashing shoulder beacons
                    m.Rod(P(-.30,.56,.20),P(.28,.05,.24),0xfacc15,.042);
                    m.SoftBox(J.Move(-.34,.60,.02),0xef4444,.14,.11,.14,.028);
                    m.SoftBox(J.Move(.34,.60,.02),0x3b82f6,.14,.11,.14,.028);
                    break;
                case BossKind.HeadChef:
                    // Crimson neckerchief + double-breasted chef coat buttons
                    m.SoftBox(J.Move(0,.56,.19),0xdc2626,.24,.09,.12,.024);
                    m.SoftBox(J.Move(0,.44,.25),0xef4444,.11,.14,.05,.014);
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; ++i)
                            m.Oval(J.Move(.10 * s, .42 - i * .12, .265), Ink, .022, .022, .012, 8);
                    break;
                case BossKind.StreamProducer:
                    // Towering glowing LED Ring-Light rig behind shoulders + ON-AIR chest badge
                    var ring = J.Move(0, .96, -.26);
                    for (int i = 0; i < 12; ++i)
                    {
                        double a = i * Math.PI * 2 / 12;
                        double b = (i + 1) * Math.PI * 2 / 12;
                        m.Rod(ring.Point(Math.Cos(a) * .46, Math.Sin(a) * .46, 0),
                            ring.Point(Math.Cos(b) * .46, Math.Sin(b) * .46, 0),
                            i % 2 == 0 ? 0xffffff : 0x7df9ff, .036);
                    }
                    m.Rod(P(0, .52, -.22), P(0, .54, -.26), Ink, .035);
                    m.SoftBox(J.Move(0, .42, .27), 0xf43f5e, .26, .09, .03, .009);
                    break;
                case BossKind.KpiAuditor:
                    // Cold cyber-slate shoulder holo-fins & chest KPI scanner bar
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.SoftBox(J.Move(.40 * s, .55, -.02).Lean(-.22 * s), 0x0f172a, .16, .08, .28, .02);
                        m.SoftBox(J.Move(.42 * s, .59, .02).Lean(-.22 * s), 0x22d3ee, .11, .025, .24, .008);
                    }
                    m.SoftBox(J.Move(0, .38, .27), 0xff1f5a, .24, .055, .025, .008);
                    break;
                case BossKind.CeoMech:
                    // MASSIVE Exo-Armored Chairman Mech Pauldrons + Shoulder KPI Missile Pods + Hydraulic Pistons + 996 Core!
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Heavy beveled obsidian & gold layered shoulder pauldrons
                        var pld = J.Move(.52 * s, .58, 0).Lean(-.22 * s);
                        m.SoftBox(pld, 0x162033, .38, .28, .46, .06);
                        m.SoftBox(pld.Move(.06 * s, .13, 0), Gold, .32, .065, .42, .018);
                        m.SoftBox(pld.Move(.16 * s, -.02, .16), 0xff2438, .09, .14, .09, .018);
                        // Shoulder-mounted twin golden KPI rocket pods
                        var pod = pld.Move(.04 * s, .24, -.04);
                        m.SoftBox(pod, 0x0f172a, .22, .14, .26, .028);
                        m.Oval(pod.Move(-.05, 0, .13), 0xff4d2e, .042, .042, .025, 8);
                        m.Oval(pod.Move(.05, 0, .13), 0xfacc15, .042, .042, .025, 8);
                        // Chrome hydraulic torso-to-shoulder pistons
                        m.Rod(P(.24 * s, .22, .22), P(.44 * s, .52, .12), 0x94a3b8, .036, 1, 1, 10);
                        m.Rod(P(.32 * s, .34, .18), P(.40 * s, .46, .14), Gold, .048, 1, 1, 10);
                        // Twin back rocket exhaust thrusters
                        m.Rod(P(.22 * s, .58, -.26), P(.26 * s, .20, -.36), 0x2b364d, .115, 1, .82, 12);
                        m.Rod(P(.26 * s, .20, -.36), P(.27 * s, .13, -.38), Gold, .105, 1, 1.15, 12);
                        m.Oval(J.Move(.27 * s, .11, -.39), 0xff6b2c, .092, .072, .092, 10);
                    }
                    // Layered chamfered chest armor + armored vents + blazing 996 Crimson Arc Reactor Core
                    m.SoftBox(J.Move(0, .35, .21), 0x1b263b, .58, .42, .20, .05);
                    m.SoftBox(J.Move(0, .10, .22), 0x0f172a, .42, .14, .16, .03);
                    for (int v = -1; v <= 1; v += 2)
                        m.SoftBox(J.Move(.20 * v, .24, .29), Gold, .10, .05, .04, .01);
                    m.Rod(P(0, .39, .27), P(0, .39, .32), Gold, .155, 1, 1, 18);
                    m.Oval(J.Move(0, .39, .33), 0xff2438, .122, .122, .048, 14);
                    m.Oval(J.Move(0, .39, .358), 0xfff3a1, .062, .062, .028, 10);
                    // High armored executive collar & neck conduit behind head
                    m.SoftBox(J.Move(0, .66, -.16), Gold, .50, .18, .12, .028);
                    m.SoftBox(J.Move(0, .62, -.12), 0x1e293b, .42, .14, .10, .02);
                    break;
            }
        }

        private void BossHeadgear(CharacterMesh m)
        {
            var hat = J.Move(0, .23, 0);
            switch (archetype)
            {
                case BossKind.SecurityChief:
                    // Peaked police/security cap with gold badge + dark aviator shades
                    m.Loft(hat, 0x162b4a, 16, .95, .75, new Ring(-.04, .34, .31), new Ring(.08, .36, .34),
                        new Ring(.16, .39, .36), new Ring(.21, .28, .26));
                    m.SoftBox(hat.Move(0, -.03, .26).Nod(.22), 0x0d1522, .46, .04, .28, .015);
                    m.SoftBox(hat.Move(0, .07, .35), Gold, .13, .13, .04, .012);
                    for (int s = -1; s <= 1; s += 2)
                        m.SoftBox(J.Move(.13 * s, .01, .30).Turn(.20 * s), 0x0f172a, .20, .11, .035, .012);
                    break;
                case BossKind.HeadChef:
                    // Tall pleated white Chef Toque hat + fiery bushy mustache!
                    m.Rod(hat.Point(0, -.04, 0), hat.Point(0, .24, 0), 0xf8fafc, .32, 1, 1.05, 18);
                    m.Oval(hat.Move(0, .34, 0), 0xffffff, .38, .22, .36, 16);
                    for (int i = 0; i < 6; ++i)
                    {
                        double a = i * Math.PI / 3;
                        m.Oval(hat.Move(Math.Cos(a) * .20, .30, Math.Sin(a) * .18), 0xf1f5f9, .20, .18, .20, 12);
                    }
                    for (int s = -1; s <= 1; s += 2)
                        m.Oval(J.Move(.09 * s, -.11, .32).Lean(-.22 * s), 0x3b2318, .12, .042, .035, 10);
                    break;
                case BossKind.StreamProducer:
                    // Flashy spiky producer hair + oversized glowing pink studio headphones & mic
                    for (int i = -2; i <= 2; ++i)
                        m.Oval(hat.Move(i * .09, .05, .08).Nod(-.28), 0xf43f5e, .09, .14, .18, 10);
                    m.Rod(P(-.34, .06, 0), P(-.26, .31, 0), 0x1e1b2e, .045);
                    m.Rod(P(.34, .06, 0), P(.26, .31, 0), 0x1e1b2e, .045);
                    m.Rod(P(-.26, .31, 0), P(.26, .31, 0), 0xf43f5e, .042);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Oval(J.Move(.35 * s, .01, .02), 0x1e1b2e, .085, .14, .14, 12);
                        m.Oval(J.Move(.40 * s, .01, .02), 0x38bdf8, .045, .09, .09, 10);
                    }
                    m.Rod(P(.35, -.02, .06), P(.14, -.16, .34), Ink, .018);
                    m.Oval(J.Move(.12, -.16, .35), 0xf43f5e, .05, .038, .038, 10);
                    break;
                case BossKind.KpiAuditor:
                    // Glowing crimson cyber-AR visor + slicked silver-blue hair + dual data antennas
                    m.SoftBox(J.Move(0, .02, .27), 0x0f172a, .62, .16, .16, .032);
                    m.SoftBox(J.Move(0, .02, .345), 0xff1f5a, .52, .085, .035, .012);
                    m.SoftBox(J.Move(0, .02, .362), 0xffd1e0, .38, .028, .016, .005);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Rod(P(.32 * s, .08, -.02), P(.36 * s, .46, -.08), 0x334155, .022);
                        m.Oval(J.Move(.36 * s, .47, -.08), 0x22d3ee, .045, .045, .045, 10);
                    }
                    break;
                case BossKind.CeoMech:
                    // Sculpted Gundam-Style Corporate Exo-Mech Helmet: angled brow, faceplate, chin guard & golden V-crest!
                    m.SoftBox(J.Move(0, .08, -.03), 0x141d2e, .66, .54, .64, .12);
                    // Angled armored brow ridge overhang + lower metallic jaw/chin guard
                    m.SoftBox(J.Move(0, .19, .24).Nod(.18), 0x1e293b, .62, .14, .24, .035);
                    m.SoftBox(J.Move(0, -.12, .22).Nod(-.14), 0x334155, .44, .16, .22, .035);
                    m.SoftBox(J.Move(0, -.16, .31), Gold, .18, .08, .08, .016);
                    // Recessed dark optic housing + blazing crimson cyclops scanner + white-gold core slit
                    m.SoftBox(J.Move(0, .05, .29), 0x090d16, .58, .16, .10, .025);
                    m.SoftBox(J.Move(0, .05, .34), 0xff1e38, .50, .09, .04, .014);
                    m.SoftBox(J.Move(0, .05, .36), 0xfff3a1, .28, .034, .02, .006);
                    // Golden V-Fin Executive Crown Crest + Twin Swept Antenna Blades + Armored Cheek Fins
                    m.SoftBox(J.Move(0, .35, .16), Gold, .22, .16, .14, .024);
                    m.SoftBox(J.Move(0, .40, .22), 0xff2438, .11, .11, .07, .016);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.SoftBox(J.Move(.22 * s, .38, .18).Lean(-.48 * s).Turn(-.16 * s), Gold, .34, .075, .05, .012);
                        m.Rod(P(.32 * s, .22, .02), P(.52 * s, .58, -.12), Gold, .052, 1, .38, 10);
                        m.SoftBox(J.Move(.34 * s, -.02, .06).Turn(.15 * s), 0x334155, .10, .28, .28, .025);
                        m.SoftBox(J.Move(.38 * s, .02, .10), Gold, .04, .14, .16, .01);
                    }
                    break;
            }
        }

        private void ArchetypeStamp(CharacterMesh m)
        {
            switch (archetype)
            {
                case BossKind.SecurityChief:
                    // Heavy Security Riot Stun-Baton
                    m.Rod(P(0, -.12, 0), P(0, .58, 0), 0x162032, .048, 1, 1, 12);
                    m.Rod(P(0, .04, 0), P(0, .14, 0), 0xfacc15, .054, 1, 1, 12);
                    m.Rod(P(0, .54, 0), P(0, .68, 0), 0x38bdf8, .056, 1, 1.1, 12);
                    m.Oval(J.Move(0, .70, 0), 0xe0f7ff, .062, .062, .062, 10);
                    break;
                case BossKind.HeadChef:
                    // Giant Stainless Steel Cafeteria Soup Ladle
                    m.Rod(P(0, -.10, 0), P(0, .62, 0), 0xcbd5e1, .034, 1, 1, 10);
                    m.Oval(J.Move(0, .68, .10), 0x94a3b8, .18, .12, .18, 14);
                    m.Oval(J.Move(0, .73, .10), 0xff5a1f, .14, .05, .14, 12);
                    break;
                case BossKind.StreamProducer:
                    // Giant Studio Broadcast Megaphone / Spotlight
                    var horn = J.Move(0, .12, .10).Nod(Math.PI * .5);
                    m.Loft(horn, 0xf43f5e, 14, 1, .65, new Ring(-.18, .08, .08), new Ring(-.06, .12, .12),
                        new Ring(.20, .24, .24), new Ring(.25, .26, .26));
                    m.Rod(horn.Point(0, .22, 0), horn.Point(0, .26, 0), 0xffffff, .26, 1, 1, 16);
                    break;
                case BossKind.KpiAuditor:
                    LaserPointerShape(m);
                    break;
                case BossKind.CeoMech:
                    // Colossal Gilded Hydraulic OVERTIME Stamp Hammer!
                    m.SoftBox(J.Move(0, -.20, 0), 0x7f1d1d, .64, .11, .52, .035);
                    m.SoftBox(J.Move(0, -.10, 0), 0xff2438, .60, .11, .48, .035);
                    m.SoftBox(J.Move(0, -.03, 0), Gold, .54, .04, .44, .014);
                    m.Rod(P(0, 0, 0), P(0, .42, 0), 0x1e293b, .095, 1, .85, 14);
                    m.Rod(P(0, .16, 0), P(0, .24, 0), Gold, .115, 1, 1, 14);
                    m.Oval(J.Move(0, .44, 0), Gold, .14, .12, .14, 12);
                    break;
                default:
                    StampShape(m);
                    break;
            }
        }

        private void ArchetypePie(CharacterMesh m)
        {
            switch (archetype)
            {
                case BossKind.SecurityChief:
                    // Heavy Security Riot Shield
                    m.SoftBox(J, 0x162b4a, .48, .62, .06, .025);
                    m.SoftBox(J.Move(0, .14, .035), 0x38bdf8, .34, .12, .02, .008);
                    m.SoftBox(J.Move(0, -.08, .035), 0xfacc15, .36, .07, .02, .008);
                    break;
                case BossKind.HeadChef:
                    // Fiery Sizzling Wok
                    Skillet(m, J);
                    m.Oval(J.Move(0, .15, 0), 0xff451a, .22, .06, .22, 12);
                    break;
                case BossKind.StreamProducer:
                    // Cinema Clapperboard
                    m.SoftBox(J, 0x0f172a, .44, .36, .045, .016);
                    m.SoftBox(J.Move(0, .17, .005).Lean(.16), 0xffffff, .44, .08, .048, .012);
                    for (int i = -1; i <= 1; ++i)
                        m.SoftBox(J.Move(i * .13, .17, .02).Lean(.42), 0x0f172a, .055, .082, .026, .006);
                    m.SoftBox(J.Move(0, -.04, .026), 0xf43f5e, .32, .04, .012, .004);
                    break;
                case BossKind.KpiAuditor:
                    KpiTabletShape(m);
                    break;
                case BossKind.CeoMech:
                    // Blazing Golden 996 Reactor Core Orb
                    m.Oval(J.Move(0, .06, 0), 0xff2438, .24, .24, .24, 14);
                    m.Oval(J.Move(0, .06, 0), 0xffd24c, .29, .06, .29, 16);
                    m.Oval(J.Move(0, .06, 0).Lean(Math.PI * .5), Gold, .29, .06, .29, 16);
                    break;
                default:
                    Pizza(m);
                    break;
            }
        }
    }
}
