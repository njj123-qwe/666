using System;
using System.Collections.Generic;
using System.Linq;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // 0.95 P0 Verification: Slapstick knockback/tumble, Chaos Friendly Fire toggle,
    // Overloaded Microwave, Wet Coffee Spill, Badge Lanyard Grapple, Air-Toss Alley-Oop,
    // Style Rank multiplier, Roguelite Vending Reroll/Overclock/MagnetCart, and Emote wire sync.
    internal static class P0ChaosCase
    {
        public static void Run()
        {
            MicrowaveBlastAndFriendlyFireToggle();
            CoffeeSpillSlipsRivalsAndPlayers();
            BadgeGrappleYanksCoworkerAndRescuesAlly();
            AirTossClearsLowDeskAndAwardsAlleyOop();
            StyleRankScalesCoinRewardsAndReachesSss();
            RogueliteVendingRerollOverclockAndMagnetCart();
            EmotesAndChaosPropsRoundTripOnWireV8();
        }

        private static PlanPoint P(double x, double y) { return new PlanPoint(x, y); }

        private static Shift MakeShift(int players = 2)
        {
            var floors = new[] {
                new TowerFloor(1, 0, 0, ToyKind.Sofa, 0),
                new TowerFloor(28, 0, 0, ToyKind.Belt, 0),
                new TowerFloor(50, 0, 0, ToyKind.Sofa, 0),
                new TowerFloor(3, 0, 0, ToyKind.Fan, 0)
            };
            var places = new List<TowerPlace>
            {
                new TowerPlace(0, 0), new TowerPlace(1, 2), new TowerPlace(2, 3), new TowerPlace(3, 4)
            };
            for (int e = 4; e < players + 3; ++e) places.Add(new TowerPlace(e - 4, 5));
            return TowerTicket.Create(Roster.TowerRevision, players, "K", "W", "ABCD",
                new TowerPlan(floors, places.ToArray()));
        }

        private static void MicrowaveBlastAndFriendlyFireToggle()
        {
            // Case A: ChaosFriendlyFire = true -> blasts rival AND launches teammate!
            var sim = OfficeSimulation.Open(MakeShift(2), 9501);
            sim.SetChaosFriendlyFire(true);
            var players = new[] { sim.Player(0), sim.Player(1) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var active = new[] { true, true };
            var inLift = new[] { false, false };
            var eng = new ShowdownPlay(sim.Layout, players, riders, active, inLift);
            players[0].Position = P(12.0, 14.0);
            players[0].Yaw = 0; // north
            players[1].Position = P(12.5, 11.2); // inside blast radius
            var room = eng.Frame().Floor(0);
            room.Snitch = new Manager { Position = P(12.0, 11.4), Aim = P(12.0, 11.4), Health = 4, Maximum = 4, Ready = 9999 };
            eng.PlaceCast(room);
            eng.GiveSupply(0, Supply.Microwave);

            var cmds = new PlayerIntent[2];
            cmds[0].Kit = KitKeys.Tool;
            eng.Step(sim.Current, cmds, 1, sim.Cart);
            Check.Eq(1, eng.Frame().PropCount, "Microwave prop spawned");
            Check.Eq(ChaosPropKind.Microwave, eng.Frame().Prop(0).Kind);
            Check.Eq(Bulletin.ThrowMicrowave, eng.Frame().Kit(0).Story);

            // Step until fuse detonates.
            PlanPoint allyBefore = players[1].Position;
            bool sawBlast = false;
            for (int t = 0; t < ShowdownTuning.MicrowaveFuseTicks + 10; ++t)
            {
                eng.Step(sim.Current, new PlayerIntent[2], 1, sim.Cart);
                eng.ApplyExternalMotion(1, ref players[1], sim.Layout.For(0), false);
                sim.Tick(null);
                var f = eng.Frame();
                for (int i = 0; i < f.PropCount; ++i)
                    if (f.Prop(i).Kind == ChaosPropKind.BlastWave) sawBlast = true;
            }
            Check.Eq(true, sawBlast, "Microwave produced BlastWave on detonation");
            Check.Eq(false, eng.Frame().Floor(0).Snitch.Alive, "Microwave 4 dmg wiped Snitch");
            Check.Eq(true, players[1].Position.DistanceTo(allyBefore) > 0.6, "Friendly blast physically launched teammate");
            Check.Eq(true, eng.Frame().Kit(0).ChaosHits >= 1, "Friendly ChaosHits tracked");

            // Case B: ChaosFriendlyFire = false -> teammate is NOT launched!
            var sim2 = OfficeSimulation.Open(MakeShift(2), 9502);
            var players2 = new[] { sim2.Player(0), sim2.Player(1) };
            var riders2 = Enumerable.Range(0, sim2.Current.Total).Select(sim2.Passenger).ToArray();
            var eng2 = new ShowdownPlay(sim2.Layout, players2, riders2, new[] { true, true }, new[] { false, false });
            eng2.ChaosFriendlyFire = false;
            players2[0].Position = P(12.0, 14.0);
            players2[0].Yaw = 0;
            players2[1].Position = P(12.5, 11.2);
            eng2.GiveSupply(0, Supply.Microwave);
            var cmds2 = new PlayerIntent[2];
            cmds2[0].Kit = KitKeys.Tool;
            eng2.Step(sim2.Current, cmds2, 1, sim2.Cart);
            PlanPoint safeBefore = players2[1].Position;
            for (int t = 0; t < ShowdownTuning.MicrowaveFuseTicks + 8; ++t)
            {
                eng2.Step(sim2.Current, new PlayerIntent[2], 1, sim2.Cart);
                eng2.ApplyExternalMotion(1, ref players2[1], sim2.Layout.For(0), false);
                sim2.Tick(null);
            }
            Check.Eq(0, eng2.Frame().Kit(0).ChaosHits, "No friendly hits when ChaosFriendlyFire=false");
            Check.Eq(true, players2[1].Position.DistanceTo(safeBefore) < 0.01, "Teammate untouched when friendly fire is OFF");
            Console.WriteLine("OK P0 Overloaded Microwave detonation + ChaosFriendlyFire toggle");
        }

        private static void CoffeeSpillSlipsRivalsAndPlayers()
        {
            var sim = OfficeSimulation.Open(MakeShift(2), 9503);
            var players = new[] { sim.Player(0), sim.Player(1) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true, true }, new[] { false, false });
            players[0].Position = P(12.0, 14.0);
            players[0].Yaw = 0;
            players[1].Position = P(12.0, 12.6); // right in coffee splash radius
            var room = eng.Frame().Floor(0);
            room.Snitch = new Manager { Position = P(12.2, 12.6), Aim = P(12.2, 12.6), Health = 3, Maximum = 3, Ready = 9999 };
            eng.PlaceCast(room);
            eng.GiveSupply(0, Supply.CoffeeSpill);

            var cmds = new PlayerIntent[2];
            cmds[0].Kit = KitKeys.Tool;
            eng.Step(sim.Current, cmds, 1, sim.Cart);
            sim.Tick(null);
            eng.Step(sim.Current, new PlayerIntent[2], 1, sim.Cart);
            Check.Eq(true, eng.Frame().Floor(0).Snitch.Stunned > sim.Current.Tick, "Coffee spill slipped & stunned rival");
            Check.Eq(true, eng.Frame().Kit(1).Slipping(sim.Current.Tick), "Coffee spill made teammate slip");
            Console.WriteLine("OK P0 Wet Coffee Spill slips rivals & teammates");
        }

        private static void BadgeGrappleYanksCoworkerAndRescuesAlly()
        {
            var sim = OfficeSimulation.Open(MakeShift(2), 9504);
            var players = new[] { sim.Player(0), sim.Player(1) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true, true }, new[] { false, false });
            players[0].Position = P(12.0, 16.0);
            players[0].Yaw = 0;
            riders[0].Position = P(12.0, 10.0); // 6m north
            eng.GiveSupply(0, Supply.Grapple);

            var cmds = new PlayerIntent[2];
            cmds[0].Kit = KitKeys.Tool;
            eng.Step(sim.Current, cmds, 1, sim.Cart);
            Check.Eq(true, riders[0].Position.DistanceTo(players[0].Position) < 2.0, "Badge Grapple yanked coworker to player");
            Check.Eq(Bulletin.GrappleYank, eng.Frame().Kit(0).Story);
            Check.Eq(true, eng.Frame().Kit(0).StylePoints >= 40, "Grapple awarded StylePoints");
            Console.WriteLine("OK P0 Badge Lanyard Grapple yanks coworker");
        }

        private static void AirTossClearsLowDeskAndAwardsAlleyOop()
        {
            var sim = OfficeSimulation.Open(MakeShift(2), 9505);
            // Verify FloorMap.CanPassHigh clears low furniture (height <= 1.50m) while blocking full walls.
            var map = sim.Layout.For(0);
            FloorBlock low = default(FloorBlock);
            bool foundLow = false;
            for (int i = 0; i < map.Blocks.Count; ++i)
            {
                var b = map.Blocks[i];
                if (b.Height > 0.5 && b.Height <= 1.45 && b.Kind != BlockKind.Wall && b.Kind != BlockKind.LiftWall)
                {
                    low = b;
                    foundLow = true;
                    break;
                }
            }
            Check.Eq(true, foundLow, "Found low desk/rack block to test air toss clearance");
            Check.Eq(false, map.CanPass(low.Center, low.Center, 0.2), "Ground CanPass blocks low furniture");
            Check.Eq(true, map.CanPassHigh(low.Center, low.Center, 0.2, ShowdownTuning.AirTossClearance),
                "Air-Toss CanPassHigh clears low furniture");

            // Test ChairSlide Air-Toss airborne flag & teammate Alley-Oop catch award!
            var rider = sim.Passenger(0);
            ChairSlide.Launch(ref rider, 10, 0, 0, false, true);
            Check.Eq(true, rider.Airborne && rider.TossTicks == ShowdownTuning.AirTossTicks, "AirToss sets TossTicks");
            var players = new[] { sim.Player(0), sim.Player(1) };
            var riders = new[] { rider };
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true, true }, new[] { false, false });
            int coins0 = eng.Frame().Kit(0).Coins;
            eng.Complete(sim.Current, new List<ChairAction> { new ChairAction(15, rider, 1) });
            Check.Eq(true, eng.Frame().Kit(0).Coins >= coins0 + ShowdownTuning.CoinAlleyOop, "Alley-Oop awarded coins");
            Check.Eq(Bulletin.AlleyOop, eng.Frame().Kit(1).Story, "Catcher got Alley-Oop bulletin");
            Check.Eq(HighlightKind.AlleyOop, eng.Frame().Highlight, "HighlightKind.AlleyOop recorded");
            Console.WriteLine("OK P0 Air-Toss clears low furniture + Alley-Oop bonus");
        }

        private static void StyleRankScalesCoinRewardsAndReachesSss()
        {
            var sim = OfficeSimulation.Open(MakeShift(1), 9506);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false });
            Check.Eq(0, eng.Frame().Kit(0).StyleGrade());
            eng.AwardCoins(0, 100, 700); // Jumps straight to SSS (x2.00)!
            var k = eng.Frame().Kit(0);
            Check.Eq(5, k.StyleGrade(), "700 SP reaches SSS rank");
            Check.Eq("SSS", StaffKit.StyleGradeName(k.StyleGrade()));
            Check.Eq(200, k.Coins, "SSS rank doubles 100 base coins to 200");
            Check.Eq(HighlightKind.StyleGod, eng.Frame().Highlight, "SSS triggers StyleGod highlight");
            Console.WriteLine("OK P0 StylePoints rank D->SSS & 2.0x coin multiplier");
        }

        private static void RogueliteVendingRerollOverclockAndMagnetCart()
        {
            var sim = OfficeSimulation.Open(MakeShift(1), 9507);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false });
            players[0].Position = sim.Layout.For(0).Annex.Vending + P(0, 1.0);
            eng.AwardCoins(0, 400, 0);

            // Reroll vending offers with RerollPressed (-20 coins)
            var r0Before = eng.Frame().Floor(0);
            Check.Eq(ShopOffer.WeaponMod, r0Before.ShopOffer0);
            var rerollCmd = new PlayerIntent[1];
            rerollCmd[0].RerollPressed = true;
            eng.Step(sim.Current, rerollCmd, 1, sim.Cart);
            var r0After = eng.Frame().Floor(0);
            Check.Eq((byte)1, r0After.ShopRerolls, "Shop reroll incremented");
            Check.Eq(Bulletin.ShopReroll, eng.Frame().Kit(0).Story);
            Check.Eq(true, r0After.ShopOffer0 != r0After.ShopOffer1 && r0After.ShopOffer1 != r0After.ShopOffer2,
                "Rerolled offers are 3 distinct items");

            // Reroll until Overclock appears and buy it!
            bool boughtOverclock = false;
            for (int tries = 0; tries < 12 && !boughtOverclock; ++tries)
            {
                var fl = eng.Frame().Floor(0);
                for (int s = 0; s < 3; ++s)
                {
                    if (fl.Offer(s) != ShopOffer.Overclock) continue;
                    var buy = new PlayerIntent[1];
                    buy[0].Kit = s == 0 ? KitKeys.Shop1 : s == 1 ? KitKeys.Shop2 : KitKeys.Shop3;
                    eng.Step(sim.Current, buy, 1, sim.Cart);
                    boughtOverclock = true;
                    break;
                }
                if (!boughtOverclock)
                {
                    eng.AwardCoins(0, 50, 0);
                    var rr = new PlayerIntent[1];
                    rr[0].RerollPressed = true;
                    eng.Step(sim.Current, rr, 1, sim.Cart);
                }
            }
            Check.Eq(true, boughtOverclock, "Found and purchased Weapon Overclock from roguelite shelf");
            Check.Eq((byte)1, eng.Frame().Kit(0).WeaponTier, "WeaponTier upgraded to Lv2 (+1)");
            Check.Eq(true, eng.Frame().Kit(0).HasMod(ComboMod.Overclock), "Overclock mod granted");
            Console.WriteLine("OK P0 Roguelite Vending Reroll + Weapon Overclock Lv+");
        }

        private static void EmotesAndChaosPropsRoundTripOnWireV8()
        {
            var sim = OfficeSimulation.Open(MakeShift(2), 9508);
            var intent = new PlayerIntent(sim.Current.RoundId, 0, 1) { Emote = EmoteKind.Boss };
            sim.Tick(new[] { intent });
            Check.Eq(EmoteKind.Boss, sim.Effects.Showdown.Kit(0).Emote, "Emote recorded in simulation");
            var frame = new RoomFrame(sim);
            byte[] packet = ViewWire.Write(frame, new[] { 1, 0 });
            Check.Eq(true, packet.Length <= Wire.MaxView + Wire.ExtendedHeaderBytes);
            var decoded = ViewWire.Read(packet.Skip(Wire.ExtendedHeaderBytes).ToArray(), null);
            Check.Eq(true, decoded != null, "Protocol v8 frame with Emote decoded cleanly");
            Check.Eq(EmoteKind.Boss, decoded.Effects.Showdown.Kit(0).Emote, "Emote preserved across wire");
            Check.Eq(true, decoded.Effects.Showdown.ChaosFriendlyFire, "ChaosFriendlyFire preserved across wire");
            Console.WriteLine("OK P0 Emotes & ChaosProps wire v8 round-trip (" + packet.Length + "B)");
        }
    }
}
