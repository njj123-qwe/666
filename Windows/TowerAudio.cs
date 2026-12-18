using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // One instance per listener. The event reader holds the high-water mark;
    // clearing a local voice must never rewind it after a silent interval.
    internal sealed partial class TowerAudio
    {
        private struct Sound
        {
            internal short[] Wave;
            internal int At;
            internal double Gain,Pan;
            internal bool Flourish;
        }

        private struct Caster
        {
            internal double At,Rate,Gain,Level,Pan,Side;
            internal int Refresh;
        }

        private readonly short[] roll=TowerSounds.Roll;
        private readonly Sound[] voices=new Sound[16];
        private readonly Caster[] wheels=new Caster[7];
        private readonly Action<ToyFeedback> play;
        private int next,voiceGuard;
        private ToyReader reader;
        private PlayerBody ear;
        private OfficeEffects frame;
        private PassengerBody[] riders;
        private int earliest;

        internal TowerAudio() { play=Hit; }

        internal void Open(long round)
        {
            reader=new ToyReader(round);
            Clear();
        }

        internal void Clear()
        {
            Array.Clear(voices,0,voices.Length);
            Array.Clear(wheels,0,wheels.Length);
            next=0;
            voiceGuard=0;
        }

        internal bool Speaking { get { return voiceGuard>0; } }

        private void StartVoice(short[] zh,short[] en,double gain,double pan=0,bool flourish=true,bool interrupt=false)
        {
            if(gain<=0) return;
            if(!interrupt && voiceGuard>0) return;
            short[] clip=TowerSounds.Voice(zh,en);
            if(clip==null || clip.Length==0) return;
            voiceGuard=Math.Max(GameMixer.SampleRate*9/10,Math.Min(clip.Length,GameMixer.SampleRate*2));
            Start(clip,gain,pan,flourish);
        }

        private void Start(short[] wave,double gain,double pan,bool flourish=false)
        {
            if(gain<=0) return;
            voices[next]=new Sound { Wave=wave,Gain=gain,Pan=pan,Flourish=flourish };
            next=(next+1)%voices.Length;
        }

        private double Direction(PlanPoint p,out double pan)
        {
            var d=p-ear.Position;
            var right=PlanPoint.Right(ear.Yaw);
            double distance=d.Length;
            pan=.77*(d.X*right.X+d.Y*right.Y)/Math.Max(1,distance);
            double gain=Math.Max(0,Math.Min(1,(18-distance)/16));
            return gain*gain;
        }

        private PlanPoint Origin(ToyFeedback e)
        {
            if(e.Kind==ToyCue.BounceStamp || e.Kind==ToyCue.WindStamp) return OfficeLayout.Delivery.Center;
            if(e.Pad>=0) return frame.Tower.Map(e.Floor).Toys[e.Pad].Center;
            if(riders!=null)
                for(int i=0;i<riders.Length;i++)
                    if(riders[i].Floor==ear.Floor && riders[i].Id==e.Id) return riders[i].Position;
            return ear.Position;
        }

        private void Hit(ToyFeedback e)
        {
            if(e.Tick<earliest) return;
            double pan;
            double range=Direction(Origin(e),out pan);
            switch(e.Kind)
            {
                case ToyCue.Launch: Start(TowerSounds.Launch,.66*range,pan); break;
                case ToyCue.Belt: Start(TowerSounds.Belt,.58*range,pan); break;
                case ToyCue.Fan: Start(TowerSounds.Fan,.50*range,pan); break;
                case ToyCue.Sofa: Start(TowerSounds.Sofa,.59*range,pan); break;
                case ToyCue.Catch: Start(TowerSounds.Catch,.71*range,pan); break;
                case ToyCue.Relay: Start(TowerSounds.Relay,.60*range,pan); break;
                // A stamp is announced across this department. Even a player
                // still at the far launching pad must hear how it got there.
                case ToyCue.WindStamp: Start(TowerSounds.WindStamp,.55,pan*.5,true); break;
                case ToyCue.BounceStamp: Start(TowerSounds.BounceStamp,.55,pan*.5,true); break;
            }
        }

        internal void Observe(OfficeEffects fx,PlayerBody viewer,PassengerBody[] bodies,int from,
            bool audible,bool departing,bool opening)
        {
            if(departing) Start(TowerSounds.LiftClose,.56,0);
            if(opening) Start(TowerSounds.LiftOpen,.49,0);
            earliest=from;
            ear=viewer;
            frame=fx;
            riders=bodies;
            reader.Read(fx,ear.Floor,audible?play:null);
            frame=null;
            riders=null;
            if(!audible || fx.Finished || bodies==null) return;
            for(int i=0;i<bodies.Length;i++)
            {
                var p=bodies[i];
                wheels[i].Gain=0;
                if(!p.Active || p.Floor!=ear.Floor || !p.Rolling) continue;
                double speed=Math.Min(1,p.Velocity.Length/11);
                double range=Direction(p.Position,out wheels[i].Side);
                wheels[i].Gain=range*(.24+.74*speed);
                wheels[i].Rate=.37+.91*speed;
                wheels[i].Refresh=GameMixer.SampleRate/7;
            }
        }

        // Add a mono centre and a signed side signal. Both output modes consume
        // exactly one sample from each active source for each audio frame.
        internal void Add(int[] centre,int[] side,int n,double volume,int priority,int foreground)
        {
            if(voiceGuard>0) voiceGuard=Math.Max(0,voiceGuard-n);
            for(int v=0;v<voices.Length;v++)
            {
                var hit=voices[v];
                if(hit.Wave==null) continue;
                int count=Math.Min(n,hit.Wave.Length-hit.At);
                double gain=hit.Gain*volume;
                for(int i=0;i<count;i++)
                {
                    double duck=i>=priority?1:hit.Flourish?.36:.092;
                    int level=(int)(hit.Wave[hit.At++]*gain*duck);
                    centre[i]+=level;
                    side[i]+=(int)(level*hit.Pan);
                }
                if(hit.At==hit.Wave.Length) hit.Wave=null;
                voices[v]=hit;
                foreground=Math.Max(foreground,count);
            }
            for(int j=0;j<wheels.Length;j++)
            {
                var w=wheels[j];
                if(w.Gain==0 && w.Level==0) continue;
                for(int i=0;i<n;i++)
                {
                    if(w.Refresh>0 && --w.Refresh==0) w.Gain=0;
                    w.Level+=.006*(w.Gain-w.Level);
                    w.Pan+=.01*(w.Side-w.Pan);
                    if(w.Level<.0001 && w.Gain==0) { w.Level=0; break; }
                    int at=(int)w.At,after=at+1==roll.Length?0:at+1;
                    double texture=roll[at]+(w.At-at)*(roll[after]-roll[at]);
                    double duck=i<priority?.08:i<foreground?.33:1;
                    int level=(int)(texture*duck*w.Level*volume);
                    centre[i]+=level;
                    side[i]+=(int)(level*w.Pan);
                    w.At+=w.Rate;
                    if(w.At>=roll.Length) w.At-=roll.Length;
                }
                wheels[j]=w;
            }
        }
    }
}
