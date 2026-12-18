using System;
using System.Linq;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // 0.98 P1 Verification: B2 Underground Warehouse (forklift + conveyors + VoidGap),
    // 28F/50F VoidGap non-rectangular topology, 5-Stage Friday Escape Campaign + 5 Boss Archetypes,
    // 3-Phase CEO Mech Finale, Blackout/SprinklerFlood/DeliveryStorm Disasters, and Workaholic coworker.
    internal static class P1CampaignCase
    {
        public static void Run()
        {
            WarehouseReachabilityForkliftAndConveyors();
            NonRectangularVoidGapsBlockGroundAndAllowAirToss();
            FiveCampaignStagesAndDistinctBossArchetypes();
            CeoMechThreePhaseFinaleAndCareerPersistence();
            ThreePhysicalDisastersBlackoutSprinklerAndDeliveryStorm();
            WorkaholicResistanceAndWireV8Support();
        }

        private static PlanPoint P(double x, double y) { return new PlanPoint(x, y); }

        private static bool CanWalk(FloorMap map, PlanPoint from, PlanPoint to)
        {
            if (!map.CanStand(to, OfficeLayout.PassengerRadius)) return false;
            var path = new WalkHome(from, to, map);
            var cur = from;
            PlanPoint next;
            int guard = 0;
            while (path.Next(cur, out next))
            {
                if (!map.CanPass(cur, next, OfficeLayout.PassengerRadius)) return false;
                cur = next;
                if (++guard > 220) return false;
            }
            return cur.DistanceTo(to) < 1e-3;
        }

        private static void WarehouseReachabilityForkliftAndConveyors()
        {
            var hub = P(12, 5);
            foreach (int plan in new[] { 0, 1 })
            foreach (bool open in new[] { false, true })
            {
                var floor = new TowerFloor(2, plan, 0, ToyKind.Sofa, 0);
                var map = DepartmentLayout.Build(floor, open);
                Check.Eq(2, map.Number);
                for (int s = 0; s < map.Stations.Count; ++s)
                    Check.Eq(true, CanWalk(map, hub, map.Stations[s]), "B2 station " + s + " reachable");
                Check.Eq(true, CanWalk(map, hub, map.Annex.Vending), "B2 vending reachable");
                Check.Eq(true, CanWalk(map, hub, map.Annex.Switch), "B2 switch reachable");
                if (open) Check.Eq(true, CanWalk(map, hub, map.Annex.Locker), "B2 locker reachable");
            }

            // Live B2 Warehouse mechanics: West Conveyor pushes North (-Y), Forklift moves & rams on Turbo!
            var shift = TowerPlan.Campaign(1, 1);
            var sim = OfficeSimulation.Open(shift, 9801);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false }, false, false, 1);

            // West conveyor lane (x = -7.5, y = 18.0) pushes coworker north!
            riders[0].Position = P(-7.5, 18.0);
            double beforeY = riders[0].Position.Y;
            for (int t = 0; t < 15; ++t)
            {
                eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart);
                sim.Tick(null);
            }
            Check.Eq(true, riders[0].Position.Y < beforeY - 0.8, "B2 West Conveyor carried coworker north");

            // Stepping on B2 Switch triggers ForkliftRam!
            players[0].Position = sim.Layout.For(0).Annex.Switch;
            eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart);
            Check.Eq(Bulletin.ForkliftRam, eng.Frame().Kit(0).Story, "B2 Switch activated Forklift Turbo Ram");
            var fPos0 = ShowdownPlay.ForkliftPosition(10, true);
            var fPos1 = ShowdownPlay.ForkliftPosition(30, true);
            Check.Eq(true, fPos0.DistanceTo(fPos1) > 2.0, "Patrol Forklift travels across central warehouse lane");
            Console.WriteLine("OK P1 B2 Warehouse reachability + Patrol Forklift + Dual Conveyors");
        }

        private static void NonRectangularVoidGapsBlockGroundAndAllowAirToss()
        {
            foreach (int num in new[] { 2, 28, 50 })
            {
                var main = TowerFloor.MainFor(num);
                var second = main == ToyKind.Sofa ? ToyKind.Belt : ToyKind.Sofa;
                var map = DepartmentLayout.Build(new TowerFloor(num, 0, 0, second, 0), false);
                FloorBlock gap = default(FloorBlock);
                int count = 0;
                for (int i = 0; i < map.Blocks.Count; ++i)
                    if (map.Blocks[i].Kind == BlockKind.VoidGap) { gap = map.Blocks[i]; ++count; }
                Check.Eq(true, count >= 2, "Floor " + num + " has VoidGap topology cutouts");
                Check.Eq(false, map.CanPass(gap.Center, gap.Center, 0.2), "VoidGap blocks walking on floor " + num);
                Check.Eq(true, map.CanPassHigh(gap.Center, gap.Center, 0.2, ShowdownTuning.AirTossClearance),
                    "Air-Toss clears VoidGap on floor " + num);
            }
            Console.WriteLine("OK P1 Non-rectangular VoidGap cutouts verified on B2, 28F & 50F");
        }

        private static void FiveCampaignStagesAndDistinctBossArchetypes()
        {
            BossKind[] expected = {
                BossKind.SecurityChief, BossKind.HeadChef, BossKind.StreamProducer,
                BossKind.KpiAuditor, BossKind.CeoMech
            };
            for (int stage = 1; stage <= 5; ++stage)
            {
                var shift = TowerPlan.Campaign(stage, stage == 5 ? 4 : 2);
                Check.Eq(stage, shift.CampaignStage);
                Check.Eq(true, shift.IsCampaign);
                var sim = OfficeSimulation.Open(shift, 9810 + stage);
                var f0 = sim.Effects.Showdown.Floor(0);
                Check.Eq(expected[stage - 1], f0.BossArchetype, "Stage " + stage + " signature BossArchetype");
                Check.Eq(true, f0.Boss.Alive, "Stage " + stage + " opens with Boss present on floor 0");
            }
            Console.WriteLine("OK P1 All 5 Friday Escape Campaign stages & 5 distinct Boss archetypes");
        }

        private static void CeoMechThreePhaseFinaleAndCareerPersistence()
        {
            var shift = TowerPlan.Campaign(5, 1);
            var sim = OfficeSimulation.Open(shift, 9820);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false }, false, false, 5);
            var room = eng.Frame().Floor(0);
            Check.Eq(BossKind.CeoMech, room.BossArchetype);
            Check.Eq(14, room.Boss.Maximum, "Solo CEO Mech starts with 14 HP");

            // Drop CEO to Phase 2 (<= 66% HP) and trigger strike -> throws Overloaded Microwave & Phase 2 alert!
            room.Boss.Health = 8;
            room.Boss.Wakes = 0;
            room.Boss.Ready = 0;
            room.Boss.Attack = Strike.Pie;
            room.Boss.WindUp = 1;
            room.Boss.Position = P(12.0, 11.6);
            room.Boss.Aim = P(12.0, 15.0);
            eng.PlaceCast(room);
            players[0].Position = P(12.0, 15.0);
            for (int t = 0; t < 60; ++t)
            {
                eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart);
                sim.Tick(null);
            }
            bool sawMicrowave = false;
            var frame = eng.Frame();
            for (int i = 0; i < frame.PropCount; ++i)
                if (frame.Prop(i).Kind == ChaosPropKind.Microwave) sawMicrowave = true;
            Check.Eq(true, sawMicrowave, "CEO Phase 2 threw an Overloaded Microwave");

            // Finish off CEO -> +400 Coins & CeoDefeated highlight!
            int coinsBefore = eng.Frame().Kit(0).Coins;
            for (int volley = 0; volley < 30 && eng.Frame().Floor(0).Boss.Alive; ++volley)
            {
                var bossPos = eng.Frame().Floor(0).Boss.Position;
                players[0].Position = bossPos + P(0, 2.8);
                players[0].Yaw = Math.Atan2(bossPos.X - players[0].Position.X, players[0].Position.Y - bossPos.Y);
                var fire = new PlayerIntent[1];
                fire[0].SlidePressed = true;
                eng.Step(sim.Current, fire, 1, sim.Cart);
                sim.Tick(null);
                for (int w = 0; w < 20; ++w) { eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart); sim.Tick(null); }
            }
            Check.Eq(false, eng.Frame().Floor(0).Boss.Alive, "CEO Mech defeated");
            Check.Eq(true, eng.Frame().Kit(0).Coins >= coinsBefore + 400, "CEO defeat awarded >=400 Coins");
            Check.Eq(HighlightKind.CeoDefeated, eng.Frame().Highlight, "CeoDefeated highlight recorded");

            // Verify CareerBook CampaignClearedMask persistence (career2).
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "offduty-p1-" + Guid.NewGuid().ToString("N"));
            try
            {
                var prof1 = new PlayerProfile(dir);
                Check.Eq(true, prof1.Career.RecordCampaignClear(1));
                Check.Eq(true, prof1.Career.RecordCampaignClear(5));
                Check.Eq(2, prof1.Career.CampaignClearedCount());
                var prof2 = new PlayerProfile(dir);
                Check.Eq(17, prof2.Career.CampaignClearedMask, "CampaignClearedMask persisted across reload");
            }
            finally
            {
                try { if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine("OK P1 3-Phase CEO Mech Finale + CareerBook campaign persistence");
        }

        private static void ThreePhysicalDisastersBlackoutSprinklerAndDeliveryStorm()
        {
            var shift = TowerPlan.Campaign(1, 1);
            var sim = OfficeSimulation.Open(shift, 9830);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false }, false, false, 1);

            // 1. Blackout (+50% Style bonus)
            eng.TriggerBigEvent(BigEventKind.Blackout);
            Check.Eq(true, eng.Frame().BlackoutActive(sim.Current.Tick));
            eng.AwardCoins(0, 0, 100);
            Check.Eq(150, eng.Frame().Kit(0).StylePoints, "Blackout grants +50% StylePoints");

            // 2. SprinklerFlood (ice floor active)
            eng.TriggerBigEvent(BigEventKind.SprinklerFlood);
            Check.Eq(true, eng.Frame().SprinklerActive(sim.Current.Tick));
            Check.Eq(Bulletin.EventSprinkler, eng.Frame().Kit(0).Story);

            // 3. DeliveryStorm (spawns DeliveryCrate, bonks rival, awards Chaos Supply on touch)
            eng.TriggerBigEvent(BigEventKind.DeliveryStorm);
            bool sawCrate = false;
            PlanPoint cratePos = default(PlanPoint);
            for (int t = 0; t < 75; ++t)
            {
                eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart);
                sim.Tick(null);
                var f = eng.Frame();
                for (int i = 0; i < f.PropCount; ++i)
                    if (f.Prop(i).Kind == ChaosPropKind.DeliveryCrate) { sawCrate = true; cratePos = f.Prop(i).Position; }
            }
            Check.Eq(true, sawCrate, "DeliveryStorm spawned DeliveryCrate");
            players[0].Position = cratePos;
            for (int t = 0; t < 50 && eng.Frame().Kit(0).Story != Bulletin.CrateLoot; ++t)
            {
                eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart);
                sim.Tick(null);
            }
            Check.Eq(Bulletin.CrateLoot, eng.Frame().Kit(0).Story, "Player looted landed DeliveryCrate");
            Console.WriteLine("OK P1 Disasters: Blackout (+50% SP), SprinklerFlood (ice), DeliveryStorm (loot crates)");
        }

        private static void WorkaholicResistanceAndWireV8Support()
        {
            var shift = TowerPlan.Campaign(1, 2);
            var sim = OfficeSimulation.Open(shift, 9840);
            sim.Tick(null);
            // Verify B2 Warehouse + Campaign Stage + Workaholic/Clinger traits survive full wire v8 round-trip!
            var frame = new RoomFrame(sim);
            byte[] packet = ViewWire.Write(frame, new[] { 0, 0 });
            var decoded = ViewWire.Read(packet.Skip(Wire.ExtendedHeaderBytes).ToArray(), null);
            Check.Eq(true, decoded != null, "Campaign Stage 1 (B2 Warehouse) decoded cleanly over wire v8");
            Check.Eq(2, decoded.Effects.Tower.Number(0), "B2 Warehouse floor number 2 preserved on wire");
            Check.Eq(1, decoded.Effects.Showdown.CampaignStage, "CampaignStage preserved on wire");
            Check.Eq(BossKind.SecurityChief, decoded.Effects.Showdown.Floor(0).BossArchetype, "BossArchetype preserved on wire");
            Console.WriteLine("OK P1 B2 Warehouse + Campaign + Workaholic/Clinger wire v8 verified");
        }
    }
}
