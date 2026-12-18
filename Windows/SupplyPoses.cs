using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeCast
    {
        private void Pickup(PlanPoint p,int id,int tick,bool reduce)
        {
            int lod;
            double y=.96+(reduce?0:.065*Math.Sin(tick*.079+id));
            var pos=V3.At(p,y);
            if(!InView(pos,false,out lod)) return;
            var root=Joint.At(pos,g.Camera.Yaw+Math.PI);
            double scale=id==1||id==2||id==3 ? 1.65:1.75;
            double turn=id==1||id==2||id==3?1.06:.11;
            if(id==StampBook.Boss)
                root.Lean(-.55).Nod(1.19).Move(0,0,-.256).Size(2,2,2).Place(matrix,pan);
            else root.Turn(turn+(reduce?0:.32*Math.Sin(tick*.042))).Lean(-.13)
                .Size(scale,scale,scale).Place(matrix,id>=17?dossiers[id-17]:stock[id]);
            Shade(p.X,.022,p.Y,.49,.35,0x561e39,.37);
        }

        private void Supplies(ShowdownFrame world,PlayerBody[] players,int tick,int viewer,bool reduce)
        {
            int bit=1<<Math.Max(0,viewer);
            var d=world.Floor(activeFloor);
            var a=activeMap.Annex;
            if((d.WeaponMask&bit)==0) Pickup(a.Armory,(int)d.Weapon,tick,reduce);
            if((d.ItemMask&bit)==0) Pickup(a.Tool,6+(int)d.Item,tick,reduce);
            var kit=world.Kit(Math.Max(0,viewer));
            if(d.Prize(tick) && !kit.Has(StampBook.Boss)) Pickup(d.Boss.Position,StampBook.Boss,tick,reduce);
            if(d.Found)
            {
                int dept=StampBook.Department(d.Number);
                if(dept>=0)
                {
                    int file=17+dept;
                    if(!kit.Has(file)) Pickup(a.File,file,tick,reduce);
                }
                if((d.LockerMask&bit)==0) Pickup(a.Locker,3+(int)d.Wear,tick,reduce);
                if((d.SpareMask&bit)==0) Pickup(a.Spare,6+(int)d.Spare,tick,reduce);
            }
            if(d.Number==3 && d.Ready(tick))
            {
                var food=a.Feature(tick);
                Joint.At(V3.At(food,.73),g.Camera.Yaw+Math.PI).Place(matrix,runner);
                Shade(food.X,.02,food.Y,.56,.43,0x662437,.45);
            }
            for(int i=0;i<world.ShotCount;++i)
            {
                var ball=world.Shot(i);
                if(ball.Floor!=activeFloor) continue;
                int age=tick-ball.Born;
                double z=ball.Pie?1.32:1.34;
                var pos=V3.At(ball.Position,z);
                int lod;
                if(!InView(pos,false,out lod)) continue;
                if(ball.Laser) continue;
                var frame=Joint.At(pos,ball.Yaw);
                var dir=frame.Turn(age*(reduce?.08:.36));
                if(ball.Pie) dir.Nod(.49).Size(1.7,1.7,1.7).Place(matrix,dish);
                else if(ball.Weapon==Weapon.Pan)
                    dir.Nod(.34).Move(0,0,-.209).Size(1.38,1.38,1.38).Place(matrix,pan);
                else if(ball.Weapon==Weapon.Cannon)
                    frame.Nod(-Math.PI*.5).Turn(age*.16).Size(.77,.77,.77).Place(matrix,bosses[1,1].Stamp);
                else if(ball.Weapon==Weapon.Stapler)
                    frame.Size(ball.Stun?1.6:1.35,ball.Stun?1.6:1.35,ball.Stun?3.2:2.4).Place(matrix,pellet);
                else
                {
                    double size=ball.Weapon==Weapon.Shredder?.77:1.2;
                    dir.Nod(age*.18).Size(size,size,size).Place(matrix,stock[0]);
                }
            }
        }

        private void ArmedHand(StaffKit kit,Joint camera,double fov,double aspect,double bob,
            int tick,bool reduce,ref Joint hand,ref V3 elbow,ref double grip,ref double thumb)
        {
            double fire=kit.FiredAt>0?Math.Max(0,1-(tick-kit.FiredAt)/12.0):0;
            double jump=fire*fire*(reduce?.18:1);
            double reach=.53+(kit.Weapon==Weapon.Paper?.21:-.105)*jump+bob*.52;
            double forward=Math.Min(1,Math.Max(.64,fov));
            var aim=camera.Move(-reach*fov*(.528-jump*.10),
                -reach*fov/aspect*(.815-.165*jump)+bob*.72,reach);
            var weapon=aim.Move(0,.086*forward,0).Turn(.257+jump*.12).Nod(-.06-.28*jump);
            var size=forward*(kit.Weapon==Weapon.Paper?.88:.66)*Math.Min(1.0,1.87/aspect);
            if(kit.Weapon==Weapon.Pan)
            {
                if(kit.ReadyAt<=tick) weapon.Move(0,-.041,.014).Nod(-.67).Turn(-.096).Size(size,size,size).Place(matrix,pan);
            }
            else if(kit.Weapon!=Weapon.Paper || fire<.21)
                weapon.Size(size,size,size).Place(matrix,stock[(int)kit.Weapon]);
            hand=new Joint(aim.P,aim.X*(-1),aim.Z,aim.Y).Nod(.29+.18*jump).Lean(.17).Turn(.16);
            elbow=aim.Point(-.156,-.113,-.235);
            grip=.96;thumb=.92;
        }
    }
}
