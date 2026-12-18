using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class TowerAudio
    {
        internal void Showdown(Snapshot state,OfficeEffects fx,int slot,PassengerBody[] bodies,int from)
        {
            // GameMixer provides the first tick newer than the last observed
            // packet. The listener never replays shots from an old floor.
            int first=Math.Max(1,from);
            var view=fx.Showdown;
            var kit=view.Kit(slot);
            var room=view.Floor(ear.Floor);
            bool paChime;
            if(CorporateChat.FiredInWindow(state,fx,ear.Floor,first,out paChime))
                Start(paChime?TowerSounds.OvertimeChime:TowerSounds.ImPing,paChime?.58:.44,paChime?0:.35,paChime);
            var delivered=fx.Latest(Cue.Delivered,ear.Floor);
            if(delivered.DeliveredCount>0 && delivered.Tick>=first)
                Start(TowerSounds.BadgeBeep,.42,0);
            if(kit.FiredAt>=first) Start(TowerSounds.Tools[(int)kit.Weapon],.71,.12);
            if(kit.HitAt>=first) Start(TowerSounds.Thwack,.51,0);
            if(kit.HurtAt>=first)
                Start(kit.Hurt(fx.Tick)?TowerSounds.Penalty:TowerSounds.BounceStamp,.63,0);
            if(kit.StoryAt>=first && kit.Story>=Bulletin.Placed && kit.Story<=Bulletin.Rush)
                Start(TowerSounds.Power,.56,.14);
            if(kit.StoryAt>=first && kit.Story>=Bulletin.Armory && kit.Story<=Bulletin.Found ||
               kit.StoryAt>=first && (kit.Story==Bulletin.Archive || kit.Story==Bulletin.Jackpot))
                Start(TowerSounds.Find,.62,.18);
            if(kit.StoryAt>=first)
            {
                switch(kit.Story)
                {
                    case Bulletin.BuyMod:
                    case Bulletin.BuyMobility:
                    case Bulletin.BuySupply: Start(TowerSounds.Vending,.66,.08,true); break;
                    case Bulletin.ComboStun:
                    case Bulletin.ComboPan:
                    case Bulletin.ComboChair:
                    case Bulletin.ComboCart:
                    case Bulletin.DirectorDown: Start(TowerSounds.ComboUnlock,.72,0,true); break;
                    case Bulletin.JetBoost: Start(TowerSounds.FoamJet,.66,0); break;
                    case Bulletin.DriftPad: Start(TowerSounds.Power,.62,0); break;
                    case Bulletin.ChuteSend:
                    case Bulletin.ChuteDrop: Start(TowerSounds.ChuteSwoosh,.66,0); break;
                    case Bulletin.RotorWind: Start(TowerSounds.RotorWind,.64,0); break;
                    case Bulletin.DirectorIn: Start(TowerSounds.AuditAlarm,.72,0,true); break;
                    case Bulletin.ThrowMicrowave: Start(TowerSounds.MicrowaveBeep,.68,0); break;
                    case Bulletin.MicrowaveBoom: Start(TowerSounds.Explosion,.82,0,true); break;
                    case Bulletin.SpillPlaced: Start(TowerSounds.CoffeeSplash,.66,0); break;
                    case Bulletin.Slipped:
                        Start(TowerSounds.CoffeeSplash,.55,0);
                        Start(TowerSounds.VocalSlip,.74,0);
                        break;
                    case Bulletin.GrappleYank: Start(TowerSounds.GrappleZip,.68,0); break;
                    case Bulletin.AlleyOop:
                        Start(TowerSounds.ComboUnlock,.72,0,true);
                        Start(TowerSounds.VocalCelebrate,.70,0,true);
                        break;
                    case Bulletin.StyleUp: Start(TowerSounds.ComboUnlock,.76,0,true); break;
                    case Bulletin.ShopReroll:
                    case Bulletin.WeaponOverclock: Start(TowerSounds.Vending,.70,0,true); break;
                    case Bulletin.EmotePing:
                        if(kit.Emote==EmoteKind.Help) Start(TowerSounds.VocalHelp,.74,0);
                        else if(kit.Emote==EmoteKind.Boss) Start(TowerSounds.VocalBoss,.74,0);
                        else if(kit.Emote==EmoteKind.Nice || kit.Emote==EmoteKind.Catch) Start(TowerSounds.VocalCelebrate,.72,0);
                        else Start(TowerSounds.EmoteChirp,.64,0);
                        break;
                    case Bulletin.FriendlyBlast:
                        Start(TowerSounds.Penalty,.66,0);
                        Start(TowerSounds.VocalHelp,.76,0);
                        break;
                    case Bulletin.ForkliftRam: Start(TowerSounds.EventSiren,.70,0); break;
                    case Bulletin.CrateLoot: Start(TowerSounds.Find,.72,0,true); break;
                    case Bulletin.CeoPhase2:
                    case Bulletin.CeoPhase3:
                        Start(TowerSounds.AuditAlarm,.76,0,true);
                        Start(TowerSounds.VocalBoss,.68,0,true);
                        break;
                    case Bulletin.CeoDown:
                        Start(TowerSounds.ComboUnlock,.82,0,true);
                        Start(TowerSounds.VocalCelebrate,.78,0,true);
                        break;
                }
            }
            double pan;
            for(int i=0;i<view.PropCount;++i)
            {
                var pr=view.Prop(i);
                if(pr.Floor!=ear.Floor || pr.Born<first) continue;
                double d=Direction(pr.Position,out pan);
                if(pr.Kind==ChaosPropKind.BlastWave)
                {
                    Start(TowerSounds.Explosion,.78*d,pan,true);
                    bool abyssFloor=room.Number==2 || room.Number==28 || room.Number==50;
                    if(abyssFloor && (room.Snitch.OutAt>=first || room.Left.Body.OutAt>=first || room.Right.Body.OutAt>=first))
                        Start(TowerSounds.AbyssFall,.76*d,pan,true);
                }
                else if(pr.Kind==ChaosPropKind.CoffeeSpill) Start(TowerSounds.CoffeeSplash,.55*d,pan);
                else if(pr.Kind==ChaosPropKind.GrappleBeam) Start(TowerSounds.GrappleZip,.58*d,pan);
            }
            if(view.EventAt>=first && view.BigEvent!=BigEventKind.None)
            {
                short[] clip=view.BigEvent==BigEventKind.TeamBuilding?TowerSounds.EventFanfare:
                    view.BigEvent==BigEventKind.FireDrill?TowerSounds.EventSiren:TowerSounds.AuditAlarm;
                Start(clip,.68,0,true);
            }
            ComedySignals(room,kit,bodies,first);
            if(room.DoorTick>=first && room.DoorTick!=room.SignedAt)
            {
                double d=Direction(fx.Tower.Map(ear.Floor).Annex.HiddenDoor,out pan);
                Start(TowerSounds.Drawer,.76*d,pan);
            }
            if(room.FeatureAt>=first)
            {
                double d=Direction(fx.Tower.Map(ear.Floor).Annex.Feature(room.FeatureAt),out pan);
                Start(room.Number==50?TowerSounds.RotorWind:TowerSounds.Power,.54*d,pan);
            }
            if(room.ChuteAt>=first)
            {
                double d=Direction(fx.Tower.Map(ear.Floor).Annex.Chute,out pan);
                Start(TowerSounds.ChuteSwoosh,.64*d,pan);
            }
            RivalSignal(room.Snitch,false,first);
            RivalSignal(room.Boss,true,first);
            if(view.DirectorFloor==ear.Floor && view.Director.Maximum>0)
                DirectorSignal(view.Director,first);
            // A spread is one shot, regardless of pellet count. Preserve
            // direction for nearby teammates without using their inventory.
            int heard=1<<slot;
            bool laserHeard=false;
            for(int i=0;i<view.ShotCount;++i)
            {
                var shot=view.Shot(i);
                if(shot.Born<first || shot.Floor!=ear.Floor) continue;
                if(shot.Laser)
                {
                    if(laserHeard) continue;
                    laserHeard=true;
                    double d=Direction(shot.Position,out pan);
                    Start(TowerSounds.DirectorLaser,.54*d,pan);
                    continue;
                }
                if(shot.Pie || (heard&(1<<shot.Owner))!=0) continue;
                heard|=1<<shot.Owner;
                double d2=Direction(shot.Position,out pan);
                Start(TowerSounds.Tools[(int)shot.Weapon],.35*d2,pan);
            }
        }

        private void DirectorSignal(Manager actor,int first)
        {
            double pan;
            double gain=Direction(actor.Position,out pan);
            if(actor.WindUp>=first && actor.Attack!=Strike.Waiting)
                Start(actor.Attack==Strike.Audit?TowerSounds.Seal:TowerSounds.AuditAlarm,.72*gain,pan,true);
            if(actor.Impact>=first)
            {
                bool wave=actor.Impact-actor.WindUp==Manager.Duration(Strike.Audit);
                Start(wave?TowerSounds.AuditWave:TowerSounds.DirectorLaser,.72*gain,pan,true);
            }
            if(actor.OutAt>=first) Start(TowerSounds.ComboUnlock,.65+.12*gain,pan*.5,true);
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
        internal static readonly short[] Vending=Clip(390,411,(t,l,a,g)=>.52*Chime(t,1319,.042)+
            .58*Chime(t-.055,1760,.048)+.35*(g+a)*Decay(t-.12,.025)+.64*Chime(t-.15,1047,.082));
        internal static readonly short[] ComboUnlock=Clip(560,619,(t,l,a,g)=>.48*Chime(t,523,.07)+
            .52*Chime(t-.07,659,.07)+.58*Chime(t-.14,784,.08)+.72*Chime(t-.22,1047,.14));
        internal static readonly short[] FoamJet=Clip(480,733,(t,l,a,g)=>(.55*g+.42*a)*Decay(t,.185)+
            .28*l*Decay(t,.22)+.32*Math.Sin(Tau*t*(340-410*t))*Decay(t,.14));
        internal static readonly short[] MicrowaveBeep=Clip(240,811,(t,l,a,g)=>.64*Chime(t,1920,.045)+.54*Chime(t-.11,2240,.045));
        internal static readonly short[] Explosion=Clip(680,913,(t,l,a,g)=>.88*Chime(t,1480,.032)+
            .92*l*Decay(t-.025,.24)+.75*(a+g)*Decay(t-.025,.19)+.62*Math.Sin(Tau*t*(110-95*t))*Decay(t-.025,.28));
        internal static readonly short[] CoffeeSplash=Clip(360,829,(t,l,a,g)=>(.65*a+.55*g)*Decay(t,.11)+
            .45*Math.Sin(Tau*t*(420-680*t))*Decay(t,.09));
        internal static readonly short[] GrappleZip=Clip(310,857,(t,l,a,g)=>.66*Math.Sin(Tau*t*(420+2400*t))*Decay(t,.12)+
            .42*Chime(t-.12,1560,.04));
        internal static readonly short[] EmoteChirp=Clip(210,883,(t,l,a,g)=>.60*Chime(t,880,.045)+.66*Chime(t-.065,1319,.055));
        internal static readonly short[] ChuteSwoosh=Clip(460,829,(t,l,a,g)=>.34*a*Decay(t,.18)+
            .64*Math.Sin(Tau*t*(920-1280*t))*Decay(t,.21)+.32*Chime(t-.21,440,.065));
        internal static readonly short[] RotorWind=Clip(520,907,(t,l,a,g)=>
            (.48*l+.36*a)*Decay(t,.24)*(.68+.55*Math.Cos(Tau*t*16))+.26*Math.Sin(Tau*t*98)*Decay(t,.22));
        internal static readonly short[] EventFanfare=Clip(640,941,(t,l,a,g)=>.56*Chime(t,587,.09)+
            .56*Chime(t-.09,740,.09)+.62*Chime(t-.18,880,.11)+.70*Chime(t-.28,1175,.16));
        internal static readonly short[] EventSiren=Clip(620,977,(t,l,a,g)=>
            .62*Math.Sin(Tau*t*(620+260*Math.Sin(Tau*t*5.5)))*Decay(t,.29)+.22*a*Decay(t,.15));
        internal static readonly short[] AuditAlarm=Clip(580,997,(t,l,a,g)=>.68*Chime(t,294,.13)+
            .58*Chime(t,415,.11)+.68*Chime(t-.22,294,.14)+.62*Chime(t-.22,587,.12));
        internal static readonly short[] DirectorLaser=Clip(290,1013,(t,l,a,g)=>
            .68*Math.Sin(Tau*t*(1680-3900*t))*Decay(t,.092)+.32*g*Decay(t,.045));
        internal static readonly short[] AuditWave=Clip(490,1031,(t,l,a,g)=>
            .74*Math.Sin(Tau*t*(155-220*t))*Decay(t,.21)+.44*l*Decay(t,.18)+.48*Chime(t-.08,523,.14));
        // Iconic Big Tech corporate IM notification ("Ding-Da!"), NFC exit badge beep, and tower PA chime.
        internal static readonly short[] ImPing=Clip(240,1049,(t,l,a,g)=>
            .58*Chime(t,988,.042)+.66*Chime(t-.068,1480,.068));
        internal static readonly short[] BadgeBeep=Clip(190,1061,(t,l,a,g)=>
            .52*Chime(t,1760,.028)+.62*Chime(t-.055,2349,.042));
        internal static readonly short[] OvertimeChime=Clip(680,1087,(t,l,a,g)=>
            .52*Chime(t,784,.12)+.52*Chime(t-.16,659,.12)+.60*Chime(t-.32,523,.20));
        // Funny procedural cartoon vocal blips & slapstick whistles (zero external assets).
        internal static readonly short[] VocalHelp=Clip(310,1103,(t,l,a,g)=>
            .58*Math.Sin(Tau*t*(520+1150*t+240*Math.Sin(Tau*t*14)))*Decay(t,.12)+.34*Chime(t-.09,1240,.06));
        internal static readonly short[] VocalBoss=Clip(360,1117,(t,l,a,g)=>
            .64*Math.Sin(Tau*t*(420-260*t+110*Math.Sin(Tau*t*11)))*Decay(t,.16)+.38*Chime(t-.12,260,.08));
        internal static readonly short[] VocalSlip=Clip(390,1129,(t,l,a,g)=>
            .66*Math.Sin(Tau*t*(380+2600*t-3900*t*t))*Decay(t,.17)+.42*Chime(t-.22,510,.06));
        internal static readonly short[] AbyssFall=Clip(560,1151,(t,l,a,g)=>
            .68*Math.Sin(Tau*t*(1620-2350*t))*Decay(t,.24)+.52*l*Decay(t-.34,.08));
        internal static readonly short[] VocalCelebrate=Clip(380,1163,(t,l,a,g)=>
            .56*Math.Sin(Tau*t*(640+920*t))*Decay(t,.09)+.60*Chime(t-.10,1047,.07)+.68*Chime(t-.19,1319,.10));
    }
}
