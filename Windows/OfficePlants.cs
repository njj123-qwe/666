using System;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private static void Plant(OfficeMesh parent,double size,int seed)
        {
            var t = parent.Scale(size,size,size);
            t.Contact(.019,.003,.014,.235,.234,.71);
            t.Contact(.088,.003,.024,.319,.205,.28);
            t.Rod(new V3(0,0,0),new V3(0,.224,0),.118,0xf6d1a2,10,.175);
            t.Rod(new V3(0,.218,0),new V3(0,.255,0),.182,0xffe6bc,10,.186);
            t.Rod(new V3(0,.254,0),new V3(0,.259,0),.158,0x614133,10);
            t.Rod(new V3(0,.019,0),new V3(0,.042,0),.132,0xbc7751,10);
            for (int i=0; i<10; ++i)
            {
                double yaw = i*2.39+seed*3.1;
                double length = .27+.058*((seed+i*3)%4);
                double rise = .109+.056*(i%4);
                double height = .26+.027*i;
                var stalk = t.Place(0,0,0,yaw);
                var joint = new V3(0,height,.034);
                if (i>0) stalk.Rod(new V3(0,.244,0),joint,.011,0x5b7d24,5);
                var blade = stalk.Place(0,height,.034);
                Leaf(blade,length,rise,i>=6,i%2==0);
            }
        }

        // Two slightly different greens on the flanks, a raised golden spine and
        // a bent tip keep the leaf readable from the aisle and from above.
        private static void Leaf(OfficeMesh t,double length,double rise,bool tall,bool pale)
        {
            double run = length*(tall?.62:.87);
            int main = tall ? 0x7d9c26 : 0x48782d;
            int edge = pale ? 0xc3c54c : 0x91ac35;
            for (int j=0; j<5; ++j)
            {
                double a = j*.2, b = a+.2;
                double wa = .119*Math.Sin(Math.PI*a), wb = .119*Math.Sin(Math.PI*b);
                var pa = new V3(0,rise*Math.Sin(a*1.954)+(tall?.145*a:-.123*a*a),run*a);
                var pb = new V3(0,rise*Math.Sin(b*1.954)+(tall?.145*b:-.123*b*b),run*b);
                for (int s=-1; s<=1; s+=2)
                {
                    var da = new V3(wa*s,-wa*(s==1?.31:.38),0);
                    var db = new V3(wb*s,-wb*(s==1?.31:.38),0);
                    int lit = s==1 ? edge : OfficeMesh.Mix(edge,main,.58);
                    int baseShade = tall ? 0x4c7320 : 0x295a2c;
                    t.Quad(pa,pb,pb+db,pa+da,
                        OfficeMesh.Mix(baseShade,main,a),OfficeMesh.Mix(baseShade,main,b),
                        OfficeMesh.Mix(main,lit,b),OfficeMesh.Mix(main,lit,a));
                }
                if (j>0 && j<4)
                    t.Quad(pa+new V3(-.003,.002,0),pa+new V3(.003,.002,0),
                        pb+new V3(.003,.002,0),pb+new V3(-.003,.002,0),0xbfc351);
            }
        }
    }
}
