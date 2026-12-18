using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private const int RackInk=0x1464b1,BoxInk=0x8946ac,ThreatInk=0xbd2941,SwitchInk=0x046652;
        private void SupplyPin(double x,double y,string label,int hue)
        {
            Box(x-11,y-11,22,22,White,7);
            Box(x-10,y-10,20,20,hue,6);
            Type(label,x,y,15,White);
        }

        private void GoldStar(double x,double y,double size)
        {
            Disk(x,y,size+1,Deep);
            for(int i=0;i<5;i++)
            {
                double a=(i*.4-.5)*Math.PI;
                Tri(x+size*Math.Cos(a),y+size*Math.Sin(a),
                    x+size*.7*Math.Cos(a+2.51),y+size*.7*Math.Sin(a+2.51),
                    x+size*.7*Math.Cos(a-2.51),y+size*.7*Math.Sin(a-2.51),Gold);
            }
        }

        private void SignAt(FloorMap map,double m,PlanPoint at,string label,int hue,int entry=-1)
        {
            double x,y;
            Place(at,map,m,out x,out y);
            SupplyPin(x,y,label,hue);
            if(entry>=0 && local!=null && (local.AlbumMask&(1<<entry))==0)
                GoldStar(x+9,y-9,7);
        }

        private void ExtraPins(FloorMap map,double m)
        {
            var room=fx.Showdown.Floor(player.Floor);
            int bit=1<<slot;
            var a=map.Annex;
            int dept=StampBook.Department(map.Number);
            if((room.WeaponMask&bit)==0) SignAt(map,m,a.Armory,"武",RackInk,StampBook.Gun(room.Weapon));
            if((room.ItemMask&bit)==0) SignAt(map,m,a.Tool,"物",BoxInk,6+(int)room.Item);
            var kit=fx.Showdown.Kit(slot);
            if(room.Prize(state.Tick) && !kit.Has(StampBook.Boss)) SignAt(map,m,room.Boss.Position,"锅",0xb35b0b,StampBook.Boss);
            if(room.Found)
            {
                if(dept>=0 && !kit.Has(17+dept)) SignAt(map,m,a.File,"档",0xb35b0b,17+dept);
                if((room.LockerMask&bit)==0) SignAt(map,m,a.Locker,"装",BoxInk,3+(int)room.Wear);
                if((room.SpareMask&bit)==0) SignAt(map,m,a.Spare,"物",BoxInk,6+(int)room.Spare);
            }
            SignAt(map,m,a.Vending,"店",0xc97b10);
            if(!room.Approved) SignAt(map,m,a.Form,"假",0xb26012);
            else SignAt(map,m,a.SideDoor,"门",SwitchInk);
            if(a.Rail!=null && room.Approved) SignAt(map,m,a.Rail.Start,"轨",0x068066);
            for(int j=2;j<4;++j)
                if(room.Actor(j).Alive) SignAt(map,m,room.Actor(j).Position,OfficeComedy.Name(room.Job(j)).Substring(0,1),ThreatInk);
            if(room.Snitch.Alive) SignAt(map,m,room.Snitch.Position,"密",ThreatInk,StampBook.Snitch);
            if(room.Boss.Alive) SignAt(map,m,room.Boss.Position,"总",ThreatInk);
            if(fx.Showdown.DirectorFloor==player.Floor && fx.Showdown.Director.Alive)
                SignAt(map,m,fx.Showdown.Director.Position,"监",0xd62463);
            if(map.Number==28)
                SignAt(map,m,a.Chute,"滑",room.Ready(state.Tick)?0x0f8fa8:0x727d7b);
            else
                SignAt(map,m,a.Feature(state.Tick),"机",room.Ready(state.Tick)?SwitchInk:0x727d7b,
                    dept>=0?11+dept:-1);
        }

        private void CoverAnnex(FloorMap map,double m)
        {
            if(fx.Showdown.Floor(player.Floor).Found) return;
            for(int side=-1;side<=1;side+=2)
            {
                double x=12+side*18;
                if(player.Position.DistanceTo(new PlanPoint(x,32))<8 && Math.Abs(x-map.Annex.HiddenDoor.X)>1) continue;
                Box((x-5.94)*m,27.92*m,11.88*m,8.06*m,0xcab994);
                for(int i=-3;i<=3;++i)
                    Stroke((x+i*1.35-1)*m,35*m,(x+i*1.35+1)*m,29*m,m*.53,0xab9d80,.4);
                Disk(x*m,31.7*m,12,Deep);
                Type("?",x*m,31.7*m,18,Gold);
            }
        }

        private void RailRoute(FloorMap map,double m)
        {
            if(!map.SideOpen || map.Annex.Rail==null) return;
            var here=map.Annex.Rail.Path;
            for(int i=1;i<here.Count;++i)
            {
                var a=here[i-1];var b=here[i];
                Stroke(a.X*m,a.Y*m,b.X*m,b.Y*m,5,0x126052);
                Stroke(a.X*m,a.Y*m,b.X*m,b.Y*m,2,Green);
            }
        }

        private void CastList(FloorMap map,double left,double right,double y,double h)
        {
            // Keep a gap around the reticle, even at 4:3 and minimum HUD scale.
            double width=Math.Min(287,right-left);
            double x=(left+right-width)*.5;
            double mid=x+width*.5;
            double tile=Math.Min(188,Math.Min(h*.5-29,H*.5-y-28));
            double end=y+h-tile;
            if(tile<104) return;
            var d=fx.Showdown.Floor(player.Floor);
            Plate(x,y,width,tile,Deep,16,.96);
            Type("本层同事",mid,y+tile*.13,18,Gold,limit:width-24);
            int k=0;
            for(int i=0;i<state.Total;++i)
            {
                var p=Rider(i);
                if(p.Floor!=player.Floor || p.Id==null || !p.Active) continue;
                double cy=y+tile*((k++==0?.337:.724));
                Type(PlayHints.NameOf(p.Id)+"  ·  "+OfficeComedy.Nick(p.Trait),mid,cy,17,White,limit:width-15);
                Type(OfficeComedy.Habit(p.Trait),mid,cy+tile*.146,15,0xc0e0e0,limit:width-15);
            }
            if(k==0) Type("本层都下班了",mid,y+tile*.414,17,Green);
            if(k<2)
            {
                string form=d.Approved?map.Number==23?"轨  ·  摄影滑轨":"门  ·  暗室近路":"假  ·  全员请假单";
                string help=d.Approved?map.Number==23?"拖人到起点按 E 同乘":"已开侧门，进去拿装备":
                    d.Boss.OutAt>0?"扔黄金甩锅敲开关":"站定，红圈一锁就跑";
                Type(form,mid,y+tile*.724,17,Green,limit:width-14);
                Type(help,mid,y+tile*.87,15,Paper,limit:width-13);
            }
            Plate(x,end,width,tile,Deep,16,.96);
            Type("当心这两位",mid,end+tile*.13,18,Coral,limit:width-16);
            for(int j=2;j<4;++j)
            {
                var job=d.Job(j);
                bool up=d.Actor(j).Alive;
                double cy=end+tile*(j==2?.337:.724);
                Type(OfficeComedy.Name(job),mid,cy,18,up?RivalCostume.Accent[(int)job]:0x91a9ad,limit:width-15);
                Type(up?OfficeComedy.Tip(job):"已溜走",mid,cy+tile*.146,15,Paper,limit:width-14);
            }
        }

        private void SupplyLegend(FloorMap map)
        {
            double w=Math.Min(Mid-Left-140,397);
            double y=H-Top-45;
            Plate(Left,y,w,42,Deep,13,.96);
            var room=fx.Showdown.Floor(player.Floor);
            double u=w/4;
            for(int i=0;i<4;i++)
            {
                double x=Left+u*(i+.22);
                SupplyPin(x,y+21,i==0?"武":i==1?"物":i==2?"机":"总",
                    i==0?RackInk:i==1?BoxInk:i==2?SwitchInk:ThreatInk);
                Type(i==0?"武器":i==1?"补给":i==2?"机关":"反派",x+15,y+21,16,White,0,limit:u*.72-12);
            }
            Plate(Right-w,y,w,42,Deep,13,.96);
            string hint=FeatureUseFor(map.Number);
            Type(hint,Right-w*.5,y+21,17,room.Ready(state.Tick)?Green:Paper,limit:w-24);
        }
    }
}
