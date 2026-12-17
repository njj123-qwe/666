using System;
using System.IO;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class HintsCase
    {
        public static void Run()
        {
            TutorialIsBriefAndDoesNotAdvertiseAnUnseenCart();
            AStationaryPassengerCanBeDistinguishedFromTheHandle();
            MovingPassengerNeverGlowsUntilActuallyAvailable();
            CriticalDirectionsAndStampsSurviveSilentPlay();
            LatePhoneNoLongerAppearsWhenTheClockStops();
        }

        private static LocalSession Open()
        {
            var roster = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));
            var room = new LocalSession(new Deck(roster, 171));
            room.Open();
            return room;
        }

        private static PlayHints Show(OfficeSimulation sim, PlaySettings settings, int slot = 0)
        {
            var hints = new PlayHints();
            hints.Present(sim.Current, sim.Player(slot), sim.Cart, sim.Effects, settings, slot);
            return hints;
        }

        private static void TutorialIsBriefAndDoesNotAdvertiseAnUnseenCart()
        {
            var room = Open();
            var sim = room.Simulation;
            var settings = new PlaySettings();
            var hints = Show(sim, settings);
            Check.Eq(true, hints.Prompt.Contains("按住左键"));
            Check.Eq("", hints.Warning);
            Check.Eq("", hints.Caption, "avoid covering the only teaching line");
            Check.Eq("", hints.Gear, "spawn is close to the cart but facing away");
            hints.Present(sim.Current, sim.Player(0), sim.Cart, sim.Effects, settings, grabPressed: true);
            Check.Eq(true, hints.Prompt.Contains("靠近"));
            settings.TapMode = true;
            Check.Eq(false, Show(sim, settings).Prompt.Contains("按住"));
            var r = new Route(room);
            r.Step(450);
            Check.Eq("", Show(sim, settings).Prompt, "the middle of the screen clears");
            r.Face(Route.Look(r.Player.Position, sim.Cart.Handle));
            Check.Eq(true, Show(sim, settings).Gear.Contains("脚刹"));
            Check.Eq("cart", Show(sim, settings).HighlightTarget);
            r.Face(0);
            r.Walk(12, 12);
            r.Face(-Math.PI / 2);
            hints = Show(sim, settings);
            Check.Eq("A", hints.HighlightTarget);
            Check.Eq(true, hints.Prompt.Contains("小方"));
            Check.Eq(false, hints.Prompt.Contains("按住"));
            Check.Eq("", hints.Gear);
            hints.Clear();
            Check.Eq("", hints.Prompt);
            Check.Eq(null, hints.HighlightTarget);
        }

        private static void AStationaryPassengerCanBeDistinguishedFromTheHandle()
        {
            var r = new Route();
            r.FirstPickup();
            r.SeatFromWest("A");
            r.Step(15);
            var prefs = new PlaySettings();
            r.Walk(13, 14.85);
            r.Face(Route.Look(r.Player.Position, r.Sim.Cart.Handle));
            var handle = Show(r.Sim, prefs);
            Check.Eq("cart", handle.HighlightTarget);
            Check.Eq(true, handle.Prompt.Contains("推车"));
            r.Face(Route.Look(r.Player.Position, r.Sim.Passenger(0).Position));
            var rider = Show(r.Sim, prefs);
            Check.Eq("A", rider.HighlightTarget);
            Check.Eq(true, rider.Prompt.Contains("小方") && rider.Prompt.Contains("接"));
            Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position).Holders[0]);
        }

        private static void MovingPassengerNeverGlowsUntilActuallyAvailable()
        {
            var r = new Route(players: 2);
            r.FirstPickup();
            r.SeatFromWest("A");
            r.Drive();
            r.Walk(12.7, 13, 1);
            r.Step(12, forward: 1);
            r.Face(Route.Look(r.Sim.Player(1).Position, r.Sim.Passenger(0).Position), 1);
            var hints = Show(r.Sim, new PlaySettings(), 1);
            Check.Eq(null, hints.HighlightTarget);
            Check.Eq(true, hints.Prompt.Contains("小方") && hints.Prompt.Contains("刹车"));
            Check.Eq(false, r.Grab(r.Sim.Passenger(0).Position, 1).Holders.ContainsKey(1));
            r.Step(40, brake: true);
            Check.Eq("A", Show(r.Sim, new PlaySettings(), 1).HighlightTarget);
        }

        private static void CriticalDirectionsAndStampsSurviveSilentPlay()
        {
            var settings = new PlaySettings { Subtitles = false, Muted = true };
            foreach (var key in new[] { "M1", "W2", "T2" })
            {
                var r = new Route(key);
                r.FirstPickup();
                r.Face(0);
                r.Walk(12, 9.5);
                var h = Show(r.Sim, settings);
                Check.Eq(true, h.Warning.Contains(key == "M1" ? "静音" : key == "W2" ? "南侧" : "椅"));
                Check.Eq("", h.Caption);
                if (key == "M1")
                {
                    Check.Eq(true, h.Prompt.Contains("E") && h.Prompt.Contains("静音"));
                    r.Step(use: true);
                }
                r.Walk(12, 3.57);
                for (int i = 0; i < 80 && r.State.Progress["A"] < 25; ++i) r.Step();
                h = Show(r.Sim, settings);
                Check.Eq(25, h.StampTicks);
                Check.Eq("小方", h.StampName);
                r.Step(25);
                h = Show(r.Sim, settings);
                Check.Eq(0, h.StampTicks);
                Check.Eq(1, h.StampedCount);
            }
        }

        private static void LatePhoneNoLongerAppearsWhenTheClockStops()
        {
            var room = Open();
            var sim = room.Simulation;
            var r = new Route(room);
            r.Step(11, forward: 1);
            room.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, 12) { GrabPressed = true, GrabHeld = true } });
            r.Step(r.State.Remaining - 25);
            for (int i = 0; i < 24; ++i)
                room.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                    { YawDelta = -sim.Player(0).Yaw, Forward = 1, GrabHeld = true } });
            Check.Eq(IncidentPhase.Warning, r.State.Incident.Phase);
            var settings = new PlaySettings();
            var h = Show(sim, settings);
            Check.Eq(true, h.Warning.Contains("静音"));
            room.Tick(null);
            h.Present(sim.Current, sim.Player(0), sim.Cart, sim.Effects, settings);
            Check.Eq("", h.Warning);
            Check.Eq("", h.Prompt);
            Check.Eq("", h.Caption);
            Check.Eq("", h.Gear);
            Check.Eq(null, h.HighlightTarget);
        }
    }
}
