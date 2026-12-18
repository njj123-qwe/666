using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    using Mesh=Canvas3D.DrawList;
    public sealed partial class OfficeCast
    {
        private readonly RivalCostume[,] bosses=new RivalCostume[9,2];
        private readonly RivalCostume[,] archetypes=new RivalCostume[6,2];
        private static readonly Role[] RivalRoles={
            Role.Snitch,Role.Boss,Role.Credit,Role.Flatter,Role.Blame,Role.Meeting,Role.Monitor,Role.Overtime,Role.Director
        };
        private static int RoleSlot(Role job)
        {
            for(int i=0;i<RivalRoles.Length;++i)
                if(RivalRoles[i]==job) return i;
            return -1;
        }
        private void StaffWardrobe()
        {
            for(int i=0;i<RivalRoles.Length;++i)
            for(int j=0;j<2;++j) bosses[i,j]=new RivalCostume(RivalRoles[i],j==1,Bake);
            for(int k=1;k<6;++k)
            for(int j=0;j<2;++j) archetypes[k,j]=new RivalCostume(Role.Boss,j==1,Bake,(BossKind)k);
            ModelSupplies();
            MakeQuirks();
        }

        private void ShowdownFigures(PlayerBody[] players,ShowdownFrame world,int tick,int viewer,bool reduced)
        {
            var room=world.Floor(activeFloor);
            Rival(room.Snitch,Role.Snitch,tick,reduced,false,BossKind.Classic);
            Rival(room.Boss,Role.Boss,tick,reduced,room.Applause(tick),room.BossArchetype);
            Rival(room.Left.Body,room.Left.Role,tick,reduced,room.Left.Working(tick),BossKind.Classic);
            Rival(room.Right.Body,room.Right.Role,tick,reduced,room.Right.Working(tick),BossKind.Classic);
            if(world.DirectorFloor==activeFloor)
                Rival(world.Director,Role.Director,tick,reduced,world.Director.Attack!=Strike.Waiting,BossKind.Classic);
            if(room.Boss.Impact>0 && room.Boss.Impact==room.Boss.WindUp+Manager.Duration(Strike.Seal) &&
                tick-room.Boss.Impact<26)
            {
                double d=(tick-room.Boss.Impact)/26.0;
                var stamp=Joint.From(V3.At(room.Boss.Aim,.51+1.6*d*d));
                double size=(room.BossArchetype==BossKind.CeoMech?3.1:2.4)*(1-d*d);
                var stampModel=room.BossArchetype!=BossKind.Classic && archetypes[(int)room.BossArchetype,0]!=null
                    ? archetypes[(int)room.BossArchetype,0] : bosses[1,0];
                stamp.Turn(.28).Size(size,size,size).Place(matrix,stampModel.Stamp);
            }
            Supplies(world,players,tick,viewer,reduced);
        }

        private void Rival(Manager f,Role job,int tick,bool reduce,bool active,BossKind archetype)
        {
            if(f.Maximum==0 || (!f.Alive && (reduce || tick-f.OutAt>=48))) return;
            var at=V3.At(f.Position,0);
            int lod;
            if(!InView(at,false,out lod)) return;
            if(job==Role.None) return;
            bool director=job==Role.Director;
            bool boss=job==Role.Boss || director;
            bool mech=job==Role.Boss && archetype==BossKind.CeoMech;
            int id=RoleSlot(job);
            if(id<0) return;
            var model=(job==Role.Boss && archetype!=BossKind.Classic && (int)archetype<archetypes.GetLength(0))
                ? archetypes[(int)archetype,lod] : bosses[id,lod];
            if(model==null) return;
            bool running=job==Role.Overtime;
            bool clap=job==Role.Flatter;
            double strength=reduce?.25:1;
            double outTime=f.Alive?0:(tick-f.OutAt)/48.0;
            double fade=1-Smooth(outTime);
            double hit=f.HitAt==0?0:Math.Max(0,1-(tick-f.HitAt)/12.0);
            double scale=(mech?1.56:director?1.24:boss?1.18:job==Role.Credit?.95:job==Role.Meeting?1.014:job==Role.Flatter?.82:.87)*fade;
            double girth=mech?1.22:director?.96:boss?1.04:job==Role.Blame?1.12:job==Role.Monitor?.99:running?.71:.8;
            double p=tick*(boss?.185:running && active?.447:.214);
            bool sleep=f.Stunned>tick;
            bool warning=f.Attack!=Strike.Waiting;
            double t=warning?Math.Min(1,(tick-f.WindUp)/(double)Manager.Duration(f.Attack)):0;
            double back=f.Impact!=0?Math.Max(0,1-(tick-f.Impact)/18.0):0;
            double build=active?1:Smooth(Math.Min(1,t*3.1));
            double step=f.Walking?Math.Sin(p):0;
            double bob=(Math.Abs(step)*.047+Math.Sin(tick*.086)*.012)*strength;
            double squash=(hit*.119+build*.046)*strength;
            var rig=Joint.At(at+new V3(0,outTime*.95,0),f.Yaw)
                .Turn(7.5*outTime).Size(scale*(1+squash*.75),scale*(1-squash),scale*(1+squash*.75));
            var chest=rig.Move(0,.728+bob-(sleep?.065:0)-(running && warning?.197*build:0),0)
                .Nod((boss?-.043:.064)+(running?build*.41:0)+(sleep?.264:0)-hit*.25*strength+back*.093)
                .Lean((step*.038+hit*.105)*strength).Turn(step*.055);
            var torso=chest.Size(girth,1,1);
            torso.Place(matrix,model.Jacket);
            torso.Move(0,.519,.24).Nod(.04+.17*Math.Abs(step)+build*.091)
                .Lean(step*.205+hit*.20).Place(matrix,model.Tie);
            var head=chest.Move(0,.878,.035+(sleep?.09:0))
                .Nod((sleep?.39:boss?.084:-.075)+.045*Math.Sin(p*2)*strength*(f.Walking?1:.2)-hit*.38*strength)
                .Lean(sleep?.345:(boss?-.066:.086)+Math.Sin(tick*.047)*strength*.035);
            head= head.Size(boss?1.05:1.04,1.015,1.06);
            head.Place(matrix,model.Head);
            if(!mech) head.Place(matrix,sleep?model.Doze:hit>0 || !f.Alive?model.Surprise:model.Frown);
            Shade(at.X,.012,at.Z,(mech?1.05:boss?.69:.47)*fade,(mech?.78:boss?.49:.34)*fade,mech?0x5c1118:0x481330,.56);
            for(int side=-1;side<=1;side+=2)
            {
                double kick=step*side, offset=f.Walking?Math.Max(0,Math.Cos(p)*side):0;
                var hip=chest.Point(side*.147*girth,.018,0);
                var foot=rig.Move(.182*side*girth,offset*.13,.02+kick*.227).Turn(side*.12).Nod(-offset*.24);
                foot.Size(girth,1,1).Place(matrix,model.Shoe);
                var ankle=foot.Point(0,.137,-.017);
                var knee=Mix(hip,ankle,.5)+rig.Z*(.085+offset*.103)+rig.X*(side*.021);
                Segment(model.Thigh,hip,knee,rig.Z,scale*girth);
                Segment(model.Shin,knee,ankle,rig.Z,scale*girth);
                Shade(foot.P.X,.013,foot.P.Z,.148*scale,.211*scale,0x491727,.45*(1-offset));

                bool show= director ? (f.Attack==Strike.Audit || (side>0 && f.Attack==Strike.Laser)) :
                    boss ? (side<0 ? f.Attack==Strike.Pie:f.Attack==Strike.Seal) : side<0 || clap;
                double up=show ? build : 0;
                var shoulder=chest.Point(.344*side*girth,.503,0);
                var elbow=chest.Point((.474+up*.067)*side*girth,.22+up*(boss?.41:.174),.026-step*side*.051);
                double hold=boss?.354:side<0?.435:.285;
                double y=(side<0?.344:.227)+up*(boss?.60:.49)-(sleep?.18:0)+back*.04;
                double spread=.438-.052*up;
                if(clap && (warning || active))
                {
                    spread=.27+.122*(reduce?0:Math.Cos(tick*.57));
                    y=.52+build*.11;
                    hold=.512;
                }
                if(running) { hold=.311-step*side*.223; y=.243+side*step*.142; }
                var palm=chest.Move(spread*side*girth,y,hold+back*.222+.023*step*side);
                Segment(model.UpperArm,shoulder,elbow,rig.Z,scale*girth);
                Segment(model.Cuff,elbow,palm.P,rig.Y,scale*girth);
                palm.Turn(.087*side).Place(matrix,model.Hand);
                if(director && side<0)
                    palm.Move(0,.14,.06).Nod(.22).Turn(reduce?0:Math.Sin(tick*.06)*.12).Place(matrix,model.Pie);
                else if(director)
                    palm.Move(0,.04,.08).Nod(.12+.22*up).Place(matrix,model.Stamp);
                else if(boss && side<0)
                    palm.Move(0,.111,0).Nod(.332+.37*up).Turn(tick*.023).Place(matrix,model.Pie);
                else if (boss)
                    palm.Move(0,-.078,.005).Lean(.14+.24*up).Place(matrix,model.Stamp);
                else if (clap)
                    palm.Lean(-.13*side).Place(matrix,side<0?model.Phone:model.Clipboard);
                else if (side<0)
                    palm.Move(0,.139,.04).Nod(.14-.23*up).Lean(-.17+.18*up).Place(matrix,model.Phone);
                else palm.Move(-.021,.096,.061).Nod(-.15).Lean(.28).Place(matrix,model.Clipboard);
            }
        }
    }
}
