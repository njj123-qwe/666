using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class TowerAudio
    {
        internal void Showdown(OfficeEffects fx,int slot,PassengerBody[] bodies,int from)
        {
            // GameMixer provides the first tick newer than the last observed
            // packet. The listener never replays shots from an old floor.
            int first=Math.Max(1,from);
            var view=fx.Showdown;
            var kit=view.Kit(slot);
            var room=view.Floor(ear.Floor);
            if(kit.FiredAt>=first) Start(TowerSounds.Tools[(int)kit.Weapon],.71,.12);
            if(kit.HitAt>=first) Start(TowerSounds.Thwack,.51,0);
            if(kit.HurtAt>=first)
                Start(kit.Hurt(fx.Tick)?TowerSounds.Penalty:TowerSounds.BounceStamp,.63,0);
            if(kit.StoryAt>=first && kit.Story>=Bulletin.Placed && kit.Story<=Bulletin.Rush)
                Start(TowerSounds.Power,.56,.14);
            if(kit.StoryAt>=first && kit.Story>=Bulletin.Armory && kit.Story<=Bulletin.Found ||
               kit.StoryAt>=first && (kit.Story==Bulletin.Archive || kit.Story==Bulletin.Jackpot))
                Start(TowerSounds.Find,.62,.18);
            double pan;
            ComedySignals(room,kit,bodies,first);
            if(room.DoorTick>=first && room.DoorTick!=room.SignedAt)
            {
                double d=Direction(fx.Tower.Map(ear.Floor).Annex.HiddenDoor,out pan);
                Start(TowerSounds.Drawer,.76*d,pan);
            }
            if(room.FeatureAt>=first)
            {
                double d=Direction(fx.Tower.Map(ear.Floor).Annex.Feature(room.FeatureAt),out pan);
                Start(TowerSounds.Power,.54*d,pan);
            }
            RivalSignal(room.Snitch,false,first);
            RivalSignal(room.Boss,true,first);
            // A spread is one shot, regardless of pellet count. Preserve
            // direction for nearby teammates without using their inventory.
            int heard=1<<slot;
            for(int i=0;i<view.ShotCount;++i)
            {
                var shot=view.Shot(i);
                if(shot.Pie || shot.Born<first || shot.Floor!=ear.Floor || (heard&(1<<shot.Owner))!=0) continue;
                heard|=1<<shot.Owner;
                double d=Direction(shot.Position,out pan);
                Start(TowerSounds.Tools[(int)shot.Weapon],.35*d,pan);
            }
        }

        private void RivalSignal(Manager actor,bool boss,int first)
        {
            if(actor.Maximum==0) return;
            double pan;
            double gain=Direction(actor.Position,out pan);
            if(actor.WindUp>=first && actor.Attack!=Strike.Waiting)
                Start(!boss?TowerSounds.Focus:actor.Attack==Strike.Seal?TowerSounds.Seal:TowerSounds.Bake,
                    .71*gain,pan,true);
            if(actor.Impact>=first)
            {
                bool slam=boss && actor.Impact-actor.WindUp==Manager.Duration(Strike.Seal);
                Start(!boss?TowerSounds.Shutter:slam?TowerSounds.Tools[2]:TowerSounds.Tools[0],.67*gain,pan);
            }
            if(actor.OutAt>=first) Start(TowerSounds.Leave,.55+.13*gain,pan*.5,true);
        }
    }

    internal static partial class TowerSounds
    {
        internal static readonly short[][] Tools={
            Clip(173,6,(t,l,a,g)=>.51*Decay(t,.064)*(a+.48*l)+.52*Math.Sin(Tau*t*(532-1440*t))*Decay(t,.063)),
            Clip(112,97,(t,l,a,g)=>.84*g*(Decay(t,.007)+Decay(t-.029,.009))+.7*Chime(t,504,.022)+.58*Chime(t-.028,927,.017)),
            Clip(367,117,(t,l,a,g)=>.78*l*Decay(t,.091)+Math.Sin(Tau*t*(162-276*t))*Decay(t,.085)+.61*Chime(t-.051,289,.054)),
            Clip(266,76,(t,l,a,g)=>(.48*l+.46*a+.25*g)*Decay(t,.092)*(.84+.44*Math.Cos(t*Tau*71))+
                .27*Decay(t,.114)*Math.Sin(Tau*t*(402-737*t))),
            Clip(556,798,(t,l,a,g)=>.4*a*Decay(t,.197)+.73*Chime(t,733,.149)+
                .37*Chime(t,1193,.126)+.32*Chime(t-.131,1512,.119))
        };
        internal static readonly short[] Thwack=Clip(142,327,(t,l,a,g)=>.85*Decay(t,.014)*(l+g)+.75*Chime(t,881,.032));
        internal static readonly short[] Find=Clip(396,69,(t,l,a,g)=>.59*Chime(t,988,.055)+
            .62*Chime(t-.065,1319,.058)+.69*Chime(t-.125,1568,.074));
        internal static readonly short[] Power=Clip(425,269,(t,l,a,g)=>.3*a*Decay(t,.067)+.47*Chime(t,523,.097)+
            .55*Chime(t-.059,659,.082)+.61*Chime(t-.111,988,.084));
        internal static readonly short[] Drawer=Clip(453,119,(t,l,a,g)=>.3*l*Decay(t,.147)+.25*a*Decay(t,.195)+
            .43*Chime(t-.185,174,.051)+.44*Chime(t-.208,1175,.075)+.46*Chime(t-.26,1568,.053));
        internal static readonly short[] Focus=Clip(371,228,(t,l,a,g)=>.54*Chime(t,1211,.054)+.5*Chime(t-.139,1460,.059));
        internal static readonly short[] Shutter=Clip(193,258,(t,l,a,g)=>.77*(g+.57*a)*(Decay(t,.016)+
            Decay(t-.066,.023))+.68*Chime(t-.066,321,.029));
        internal static readonly short[] Bake=Clip(448,458,(t,l,a,g)=>.26*l*Decay(t,.251)+
            .58*Math.Sin(Tau*t*(221+604*t))*Decay(t,.239)+.51*Chime(t-.213,656,.09));
        internal static readonly short[] Seal=Clip(523,502,(t,l,a,g)=>.75*Chime(t,220,.093)+.62*Chime(t,233,.081)+
            .73*Chime(t-.232,196,.092)+.56*Chime(t-.232,208,.087)+.42*a*Decay(t-.23,.059));
        internal static readonly short[] Penalty=Clip(334,212,(t,l,a,g)=>.47*l*Decay(t,.099)+
            .58*Chime(t,392,.066)+.83*Chime(t-.109,185,.073));
        internal static readonly short[] Leave=Clip(538,23,(t,l,a,g)=>.36*l*Decay(t,.119)+.75*Chime(t,698,.065)+
            .7*Chime(t-.09,523,.061)+.62*Chime(t-.178,659,.083)+.75*Chime(t-.261,1047,.078));
    }
}
