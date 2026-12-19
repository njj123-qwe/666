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
                    view,slot,settings.ReducedMotion);
                if(game.Page==GamePage.Playing)
                {
                    hud.Paint(frame.State,frame.Effects,cart,people[slot],slot,settings,game.Hints,false,game,
                        people,riders);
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
                game.Lobby.PrepareRender(game.Room,game.LobbyRoam,game.Seconds,settings,
                    out view,out cart,out people,out riders,out viewer);
                var lSim=game.Lobby.Sim;
                DrawWorld(width,height,lSim.Current,lSim.Effects,cart,people,riders,
                    view,viewer,settings.ReducedMotion);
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
                    view,0,settings.ReducedMotion);
                if(game.Page==GamePage.Playing)
                {
                    hud.Paint(sim.Current,sim.Effects,cart,people[0],0,settings,game.Hints,
                        game.Session.Shift.Practice,game,people,riders);
                    return;
                }
            }
            menu.Paint(game,layout);
            if(game.AlbumOpen) hud.Collection(game);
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
            PlayerBody[] people,PassengerBody[] riders,View view,int slot,bool reducedMotion)
        {
            view=ApplyCameraJuice(state,fx,people,view,slot,reducedMotion);
            var pose=scene.Draw(width,height,state,fx,cart,view,slot,reducedMotion);
            cast.Draw(state,fx,cart,people,riders,pose,slot,reducedMotion);
            if(slot>=0 && slot<people.Length) hud.Ride(people[slot],fx,reducedMotion);
        }

        private static View ApplyCameraJuice(Snapshot state,OfficeEffects fx,PlayerBody[] people,
            View view,int slot,bool reducedMotion)
        {
            if(reducedMotion || fx==null || fx.Showdown==null || state.Tick<=0 ||
                slot<0 || slot>=people.Length || slot>=fx.Showdown.Count) return view;
            var me=people[slot];
            if(me.RideTicks>0) return view;
            var sd=fx.Showdown;
            int tick=state.Tick;
            var kit=sd.Kit(slot);
            double roll=0, sx=0, sy=0, sz=0, fovPunch=0;
            if(kit.Downed(tick))
            {
                roll+=.26*Math.Sin(tick*.18);
                sy-=0.52;
            }
            else if(kit.Tumbling(tick))
            {
                roll+=Math.Sin(tick*.42)*.24;
                sy+=Math.Abs(Math.Sin(tick*.35))*.14;
            }
            else if(kit.Slipping(tick))
            {
                roll+=Math.Sin(tick*.55)*.14;
                sy-=0.07;
            }
            double shake=0;
            for(int i=0;i<sd.PropCount;++i)
            {
                var pr=sd.Prop(i);
                if(pr.Kind!=ChaosPropKind.BlastWave || pr.Floor!=me.Floor) continue;
                int age=tick-pr.Born;
                if(age<0 || age>=22) continue;
                double d=me.Position.DistanceTo(pr.Position);
                if(d>14) continue;
                double amp=(1-age/22.0)*(1-d/15.0)*.14;
                if(amp>shake) shake=amp;
                if(age<4 && d<12) fovPunch=Math.Max(fovPunch,5.2*(1-age/4.0));
            }
            if(me.Floor>=0 && me.Floor<sd.FloorCount)
            {
                var room=sd.Floor(me.Floor);
                if(room.Boss.OutAt>0 && tick-room.Boss.OutAt>=0 && tick-room.Boss.OutAt<6)
                {
                    double f=1-(tick-room.Boss.OutAt)/6.0;
                    fovPunch=Math.Max(fovPunch,6.0*f);
                    shake=Math.Max(shake,.12*f);
                }
                if(room.Boss.Impact>0 && tick-room.Boss.Impact>=0 && tick-room.Boss.Impact<16 &&
                    room.Boss.Impact-room.Boss.WindUp==Manager.Duration(Strike.Seal))
                {
                    double d=me.Position.DistanceTo(room.Boss.Aim);
                    if(d<12)
                    {
                        double mult=room.BossArchetype==BossKind.CeoMech?.16:.10;
                        double amp=(1-(tick-room.Boss.Impact)/16.0)*(1-d/13.0)*mult;
                        if(amp>shake) shake=amp;
                    }
                }
            }
            if(kit.HitAt>0 && tick-kit.HitAt>=0 && tick-kit.HitAt<3)
                fovPunch=Math.Max(fovPunch,2.6*(1-(tick-kit.HitAt)/3.0));
            if(sd.DirectorFloor==me.Floor && sd.Director.Impact>0 && tick-sd.Director.Impact>=0 &&
                tick-sd.Director.Impact<18 && sd.Director.Impact-sd.Director.WindUp==Manager.Duration(Strike.Audit))
            {
                double d=me.Position.DistanceTo(sd.Director.Aim);
                if(d<14)
                {
                    double amp=(1-(tick-sd.Director.Impact)/18.0)*(1-d/15.0)*.13;
                    if(amp>shake) shake=amp;
                }
            }
            if(shake>.001)
            {
                sx+=Math.Sin(tick*1.9)*shake;
                sy+=Math.Cos(tick*2.5)*shake*.75;
                sz+=Math.Sin(tick*2.3+1.1)*shake;
                roll+=Math.Sin(tick*1.7)*shake*.65;
            }
            if(roll==0 && sx==0 && sy==0 && sz==0 && fovPunch==0) return view;
            return new View(view.Eye+new V3(sx,sy,sz),view.Yaw,view.Pitch,Math.Max(55,view.Fov-fovPunch),view.Floor,view.RideTicks,roll);
        }

        public void Reset() {cast.Reset();}

        public void Dispose()
        {
            if(markEn!=null) markEn.Dispose();
            if(markZh!=null) markZh.Dispose();
            if(cast!=null) cast.Dispose();
            if(scene!=null) scene.Dispose();
        }
    }
}
