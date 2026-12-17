using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Mesh=Canvas3D.DrawList;
    public sealed partial class OfficeCast
    {
        private Mesh parcelMask,sleepBubble,lostSign,workScreen,goStripe;
        private void MakeQuirks()
        {
            var j=Joint.Identity;
            const int dark=0x203040;
            parcelMask=Bake(false,m=>{
                m.SoftBox(j,0xe89a48,.85,.86,.744,.027);
                m.SoftBox(j.Move(0,.394,0),0xffbd66,.893,.121,.789,.016);
                m.SoftBox(j.Move(0,.462,0),0xf7df90,.175,.017,.799,.005);
                for(int s=-1;s<=1;s+=2)
                {
                    m.SoftBox(j.Move(0,.32,.383*s),0xf9df93,.171,.194,.019,.006);
                    m.SoftBox(j.Move(.435*s,-.042,0),0x93542b,.019,.104,.269,.012);
                    m.SoftBox(j.Move(.444*s,-.05,0),dark,.018,.069,.242,.009);
                    m.Oval(j.Move(.159*s,.078,.376),0x86412e,.115,.126,.017,14);
                    m.Oval(j.Move(.159*s,.075,.392),dark,.098,.109,.016,14);
                    m.Oval(j.Move(.139*s,.062,.409),0xfffbde,.047,.061,.012);
                    m.Oval(j.Move(.128*s,.058,.419),dark,.026,.041,.009);
                }
                m.SoftBox(j.Move(-.218,-.244,.376).Lean(-.13),0xfff0c2,.274,.197,.025,.008);
                for(int k=0;k<8;++k)
                    m.SoftBox(j.Move(-.297+k*.022,-.249-k*.003,.393).Lean(-.13),dark,
                        k%3==0?.02:.01,.095,.006,.003);
                m.SoftBox(j.Move(.239,-.238,.377).Lean(.201),0xf35038,.208,.158,.024,.009);
                m.SoftBox(j.Move(.237,-.237,.396).Lean(.201),0xffefcf,.135,.029,.022,.005);
            });
            sleepBubble=Bake(false,m=>{
                m.Oval(j,0x68d9ee,.132,.153,.127,16);
                m.Oval(j.Move(.042,.063,.078),0xc0f9ff,.063,.064,.043,12);
                m.Oval(j.Move(.054,.079,.12),0xffffff,.025,.026,.012);
                m.Oval(j.Move(-.065,-.047,.096),0x46a6dd,.028,.034,.013);
            });
            lostSign=Bake(false,m=>{
                m.SoftBox(j,0x174bd0,.46,.294,.044,.035);
                m.SoftBox(j.Move(0,0,.033),0xfff1c1,.297,.049,.015,.006);
                for(int s=-1;s<=1;s+=2)
                    m.SoftBox(j.Move(.086,.048*s,.037).Lean(-.72*s),0xfff1c1,.162,.051,.021,.006);
            });
            workScreen=Bake(false,m=>{
                m.SoftBox(j,0x2a3551,.602,.037,.368,.012);
                for(int i=0;i<4;i++) m.SoftBox(j.Move(0,.022,.079-.05*i),0x78bfc3,.48,.016,.028,.005);
                var lid=j.Move(0,.186,.206).Nod(.206);
                m.SoftBox(lid,0x1e6589,.605,.379,.036,.014);
                m.SoftBox(lid.Move(0,0,-.021),0x67fbf8,.546,.309,.014,.006);
                m.SoftBox(lid.Move(0,0,.022),0xf8ebbe,.436,.244,.017,.008);
                for(int i=0;i<4;++i)
                    m.SoftBox(lid.Move(-.136+i*.082,-.041+i*.015,.039),0x149e82,.052,.054+i*.029,.021,.008);
                m.SoftBox(lid.Move(.155,.06,.043),0xff612f,.057,.058,.022,.007);
            });
            goStripe=Bake(false,m=>{
                m.SoftBox(j,0xfe582f,.095,.111,.711,.024);
                m.SoftBox(j.Move(0,.038,.019),0xffdd59,.109,.038,.54,.009);
            });
        }

        private void Disguise(Pose a)
        {
            var p=a.Rig.P;
            Shade(p.X,p.Y+.008,p.Z,.49,.37,0x502937,.57);
            a.Pelvis.Move(0,.344,.052).Lean(a.Swing*.047*a.Detail).Place(matrix,parcelMask);
        }

        private void Quirk(Pose a)
        {
            double t=a.Frame*.097;
            switch(a.Trick)
            {
                case Trait.Sleeper:
                    double size=1+.286*Math.Sin(t)*a.Detail;
                    a.Head.Move(-.082,-.073,.405).Size(size,size,size).Place(matrix,sleepBubble);
                    for(int i=0;i<3;i++)
                    {
                        double u=(a.Frame+i*15)%45/45.0;
                        double z=.25+.34*u;
                        a.Head.Move(.182+i*.076,.05+.57*u,-.15*u).Size(z,z,z).Place(matrix,sleepBubble);
                    }
                    break;
                case Trait.Slacker:
                    a.Torso.Move(0,.269+.014*Math.Sin(t*4)*a.Detail,.371).Nod(.19).Place(matrix,workScreen);
                    break;
                case Trait.Lost:
                    a.Head.Move(0,.54,0).Lean(.19*Math.Sin(t)*a.Detail).Place(matrix,lostSign);
                    break;
                case Trait.Racer:
                    for(int side=-1;side<=1;side+=2)
                        a.Rig.Move(side*.31,.59,-.48).Nod(.12*Math.Cos(t*2)*a.Detail).Place(matrix,goStripe);
                    break;
            }
        }
    }
}
