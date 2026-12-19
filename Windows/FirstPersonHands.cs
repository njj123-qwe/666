using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Ring = CharacterMesh.Ring;
    using Mesh = Canvas3D.DrawList;

    public sealed partial class OfficeCast
    {
        private const int Glove=0xff8418, Jacket=0x118b86, Stripe=0xffebce;
        private sealed class GloveSet
        {
            public Mesh Sleeve, Gauntlet, Palm, ThumbBase, ThumbTip, Finger, Fingertip, UpperSleeve;
        }
        private readonly GloveSet[] gloveSets=new GloveSet[CareerBook.Skins.Length];
        internal int GloveSkinIndex;

        private void MakeGloves()
        {
            gloveSets[0]=BuildGloveSet(0);
        }

        private GloveSet ActiveGloves()
        {
            int idx=GloveSkinIndex>=0 && GloveSkinIndex<gloveSets.Length?GloveSkinIndex:0;
            if(gloveSets[idx]==null) gloveSets[idx]=BuildGloveSet(idx);
            return gloveSets[idx];
        }

        private GloveSet BuildGloveSet(int index)
        {
            var skin=CareerBook.Skins[index];
            bool classic=index==0;
            int glove=classic?Glove:skin.Primary;
            int gloveHi=classic?0xff9421:OfficeMesh.Mix(skin.Primary,0xffffff,.16);
            int gloveMid=classic?0xe9650b:OfficeMesh.Mix(skin.Primary,skin.Secondary,.42);
            int gloveDark=classic?0xc84812:skin.Secondary;
            int gloveTip=classic?0xf7740f:OfficeMesh.Mix(skin.Primary,skin.Secondary,.22);
            int knuckle=classic?0xff9a22:OfficeMesh.Mix(skin.Primary,0xffffff,.22);
            int patch=classic?0xe76513:skin.Secondary;
            int stitch=classic?0xffc64a:OfficeMesh.Mix(skin.Secondary,0xfff3c8,.55);
            int jacket=classic?Jacket:skin.Cuff;
            int cuffDeep=classic?0x075853:OfficeMesh.Mix(skin.Cuff,0x081018,.42);
            int cuffMid=classic?0x107270:OfficeMesh.Mix(skin.Cuff,0x081018,.18);
            int cuffRim=classic?0x139692:OfficeMesh.Mix(skin.Cuff,skin.Primary,.18);
            int stripe=classic?Stripe:OfficeMesh.Mix(skin.Primary,0xfff3dc,.62);

            // Forearm, measured from wrist to elbow. The little break between the cuff
            // and sleeve reveals the skin even when the wrist bends over the rail.
            Joint j=Joint.Identity;
            var set=new GloveSet();
            set.Gauntlet=Bake(false,m=>{
                m.Loft(j,gloveMid,14,.86,.54,new Ring(-.009,.055,.05),new Ring(0,.063,.056),
                    new Ring(.034,.061,.055),new Ring(.042,.056,.05));
                m.Loft(j,gloveHi,14,.86,.56,new Ring(-.005,.059,.053),new Ring(0,.065,.058),
                    new Ring(.028,.064,.057),new Ring(.034,.061,.055));
                m.Loft(j,gloveDark,14,.86,.38,new Ring(.032,.061,.055),new Ring(.034,.061,.055));
                m.Loft(j,0xffae79,12,.91,.7,new Ring(.018,.048,.043),new Ring(.118,.054,.05));
            });
            set.Sleeve=Bake(false,m=>{
                m.Loft(j,cuffDeep,14,.84,.42,new Ring(.21,.062,.06),new Ring(.29,.077,.075));
                m.Loft(j,cuffMid,14,.84,.42,new Ring(.214,.073,.071),new Ring(.239,.081,.078),
                    new Ring(.36,.085,.081),new Ring(.392,.078,.073));
                m.Loft(j,jacket,14,.86,.47,new Ring(.345,.08,.079),new Ring(.43,.079,.077),
                    new Ring(.66,.09,.087),new Ring(.82,.09,.091),new Ring(1.09,.076,.081));
                m.Loft(j,stripe,14,.86,.55,new Ring(.464,.082,.08),new Ring(.655,.092,.089));
                m.Loft(j,cuffRim,14,.86,.57,new Ring(.24,.082,.079),new Ring(.29,.083,.08));
            });
            // A free look across the rail reveals the elbow. Complete the coat
            // up to the shoulder so neither direction exposes the flat cuff end.
            set.UpperSleeve=Bake(false,m=>{
                m.Oval(j,jacket,.081,.082,.080,14);
                m.Loft(j,jacket,14,.86,.54,new Ring(-.024,.075,.075),
                    new Ring(.068,.081,.081),new Ring(.16,.096,.091),new Ring(.38,.112,.111));
            });
            // Local +Y along the wrist to the knuckles. The back is +Z.
            set.Palm=Bake(false,m=>{
                m.Loft(j,glove,12,.68,.52,new Ring(-.026,.039,.023),new Ring(.005,.051,.030),
                    new Ring(.061,.062,.034),new Ring(.093,.061,.032),new Ring(.112,.051,.023));
                m.Loft(j.Move(0,.061,.029),patch,10,.53,.42,
                    new Ring(-.033,.032,.002),new Ring(-.019,.044,.007),
                    new Ring(.019,.046,.006),new Ring(.028,.042,.001));
                m.Loft(j.Move(0,.061,.031),knuckle,10,.53,.42,
                    new Ring(-.029,.032,.002),new Ring(-.016,.040,.007),
                    new Ring(.016,.043,.006),new Ring(.025,.037,.001));
                for (int i=-2;i<=2;i++)
                    m.Rod(new V3(.011*i-.003,.046,.038),new V3(.011*i+.003,.046,.038),stitch,.0015,1,.8,6);
                m.Oval(j.Move(-.037,.041,-.015),gloveMid,.034,.046,.025);
            });
            set.ThumbBase=Bake(false,m=>m.Loft(j,glove,10,.75,.49,new Ring(-.017,.022,.023),
                new Ring(.009,.028,.027),new Ring(.044,.022,.023),new Ring(.048,.019,.020)));
            set.ThumbTip=Bake(false,m=>m.Loft(j,glove,10,.72,.44,new Ring(-.009,.019,.019),
                new Ring(.003,.022,.023),new Ring(.032,.021,.021),new Ring(.043,.014,.013)));
            set.Finger=Bake(false,m=>m.Loft(j,glove,8,.65,.38,new Ring(-.008,.013,.012),
                new Ring(.003,.016,.018),new Ring(.031,.015,.017),new Ring(.041,.013,.014)));
            set.Fingertip=Bake(false,m=>m.Loft(j,gloveTip,8,.64,.45,new Ring(-.006,.013,.016),
                new Ring(.019,.014,.016),new Ring(.033,.014,.015),new Ring(.041,.008,.01)));
            return set;
        }

        // Knuckles and thumb use separate hinge axes. The curled pose wraps around
        // a real 68 mm rail. x points to the little finger side of either hand.
        private void GlovedHand(Joint hand,double curl,double thumb,bool personal=true)
        {
            var set=personal?ActiveGloves():gloveSets[0];
            hand.Place(matrix,set.Palm);
            for (int i=0;i<4;i++)
            {
                double size=i==3?.82:i==1?1.06:1;
                double x=(i-1.5)*.0304;
                Joint knuckle=hand.Move(x,i==3?.083:.096,.002).Lean(-x*(1-curl)*4)
                    .Nod(-.12-.52*curl-.033*i).Size(.97,size,size);
                knuckle.Place(matrix,set.Finger);
                var middle=knuckle.Move(0,.035,0).Nod(-.22-.68*curl);
                middle.Place(matrix,set.Finger);
                middle.Move(0,.036,0).Nod(-.21-.69*curl).Place(matrix,set.Fingertip);
            }
            Joint baseJoint=hand.Move(-.047,.032,-.011).Lean(.85-.25*thumb).Nod(-.52-.82*thumb);
            baseJoint.Place(matrix,set.ThumbBase);
            baseJoint.Move(0,.043,0).Turn(.28).Lean(-.66*thumb).Nod(-.63*thumb).Place(matrix,set.ThumbTip);
        }

        private void Forearm(V3 wrist,V3 elbow,V3 front,double scale)
        {
            var set=ActiveGloves();
            var j=Joint.Bone(wrist,elbow,front);
            double length=(elbow-wrist).Length;
            j.Size(scale,Math.Max(scale,length*1.94),scale).Place(matrix,set.Gauntlet);
            j.Size(scale,length,scale).Place(matrix,set.Sleeve);
        }

        private void FirstPerson(CartPose pose,int slot,PlayerBody player,int tick,bool reduced,ShowdownFrame kit,bool busy)
        {
            var view=g.Camera;
            var camera=Joint.At(view.Eye,view.Yaw).Nod(-view.Pitch);
            var grip=Joint.At(pose.Handle,pose.Yaw);
            double fov=Math.Tan(view.Fov*Math.PI/360);
            double aspect=g.Width/(double)g.Height;
            var motionState=motion[7+slot];
            double approach=Smooth(1.63-(pose.Handle-view.Eye).Length)*motionState.Wheel;
            double show=motionState.Ready;
            double smoothTime=RenderTime>0?RenderTime:tick;
            double gait=motionState.Walk*(reduced?.16:1);
            double breathe=(reduced?.18:1)*Math.Sin(smoothTime*.057);
            // Organic high-refresh mouse-sway, figure-8 stride & jump/land hand lag!
            double swayX=(!reduced && Feel!=null)?Feel.HandSwayX:0;
            double swayY=(!reduced && Feel!=null)?(Feel.HandSwayY+Feel.HandJumpY):0;
            double walkBobX=(!reduced && Feel!=null)?Feel.HandBobX:0;
            double walkBobY=(!reduced && Feel!=null)?Feel.HandBobY:0;
            double stridePhase=(!reduced && Feel!=null)?Feel.StridePhase:motionState.Stride;
            for (int s=-1;s<=1;s+=2)
            {
                Joint hand;
                V3 elbow;
                double curl=.32,thumb=.24;
                if (pose.Driving && approach>.97)
                {
                    var p=pose.Grip(.22*s);
                    hand=new Joint(p,grip.X*(-s),grip.Z,grip.Y).Move(.009,-.071,.041).Lean(.114);
                    // The hand remains bound to its true rail. As the torso
                    // twists, the near elbow tucks down and the shoulder turns.
                    double side=Smooth((s*Angle(view.Yaw-pose.Yaw)-.36)/.78);
                    elbow=grip.Point(-s*(.383-.067*side),.012-.203*side,-.30+.038*side);
                    V3 shoulder=camera.Point(-s*.185,-.19,-.015);
                    Joint.Bone(elbow,shoulder,camera.Y).Size(.92,(shoulder-elbow).Length/.38,.92)
                        .Place(matrix,ActiveGloves().UpperSleeve);
                    curl=thumb=1;
                }
                else
                {
                    double offer=(s==1?1:.27)*show;
                    double bob=.019*s*gait*Math.Sin(stridePhase)+breathe*.004;
                    double distance=.54+.074*offer+bob;
                    V3 p=camera.Point(-s*(.631-.171*offer)*distance*fov+swayX+walkBobX,
                        -(.93-.161*offer)*distance*fov/aspect+bob*.67+swayY+walkBobY,distance);
                    if(s<0 && kit!=null && CollectorLevel>0 && !busy)
                        p=p+(camera.Y*.047-camera.X*(.076*fov))*(1-approach);
                    bool tug=s==1 && motionState.Tug>approach;
                    double amount=tug?motionState.Tug:approach;
                    var target=Joint.At(view.Eye,player.Yaw);
                    V3 palmTarget;
                    // The hand keeps its follow-through for a few ticks after
                    // release. Do not query or retain the former passenger.
                    if (tug)
                        palmTarget=motionState.Passenger>=0?GrabCenter(poses[motionState.Passenger]):
                            target.Point(-.214,-.312,.723);
                    else
                    {
                        palmTarget=pose.Grip(s*.22);
                        if (!pose.Driving && amount>.001)
                            palmTarget+=target.Y*(HandProjection.GripHeight((int)Math.Round(view.Fov),aspect)-
                                HandProjection.OriginalHeight);
                    }
                    var desired=palmTarget-target.Z*.084+target.Y*.044;
                    var delta=desired-view.Eye;
                    if (delta.Length>.81) desired=view.Eye+Joint.Unit(delta)*.81;
                    if (tug && delta.Length<.40) amount*=Smooth((delta.Length-.18)/.22);
                    var wrist=Mix(p,desired,amount);
                    var axis=Joint.Unit(Mix(camera.Z,target.Z,amount));
                    hand=new Joint(wrist,camera.X*(-s),axis,Joint.Unit(Mix(camera.Y,target.Y,amount)))
                        .Lean(.32-.21*amount).Nod(.15-.12*amount).Turn(.41-.53*amount);
                    elbow=Mix(p+camera.X*(-s*.16)-camera.Y*.019-camera.Z*.21,
                        target.Point(-s*.378,-.354,.17),amount);
                    curl=Mix(.32-.27*offer,.97,amount);
                    thumb=Mix(.24-.16*offer,.88,amount);
                    // Finish the push, then let the fingers relax. The spare
                    // hand comes up under a real catch; the right hand stays
                    // attached to the passenger solved above.
                    double send=motionState.Send*(s>0?1:.64);
                    double catchHand=s<0?motionState.Receive:0;
                    double reach=(send+catchHand)*(reduced?.65:1);
                    if(reach>0)
                    {
                        var outstretched=camera.Point(-s*(.278+.027*send),
                            -(.277-.086*catchHand)*fov/.92,.748);
                        hand.P=Mix(hand.P,outstretched,reach);
                        hand=hand.Nod(-reach*.34).Lean(.32*send);
                        elbow=Mix(elbow,camera.Point(-s*.413,-.306,.32),reach);
                        curl=Mix(curl,.09+.49*catchHand,reach);
                        thumb=Mix(thumb,.05+.39*catchHand,reach);
                    }
                }
                if(s==1 && kit!=null && !busy && !pose.Driving && motionState.Tug<.08 &&
                    motionState.Send<.12 && motionState.Receive<.12)
                    ArmedHand(kit.Kit(slot),camera,fov,aspect,.011*gait*Math.Sin(stridePhase)+breathe*.003,
                        smoothTime,swayX+walkBobX,swayY+walkBobY,reduced,ref hand,ref elbow,ref curl,ref thumb);
                if(s==-1 && kit!=null && !busy && !pose.Driving)
                {
                    var leftItem=kit.Kit(slot).Item;
                    bool holdChaos=leftItem==Supply.Microwave || leftItem==Supply.CoffeeSpill || leftItem==Supply.Grapple;
                    if(holdChaos && motionState.Receive<.12)
                    {
                        // Naturally cradled lower-left grip with smooth spring sway & walk bob!
                        var lPos=camera.Move(.44*fov+swayX*.85-walkBobX*.7,
                            -.42*fov/aspect+.009*Math.Sin(smoothTime*.09)+swayY*.85+walkBobY,.58);
                        hand=new Joint(lPos.P,camera.X,camera.Z,camera.Y).Nod(.34+swayY*1.6).Lean(-.24-swayX*2.2).Turn(-.18);
                        elbow=lPos.Point(.16,-.16,-.24);
                        curl=.84; thumb=.78;
                        var propJoint=lPos.Move(-.01,.048,.038).Turn(-.26+(reduced?0:Math.Sin(smoothTime*.12)*.05)+swayX*2.0).Nod(-.08+swayY*1.8);
                        if(leftItem==Supply.Microwave)
                            propJoint.Move(0,.006,.012).Turn(Math.PI-.30).Size(.46,.46,.46).Place(matrix,handMicrowave);
                        else if(leftItem==Supply.CoffeeSpill)
                            propJoint.Move(0,.018,.015).Size(.82,.82,.82).Place(matrix,handCoffee);
                        else
                            propJoint.Move(0,.012,.035).Size(.84,.84,.84).Place(matrix,handGrapple);
                    }
                    else if(CollectorLevel>0)
                        hand=hand.Nod(.54*(1-approach)*(1-motionState.Receive));
                }
                GlovedHand(hand.Size(.86,.87,.91),curl,thumb);
                if(s==-1 && kit!=null && CollectorLevel>0)
                    hand.Size(.86,.87,.91).Move(0,.061,.04).Place(matrix,medals[CollectorLevel]);
                Forearm(hand.P,elbow,hand.Z,.86);
            }
        }
    }
}
