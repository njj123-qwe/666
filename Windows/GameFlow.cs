using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Owns the door, local round, menus and record write. Rendering is read-only.
    public sealed partial class GameFlow : IDisposable
    {
        private readonly PlayerProfile profile;
        private readonly FrameClock clock=new FrameClock();
        private readonly GameInput input=new GameInput();
        private readonly HashSet<Keys> down=new HashSet<Keys>();
        private readonly PlayerIntent[] commands=new PlayerIntent[1];
        private PassengerBody[] soundRiders;
        public readonly GameMixer Mixer;
        public readonly LocalSession Session;
        public readonly bool Tower;
        public readonly PlaySettings Settings;
        public readonly PlayHints Hints=new PlayHints();
        private int pressed=-1, returnFocus;
        private bool focused=true, dragging, release, touched, dirty;
        private double albumFlushAt;
        private string prompt="";
        private int promptTick, seatTick=-100, recoverTick=-100, bonusTick=-100;
        public GamePage Page {get;private set;}
        public int Selection {get;private set;}
        public double Seconds {get;private set;}
        public bool Exiting {get;private set;}
        public bool Playing {get{return focused && Page==GamePage.Playing && !Exiting;}}
        public bool RetryGrip {get;private set;}
        public bool MapOpen {get;private set;}
        public bool EmoteWheelOpen {get;private set;}
        public bool Rehearsal {get{return Tower && Session.Shift!=null && Session.Shift.Practice && !Session.Shift.Explore && !Session.Shift.IsCampaign && !Session.Shift.Slice;}}
        public bool FreeExplore {get{return Tower && Session.Shift!=null && Session.Shift.Explore;}}
        public bool InSlice {get{return Tower && Session.Shift!=null && Session.Shift.Slice;}}
        public CareerBook Career {get{return profile.Career;}}
        public int EarnedCoins {get;private set;}
        public HighlightKind RoundHighlight {get;private set;}
        public int RoundHighlightCount {get;private set;}
        public RoundAward FinalAward {get;private set;}
        public bool AlbumOpen {get;private set;}
        public int AlbumPage {get;private set;}
        internal string WardrobeNotice {get;private set;}
        private bool shiftHeld;
        internal void SetShiftHeld(bool held) { shiftHeld=held; }
        public int AlbumMask {get{return profile.Album.Mask;}}
        public int NewStamps {get;private set;}
        internal int StampAt {get;private set;}
        internal int StampIds {get;private set;}
        internal int GradeAt {get;private set;}
        public bool AlbumUnsaved {get{return profile.Album.Unsaved;}}
        private bool riding,bringingCart,gripped,explainedShot,directorWasAlive;
        private int floor,runVisitedMask,runModsMask,runApprovalsMask,runDirectorsDown;
        internal int FloorSince {get;private set;}
        public BestRun Best {get;private set;}
        internal bool SaveFailed {get;private set;}
        internal bool TicketFailed {get;private set;}
        internal bool ScoreFailed {get;private set;}
        internal string StorageNotice {get;private set;}
        internal readonly bool PracticeOnly;
        internal bool OnLesson {get;private set;}
        internal bool OnExploreCard {get;private set;}
        internal bool OnCampaignCard {get;private set;}
        internal bool OnSliceCard {get;private set;}
        public bool InCampaign {get{return Tower && Session.Shift!=null && Session.Shift.IsCampaign;}}
        internal CampaignLoadout[] CampaignCarry {get;private set;}
        internal int PendingCampaignStage {get;private set;}
        public int CampaignRunTicks {get;private set;}
        public int CampaignTotalTicks
        {
            get
            {
                int cur=0;
                if(InCampaign)
                {
                    if(Room!=null && Room.Frame!=null) cur=Room.Frame.State.Tick;
                    else if(Session!=null && Session.Simulation!=null) cur=Session.Simulation.Current.Tick;
                }
                return CampaignRunTicks+cur;
            }
        }
        public bool OnboardGrabbed {get;private set;}
        public bool OnboardHitBoss {get;private set;}
        public bool OnboardBoughtMod {get;private set;}
        public bool OnboardBossDown {get;private set;}
        public int RunBlasts {get;private set;}
        public int RunSlips {get;private set;}
        public int RunBossHits {get;private set;}
        public int RunBurnouts {get;private set;}
        public int RunGachaSpins {get;private set;}
        public ExitBetrayal FinalBetrayal {get;private set;}
        public bool LobbyRoam {get;private set;}
        public bool MouseLocked {get{return Playing || (Page==GamePage.Room && LobbyRoam && !AlbumOpen);}}
        public bool MicTransmitting {get{return mic!=null && mic.Transmitting;}}
        public float MicInputLevel {get{return mic==null?0f:mic.InputLevel;}}
        public bool PttHeld {get{return pttHeld;}}
        public bool GamepadConnected {get{return gamepad.Connected;}}
        public bool GamepadActive {get{return gamepad.Active;}}
        internal LobbyPlayground Lobby {get{return lobby;}}
        internal GameInput InputState {get{return input;}}
        internal bool SpaceHeld {get{return down.Contains(Keys.Space);}}
        internal bool ShiftHeld {get{return shiftHeld;}}
        internal double LobbyRenderFraction {get{return lobby!=null?lobby.RenderFraction:0;}}
        private LobbyPlayground lobby;
        private VoiceCapture mic;
        private readonly GamepadInput gamepad=new GamepadInput();
        private bool pttHeld;
        private int lastBlastSeenTick, lastSlipSeenTick, lastBossHitSeenTick, lastBurnoutSeenTick, lastBossOutSeenTick;
        internal double HitStopRemain { get; private set; }
        internal void ConsumeHitStop(double seconds) { if (seconds > 0) HitStopRemain = Math.Max(0, HitStopRemain - seconds); }
        internal void TriggerHitStop(double seconds) { if (!Settings.ReducedMotion && seconds > HitStopRemain) HitStopRemain = seconds; }
        public static string SpeedrunGrade(int ticks)
        {
            if(ticks<=0) return "B";
            if(ticks<27000) return "S+";
            if(ticks<36000) return "S";
            if(ticks<45000) return "A";
            return "B";
        }
        public int NextCampaignStage
        {
            get
            {
                int mask=profile.Career.CampaignClearedMask;
                for(int s=1;s<=5;++s) if((mask&(1<<(s-1)))==0) return s;
                return 5;
            }
        }
        internal bool Pressing {get{return pressed>=0 && pressed==Selection;}}
        internal bool Touched {get{return touched;}}
        internal int PromptTick {get{return promptTick;}}
        internal int SeatTick {get{return seatTick;}}
        internal int RecoverTick {get{return recoverTick;}}
        internal int BonusTick {get{return bonusTick;}}
        internal bool Brake {get{return commands[0].Brake;}}
        internal bool RecoverHeld {get{return commands[0].RecoverHeld;}}

        public GameFlow(Deck deck,PlayerProfile profile,GameMixer mixer) : this(deck,profile,mixer,"") {}

        public GameFlow(Deck deck,PlayerProfile profile,GameMixer mixer,string csv)
            : this(deck,profile,mixer,csv,false) {}

        internal GameFlow(Deck deck,PlayerProfile profile,GameMixer mixer,string csv,bool practiceOnly)
        {
            this.csv=csv;
            Notice="";
            Tower=deck.IsTower;
            PracticeOnly=practiceOnly;
            Session=new LocalSession(deck);
            this.profile=profile;
            clientDir=ClientSettings.ProfileDirectory(profile);
            Client=ClientSettings.Load(clientDir);
            Loc.Sync(Client);
            ActiveMsaa=Client.MsaaSamples;
            Mixer=mixer;
            Settings=profile.Load();
            Mixer.Apply(Settings);
        }

        internal void ToggleLanguage()
        {
            Client.Language=Client.Language==UiLang.En?UiLang.Zh:UiLang.En;
            Loc.Sync(Client);
            Notice="";
            WardrobeNotice="";
            clientDirty=true;
            Save();
            Mixer.Select(true);
        }

        internal void ToggleChaosFriendlyFire()
        {
            Client.ChaosFriendlyFire=!Client.ChaosFriendlyFire;
            if(Session!=null && Session.Simulation!=null)
                Session.Simulation.SetChaosFriendlyFire(Client.ChaosFriendlyFire);
            clientDirty=true;
            Save();
            Mixer.Select(true);
        }

        private EmoteKind SmartEmote()
        {
            var sim=Session!=null?Session.Simulation:null;
            var fx=Room!=null&&Room.Frame!=null?Room.Frame.Effects:(sim!=null?sim.Effects:null);
            var st=Room!=null&&Room.Frame!=null?Room.Frame.State:(sim!=null?sim.Current:null);
            int me=Room!=null?Room.Slot:0;
            if(fx!=null && fx.Showdown!=null && me>=0 && me<fx.Showdown.Count)
            {
                var kit=fx.Showdown.Kit(me);
                if(kit.Hurt(st.Tick) || kit.Tumbling(st.Tick) || kit.Slipping(st.Tick)) return EmoteKind.Help;
                if(st!=null && st.Holders.ContainsKey(me) && st.Holders[me]!=Reach.Handle) return EmoteKind.Catch;
                var rm=fx.Showdown.Floor(floor);
                if(rm.Boss.Alive || (fx.Showdown.DirectorFloor==floor && fx.Showdown.Director.Alive)) return EmoteKind.Boss;
            }
            return EmoteKind.GoLift;
        }

        private void Switch(GamePage page,int selected=0)
        {
            if(profile.Album.Dirty) profile.Album.Save();
            pendingSlide=0;
            MapOpen=AlbumOpen=EmoteWheelOpen=LobbyRoam=false;
            hostPasscodeFocused=false;
            WardrobeNotice="";
            OnLesson=OnExploreCard=OnCampaignCard=OnSliceCard=false;
            Page=page;
            if(page!=GamePage.Room) lobby=null;
            else if(Tower && Room!=null)
            {
                if(lobby==null) lobby=new LobbyPlayground(Room.ChaosFriendlyFire);
                else lobby.ResetClock();
            }
            if(mic!=null && page!=GamePage.Settings && Room==null) mic.Configure(false,false,false);
            Notice="";
            Selection=selected;
            pressed=-1;
            dragging=false;
            if(Room!=null) Room.CancelExit();
            Seconds=0;
            albumFlushAt=5;
            clock.Reset();
            input.Clear();
            ResetRenderHistory();
            ResetSlideGrace();
        }

        private void FlushAlbumIfDue()
        {
            if(profile.Album.Dirty && Seconds>=albumFlushAt)
            {
                profile.Album.Save();
                albumFlushAt=Seconds+5;
            }
        }

        private void Open()
        {
            Session.Open();
            if(Session.Simulation!=null)
            {
                Session.Simulation.SetChaosFriendlyFire(Client.ChaosFriendlyFire);
                if(profile.Career.EquippedPerk>0) Session.Simulation.ApplyPerk(0,profile.Career.EquippedPerk);
            }
            Begin(Session.Simulation.Current.RoundId);
            Present(null);
        }

        private void Begin(long id)
        {
            Switch(focused?GamePage.Playing:GamePage.Pause);
            Hints.Clear();
            NewStamps=StampIds=0;
            StampAt=GradeAt=-200;
            TicketFailed=ScoreFailed=false;
            StorageNotice="";
            seatTick=recoverTick=bonusTick=-100;
            touched=release=RetryGrip=false;
            riding=bringingCart=gripped=explainedShot=directorWasAlive=false;
            floor=runVisitedMask=runModsMask=runApprovalsMask=runDirectorsDown=0;
            EarnedCoins=RoundHighlightCount=0;
            RoundHighlight=HighlightKind.None;
            FinalAward=default(RoundAward);
            FinalBetrayal=default(ExitBetrayal);
            OnboardGrabbed=OnboardHitBoss=OnboardBoughtMod=OnboardBossDown=false;
            RunBlasts=RunSlips=RunBossHits=RunBurnouts=RunGachaSpins=0;
            lastBlastSeenTick=lastSlipSeenTick=lastBossHitSeenTick=lastBurnoutSeenTick=lastBossOutSeenTick=0;
            HitStopRemain=0;
            FloorSince=0;
            prompt="";
            promptTick=0;
            commands[0]=default(PlayerIntent);
            Subtitles.Clear();
            Mixer.Open(id);
        }

        private void Leave(GamePage next)
        {
            if(FreeExplore && (runVisitedMask!=0 || runModsMask!=0))
            {
                profile.Career.RecordRun(0,0,0,0,runVisitedMask,runModsMask);
                runVisitedMask=runModsMask=0;
            }
            if(Room!=null) {Room.Dispose();Room=null;}
            OffDuty.Net.SteamPlatform.LeaveMatchmakingLobby();
            if(mic!=null) mic.Configure(false,false,false);
            pttHeld=false;
            Mixer.ProximityVoiceEnabled=false;
            Mixer.Stop();
            Subtitles.Clear();
            Hints.Clear();
            Best=null;
            SaveFailed=false;
            Session.ReturnToLobby();
            Switch(next);
        }

        private void Pause()
        {
            if(Room==null && !Session.Pause()) return;
            release=Room!=null || (Session.Simulation.Current.Holders.ContainsKey(0) && !Settings.TapMode);
            Switch(GamePage.Pause);
            Mixer.Stop();
        }

        private void Resume()
        {
            if(Room!=null) {Switch(GamePage.Playing);return;}
            if(!Session.Resume()) return;
            Switch(GamePage.Playing);
            input.Clear(release || (!Settings.TapMode && Session.Simulation.Current.Holders.ContainsKey(0)));
            Present(null);
        }

        public void Focus(bool active)
        {
            if(focused==active) return;
            focused=active;
            if(!active)
            {
                if(Page==GamePage.Playing) Pause();
                AlbumOpen=false;
                pressed=-1;
                dragging=false;
                if(Room!=null) Room.DropShortcuts();
                down.Clear();
                pttHeld=false;
                if(mic!=null) mic.Configure(false,false,false);
                gamepad.StopRumble();
                input.Clear();
                Mixer.Stop();
            }
            clock.Reset();
        }

        public void Advance(TimeSpan elapsed)
        {
            OffDuty.Net.SteamPlatform.RunCallbacks();
            if(Page==GamePage.Door && Room==null && OffDuty.Net.SteamPlatform.PendingConnectLobbyId!=0)
                TryAutoJoinPendingSteamLobby();
            if(Exiting || (!focused && Room==null)) return;
            double previous=Seconds;
            Seconds+=Math.Max(0,elapsed.TotalSeconds);
            if(Page==GamePage.Door && Math.Floor(Seconds)>Math.Floor(previous))
                Mixer.Clock((int)Seconds);
            if(Room!=null) {AdvanceRoom(elapsed);FlushAlbumIfDue();return;}
            if(Page==GamePage.Reopen && Seconds>=.3-1e-8) {Open();return;}
            if(!Playing) return;
            int steps=clock.Advance(elapsed);
            if(clock.Fraction>0) sawFraction=true;
            for(int i=0;i<steps && Playing;++i)
            {
                var sim=Session.Simulation;
                var before=sim.Current;
                CapturePrevSolo(sim);
                commands[0]=input.Read(before.RoundId,0,before.Tick+1,Settings.TapMode);
                ApplySlideGrace(ref commands[0],before,0);
                Session.Tick(commands);
                Present(before);
                if(Session.Stage==SessionStage.Results)
                {
                    SaveResult(sim.Current);
                    Switch(GamePage.Results);
                }
            }
            FlushAlbumIfDue();
        }

        private static int CountBits(int mask)
        {
            int n=0;
            for(;mask!=0;mask&=mask-1) ++n;
            return n;
        }

        private void SaveResult(Snapshot state)
        {
            var shift=Session.Shift;
            if(Rehearsal || InSlice) {Best=null;return;}
            if(FreeExplore)
            {
                profile.Career.RecordRun(0,0,0,0,runVisitedMask,runModsMask);
                Best=null;
                return;
            }
            if(shift.IsCampaign)
            {
                Best=null;
                profile.Career.RecordRun(EarnedCoins,state.Delivered.Count,
                    CountBits(runApprovalsMask),runDirectorsDown,runVisitedMask,runModsMask);
                if(state.Passed || RoundHighlight==HighlightKind.CeoDefeated)
                    profile.Career.RecordCampaignClear(shift.CampaignStage);
                if(state.Passed)
                    CampaignRunTicks+=state.Tick;
                if(state.Passed && shift.CampaignStage<5 && Session.Simulation!=null && Session.Simulation.Effects.Showdown!=null)
                {
                    var sd=Session.Simulation.Effects.Showdown;
                    var carry=new CampaignLoadout[sd.Count];
                    for(int i=0;i<sd.Count;++i) carry[i]=CampaignLoadout.FromKit(sd.Kit(i));
                    CampaignCarry=carry;
                    PendingCampaignStage=shift.CampaignStage+1;
                    if(Room!=null && Room.IsHost)
                    {
                        Room.CampaignStage=PendingCampaignStage;
                        Room.CampaignCarry=carry;
                    }
                }
                else if(state.Passed && shift.CampaignStage>=5)
                {
                    CampaignCarry=null;
                    PendingCampaignStage=0;
                    if(Room!=null && Room.IsHost) Room.CampaignCarry=null;
                }
                else
                {
                    PendingCampaignStage=shift.CampaignStage;
                }
                OffDuty.Net.SteamPlatform.SyncFromProgress(AlbumMask,profile.Career.CampaignClearedMask,
                    RoundHighlight,FinalAward.StyleGrade);
                OffDuty.Net.SteamPlatform.CloudWriteText("career-summary.txt",
                    "coins="+profile.Career.LifetimeCoins+";campaign="+profile.Career.CampaignClearedMask+";stamps="+AlbumMask);
                return;
            }
            CampaignCarry=null;
            PendingCampaignStage=0;
            var history=profile.History;
            if(shift.Tower==null)
            {
                if(state.Recordable) SaveFailed=!history.Write(shift,state);
                Best=history.Read(shift);
                return;
            }
            // Only a host has a complete ticket. A timeout is still reproducible,
            // but only an eligible finish may touch a best-score file.
            FileRead ticket,score;
            history.ReadTrip(out ticket);
            Best=history.Read(shift,out score);
            TicketFailed=ticket==FileRead.Unavailable || !history.WriteTrip(shift);
            ScoreFailed=score==FileRead.Unavailable || state.Recordable && !history.Write(shift,state);
            SaveFailed=TicketFailed || ScoreFailed || dirty;
            if(!ScoreFailed && state.Recordable) Best=history.Read(shift);
            if(score==FileRead.Unavailable || ticket==FileRead.Unavailable)
                StorageNotice=Loc.T("Cannot access "+FilesAffected(ScoreFailed,TicketFailed)+" — check folder permissions",
                    "无法访问"+FilesAffected(ScoreFailed,TicketFailed)+"，请检查权限或关闭占用它的程序");
            else if(SaveFailed)
                StorageNotice=Loc.T("Failed to save "+FilesAffected(ScoreFailed,TicketFailed)+" — check disk space & permissions",
                    FilesAffected(ScoreFailed,TicketFailed)+"未保存，请检查存储空间和写入权限");
            else if(score==FileRead.Damaged && !state.Recordable)
                StorageNotice=Loc.T("Previous record damaged — will rebuild on next clear",
                    "旧成绩损坏，下次正常通关后重新记录");
            else if(score==FileRead.Damaged || ticket==FileRead.Damaged)
                StorageNotice=Loc.T("Rebuilt damaged "+FilesAffected(score==FileRead.Damaged,ticket==FileRead.Damaged)+" from this run",
                    "旧"+FilesAffected(score==FileRead.Damaged,ticket==FileRead.Damaged)+"损坏，已用本局数据重建");
            profile.Career.RecordRun(EarnedCoins,state.Delivered.Count,
                CountBits(runApprovalsMask),runDirectorsDown,runVisitedMask,runModsMask);
            if(Session.Shift!=null && Session.Shift.IsCampaign &&
                (state.Passed || RoundHighlight==HighlightKind.CeoDefeated))
                profile.Career.RecordCampaignClear(Session.Shift.CampaignStage);
            OffDuty.Net.SteamPlatform.SyncFromProgress(AlbumMask,profile.Career.CampaignClearedMask,
                RoundHighlight,FinalAward.StyleGrade);
            OffDuty.Net.SteamPlatform.CloudWriteText("career-summary.txt",
                "coins="+profile.Career.LifetimeCoins+";campaign="+profile.Career.CampaignClearedMask+";stamps="+AlbumMask);
        }

        private static string FilesAffected(bool score,bool trip)
        {
            if(Loc.IsEn) return score && trip?"record & replay":trip?"replay":score?"record":"settings";
            return score && trip?"成绩和复测单":trip?"复测单":score?"成绩":"设置";
        }

        private void Present(Snapshot before)
        {
            var sim=Session.Simulation;
            Observe(before,sim.Current,sim.Effects,sim.Player(0),sim.Cart,0,
                commands[0].GrabPressed,commands[0].SlidePressed);
        }

        private void Observe(Snapshot before,Snapshot state,OfficeEffects fx,PlayerBody p,CartBody cart,
            int slot,bool grab,bool slide,bool gripConfirmed=true,bool launched=false)
        {
            if(state.Holders.ContainsKey(slot) || state.Delivered.Count>0) OnboardGrabbed=true;
            if(fx.Showdown!=null)
            {
                var kit=fx.Showdown.Kit(slot);
                EarnedCoins=kit.Coins;
                runModsMask|=(int)kit.Mods & 63;
                if(kit.Mods!=ComboMod.None || kit.WeaponTier>0 || kit.Item!=Supply.None) OnboardBoughtMod=true;
                if(p.Floor>=0 && p.Floor<fx.Showdown.FloorCount)
                {
                    var rm=fx.Showdown.Floor(p.Floor);
                    if(rm.Boss.HitAt>0 || (rm.Boss.Maximum>0 && rm.Boss.Health<rm.Boss.Maximum)) OnboardHitBoss=true;
                    // Never micro-freeze on ordinary rapid hits (feels like stutter); reserve hit-stop for huge KOs & blasts!
                    if(fx.Showdown.SliceMode && fx.Showdown.Slice.BossStunAt>lastBossHitSeenTick)
                    {
                        lastBossHitSeenTick=fx.Showdown.Slice.BossStunAt;
                        ++RunBossHits;
                        gamepad.TriggerRumble(0.75,0.65,0.18);
                        TriggerHitStop(0.038);
                    }
                    else if(rm.Boss.HitAt>lastBossHitSeenTick) { lastBossHitSeenTick=rm.Boss.HitAt; ++RunBossHits; gamepad.TriggerRumble(0.32,0.48,0.08); }
                    if(rm.Boss.Maximum>0 && !rm.Boss.Alive)
                    {
                        OnboardBossDown=true;
                        if(rm.Boss.OutAt>lastBossOutSeenTick) { lastBossOutSeenTick=rm.Boss.OutAt; gamepad.TriggerRumble(0.85,0.90,0.22); TriggerHitStop(0.044); }
                    }
                }
                if(kit.Slipping(state.Tick) && state.Tick-lastSlipSeenTick>60) { lastSlipSeenTick=state.Tick; ++RunSlips; }
                if(kit.Downed(state.Tick) && state.Tick-lastBurnoutSeenTick>120) { lastBurnoutSeenTick=state.Tick; ++RunBurnouts; }
                for(int pi=0;pi<fx.Showdown.PropCount;++pi)
                {
                    var pr=fx.Showdown.Prop(pi);
                    if(pr.Kind==ChaosPropKind.BlastWave && pr.Born>lastBlastSeenTick)
                    {
                        lastBlastSeenTick=pr.Born;
                        ++RunBlasts;
                        gamepad.TriggerRumble(0.95,0.70,0.28);
                        if(pr.Floor==p.Floor && p.Position.DistanceTo(pr.Position)<14) TriggerHitStop(0.038);
                    }
                }
                if(commands[0].GachaPressed) ++RunGachaSpins;
                if(fx.Showdown.Highlight!=HighlightKind.None)
                {
                    RoundHighlight=fx.Showdown.Highlight;
                    RoundHighlightCount=fx.Showdown.HighlightCount;
                }
                FinalAward=RoundAward.Evaluate(fx.Showdown,slot);
                for(int fi=0;fi<fx.Showdown.FloorCount;++fi)
                    if(fx.Showdown.Floor(fi).Approved) runApprovalsMask|=1<<fi;
                if(fx.Showdown.Director.Alive) directorWasAlive=true;
                else if(directorWasAlive && fx.Showdown.Director.OutAt>0)
                {
                    runDirectorsDown++;
                    directorWasAlive=false;
                }
            }
            if(fx.Showdown!=null && !Rehearsal && !InSlice)
            {
                // Trusted-LAN assumption: in multiplayer, a guest's permanent album
                // is updated from host-authoritative showdown state. Mask against
                // StampBook.Valid (30 bits) so invalid high bits cannot corrupt it.
                int earned=(fx.Showdown.Kit(slot).Album & StampBook.Valid) & ~profile.Album.Mask;
                if(earned!=0)
                {
                    int level=StampBook.Level(AlbumMask);
                    NewStamps|=earned;
                    StampIds=earned;
                    StampAt=state.Tick;
                    profile.Album.Record(earned);
                    if(StampBook.Level(AlbumMask)>level) GradeAt=state.Tick;
                }
            }
            if(fx.Tower!=null)
            {
                var currentMap=fx.Tower.Map(p.Floor);
                if(currentMap!=null)
                {
                    int fbit=CareerBook.FloorBit(currentMap.Number);
                    if(fbit>=0) runVisitedMask|=1<<fbit;
                }
                string held;
                bringingCart=state.Holders.TryGetValue(slot,out held) && held==Reach.Handle;
                if(!bringingCart) input.SetBoost(false);
                // A slow client can skip the whole ride between two observations.
                if(riding!=(p.RideTicks>0) || floor!=p.Floor)
                {
                    if(p.RideTicks>0) FloorSince=state.Tick+p.RideTicks;
                    else if(!riding || FloorSince>state.Tick) FloorSince=state.Tick;
                    riding=p.RideTicks>0;
                    floor=p.Floor;
                    input.CrossFloor(bringingCart);
                    MapOpen=AlbumOpen=EmoteWheelOpen=false;
                    seatTick=recoverTick=bonusTick=-100;
                    grabPending=false;
                    pendingSlide=0;
                    slide=launched=false;
                    ResetRenderHistory();
                    ResetSlideGrace();
                }
            }
            UpdateReleaseGrace(before,state,fx,slot,slide,launched);
            // Only a local simulation sees the exact step before the click.
            // A guest's last displayed hand may belong to a previous grip.
            var hand=Room!=null && !Room.IsHost ? state : before;
            string prior;
            bool emptySlide=before!=null && slide && !launched &&
                (hand.Holders.TryGetValue(slot,out prior) ? prior==Reach.Handle :
                    fx.Showdown==null || !explainedShot || input.MouseHeld || grab);
            if(emptySlide && fx.Showdown!=null && fx.Showdown.Kit(slot).FiredAt>0) explainedShot=true;
            Hints.Present(state,p,cart,fx,Settings,slot,before!=null && grab,emptySlide,launched);
            PassengerBody[] riders=null;
            if(fx.Tower!=null)
            {
                if(Room!=null) riders=Room.Frame.Riders;
                else
                {
                    if(soundRiders==null || soundRiders.Length!=state.Total)
                        soundRiders=new PassengerBody[state.Total];
                    for(int i=0;i<state.Total;i++) soundRiders[i]=Session.Simulation.Passenger(i);
                    riders=soundRiders;
                }
            }
            Mixer.Listen(state,fx,slot,commands[0].Brake,focused && (fx.Tower==null || Playing),
                p,cart,ReturningRider(state),riders,Room!=null && Room.Frame!=null?Room.Frame.People:null);
            ObserveClientHud(state,fx,p,slot);
            if(before!=null)
            {
                var load=fx.Latest(Cue.Load,p.Floor);
                if(load.Flags!=Cue.None && load.Tick>=FloorSince) seatTick=load.Tick;
                if(cart.Floor==p.Floor && !cart.Riding && cart.RecoveryCooldown==CartRecovery.CooldownTicks)
                    recoverTick=state.Tick;
                if(state.Delivered.Count!=before.Delivered.Count)
                    bonusTick=PairDelivery(before,state,fx);
            }
            bool holding=state.Holders.ContainsKey(slot);
            touched|=holding;
            // Stamping or sliding a coworker can free the hand before mouse-up.
            // A successful grip stays successful for this entire button press.
            gripped|=gripConfirmed && holding;
            RetryGrip=gripConfirmed && input.MouseHeld && !Settings.TapMode && !(fx.Tower==null?holding:gripped);
            if(prompt!=Hints.Prompt) {prompt=Hints.Prompt;promptTick=state.Tick;}
        }

        private PassengerBody ReturningRider(Snapshot state)
        {
            ReturnState motion;
            string caller=state.Incident.Target;
            if(caller!=null && state.Returns.TryGetValue(caller,out motion) && motion.Walking)
                for(int i=0;i<state.Total;++i)
                {
                    var rider=Room==null?Session.Simulation.Passenger(i):Room.Frame.Riders[i];
                    if(rider.Id==caller) return rider;
                }
            return default(PassengerBody);
        }

        private static int PairDelivery(Snapshot before,Snapshot state,OfficeEffects fx)
        {
            // Stamped lasts just one tick. A guest may receive several frames
            // at once, so associate the actual score increase with the retained
            // delivery pulse, never the tick when its window caught up.
            int added=state.Delivered.Count-before.Delivered.Count;
            if(state.Finished || state.Points-before.Points!=100*added+30) return -100;
            var hit=fx.Latest(Cue.Delivered);
            if(hit.Tick<=before.Tick || hit.DeliveredCount<2) return -100;
            if(added-hit.DeliveredCount>=2)
            {
                // Two groups could have earned it. Only label the latest
                // group if both previously seated riders are in that group.
                int first=state.Delivered.Count-hit.DeliveredCount;
                if(state.Delivered.IndexOf(before.Seats[0])<first ||
                    state.Delivered.IndexOf(before.Seats[1])<first) return -100;
            }
            return hit.Tick;
        }

        public void Look(int dx,int dy)
        {
            if((Playing && !riding && !AlbumOpen) || (Page==GamePage.Room && LobbyRoam && !AlbumOpen))
                input.Look(dx,dy,Settings.Sensitivity,Client.InvertY);
        }

        internal void LookRadians(double yawDelta,double pitchDelta)
        {
            if((Playing && !riding && !AlbumOpen) || (Page==GamePage.Room && LobbyRoam && !AlbumOpen))
                input.LookRadians(yawDelta,pitchDelta);
        }

        internal void SetGamepadMove(double forward,double strafe)
        {
            input.SetGamepadMove(forward,strafe);
        }

        internal void PollGamepad(double dtSeconds)
        {
            if(focused && !Exiting) gamepad.Poll(this,dtSeconds);
        }

        internal void ToggleLobbyRoam()
        {
            if(Page!=GamePage.Room || !Tower || Room==null || Room.View!=null) return;
            if(lobby==null) lobby=new LobbyPlayground(Room.ChaosFriendlyFire);
            LobbyRoam=!LobbyRoam;
            EmoteWheelOpen=false;
            input.Clear();
            down.Clear();
            if(LobbyRoam)
            {
                lobby.ResetClock();
                Mixer.Open(lobby.Sim.Current.RoundId);
            }
            else Mixer.Stop();
        }

        private static bool IsShift(Keys key)
        {
            return key==Keys.ShiftKey || key==Keys.LShiftKey || key==Keys.RShiftKey;
        }

        public void Key(Keys key,bool held)
        {
            if(!focused || Exiting) return;
            if(!held)
            {
                if(IsShift(key)) shiftHeld=false;
                if(key==Keys.Z) { pttHeld=false; SyncMic(); }
                if(key==Keys.Tab && !Client.ToggleOverlays) MapOpen=false;
                if(key==Keys.B && !Client.ToggleOverlays) AlbumOpen=false;
                if(key==Keys.F9 && Room!=null) Room.CancelExit();
                if(down.Remove(key) && (Playing || (Page==GamePage.Room && LobbyRoam)))
                {
                    if(IsShift(key)) input.SetBoost(false);
                    else input.Key(key,false);
                }
                return;
            }
            if(!down.Add(key)) return;
            if(IsShift(key)) shiftHeld=true;
            if(key==Keys.Z && Room!=null && (Playing || (Page==GamePage.Room && LobbyRoam)))
            {
                pttHeld=true;
                SyncMic();
                return;
            }
            if(key==Keys.M && (Room!=null || Page==GamePage.Settings))
            {
                CycleVoiceMode();
                return;
            }
            if(Page==GamePage.Join && AddressKey(key)) return;
            if(Page==GamePage.Host && HostPasscodeKey(key)) return;
            if(Page==GamePage.Room && LobbyRoam && !AlbumOpen)
            {
                if(key==Keys.B && Tower)
                {
                    AlbumPage=2;
                    WardrobeNotice="";
                    AlbumOpen=true;
                    input.Clear();
                    return;
                }
                if(key==Keys.Tab || key==Keys.Escape)
                {
                    if(EmoteWheelOpen) EmoteWheelOpen=false;
                    else ToggleLobbyRoam();
                }
                else if(key==Keys.R && Room!=null) Room.ToggleReady();
                else if(key==Keys.Enter && Room!=null && Room.IsHost)
                {
                    if(Room.Open()) StartRoom();
                    else Notice=Room.Ready?Loc.T("Waiting for crew to ready up","请等队友准备"):Loc.T("Ready up first","请先准备");
                }
                else if(key==Keys.V)
                {
                    if(EmoteWheelOpen) { EmoteWheelOpen=false; input.TriggerEmote(EmoteKind.Nice); }
                    else EmoteWheelOpen=true;
                }
                else if(EmoteWheelOpen && key>=Keys.D1 && key<=Keys.D6)
                {
                    EmoteWheelOpen=false;
                    input.TriggerEmote((EmoteKind)(1+(key-Keys.D1)));
                }
                else if(IsShift(key)) input.SetBoost(true);
                else input.Key(key,true);
                return;
            }
            if(Page==GamePage.Room && !LobbyRoam && Tower && Room!=null && Room.View==null && key==Keys.Tab)
            {
                ToggleLobbyRoam();
                return;
            }
            // A press on an idle screen cannot veto a proposal that arrives
            // between this event and the next 20 ms input sample.
            if(key==Keys.Q && Room!=null) {Room.RequestContinue();return;}
            if(key==Keys.B && Tower && (Page==GamePage.Door || Page==GamePage.Room || Page==GamePage.Results ||
                Page==GamePage.Pause || (Playing && !riding)))
            {
                if(Client.ToggleOverlays && AlbumOpen) { AlbumOpen=false; return; }
                pressed=-1;
                // Keep the left hand on the chair but drop movement and
                // queued attacks as soon as the book covers the viewport.
                if(Playing) input.ClearExceptGrip();
                MapOpen=false;
                WardrobeNotice="";
                if(Page==GamePage.Room) AlbumPage=2;
                AlbumOpen=true;
                return;
            }
            if(AlbumOpen)
            {
                if(key==Keys.Escape) AlbumOpen=false;
                else if(key==Keys.D1) { AlbumPage=0; WardrobeNotice=""; Mixer.Select(false); }
                else if(key==Keys.D2) { AlbumPage=1; WardrobeNotice=""; Mixer.Select(false); }
                else if(key==Keys.D3) { AlbumPage=2; WardrobeNotice=""; Mixer.Select(false); }
                else if(key==Keys.Left) { AlbumPage=(AlbumPage+2)%3; WardrobeNotice=""; Mixer.Select(false); }
                else if(key==Keys.Right) { AlbumPage=(AlbumPage+1)%3; WardrobeNotice=""; Mixer.Select(false); }
                else if(Client.ToggleOverlays && key==Keys.Tab && Playing && !riding)
                {
                    AlbumOpen=false;
                    MapOpen=true;
                }
                return;
            }
            if(key==Keys.I && Page==GamePage.Room && Room!=null)
            {
                InviteSteamFriends();
                return;
            }
            if(key==Keys.L && (Page==GamePage.Door || Page==GamePage.Settings))
            {
                ToggleLanguage();
                return;
            }
            if(key==Keys.V && Tower && Page==GamePage.Door && Room==null && !PracticeOnly)
            {
                Session.Rehearse();
                Begin(Session.Simulation.Current.RoundId);
                Present(null);
                return;
            }
            if(key==Keys.X && Tower && Page==GamePage.Door && Room==null && !PracticeOnly)
            {
                Session.Explore();
                if(Session.Simulation!=null) Session.Simulation.SetChaosFriendlyFire(Client.ChaosFriendlyFire);
                Begin(Session.Simulation.Current.RoundId);
                Present(null);
                return;
            }
            if(key==Keys.J && Tower && Page==GamePage.Door && Room==null && !PracticeOnly)
            {
                Session.StartSlice();
                Begin(Session.Simulation.Current.RoundId);
                Present(null);
                return;
            }
            if(key==Keys.K && Tower && Page==GamePage.Door && Room==null && !PracticeOnly)
            {
                int stage=NextCampaignStage;
                if(stage<=1) { CampaignCarry=null; CampaignRunTicks=0; }
                PendingCampaignStage=0;
                Session.StartCampaign(stage,1,stage>1?CampaignCarry:null);
                if(Session.Simulation!=null)
                {
                    Session.Simulation.SetChaosFriendlyFire(Client.ChaosFriendlyFire);
                    if(profile.Career.EquippedPerk>0) Session.Simulation.ApplyPerk(0,profile.Career.EquippedPerk);
                }
                Begin(Session.Simulation.Current.RoundId);
                Present(null);
                return;
            }
            if(Playing)
            {
                if(key==Keys.Escape)
                {
                    if(EmoteWheelOpen) EmoteWheelOpen=false;
                    else if(Client.ToggleOverlays && MapOpen) MapOpen=false;
                    else Pause();
                }
                else if(key==Keys.F9 && Room!=null)
                {
                    if(Room.PressExit()) Leave(GamePage.Door);
                }
                else if(riding && !(bringingCart && key==Keys.LButton)) return;
                else if(key==Keys.Tab) MapOpen=Tower && !(Client.ToggleOverlays && MapOpen);
                else if(key==Keys.V && Tower)
                {
                    if(EmoteWheelOpen)
                    {
                        EmoteWheelOpen=false;
                        input.TriggerEmote(SmartEmote());
                    }
                    else EmoteWheelOpen=true;
                }
                else if(EmoteWheelOpen && key>=Keys.D1 && key<=Keys.D6)
                {
                    EmoteWheelOpen=false;
                    input.TriggerEmote((EmoteKind)(1+(key-Keys.D1)));
                }
                else if(IsShift(key))
                {
                    shiftHeld=true;
                    if(bringingCart) input.SetBoost(true);
                }
                else if(key==Keys.RButton && shiftHeld && Tower && !bringingCart)
                {
                    input.TriggerToss();
                }
                else
                {
                    if(key==Keys.LButton)
                    {
                        gripped=false;
                        // This physical press has no network sample yet.
                        if(Tower && Room!=null && !Room.IsHost) lastGrip=-1;
                    }
                    input.Key(key,true);
                }
                return;
            }
            if(key==Keys.Escape)
            {
                switch(Page)
                {
                    case GamePage.Door: Exiting=true; break;
                    case GamePage.Pause: Resume(); break;
                    case GamePage.Results:
                    case GamePage.Reopen: Leave(GamePage.Door); break;
                    case GamePage.Settings: CloseSettings(); break;
                    case GamePage.Room: Leave(GamePage.Door); break;
                    case GamePage.Connecting: Leave(GamePage.Join); break;
                    case GamePage.Host: Switch(GamePage.Lan); break;
                    case GamePage.Join: Switch(GamePage.Lan,1); break;
                    case GamePage.Lan: Switch(GamePage.Door,1); break;
                }
                return;
            }
            int count=MenuLayout.Count(Page,Room!=null && Room.IsHost);
            if(count==0) return;
            pressed=-1;
            dragging=false;
            if(key==Keys.Enter || key==Keys.Space) Confirm();
            else if(key==Keys.Home) Select(0);
            else if(key==Keys.End) Select(count-1);
            else if(key==Keys.Up) Select((Selection+count-1)%count);
            else if(key==Keys.Down || key==Keys.Tab) Select((Selection+1)%count);
            else if(key==Keys.Left || key==Keys.Right)
            {
                int sign=key==Keys.Right?1:-1;
                if(Page==GamePage.Settings && Selection<12) Adjust(sign);
                else Select((Selection+sign+count)%count);
            }
        }

        private void Select(int index)
        {
            if(index==Selection) return;
            Selection=index;
            SyncSettingsTab();
            Mixer.Select(false);
        }

        private void Confirm()
        {
            switch(Page)
            {
                case GamePage.Door:
                    if(Selection==0) Open();
                    else if(Selection==1) Switch(GamePage.Lan);
                    else if(Selection==2) ShowSettings();
                    else Exiting=true;
                    break;
                case GamePage.Pause:
                    if(Selection==0) Resume();
                    else if(Selection==1) ShowSettings();
                    else Leave(GamePage.Door);
                    break;
                case GamePage.Settings:
                    if(Selection==13) CloseSettings();
                    else if(Selection==12) {Settings.Reset();Client.Reset();clientDirty=true;Changed();}
                    else Adjust(1);
                    break;
                case GamePage.Results:
                    if(Room!=null && Selection==0) NextRoom();
                    else if(Room==null && Selection==0 && InSlice)
                    {
                        Mixer.Stop();
                        Subtitles.Clear();
                        Hints.Clear();
                        Best=null;
                        SaveFailed=false;
                        Session.ReturnToLobby();
                        Session.StartSlice();
                        Begin(Session.Simulation.Current.RoundId);
                        Present(null);
                    }
                    else if(Room==null && Selection==0 && PendingCampaignStage>0)
                    {
                        int nextStage=PendingCampaignStage;
                        var carry=CampaignCarry;
                        Mixer.Stop();
                        Subtitles.Clear();
                        Hints.Clear();
                        Best=null;
                        SaveFailed=false;
                        Session.ReturnToLobby();
                        Session.StartCampaign(nextStage,1,nextStage>1?carry:null);
                        if(Session.Simulation!=null)
                        {
                            Session.Simulation.SetChaosFriendlyFire(Client.ChaosFriendlyFire);
                            if(profile.Career.EquippedPerk>0) Session.Simulation.ApplyPerk(0,profile.Career.EquippedPerk);
                        }
                        Begin(Session.Simulation.Current.RoundId);
                        Present(null);
                    }
                    else
                    {
                        if(Selection!=0) { CampaignCarry=null; PendingCampaignStage=0; CampaignRunTicks=0; }
                        Leave(Selection==0?GamePage.Reopen:GamePage.Door);
                    }
                    break;
                default: RoomAction(); break;
            }
        }

        private void ShowSettings()
        {
            returnFocus=Selection;
            SettingsTab=0;
            Switch(GamePage.Settings);
            Mixer.Select(true);
        }

        private void CloseSettings()
        {
            Save();
            Switch(Session.Paused || Room!=null?GamePage.Pause:GamePage.Door,returnFocus);
            Mixer.Stop();
        }

        internal void Save()
        {
            if((profile.Album.Dirty || profile.Album.Unsaved) && profile.Album.Mask!=0) profile.Album.Save();
            if(clientDirty)
            {
                bool ok=ClientSettings.Save(clientDir,Client);
                if(!ok) SaveFailed=true;
                clientDirty=!ok;
            }
            if(!dirty) return;
            SaveFailed=!profile.Save(Settings);
            dirty=SaveFailed;
        }

        private void Changed()
        {
            dirty=true;
            if(!Settings.Subtitles) Subtitles.ClearLines();
            Mixer.Apply(Settings);
            Mixer.Select(true);
        }

        private void Adjust(int direction)
        {
            if(Selection>=7 && Selection<=11) { AdjustClientSetting(Selection,direction); return; }
            switch(Selection)
            {
                case 0:Settings.HorizontalFov+=direction*5;break;
                case 1:Settings.Sensitivity+=direction*5;break;
                case 2:Settings.TapMode=!Settings.TapMode;break;
                case 3:Settings.ReducedMotion=!Settings.ReducedMotion;break;
                case 4:Settings.Volume+=direction*5;break;
                case 5:Settings.Muted=!Settings.Muted;break;
                case 6:Settings.Subtitles=!Settings.Subtitles;break;
                default:return;
            }
            Changed();
        }

        private void Drag(double x)
        {
            double ratio=Math.Max(0,Math.Min(1,(x-MenuLayout.BarX)/MenuLayout.BarWidth));
            switch(Selection)
            {
                case 0:Settings.HorizontalFov=75+(int)Math.Round(30*ratio);break;
                case 1:Settings.Sensitivity=25+(int)Math.Round(225*ratio);break;
                case 4:Settings.Volume=(int)Math.Round(100*ratio);break;
                default:return;
            }
            dirty=true;
            Mixer.Apply(Settings);
        }

        public void Pointer(int x,int y,int width,int height)
        {
            if(!focused || Playing || Exiting || AlbumOpen) return;
            var layout=new MenuLayout(Page,width,height,Room!=null && Room.IsHost,SettingsTab);
            OnLesson=Tower && Room==null && !PracticeOnly && layout.OnRehearsal(x,y);
            OnExploreCard=Tower && Room==null && !PracticeOnly && layout.OnExplore(x,y);
            OnCampaignCard=Tower && Room==null && !PracticeOnly && layout.OnCampaign(x,y);
            OnSliceCard=Tower && Room==null && !PracticeOnly && layout.OnSlice(x,y);
            if(dragging) {Drag(layout.LocalX(x));return;}
            int next=layout.Hit(x,y);
            if(next>=0 && pressed<0) Select(next);
        }

        public void Click(bool held,int x,int y,int width,int height)
        {
            if(!focused || Exiting) return;
            if(AlbumOpen)
            {
                if(!held)
                {
                    down.Remove(Keys.LButton);
                    HandleAlbumClick(x,y,width,height);
                }
                else down.Add(Keys.LButton);
                return;
            }
            if(Playing || (Page==GamePage.Room && LobbyRoam)) {Key(Keys.LButton,held);return;}
            if(!held) down.Remove(Keys.LButton);
            var layout=new MenuLayout(Page,width,height,Room!=null && Room.IsHost,SettingsTab);
            bool lesson=Tower && Room==null && !PracticeOnly && layout.OnRehearsal(x,y);
            bool explore=Tower && Room==null && !PracticeOnly && layout.OnExplore(x,y);
            bool campaign=Tower && Room==null && !PracticeOnly && layout.OnCampaign(x,y);
            bool slice=Tower && Room==null && !PracticeOnly && layout.OnSlice(x,y);
            bool langBtn=layout.OnLanguage(x,y);
            bool colBtn=Tower && layout.OnCollection(x,y);
            int tab=Page==GamePage.Settings?layout.SettingsTabAt(x,y):-1;
            int lanExtra=layout.LanExtraAt(x,y);
            int next=lesson?-2:explore?-6:campaign?-9:slice?-23:langBtn?-7:colBtn?-8:tab>=0?-3-tab:lanExtra>=0?-lanExtra:layout.Hit(x,y);
            if(held)
            {
                if(!down.Add(Keys.LButton)) return;
                pressed=next;
                if(Page==GamePage.Host && lanExtra!=10) hostPasscodeFocused=false;
                if(next<0) return;
                Selection=next;
                double local=layout.LocalX(x);
                dragging=Page==GamePage.Settings && (next==0 || next==1 || next==4) &&
                    local>=MenuLayout.BarX-8 && local<=MenuLayout.BarX+MenuLayout.BarWidth+8;
                if(dragging) Drag(local);
                return;
            }
            int from=pressed;
            pressed=-1;
            if(dragging) {dragging=false; Drag(layout.LocalX(x));Mixer.Select(true);return;}
            if(lesson && from==next) {Key(Keys.V,true); Key(Keys.V,false); return;}
            if(explore && from==next) {Key(Keys.X,true); Key(Keys.X,false); return;}
            if(campaign && from==next) {Key(Keys.K,true); Key(Keys.K,false); return;}
            if(slice && from==next) {Key(Keys.J,true); Key(Keys.J,false); return;}
            if(langBtn && from==next) {ToggleLanguage(); return;}
            if(colBtn && from==next) {AlbumOpen=true; WardrobeNotice=""; Mixer.Select(false); return;}
            if(tab>=0 && from==next) {SwitchSettingsTab(tab); return;}
            if(lanExtra>=0 && from==next)
            {
                if(lanExtra==10) { hostPasscodeFocused=true; Notice=""; Mixer.Select(false); }
                else if(lanExtra==11) GenerateHostPasscode();
                else if(lanExtra==12) ClearHostPasscode();
                else if(lanExtra==13) ToggleAllowPublicHost();
                else if(lanExtra==14) ToggleAllowPublicJoin();
                else if(lanExtra==15) CopyInviteCode();
                else if(lanExtra==16) CycleRoomMode();
                else if(lanExtra==17) ToggleRoomFriendlyFire();
                else if(lanExtra==18) InviteSteamFriends();
                else if(lanExtra==19) ToggleChaosFriendlyFire();
                else if(lanExtra==20) ToggleLobbyRoam();
                else if(lanExtra==21) CycleVoiceMode();
                else if(lanExtra==22) { AlbumPage=2; AlbumOpen=true; WardrobeNotice=""; Mixer.Select(false); }
                return;
            }
            if(next!=from || next<0) return;
            if(Page==GamePage.Settings && (next==0 || next==1 || next==4))
                Adjust(layout.LocalX(x)<MenuLayout.BarX?-1:1);
            else if(Page!=GamePage.Join || next!=0) Confirm();
        }

        private void HandleAlbumClick(int x,int y,int width,int height)
        {
            int kind, index;
            if(!ShiftHud.AlbumHit(x,y,width,height,AlbumPage,out kind,out index)) return;
            if(kind==7)
            {
                AlbumOpen=false;
                Mixer.Select(false);
                return;
            }
            if(kind==1)
            {
                AlbumPage=index;
                WardrobeNotice="";
                Mixer.Select(false);
            }
            else if(kind==2)
            {
                if(profile.Career.BuyOrEquipSkin(index))
                {
                    WardrobeNotice=Loc.T("Equipped gloves · "+Loc.SkinName(index),"已装备手套皮肤 · "+Loc.SkinName(index));
                    Mixer.Select(true);
                }
                else
                {
                    WardrobeNotice=Loc.T("Need "+CareerBook.Skins[index].Cost+" coins for "+Loc.SkinName(index),
                        "摸鱼币不足，解锁“"+Loc.SkinName(index)+"”需要 "+CareerBook.Skins[index].Cost+" 币");
                    Mixer.Select(false);
                }
            }
            else if(kind==3)
            {
                if(profile.Career.BuyOrEquipTitle(index))
                {
                    string active=Loc.ActiveTitle(profile.Career);
                    WardrobeNotice=active!=null
                        ?Loc.T("Equipped title · "+active,"已佩戴荣誉称号 · "+active)
                        :Loc.T("Title cleared","已卸下荣誉称号");
                    Mixer.Select(true);
                }
                else
                {
                    WardrobeNotice=Loc.T("Need "+CareerBook.Titles[index].Cost+" coins for "+Loc.TitleName(index),
                        "摸鱼币不足，解锁“"+Loc.TitleName(index)+"”需要 "+CareerBook.Titles[index].Cost+" 币");
                    Mixer.Select(false);
                }
            }
            else if(kind==4)
            {
                if(profile.Career.BuyOrEquipHeadgear(index))
                {
                    WardrobeNotice=Loc.T("Equipped 3D headgear · "+Loc.HeadgearName(index),"已佩戴 3D 头饰 · "+Loc.HeadgearName(index));
                    Mixer.Select(true);
                }
                else
                {
                    WardrobeNotice=Loc.T("Need "+CareerBook.Headgears[index].Cost+" coins for "+Loc.HeadgearName(index),
                        "摸鱼币不足，解锁“"+Loc.HeadgearName(index)+"”需要 "+CareerBook.Headgears[index].Cost+" 币");
                    Mixer.Select(false);
                }
            }
            else if(kind==5)
            {
                if(profile.Career.BuyOrEquipCartSkin(index))
                {
                    WardrobeNotice=Loc.T("Equipped 3D cart skin · "+Loc.CartSkinName(index),"已换装 3D 推车涂装 · "+Loc.CartSkinName(index));
                    Mixer.Select(true);
                }
                else
                {
                    WardrobeNotice=Loc.T("Need "+CareerBook.CartSkins[index].Cost+" coins for "+Loc.CartSkinName(index),
                        "摸鱼币不足，解锁“"+Loc.CartSkinName(index)+"”需要 "+CareerBook.CartSkins[index].Cost+" 币");
                    Mixer.Select(false);
                }
            }
            else if(kind==6)
            {
                if(profile.Career.BuyOrEquipPerk(index))
                {
                    WardrobeNotice=Loc.T("Equipped Workplace Perk · "+Loc.PerkName(index),"已装备职场天赋 · "+Loc.PerkName(index));
                    Mixer.Select(true);
                }
                else
                {
                    WardrobeNotice=Loc.T("Need "+CareerBook.Perks[index].Cost+" coins for "+Loc.PerkName(index),
                        "摸鱼币不足，解锁“"+Loc.PerkName(index)+"”需要 "+CareerBook.Perks[index].Cost+" 币");
                    Mixer.Select(false);
                }
            }
        }
    }
}
