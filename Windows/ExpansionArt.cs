using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class DepartmentArt
    {
        // B1 Underground Parking: industrial concrete plinth, yellow-black
        // height-clearance gantry arch, and stylized 3D electric drift buggy.
        private void ParkingBuggy(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.71,0x2a3644,0x647380,.068);
            for(int s=-1;s<=1;s+=2)
            {
                var face=stand.Place(0,.42,s*(b.Depth*.5-.024),s<0?Pi:0);
                Caution(face.Place(0,0,.005),b.Width-.32,.29);
                // Painted parking bay corner stripes on top tarmac deck.
                stand.Tile(0,.714,s*(b.Depth*.5-.16),b.Width-.24,.07,0xffcb3b);
                stand.Tile(s*(b.Width*.5-.16),.714,0,.07,b.Depth-.24,0xffcb3b);
                // Rubber wheel stoppers at the rear of the bay.
                stand.SoftBox(s*.98,.76,-1.05,.52,.10,.17,0x1f2b38,.025);
                stand.Tile(s*.98,.814,-1.05,.44,.07,0xffc732);
            }
            // Overhead height-clearance gantry arch framing the buggy.
            for(int s=-1;s<=1;s+=2)
            {
                var pillar=t.Place(s*.88,.71,-.12);
                pillar.SoftBox(0,.96,0,.17,1.92,.21,0x334454,.032);
                Caution(pillar.Place(0,.58,.11),.15,.72);
                Caution(pillar.Place(0,.58,-.11,Pi),.15,.72);
                pillar.Box(0,1.42,.112,.11,.42,.024,0x45d8ff);
                pillar.Box(0,1.42,-.112,.11,.42,.024,0x45d8ff);
            }
            var bar=t.Place(0,2.56,-.12);
            bar.SoftBox(0,0,0,1.94,.24,.25,0x202d3c,.042);
            for(int s=-1;s<=1;s+=2)
            {
                var sign=bar.Place(0,0,s*.13,s<0?Pi:0);
                Caution(sign,1.82,.16);
                sign.Panel(0,0,.008,.86,.13,0x162230);
                sign.Panel(0,0,.011,.76,.055,0xffdf6a);
            }
            // Stylized 3D electric drift buggy parked inside the gantry.
            var car=t.Place(0,.71,.10);
            car.Contact(0,.006,0,.92,1.18,.78);
            // Four chunky tires with neon amber hubs.
            for(int s=-1;s<=1;s+=2)
            for(int j=-1;j<=1;j+=2)
            {
                var wheel=car.Place(s*.49,.19,j*.48);
                wheel.Rod(new V3(-.09,0,0),new V3(.09,0,0),.19,0x1b212d,14);
                wheel.Rod(new V3(-.095,0,0),new V3(.095,0,0),.105,0xffc238,10);
                wheel.Rod(new V3(-.10,0,0),new V3(.10,0,0),.042,0x273545,8);
            }
            // Lower chassis, hood, cockpit & neon cyan racing stripes.
            car.SoftBox(0,.26,0,.84,.24,1.34,0x233242,.06);
            car.SoftBox(0,.44,.04,.78,.28,1.24,0xe88b20,.085);
            car.Tile(0,.586,.10,.19,1.12,0x58f0ff);
            car.Tile(0,.588,.10,.06,1.12,0xfff3c2);
            // Sloped windshield & cockpit roll cage.
            car.SoftBox(0,.72,-.10,.64,.30,.64,0x192a3c,.07);
            car.Panel(0,.72,.225,.54,.21,0x7cf5ff,0x1d687d);
            for(int s=-1;s<=1;s+=2)
            {
                car.Rod(new V3(s*.31,.56,.18),new V3(s*.27,1.02,-.02),.028,0xffcc42,8);
                car.Rod(new V3(s*.27,1.02,-.02),new V3(s*.27,1.02,-.42),.028,0xffcc42,8);
                car.Rod(new V3(s*.27,1.02,-.42),new V3(s*.31,.56,-.56),.028,0xffcc42,8);
                // Headlights & taillights.
                car.Disk(s*.26,.43,.635,.085,.065,0x99fbff,12);
                car.Disk(s*.26,.43,.638,.05,.04,0xffffff,10);
                car.Panel(s*.26,.44,-.632,.14,.065,0xff4438);
            }
            car.Rod(new V3(-.27,1.02,-.02),new V3(.27,1.02,-.02),.028,0xffcc42,8);
            car.Rod(new V3(-.27,1.02,-.42),new V3(.27,1.02,-.42),.028,0xffcc42,8);
            // Rear drift wing spoiler.
            for(int s=-1;s<=1;s+=2)
                car.Box(s*.27,.68,-.54,.045,.28,.08,0x1d2938);
            car.SoftBox(0,.84,-.58,.86,.065,.19,0xffb728,.025);
            // Charging cable coil plugged into the left pillar.
            car.Rod(new V3(-.40,.46,-.12),new V3(-.82,.96,-.12),.024,0x4defff,8);
        }

        private static void ParkingBeacon(OfficeMesh t,int tick)
        {
            double angle=tick*.095;
            double pulse=.5+.5*Math.Sin(tick*.14);
            // Rotating warning beacon atop the height-clearance arch.
            var lamp=t.Place(0,2.76,-.12,angle);
            lamp.Rod(new V3(0,-.08,0),new V3(0,.02,0),.12,0x273545,12);
            int glow=OfficeMesh.Mix(0xff9224,0xfff3a8,pulse);
            Orb(lamp.Place(0,.10,0),.11,.13,.11,glow,10);
            for(int s=-1;s<=1;s+=2)
            {
                lamp.Quad(new V3(0,.10,0),new V3(s*.36,.16,.11),new V3(s*.36,.04,.11),new V3(0,.10,0),0xffe27a);
                lamp.Quad(new V3(0,.10,0),new V3(s*.36,.16,-.11),new V3(s*.36,.04,-.11),new V3(0,.10,0),0xffe27a);
            }
            // Animated charge-meter bars along the gantry fascia.
            int lit=1+((tick/10)%4);
            for(int s=-1;s<=1;s+=2)
            {
                var panel=t.Place(0,2.30,-.12+s*.135,s<0?Pi:0);
                for(int i=0;i<4;i++)
                {
                    int col=i<lit?0x58f7ff:0x2a4557;
                    panel.Panel((i-1.5)*.22,0,0,.15,.08,col);
                }
            }
        }

        private static void ParkingGantry(OfficeMesh t,double width)
        {
            // Suspended yellow-black height-clearance bar over the arrival aisle.
            double span=Math.Min(3.4,width+.4);
            for(int s=-1;s<=1;s+=2)
            {
                t.Rod(new V3(s*(span*.42),2.15,0),new V3(s*(span*.42),2.86,0),.022,0x495b6c,6);
                t.Box(s*(span*.46),2.08,0,.15,.22,.16,0x1e2c3a);
                t.Disk(s*(span*.46),2.08,.085,.055,.055,0xffc738,10);
            }
            t.SoftBox(0,1.98,0,span,.16,.12,0x212f3e,.03);
            for(int s=-1;s<=1;s+=2)
                Caution(t.Place(0,1.98,s*.064,s<0?Pi:0),span-.14,.11);
        }

        internal void ParkingBarrier(OfficeMesh t,double w,double d)
        {
            // Concrete parking bay island + striped columns + overhead clearance beam.
            t.SoftBox(0,.08,0,w-.08,.16,d-.08,0x253240,.04);
            t.SoftBox(0,.39,0,w-.04,.54,d-.06,0x495765,.04);
            t.SoftBox(0,.68,0,w,.08,d,0x7c8b96,.03);
            for(int s=-1;s<=1;s+=2)
            {
                var side=t.Place(0,0,s*(d*.5-.02),s<0?Pi:0);
                Caution(side.Place(0,.39,.01),w-.22,.18);
                // Traffic cones parked on top of the divider curb.
                for(int i=-2;i<=2;i+=2)
                {
                    var cone=t.Place(i*w*.18,.72,s*d*.26);
                    cone.Box(0,.025,0,.30,.05,.30,0x24303e);
                    cone.Rod(new V3(0,.05,0),new V3(0,.48,0),.12,0xf66622,10,.028);
                    cone.Rod(new V3(0,.22,0),new V3(0,.32,0),.088,0xfff3d4,10,.065);
                }
            }
            // Striped concrete columns supporting an overhead clearance gantry.
            for(int i=-1;i<=1;i++)
            {
                var col=t.Place(i*(w*.42),0,0);
                col.SoftBox(0,1.56,0,.34,1.88,.36,0x556472,.04);
                for(int s=-1;s<=1;s+=2)
                    Caution(col.Place(0,1.12,s*.185,s<0?Pi:0),.29,.42);
                col.Box(0,2.46,0,.39,.14,.42,0x273545);
            }
            t.SoftBox(0,2.52,0,w-.08,.24,.30,0x1e2b38,.03);
            for(int s=-1;s<=1;s+=2)
            {
                var face=t.Place(0,2.52,s*.155,s<0?Pi:0);
                Caution(face,w-.26,.16);
                face.Panel(0,0,.008,1.15,.11,0x142230);
                face.Panel(0,0,.011,.96,.042,0x66f3ff);
            }
        }

        // 28F Atrium: sunlit glass-and-teal plinth, sweeping twin architectural
        // skylight ribs, and suspended glowing cyan-gold compass crystal.
        private void AtriumSculpture(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.70,0x195b6b,0xdef5f4,.15);
            for(int s=-1;s<=1;s+=2)
            {
                var apron=stand.Place(0,.42,s*(b.Depth*.5-.022),s<0?Pi:0);
                apron.Panel(0,0,0,b.Width-.42,.36,0x29a7b8,0x144554);
                for(int i=-5;i<=5;i++)
                    apron.Panel(i*.34,0,.006,.04,.34,0xb8f9ff);
                // Glass-and-teal atrium balustrade along plinth deck.
                var rail=stand.Place(0,.96,s*(b.Depth*.5-.12),s<0?Pi:0);
                rail.Box(0,.22,0,b.Width-.48,.04,.05,0xeab864);
                rail.Panel(0,0,0,b.Width-.54,.38,0x7cecf7,0x2995a8);
            }
            // Miniature sunlit olive planter on the west wing of the plinth.
            var west=stand.Place(-1.42,.70,0);
            west.SoftBox(0,.18,0,.78,.36,1.18,0x226877,.07);
            west.Tile(0,.37,0,.64,1.02,0x523934);
            for(int k=-1;k<=1;k+=2)
            {
                var plant=west.Place(0,.37,k*.26,k*.7);
                for(int i=0;i<7;i++)
                    Blade(plant.Place(0,0,0,i*2.39),.11,.24,.34+.06*(i%3),i+1);
            }
            // Pedestal ring & twin sweeping atrium skylight arches.
            t.Contact(0,.705,0,.85,.85,.56);
            t.Rod(new V3(0,.70,0),new V3(0,.90,0),.66,0x1a4e5e,24,.58);
            t.Rod(new V3(0,.90,0),new V3(0,.96,0),.61,0xf4c868,24);
            for(int i=0;i<2;i++)
            {
                var rib=t.Place(0,1.76,0,i*Pi*.5);
                Hoop(rib,.88,.76,.11,0x166d7e,0x89f6ff,0,Pi,24);
                Hoop(rib,.91,.86,.045,0xd9a148,0xffe896,0,Pi,24);
                for(int s=-1;s<=1;s+=2)
                {
                    rib.SoftBox(s*.82,-.46,0,.14,.84,.14,0x195666,.03);
                    rib.Panel(s*.82,-.46,.075,.05,.72,0x88f7ff);
                }
            }
            // Translucent skylight crown ring at the apex.
            var top=t.Place(0,2.62,0);
            top.Rod(new V3(0,-.04,0),new V3(0,.04,0),.32,0xf6cb6b,18);
            top.Rod(new V3(0,.04,0),new V3(0,.10,0),.24,0xaefbff,16);
        }

        private static void AtriumPrism(OfficeMesh t,int tick)
        {
            double spin=tick*.048;
            double bob=.07*Math.Sin(tick*.072);
            var core=t.Place(0,1.76+bob,0,spin);
            // Faceted sunlit diamond crystal spinning inside the atrium ribs.
            const int sides=8;
            double r=.36,h=.46;
            for(int i=0;i<sides;i++)
            {
                double a=i*2*Pi/sides,b=(i+1)*2*Pi/sides;
                var p=new V3(Math.Cos(a)*r,0,Math.Sin(a)*r);
                var q=new V3(Math.Cos(b)*r,0,Math.Sin(b)*r);
                int hi=i%2==0?0xb8ffff:0x62e5f5;
                int lo=i%2==0?0x219bb0:0x176d82;
                core.Tri(p,q,new V3(0,h,0),hi);
                core.Tri(q,p,new V3(0,-h,0),lo);
            }
            // Orbiting golden compass hoop around the crystal.
            var ring=t.Place(0,1.76,0,-spin*.75).Tilt(.38);
            Hoop(ring,.58,.51,.05,0xd69638,0xffe88c,0,2*Pi,24);
            for(int i=0;i<4;i++)
            {
                double a=i*Pi*.5;
                Orb(ring.Place(Math.Cos(a)*.55,Math.Sin(a)*.55,0),.055,.055,.055,0xfff7c2,8);
            }
        }

        private static void AtriumSkybridge(OfficeMesh t,double width)
        {
            // Glass-and-teal skybridge canopy trim & hanging skylight globes.
            double span=Math.Min(3.5,width+.3);
            t.SoftBox(0,2.02,0,span,.12,.22,0x175a6b,.04);
            t.Panel(0,2.02,.115,span-.16,.045,0x9ef9ff);
            for(int s=-1;s<=1;s+=2)
            {
                var globe=t.Place(s*(span*.38),2.22,0);
                globe.Rod(new V3(0,.12,0),new V3(0,.68,0),.018,0xe6b966,6);
                Orb(globe,.14,.16,.14,0xc8ffff,10);
            }
        }

        internal void AtriumBridge(OfficeMesh t,double w,double d)
        {
            // Sunlit skybridge stage/divider with teal glass railings and arched truss.
            t.SoftBox(0,.12,0,w,.24,d,0x194d5c,.06);
            t.SoftBox(0,.28,0,w-.08,.10,d-.10,0xe6f8f7,.05);
            for(int s=-1;s<=1;s+=2)
            {
                var side=t.Place(0,0,s*(d*.5-.08),s<0?Pi:0);
                side.Box(0,.78,0,w-.16,.06,.07,0xebb963);
                side.Panel(0,.54,0,w-.22,.44,0x7cecf7,0x248b9e);
                for(int i=-3;i<=3;i++)
                    side.Box(i*(w-.36)/6,.54,0,.05,.52,.06,0x144554);
            }
            // Overhead sunlit skylight rib truss spanning the width.
            int bays=Math.Max(2,(int)Math.Round(w/1.8));
            for(int i=0;i<=bays;i++)
            {
                double x=(i-bays*.5)*(w-.24)/bays;
                t.SoftBox(x,1.42,0,.11,2.24,.14,0x195c6d,.025);
                t.Panel(x,1.42,.075,.04,1.98,0x99f8ff);
            }
            t.SoftBox(0,2.54,0,w-.06,.18,.34,0x1b6475,.04);
            t.Panel(0,2.54,.175,w-.24,.07,0xffde82);
            t.Panel(0,2.54,-.175,w-.24,.07,0xffde82);
        }

        // 50F Rooftop Helipad: elevated tarmac deck with crisp H marking, ATC
        // control cabin with windsock mast, and bold 3D rescue helicopter.
        private void HelipadChopper(OfficeMesh stand,OfficeMesh t,FloorBlock b)
        {
            Plinth(stand,b,.70,0x2f3346,0x4a5064,.11);
            for(int s=-1;s<=1;s+=2)
            {
                var edge=stand.Place(0,.42,s*(b.Depth*.5-.022),s<0?Pi:0);
                edge.Panel(0,0,0,b.Width-.36,.36,0x373c52,0x222536);
                for(int i=-6;i<=6;i++)
                    edge.Panel(i*.27,0,.006,.12,.22,i%2==0?0xff8432:0xffeaab);
                for(int k=-1;k<=1;k+=2)
                {
                    var light=stand.Place(k*(b.Width*.5-.18),.70,s*(b.Depth*.5-.18));
                    light.Rod(new V3(0,0,0),new V3(0,.14,0),.08,0x24293b,10);
                    Orb(light.Place(0,.18,0),.07,.065,.07,0xffc942,8);
                }
            }
            // Elevated circular steel helipad deck (radius 0.96m, strictly inside b.Depth/2=1.10m).
            t.Rod(new V3(0,.70,0),new V3(0,1.22,0),.92,0x343a4f,24);
            t.Rod(new V3(0,1.22,0),new V3(0,1.29,0),.96,0x4c536a,24);
            t.Rod(new V3(0,1.27,0),new V3(0,1.30,0),.97,0xffcc38,24);
            t.Rod(new V3(0,1.292,0),new V3(0,1.302,0),.84,0x3c4358,24);
            for(int s=-1;s<=1;s+=2)
                t.Tile(s*.30,1.306,0,.14,.84,0xfff2c6);
            t.Tile(0,1.306,0,.60,.14,0xfff2c6);
            // Rooftop mini ATC radar cabin + orange-white windsock mast on the west wing.
            var mast=stand.Place(-1.38,.70,0);
            mast.SoftBox(0,.56,0,.74,1.12,.92,0x2e364c,.05);
            mast.SoftBox(0,1.38,0,.84,.58,1.02,0x3d4863,.05);
            for(int s=-1;s<=1;s+=2)
                mast.Panel(0,1.40,s*.515,.66,.34,0x7cecf7,0x225a75);
            mast.SoftBox(0,1.71,0,.90,.10,1.08,0xff9636,.03);
            mast.Rod(new V3(0,1.75,0),new V3(0,2.30,0),.055,0xd8e4ea,10);
            for(int i=0;i<3;i++)
                mast.Rod(new V3(0,1.80+i*.16,0),new V3(0,1.88+i*.16,0),.062,i%2==0?0xf25c24:0xfff2d2,10);
            // Bold stylized 3D Rescue Helicopter parked atop the elevated H pad.
            var heli=t.Place(0,1.30,0);
            heli.Contact(0,.008,0,.82,.96,.72);
            for(int s=-1;s<=1;s+=2)
            {
                heli.Rod(new V3(s*.44,.07,-.58),new V3(s*.44,.07,.58),.038,0x232938,8);
                heli.Rod(new V3(s*.44,.07,.58),new V3(s*.44,.18,.68),.034,0xffc43d,8);
                heli.Rod(new V3(s*.42,.08,.24),new V3(s*.28,.40,.18),.032,0x495368,8);
                heli.Rod(new V3(s*.42,.08,-.24),new V3(s*.28,.40,-.18),.032,0x495368,8);
            }
            // Main fuselage body (rescue orange & ivory stripe, tall cabin above eye level).
            heli.SoftBox(0,.68,.12,.82,.72,.96,0xeb6328,.16);
            heli.SoftBox(0,.58,.12,.85,.14,.94,0xfff1cc,.05);
            heli.SoftBox(0,.52,.52,.68,.44,.38,0xf47a32,.13);
            Orb(heli.Place(0,.76,.52),.34,.27,.30,0x7bf0ff,12);
            heli.Panel(0,.76,.67,.40,.18,0xd6ffff,0x33a6c2);
            for(int s=-1;s<=1;s+=2)
            {
                var side=heli.Place(s*.415,.72,.10,s*Pi*.5);
                side.Panel(0,.08,0,.44,.24,0x66def2,0x1d5f78);
                side.Panel(0,-.14,0,.17,.055,0xffdf68);
                side.Panel(0,-.14,.002,.055,.17,0xffdf68);
            }
            // Tail boom & vertical stabilizer fin (stays strictly inside b.Depth/2).
            heli.Rod(new V3(0,.76,-.24),new V3(0,.88,-.86),.15,0xd95122,12,.065);
            heli.SoftBox(0,1.02,-.86,.10,.46,.22,0xffb733,.025);
            heli.SoftBox(0,.88,-.72,.46,.06,.14,0xeb6328,.025);
            // Top turbine cowling & main rotor mast.
            heli.SoftBox(0,1.10,.06,.48,.24,.62,0x2f374c,.07);
            heli.Rod(new V3(0,1.20,.12),new V3(0,1.56,.12),.062,0x222938,12);
            heli.Rod(new V3(0,1.50,.12),new V3(0,1.60,.12),.14,0xffc93e,14);
        }

        private static void ChopperRotor(OfficeMesh stand,OfficeMesh t,int tick)
        {
            double spin=tick*.34;
            // Spinning 4-blade main rotor hub & yellow-tipped blades at y = 2.88.
            var hub=t.Place(0,2.88,.12,spin);
            Orb(hub,.12,.065,.12,0xffcf46,10);
            for(int i=0;i<4;i++)
            {
                var blade=hub.Place(0,0,0,i*Pi*.5);
                blade.Box(0,0,.46,.095,.026,.84,0x252c3e);
                blade.Box(0,.002,.83,.098,.028,.16,0xffd13b);
                blade.Tile(0,.016,.46,.055,.72,0x49546e);
            }
            // Spinning tail rotor on the starboard tail fin.
            var tail=t.Place(.09,2.30,-.86).Tilt(tick*.55);
            for(int i=0;i<2;i++)
            {
                var fin=tail.Tilt(i*Pi*.5);
                fin.Box(0,0,0,.04,.38,.022,0xffcb3d);
            }
            // Swaying orange-white windsock cone attached to the ATC mast.
            double sway=.22*Math.Sin(tick*.12);
            var sock=stand.Place(-1.38,2.94,0,sway);
            sock.Rod(new V3(0,0,0),new V3(.24,-.03,.12),.08,0xf66024,10,.058);
            sock.Rod(new V3(.24,-.03,.12),new V3(.46,-.06,.24),.058,0xfff3d4,10,.038);
            sock.Rod(new V3(.46,-.06,.24),new V3(.62,-.09,.32),.038,0xf66024,10,.024);
            // Blinking aviation strobe light atop the rotor mast.
            int strobe=(tick/12)%2==0?0xff4d3b:0xffe67a;
            Orb(t.Place(0,2.98,.12),.055,.055,.055,strobe,8);
        }

        private static void HelipadDeckLights(OfficeMesh t,double width)
        {
            double span=Math.Min(3.5,width+.3);
            t.SoftBox(0,2.00,0,span,.12,.16,0x2d3247,.03);
            for(int i=-3;i<=3;i++)
            {
                double x=i*(span*.135);
                t.Box(x,2.00,.085,.22,.06,.02,i%2==0?0xff8432:0xfff1c9);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var beacon=t.Place(s*(span*.46),2.16,0);
                beacon.Rod(new V3(0,-.10,0),new V3(0,.14,0),.05,0x262b3d,8);
                Orb(beacon.Place(0,.16,0),.09,.09,.09,0xffcc42,10);
            }
        }

        internal void HelipadFence(OfficeMesh t,double w,double d)
        {
            // Rooftop safety deck parapet + orange-white windsock masts + strobe truss.
            t.SoftBox(0,.12,0,w-.06,.24,d-.06,0x2c3044,.04);
            t.SoftBox(0,.44,0,w-.04,.46,d-.06,0x495066,.04);
            for(int s=-1;s<=1;s+=2)
            {
                var face=t.Place(0,.44,s*(d*.5-.02),s<0?Pi:0);
                for(int i=-4;i<=4;i++)
                    face.Panel(i*(w-.36)/9,0,.01,.28,.24,i%2==0?0xf26426:0xfff0c8);
            }
            // Twin windsock masts & upper rooftop warning light truss.
            int posts=Math.Max(2,(int)Math.Round(w/2.2));
            for(int i=0;i<=posts;i++)
            {
                double x=(i-posts*.5)*(w-.34)/posts;
                t.Rod(new V3(x,.66,0),new V3(x,2.52,0),.05,0x353c52,8);
                t.Rod(new V3(x,1.98,0),new V3(x,2.24,0),.058,0xf26426,8);
                Orb(t.Place(x,2.58,0),.085,.085,.085,0xffcf46,8);
            }
            t.SoftBox(0,2.44,0,w-.12,.14,.18,0x2d3247,.03);
            for(int s=-1;s<=1;s+=2)
            {
                var strip=t.Place(0,2.44,s*.095,s<0?Pi:0);
                strip.Panel(0,0,0,w-.26,.065,0xffb83c);
            }
        }
    }

    public sealed partial class OfficeScene
    {
        // Charming 3D vending machine standing cleanly against the north wall
        // beside Blue Lift (x=20.35, z=0.42, facing south) on every tower floor.
        private static void VendingMachine(OfficeMesh m)
        {
            var v=m.Place(20.35,0,.42);
            v.Contact(0,.005,.04,.74,.46,.62);
            // Dark teal cabinet body & recessed toe kick.
            v.SoftBox(0,.08,0,1.12,.16,.54,0x0c212c,.035);
            v.SoftBox(0,1.12,0,1.18,1.98,.62,0x114957,.055);
            v.SoftBox(0,2.14,0,1.22,.14,.66,0x0d3441,.045);
            // Glowing gold top header banner & side accent stripes.
            v.Box(0,1.96,.315,1.06,.24,.04,0xffc749);
            v.Panel(0,1.96,.338,.98,.18,0x183c48,0x0f2732);
            for(int s=-1;s<=1;s+=2)
                v.Panel(s*.56,1.12,.312,.04,1.82,0x49e2d0);
            // Illuminated warm product display window (left side).
            v.Box(-.15,1.24,.308,.74,1.04,.04,0x0a2531);
            v.Panel(-.15,1.24,.312,.68,.98,0xfff3d0,0xffd78c);
            // Three stocked shelves with colorful mini items (staplers, cans, gear).
            int[] itemColors={0x2899e8,0xe6493a,0xffc438,0x3edbb8,0xa55bf0,0xff7a2e,0x58e2ff,0xf2c94c,0x33b56c};
            for(int row=0;row<3;row++)
            {
                double sy=.88+row*.32;
                v.Box(-.15,sy-.06,.318,.66,.028,.06,0x274c5b);
                for(int col=0;col<3;col++)
                {
                    double ix=-.36+col*.21;
                    int ic=itemColors[row*3+col];
                    v.SoftBox(ix,sy+.035,.326,.12,.14,.06,ic,.018);
                    v.Panel(ix,sy+.055,.358,.08,.035,0xfff9e2);
                }
            }
            // Keypad, glowing coin slot & price indicator on right panel.
            v.Box(.39,1.38,.316,.24,.44,.04,0x0d2633);
            v.Panel(.39,1.51,.338,.18,.09,0x66f5ff);
            for(int r=0;r<3;r++)
            for(int c=0;c<3;c++)
                v.Panel(.33+c*.06,1.37-r*.06,.338,.035,.035,0xffe49c);
            v.Box(.39,1.02,.32,.14,.12,.04,0xffbe38);
            v.Panel(.39,1.02,.342,.04,.07,0x102530);
            // Bottom dispense flap.
            v.Box(-.15,.44,.315,.72,.28,.045,0x0c222e);
            v.Panel(-.15,.46,.34,.64,.18,0x1d4352,0x0c202a);
            v.Panel(-.15,.55,.342,.64,.025,0xffca4f);
        }

        // Golden executive safe standing proudly at the back of the 50F secret room.
        private static void ExecutiveVault(OfficeMesh m,PlanPoint locker)
        {
            var safe=m.Place(locker.X,0,34.86,Math.PI);
            safe.Contact(0,.005,0,1.05,.62,.65);
            safe.SoftBox(0,.09,0,1.48,.18,.82,0x1e2136,.04);
            safe.SoftBox(0,1.05,0,1.44,1.76,.78,0xc48418,.065);
            safe.SoftBox(0,1.05,.38,1.22,1.52,.08,0xf6be32,.045);
            safe.Panel(0,1.05,.425,1.06,1.34,0xffda5e,0xd6931e);
            // Vault locking wheel & golden spokes.
            var wheel=safe.Place(0,1.05,.44);
            wheel.Rod(new V3(0,0,-.04),new V3(0,0,.09),.08,0x272a40,12);
            for(int i=0;i<4;i++)
            {
                var spoke=wheel.Tilt(i*Math.PI*.25);
                spoke.Box(0,0,.07,.46,.045,.04,0x2d3048);
                spoke.Box(0,0,.09,.42,.025,.02,0xfff1a8);
            }
            wheel.Disk(0,0,.10,.11,.11,0xffe47a,14);
            // Top gold trim crown & glowing status LED.
            safe.SoftBox(0,1.98,0,1.52,.14,.84,0xffcf44,.04);
            safe.Panel(0,1.72,.428,.34,.09,0x192036);
            safe.Panel(0,1.72,.432,.24,.04,0x58ffcf);
        }

        private void DrawVendingFloor(FloorMap map,int tick,bool reduced)
        {
            var v=map.Annex.Vending;
            double dist=Range(v);
            Plaque(Loc.T("VENDING SHOP","自动售货机"),20.35,1.96,.77,.14,0xffe48a,0,.92);
            if(dist>24) return;
            double spin=reduced?0:tick*.022;
            RingAt(v,1.05,1.04,.02,0x0f3240,.52,28);
            RingAt(v,1.06,.07,.024,0xffcc48,.92,28);
            RingAt(v,1.22,.038,.024,0x52f2dc,.78,28,4,spin);
            if(dist>2.4 && dist<9.5)
                WorldTag(v,Loc.T("SHOP  [3/4/5]","售货机 3/4/5"),2.38,0xffd252,1.65,.34);
        }

        private void DrawDriftCharger(FloorMap map,DepartmentState d,int tick,bool reduced)
        {
            var p=map.Annex.Feature(tick);
            bool ready=d.Ready(tick);
            int accent=ready?0x52f2ff:0x6a8491;
            int warm=ready?0xffc738:0x60707c;
            double dist=Range(p);
            if(dist>28) return;
            // Neon charging pylon beside the pad (offset slightly north so player walks over pad freely).
            var pylon=p+new PlanPoint(0,-1.32);
            g.Push();
            g.Move(V3.At(pylon,0));
            g.Box(0,.68,0,.38,1.36,.24,0x1f2d3c);
            g.Box(0,1.42,0,.44,.16,.28,warm);
            g.Box(0,.78,.13,.24,.88,.02,accent);
            g.Box(0,.78,-.13,.24,.88,.02,accent);
            if(ready) Halo(0,.98,0,.92,.78,accent,reduced?.28:.22+.14*Math.Sin(tick*.16));
            g.Pop();
            if(!reduced && ready)
                RingAt(p,1.38+.18*Math.Sin(tick*.12),.045,.052,warm,.72,24,4,tick*.04);
        }

        private void DrawChuteProp(FloorMap map,DepartmentState d,int tick,bool reduced)
        {
            var p=map.Annex.Chute;
            double dist=Range(p);
            if(dist>32) return;
            bool ready=d.Ready(tick);
            int cyan=ready?0x58f7ff:0x6a8491;
            int gold=ready?0xffcf49:0x7e8a8d;
            double spin=reduced?0:-tick*.045;
            // Glowing octagonal funnel rim & spiraling chute portal.
            RingAt(p,1.42,1.40,.03,0x0c2c3c,.86,16);
            RingAt(p,1.45,.13,.045,gold,1,16);
            RingAt(p,1.18,.09,.055,cyan,.95,16,2,spin);
            RingAt(p,.82,.08,.062,0x9efbff,.88,16,2,-spin*1.3);
            RingAt(p,.44,.43,.068,0x071a26,.96,16);
            // Curved translucent slide guide arch standing behind the chute mouth.
            g.Push();
            g.Move(V3.At(p,0));
            for(int s=-1;s<=1;s+=2)
            {
                g.Rod(new V3(s*1.28,.04,.55),new V3(s*1.12,1.52,.92),.06,0x165e70);
                g.Rod(new V3(s*1.12,1.52,.92),new V3(s*.65,2.28,.75),.055,gold);
            }
            g.Rod(new V3(-.65,2.28,.75),new V3(.65,2.28,.75),.065,cyan);
            Halo(0,1.22,0,1.65,1.2,cyan,reduced?.22:.16+.12*Math.Sin(tick*.11));
            g.Pop();
            // Animated downward chevrons inviting chair slides into the chute.
            for(int i=0;i<3;i++)
            {
                double offset=reduced?i*.46:((tick*.045+i*.46)%1.38);
                GroundChevron(p+new PlanPoint(0,-2.05+offset),Math.PI,.56,.058,i%2==0?cyan:gold,.92);
            }
            if(d.ChuteAt>0 && tick-d.ChuteAt<36 && !reduced)
            {
                double f=(tick-d.ChuteAt)/36.0;
                RingAt(p,.6+f*2.2,.12,.09,cyan,1-f,28);
            }
        }
    }
}
