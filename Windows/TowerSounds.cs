using System;

namespace OffDuty.Desktop
{
    // Original mono instruments, generated once on the game thread. The mixer
    // positions them per listener. No oscillator or random state in Mix().
    internal static partial class TowerSounds
    {
        private const int Rate=GameMixer.SampleRate;
        private const double Tau=2*Math.PI;
        internal static readonly short[] LiftClose=Clip(373,821,Closing);
        internal static readonly short[] LiftOpen=Clip(324,247,Opening);
        internal static readonly short[] Launch=Clip(223,753,Push);
        internal static readonly short[] Roll=Tyres();
        internal static readonly short[] Belt=Clip(264,187,Rollers);
        internal static readonly short[] Fan=Clip(432,342,Blower);
        internal static readonly short[] Sofa=Clip(338,121,Boing);
        internal static readonly short[] Catch=Clip(238,957,Clasp);
        internal static readonly short[] Relay=Clip(344,631,Pair);
        internal static readonly short[] WindStamp=Clip(426,345,Breeze);
        internal static readonly short[] BounceStamp=Clip(455,912,Spring);

        private delegate double Instrument(double t,double low,double air,double grit);
        private static double Noise(ref uint seed)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            return seed/2147483648.0-1;
        }

        private static short[] Clip(int ms,uint seed,Instrument play)
        {
            var samples=new short[ms*Rate/1000];
            double rumble=0,low=0,mid=0,high=0;
            for(int i=0;i<samples.Length;i++)
            {
                double n=Noise(ref seed);
                rumble+=.009*(n-rumble);
                low+=.057*(n-low);
                mid+=.18*(n-mid);
                high+=.55*(n-high);
                double signal=play(i/(double)Rate,8*(low-rumble),5*(mid-low),3*(high-mid));
                double env=Math.Min(1,Math.Min(i/96.0,(samples.Length-i)/1152.0));
                samples[i]=(short)(22500*env*signal/(1+.85*Math.Abs(signal)));
            }
            return samples;
        }

        private static double Decay(double t,double value)
        {
            return t<=0?0:Math.Min(1,t*570)*Math.Exp(-t/value);
        }

        private static double Chime(double t,double hz,double time)
        {
            if(t<=0) return 0;
            double phase=Tau*t*hz;
            return Decay(t,time)*(Math.Sin(phase)+.23*Math.Sin(phase*2.013)+.09*Math.Sin(phase*3.98));
        }

        // Soft motor brushes, the rubber stop, then the answering two-note bell.
        private static double Closing(double t,double low,double air,double grit)
        {
            double run=t<.256?Math.Sin(Math.PI*t/.256):0;
            return run*(.224*low+.068*air+.082*Math.Sin(Tau*(241*t-127*t*t)))+
                .62*Chime(t-.222,106,.029)+.38*Chime(t-.265,173,.022)+
                .27*air*(Decay(t-.216,.015)+Decay(t-.266,.012));
        }

        private static double Opening(double t,double low,double air,double grit)
        {
            return .51*Chime(t,659,.062)+.66*Chime(t-.079,988,.071)+
                .18*low*Decay(t-.084,.144)+.095*air*Decay(t-.148,.084);
        }

        // Pneumatic seat lowering, with a second click as the lever comes back.
        private static double Push(double t,double low,double air,double grit)
        {
            double snap=Decay(t,.064)*Math.Sin(Tau*(171*t+384*t*t)+1.4*(1-Math.Exp(-183*t)));
            return .74*snap+.32*air*Decay(t,.037)+.15*low*Decay(t,.09)+
                .27*Chime(t-.043,468,.028)+.26*grit*Decay(t-.044,.009);
        }

        private static short[] Tyres()
        {
            const int duration=Rate*3/4,blend=Rate/20;
            var samples=new short[duration];
            uint seed=1209;
            double lo=0,mid=0,hi=0;
            for(int i=0;i<duration+blend;i++)
            {
                double n=Noise(ref seed);
                lo+=.016*(n-lo);
                mid+=.062*(n-mid);
                hi+=.366*(n-hi);
                double t=i/(double)Rate;
                double surface=(1+.18*Math.Sin(Tau*12*t)+.21*Math.Sin(Tau*17*t))*
                    (6.8*(mid-lo)+.9*(hi-mid));
                double tile=t%.25;
                double rattle=Decay(tile,.014)+.64*Decay(tile-.029,.009)+.40*Decay(tile-.061,.008);
                double tick=rattle*(Math.Sin(Tau*294*t)+2.2*(hi-mid));
                double value=1780*(surface+1.6*tick);
                if(i<duration) samples[i]=(short)value;
                else
                {
                    int j=i-duration;
                    samples[j]=(short)(value+(samples[j]-value)*j/blend);
                }
            }
            return samples;
        }

        private static double Rollers(double t,double low,double air,double grit)
        {
            double clack=0;
            for(int i=0;i<4;i++)
            {
                double u=t-.054*i+.002*i*i;
                clack+=(.78-.105*i)*(.68*Chime(u,218+i*41,.018)+.34*grit*Decay(u,.007));
            }
            return clack+.16*low*Decay(t,.155);
        }

        private static double Blower(double t,double low,double air,double grit)
        {
            double env=Math.Min(1,t/.052)*Math.Exp(-4.3*t)*(1+.18*Math.Cos(126*t));
            double pitch=Tau*(332*t+451*t*t-732*t*t*t);
            return env*(.31*low+.25*air+.06*grit+.18*Math.Sin(pitch));
        }

        private static double Boing(double t,double low,double air,double grit)
        {
            double phase=Tau*(169*t+2.42*Math.Sin(41*t)-.68*Math.Sin(82*t));
            return .32*low*Decay(t,.04)+.30*Chime(t,85,.042)+
                .72*Decay(t,.105)*(Math.Sin(phase)+.27*Math.Sin(phase*2.08));
        }

        private static double Clasp(double t,double low,double air,double grit)
        {
            return .57*Chime(t,123,.029)+(.52*low+.24*air)*Decay(t,.021)+
                .46*Chime(t-.049,349,.029)+.22*grit*Decay(t-.042,.012);
        }

        private static double Pair(double t,double low,double air,double grit)
        {
            return .43*Chime(t-.032,523,.046)+.48*Chime(t-.103,784,.043)+.54*Chime(t-.167,1047,.058);
        }

        // Leave the stamp impact alone. The extra flourish follows it.
        private static double Breeze(double t,double low,double air,double grit)
        {
            return .21*air*Decay(t-.118,.121)+.51*Chime(t-.143,880,.067)+.58*Chime(t-.215,1318,.071);
        }

        private static double Spring(double t,double low,double air,double grit)
        {
            return .61*Chime(t-.129,587,.043)+.51*Chime(t-.191,440,.041)+.56*Chime(t-.254,880,.073);
        }
    }
}
