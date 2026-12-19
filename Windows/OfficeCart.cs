using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private Canvas3D.DrawList chassis, wheel, upperBar, supports, pad, brake, matTag, brakeTag, extinguisher;
        private Canvas3D.DrawList[] cartSkins;
        internal int CartSkinIndex;
        private long wheelRound;
        private int wheelTick = -1, wheelFloor;
        private PlanPoint wheelStart;
        private double rotation;

        private static bool Is(KitPart part, string group)
        {
            return part.Name.StartsWith(group,StringComparison.Ordinal);
        }

        private static bool Upper(KitPart part)
        {
            return Is(part,"grip_") || Is(part,"bar_") || Is(part,"band_") || Is(part,"cap_");
        }

        private void BuildCart()
        {
            chassis = Own(g.Compile(() => g.KitParts("PR_Cart",p => !Upper(p) && !Is(p,"tire_") &&
                !Is(p,"rail_") && !Is(p,"hub_") && !Is(p,"axle_"))));
            supports = Own(g.Compile(() => g.KitParts("PR_Cart",p => Is(p,"rail_"))));
            upperBar = Own(g.Compile(() =>
            {
                g.KitParts("PR_Cart",Upper);
                // Ergonomic grip with central alloy and two warm guide rings.
                g.Rod(new V3(-.119,1.038,-.645),new V3(.119,1.038,-.645),.0344,0xaabdc1);
                for (int s=-1; s<=1; s+=2)
                {
                    g.Rod(new V3(.12*s,1.038,-.645),new V3(.138*s,1.038,-.645),.035,0xff882f);
                    for (int i=0; i<5; ++i)
                    {
                        double x = s*(.164+i*.024);
                        g.Rod(new V3(x-.003,1.038,-.645),new V3(x+.003,1.038,-.645),.0338,0x296364);
                    }
                }
            }));
            wheel = Own(g.Compile(() =>
            {
                // Use the negative-X rear wheel as the source for all four instances.
                g.KitParts("PR_Cart",p=>p.Name=="tire_19" || p.Name=="hub_20" || p.Name=="axle_21",
                    v=>new V3(v.X+.357,v.Y-.076,v.Z+.49));
                for (int s=-1; s<=1; s+=2) g.Box(s*.040,.032,0,.003,.022,.009,0xffe6b1);
            }));
            pad = Own(g.Compile(() =>
            {
                g.Box(0,.305,0,.72,.01,1.16,0xc35322);
                for (int i=-5; i<=5; ++i)
                {
                    g.Box(0,.314,.10*i,.677,.016,.079,0xff842d);
                    for (int s=-1; s<=1; s+=2)
                        g.Box(.306*s,.3225,.10*i,.025,.002,.048,0xffc15b);
                }
            }));
            brake = Own(g.Compile(() =>
            {
                g.Box(-.216,.122,-.569,.078,.115,.115,0x2466cc);
                g.Box(-.216,.104,-.673,.164,.045,.112,0x1381fb);
                g.Box(-.216,.109,-.725,.147,.025,.012,0x99ecff);
                for (int i=0; i<3; ++i)
                    g.Box(-.216,.129,-.685-.011*i,.129,.009,.005,0xa2e8ff);
            }));
            matTag = Bake(t=>GearTag(t,false));
            brakeTag = Bake(t=>GearTag(t,true));
            extinguisher = Bake(t=>
            {
                t.Rod(new V3(.24,.36,-.57),new V3(.24,.78,-.57),.078,0xd92e28,12);
                t.Rod(new V3(.24,.64,-.57),new V3(.24,.71,-.57),.082,0xffcb48,12);
                t.Rod(new V3(.24,.78,-.57),new V3(.24,.86,-.57),.032,0xe8b243,10);
                t.Box(.24,.85,-.63,.04,.04,.13,0x273545);
                t.Rod(new V3(.24,.74,-.61),new V3(.24,.54,-.75),.024,0x1e2c3a,8);
                t.Rod(new V3(.24,.54,-.75),new V3(.24,.50,-.84),.044,0x5ef3ff,10,.056);
            });
            cartSkins = new Canvas3D.DrawList[CareerBook.CartSkins.Length];
            for (int k = 1; k < CareerBook.CartSkins.Length; ++k)
            {
                var sk = CareerBook.CartSkins[k];
                cartSkins[k] = Bake(t =>
                {
                    // Sleek painted aero side skirts + twin racing stripes + glowing front bumper spoiler!
                    for (int s = -1; s <= 1; s += 2)
                    {
                        t.Box(.415 * s, .24, 0, .048, .125, 1.24, sk.Primary);
                        t.Box(.442 * s, .26, 0, .016, .036, 1.18, sk.Accent);
                        t.Box(.395 * s, .155, 0, .032, .022, 1.12, sk.Glow);
                    }
                    // Front aero bumper + rear turbo diffuser bar
                    t.Box(0, .23, .635, .84, .11, .06, sk.Primary);
                    t.Box(0, .25, .668, .76, .036, .018, sk.Accent);
                    t.Box(0, .22, -.63, .82, .09, .05, sk.Primary);
                    t.Box(0, .145, .62, .74, .022, .03, sk.Glow);
                });
            }
        }

        private static bool HasJetCart(ShowdownFrame s)
        {
            if(s==null) return false;
            for(int i=0;i<s.Count;++i) if(s.Kit(i).HasMod(ComboMod.JetCart)) return true;
            return false;
        }

        private static bool JetCartActive(OfficeEffects fx)
        {
            var s=fx.Showdown;
            if(s==null) return false;
            for(int i=0;i<s.Count;++i) if(s.Kit(i).JetUntil>fx.Tick) return true;
            return false;
        }

        private static void GearTag(OfficeMesh t, bool foot)
        {
            t.Box(0,-.062,0,.027,.077,.022,0xd78f43);
            t.Box(0,-.139,0,.161,.14,.024,0xffefbf);
            for (int s=-1; s<=1; s+=2)
            {
                var tag = t.Place(0,-.139,.013*s,s==1 ? 0 : Math.PI);
                tag.Panel(0,0,0,.144,.123,foot?0x218eff:0xff9337,foot?0x214da5:0xce4618);
                if (foot)
                {
                    tag.Disk(0,0,.003,.045,.045,0xfff3d9,14);
                    tag.Disk(0,0,.005,.034,.034,0x1b70db,14);
                    for (int side=-1; side<=1; side+=2) tag.Panel(.012*side,0,.007,.012,.036,0xeaffff);
                }
                else for (int i=-1; i<=1; ++i)
                    tag.Panel(0,i*.026,.004,.082,.013,0xffedcd);
            }
        }

        private void DrawCart(CartBody cart, CartPose pose, OfficeEffects fx, bool reduced)
        {
            if (fx.RoundId!=wheelRound || fx.Tick<wheelTick || wheelTick<0 || cart.Floor!=wheelFloor) rotation=0;
            else if (fx.Tick!=wheelTick)
            {
                PlanPoint distance = cart.Position-wheelStart, forward = PlanPoint.Forward(cart.Yaw);
                rotation += (distance.X*forward.X+distance.Y*forward.Y)/.076;
            }
            wheelStart=cart.Position;
            wheelFloor=cart.Floor;
            wheelTick=fx.Tick;
            wheelRound=fx.RoundId;
            double y = FloorY(cart.Position);
            double dh = pose.Handle.Y-y-HandProjection.OriginalHeight;
            bool foot = fx.Gear=="K";
            g.Push();
            g.Move(V3.At(cart.Position,y));
            g.Face(cart.Yaw);
            g.Shadow(-.08,.007,-.04,.87,1.05,0x3c2036,.53);
            g.Shadow(0,.008,0,.63,.94,0x211c32,.75);
            for (int s=-1; s<=1; s+=2)
            for (int j=-1; j<=1; j+=2)
            {
                g.Shadow(.357*s,.009,.49*j,.145,.16,0x251824,.84);
                g.Push();
                g.Move(.357*s,.076,.49*j);
                g.RotateX(rotation);
                wheel.Draw();
                g.Pop();
            }
            chassis.Draw();
            if (CartSkinIndex > 0 && cartSkins != null && CartSkinIndex < cartSkins.Length && cartSkins[CartSkinIndex] != null)
            {
                cartSkins[CartSkinIndex].Draw();
                g.Shadow(0, .012, 0, .74, 1.06, CareerBook.CartSkins[CartSkinIndex].Glow, .36);
            }
            (foot ? brake : pad).Draw();
            // The stem is the only mesh crossing HandProjection's stretch region.
            g.Push();
            g.Move(0,.3,0);
            g.Scale(1,1+(HandProjection.RailY(1.04,dh+HandProjection.OriginalHeight)-1.04)/.74,1);
            g.Move(0,-.3,0);
            supports.Draw();
            g.Pop();
            g.Push();
            g.Move(0,dh,0);
            upperBar.Draw();
            g.Move(0,1.038,-.645);
            if (!reduced) g.RotateZ(.09*Math.Sin(fx.Tick*.14)*Math.Min(1,Math.Abs(cart.Speed)*.45));
            (foot ? brakeTag : matTag).Draw();
            g.Pop();
            if (fx.SlipSide!=0)
            {
                for (int i=-3; i<=3; ++i)
                {
                    g.Push();
                    g.Move(-.392*fx.SlipSide,.3,.135*i);
                    g.RotateY(.52*fx.SlipSide);
                    g.Box(0,0,0,.05,.024,.059,0xff512d);
                    g.Pop();
                }
            }
            if (HasJetCart(fx.Showdown))
            {
                extinguisher.Draw();
                if (JetCartActive(fx))
                {
                    // Billowing white-cyan fire-extinguisher foam cloud behind the cart.
                    g.Rod(new V3(.24,.50,-.84),new V3(.12,.42,-1.42),.085,0x7cf8ff,.76);
                    for (int p=0; p<7; ++p)
                    {
                        double phase=reduced?p/7.0:((fx.Tick*.11+p/7.0)%1.0);
                        double z=-.92-phase*1.75;
                        double x=.16*(1-phase)+Math.Sin(p*2.1+phase*5)*.26*phase;
                        double fy=.44-.22*phase+Math.Cos(p*1.7)*.09;
                        double r=.12+phase*.24;
                        int tint=p%3==0?0x7bf5ff:p%3==1?0xdfffff:0xffffff;
                        g.Oval(x,fy,z,r,r*.78,r*1.12,tint,true,(1-phase)*.72);
                    }
                    g.Shadow(0,.03,-1.65,.62,.92,0xaaf9ff,.42);
                }
            }
            g.Pop();
        }

        // Studio turntable pedestal + live painted 3D Property Cart for the [3] 3D Wardrobe Preview!
        internal void DrawWardrobeStageCart(double spinAngle, int skinIndex)
        {
            // Sleek executive rotating turntable dais: dark charcoal deck + slim brushed-gold rim!
            g.Rod(new V3(0,-.15,0),new V3(0,-.012,0),1.06,0xf5a623);
            g.Rod(new V3(0,-.12,0),new V3(0,0,0),1.01,0x142c3b);
            g.Shadow(0,.012,0,.96,.96,0x38bdf8,.22);
            g.Push();
            g.RotateY(spinAngle);
            g.Move(.38,.01,-.08);
            g.RotateY(.32);
            g.Scale(.76,.76,.76);
            g.Shadow(0,.01,0,.64,.96,0x08131d,.72);
            for (int s=-1; s<=1; s+=2)
            for (int j=-1; j<=1; j+=2)
            {
                g.Push();
                g.Move(.357*s,.076,.49*j);
                wheel.Draw();
                g.Pop();
            }
            chassis.Draw();
            if (skinIndex > 0 && cartSkins != null && skinIndex < cartSkins.Length && cartSkins[skinIndex] != null)
            {
                cartSkins[skinIndex].Draw();
                g.Shadow(0,.016,0,.76,1.08,CareerBook.CartSkins[skinIndex].Glow,.45);
            }
            pad.Draw();
            supports.Draw();
            upperBar.Draw();
            g.Pop();
        }
    }
}
