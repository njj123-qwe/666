using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Mesh = Canvas3D.DrawList;
    using Ring = CharacterMesh.Ring;

    public sealed partial class OfficeCast
    {
        private Mesh receiver, signals, openHand, sling;

        private static void CrewColors(CharacterMesh m,int slot)
        {
            int color=new[] {0xff852b,0x459bf4,0xff6497,0xb5e74b}[slot];
            var j=Joint.Identity;
            // Each helper has a different ribbon tied above the nape, visible
            // from across the room even with their back to the camera.
            m.Loft(j.Move(0,.015,-.034),color,24,.57,.45,new Ring(.082,.266,.242),
                new Ring(.097,.264,.248),new Ring(.133,.246,.237),new Ring(.143,.23,.228));
            var knot=j.Move(slot%2==0?-.112:.112,.142,-.239).Lean(slot%2==0?.33:-.33);
            m.Oval(knot,color,.045,.045,.039);
            for (int s=-1;s<=1;s+=2)
            {
                var tie=knot.Lean(s*.54);
                m.SoftBox(tie.Move(.067*s,.023,-.010),color,.091,.073,.048,.012);
                m.SoftBox(tie.Move(-.037*s,-.096,-.052),color,.048,.176,.025,.007);
            }
            m.SoftBox(j.Move(.174,.132,.122).Turn(.47).Lean(.60),color,.081,.037,.021,.005);
        }

        private void MakePhone()
        {
            var j=Joint.Identity;
            sling=Bake(false,m=>{
                m.SoftBox(j.Move(0,-.157,.020),0x554046,.249,.063,.071,.011);
                m.SoftBox(j.Move(0,-.138,.055),0x825448,.244,.011,.009,.003);
                m.Sweep(0x563539,j.Z,new[] {new V3(-.120,-.15,.025),new V3(-.119,.061,.041),
                    new V3(-.111,.174,.031),new V3(-.052,.228,-.11),new V3(-.027,.190,-.229)},
                    new[] {.014,.014,.014,.017,.017},.41,.57);
            });
            receiver=Bake(false,m=>{
                m.SoftBox(j,0xb92335,.123,.216,.039,.017);
                m.SoftBox(j.Move(0,.004,.005),0xff3439,.119,.207,.04,.013);
                m.SoftBox(j.Move(-.035,.059,.028),0x6a202a,.032,.066,.007,.004);
                for (int i=0;i<2;i++)
                    m.Oval(j.Move(-.035,.043+.032*i,.032),0x21232a,.012,.012,.005,8);
                m.SoftBox(j.Move(0,0,-.021),0xff6961,.106,.183,.007,.005);
                m.Oval(j.Move(0,.012,.026),0xffd89e,.021,.021,.004);
            });
            signals=Bake(false,m=>{
                for (int s=-1;s<=1;s+=2)
                for (int k=0;k<2;k++)
                {
                    double x=.08+k*.035;
                    m.Sweep(k==0?0xffeb9c:0xff3120,j.Z,new[] {new V3(s*x,.124,0),new V3(s*(x+.023),.095,0),
                        new V3(s*(x+.024),.063,0),new V3(s*x,.038,0)},new[] {.006,.009,.009,.006},.63);
                }
            });
            openHand=Bake(false,m=>{
                m.Oval(j.Move(0,.041,0),0xffb779,.058,.068,.036);
                for (int i=-1;i<=2;i++)
                {
                    var fingerJoint=j.Move((i-.5)*.026,.080,0).Lean((.5-i)*.134);
                    m.Oval(fingerJoint.Move(0,.025,0),0xffb779,.015,i==2?.036:.05,.018,8);
                }
                m.Oval(j.Move(-.053,.052,.007).Lean(.71),0xffb779,.021,.046,.023,8);
            });
        }

        // Two-bone solve. A guide point on the outside of the elbow selects
        // the natural bend plane, including when a hand crosses the chest.
        private static V3 Elbow(V3 shoulder,V3 wrist,V3 guide,double reach)
        {
            var d=wrist-shoulder;
            double length=d.Length;
            V3 axis=Joint.Unit(d),centre=shoulder+d*.51;
            V3 pole=guide-centre;
            double bend=Math.Sqrt(Math.Max(.0005,reach*reach-length*length*.25));
            return centre+Joint.Unit(pole-axis*Joint.Dot(axis,pole))*Math.Min(.224,bend);
        }

        private V3 GrabCenter(Pose passenger)
        {
            int owner=passenger.Move.Owner;
            var carrier=Joint.At(V3.At(marks[owner+7],0),motion[owner+7].Yaw);
            var grip=carrier.Point(-.214,1.238+.011*passenger.Idle,.723);
            var shoulder=passenger.Torso.Point(.198*passenger.ScaleX,.375,.018);
            var delta=grip-shoulder;
            return shoulder+Joint.Unit(delta)*Math.Min(.493,delta.Length);
        }

        private void Arm(Pose a,int s,CartPose cart)
        {
            var m=a.Model;
            var t=a.Torso;
            var move=a.Move;
            bool hug=m.Laptop && s<0;
            double reach=s>0?move.Tug:0;
            double phone=s<0?move.Phone:0;
            double wave=s<0 && !m.Laptop?Math.Max(move.Wave,move.Free):0;
            if (m.Laptop && s>0 && move.Owner<0) wave=move.Free;
            if (move.Seat>=0 && move.Free>0) wave=(move.Seat==0?s<0:s>0)?move.Free:0;
            // Stamping can still lose to a call. Keep the occupied hand and
            // receiver together until it is lowered, even during a farewell.
            bool holdingPhone=phone>.12;
            if (holdingPhone) wave=0;
            double save=(move.Seat==1?s<0:s>0)?move.Catch:0;
            double running=move.Running;
            double seat=Math.Max(move.Sit,move.Chair.Weight);
            V3 shoulder=t.Point(s*.198*a.ScaleX,.33*a.ScaleY+reach*.056+wave*.034+save*.096,.022*reach);
            V3 elbow=t.Point(s*.287*a.ScaleX,.086,.018);
            V3 wrist=t.Point(s*.318*a.ScaleX,-.112,.106);
            if (m.Broad)
            {
                elbow=t.Point(s*.352,.131,.169);
                wrist=t.Point(s*.092,.133+s*.042,.298);
            }
            if (m.Id=="D" && s<0)
            {
                elbow=t.Point(-.337,.176,.022);
                wrist=t.Point(-.216,.094,.084);
            }
            if (hug)
            {
                elbow=t.Point(-.328,.092+.049*seat,.174);
                wrist=t.Point(-.152,.073+.11*seat,.300);
            }
            else
            {
                double stroll=move.Walk*(1-seat);
                V3 runningWrist=t.Point(s*.198,.206+s*.111*a.Swing,.19+s*.17*a.Swing);
                wrist=Mix(wrist,t.Point(.276*s,-.080,.006+s*a.Swing*.18),stroll*.76);
                wrist=Mix(wrist,runningWrist,running);
                elbow=Mix(elbow,t.Point(s*.28,.14,-.034+s*a.Swing*.16),stroll);
                if (!m.Broad)
                {
                    elbow=Mix(elbow,t.Point(s*.273,.123,.128),move.Sit);
                    wrist=Mix(wrist,t.Point(s*.146,.097,.285),move.Sit);
                    elbow=Mix(elbow,t.Point(s*.29*a.ScaleX,.153,.063),move.Chair.Weight);
                    wrist=Mix(wrist,t.Point(s*.158*a.ScaleX,.162+.025*s,.264),move.Chair.Weight);
                }
            }
            if (move.Owner>=0 && reach>0) wrist=Mix(wrist,GrabCenter(a)+t.Z*.028,reach);
            var phonePoint=t.Point(-.294,.456,.208);
            wrist=Mix(wrist,phonePoint,phone);
            wrist=Mix(wrist,t.Point(s*(.339+.089*Math.Sin(.39*a.Frame)*a.Detail),.684,.135),wave);
            V3 clutch=new V3();
            if (save>0)
            {
                // Both riders aim from their own shoulder at the same place.
                // The falling passenger lifts a fist. E closes around its wrist.
                var middle=Joint.At((cart.Seat(0)+cart.Seat(1))*.5,cart.Yaw);
                var clasp=middle.Point(.039,.937,-.172);
                clutch=m.Id=="E"?middle.X*(-s)+Joint.Up*.26:Joint.Up;
                var joint=clasp-clutch*.062;
                if (m.Id=="E") joint-=middle.Z*.079+Joint.Up*.031;
                wrist=Mix(wrist,joint,save);
            }
            if (move.Slip>0)
                wrist=Mix(wrist,t.Point(s*.541,.503,.178),move.Slip);
            double bend=Math.Max(Math.Max(phone,reach),Math.Max(wave,Math.Max(save,move.Slip)));
            var pole=t.Point(s*(.391-.18*save),.053+.149*save,.131+.244*save);
            elbow=Mix(elbow,Elbow(shoulder,wrist,pole,.257),bend);
            if (m.Crew)
            {
                PlayerArm(a,s,cart,shoulder,elbow,wrist);
                return;
            }
            Segment(m.Shirt,shoulder,elbow,t.Z,hug?a.Arm*.93:a.Arm);
            Segment(m.Forearm,elbow,wrist,t.Z,a.Arm);
            V3 direction=hug?t.X+t.Y*.28:m.Broad?t.X*(-s):t.Y*(-1);
            if (!hug) direction=Mix(direction,Joint.Unit(wrist-elbow),Math.Max(bend,Math.Max(running,seat*.88)));
            if (save>0) direction=Mix(direction,clutch,save);
            if (wave>.55 && save<.1)
            {
                var waving=t.Lean(-.26*Math.Sin(.39*a.Frame)*a.Detail);
                waving.P=wrist;
                waving.Size(s*a.Arm,a.Arm,a.Arm).Place(matrix,openHand);
            }
            else
            {
                if (holdingPhone)
                {
                    var device=Joint.From(wrist+t.Y*.111+t.Z*.01);
                    device.X=t.X; device.Y=t.Y; device.Z=t.Z;
                    var phonePose=device.Lean(-.24+.043*a.Detail*Math.Sin(a.Frame*.73)).Turn(.31);
                    phonePose.Place(matrix,receiver);
                    double pulse=1+.1*Math.Sin(a.Frame*.33)*a.Detail;
                    phonePose.Size(pulse,pulse,1).Place(matrix,signals);
                    direction=t.Y*.56+t.Z*.85;
                }
                var hand=Joint.Bone(wrist,wrist+direction,t.Z);
                double turn=hug || m.Broad?0:1.75*s*(1-bend);
                if (m.Id=="E") turn+=save*s*.84;
                hand.Turn(turn).Size(a.Arm,a.Arm,a.Arm).Place(matrix,m.Palm);
            }
        }

        private void PlayerArm(Pose a,int s,CartPose pose,V3 shoulder,V3 elbow,V3 wrist)
        {
            var t=a.Torso;
            var down=Joint.Unit(wrist-elbow);
            Joint hand=Joint.Bone(wrist,wrist+down,t.X*s).Size(-s,1,1);
            double curl=.42;
            if (a.Move.Wheel>.5)
            {
                var grip=Joint.At(pose.Grip(-s*.22),pose.Yaw);
                hand=new Joint(grip.P,grip.X*s,grip.Z,grip.Y).Move(.005,-.083,.04);
                curl=1;
            }
            if (a.Move.Passenger>=0 && s<0)
            {
                var point=GrabCenter(poses[a.Move.Passenger]);
                hand=new Joint(point,a.Rig.X*(-1),a.Rig.Z,a.Rig.Y).Move(0,-.091,.055);
                curl=.85;
            }
            double offer=s<0?a.Move.Send:Math.Max(a.Move.Send*.69,a.Move.Receive);
            if(offer>0)
            {
                var target=a.Rig.Point(s*.258,1.121,.502);
                var direction=Joint.Unit(Mix(down,a.Rig.Z+a.Rig.Y*.285,offer));
                var p=Mix(hand.P,target,offer);
                hand=Joint.Bone(p,p+direction,t.X*s).Size(-s,1,1);
                curl=Mix(curl,.068+.38*a.Move.Receive,offer);
            }
            if (curl>.5 || offer>0)
            {
                var delta=hand.P-shoulder;
                if (delta.Length>.65) hand.P=shoulder+Joint.Unit(delta)*.65;
                elbow=Elbow(shoulder,hand.P,t.Point(s*.44,.06,.113),.299);
            }
            Segment(a.Model.Shirt,shoulder,elbow,t.Z,a.Arm);
            Segment(a.Model.Forearm,elbow,hand.P,t.Z,a.Arm);
            GlovedHand(hand,curl,curl,false);
            Joint.Bone(hand.P,elbow,t.Z).Place(matrix,gloveSets[0].Gauntlet);
        }
    }
}
