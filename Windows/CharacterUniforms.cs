using System;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;

    internal sealed partial class CharacterModel
    {
        private static V3 Knit(double angle,double y)
        {
            double q=(y-.125)/.30;
            return P(Math.Sin(angle)*(.232-.043*q*q),y,Math.Cos(angle)*(.182-.038*q*q)+.018);
        }

        // Stagger the rows by half a stitch. A diamond shares its edges with
        // four neighbours and wraps round the whole stomach without decals.
        private void Vest(CharacterMesh m)
        {
            const double arc=Math.PI/10;
            for (int k=0;k<20;k++)
            for (int row=0;row<6;row++)
            {
                if ((k+row)%2==1) continue;
                double t=k*arc,y=.062+.066*row;
                V3 left=Knit(t-arc,y),right=Knit(t+arc,y),top=Knit(t,y+.066),bottom=Knit(t,y-.066);
                V3 front=P(Math.Sin(t),0,Math.Cos(t));
                int plum=row%2==0?0x753967:0xac5e94;
                if (row<5) CharacterMesh.Triangle(left,right,top,plum,front);
                if (row>0) CharacterMesh.Triangle(left,right,bottom,CharacterMesh.Tint(plum,.94),front);
            }
            m.Loft(J,0x633054,20,.96,.46,new Ring(.032,.219,.177,.018),
                new Ring(.047,.232,.182,.018),new Ring(.076,.232,.183,.018));
            m.Loft(J,Cloth,20,.96,.46,new Ring(.378,.202,.152,.018),
                new Ring(.398,.201,.153,.018),new Ring(.42,.131,.118),new Ring(.427,.076,.076));
            for (int s=-1;s<=1;s+=2)
            {
                V3 l=P(0,.289,.207),a=P(.055*s,.442,.137),b=P(.143*s,.411,.133),
                    c=P(.111*s,.315,.203),d=P(.067*s,.384,.206);
                var middle=P(0,.382,.207);
                CharacterMesh.Triangle(l,d,middle,0xffddb4,J.Z);
                CharacterMesh.Panel(middle,d,a,P(0,.445,.11),0xffebce,J.Z);
                m.Sweep(0x69365e,J.Z,new[] {P(0,.286,.2),P(s*.084,.328,.183),
                    P(s*.145,.397,.121),P(s*.171,.415,.001)},new[] {.018,.022,.021,.022},.49);
                CharacterMesh.Triangle(l,d,P(.089*s,.332,.194),0xf7d3a9,Joint.Front);
                CharacterMesh.Triangle(a,b,d,0xffebce,Joint.Front);
                CharacterMesh.Triangle(b,c,d,0xfff0d1,Joint.Front);
                CharacterMesh.Panel(c,d,d-Joint.Front*.014,c-Joint.Front*.014,0xbd8a65,J.X*s);
            }
        }

        private void Jacket(CharacterMesh m)
        {
            bool blazer=Id=="D" || Id=="N2";
            int fold=CharacterMesh.Tint(Cloth,.77);
            m.Loft(J,Cloth,14,.79,.43,new Ring(-.041,.221,.148),new Ring(.01,.206,.151),
                new Ring(.135,.175,.125),new Ring(.250,.207,.158,.016),new Ring(.36,.22,.141),
                new Ring(.395,.175,.107),new Ring(.407,.09,.078));
            if (Id=="E") Satchel(m);
            if (Crew) m.Loft(J,0xffebc3,14,.79,.43,new Ring(.024,.209,.151),new Ring(.081,.194,.143));
            int lining=blazer?0xffead1:0xfff3d9;
            CharacterMesh.Panel(P(-.039,.162,.151),P(.039,.162,.151),P(.065,.265,.182),P(-.065,.265,.182),lining,J.Z);
            CharacterMesh.Panel(P(-.065,.265,.182),P(.065,.265,.182),P(.087,.376,.147),P(-.087,.376,.147),lining,J.Z);
            CharacterMesh.Panel(P(-.087,.376,.147),P(.087,.376,.147),P(.084,.41,.076),P(-.084,.41,.076),lining,J.Z);
            for (int s=-1;s<=1;s+=2)
            {
                V3 lower=P(.048*s,-.044,.159),mid=P(.029*s,.15,.152),upper=P(.082*s,.392,.144),
                    outer=P(.146*s,.289,.164),point=P(.129*s,.344,.149),collar=P(.145*s,.416,.06);
                CharacterMesh.Triangle(mid,lower,P(.090*s,.015,.151),fold,Joint.Front);
                V3 crease=P(.059*s,.261,.191);
                CharacterMesh.Triangle(crease,outer,mid,CharacterMesh.Tint(Cloth,1.10),J.Z);
                CharacterMesh.Triangle(crease,outer,upper,Cloth,J.Z);
                CharacterMesh.Triangle(upper,point,collar,CharacterMesh.Tint(Cloth,1.03),J.Z);
                CharacterMesh.Triangle(upper,point,P(.099*s,.32,.179),fold,J.Z);
                if (!blazer)
                    m.Sweep(fold,J.Z,new[] {P(s*.087,.379,.114),P(s*.132,.426,.032),P(s*.121,.418,-.072),
                        P(.049*s,.399,-.113)},new[] {.023,.048,.053,.058},1);
                m.Sweep(Id=="E"?0x216743:0x19555d,J.Z,
                    new[] {P(.084*s,.389,.094),P(.081*s,.35,.148),P(.046*s,.245,.189),P(0,.175,.188)},
                    new[] {.01,.011,.011,.012},.45,.65);
                m.SoftBox(J.Move(.147*s,.053,.119).Turn(s*.61).Lean(-s*.23),fold,.090,.037,.019,.005);
                if (!m.Far) m.SoftBox(J.Move(.15*s,.060,.128).Turn(s*.61).Lean(-s*.23),Cloth,.093,.027,.014,.006);
            }
        }

        private static void Satchel(CharacterMesh m)
        {
            var j=J.Move(0,.232,-.184);
            m.SoftBox(j,0x236b46,.48,.451,.202,.038);
            m.SoftBox(j.Move(0,.016,-.023),0x51c56b,.461,.433,.209,.039);
            m.SoftBox(j.Move(0,-.077,-.114),0x2d9455,.37,.189,.104,.026);
            m.SoftBox(j.Move(0,.069,-.138),0xb9ed77,.327,.023,.021,.006);
            Leaf(m,j.Move(0,-.067,-.168).Turn(Math.PI),2.1);
            for (int s=-1;s<=1;s+=2)
            {
                m.SoftBox(j.Move(s*.23,-.063,-.029),0x3da353,.115,.187,.158,.022);
                m.SoftBox(j.Move(s*.236,.026,-.036),0xafe765,.104,.033,.162,.01);
                m.Sweep(0x2e9c52,Joint.Up,new[] {P(.17*s,.384,-.181),P(.171*s,.426,-.039),
                    P(.162*s,.402,.074),P(.149*s,.303,.145),P(.164*s,.134,.101),
                    P(.181*s,.066,-.01)},new[] {.041,.037,.036,.034,.036,.038},.46,.65);
                m.SoftBox(J.Move(.154*s,.26,.159).Turn(s*.45),0xb3ec77,.057,.058,.022,.006);
            }
        }

        private static void Leaf(CharacterMesh m,Joint j,double size)
        {
            m.Oval(j.Lean(-.62).Size(size,size,size),0x409a4b,.018,.036,.005,8);
            m.Rod(j.Point(-.016*size,-.024*size,.005),j.Point(.012*size,.016*size,.005),0xd8f399,.002*size);
        }

        internal static void Number(CharacterMesh m,Joint j,int number,int ink)
        {
            int bits=number==1 ? 6:number==2 ? 91:number==3 ? 79:102;
            for (int i=0;i<7;i++)
            {
                if ((bits&(1<<i))==0) continue;
                double x=i==1 || i==2?.014:i==4 || i==5?-.014:0;
                double y=i==0?.021:i==3?-.021:i==6?0:i==1 || i==5?.0105:-.0105;
                m.SoftBox(j.Move(x,y,0),ink,x==0?.033:.008,x==0?.008:.022,.004,.001);
            }
        }
    }
}
