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
            if((room.WeaponMask&bit)==0) SignAt(map,m,a.Armory,"武",RackInk,StampBook.Gun(room.Weapon));
            if((room.ItemMask&bit)==0) SignAt(map,m,a.Tool,"物",BoxInk,6+(int)room.Item);
            var kit=fx.Showdown.Kit(slot);
            if(room.Prize(state.Tick) && !kit.Has(StampBook.Boss)) SignAt(map,m,room.Boss.Position,"锅",0xb35b0b,StampBook.Boss);
            if(room.Found)
            {
                if(!kit.Has(17+StampBook.Department(map.Number))) SignAt(map,m,a.File,"档",0xb35b0b,17+StampBook.Department(map.Number));
                if((room.LockerMask&bit)==0) SignAt(map,m,a.Locker,"装",BoxInk,3+(int)room.Wear);
                if((room.SpareMask&bit)==0) SignAt(map,m,a.Spare,"物",BoxInk,6+(int)room.Spare);
            }
            if(room.Snitch.Alive) SignAt(map,m,room.Snitch.Position,"密",ThreatInk,StampBook.Snitch);
            if(room.Boss.Alive) SignAt(map,m,room.Boss.Position,"总",ThreatInk);
            SignAt(map,m,a.Feature(state.Tick),"机",room.Ready(state.Tick)?SwitchInk:0x727d7b,
                11+StampBook.Department(map.Number));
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
            string hint=FeatureUse[StampBook.Department(map.Number)];
            Type(hint,Right-w*.5,y+21,17,room.Ready(state.Tick)?Green:Paper,limit:w-24);
        }
    }
}
