using System;
using System.Drawing;
using System.Runtime.InteropServices;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Mesh=Canvas3D.DrawList;
    using Ring=CharacterMesh.Ring;

    // A seat swivels independently of the castors. The tyre index follows
    // authoritative travel (including a guest's skipped samples), not time.
    internal struct SlideChair
    {
        internal const double Radius=.061;
        internal double WheelRotation, Heading, Weight, Speed, Brake, Lateral, Scarf;
        internal double Pop, Fold, Caught;
        internal bool Present;
        private int launch, floor;
        private double seatedAtLaunch, kickAtLaunch;
        private PlanPoint lastVelocity;

        private static double Ease(double x)
        {
            x=Math.Min(1,Math.Max(0,x));
            return x*x*(3-2*x);
        }

        private double Seated(int steps)
        {
            return seatedAtLaunch+(1-seatedAtLaunch)*Ease(steps/9.0);
        }

        internal void Advance(PassengerBody p,OfficeEffects fx,int dt,bool first)
        {
            if(first || floor!=p.Floor) this=default(SlideChair);
            floor=p.Floor;
            int age=fx.Tick-p.SlideTick;
            bool same=Present && launch==p.SlideTick;
            Caught=0;
            if(!same)
            {
                // Only steps spent off the chair straighten the legs. A guest
                // can miss both the catch and the following throw. Use the
                // confirmed catch time to recover the pose before that hold.
                int off=p.OnChair?Math.Max(0,dt-age-1):dt;
                foreach(var e in fx.Tower.Feedback)
                {
                    if(e.Floor!=p.Floor || e.Id!=p.Id || e.Kind!=ToyCue.Catch) continue;
                    if(!p.OnChair) Caught=1-Ease((fx.Tick-e.Tick)/18.0);
                    if(!Present || e.SlideTick!=launch || e.Tick<=fx.Tick-dt) continue;
                    Weight=Seated(e.Tick-launch);
                    off=(p.OnChair?p.SlideTick:fx.Tick+1)-e.Tick;
                }
                Weight=Math.Max(0,Weight-.12*off);
                Speed*=Math.Pow(.78,off);
                Present=p.OnChair;
                if(!Present)
                {
                    Brake=Weight;
                    Lateral=Pop=0;
                    return;
                }
                seatedAtLaunch=Weight;
                kickAtLaunch=Speed;
            }
            launch=p.SlideTick;
            WheelRotation=p.SlideMetres/Radius;
            Heading=p.Yaw;
            Weight=Seated(age+1);
            Fold=seatedAtLaunch+(1-seatedAtLaunch)*Ease((age+1)/6.0);
            Speed=Math.Min(1,p.Velocity.Length/9.6);
            if(seatedAtLaunch>0) Speed=kickAtLaunch+(Speed-kickAtLaunch)*Ease((age+1)/5.0);
            Pop=age<17?Math.Sin(age*Math.PI/8)*Math.Exp(-age*.082):0;
            Brake=same?Brake*Math.Pow(.79,dt):seatedAtLaunch*Math.Pow(.79,age);
            Lateral=same?Lateral*Math.Pow(.84,dt):0;
            if(same)
            {
                var delta=lastVelocity-p.Velocity;
                var side=PlanPoint.Right(p.Yaw);
                double force=side.X*delta.X+side.Y*delta.Y;
                if(Math.Abs(force)>.48) Lateral=Math.Max(-1,Math.Min(1,force/5));
                Brake=Math.Max(Brake,Math.Min(1,(lastVelocity.Length-p.Velocity.Length-.12*dt)/1.42));
            }
            // Read the original strike, even if the exact frame was skipped.
            foreach(var e in fx.Tower.Feedback)
            {
                if(e.Id!=p.Id || e.Floor!=p.Floor || e.SlideTick!=launch) continue;
                int t=fx.Tick-e.Tick;
                if(e.Kind==ToyCue.Sofa && t<18)
                    Brake=Math.Max(Brake,Ease((t+1)/4.0)*(1-Ease((t-4)/13.0)));
                if(e.Kind==ToyCue.Fan && t<17)
                {
                    var wind=fx.Tower.Map(p.Floor).Toys[e.Pad].Direction;
                    var side=PlanPoint.Right(p.Yaw);
                    Lateral=-(wind.X*side.X+wind.Y*side.Y)*(1-Ease(t/17.0));
                }
            }
            Scarf=same?Scarf+(Lateral-Scarf)*(1-Math.Pow(.78,dt)):Lateral;
            lastVelocity=p.Velocity;
        }
    }

    public sealed partial class OfficeCast
    {
        private Mesh slideBase,piston,slideSeat,slideBack,slideFork,slideWheel,amberKnot,blueKnot,rocketNozzle;
        private Canvas3D.Texture opacity;
        private const int Upholstery=0x11858b, Seam=0x56e1d0, Frame=0x283040;

        private void MakeSlideChair()
        {
            // Legacy GL's linear sampler supplies one constant alpha across
            // existing display lists without re-authoring vertex colours.
            using(var ramp=new Bitmap(2,1))
            {
                ramp.SetPixel(0,0,Color.FromArgb(1,255,255,255));
                ramp.SetPixel(1,0,Color.White);
                opacity=g.Upload(ramp);
            }
            var j=Joint.Identity;
            slideBase=Bake(false,m=>{
                for(int i=0;i<5;i++)
                {
                    var spoke=j.Turn(i*2*Math.PI/5);
                    m.Sweep(Frame,spoke.X,new[] {spoke.Point(0,.202,0),spoke.Point(0,.202,.074),
                        spoke.Point(0,.171,.245),spoke.Point(0,.142,.339)},new[] {.05,.056,.04,.034},.84,.49);
                    m.Rod(spoke.Point(0,.128,.339),spoke.Point(0,.167,.339),0x526576,.038);
                }
                m.Loft(j,Frame,14,1,.50,new Ring(.146,.067,.067),new Ring(.175,.09,.09),
                    new Ring(.217,.084,.084),new Ring(.234,.064,.064));
                m.Rod(new V3(0,.233,0),new V3(0,.26,0),0x505568,.055);
            });
            piston=Bake(false,m=>m.Rod(new V3(),Joint.Up,0xa9bbc0,.046,1,1,16));
            slideFork=Bake(false,m=>{
                m.Rod(new V3(0,.068,-.022),new V3(0,.139,0),0x424862,.024);
                m.SoftBox(j.Move(0,.103,-.021),0x67758a,.097,.038,.071,.011);
            });
            slideWheel=Bake(false,m=>{
                var axis=j.Lean(-Math.PI*.5);
                for(int s=-1;s<=1;s+=2)
                {
                    var tire=axis.Move(0,s*.029,0);
                    m.Loft(tire,0x231e2c,14,1,.35,new Ring(-.021,.052,.052),
                        new Ring(-.016,SlideChair.Radius,SlideChair.Radius),
                        new Ring(.016,SlideChair.Radius,SlideChair.Radius),new Ring(.021,.052,.052));
                    m.Rod(j.Point(s*.049,0,0),j.Point(s*.053,0,0),0x777e89,.036,1,1,12);
                    m.Rod(j.Point(s*.053,0,0),j.Point(s*.055,0,0),Frame,.019);
                    m.SoftBox(j.Move(s*.055,.034,0),0xffbf55,.005,.03,.015,.001);
                }
            });
            slideSeat=Bake(false,m=>{
                m.SoftBox(j.Move(0,-.116,0),Frame,.434,.07,.402,.032);
                m.Loft(j,Upholstery,18,.44,.54,new Ring(-.105,.247,.189),
                    new Ring(-.081,.302,.232),new Ring(-.048,.31,.248),
                    new Ring(-.019,.302,.239),new Ring(0,.259,.198));
                m.Loft(j,Seam,18,.44,.44,new Ring(-.068,.309,.244),new Ring(-.059,.311,.248));
                for(int s=-1;s<=1;s+=2)
                {
                    var arm=j.Move(s*.319,0,.026);
                    m.SoftBox(arm.Move(0,.017,0),Frame,.052,.235,.067,.014);
                    m.SoftBox(arm.Move(-s*.041,-.086,0),Frame,.114,.048,.077,.011);
                    m.SoftBox(arm.Move(0,.139,0),Frame,.077,.061,.32,.022);
                    m.SoftBox(arm.Move(0,.166,.005),0x47566c,.078,.023,.31,.011);
                }
                m.SoftBox(j.Move(0,-.091,-.192),Frame,.124,.058,.155,.018);
                m.SoftBox(j.Move(0,.035,-.243),Frame,.114,.266,.054,.021);
            });
            slideBack=Bake(false,m=>{
                m.Loft(j,Upholstery,18,.49,.59,new Ring(0,.166,.044),new Ring(.046,.241,.077),
                    new Ring(.18,.267,.082),new Ring(.41,.289,.067),
                    new Ring(.548,.277,.066),new Ring(.603,.231,.045),new Ring(.618,.174,.035));
                m.Loft(j,Seam,18,.49,.42,new Ring(.52,.285,.071),new Ring(.535,.281,.07));
                m.SoftBox(j.Move(0,.207,-.071),0x165461,.161,.372,.042,.018);
                m.SoftBox(j.Move(0,.335,-.097),Frame,.324,.082,.043,.018);
                m.SoftBox(j.Move(0,.335,-.121),0xffb84a,.191,.033,.01,.004);
            });
            amberKnot=Bake(false,m=>m.SoftBox(j,0xff8824,.067,.061,.038,.017));
            blueKnot=Bake(false,m=>m.SoftBox(j,0x378df8,.067,.061,.038,.017));
            rocketNozzle=Bake(false,m=>{
                for(int s=-1;s<=1;s+=2)
                {
                    m.Rod(new V3(s*.135,.01,.05),new V3(s*.135,.01,-.16),0xd93a2b,.052,1,1,12);
                    m.Rod(new V3(s*.135,.01,-.03),new V3(s*.135,.01,-.08),0xffcf48,.055,1,1,12);
                    m.Rod(new V3(s*.135,.01,-.16),new V3(s*.135,.01,-.23),0x4f5f73,.062,1,1,12);
                }
            });
        }

        private void Streamer(Pose a,Joint root)
        {
            var chair=a.Move.Chair;
            root.Place(matrix,a.Model.Laptop?amberKnot:blueKnot);
            int color=a.Model.Laptop?0xff791c:0x2979e2;
            double lift=chair.Weight*(.085+.915*Smooth(chair.Speed*1.21));
            var left=root.Point(-.02,0,0);
            var right=root.Point(.02,0,0);
            GL.glBegin(GL.Triangles);
            for(int i=1;i<=12;i++)
            {
                double f=i/12.0;
                double wave=Math.Sin(f*6-a.Frame*.322);
                var hang=root.Point(-.04*f,-.405*f,.029*f+.225*f*chair.Weight);
                var fly=root.Point(.455*Math.Sin(f*1.91)+.069*f*chair.Scarf*a.Detail,
                    .071*Math.Sin(3.64*f)+f*wave*a.Detail*.083,
                    .119*Math.Sin(f*Math.PI)-.665*f*f);
                var p=Mix(hang,fly,lift);
                double width=i==12?.001:.018+.045*f;
                var along=Joint.Unit(Mix(root.X,root.Y+root.Z*(wave*.23),lift))*width;
                var normal=Joint.Unit(Joint.Cross(right-left,p-left));
                CharacterMesh.Panel(left,right,p+along,p-along,color,normal*(-1));
                left=p-along;
                right=p+along;
            }
            GL.glEnd();
        }

        private void Chair(Pose a)
        {
            var chair=a.Move.Chair;
            double fold=chair.Fold;
            // Only the five forks steer. The star base should not spin by
            // half a turn in one tick when the sofa reverses the velocity.
            var legs=Joint.From(a.Rig.P).Size(fold,fold,fold);
            legs.Place(matrix,slideBase);
            for(int i=0;i<5;i++)
            {
                var p=legs.Turn(i*2*Math.PI/5).Point(0,0,.339);
                var fork=Joint.At(p,chair.Heading).Size(fold,fold,fold);
                fork.Place(matrix,slideFork);
                var wheel=fork.Move(0,SlideChair.Radius,-.026);
                wheel.Nod(chair.WheelRotation).Place(matrix,slideWheel);
                var c=wheel.P;
                Shade(c.X,OfficeScene.FloorY(new PlanPoint(c.X,c.Z))+.009,c.Z,
                    .103*fold,.108*fold,0x1f1625,.88);
            }
            double y=a.Pelvis.P.Y-a.Rig.P.Y-.114;
            legs.Move(0,.221,0).Size(1,y-.311,1).Place(matrix,piston);
            var seat=a.Rig.Size(fold,fold,fold).Move(0,y,-.012);
            seat.Place(matrix,slideSeat);
            seat.Move(0,.018,a.Model.Broad?-.234:-.195)
                .Nod(-.107-.211*chair.Speed+.091*chair.Brake).Place(matrix,slideBack);
            if(hasRocketChair) seat.Move(0,-.045,-.23).Place(matrix,rocketNozzle);
        }

        private void DrawRocketExhaust(int tick,bool reduced)
        {
            for(int i=0;i<7;++i)
            {
                if(!shown[i] || !poses[i].Move.Chair.Present) continue;
                var chair=poses[i].Move.Chair;
                if(chair.Speed<.25) continue;
                var rig=poses[i].Rig;
                double boost=Math.Min(1.2,chair.Speed);
                double pulse=reduced?1:.84+.24*Math.Sin(tick*.65+i*2.1);
                for(int s=-1;s<=1;s+=2)
                {
                    var tip=rig.Point(s*.135,.43,-.46);
                    var mid=rig.Point(s*.135,.42,-.46-.46*boost*pulse);
                    var tail=rig.Point(s*.135,.41,-.46-.88*boost*pulse);
                    g.Rod(tip,mid,.068,0xfff3a0,.94);
                    g.Rod(tip,tail,.095,0xff741c,.66);
                }
                for(int p=0;p<4;++p)
                {
                    double phase=reduced?p*.26:((tick*.09+p*.25+i*.19)%1.0);
                    double dist=.58+phase*1.45*boost;
                    double sway=Math.Sin(p*2.4+phase*6)*.14;
                    var puff=rig.Point(sway,.44+phase*.28,-dist);
                    double rad=.09+phase*.17;
                    g.Oval(puff.X,puff.Y,puff.Z,rad,rad*.82,rad,p%2==0?0xffe4b8:0xe8eff4,true,(1-phase)*.52);
                }
            }
        }

        [DllImport("opengl32")] private static extern void glColorMask(byte r,byte g,byte b,byte a);
        [DllImport("opengl32")] private static extern void glDepthFunc(uint comparison);

        private double ChairOpacity(Pose a)
        {
            var d=a.Rig.P-g.Camera.Eye;
            return Smooth((Math.Sqrt(d.X*d.X+d.Z*d.Z)-.575)/.735);
        }

        // A chair can pass through an observer. Draw other actors and gloves
        // first, then blend only the nearest visible skin, once per pixel.
        // A depth prepass keeps hidden surfaces inside the model invisible.
        private void PassingChairs(CartPose cart)
        {
            for(int i=0;i<7;i++)
            {
                if(!shown[i] || !poses[i].Move.Chair.Present) continue;
                double alpha=ChairOpacity(poses[i]);
                if(alpha>=1 || alpha<.005) continue;
                int saved=contacts;
                glPushAttrib(0x46101);
                try
                {
                    glColorMask(0,0,0,0);
                    Figure(poses[i],cart);
                    contacts=saved;
                    glColorMask(1,1,1,1);
                    glDepthFunc(0x0202); // EQUAL
                    GL.glDepthMask(0);
                    GL.glEnable(0x0be2);
                    GL.glEnable(GL.Texture);
                    GL.glBindTexture(GL.Texture,opacity.Id);
                    GL.glTexCoord2d(.25+.5*alpha,.5);
                    Figure(poses[i],cart);
                    for(int j=saved;j<contacts;j++) shadows[j].Opacity*=alpha;
                }
                finally { glPopAttrib(); }
            }
        }
    }
}
