using System;
using System.IO;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One instance per listener. The device sees only PCM and a flush counter.
    // Read every authoritative edge once, even when volume is zero.
    public sealed class GameMixer
    {
        public const int SampleRate = 48000;
        private enum Sound { Bell, Seat, Skid, Call, Stamp, Wax, Chair, Grab, Brake, Okay, Step, Soft, Count }
        private sealed class Voice
        {
            public readonly short[] Wave;
            public readonly double Gain;
            public int At;
            public Voice(short[] wave, double gain) { Wave=wave; Gain=gain; At=wave.Length; }
        }

        private readonly object gate = new object();
        private readonly Voice[] bank = new Voice[(int)Sound.Count];
        private readonly Action<CuePulse> onPulse;
        private readonly Action onTerminal;
        private double volume=.8;
        private int lastTick=-1;
        private volatile int flush;
        private Action wake;
        private bool braking;
        private string hand;
        private CueReader reader;
        private long round;
        private readonly int[] bus = new int[960];
        private readonly int[] side = new int[960];
        private readonly OfficeFoley foley = new OfficeFoley();
        private readonly TowerAudio tower = new TowerAudio();
        private readonly OfficeMusic music = new OfficeMusic();
        private readonly ProximityVoiceMixer voice = new ProximityVoiceMixer();
        public bool MusicEnabled { get; set; }
        public bool ProximityVoiceEnabled
        {
            get { lock (gate) return voice.Enabled; }
            set { lock (gate) { voice.Enabled = value; if (!value) voice.Clear(); } }
        }
        public int SpeakingMask { get { lock (gate) return voice.SpeakingMask; } }
        public double VoiceLevel(int slot) { lock (gate) return voice.SlotLevel(slot); }
        public void PushVoiceFrame(int slot, short[] pcm16k) { lock (gate) voice.PushFrame(slot, pcm16k); }
        private bool inTower, listening;
        private int floor,ride,earliest;

        public GameMixer(OfficeAssets assets)
        {
            bank[(int)Sound.Bell]=Wave(assets,"OffDuty",.56);
            bank[(int)Sound.Seat]=Wave(assets,"Load",.61);
            bank[(int)Sound.Skid]=Wave(assets,"Skid",.48);
            bank[(int)Sound.Call]=Wave(assets,"Recall",.82);
            bank[(int)Sound.Stamp]=Wave(assets,"Delivered",.77);
            bank[(int)Sound.Wax]=Wave(assets,"Wax",.79);
            bank[(int)Sound.Chair]=Wave(assets,"Train",.77);
            // Original short transients. The brake has a sliding rubber tail,
            // the grip a small spring and the menu a quiet wooden click.
            bank[(int)Sound.Grab]=Tick(108,410,193,.16,.46);
            bank[(int)Sound.Brake]=Tick(214,556,174,.77,.48);
            bank[(int)Sound.Okay]=Tick(140,650,988,.06,.36);
            bank[(int)Sound.Step]=Tick(72,512,380,.16,.31);
            bank[(int)Sound.Soft]=Tick(132,350,164,.48,.40);
            onPulse=Pulse;
            onTerminal=EndAlerts;
        }

        private static Voice Wave(OfficeAssets assets,string name,double gain)
        {
            // Fixed asset contract used by all seven source files.
            using (var file = new BinaryReader(File.OpenRead(assets.Sound(name))))
            {
                if (file.BaseStream.Length < 46 || file.BaseStream.Length > SampleRate*12 ||
                    file.ReadInt32()!=0x46464952 || file.ReadUInt32()+8!=file.BaseStream.Length ||
                    file.ReadInt32()!=0x45564157 || file.ReadInt32()!=0x20746d66 || file.ReadInt32()!=16 ||
                    file.ReadInt16()!=1 || file.ReadInt16()!=1 || file.ReadInt32()!=SampleRate ||
                    file.ReadInt32()!=SampleRate*2 || file.ReadInt16()!=2 || file.ReadInt16()!=16 ||
                    file.ReadInt32()!=0x61746164 || file.ReadUInt32()+44!=file.BaseStream.Length ||
                    file.BaseStream.Length%2!=0)
                    throw new InvalidDataException("音效文件格式有误 " + name);
                int bytes=(int)file.BaseStream.Length-44;
                var samples=new short[bytes/2];
                Buffer.BlockCopy(file.ReadBytes(bytes),0,samples,0,bytes);
                return new Voice(samples,gain);
            }
        }

        private static Voice Tick(int ms, double first, double last, double air, double gain)
        {
            int length=SampleRate*ms/1000;
            var samples=new short[length];
            double phase=0, noise=0, low=0;
            uint seed=127;
            for (int i=0;i<length;++i)
            {
                double t=(double)i/length;
                phase+=2*Math.PI*(first+(last-first)*t)/SampleRate;
                seed=unchecked(1664525u*seed+1013904223u);
                noise+=.35*((seed/2147483648.0-1)-noise);
                low+=.06*(noise-low);
                double tone=.84*Math.Sin(phase)+.16*Math.Sin(phase*2.03);
                double amp=Math.Min(1,t*48)*(1-t)*(1-t);
                samples[i]=(short)(18400*amp*((1-air)*tone+air*(noise-low)*1.6));
            }
            return new Voice(samples,gain);
        }

        internal int Flush { get {return flush;} }
        // A waiting device must discard queued blocks even if its next
        // completion signal has not arrived yet. Detach under the same lock
        // so no callback can touch a disposed event.
        internal event Action Flushed
        {
            add { lock(gate) wake+=value; }
            remove { lock(gate) wake-=value; }
        }
        private void FlushQueue()
        {
            ++flush;
            if(wake!=null) wake();
        }
        private void Hit(Sound id) { if (volume>0) bank[(int)id].At=0; }
        private void Cut(Sound id) { var v=bank[(int)id];v.At=v.Wave.Length; }
        private void Clear()
        {
            foreach(var v in bank) v.At=v.Wave.Length;
            foley.Clear();
            tower.Clear();
            music.Clear();
            voice.Clear();
            FlushQueue();
        }

        public void Apply(PlaySettings settings)
        {
            lock(gate)
            {
                volume=settings.Muted?0:settings.Volume/100.0;
                if(volume==0) Clear();
            }
        }

        public void Open(long roundId)
        {
            lock(gate)
            {
                Clear();
                lastTick=-1;
                round=roundId;
                hand=null;
                braking=false;
                inTower=listening=false;
                ride=floor=earliest=0;
                reader=new CueReader(roundId);
                tower.Open(roundId);
            }
        }

        public void Stop() { lock(gate) Clear(); }
        internal void Select(bool confirm) { lock(gate) Hit(confirm?Sound.Okay:Sound.Step); }
        internal void Clock(int second) { lock(gate) if(volume>0) foley.Clock(second); }

        private void EndAlerts()
        {
            for(int i=0;i<bank.Length;++i)
                if(i!=(int)Sound.Stamp) Cut((Sound)i);
            foley.Clear();
            tower.Clear();
            music.Clear();
            voice.Clear();
            FlushQueue();
        }

        private void Pulse(CuePulse p)
        {
            if(p.Tick<earliest) return;
            Cue flags=p.Flags;
            if((flags&Cue.OffDuty)!=0) Hit(Sound.Bell);
            if((flags&Cue.Load)!=0) Hit(Sound.Seat);
            if((flags&Cue.Delivered)!=0)
            {
                if(p.Actor!=null) Cut(Sound.Call);
                Hit(Sound.Stamp);
            }
            if((flags&Cue.Skid)!=0) Hit(Sound.Skid);
            if((flags&Cue.Recall)!=0) Hit(Sound.Call);
            if((flags&Cue.Wax)!=0) Hit(Sound.Wax);
            if((flags&Cue.Train)!=0) Hit(Sound.Chair);
            if((flags&Cue.Muted)!=0) Cut(Sound.Call);
            if((flags&Cue.Stopped)!=0) Cut(Sound.Chair);
            if((flags&(Cue.Rescue|Cue.Muted|Cue.Stopped))!=0) Hit(Sound.Okay);
            if((flags&(Cue.Nudge|Cue.Drop|Cue.Return))!=0) Hit(Sound.Soft);
        }

        public void Present(Snapshot state,OfficeEffects fx,int slot,bool brake)
        {
            Listen(state,fx,slot,brake,true,default(PlayerBody),default(CartBody),default(PassengerBody));
        }

        private int FirstAudibleTick(int now,int destination,bool moved)
        {
            const int circuit=4*LiftRide.Duration;
            if(lastTick<0) return 0;
            if(ride==0) return moved || now-lastTick>=circuit?now:0;
            // Before opening, the recorded floor is the departure floor.
            // During opening it is already the destination. A second
            // arrival on this floor needs four more complete rides.
            int landing=lastTick+ride;
            int expected=ride>LiftRide.Opening?(floor+1)%4:floor;
            if(destination!=expected || now-landing>=circuit) return now;
            return landing;
        }

        internal void Listen(Snapshot state,OfficeEffects fx,int slot,bool brake,bool focused,
            PlayerBody viewer,CartBody cart,PassengerBody runner,PassengerBody[] riders=null,PlayerBody[] people=null)
        {
            lock(gate)
            {
                if(reader==null || fx==null || state==null || state.RoundId!=round || fx.RoundId!=round ||
                    fx.Tick!=state.Tick || state.Tick<=lastTick) return;
                // A background LAN room keeps receiving frames. Consume its
                // edges silently instead of replaying them on focus return.
                inTower=fx.Tower!=null;
                bool moved=inTower && lastTick>=0 && floor!=viewer.Floor;
                bool depart=inTower && viewer.RideTicks>LiftRide.Opening && ride==0;
                bool audible=focused && (!inTower || state.Connected.Contains(slot));
                bool local=audible && (!inTower || viewer.RideTicks==0);
                if(inTower && (moved || depart || listening && !audible)) Clear();
                earliest=inTower?FirstAudibleTick(state.Tick,viewer.Floor,moved):0;
                reader.Read(fx,local?onPulse:null,audible?onTerminal:null,inTower?viewer.Floor:-1);
                if(inTower)
                {
                    bool doors=audible && volume>0 && !state.Finished;
                    tower.Observe(fx,viewer,riders,earliest,local && volume>0,doors && depart,
                        doors && moved && viewer.RideTicks<=LiftRide.Opening);
                    if(doors && local && fx.Showdown!=null)
                        tower.Showdown(state,fx,slot,riders,Math.Max(earliest,Math.Max(lastTick+1,state.Tick-10)));
                    bool panic=state.Remaining<=30*Round.TicksPerSecond ||
                        (fx.Showdown!=null && viewer.Floor>=0 && viewer.Floor<fx.Showdown.FloorCount &&
                        fx.Showdown.Floor(viewer.Floor).BossArchetype==BossKind.CeoMech &&
                        fx.Showdown.Floor(viewer.Floor).Boss.Alive);
                    music.Observe(MusicEnabled && local && volume>0 && !state.Finished && fx.Showdown!=null,panic);
                    voice.Observe(state,fx,slot,viewer,local && volume>0 && !state.Finished?people:null);
                    if(runner.Floor!=viewer.Floor) runner=default(PassengerBody);
                    if(cart.Floor!=viewer.Floor || cart.Riding) cart=default(CartBody);
                }
                string held;
                state.Holders.TryGetValue(slot,out held);
                if(local && volume>0 && !state.Finished && state.Connected.Contains(slot))
                {
                    if(lastTick>=0 && held!=null && held!=hand) Hit(Sound.Grab);
                    if(lastTick>=0 && held==Reach.Handle && brake && !braking) Hit(Sound.Brake);
                    foley.Observe(state.Tick,slot,viewer.Position,held==Reach.Handle,cart,runner,
                        inTower?fx.Tower.Map(viewer.Floor):null);
                }
                lastTick=state.Tick;
                floor=viewer.Floor;
                ride=viewer.RideTicks;
                listening=audible;
                hand=held;
                braking=brake && held==Reach.Handle;
            }
        }

        // Fill exactly the requested number of signed 16-bit mono samples.
        // Leave headroom for several edges at once, with a soft knee above -3 dB.
        public void Mix(short[] samples) { Fill(samples); }
        // Interleaved signed 16-bit L,R. Reject a partial frame before any
        // instrument can advance and desynchronise the two channels.
        public void MixStereo(short[] interleaved) { Fill(interleaved,true); }

        // Tag a block under the same lock as its samples. A menu switch can
        // otherwise reset the device one block too late and cut the new bell.
        internal int Fill(short[] samples,bool stereo=false)
        {
            if(stereo && (samples.Length&1)!=0) throw new ArgumentException("左右声道需要成对的样点");
            int channels=stereo?2:1;
            lock(gate)
            {
                for(int start=0;start<samples.Length;start+=bus.Length*channels)
                    MixBlock(samples,start,Math.Min(bus.Length,(samples.Length-start)/channels),stereo);
                return flush;
            }
        }

        private static short Limit(int value)
        {
            int extra=Math.Abs(value)-23000;
            if(extra>0) value=Math.Sign(value)*(23000+(int)(9200.0*extra/(9200+extra)));
            return (short)value;
        }

        private void MixBlock(short[] samples,int start,int n,bool stereo)
        {
            Array.Clear(bus,0,n);
            if(inTower || stereo) Array.Clear(side,0,n);
            var call=bank[(int)Sound.Call];
            int announcement=call.Wave.Length-call.At;
            var stamp=bank[(int)Sound.Stamp];
            int priority=Math.Max(announcement,stamp.Wave.Length-stamp.At);
            int foreground=0;
            foreach(var v in bank)
            {
                int count=Math.Min(n,v.Wave.Length-v.At);
                foreground=Math.Max(foreground,count);
                int duck=v==call || v==bank[(int)Sound.Stamp]?0:announcement;
                double gain=volume*v.Gain;
                for(int i=0;i<count;++i) bus[i]+=(int)(v.Wave[v.At++]*(i<duck?gain*.60:gain));
            }
            foley.Add(bus,n,volume,foreground);
            if(inTower)
            {
                tower.Add(bus,side,n,volume,priority,foreground);
                bool voiceAudible=false;
                voice.Add(bus,side,n,volume,out voiceAudible);
                if(MusicEnabled) music.Add(bus,side,n,volume,priority,(tower.Speaking || voiceAudible)?n:foreground);
            }
            for(int i=0;i<n;++i)
            {
                if(stereo)
                {
                    samples[start+2*i]=Limit(bus[i]-side[i]);
                    samples[start+2*i+1]=Limit(bus[i]+side[i]);
                }
                else samples[start+i]=Limit(bus[i]);
            }
        }
    }
}
