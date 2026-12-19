using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    using Mesh = Canvas3D.DrawList;

    public sealed partial class OfficeCast
    {
        private Mesh computer;
        private readonly Mesh[] badges=new Mesh[4],bands=new Mesh[4],headgears=new Mesh[5];
        internal int HeadgearIndex;
        internal readonly int[] SlotHeadgears={-1,-1,-1,-1};
        private readonly Dictionary<string,CharacterModel[]> models=new Dictionary<string,CharacterModel[]>();
        private readonly Pose[] poses=new Pose[11];

        private void Tailor()
        {
            foreach (string id in new[] {"A","B","C","D","E","N1","N2","N3","Q"})
                models.Add(id,new[] {new CharacterModel(id,Bake,false),new CharacterModel(id,Bake,true)});
            for (int i=0;i<badges.Length;i++)
            {
                int n=i+1;
                badges[i]=Bake(false,m=>CharacterModel.Number(m,Joint.Identity,n,0x13474b));
                bands[i]=Bake(false,m=>CrewColors(m,n-1));
            }
            computer=g.Compile(()=>g.KitParts("PR_Laptop"));
            resources.Add(computer);
            BuildPlayerHeadgears();
            MakePhone();
            MakeSlideChair();
        }

        private void BuildPlayerHeadgears()
        {
            var J=Joint.Identity;
            // 1: All-Nighter Anti-Blue-Light Shades
            headgears[1]=Bake(false,m=>{
                m.SoftBox(J.Move(0,.02,.28),0x0f172a,.12,.025,.025,.006);
                for(int s=-1;s<=1;s+=2)
                {
                    var gl=J.Move(.12*s,.015,.275).Turn(.20*s);
                    m.SoftBox(gl,0x0f172a,.20,.115,.032,.010);
                    m.SoftBox(gl.Move(0,0,.016),0x38bdf8,.165,.082,.012,.004);
                    m.Rod(gl.Point(.09*s,.02,0),new V3(.28*s,.02,0),0x0f172a,.012);
                }
            });
            // 2: 996 Turbo Red Headband with fluttering back tails
            headgears[2]=Bake(false,m=>{
                m.Rod(new V3(0,.10,0),new V3(0,.185,0),0xdc2626,.315,.94,.90,18);
                m.SoftBox(J.Move(0,.145,.285),0xfef08a,.14,.055,.025,.008);
                for(int s=-1;s<=1;s+=2)
                    m.SoftBox(J.Move(.08*s,.11,-.38).Nod(.38).Turn(.26*s),0xdc2626,.065,.028,.34,.010);
            });
            // 3: Corporate Site Safety Hardhat with LED headlamp
            headgears[3]=Bake(false,m=>{
                m.Oval(J.Move(0,.22,0),0xfacc15,.34,.18,.34,16);
                m.SoftBox(J.Move(0,.14,.20).Nod(.14),0xfacc15,.52,.04,.28,.014);
                m.SoftBox(J.Move(0,.23,.32),0x1e293b,.12,.08,.06,.016);
                m.Oval(J.Move(0,.23,.355),0x7df9ff,.042,.042,.02,10);
            });
            // 4: Chairman Gold Executive Crown
            headgears[4]=Bake(false,m=>{
                var c=J.Move(0,.24,0);
                m.Rod(c.Point(0,0,0),c.Point(0,.09,0),0xf59e0b,.24,1,.92,16);
                for(int i=0;i<6;++i)
                {
                    var p=c.Turn(i*Math.PI/3);
                    m.SoftBox(p.Move(0,.12,.21).Lean(.78),0xffd24c,.12,.12,.04,.012);
                    m.Oval(p.Move(0,.20,.215),0xff2438,.036,.036,.036,8);
                }
            });
        }

        private void Segment(Mesh mesh,V3 a,V3 b,V3 front,double wide)
        {
            Joint.Bone(a,b,front).Size(wide,(b-a).Length/.30,wide).Place(matrix,mesh);
        }

        private struct Pose
        {
            public Joint Rig, Pelvis, Torso, Head;
            public CharacterModel Model;
            public Motion Move;
            public double ScaleX, ScaleY, ScaleZ, Arm, Leg, Swing, Idle, Bob, Detail, Lap;
            public int Slot, Frame;
            public Trait Trait, Trick;
            public bool RagdollTumble, RagdollSlip;
        }

        // Two crew members can occupy adjacent positions across the doorway.
        // Cull a head closer than that diagonal instead of obscuring the task.
        internal const double TeammateClearance=1.12;

        private bool InView(V3 p,bool teammate,out int lod)
        {
            V3 d=p-g.Camera.Eye;
            double distance=Math.Sqrt(d.X*d.X+d.Z*d.Z);
            lod=distance>6?1:0;
            if (distance<(teammate?TeammateClearance:.575)) return false;
            double side=Math.Cos(g.Camera.Yaw)*d.X+Math.Sin(g.Camera.Yaw)*d.Z;
            double forward=Math.Sin(g.Camera.Yaw)*d.X-Math.Cos(g.Camera.Yaw)*d.Z;
            return forward>-.76 && Math.Abs(side)<forward*Math.Tan(g.Camera.Fov*Math.PI/360)+1.55;
        }

        private static readonly double[] AtRest={2.25,2.18,-2.53,-2.51,2.02,2.04,-.83};

        private void Figures(Snapshot state,PlayerBody[] players,PassengerBody[] bodies,
            int viewer,CartPose cart,bool reduced,ShowdownFrame showdown=null)
        {
            Arrange(state,players,bodies,viewer);
            for (int i=0;i<11;i++) if (shown[i])
            {
                var m=motion[i];
                double airY=0;
                bool tumble=false, slipRagdoll=false, downed=false;
                if(i<7 && bodies[i].TossTicks>0)
                {
                    double t=1.0-Math.Min(1.0,bodies[i].TossTicks/(double)ShowdownTuning.AirTossTicks);
                    airY=4.0*t*(1.0-t)*1.48;
                }
                else if(i>=7 && showdown!=null && i-7<showdown.Count)
                {
                    var kit=showdown.Kit(i-7);
                    downed=kit.Downed(state.Tick);
                    tumble=!downed && kit.Tumbling(state.Tick);
                    slipRagdoll=!downed && kit.Slipping(state.Tick);
                    if(downed) airY=.08;
                    else if(tumble && !reduced) airY=.32+.52*Math.Abs(Math.Sin(state.Tick*.28+(i-7)));
                }
                var leg=V3.At(marks[i],OfficeScene.FloorY(marks[i])+airY);
                bool onCartRam=false;
                if (i<7 && m.Seat>=0 && m.Sit>.99)
                {
                    leg=cart.Seat(m.Seat);
                    // The driver's cart can turn between animation ticks.
                    // Attach this draw's seat facing without advancing a gesture.
                    if (cart.Driving) m.Yaw=SeatYaw(cart.Yaw,m.Seat);
                }
                else if(i>=7 && downed)
                {
                    var deck=(cart.Seat(0)+cart.Seat(1))*.5;
                    double dx=marks[i].X-deck.X, dz=marks[i].Y-deck.Z;
                    if(dx*dx+dz*dz<=0.92*0.92)
                    {
                        onCartRam=true;
                        leg=new V3(deck.X,deck.Y+.16,deck.Z);
                        m.Yaw=cart.Yaw;
                    }
                }
                int lod;
                bool visible=InView(leg,i>=7,out lod);
                var model=models[i<7?bodies[i].Id:"Q"][lod];
                double eye=i<7?0:players[i-7].Pitch;
                var rig=Joint.At(leg,m.Yaw);
                if(onCartRam)
                    rig=rig.Move(0,.22,.12).Nod(Math.PI*.45).Lean(reduced?0:Math.Sin(state.Tick*.38)*.22).Move(0,-.12,0);
                else if(downed)
                    rig=rig.Move(0,.16,0).Nod(Math.PI*.46).Lean(reduced?0:Math.Sin(state.Tick*.24)*.15).Move(0,-.16,0);
                else if(tumble && !reduced)
                    rig=rig.Move(0,.55,0).Nod(state.Tick*.36+(i-7)).Lean(state.Tick*.24).Move(0,-.55,0);
                else if(slipRagdoll && !reduced)
                    rig=rig.Move(0,.28,0).Nod(-.66).Lean(Math.Sin(state.Tick*.55)*.45).Move(0,-.28,0);
                poses[i]=Solve(model,rig,state.Tick,i,m,cart,eye,reduced);
                poses[i].RagdollTumble=tumble || downed;
                poses[i].RagdollSlip=slipRagdoll;
                if(i<7)
                {
                    poses[i].Trait=bodies[i].Trait;
                    if(bodies[i].Showing(state.Tick)) poses[i].Trick=bodies[i].Trait;
                }
                if (!visible) shown[i]=false;
            }
            for (int i=0;i<11;i++) if (shown[i])
            {
                var actor=poses[i];
                if(!actor.Move.Chair.Present || ChairOpacity(actor)>=1) Figure(actor,cart);
            }
        }

        private void Figure(Pose actor,CartPose cart)
        {
            if(actor.Move.Chair.Present) Chair(actor);
            if(actor.Trick==Trait.Shy)
            {
                Disguise(actor);
                if(!actor.Move.Chair.Present)
                    for(int s=-1;s<=1;s+=2) Leg(actor,s);
                return;
            }
            Body(actor);
            if(actor.Trait!=Trait.None) Quirk(actor);
            for(int side=-1;side<=1;side+=2)
            {
                Arm(actor,side,cart);
                Leg(actor,side);
            }
        }

        private static Pose Solve(CharacterModel model,Joint rig,int tick,int i,Motion m,
            CartPose cart,double pitch,bool reduced)
        {
            double detail=reduced?.28:1;
            double phase=tick*.057+i*1.7,breath=Math.Sin(phase)*detail;
            double step=Math.Sin(m.Stride);
            double running=m.Running,stroll=m.Walk,seat=m.Sit;
            var chair=m.Chair;
            double seated=chair.Weight;
            double lively=Math.Max(m.Phone,Math.Max(running,Math.Max(m.Catch,Math.Max(m.Free,m.Slip))));
            double offset=model.Crew?0:model.Broad?-.081:model.Id=="D"?-.048:i%2==0?.112:-.099;
            double slump=offset*(1-lively);
            double bend=slump*(1-seat)*(1-m.Tug*.56);
            double side=m.Seat==0?-1:1;
            double tall=model.Broad?.567:model.Woman?.695:.704;
            var a=new Pose {
                Rig=rig, Model=model, Slot=i-7, ScaleX=model.Broad?1.38:model.Woman?.87:1,
                ScaleY=(model.Broad?1.02:1)+seat*.119, ScaleZ=model.Broad?1.31:model.Woman?.89:1,
                Arm=model.Broad?1.19:model.Woman?.84:1, Leg=model.Broad?1.29:model.Woman?.82:1,
                Move=m, Frame=tick, Detail=detail, Swing=step, Idle=breath, Bob=Math.Abs(step)*stroll
            };
            // Align the bottom of the pelvis mesh to the board. During boarding
            // the actor approaches the anchor along the simulation's actual path.
            double board=m.Seat<0?0:cart.Seat(m.Seat).Y-rig.P.Y;
            if (m.Slip>.001) board=.30*m.Slip;
            a.Lap=seat*(m.Seat==1?.112:.015);
            double rise=Mix(tall,board+.115,seat)+a.Lap;
            rise+=m.Lift*detail+(1-seat)*(a.Bob*(.024+.04*running)*detail-.103*m.Tug);
            rise-=m.Slip*(1-seat)*.14;
            double cushion=.579+(.058*chair.Pop+.008*Math.Sin(phase*3)*chair.Speed)*detail;
            rise=Mix(rise,cushion,seated);
            a.Pelvis=rig.Move(bend*.32*(1-seated),rise,.023*(1-seat)*(1-seated));
            // The legs point past the outer edge of the trolley. The upper body
            // twists inwards a little, leaving the rider's face visible to the driver.
            double sway=(m.Lean*.126+m.Swing*.036)*detail;
            double follow=-(m.Tip-m.Rock)*.32*detail;
            double pitchTorso=(model.Crew?.024:-.055)+.009*breath +running*.24+m.Tug*.19 +m.Wheel*.16;
            double forward=Mix(pitchTorso,(m.Seat==1?-.274:-.172)+follow-.041*m.Catch,seat);
            double roll=bend+seat*(sway*(1-m.Catch*.64)-side*.048-side*m.Catch*.183)+m.Tug*.099+
                .054*step*running*detail+m.Slip*.44;
            forward=Mix(forward,-.123-.19*chair.Speed+(.418*chair.Brake-.122*chair.Pop)*detail,seated);
            forward+=detail*(.124*m.Send-.112*m.Receive+.128*chair.Caught);
            roll=Mix(roll,(-.17*chair.Lateral+.024*breath)*detail,seated);
            a.Torso=a.Pelvis.Turn(-seat*side*.73-.09*chair.Lateral*seated*detail).Nod(forward).Lean(roll);
            double tilt=model.Crew?-.076:model.Broad?-.197:-.108;
            double nod=Mix(tilt,-.02,lively)-.027*breath-.17*m.Tug-.58*pitch+
                .035*Math.Sin(phase*1.92)*stroll*detail;
            double look=m.Catch*(-side*.34)+m.Phone*(-.14)+seat*(-side*.34);
            double droop=slump*(1-seat)*1.12-.12*m.Tug+seat*(-side*.148+.109*m.Swing*detail);
            nod=Mix(nod,.073-.038*breath+.111*chair.Brake*detail,seated);
            droop=Mix(droop,slump*.62+.13*chair.Scarf*detail,seated);
            a.Head=a.Torso.Move(0,.65+.008*breath+.070*seat,.022).Turn(look).Nod(nod-.055*seat-.071*m.Catch).Lean(droop);
            return a;
        }

        // One translucent pass after all depth-writing costumes and hands.
        // Each person casts a soft shadow under the body and one per shoe.
        private struct Contact
        {
            public double X,Y,Z,Rx,Rz,Opacity;
            public int Ink;
        }

        private readonly Contact[] shadows=new Contact[15*3+7*5+24];
        private int contacts;

        private void Shade(double x,double y,double z,double rx,double rz,int ink,double opacity)
        {
            if(contacts<shadows.Length)
                shadows[contacts++]=new Contact {X=x,Y=y,Z=z,Rx=rx,Rz=rz,Ink=ink,Opacity=opacity};
        }

        private void DrawContacts()
        {
            GL.glDisable(GL.Lighting);
            GL.glEnable(0x0be2);
            for (int i=0;i<contacts;i++)
            {
                var s=shadows[i];
                g.Shadow(s.X,s.Y,s.Z,s.Rx,s.Rz,s.Ink,s.Opacity);
            }
        }

        private void Body(Pose a)
        {
            var m=a.Model;
            var anim=a.Move;
            var foot=a.Rig.P;
            if (anim.Seat<0 || anim.Sit<.75)
                Shade(foot.X+.04,foot.Y+.007,foot.Z,.57*a.ScaleX,.45,0x402239,.63);
            else Shade(foot.X,foot.Y+.003,foot.Z,.28,.26,0x2d1f24,.67);
            var torso=a.Torso.Size(a.ScaleX,a.ScaleY,a.ScaleZ);
            // Stretch the seat of the trousers downward. Keep the waistband
            // below the hem even when the rider turns to face the driver.
            a.Pelvis.Move(0,-a.Lap*.54,0).Size(a.ScaleX,1+a.Lap*.46/.114,a.ScaleZ).Place(matrix,m.Pelvis);
            torso.Place(matrix,m.Chest);
            var head=a.Head.Size(m.Broad?1.135:m.Woman?.95:1,m.Broad?1.1:1,m.Broad?1.1:1);
            head.Place(matrix,m.Head);
            Mesh expression=m.Sleeping;
            if (anim.Phone>.18 || anim.Slip>.08 || anim.Running>.18 || anim.Catch>.23 && m.Id!="E" ||
                anim.Chair.Caught>.25 || anim.Chair.Weight>.1 && anim.Chair.Brake>.42) expression=m.Alert;
            else if (anim.Catch>.05 || anim.Free>.15 || anim.Wave>.3 || anim.Chair.Caught>.04) expression=m.Smile;
            if (m.Crew)
            {
                int t=a.Frame+43*a.Slot;
                expression=(a.RagdollTumble || a.RagdollSlip)?m.Alert:t%149<5?m.Sleeping:t%214<65?m.Smile:m.Content;
                head.Place(matrix,bands[a.Slot]);
                int hg=(a.Slot>=0 && a.Slot<SlotHeadgears.Length && SlotHeadgears[a.Slot]>=0)?SlotHeadgears[a.Slot]:HeadgearIndex;
                if (hg > 0 && hg < headgears.Length && headgears[hg] != null)
                    head.Place(matrix,headgears[hg]);
                a.Torso.Move(0,.274,-.135).Turn(Math.PI).Size(1.46,1.46,1).Place(matrix,m.Card);
                a.Torso.Move(0,.194,-.155).Turn(Math.PI).Size(1.46,1.46,1).Place(matrix,badges[a.Slot]);
            }
            head.Place(matrix,expression);
            double flutter=a.Detail*anim.Walk*Math.Sin(anim.Stride-.52);
            if (m.Tied)
            {
                var tie=torso.Move(.001,.30,.171);
                if(anim.Chair.Weight>0) Streamer(a,tie);
                else tie.Lean(-.107+.186*flutter+anim.Swing*.18)
                    .Nod(-.08*Math.Abs(flutter)-.91*anim.Sit).Place(matrix,m.Tie);
            }
            if (!m.Broad)
            {
                var card=a.Torso.Move(m.Coat?0:.088,.171,m.Coat?.19:.179).Lean(.11+.18*flutter+.16*anim.Swing)
                    .Nod(-.35*anim.Sit-.385*anim.Chair.Weight*(.65+anim.Chair.Speed))
                    .Lean(.42*anim.Chair.Scarf*anim.Chair.Weight*a.Detail);
                card.Place(matrix,m.Card);
                if (m.Crew) card.Move(0,-.055,.019).Place(matrix,badges[a.Slot]);
            }
            if (m.Laptop)
            {
                var carrier=a.Torso.Move(-.131,.186+.081*(anim.Sit+anim.Chair.Weight),.195)
                    .Lean(-.178).Nod(-.046).Turn(-.18);
                carrier.Nod(Math.PI*.5).Turn(Math.PI*.5).Size(.91,1,.88).Place(matrix,computer);
                GL.glEnable(GL.Lighting);
                carrier.Place(matrix,sling);
            }
        }

        private void Leg(Pose a,int s)
        {
            var rig=a.Rig;
            var m=a.Model;
            var anim=a.Move;
            double sit=anim.Sit;
            var chair=anim.Chair;
            double sway=a.Swing*s;
            double stride=anim.Walk*(1-sit), airborne=Math.Max(0,sway)*stride;
            double step=Math.Cos(anim.Stride)*stride*s;
            double dx=s*.143*a.ScaleX;
            double ankleY=.09+airborne*(.125+.09*anim.Running);
            double ankleZ=-.052*s*(1-stride)+step*(.194+.116*anim.Running)-.14*anim.Tug;
            V3 hip=a.Pelvis.Point(s*.093*a.ScaleX,-.012,0);
            V3 knee=rig.Point(s*.116*a.ScaleX,(a.Pelvis.P.Y-rig.P.Y)*.5+.021+airborne*.11,
                (s<0?.136:.037)+.115*step+.135*airborne+.078*anim.Tug);
            V3 ankle=rig.Point(dx,ankleY,ankleZ);
            double swing=a.Detail*Math.Sin(a.Frame*.103+s)*.024;
            V3 seatKnee=a.Pelvis.Point(s*.117*a.ScaleX,.104+s*.03+swing,.276);
            V3 seatFoot=a.Pelvis.Point(s*.124*a.ScaleX,-.154+swing,.42+.024*s);
            knee=Mix(knee,seatKnee,sit);
            ankle=Mix(ankle,seatFoot,sit);
            double kick=chair.Speed;
            double toe=.025*s+.028*a.Detail*Math.Sin(a.Frame*.22+s);
            knee=Mix(knee,a.Pelvis.Point(s*.132*a.ScaleX,.016+.092*kick+toe,.293),chair.Weight);
            ankle=Mix(ankle,a.Pelvis.Point(s*.168*a.ScaleX,-.282+.304*kick+toe,
                .356+.222*kick+.022*s),chair.Weight);
            ankle=new V3(ankle.X,Math.Max(ankle.Y,.106*sit+.09*(1-sit)),ankle.Z);
            Segment(m.Thigh,hip,knee,rig.Z,a.Leg);
            Segment(m.Shin,knee,ankle,rig.Z,a.Leg);
            var foot=Joint.At(ankle,anim.Yaw).Turn(s<0?-.24:.104)
                .Nod(Mix(-.51*sit+.49*airborne-.36*anim.Tug,-.28-.95*kick+toe,chair.Weight));
            foot.Size(a.Leg,1,a.Leg).Place(matrix,m.Shoe);
            Shade(ankle.X,OfficeScene.FloorY(new PlanPoint(ankle.X,ankle.Z))+.008,
                ankle.Z,.229,.244,0x21172a,.76-.45*sit-.62*chair.Weight);
        }

        // Self-contained studio 3D Hero showcase on the Wardrobe Turntable (touches zero active round pose history).
        internal void DrawWardrobeHero(double spinAngle, int tick, int headgearIndex, bool reduced)
        {
            if (disposed || !models.ContainsKey("Q")) return;
            int prevHeadgear = HeadgearIndex;
            int prevSlot0 = SlotHeadgears[0];
            HeadgearIndex = headgearIndex;
            SlotHeadgears[0] = headgearIndex;
            CharacterLights();
            try
            {
                contacts = 0;
                g.Push();
                g.RotateY(spinAngle);
                var pos = new V3(-.38, .01, .14);
                var dummyMotion = new Motion { Seat = -1, Yaw = Math.PI - .24, Wave = 0 };
                var rig = Joint.At(pos, Math.PI - .24);
                var pose = Solve(models["Q"][0], rig, tick, 7, dummyMotion, default(CartPose), -.04, reduced);
                pose.Slot = 0;
                Body(pose);
                for (int side = -1; side <= 1; side += 2)
                {
                    Arm(pose, side, default(CartPose));
                    Leg(pose, side);
                }
                g.Pop();
                DrawContacts();
            }
            finally
            {
                glPopAttrib();
                HeadgearIndex = prevHeadgear;
                SlotHeadgears[0] = prevSlot0;
            }
        }
    }
}
