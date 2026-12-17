using System;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4InputCase
    {
        internal static GameFlow Make(OfficeAssets assets, string folder = null, Roster roster = null)
        {
            return new GameFlow(new Deck(roster ?? assets.Roster, 171),
                new PlayerProfile(folder == null ? null : Path.GetFullPath(folder)), new GameMixer(assets));
        }

        internal static void Press(GameFlow game, Keys key)
        {
            game.Key(key,true);
            game.Key(key,false);
        }

        internal static void Wait(GameFlow game, int ticks)
        {
            for (int i=0; i<ticks; ++i) game.Advance(TimeSpan.FromMilliseconds(20));
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            var game = Make(assets);
            Check.That(game.Session.Simulation == null && game.Hints.Gear == "" && game.Hints.Caption == "" &&
                game.Hints.Warning == "" && game.Session.Shift == null, "Door disclosed a shift");
            game.Look(80,60);
            game.Key(Keys.Enter,true);
            game.Key(Keys.Enter,true);
            var sim = game.Session.Simulation;
            Check.That(sim != null && sim.Current.Tick == 0 && game.Hints.Gear == "" &&
                game.Hints.Prompt.Contains("按住左键"), "Opening not a clean first step");
            game.Key(Keys.Enter,false);
            Check.Near(-28*Math.PI/180, sim.Player(0).Yaw, "Menu mouse carried over");
            game.Key(Keys.W,true);
            game.Key(Keys.LButton,true);
            Wait(game,12);
            Check.That(game.Hints.HighlightTarget=="A" && sim.Current.Holders.Count==0 && game.RetryGrip,
                "Holding too early should teach re-press, never auto-grab");
            game.Key(Keys.W,false);
            game.Key(Keys.LButton,false);
            Wait(game,1);
            Press(game, Keys.LButton);
            game.Advance(TimeSpan.FromMilliseconds(7));
            game.Advance(TimeSpan.FromMilliseconds(13));
            Check.That(sim.Current.Holders[0]=="A", "A brief click between ticks was lost");
            Wait(game,1);
            Check.That(sim.Current.Holders.Count==0, "A brief click jammed on release");
            game.Key(Keys.LButton,true);
            Wait(game,1);
            Check.That(sim.Current.Holders[0]=="A", "Cannot re-grab");
            game.Key(Keys.W,true);
            game.Look(70,24);
            game.Focus(false);
            Wait(game,10);
            Check.That(game.Session.Paused && sim.Current.Tick==16 && !game.Playing, "Window loss did not freeze solo play");
            game.Look(200,40);
            Press(game,Keys.Enter);
            game.Focus(true);
            Wait(game,3);
            Check.That(game.Session.Paused, "Reactivation implicitly resumed");
            var p=sim.Player(0);
            Press(game,Keys.Escape);
            Wait(game,2);
            Check.Near(0,sim.Player(0).Position.DistanceTo(p.Position),"Keys stayed down after focus loss");
            Check.Near(p.Yaw,sim.Player(0).Yaw,"Mouse accumulated in background");
            Check.That(sim.Current.Holders.Count==0, "Hand stuck holding after focus loss");
            game.Look(4000,5);
            game.Look(64,15);
            Wait(game,1);
            var camera=sim.Player(0);
            Check.Near(0,Math.Sin((camera.Yaw-p.Yaw-10.16)/2),"Dropped multi-turn input");
            Check.Near(-.15,camera.Pitch,"Look down axis");
            Press(game,Keys.Escape);
            Press(game,Keys.End);
            Press(game,Keys.Enter);
            Check.That(game.Session.Simulation==null && game.Page==GamePage.Door && game.Hints.Prompt=="",
                "Pause exit leaked the world");
            CheckOptions(assets);
            CheckEdges(assets);
            CheckEnd(assets);
            CheckLateWarnings(assets);
            Console.WriteLine("PASS door secrecy, taps, early press, focus reset, settings and exit, timeout/rematch edges");
        }

        private static void CheckEdges(OfficeAssets assets)
        {
            var input=new GameInput();
            foreach(Keys key in new[]{Keys.E,Keys.Space,Keys.R,Keys.Q,Keys.RButton})
            {
                input.Key(key,true);
                input.Key(key,false);
            }
            var tap=input.Read(1,0,1,false);
            Check.That(tap.UseHeld && tap.Brake && tap.RecoverHeld && tap.Cancel && !tap.GrabPressed,
                "Short E / brake / R / Q edges lost, or right button grabbed");
            var next=input.Read(1,0,2,false);
            Check.That(!next.UseHeld && !next.Brake && !next.RecoverHeld && !next.Cancel,
                "Tapped key did not clear");
            var flow=Make(assets,"controls");
            Press(flow,Keys.Enter);
            flow.Key(Keys.W,true);Wait(flow,14);flow.Key(Keys.W,false);
            Press(flow,Keys.RButton);Wait(flow,1);
            var sim=flow.Session.Simulation;
            Check.That(sim.Current.Holders.Count==0 && flow.Hints.HighlightTarget=="A","Right button grabbed");
            flow.Click(true,12,16,1280,720);
            Wait(flow,2);
            Check.That(sim.Current.Holders[0]=="A","Left click missed highlighted passenger");
            Press(flow,Keys.Escape);
            flow.Click(false,12,16,1280,720);
            Press(flow,Keys.Down);Press(flow,Keys.Enter);
            Press(flow,Keys.Down);Press(flow,Keys.Down);Press(flow,Keys.Enter);
            Press(flow,Keys.Escape);Press(flow,Keys.Escape);
            Wait(flow,2);
            Check.That(flow.Playing && flow.Settings.TapMode && sim.Current.Holders.Count==0,
                "Paused setting switch kept a stale hold");
            flow.Key(Keys.Space,true);
            Wait(flow,1);
            flow.Focus(false);flow.Focus(true);
            Press(flow,Keys.Escape);
            Wait(flow,2);
            Check.That(!flow.Brake,"Lost focus kept a stale brake");
            Console.WriteLine("PASS short E / brake / R / Q, right / left clicks, pause settings release, focus loss");
        }

        private static void CheckOptions(OfficeAssets assets)
        {
            var game=Make(assets,"prefs");
            Press(game,Keys.Down);
            Press(game,Keys.Down);
            Press(game,Keys.Enter);
            Check.That(game.Page==GamePage.Settings,"Keyboard cannot open settings");
            Press(game,Keys.Left);
            Press(game,Keys.Down); Press(game,Keys.Right);
            Press(game,Keys.Down); Press(game,Keys.Enter);
            Press(game,Keys.Down); Press(game,Keys.Enter);
            Press(game,Keys.Down); Press(game,Keys.Left);
            Press(game,Keys.Down); Press(game,Keys.Enter);
            Press(game,Keys.Down); Press(game,Keys.Enter);
            Press(game,Keys.Escape);
            var saved=new PlayerProfile(Path.GetFullPath("prefs")).Load();
            Check.That(saved.HorizontalFov<85 && saved.Sensitivity>100 && saved.TapMode && saved.ReducedMotion &&
                saved.Volume<80 && saved.Muted && !saved.Subtitles, "A settings row was unreachable or not saved");
            Press(game,Keys.Up); Press(game,Keys.Up); Press(game,Keys.Enter);
            game.Key(Keys.W,true); Wait(game,12); game.Key(Keys.W,false);
            Press(game,Keys.LButton);
            Wait(game,3);
            var sim=game.Session.Simulation;
            Check.That(sim.Current.Holders[0]=="A","Tap mode let go on its own");
            double before=sim.Player(0).Yaw;
            game.Look(150,0); Wait(game,1);
            Check.Near(.375*saved.Sensitivity/100,sim.Player(0).Yaw-before,"Sensitivity slider not applied");
            Press(game,Keys.LButton);
            Wait(game,2);
            Check.That(sim.Current.Holders.Count==0 && game.Hints.Caption=="","Second tap or subtitle toggle failed");
        }

        private static int StartWarning(GameFlow game)
        {
            var sim=game.Session.Simulation;
            var audio=new short[960];
            game.Key(Keys.W,true);
            Wait(game,13);
            game.Key(Keys.W,false);
            game.Key(Keys.LButton,true);
            Wait(game,12);
            Check.That(sim.Current.Holders[0]=="A","Missed first grip before late warning");
            game.Key(Keys.S,true);
            int tick=sim.Current.Tick;
            for(int i=1;i<=70;i++)
            {
                Wait(game,1);
                if(sim.Effects.RemainingTicks>0)
                {
                    game.Key(Keys.S,false);
                    game.Key(Keys.LButton,false);
                    return tick+i;
                }
                game.Mixer.Mix(audio);
            }
            throw new InvalidOperationException("No warning after carrying A");
        }

        private static void CheckLateWarnings(OfficeAssets assets)
        {
            var probe=Make(assets);
            var game=Make(assets);
            int cleared=0;
            foreach(string kind in new[]{"M","T","W"})
            {
                Press(probe,Keys.Enter);
                Press(game,Keys.Enter);
                int onset=StartWarning(probe);
                var sim=game.Session.Simulation;
                Check.That(game.Session.Shift.Hazard==kind,"Different warning order");
                Wait(game,8999-onset);
                game.Mixer.Mix(new short[48000]);
                Check.That(StartWarning(game)==8999 && sim.Current.Tick==8999 &&
                    sim.Effects.RemainingTicks>0,"Warning did not start one step before timeout");
                int epoch=game.Mixer.Flush;
                var block=new short[480];
                int tail=0;
                for(int i=0;i<3;i++)
                {
                    Check.That(game.Mixer.Fill(block)==epoch,"Unexpected pre-timeout reset");
                    tail=0;
                    foreach(var sample in block) tail=Math.Max(tail,Math.Abs((int)sample));
                }
                Check.That(tail>100,"No pending warning sample after two audio blocks");
                int wakes=0;
                Action wake=delegate {++wakes;};
                game.Mixer.Flushed+=wake;
                Wait(game,1);
                game.Mixer.Flushed-=wake;
                Check.That(game.Page==GamePage.Results && sim.Current.Tick==9000,"No timeout");
                int next=game.Mixer.Fill(block);
                int after=0;
                foreach(var sample in block) after=Math.Max(after,Math.Abs((int)sample));
                Console.WriteLine("{0} warning at 8999, queued peak {1}, results peak {2}, flush {3} -> {4}, wakes {5}",
                    kind,tail,after,epoch,next,wakes);
                if(after==0 && next==epoch+1 && wakes==1) ++cleared;
                Press(probe,Keys.Escape);Press(probe,Keys.End);Press(probe,Keys.Enter);
                Press(game,Keys.Escape);
            }
            Check.That(cleared==3,"A queued warning crossed the timeout into results");
        }

        private static void CheckEnd(OfficeAssets assets)
        {
            var game=Make(assets,"late");
            game.Key(Keys.Enter,true);
            game.Key(Keys.Space,true);
            Wait(game,9000);
            var old=game.Session.Simulation.Current.RoundId;
            Check.That(!game.Session.Summary.Passed && game.Best==null && !Directory.Exists("late"),
                "No delivery should not set a record");
            game.Key(Keys.Enter,true);
            game.Key(Keys.Space,true);
            Wait(game,20);
            Check.That(game.Page==GamePage.Results, "Held key skipped results");
            game.Key(Keys.Space,false);
            game.Key(Keys.Enter,false);
            Press(game,Keys.Enter);
            Check.That(game.Session.Shift==null && game.Hints.Caption=="", "Rematch revealed before reopening");
            Wait(game,15);
            Check.That(game.Session.Simulation.Current.Tick==0 && game.Session.Simulation.Current.RoundId>old,
                "Rematch failed to start clean");
        }
    }
}
