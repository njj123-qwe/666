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
            if(!world.SliceMode)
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
            }
            for(int i=0;i<world.ShotCount;++i)
            {
                var ball=world.Shot(i);
                if(ball.Floor!=activeFloor) continue;
                double age=(RenderTime>0?RenderTime:tick)-ball.Born;
                double z=ball.Pie?1.32:1.34;
                var smoothPos=ball.Position+PlanPoint.Forward(ball.Yaw)*(ball.Speed*RenderAlpha/50.0);
                var pos=V3.At(smoothPos,z);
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
            double smoothTick,double swayX,double swayY,bool reduce,ref Joint hand,ref V3 elbow,ref double grip,ref double thumb)
        {
            double shotAge=kit.FiredAt>0?smoothTick-kit.FiredAt:999;
            double fire=shotAge>=0 && shotAge<12.0?1.0-shotAge/12.0:0;
            double jump=fire*fire*(reduce?.18:1);
            // Weapon-specific kickback, barrel climb & swing arc for crisp tactile differentiation!
            double pushBack=kit.Weapon==Weapon.Paper?.25:kit.Weapon==Weapon.Cannon?-.21:
                kit.Weapon==Weapon.Shredder?-.12:kit.Weapon==Weapon.Stapler?-.08:kit.Weapon==Weapon.Pan?.16:-.10;
            double barrelKick=kit.Weapon==Weapon.Cannon?-.48:kit.Weapon==Weapon.Shredder?-.32:
                kit.Weapon==Weapon.Pan?-.62:kit.Weapon==Weapon.Paper?.38:-.22;
            double rollKick=kit.Weapon==Weapon.Pan?.65:kit.Weapon==Weapon.Shredder?(Math.Sin(smoothTick*2.4)>=0?.18:-.18):
                kit.Weapon==Weapon.Paper?-.24:.08;
            double reach=.53+pushBack*jump+bob*.52;
            double forward=Math.Min(1,Math.Max(.64,fov));
            var aim=camera.Move(-reach*fov*(.545-jump*.10)+swayX,
                -reach*fov/aspect*(.855-.165*jump)+bob*.72+swayY,reach);
            var weapon=aim.Move(0,.072*forward,0).Turn(.24+jump*.16+swayX*2.4).Nod(-.05+barrelKick*jump+swayY*2.0).Lean(rollKick*jump-swayX*2.2);
            var size=forward*(kit.Weapon==Weapon.Paper?.62:.66)*Math.Min(1.0,1.87/aspect);
            if(kit.Weapon==Weapon.Pan)
            {
                if(kit.ReadyAt<=smoothTick) weapon.Move(0,-.041,.014).Nod(-.67).Turn(-.096).Size(size,size,size).Place(matrix,pan);
            }
            else if(kit.Weapon!=Weapon.Paper || fire<.21)
                weapon.Size(size,size,size).Place(matrix,stock[(int)kit.Weapon]);
            // Additive 3D Muzzle Flash Star + Flying Sparks / Paper Confetti right at barrel tip!
            if(!reduce && shotAge>=0 && shotAge<=3.5)
            {
                double mf=1.0-shotAge/4.0;
                var tip=weapon.Point(0,.03,.24*size);
                int flashCol=kit.Weapon==Weapon.Stapler?0x63f5ff:kit.Weapon==Weapon.Cannon?0xff7a28:
                    kit.Weapon==Weapon.Shredder?0xf472b6:0xffe966;
                GL.glBlendFunc(0x0302,1);
                double r=.10*mf*(kit.Weapon==Weapon.Cannon?1.75:1.15);
                var rx=camera.X*r; var ry=camera.Y*r;
                g.Quad(tip-rx-ry,tip+rx-ry,tip+rx+ry,tip-rx+ry,flashCol,.88*mf);
                var dx=(camera.X+camera.Y)*(r*.82); var dy=(camera.X-camera.Y)*(r*.82);
                g.Quad(tip-dx,tip-dy,tip+dx,tip+dy,0xffffff,.92*mf);
                for(int sp=0;sp<4;++sp)
                {
                    double ang=sp*1.57+shotAge*.9+smoothTick*.3;
                    var spPos=tip+camera.X*(Math.Cos(ang)*(.08+shotAge*.05))+camera.Y*(Math.Sin(ang)*(.08+shotAge*.05))+camera.Z*(shotAge*.07);
                    var s2=camera.X*.018; var t2=camera.Y*.018;
                    g.Quad(spPos-s2-t2,spPos+s2-t2,spPos+s2+t2,spPos-s2+t2,sp%2==0?flashCol:0xffffff,.85*mf);
                }
                GL.glBlendFunc(0x0302,0x0303);
            }
            hand=new Joint(aim.P,aim.X*(-1),aim.Z,aim.Y).Nod(.29+.18*jump+swayY*1.6).Lean(.17+rollKick*.35*jump-swayX*2.0).Turn(.16+swayX*1.8);
            elbow=aim.Point(-.156,-.113,-.235);
            grip=.96;thumb=.92;
        }
    }
}
