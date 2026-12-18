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
            var pose=scene.Draw(width,height,state,fx,cart,view,slot,reducedMotion);
            cast.Draw(state,fx,cart,people,riders,pose,slot,reducedMotion);
            hud.Ride(people[slot],fx,reducedMotion);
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
