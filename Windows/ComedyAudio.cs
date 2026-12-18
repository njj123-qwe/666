using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class TowerAudio
    {
        private void ComedySignals(DepartmentState d,StaffKit kit,PassengerBody[] bodies,int first)
        {
            double pan;
            // The whole department gets the good news, even at the far desks.
            // Other signals have a physical source and never cross floors.
            if(d.SignedAt>=first) Start(TowerSounds.Granted,.62,0,true);
            if(kit.RailAt>=first) Start(TowerSounds.Ratchet,.68,0);
            if(d.ClashAt>=first && d.Clash!=Mishap.Bubble && d.Clash!=Mishap.Disguise)
            {
                double gain=Direction(d.ClashHere,out pan);
                var hit=d.Clash==Mishap.Photo?TowerSounds.Shutter:
                    d.Clash==Mishap.Credit?TowerSounds.Tells[0]:
                    d.Clash==Mishap.Chute?TowerSounds.ChuteSwoosh:
                    d.Clash==Mishap.Foam?TowerSounds.FoamJet:
                    d.Clash==Mishap.Director?TowerSounds.AuditAlarm:
                    d.Clash==Mishap.Ricochet?TowerSounds.Tools[4]:
                    d.Clash==Mishap.Rocket?TowerSounds.Power:
                    d.Clash==Mishap.Taped?TowerSounds.Thwack:TowerSounds.Bonk;
                Start(hit,.54*gain,pan);
            }
            TrickSignal(d.Left,first);
            TrickSignal(d.Right,first);
            if(bodies==null) return;
            foreach(var p in bodies)
            {
                if(p.Floor!=ear.Floor || p.Id==null) continue;
                if(p.RailAt>=first) Start(TowerSounds.Ratchet,.6*Direction(p.Position,out pan),pan);
                if(p.Trait!=Trait.None && p.TraitAt>=first)
                    Start(TowerSounds.Quirks[(int)p.Trait-1],.58*Direction(p.Position,out pan),pan);
            }
        }

        private void TrickSignal(Deputy a,int first)
        {
            double pan;
            var b=a.Body;
            if(a.Role==Role.None) return;
            if(b.Attack==Strike.Trick && b.WindUp>=first)
                Start(TowerSounds.Tells[(int)a.Role-1],.56*Direction(b.Position,out pan),pan,true);
            if(b.OutAt>=first) Start(TowerSounds.Leave,.55*Direction(b.Position,out pan),pan);
        }
    }

    internal static partial class TowerSounds
    {
        // A heavy rubber stamp, a typewriter carriage and a rising sixth.
        internal static readonly short[] Granted=Clip(831,1108,(t,l,a,g)=>
            (.74*l+.41*g)*Decay(t,.035)+.41*(a+g)*Decay(t-.067,.019)+
            .63*Chime(t-.104,659,.111)+.57*Chime(t-.191,830,.094)+
            .69*Chime(t-.273,1109,.203)+.33*Chime(t-.304,1319,.168));
        internal static readonly short[] Ratchet=Clip(629,1903,(t,l,a,g)=>
            .61*(g+l)*(Decay(t,.016)+Decay(t-.048,.014)+Decay(t-.117,.022))+
            (.33*a+.24*l)*Math.Sin(Math.Min(1,t/.5)*Math.PI)+
            .42*Chime(t-.038,406,.053)+.45*Chime(t-.145,812,.104));
        internal static readonly short[] Bonk=Clip(327,1992,(t,l,a,g)=>.45*(a+l)*Decay(t,.024)+
            .64*Math.Sin(Tau*t*(588-1560*t))*Decay(t,.082)+.48*Chime(t-.081,236,.08));

        // In Role order. The thief has no wind-up and gets the two-note grab
        // signal on the actual catch. All clips are generated locally.
        internal static readonly short[][] Tells={
            Clip(211,82,(t,l,a,g)=>.65*Chime(t,1210,.036)+.68*Chime(t-.055,771,.07)),
            Clip(434,201,(t,l,a,g)=>.65*(g+a)*(Decay(t,.025)+Decay(t-.141,.03)+Decay(t-.274,.033))+
                .39*Chime(t-.274,1244,.077)),
            Clip(533,318,(t,l,a,g)=>.58*Chime(t,412,.178)+.58*Chime(t,801,.123)+.29*a*Decay(t,.079)),
            Clip(477,404,(t,l,a,g)=>.6*Chime(t,932,.08)+.6*Chime(t-.129,932,.078)+.47*Chime(t-.259,698,.067)),
            Clip(450,810,(t,l,a,g)=>.66*Chime(t,1440,.058)+.48*Chime(t-.16,1790,.071)+.3*a*Decay(t-.233,.024)),
            Clip(550,617,(t,l,a,g)=>.56*Math.Sin(Tau*t*(252+520*t))*Decay(t,.27)+
                .27*l*Decay(t,.254)+.47*g*(Decay(t,.04)+Decay(t-.219,.032)))
        };
        internal static readonly short[][] Quirks={
            Clip(501,500,(t,l,a,g)=>.67*Math.Sin(Tau*t*(382+880*t))*Decay(t,.11)+.53*Chime(t-.19,840,.058)),
            Clip(460,91,(t,l,a,g)=>(.27*l+.39*a+.52*Math.Sin(Tau*t*(194+860*t)))*Decay(t,.232)),
            Clip(451,106,(t,l,a,g)=>.61*Chime(t,515,.09)+.53*Chime(t-.124,363,.122)),
            Clip(273,319,(t,l,a,g)=>(.65*l+.35*a)*(Decay(t,.051)+Decay(t-.076,.072))+.49*Chime(t-.102,231,.061)),
            Clip(312,400,(t,l,a,g)=>(.71*g+.46*a)*(Decay(t,.016)+Decay(t-.066,.013)+
                Decay(t-.092,.016)+Decay(t-.145,.011)+Decay(t-.209,.021))+.43*Chime(t-.219,496,.041))
        };
    }
}
