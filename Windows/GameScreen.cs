using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One screen per WGL context. Reuse across rounds and menu transitions.
    public sealed class GameScreen : IDisposable
    {
        private readonly Canvas3D g;
        private readonly OfficeScene scene;
        private readonly OfficeCast cast;
        private readonly Canvas3D.Texture markEn, markZh;
        private readonly MenuDisplay menu;
        private readonly ShiftHud hud;
        internal readonly FirstPersonFeel Feel=new FirstPersonFeel();

        public GameScreen(Canvas3D canvas)
        {
            g=canvas;
            try
            {
                scene=new OfficeScene(g);
                cast=new OfficeCast(g);
                scene.BuildDoor();
                markEn=TitleMark.Bake(g,UiLang.En);
                markZh=TitleMark.Bake(g,UiLang.Zh);
                menu=new MenuDisplay(g,markEn,markZh);
                hud=new ShiftHud(g);
            }
            catch {Dispose();throw;}
        }

        public void Draw(int width,int height,GameFlow game)
        {
            Loc.Sync(game.Client);
            var sim=game.Session.Simulation;
            var settings=game.Settings;
            cast.CollectorLevel=game.Tower?StampBook.Level(game.AlbumMask):0;
            cast.GloveSkinIndex=game.Career!=null?game.Career.EquippedSkin:0;
            int myHeadgear=game.Career!=null?game.Career.EquippedHeadgear:0;
            cast.HeadgearIndex=myHeadgear;
            int mySlot=game.Room!=null?game.Room.Slot:0;
            for(int s=0;s<4;++s)
            {
                if(game.Room!=null && game.Room.Voice!=null)
                {
                    var cp=game.Room.Voice.Profile(s);
                    cast.SlotHeadgears[s]=cp.Valid?cp.Headgear:(s==mySlot?myHeadgear:0);
                }
                else cast.SlotHeadgears[s]=s==mySlot?myHeadgear:0;
            }
            scene.CartSkinIndex=game.Career!=null?game.Career.EquippedCart:0;
            if(game.Room!=null && game.Room.Voice!=null)
            {
                var hp=game.Room.Voice.Profile(0);
                if(hp.Valid && !game.Room.IsHost) scene.CartSkinIndex=hp.CartSkin;
            }
            var layout=new MenuLayout(game.Page,width,height,game.Room!=null && game.Room.IsHost,game.SettingsTab);
            if(game.Room!=null && game.Room.View!=null)
            {
                var room=game.Room;
                var frame=room.View;
                int slot=room.Slot;
                View view;
                CartBody cart;
                PlayerBody[] people;
                PassengerBody[] riders;
                game.PrepareRoomRender(frame,slot,room.IsHost,out view,out cart,out people,out riders);
                DrawWorld(width,height,frame.State,frame.Effects,cart,people,riders,
                    view,slot,settings.ReducedMotion,game.Seconds,room.IsHost?game.RenderFraction:0,
                    game.Playing && !game.AlbumOpen,game.SpaceHeld,game.ShiftHeld);
                if(game.Page==GamePage.Playing)
                {
                    hud.Paint(frame.State,frame.Effects,cart,people[slot],slot,settings,game.Hints,false,game,
                        people,riders);
                    if(game.AlbumOpen && game.AlbumPage==2) DrawWardrobeTurntable(width,height,game);
                    return;
                }
            }
            else if(game.Page==GamePage.Room && game.Room!=null && game.Room.View==null && game.Lobby!=null)
            {
                View view;
                CartBody cart;
                PlayerBody[] people;
                PassengerBody[] riders;
                int viewer;
                game.Lobby.PrepareRender(game.Room,game.LobbyRoam,game.Seconds,settings,game.InputState,
                    out view,out cart,out people,out riders,out viewer);
                var lSim=game.Lobby.Sim;
                DrawWorld(width,height,lSim.Current,lSim.Effects,cart,people,riders,
                    view,viewer,settings.ReducedMotion,game.Seconds,game.LobbyRenderFraction,
                    game.LobbyRoam && !game.AlbumOpen,game.SpaceHeld,game.ShiftHeld);
            }
            else if(sim==null)
            {
                Reset();
                double time=settings.ReducedMotion?0:game.Seconds;
                double scale=new MenuLayout(GamePage.Door,width,height).Scale;
                scene.DoorDraw(width,height,scale,time,game.Tower);
                cast.ShowBadge(time);
            }
            else
            {
                View view;
                CartBody cart;
                PlayerBody[] people;
                PassengerBody[] riders;
                game.PrepareSoloRender(sim,out view,out cart,out people,out riders);
                DrawWorld(width,height,sim.Current,sim.Effects,cart,people,riders,
                    view,0,settings.ReducedMotion,game.Seconds,game.RenderFraction,
                    game.Playing && !game.AlbumOpen,game.SpaceHeld,game.ShiftHeld);
                if(game.Page==GamePage.Playing)
                {
                    hud.Paint(sim.Current,sim.Effects,cart,people[0],0,settings,game.Hints,
                        game.Session.Shift.Practice,game,people,riders);
                    if(game.AlbumOpen && game.AlbumPage==2) DrawWardrobeTurntable(width,height,game);
                    return;
                }
            }
            menu.Paint(game,layout);
            if(game.AlbumOpen)
            {
                hud.Collection(game);
                if(game.AlbumPage==2) DrawWardrobeTurntable(width,height,game);
            }
        }

        private void DrawWardrobeTurntable(int width,int height,GameFlow game)
        {
            if(game==null || game.Career==null) return;
            double scale=Math.Min(Math.Max(1,width)/1248.0,Math.Max(1,height)/704.0);
            double ox=width*.5/scale-596, oy=height*.5/scale-329;
            var stage=ShiftHud.WardrobeStageRect();
            int vx=(int)Math.Round((ox+stage.X+8)*scale);
            int vw=(int)Math.Round((stage.Width-16)*scale);
            int topPx=(int)Math.Round((oy+stage.Y+42)*scale);
            int vh=(int)Math.Round((stage.Height-110)*scale);
            int vy=height-(topPx+vh);
            if(vw<24 || vh<24) return;
            double spin=game.Settings.ReducedMotion?.36:(.32+game.Seconds*.78);
            var cam=new View(new V3(0,1.42,3.62),0,-.16,42,0,0);
            g.BeginSubViewport(vx,vy,vw,vh,cam);
            try
            {
                scene.DrawWardrobeStageCart(spin,game.Career.EquippedCart);
                cast.DrawWardrobeHero(spin,(int)(game.Seconds*50),game.Career.EquippedHeadgear,game.Settings.ReducedMotion);
            }
            finally
            {
                g.EndSubViewport();
            }
        }

        // Same art and HUD for a LAN snapshot. This path owns no local round
        // and cannot advance the authoritative clock or emit audio.
        public void DrawRound(int width,int height,Snapshot state,OfficeEffects fx,CartBody cart,
            PlayerBody[] people,PassengerBody[] riders,int slot,PlaySettings settings,PlayHints hints,bool practice=false)
        {
            var player=people[slot];
            var view=new View(player,settings.HorizontalFov);
            DrawWorld(width,height,state,fx,cart,people,riders,view,slot,settings.ReducedMotion);
            if(!state.Finished) hud.Paint(state,fx,cart,player,slot,settings,hints,practice,null,people,riders);
        }

        private void DrawWorld(int width,int height,Snapshot state,OfficeEffects fx,CartBody cart,
            PlayerBody[] people,PassengerBody[] riders,View view,int slot,bool reducedMotion,
            double renderSeconds=0,double renderAlpha=0,bool liveFirstPerson=false,bool spaceHeld=false,bool shiftHeld=false)
        {
            double smoothTick=state.Tick+Math.Max(0,Math.Min(1,renderAlpha));
            if(liveFirstPerson && slot>=0 && slot<people.Length)
            {
                string held;
                bool driving=state.Holders.TryGetValue(slot,out held) && held==Reach.Handle;
                Feel.Step(renderSeconds,view,people[slot],driving,spaceHeld,shiftHeld,reducedMotion);
                if(!reducedMotion)
                    view=new View(
                        view.Eye+new V3(Feel.EyeOffsetX,Feel.EyeOffsetY,Feel.EyeOffsetZ),
                        view.Yaw,view.Pitch,
                        Math.Max(55,Math.Min(116,view.Fov+Feel.FovOffset)),
                        view.Floor,view.RideTicks,view.Roll+Feel.RollOffset);
                cast.Feel=Feel;
            }
            else
            {
                cast.Feel=null;
            }
            cast.RenderTime=smoothTick;
            cast.RenderAlpha=Math.Max(0,Math.Min(1,renderAlpha));
            scene.RenderAlpha=cast.RenderAlpha;
            view=ApplyCameraJuice(state,fx,cart,people,view,slot,reducedMotion,smoothTick);
            var pose=scene.Draw(width,height,state,fx,cart,view,slot,reducedMotion);
            cast.Draw(state,fx,cart,people,riders,pose,slot,reducedMotion);
            if(slot>=0 && slot<people.Length) hud.Ride(people[slot],fx,reducedMotion);
        }

        private static View ApplyCameraJuice(Snapshot state,OfficeEffects fx,CartBody cart,PlayerBody[] people,
            View view,int slot,bool reducedMotion,double smoothTick)
        {
            if(reducedMotion || fx==null || fx.Showdown==null || state.Tick<=0 ||
                slot<0 || slot>=people.Length || slot>=fx.Showdown.Count) return view;
            var me=people[slot];
            if(me.RideTicks>0) return view;
            var sd=fx.Showdown;
            int tick=state.Tick;
            var kit=sd.Kit(slot);
            double roll=0, sx=0, sy=0, sz=0, fovPunch=0, pitchKick=0, fovBoost=0;
            // Weapon-specific crisp camera pitch recoil & micro-roll when firing (continuous high-refresh decay!)
            if(kit.FiredAt>0 && smoothTick-kit.FiredAt>=0 && smoothTick-kit.FiredAt<7.0)
            {
                double f=1.0-(smoothTick-kit.FiredAt)/7.0;
                double recoil=f*f;
                switch(kit.Weapon)
                {
                    case Weapon.Cannon: pitchKick+=.052*recoil; roll+=.022*recoil; fovPunch=Math.Max(fovPunch,3.2*recoil); break;
                    case Weapon.Pan: pitchKick+=.030*recoil; roll-=.045*recoil; break;
                    case Weapon.Shredder: pitchKick+=.026*recoil; roll+=Math.Sin(smoothTick*2.4)*.018*recoil; break;
                    case Weapon.Stapler: pitchKick+=.014*recoil; break;
                    default: pitchKick+=.018*recoil; roll-=.012*recoil; break;
                }
            }
            // Dynamic Speed FOV Boost during Rush, Overclock, JetCart turbo & high-speed cart drift!
            string held;
            bool driving=state.Holders.TryGetValue(slot,out held) && held==Reach.Handle;
            if(kit.RushUntil>tick) fovBoost=Math.Max(fovBoost,6.5);
            if(kit.HasMod(ComboMod.Overclock)) fovBoost=Math.Max(fovBoost,4.0);
            if(driving && cart.Velocity.Length>4.2)
                fovBoost=Math.Max(fovBoost,Math.Min(8.5,(cart.Velocity.Length-4.2)*1.9));
            if(kit.Downed(tick))
            {
                roll+=.26*Math.Sin(smoothTick*.18);
                sy-=0.52;
            }
            else if(kit.Tumbling(tick))
            {
                roll+=Math.Sin(smoothTick*.42)*.24;
                sy+=Math.Abs(Math.Sin(smoothTick*.35))*.14;
            }
            else if(kit.Slipping(tick))
            {
                roll+=Math.Sin(smoothTick*.55)*.14;
                sy-=0.07;
            }
            double shake=0;
            for(int i=0;i<sd.PropCount;++i)
            {
                var pr=sd.Prop(i);
                if(pr.Kind!=ChaosPropKind.BlastWave || pr.Floor!=me.Floor) continue;
                double age=smoothTick-pr.Born;
                if(age<0 || age>=22.0) continue;
                double d=me.Position.DistanceTo(pr.Position);
                if(d>14) continue;
                double amp=(1-age/22.0)*(1-d/15.0)*.16;
                if(amp>shake) shake=amp;
                if(age<5.0 && d<12) fovPunch=Math.Max(fovPunch,6.2*(1-age/5.0));
            }
            if(me.Floor>=0 && me.Floor<sd.FloorCount)
            {
                var room=sd.Floor(me.Floor);
                if(room.Boss.OutAt>0 && smoothTick-room.Boss.OutAt>=0 && smoothTick-room.Boss.OutAt<8.0)
                {
                    double f=1-(smoothTick-room.Boss.OutAt)/8.0;
                    fovPunch=Math.Max(fovPunch,7.0*f);
                    shake=Math.Max(shake,.15*f);
                }
                if(room.Boss.Impact>0 && smoothTick-room.Boss.Impact>=0 && smoothTick-room.Boss.Impact<16.0 &&
                    room.Boss.Impact-room.Boss.WindUp==Manager.Duration(Strike.Seal))
                {
                    double d=me.Position.DistanceTo(room.Boss.Aim);
                    if(d<12)
                    {
                        double mult=room.BossArchetype==BossKind.CeoMech?.18:.11;
                        double amp=(1-(smoothTick-room.Boss.Impact)/16.0)*(1-d/13.0)*mult;
                        if(amp>shake) shake=amp;
                    }
                }
            }
            if(kit.HitAt>0 && smoothTick-kit.HitAt>=0 && smoothTick-kit.HitAt<4.0)
                fovPunch=Math.Max(fovPunch,3.0*(1-(smoothTick-kit.HitAt)/4.0));
            if(sd.DirectorFloor==me.Floor && sd.Director.Impact>0 && smoothTick-sd.Director.Impact>=0 &&
                smoothTick-sd.Director.Impact<18.0 && sd.Director.Impact-sd.Director.WindUp==Manager.Duration(Strike.Audit))
            {
                double d=me.Position.DistanceTo(sd.Director.Aim);
                if(d<14)
                {
                    double amp=(1-(smoothTick-sd.Director.Impact)/18.0)*(1-d/15.0)*.14;
                    if(amp>shake) shake=amp;
                }
            }
            if(shake>.001)
            {
                sx+=Math.Sin(smoothTick*1.9)*shake;
                sy+=Math.Cos(smoothTick*2.5)*shake*.75;
                sz+=Math.Sin(smoothTick*2.3+1.1)*shake;
                roll+=Math.Sin(smoothTick*1.7)*shake*.72;
            }
            if(roll==0 && sx==0 && sy==0 && sz==0 && fovPunch==0 && pitchKick==0 && fovBoost==0) return view;
            double finalFov=Math.Max(55,Math.Min(116,view.Fov-fovPunch+fovBoost));
            double finalPitch=Math.Max(-1.35,Math.Min(1.35,view.Pitch+pitchKick));
            return new View(view.Eye+new V3(sx,sy,sz),view.Yaw,finalPitch,finalFov,view.Floor,view.RideTicks,view.Roll+roll);
        }

        public void Reset() {cast.Reset(); Feel.Reset();}

        public void Dispose()
        {
            if(markEn!=null) markEn.Dispose();
            if(markZh!=null) markZh.Dispose();
            if(cast!=null) cast.Dispose();
            if(scene!=null) scene.Dispose();
        }
    }
}
