using System;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;
    using Mesh = Canvas3D.DrawList;

    internal sealed partial class CharacterModel
    {
        internal readonly string Id;
        private readonly int Skin,Hair,Cloth,Trousers,Leather,Trim;
        internal readonly bool Woman,Coat;
        internal bool Broad { get {return Id=="C";} }
        internal bool Crew { get {return Id=="Q";} }
        internal bool Laptop { get {return Id=="A";} }
        internal bool Tied { get {return Laptop || Id=="B";} }
        internal readonly Mesh Head, Sleeping, Chest, Pelvis, Thigh, Shin, Shoe, Shirt, Forearm, Palm, Card, Tie;
        internal readonly Mesh Smile, Alert, Content;

        internal CharacterModel(string id,Func<bool,Action<CharacterMesh>,Mesh> bake,bool far)
        {
            Id=id;
            Woman=id=="D" || id=="E" || id=="N2" || Crew;
            Coat=Woman || id=="N1";
            Cloth=0xffe4c1; Hair=0x402726; Skin=0xffb079; Leather=0x4b3027;
            Trousers=0x433949; Trim=0xff791c;
            switch (id)
            {
                case "B":
                    Cloth=0xe6f4f4; Hair=0x203046; Skin=0xffb985; Trim=0x2979e2;
                    Trousers=0x2d394e; Leather=0x2b2a34;
                    break;
                case "C":
                    Hair=0x3f2726; Skin=0xffaa70; Trousers=0x65443e; Trim=0x864378;
                    break;
                case "D":
                    Cloth=0xe1443b; Hair=0x392329; Skin=0xffb683; Leather=0x39222a;
                    Trim=0xc52f29; Trousers=0x393348;
                    break;
                case "E":
                    Hair=0x773929; Cloth=0xffce62; Trim=0x3cb363; Skin=0xffbe80;
                    Trousers=0x29544b; Leather=0x3d7c61;
                    break;
                case "N1":
                    Hair=0x282133; Cloth=0xf18738; Trim=0x2c8ccc; Skin=0xe79559;
                    Trousers=0x313347; Leather=0x464053;
                    break;
                case "N2":
                    Hair=0x5b304d; Cloth=0xb878ca; Trim=0x823c78; Skin=0xffb17b;
                    Trousers=0x51384b; Leather=0x623760;
                    break;
                case "N3":
                    Hair=0x868193; Cloth=0x5395a9; Trim=0xf1ad30; Skin=0xeaa071;
                    Trousers=0x333851; Leather=0x2b2a33;
                    break;
                case "Q":
                    Hair=0x43252a; Cloth=0x0b918b; Trim=0xff7926; Trousers=0x38334a; Leather=0x138580;
                    break;
            }
            ShapeFace();
            Head=bake(far,Skull);
            Sleeping=bake(far,Asleep);
            Smile=bake(far,m=>Awake(m,0));
            Alert=bake(far,m=>Awake(m,1));
            Content=Crew?bake(far,m=>Awake(m,2)):Smile;
            Chest=bake(far,Top);
            Pelvis=bake(far,Waist);
            Thigh=bake(far,Pants);
            Shin=bake(far,LowerLeg);
            Shoe=bake(far,Footwear);
            Shirt=bake(far,UpperArm);
            Forearm=bake(far,BareArm);
            Palm=bake(far,Hand);
            Card=bake(far,Badge);
            Tie=bake(far,Necktie);
        }

        // All shirt detail uses the hip as origin. Tie and badge hang from separate joints.
        private void Top(CharacterMesh m)
        {
            m.Loft(J,CharacterMesh.Tint(Skin,.82),12,.98,.79,new Ring(.355,.086,.084),new Ring(.465,.069,.074),
                new Ring(.56,.078,.079));
            if (Broad) { Vest(m); return; }
            if (Coat) { Jacket(m); return; }
            m.Loft(J,Cloth,14,.78,.42,new Ring(.045,.191,.132),new Ring(.070,.217,.151),
                new Ring(.128,.206,.157,.005),new Ring(.28,.224,.151),
                new Ring(.36,.223,.139),new Ring(.402,.160,.120),new Ring(.416,.075,.075));
            for (int s=-1;s<=1;s+=2)
            {
                m.Sweep(0x12545a,Joint.Front,new[] {P(s*.089,.389,.027),P(s*.105,.38,.116),
                    P(s*.084+.025,.296,.158),P(s*.061+.054,.20,.161),P(.08,.169,.17)},
                    new[] {.012,.012,.012,.011,.010},.31,.6);
                if (Tied) m.Sweep(CharacterMesh.Tint(Trim,.88),Joint.Front,new[] {P(s*.086,.395,.062),P(s*.082,.37,.11),
                    P(s*.021,.303,.161)},new[] {.017,.021,.017},.54,.59);
                V3 a=P(.013*s,.361,.129), b=P(.064*s,.437,.071), c=P(.129*s,.385,.121),
                    d=P(.111*s,.304,.166), e=P(.070*s,.376,.148);
                CharacterMesh.Triangle(a,b,e,0xffddb4,Joint.Front);
                CharacterMesh.Triangle(b,c,e,0xffebce,Joint.Front);
                CharacterMesh.Triangle(c,d,e,0xfff0d1,Joint.Front);
                CharacterMesh.Triangle(c,d,d-Joint.Front*.012,0xbd8a65,J.X*s);
                CharacterMesh.Triangle(d,e,e-Joint.Front*.013,0xb47c4c,J.X*(-s));
            }
        }

        private void Necktie(CharacterMesh m)
        {
            m.Loft(J,Trim,8,.50,.30,new Ring(-.405,.009,.009,.024),
                new Ring(-.345,.063,.014,.021),new Ring(-.196,.044,.014,.011),
                new Ring(-.018,.021,.011),new Ring(0,.026,.008));
            m.Loft(J,CharacterMesh.Tint(Trim,1.08),10,.53,.27,new Ring(-.032,.024,.014),
                new Ring(-.024,.033,.02),new Ring(.015,.043,.023),new Ring(.025,.038,.020));
        }

        private void Badge(CharacterMesh m)
        {
            int card=Id=="A" || Id=="D" || Crew ? 0x0f8e8b:Trim;
            m.SoftBox(J.Move(0,-.054,0),CharacterMesh.Tint(card,.66),.092,.113,.020,.008);
            m.SoftBox(J.Move(0,-.051,.004),card,.086,.102,.018,.006);
            m.SoftBox(J.Move(0,.002,.006),0xafb4ae,.020,.037,.018,.004);
            m.SoftBox(J.Move(0,-.054,.014),0xffecbd,.063,.072,.004,.002);
            if (Id.Length==2) Number(m,J.Move(0,-.054,.018),Id[1]-'0',card);
            else if (Id=="E") Leaf(m,J.Move(0,-.059,.018),.75);
            else if (!m.Far && !Crew)
            {
                m.SoftBox(J.Move(-.010,-.079,.017),0xcf8871,.032,.006,.003,.001);
                m.SoftBox(J.Move(-.01,-.049,.017),Trim,.028,.026,.004,.001);
            }
        }

        private void Waist(CharacterMesh m)
        {
            m.Loft(J,Trousers,12,.79,.53,new Ring(-.114,.127,.106),new Ring(-.064,.193,.128),
                new Ring(.01,.201,.136),new Ring(.065,.19,.121));
            if (Coat) return;
            m.Loft(J,0x372326,14,.8,.42,new Ring(.008,.208,.148),new Ring(.061,.207,.142));
            m.SoftBox(J.Move(0,.032,.142),0x89796a,.086,.043,.018,.005);
            for (int s=-1;s<=1;s+=2) m.SoftBox(J.Move(s*.123,.034,.127).Turn(.32*s),Leather,.026,.061,.018,.004);
        }

        // Limb lengths are normalized to 30 cm and fitted to the actual endpoints.
        private void Pants(CharacterMesh m)
        {
            m.Loft(J,Trousers,12,.84,.47,new Ring(-.066,.054,.06),
                new Ring(-.019,.094,.101),new Ring(.045,.106,.111),
                new Ring(.25,.099,.100),new Ring(.31,.102,.099),new Ring(.35,.076,.083));
        }

        private void LowerLeg(CharacterMesh m)
        {
            m.Loft(J,CharacterMesh.Tint(Trousers,.92),12,.82,.39,new Ring(-.049,.075,.078),new Ring(.016,.099,.104),
                new Ring(.13,.105,.112,-.013),new Ring(.237,.095,.086),new Ring(.294,.084,.085));
            m.Loft(J,Trousers,12,.74,.34,new Ring(.21,.091,.092),new Ring(.223,.103,.098),
                new Ring(.275,.097,.097),new Ring(.294,.091,.086));
        }

        // Ankle origin 9 cm above the floor.
        private void Footwear(CharacterMesh m)
        {
            bool sneakers=Crew || Id=="E" || Id=="N1";
            m.Loft(J,sneakers?0xffebcb:0x322022,14,.60,.21,new Ring(-.090,.090,.139,.058),
                new Ring(-.084,.095,.146,.058),new Ring(-.055,.095,.147,.058),new Ring(-.049,.090,.142,.058));
            m.Loft(J,Leather,14,.72,.37,new Ring(-.056,.092,.146,.054),
                new Ring(-.007,.086,.131,.048),new Ring(.020,.075,.092,.022),new Ring(.055,.058,.062,.007));
            if (m.Far) return;
            m.SoftBox(J.Move(0,.010,.114).Nod(.51),sneakers?0xfff0cf:CharacterMesh.Tint(Leather,1.34),.12,.021,.030,.005);
            if (sneakers) m.SoftBox(J.Move(0,-.028,.168),0xffedce,.153,.045,.072,.012);
            for (int i=0;i<3;i++) m.SoftBox(J.Move(0,-.09,.15-.075*i),0x241719,.16,.005,.021,.003);
        }

        private void UpperArm(CharacterMesh m)
        {
            m.Loft(J,Coat?Cloth:Skin,10,.92,.72,new Ring(.090,.076,.08),new Ring(.208,.066,.071),
                new Ring(.29,.067,.067),new Ring(.338,.042,.044));
            m.Loft(J,Cloth,12,.89,.54,new Ring(-.064,.040,.045),new Ring(-.022,.083,.086),
                new Ring(.07,.094,.102),new Ring(.193,.093,.092));
            m.Loft(J,Crew?0xffefcf:CharacterMesh.Tint(Cloth,1.04),12,.79,.39,new Ring(.126,.090,.097),new Ring(.134,.101,.105),
                new Ring(.193,.10,.104),new Ring(.206,.092,.099));
        }

        private void BareArm(CharacterMesh m)
        {
            m.Loft(J,Coat?Cloth:Skin,12,.94,.71,new Ring(-.049,.036,.035),new Ring(-.008,.065,.069),
                new Ring(.09,.069,.069),new Ring(.21,.056,.054),new Ring(.298,.048,.045));
            if (Coat)
            {
                m.Loft(J,CharacterMesh.Tint(Cloth,.91),12,.72,.44,new Ring(.143,.065,.062),
                    new Ring(.157,.081,.079),new Ring(.234,.079,.077),new Ring(.246,.066,.064));
                m.Loft(J,Skin,10,.9,.73,new Ring(.23,.054,.053),new Ring(.30,.051,.049));
            }
        }

        private void Hand(CharacterMesh m)
        {
            m.Loft(J,Skin,10,.76,.76,new Ring(-.034,.041,.039),new Ring(.015,.067,.056),
                new Ring(.066,.066,.052),new Ring(.102,.054,.039),new Ring(.114,.036,.027));
            m.Oval(J.Move(-.037,.033,.044).Lean(.37),Skin,.027,.059,.026);
            if (!m.Far)
                for (int i=0;i<3;i++)
                    m.Oval(J.Move(.034*(i-1),.084,.018),Skin,.021,.033,.025,8);
        }
    }
}
