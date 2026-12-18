using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Ring=CharacterMesh.Ring;
    using Mesh=Canvas3D.DrawList;
    public sealed partial class OfficeCast
    {
        private readonly Mesh[] stock=new Mesh[11];
        private Mesh dish, pellet, runner;
        private Mesh handMicrowave, handCoffee, handGrapple;
        private readonly Mesh[] dossiers=new Mesh[6], medals=new Mesh[6];
        private Mesh pan;
        private void ModelSupplies()
        {
            for(int i=0;i<stock.Length;++i)
            {
                int id=i;
                stock[i]=Bake(false,m=>Prop(m,id));
            }
            pellet=Bake(true,m=>m.SoftBox(Joint.Identity,0xffcb53,.037,.021,.135,.009));
            runner=Bake(false,m=>{
                var j=Joint.Identity;
                m.Oval(j,0xb32e36,.477,.051,.365,18);
                m.Oval(j.Move(0,.026,0),0xffbd36,.436,.041,.332,18);
                m.Oval(j.Move(-.112,.105,0),0xfff0c4,.187,.134,.175,12);
                for(int s=-1;s<2;s+=2)
                    m.Oval(j.Move(-.116+s*.071,.142,.146),0x6a2a27,.015,.025,.02);
                m.SoftBox(j.Move(.21,.171,0),0xee6139,.144,.276,.134,.028);
                m.SoftBox(j.Move(.21,.295,0),0xfff5e1,.163,.048,.155,.019);
                m.Rod(new V3(.216,.318,0),new V3(.253,.428,0),0x36d1af,.014);
            });
            dish=Bake(true,RivalCostume.Pizza);
            pan=Bake(false,GoldPan);
            handMicrowave=Bake(false,m=>{
                var j=Joint.Identity;
                m.SoftBox(j,0xeef2f6,.24,.15,.16,.022);
                m.SoftBox(j.Move(-.03,0,.082),0xff9f2e,.14,.10,.016,.006);
                m.SoftBox(j.Move(.075,.025,.082),0x1e293b,.042,.085,.014,.004);
                m.Oval(j.Move(.075,-.03,.086),0xff2e3b,.016,.016,.012,8);
            });
            handCoffee=Bake(false,m=>{
                var j=Joint.Identity;
                m.Loft(j,0xf8fafc,14,.92,.78,new Ring(-.08,.044,.044),new Ring(.07,.062,.062));
                m.Loft(j,0xc48a52,14,.92,.78,new Ring(-.03,.053,.053),new Ring(.035,.060,.060));
                m.Rod(new V3(0,.07,0),new V3(0,.095,0),0x1e293b,.066,1,1,14);
                m.SoftBox(j.Move(0,.10,.03),0x334155,.03,.02,.03,.005);
            });
            handGrapple=Bake(false,m=>{
                var j=Joint.Identity;
                m.SoftBox(j,0x1e293b,.09,.07,.16,.016);
                m.SoftBox(j.Move(0,.042,0),0xf59e0b,.075,.02,.12,.006);
                m.Rod(new V3(0,0,.07),new V3(0,0,.17),0x38bdf8,.024,1,1,10);
                for(int s=-1;s<=1;s+=2)
                    m.Rod(new V3(0,0,.16),new V3(.065*s,.035,.22),0x7df9ff,.014,1,.7,8);
            });
            for(int i=0;i<6;++i)
            {
                int index=i;
                dossiers[i]=Bake(false,m=>SecretFile(m,index));
                if(i!=0) medals[i]=Bake(false,m=>CollectorPin(m,index));
            }
        }

        // Icon, pickup and first-person prop share one mesh and palette.
        private static void Prop(CharacterMesh m,int id)
        {
            var j=Joint.Identity;
            const int dark=0x192844, alloy=0xb3d4d7, gold=0xffbd2d, white=0xfff7ce;
            if(id==0)
            {
                m.Loft(j,white,8,.95,.18,new Ring(-.069,.037,.031),
                    new Ring(-.042,.078,.073,.018),new Ring(.012,.087,.089),
                    new Ring(.053,.064,.071,-.011,.013),new Ring(.074,.042,.026,-.003,-.012));
                m.SoftBox(j.Move(-.012,.059,.03).Lean(.64),0xfffcf0,.082,.046,.054,.009);
                m.SoftBox(j.Move(.038,.021,-.064).Lean(-.51),0xb3d2ee,.04,.021,.017,.007);
                return;
            }
            if(id==1)
            {
                var t=j.Move(0,0,.086);
                m.SoftBox(t.Move(0,-.059,0),dark,.147,.068,.428,.02);
                m.SoftBox(t.Move(0,-.019,.044),alloy,.112,.027,.311,.008);
                m.SoftBox(t.Move(0,.011,-.128),0x2773a4,.127,.106,.133,.018);
                m.SoftBox(t.Move(0,.064,0).Nod(-.146),0x1ba6d6,.159,.097,.434,.034);
                m.SoftBox(t.Move(0,.111,.008).Nod(-.146),0x7ae4ee,.112,.012,.327,.005);
                m.SoftBox(t.Move(0,.041,.184),gold,.155,.077,.055,.012);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Oval(t.Move(s*.072,.028,-.149),0xe2eddf,.018,.042,.042);
                    for(int i=0;i<4;i++) m.SoftBox(t.Move(s*.079,.073,i*.032-.033),dark,.012,.027,.014,.005);
                }
                m.SoftBox(t.Move(0,.081,-.215),0x034269,.099,.037,.015,.005);
                m.SoftBox(t.Move(0,.082,-.224),gold,.058,.018,.009,.004);
                return;
            }
            if(id==2)
            {
                m.SoftBox(j.Move(0,0,.039),dark,.133,.167,.279,.032);
                m.SoftBox(j.Move(0,.006,-.078),0xd83b39,.159,.181,.094,.035);
                m.SoftBox(j.Move(0,.015,-.129),gold,.109,.081,.017,.006);
                m.SoftBox(j.Move(0,.017,-.142),0x7b1427,.069,.043,.017,.005);
                m.SoftBox(j.Move(0,.096,.008),alloy,.079,.023,.123,.008);
                m.Rod(j.Point(0,0,.143),j.Point(0,0,.329),0x901e36,.064);
                m.Rod(j.Point(0,0,.198),j.Point(0,0,.216),gold,.081);
                m.SoftBox(j.Move(0,0,.347),0xd22d39,.257,.214,.071,.016);
                m.SoftBox(j.Move(0,0,.393),0xff7655,.279,.228,.039,.014);
                m.SoftBox(j.Move(0,0,.412),gold,.207,.19,.015,.007);
                return;
            }
            if(id==3)
            {
                m.SoftBox(j.Move(0,.01,.095),0x502477,.237,.172,.362,.033);
                m.SoftBox(j.Move(0,.033,.105),0x9552cf,.245,.144,.354,.034);
                m.SoftBox(j.Move(0,.019,.283),dark,.294,.158,.095,.025);
                m.SoftBox(j.Move(0,.057,-.083),dark,.18,.062,.032,.011);
                for(int i=-2;i<=2;++i)
                {
                    m.SoftBox(j.Move(.027*i,.057,-.101),i<1?0x49ffdd:0xfe7449,.016,.028,.007,.003);
                    m.SoftBox(j.Move(.048*i,.022,.337),alloy,.025,.058,.027,.007);
                }
                m.SoftBox(j.Move(0,.105,.119),InkPurple,.181,.018,.06,.008);
                m.SoftBox(j.Move(0,.146,.119).Nod(.2),white,.147,.086,.009,.004);
                m.SoftBox(j.Move(-.019,.158,.111).Nod(.2),0x69adc0,.091,.012,.007,.003);
                return;
            }
            if(id==4)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var q=j.Move(s*.085,0,0).Nod(s*.18).Turn(.16*s);
                    m.SoftBox(q.Move(0,-.07,0),white,.154,.059,.337,.021);
                    m.Loft(q,0x24bba2,12,.54,.49,new Ring(-.049,.078,.165),new Ring(.025,.076,.156),
                        new Ring(.071,.064,.094,-.054),new Ring(.093,.066,.094,-.056));
                    for(int i=0;i<3;i++) m.SoftBox(q.Move(0,.076-.009*i,.012+i*.024),gold,.085,.012,.012,.004);
                }
            }
            if(id==5)
            {
                m.SoftBox(j,0xd66f26,.257,.347,.045,.02);
                m.SoftBox(j.Move(0,0,.022),gold,.235,.316,.025,.011);
                m.SoftBox(j.Move(0,-.028,.04),white,.191,.213,.015,.006);
                m.Oval(j.Move(0,.012,.054),dark,.053,.06,.016);
                m.SoftBox(j.Move(0,-.086,.053),0x29748c,.135,.022,.008,.003);
                m.SoftBox(j.Move(0,.172,.008),alloy,.072,.064,.054,.012);
            }
            if(id==6)
            {
                m.SoftBox(j.Move(0,-.022,0),0xff6327,.222,.223,.126,.05);
                m.SoftBox(j.Move(0,-.143,0),0x178d96,.222,.075,.139,.032);
                for(int i=-1;i<3;i++)
                    m.Oval(j.Move(.058*(i-.5),.107,0),0xff8a30,.033,.097-.015*Math.Abs(i),.053,8);
                m.Oval(j.Move(.12,0,.029).Lean(-.71),0xff8b30,.041,.092,.063);
            }
            if(id==7)
            {
                for(int i=0;i<16;++i)
                {
                    var a=j.Lean(i*Math.PI/8);
                    m.SoftBox(a.Move(0,.102,0),i%4==0?dark:gold,.053,.052,.109,.006);
                    m.SoftBox(a.Move(0,.071,0),white,.033,.012,.094,.004);
                }
                m.SoftBox(j.Move(.162,-.022,0).Lean(.49),gold,.084,.23,.087,.008);
            }
            if(id==8)
            {
                m.Loft(j,0x088b99,12,.56,.42,new Ring(-.173,.026,.025),new Ring(-.061,.132,.055),
                    new Ring(.138,.157,.046),new Ring(.166,.047,.03));
                m.SoftBox(j.Move(0,.021,.051).Lean(.785),0x75fff1,.144,.144,.029,.012);
                m.Oval(j.Move(0,.022,.071),gold,.05,.05,.016);
            }
            if(id==9)
            {
                m.SoftBox(j,dark,.172,.298,.087,.027);
                m.SoftBox(j.Move(0,.061,.042),0x7ceeff,.132,.102,.018,.007);
                m.Oval(j.Move(0,-.065,.047),0xff5843,.05,.049,.026);
                m.Rod(j.Point(.044,.109,0),j.Point(.055,.218,0),alloy,.012);
                m.Oval(j.Move(.055,.212,0),gold,.026,.026,.026,8);
            }
            if(id==10)
            {
                m.Loft(j,white,14,1,.6,new Ring(-.14,.079,.079),new Ring(.127,.109,.109));
                m.Rod(j.Point(0,-.074,0),j.Point(0,.058,0),0xe07436,.105,1,1,14);
                m.Rod(j.Point(0,.121,0),j.Point(0,.169,0),dark,.115,1,1,14);
                m.Oval(j.Move(0,0,.104),gold,.051,.047,.015);
            }
        }
        private const int InkPurple=0x3f254b;
    }
}
