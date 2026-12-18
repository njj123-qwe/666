using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // 0.7 In-round economy, per-floor Vending Machine, auto-discovered combos,
    // highlight ranking, Rocket Chair tracking, and Jet Cart extinguisher boost.
    internal sealed partial class ShowdownPlay
    {
        private readonly int[] jetCooldown;
        private readonly int[] shopBuys;
        private readonly int[] rocketSlideTick;
        private readonly int[] rocketBashMask;
        private readonly int[] lastSlideTick;
        private readonly int[] lastSlideSlot;
        private readonly int[] tapeImmuneUntil;
        private readonly int[] tapeBossTier;
        private readonly int[] foamImmuneUntil;
        private int directorTapeImmuneUntil, directorTapeTier, directorFoamImmuneUntil;
        private int crossfireCount, rocketBashCount, ricochetCount;

        internal bool HasMod(int slot, ComboMod mod)
        {
            return ValidPlayer(slot) && kits[slot].HasMod(mod);
        }

        internal bool JetBoosting(int driver, int tick)
        {
            return ValidPlayer(driver) && kits[driver].JetUntil > tick;
        }

        internal void MarkRocketChair(int riderIndex, int slideTick)
        {
            if (riderIndex < 0 || riderIndex >= rocketSlideTick.Length) return;
            rocketSlideTick[riderIndex] = slideTick;
            rocketBashMask[riderIndex] = 0;
        }

        internal bool IsRocketChair(int riderIndex, int slideTick)
        {
            return riderIndex >= 0 && riderIndex < rocketSlideTick.Length &&
                slideTick > 0 && rocketSlideTick[riderIndex] == slideTick;
        }

        internal void AwardCoins(int slot, int coins, int style)
        {
            if (!ValidPlayer(slot)) return;
            int oldGrade = kits[slot].StyleGrade();
            if (style > 0)
            {
                int bonusStyle = BlackoutActive(now) ? (style * 3) / 2 : style;
                kits[slot].StylePoints = Math.Min(9999, kits[slot].StylePoints + bonusStyle);
            }
            int newGrade = kits[slot].StyleGrade();
            if (newGrade > oldGrade)
            {
                Tell(slot, Bulletin.StyleUp);
                if (newGrade >= 5) RecordHighlight(HighlightKind.StyleGod, kits[slot].StylePoints);
            }
            if (coins > 0)
            {
                double mult = kits[slot].StyleMultiplier();
                if (TeamBuildingActive(now)) mult *= 1.5;
                if (perks[slot] == 4) mult *= 1.25; // Capitalist Boss perk (+25% coins)
                int scaled = Math.Max(coins, (int)Math.Round(coins * mult));
                kits[slot].Coins = Math.Min(9999, kits[slot].Coins + scaled);
            }
        }

        private void AwardFloorCoins(int floor, int preferredSlot, int coins, int style)
        {
            bool credited = false;
            for (int i = 0; i < kits.Length; ++i)
            {
                if (!On(i, floor)) continue;
                AwardCoins(i, coins, style);
                credited = true;
            }
            if (!credited && ValidPlayer(preferredSlot))
                AwardCoins(preferredSlot, coins, style);
        }

        private static int HighlightRank(HighlightKind kind)
        {
            switch (kind)
            {
                case HighlightKind.CeoDefeated: return 12;
                case HighlightKind.DirectorDown: return 11;
                case HighlightKind.ForkliftKo: return 10;
                case HighlightKind.StyleGod: return 10;
                case HighlightKind.MicrowaveBlast: return 10;
                case HighlightKind.AlleyOop: return 9;
                case HighlightKind.ApprovedRail: return 9;
                case HighlightKind.RicochetChain: return 8;
                case HighlightKind.RocketStrike: return 7;
                case HighlightKind.GrappleSave: return 7;
                case HighlightKind.StunBoss: return 6;
                case HighlightKind.JetDrift: return 5;
                case HighlightKind.FriendlyChaos: return 5;
                case HighlightKind.ChuteDrop: return 4;
                case HighlightKind.RelayHero: return 3;
                case HighlightKind.Crossfire: return 2;
                case HighlightKind.Shopaholic: return 1;
                default: return 0;
            }
        }

        private void RecordHighlight(HighlightKind kind, int value)
        {
            int nextRank = HighlightRank(kind);
            int curRank = HighlightRank(highlight);
            if (nextRank > curRank)
            {
                highlight = kind;
                highlightCount = Math.Max(1, value);
            }
            else if (kind == highlight && kind != HighlightKind.None)
            {
                highlightCount = Math.Max(highlightCount, Math.Max(1, value));
            }
        }

        private void CheckAutoCombos(int slot)
        {
            if (!ValidPlayer(slot)) return;
            var kit = kits[slot];
            bool hasStapler = kit.Weapon == Weapon.Stapler || kit.Has(StampBook.Gun(Weapon.Stapler));
            if (hasStapler && kit.Item == Supply.Tape && !kit.HasMod(ComboMod.StunStapler))
            {
                kits[slot].Mods |= ComboMod.StunStapler;
                kits[slot].StylePoints = Math.Min(9999, kits[slot].StylePoints + 30);
                Tell(slot, Bulletin.ComboStun);
            }
            bool hasPan = kit.Weapon == Weapon.Pan || kit.Has(StampBook.Boss);
            if (hasPan && kit.Item == Supply.Bubble && !kit.HasMod(ComboMod.RicochetPan))
            {
                kits[slot].Mods |= ComboMod.RicochetPan;
                kits[slot].StylePoints = Math.Min(9999, kits[slot].StylePoints + 30);
                Tell(slot, Bulletin.ComboPan);
            }
        }

        private bool HandleJetInput(int slot, int floor, KitKeys keys, CartBody cart)
        {
            string held;
            if (!state.Holders.TryGetValue(slot, out held) || held != Reach.Handle) return false;
            if (cart.Floor != floor || cart.Riding) return false;
            if (!kits[slot].HasMod(ComboMod.JetCart)) return false;
            bool shiftKey = (keys & KitKeys.Shop3) != 0;
            bool toolKey = (keys & KitKeys.Tool) != 0;
            if (!shiftKey && !toolKey) return false;
            if (kits[slot].JetUntil <= now && jetCooldown[slot] <= now)
            {
                kits[slot].JetUntil = now + ShowdownTuning.JetCartDurationTicks;
                jetCooldown[slot] = now + ShowdownTuning.JetCartCooldownTicks;
                Tell(slot, Bulletin.JetBoost);
                return true;
            }
            // Shift while driving is reserved for JetCart so it never misfires Vending.
            return shiftKey;
        }

        private void StepJetFoam(int floor, ref DepartmentState room, CartBody cart)
        {
            if (cart.Floor != floor || cart.Riding) return;
            int driver = Reach.Owner(state, Reach.Handle, active);
            if (!ValidPlayer(driver) || !On(driver, floor) || kits[driver].JetUntil <= now) return;
            var map = layout.For(floor);
            var behind = cart.Position - PlanPoint.Forward(cart.Yaw) * 1.4;
            bool tripped = false;
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var actor = room.Actor(j);
                if (!actor.Alive || actor.Stunned > now || Signing(floor, j)) continue;
                int key = floor * ShowdownTuning.ActorsPerFloor + j;
                if (foamImmuneUntil[key] > now) continue;
                if (j == 1 && actor.Attack == Strike.Seal) continue;
                double d = Math.Min(actor.Position.DistanceTo(behind), actor.Position.DistanceTo(cart.Position));
                if (d > 2.8 || !map.Visible(cart.Position, actor.Position)) continue;
                int stun = j == 1 ? 55 : 85;
                CancelSpecial(floor, j);
                Doze(ref actor, Math.Max(actor.Stunned, now + stun));
                SetActor(floor, j, actor);
                foamImmuneUntil[key] = now + stun + 90;
                Gag(floor, -1, j, Mishap.Foam, actor.Position);
                tripped = true;
            }
            if (directorFloor == floor && director.Alive && director.Stunned <= now &&
                directorFoamImmuneUntil <= now && director.Attack != Strike.Audit)
            {
                double d = Math.Min(director.Position.DistanceTo(behind), director.Position.DistanceTo(cart.Position));
                if (d <= 2.8 && map.Visible(cart.Position, director.Position))
                {
                    Doze(ref director, Math.Max(director.Stunned, now + 50));
                    directorFoamImmuneUntil = now + 150;
                    Gag(floor, -1, -1, Mishap.Foam, director.Position);
                    rooms[floor].Victim = Role.Director;
                    tripped = true;
                }
            }
            if (tripped) RecordHighlight(HighlightKind.JetDrift, 1);
        }

        internal static int OfferPrice(ShopOffer offer)
        {
            switch (offer)
            {
                case ShopOffer.WeaponMod: return ShowdownTuning.CostWeaponMod;
                case ShopOffer.MobilityMod: return ShowdownTuning.CostMobilityMod;
                case ShopOffer.SupplyPack: return ShowdownTuning.CostEmergencySupply;
                case ShopOffer.Microwave: return ShowdownTuning.CostMicrowave;
                case ShopOffer.CoffeeSpill: return ShowdownTuning.CostCoffeeSpill;
                case ShopOffer.Grapple: return ShowdownTuning.CostGrapple;
                case ShopOffer.Overclock: return ShowdownTuning.CostOverclock;
                case ShopOffer.MagnetCart: return ShowdownTuning.CostMagnetCart;
                case ShopOffer.CoffeeRush: return ShowdownTuning.CostCoffeeRush;
                default: return ShowdownTuning.CostEmergencySupply;
            }
        }

        private static ShopOffer RollOffer(int floorNum, int reroll, int slotIdx, ShopOffer avoidA, ShopOffer avoidB)
        {
            ShopOffer[] pool = {
                ShopOffer.Microwave, ShopOffer.Grapple, ShopOffer.Overclock,
                ShopOffer.CoffeeSpill, ShopOffer.MagnetCart, ShopOffer.WeaponMod,
                ShopOffer.MobilityMod, ShopOffer.CoffeeRush, ShopOffer.SupplyPack
            };
            int seed = Math.Abs(floorNum * 37 + reroll * 19 + slotIdx * 11 + 5);
            for (int step = 0; step < pool.Length; ++step)
            {
                var cand = pool[(seed + step) % pool.Length];
                if (cand != avoidA && cand != avoidB) return cand;
            }
            return ShopOffer.Microwave;
        }

        private void RerollFloorShop(int floor)
        {
            int next = Math.Min(250, rooms[floor].ShopRerolls + 1);
            rooms[floor].ShopRerolls = (byte)next;
            int num = rooms[floor].Number;
            var o0 = RollOffer(num, next, 0, ShopOffer.SupplyPack, ShopOffer.SupplyPack);
            var o1 = RollOffer(num, next, 1, o0, o0);
            var o2 = RollOffer(num, next, 2, o0, o1);
            rooms[floor].ShopOffer0 = o0;
            rooms[floor].ShopOffer1 = o1;
            rooms[floor].ShopOffer2 = o2;
        }

        private void RotateOfferSlot(int floor, int slotIdx)
        {
            int next = Math.Min(250, rooms[floor].ShopRerolls + 1);
            rooms[floor].ShopRerolls = (byte)next;
            int num = rooms[floor].Number;
            if (slotIdx == 0)
                rooms[floor].ShopOffer0 = RollOffer(num, next, 0, rooms[floor].ShopOffer1, rooms[floor].ShopOffer2);
            else if (slotIdx == 1)
                rooms[floor].ShopOffer1 = RollOffer(num, next, 1, rooms[floor].ShopOffer0, rooms[floor].ShopOffer2);
            else
                rooms[floor].ShopOffer2 = RollOffer(num, next, 2, rooms[floor].ShopOffer0, rooms[floor].ShopOffer1);
        }

        internal const int CostGacha = 50;

        private void HandleVending(int slot, int floor, KitKeys keys, bool rerollPressed, bool gachaPressed = false)
        {
            var map = layout.For(floor);
            var pos = people[slot].Position;
            if (pos.DistanceTo(map.Annex.Vending) > AnnexPlan.VendingRadius ||
                !map.Visible(pos, map.Annex.Vending)) return;

            if (gachaPressed)
            {
                if (kits[slot].Coins < CostGacha) { Tell(slot, Bulletin.NoCoins); return; }
                kits[slot].Coins -= CostGacha;
                int roll = Math.Abs(now * 31 + slot * 17 + rooms[floor].ShopRerolls * 13 + shopBuys[slot] * 7) % 6;
                rooms[floor].ShopRerolls = (byte)Math.Min(250, rooms[floor].ShopRerolls + 1);
                var pPos = people[slot].Position;
                var fwd = PlanPoint.Forward(people[slot].Yaw);
                switch (roll)
                {
                    case 0: // ★ GOLDEN PAN JACKPOT!
                        Gain(slot, StampBook.Boss);
                        kits[slot].Weapon = Weapon.Pan;
                        kits[slot].WeaponTier = 2;
                        kits[slot].Mods |= ComboMod.RicochetPan;
                        burst[slot] = 0;
                        AwardCoins(slot, 0, 80);
                        Tell(slot, Bulletin.Jackpot);
                        break;
                    case 1: // ★ TEAM BONUS RED PACKET (+180c + Rush)!
                        AwardFloorCoins(floor, slot, 180, 65);
                        for (int i = 0; i < kits.Length; ++i)
                            if (On(i, floor)) kits[i].RushUntil = Math.Max(kits[i].RushUntil, now + 360);
                        Tell(slot, Bulletin.CrateLoot);
                        break;
                    case 2: // ★ FULL COMBO OVERDRIVE!
                        kits[slot].Mods |= ComboMod.Overclock | ComboMod.RocketChair | ComboMod.MagnetCart;
                        kits[slot].Item = Supply.Grapple;
                        AwardCoins(slot, 0, 60);
                        Tell(slot, Bulletin.WeaponOverclock);
                        break;
                    case 3: // 💥 LIVE MICROWAVE MISFIRE (1.4s fuse right at your feet — RUN!)
                    {
                        var drop = GroundMotion.Slide(pPos, fwd * 0.9, 0.34, map);
                        AddProp(new ChaosProp { Kind = ChaosPropKind.Microwave, Floor = floor, Owner = slot,
                            Born = now, FuseUntil = now + 70, Position = drop, Velocity = fwd * 3.0, Target = drop });
                        kits[slot].Coins = Math.Min(9999, kits[slot].Coins + 30);
                        Tell(slot, Bulletin.ThrowMicrowave);
                        break;
                    }
                    case 4: // 🍌 TRIPLE COFFEE FLOOD SLAPSTICK!
                    {
                        var s1 = GroundMotion.Slide(pPos, fwd * 1.0, 0.35, map);
                        var s2 = GroundMotion.Slide(pPos, fwd * -1.1, 0.35, map);
                        AddProp(new ChaosProp { Kind = ChaosPropKind.CoffeeSpill, Floor = floor, Owner = slot,
                            Born = now, FuseUntil = now + ShowdownTuning.CoffeeSpillDurationTicks, Position = s1, Target = s1 });
                        AddProp(new ChaosProp { Kind = ChaosPropKind.CoffeeSpill, Floor = floor, Owner = slot,
                            Born = now, FuseUntil = now + ShowdownTuning.CoffeeSpillDurationTicks, Position = s2, Target = s2 });
                        kits[slot].Item = Supply.CoffeeSpill;
                        kits[slot].SlipUntil = now + 130;
                        ApplyPlayerImpulse(slot, fwd * 7.5, 16);
                        Tell(slot, Bulletin.Slipped);
                        break;
                    }
                    default: // 🚨 AIRDROP LOOT + BOSS WAKEUP AMBUSH!
                    {
                        var spot = GroundMotion.Slide(pPos, fwd * 2.2, 0.45, map);
                        AddProp(new ChaosProp { Kind = ChaosPropKind.DeliveryCrate, Floor = floor, Owner = slot,
                            Born = now, FuseUntil = now + 640, Position = spot, Target = spot });
                        if (rooms[floor].Boss.Alive)
                            rooms[floor].Boss.Wakes = Math.Min(rooms[floor].Boss.Wakes, now);
                        AwardCoins(slot, 0, 75);
                        Tell(slot, Bulletin.CrateLoot);
                        break;
                    }
                }
                RecordShopPurchase(slot);
                return;
            }

            if (rerollPressed)
            {
                if (kits[slot].Coins < ShowdownTuning.CostReroll) { Tell(slot, Bulletin.NoCoins); return; }
                kits[slot].Coins -= ShowdownTuning.CostReroll;
                RerollFloorShop(floor);
                Tell(slot, Bulletin.ShopReroll);
                return;
            }

            int pickIndex = (keys & KitKeys.Shop1) != 0 ? 0 :
                (keys & KitKeys.Shop2) != 0 ? 1 :
                (keys & KitKeys.Shop3) != 0 ? 2 : -1;
            if (pickIndex < 0) return;

            var offer = rooms[floor].Offer(pickIndex);
            int price = OfferPrice(offer);
            if (kits[slot].Coins < price) { Tell(slot, Bulletin.NoCoins); return; }
            kits[slot].Coins -= price;

            switch (offer)
            {
                case ShopOffer.WeaponMod:
                {
                    bool ownsPan = kits[slot].Weapon == Weapon.Pan || kits[slot].Has(StampBook.Boss);
                    if (ownsPan && !kits[slot].HasMod(ComboMod.RicochetPan))
                    {
                        kits[slot].Mods |= ComboMod.RicochetPan;
                        kits[slot].Weapon = Weapon.Pan;
                        burst[slot] = 0;
                    }
                    else if (!kits[slot].HasMod(ComboMod.StunStapler))
                    {
                        Gain(slot, StampBook.Gun(Weapon.Stapler));
                        kits[slot].Weapon = Weapon.Stapler;
                        burst[slot] = 0;
                        kits[slot].Mods |= ComboMod.StunStapler;
                    }
                    else if (!kits[slot].HasMod(ComboMod.RicochetPan))
                    {
                        kits[slot].Mods |= ComboMod.RicochetPan;
                        if (ownsPan)
                        {
                            kits[slot].Weapon = Weapon.Pan;
                            burst[slot] = 0;
                        }
                        else
                        {
                            kits[slot].StylePoints = Math.Min(9999, kits[slot].StylePoints + 35);
                            kits[slot].ReadyAt = now;
                        }
                    }
                    else
                    {
                        kits[slot].StylePoints = Math.Min(9999, kits[slot].StylePoints + 35);
                        kits[slot].ReadyAt = now;
                    }
                    Tell(slot, Bulletin.BuyMod);
                    break;
                }
                case ShopOffer.MobilityMod:
                    if (!kits[slot].HasMod(ComboMod.RocketChair))
                        kits[slot].Mods |= ComboMod.RocketChair;
                    else if (!kits[slot].HasMod(ComboMod.JetCart))
                        kits[slot].Mods |= ComboMod.JetCart;
                    else
                    {
                        kits[slot].RushUntil = Math.Max(kits[slot].RushUntil, now + 400);
                        kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 400);
                    }
                    Tell(slot, Bulletin.BuyMobility);
                    break;
                case ShopOffer.SupplyPack:
                {
                    Supply[] pool = { Supply.Bubble, Supply.Coffee, Supply.Remote };
                    Supply pick = pool[(now + slot + shopBuys[slot]) % pool.Length];
                    kits[slot].Item = pick;
                    Gain(slot, 6 + (int)pick);
                    ClearSlow(slot, -1);
                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 200);
                    Tell(slot, Bulletin.BuySupply);
                    CheckAutoCombos(slot);
                    break;
                }
                case ShopOffer.Microwave:
                    kits[slot].Item = Supply.Microwave;
                    Tell(slot, Bulletin.BuySupply);
                    break;
                case ShopOffer.CoffeeSpill:
                    kits[slot].Item = Supply.CoffeeSpill;
                    Tell(slot, Bulletin.BuySupply);
                    break;
                case ShopOffer.Grapple:
                    kits[slot].Item = Supply.Grapple;
                    Tell(slot, Bulletin.BuySupply);
                    break;
                case ShopOffer.Overclock:
                    kits[slot].WeaponTier = (byte)Math.Min(2, kits[slot].WeaponTier + 1);
                    kits[slot].Mods |= ComboMod.Overclock;
                    kits[slot].ReadyAt = now;
                    AwardCoins(slot, 0, 35);
                    Tell(slot, Bulletin.WeaponOverclock);
                    break;
                case ShopOffer.MagnetCart:
                    kits[slot].Mods |= ComboMod.MagnetCart;
                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 260);
                    AwardCoins(slot, 0, 30);
                    Tell(slot, Bulletin.BuyMobility);
                    break;
                case ShopOffer.CoffeeRush:
                    for (int i = 0; i < kits.Length; ++i)
                    {
                        if (!On(i, floor)) continue;
                        ClearSlow(i, slot);
                        kits[i].RushUntil = Math.Max(kits[i].RushUntil, now + 380);
                        kits[i].GuardUntil = Math.Max(kits[i].GuardUntil, now + 300);
                    }
                    AwardCoins(slot, 0, 25);
                    Tell(slot, Bulletin.Rush);
                    break;
            }
            // Keep first 3 classic offers intact on initial un-rerolled shelf so classic combos stay predictable,
            // and rotate roguelite shelves on subsequent buys/rerolls!
            if (rooms[floor].ShopRerolls > 0 || (int)offer > 2)
                RotateOfferSlot(floor, pickIndex);
            RecordShopPurchase(slot);
        }

        private void RecordShopPurchase(int slot)
        {
            ++shopBuys[slot];
            if (shopBuys[slot] >= 3) RecordHighlight(HighlightKind.Shopaholic, shopBuys[slot]);
        }

        private void ApplyStunStapler(int floor, int actorIndex, int ownerSlot)
        {
            if (actorIndex == 4)
            {
                if (!director.Alive || director.Attack == Strike.Audit || directorTapeImmuneUntil > now) return;
                int dur = directorTapeTier == 0 ? ShowdownTuning.StunStaplerBossTicks :
                    directorTapeTier == 1 ? 40 : 25;
                Doze(ref director, Math.Max(director.Stunned, now + dur));
                directorTapeImmuneUntil = now + dur + 160;
                directorTapeTier = Math.Min(2, directorTapeTier + 1);
                Gag(floor, -1, -1, Mishap.Taped, director.Position);
                rooms[floor].Victim = Role.Director;
                if (ValidPlayer(ownerSlot)) Tell(ownerSlot, Bulletin.Taped);
                RecordHighlight(HighlightKind.StunBoss, 1);
                return;
            }

            var foe = rooms[floor].Actor(actorIndex);
            if (!foe.Alive) return;
            if (actorIndex == 1)
            {
                // Never cancel a locked Boss Seal or leave-form signing, and enforce boss DR/immunity.
                if (foe.Attack == Strike.Seal || Signing(floor, 1) || tapeImmuneUntil[floor] > now) return;
                int tier = tapeBossTier[floor];
                int dur = tier == 0 ? ShowdownTuning.StunStaplerBossTicks : tier == 1 ? 40 : 25;
                Doze(ref foe, Math.Max(foe.Stunned, now + dur));
                SetActor(floor, 1, foe);
                tapeImmuneUntil[floor] = now + dur + 160;
                tapeBossTier[floor] = Math.Min(2, tier + 1);
                Gag(floor, -1, 1, Mishap.Taped, foe.Position);
                if (ValidPlayer(ownerSlot)) Tell(ownerSlot, Bulletin.Taped);
                RecordHighlight(HighlightKind.StunBoss, 1);
                return;
            }

            CancelSpecial(floor, actorIndex);
            Doze(ref foe, Math.Max(foe.Stunned, now + ShowdownTuning.StunStaplerTicks));
            SetActor(floor, actorIndex, foe);
            Gag(floor, -1, actorIndex, Mishap.Taped, foe.Position);
            if (ValidPlayer(ownerSlot)) Tell(ownerSlot, Bulletin.Taped);
        }

        private void RewardDeliveries(Snapshot next, System.Collections.Generic.List<ChairAction> chairs)
        {
            if (next.Stamped != null && next.Stamped.Count > 0)
            {
                for (int s = 0; s < next.Stamped.Count; ++s)
                {
                    string id = next.Stamped[s];
                    int rIdx = -1;
                    for (int i = 0; i < riders.Length; ++i)
                        if (riders[i].Id == id) { rIdx = i; break; }
                    if (rIdx < 0) continue;
                    int floor = riders[rIdx].Floor;
                    bool fromSlide = lastSlideTick[rIdx] > 0 && next.Tick - lastSlideTick[rIdx] <= 350;
                    int slideOwner = lastSlideSlot[rIdx];
                    AwardFloorCoins(floor, slideOwner, ShowdownTuning.CoinDelivery, 50);
                    if (campaignStage > 0)
                    {
                        if (rIdx == 0) AwardFloorCoins(floor, slideOwner, 150, 80);       // Hot-Potato Overtime Bomb bonus!
                        else if (rIdx == 1) AwardFloorCoins(floor, slideOwner, 200, 100); // Golden VIP Slacker jackpot!
                    }
                    for (int pi = 0; pi < people.Length; ++pi)
                        if (On(pi, floor) && perks[pi] == 3) AwardCoins(pi, 25, 15);      // Stealth Slacker perk bonus
                    if (fromSlide && ValidPlayer(slideOwner))
                        AwardCoins(slideOwner, ShowdownTuning.CoinSlideBonus, 30);
                    lastSlideTick[rIdx] = 0;
                    lastSlideSlot[rIdx] = -1;
                }
            }
            if (chairs != null)
            {
                for (int i = 0; i < chairs.Count; ++i)
                {
                    var pass = chairs[i];
                    if (pass.Catcher < 0 || pass.Catcher == pass.Sender) continue;
                    AwardCoins(pass.Catcher, ShowdownTuning.CoinRelayBonus, 40);
                    AwardCoins(pass.Sender, ShowdownTuning.CoinRelayBonus, 40);
                    RecordHighlight(HighlightKind.RelayHero, 1);
                }
            }
        }
    }
}
