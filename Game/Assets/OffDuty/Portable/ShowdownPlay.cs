using System;
using System.Collections.Generic;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One authority for both offline and LAN rounds. The only input from a
    // guest is an edge and a look delta. All pickups and hits are physical.
    internal sealed partial class ShowdownPlay
    {
        private readonly TowerLayout layout;
        private readonly StaffKit[] kits;
        private readonly TapeStrip[] strips;
        private readonly DepartmentState[] rooms;
        private readonly PaperShot[] shots = new PaperShot[ShowdownFrame.Limit];
        private readonly int[] repeat, burst, lastBash, lastMat, lastGust;
        private readonly double[] burstYaw;
        private readonly int[] wingCalls, callBy;
        private readonly int[] chuteTicks;
        private readonly int[] burnoutAt;
        private readonly int[] perks;
        private readonly int[] hotPotatoTicks;
        private readonly bool[] useEdge;
        private readonly List<int> chuteMovedRiders = new List<int>();
        private readonly Pursuit[] way;
        private readonly PlayerBody[] people;
        private readonly PassengerBody[] riders;
        private readonly bool[] active, riding;
        private readonly bool isExplore, isRehearsal;
        private readonly SliceRules slice;
        internal bool IsSlice { get { return slice != null; } }
        internal bool SliceExitClosed { get { return slice != null && slice.ExitClosed; } }
        internal bool SliceMeetingLocked(string id) { return slice != null && slice.IsMeetingLocked(id); }
        internal void SliceEnforceRiderDoor(ref PassengerBody rider) { if (slice != null) slice.EnforceDoorBarrierOnRider(ref rider); }
        private int now, count, extraVisitedMask;
        private Snapshot state;
        private int guns, apparel, items;
        private BigEventKind bigEvent = BigEventKind.None;
        private int eventAt = 0, eventUntil = 0;
        private int directorFloor = -1;
        private Manager director = default(Manager);
        private HighlightKind highlight = HighlightKind.None;
        private int highlightCount = 0;

        internal ShowdownPlay(TowerLayout layout, PlayerBody[] people, PassengerBody[] riders,
            bool[] active, bool[] riding, bool explore = false, bool rehearsal = false, int campaignStage = 0, bool sliceMode = false)
        {
            this.layout = layout;
            this.people = people;
            this.riders = riders;
            this.active = active;
            this.riding = riding;
            isExplore = explore;
            isRehearsal = rehearsal;
            this.campaignStage = campaignStage;
            int fc = layout.FloorCount;
            rooms = new DepartmentState[fc];
            ceoPhaseNotified = new int[fc];
            kits = new StaffKit[people.Length];
            if (explore)
                for (int i = 0; i < kits.Length; ++i) kits[i].Coins = 300;
            strips = new TapeStrip[people.Length];
            repeat = new int[people.Length];
            burst = new int[people.Length];
            burstYaw = new double[people.Length];
            signing = new int[people.Length];
            looking = new int[people.Length];
            wasUsing = new bool[people.Length];
            useEdge = new bool[people.Length];
            chuteTicks = new int[people.Length];
            burnoutAt = new int[people.Length];
            perks = new int[people.Length];
            hotPotatoTicks = new int[riders.Length];
            podiumTicks = new int[people.Length];
            jetCooldown = new int[people.Length];
            shopBuys = new int[people.Length];
            knockVel = new PlanPoint[people.Length];
            slipVel = new PlanPoint[people.Length];
            cartBowlUntil = new int[people.Length];
            cartScoopCooldown = new int[people.Length];
            lastBash = new int[riders.Length];
            lastMat = new int[riders.Length];
            lastGust = new int[riders.Length];
            rocketSlideTick = new int[riders.Length];
            rocketBashMask = new int[riders.Length];
            lastSlideTick = new int[riders.Length];
            lastSlideSlot = new int[riders.Length];
            for (int i = 0; i < lastSlideSlot.Length; ++i) lastSlideSlot[i] = -1;
            wingCalls = new int[riders.Length];
            callBy = new int[riders.Length];
            backAtDesk = new int[riders.Length];
            detours = new Pursuit[riders.Length];
            destinations = new PlanPoint[riders.Length];
            attacks = new int[fc];
            pursuit = new Pursuit[fc * ShowdownTuning.DeputiesPerFloor];
            provoked = new int[fc * ShowdownTuning.DeputiesPerFloor];
            traitImmuneUntil = new int[fc * ShowdownTuning.ActorsPerFloor];
            foamImmuneUntil = new int[fc * ShowdownTuning.ActorsPerFloor];
            slipImmuneUntil = new int[fc * ShowdownTuning.ActorsPerFloor];
            bossTraitTier = new int[fc];
            bossTraitLastAt = new int[fc];
            tapeImmuneUntil = new int[fc];
            tapeBossTier = new int[fc];
            way = new Pursuit[fc * 2 + riders.Length];
            for (int i = 0; i < way.Length; ++i) way[i] = new Pursuit();
            if (sliceMode)
            {
                slice = new SliceRules(layout, people, riders);
                rooms[0] = new DepartmentState
                {
                    Number = layout.For(0).Number,
                    Boss = SliceRules.CreateBoss(),
                    BossArchetype = BossKind.Classic,
                    WeaponMask = 0xF,
                    ItemMask = 0xF,
                    LockerMask = 0xF,
                    SpareMask = 0xF
                };
            }
            else
            {
                Open(0);
            }
        }

        internal int ConsumeVisited()
        {
            int m = extraVisitedMask;
            extraVisitedMask = 0;
            return m;
        }

        internal void ConsumeRelocations(Action<int> onMoved)
        {
            if (chuteMovedRiders.Count == 0) return;
            for (int i = 0; i < chuteMovedRiders.Count; ++i)
                onMoved(chuteMovedRiders[i]);
            chuteMovedRiders.Clear();
        }

        // Draw a bag from the public, already-revealed layout only. Two
        // otherwise identical openings cannot leak the hidden stops/event.
        private static int Choose(ref int bag, int size, int random)
        {
            if (bag == 0) bag = (1 << size) - 1;
            int n = (random & 0x7fffffff) % StampBook.Size(bag);
            for (int i = 0; i < size; ++i)
            {
                if ((bag & (1 << i)) == 0 || n-- > 0) continue;
                bag &= ~(1 << i);
                return 1 + i;
            }
            throw new InvalidOperationException("Empty supply bag");
        }

        private void Open(int floor)
        {
            var map = layout.For(floor);
            int mix = (((map.Number * 2 + map.Layout) * 2 + map.Toys[0].Variant) * 3 +
                (int)map.Toys[1].Kind) * 2 + map.Toys[1].Variant;
            var draw = new Random(317 + mix * 7919);
            var bossKind = BossKindFor(map.Number, campaignStage);
            var room = new DepartmentState { Number = map.Number,
                Weapon = (Weapon)Choose(ref guns, 3, draw.Next()),
                Wear = (Workwear)Choose(ref apparel, 3, draw.Next()),
                Item = (Supply)Choose(ref items, 4, draw.Next()),
                ShopOffer0 = ShopOffer.WeaponMod,
                ShopOffer1 = ShopOffer.MobilityMod,
                ShopOffer2 = ShopOffer.SupplyPack,
                BossArchetype = bossKind };
            room.Spare = (Supply)(1 + ((int)room.Item + draw.Next(3)) % 4);
            if (floor != 1) room.Snitch = Spawn(floor, false);
            if (floor % 2 == 1 || (campaignStage > 0 && floor == 0) || map.Number == 2)
                room.Boss = Spawn(floor, true, bossKind);
            Cast(floor, mix, ref room);
            rooms[floor] = room;
            if (campaignStage > 0 && floor == 0)
                SpawnGreedRelic(floor, map);
        }

        internal ShowdownFrame Frame()
        {
            return new ShowdownFrame(kits, rooms, strips, shots, count, true,
                bigEvent, eventAt, eventUntil, directorFloor, director, highlight, highlightCount,
                props, propCount, ChaosFriendlyFire, campaignStage,
                slice == null ? default(SliceState) : slice.Snapshot);
        }

        internal void NoteAirToss(int slot)
        {
            if (!ValidPlayer(slot)) return;
            Tell(slot, Bulletin.CoworkerToss);
            AwardCoins(slot, 0, 15);
        }

        internal double Scale(int slot, int tick)
        {
            return kits[slot].Stride(tick);
        }

        private int ConnectedCount()
        {
            int connected = 0;
            for (int i = 0; i < active.Length; ++i)
                if (active[i]) ++connected;
            return connected > 0 ? connected : Math.Max(1, people.Length);
        }

        private bool ValidPlayer(int slot)
        {
            return slot >= 0 && slot < kits.Length;
        }

        private bool ValidOwner(PaperShot p)
        {
            return !p.Pie && !p.Laser && ValidPlayer(p.Owner);
        }

        private bool On(int slot, int floor)
        {
            return slot >= 0 && slot < people.Length && active[slot] && !riding[slot] &&
                people[slot].Floor == floor && people[slot].RideTicks == 0;
        }

        private bool Free(int i, int floor)
        {
            var r = riders[i];
            return r.Active && r.Floor == floor && state.Progress[r.Id] == 0 &&
                Reach.Owner(state, r.Id) < 0 && !state.Seats.Contains(r.Id) &&
                !state.Returns.ContainsKey(r.Id) && !layout.For(floor).Delivery.Contains(r.Position);
        }

        private void Tell(int slot, Bulletin story)
        {
            kits[slot].Story = story;
            kits[slot].StoryAt = now;
        }

        private void Gain(int slot, int stamp)
        {
            if (!kits[slot].Has(stamp)) kits[slot].FoundAt = now;
            kits[slot].Album |= 1 << stamp;
        }

        internal void ApplyLoadout(CampaignLoadout[] carry)
        {
            if (carry == null) return;
            for (int i = 0; i < kits.Length && i < carry.Length; ++i)
            {
                var c = carry[i];
                kits[i].Weapon = c.Weapon;
                kits[i].WeaponTier = c.WeaponTier;
                kits[i].Wear = c.Wear;
                kits[i].Item = c.Item;
                kits[i].Mods = c.Mods;
                kits[i].Coins = Math.Max(0, c.Coins);
                kits[i].StylePoints = Math.Max(0, c.StylePoints);
                kits[i].Album |= c.Album;
            }
        }

        internal void PrepareLobbySandbox()
        {
            if (rooms.Length > 0)
            {
                rooms[0].Snitch = default(Manager);
                rooms[0].Boss = default(Manager);
                rooms[0].Left = default(Deputy);
                rooms[0].Right = default(Deputy);
            }
            int allWeapons = (1 << StampBook.Gun(Weapon.Stapler)) | (1 << StampBook.Gun(Weapon.Cannon)) |
                (1 << StampBook.Gun(Weapon.Shredder)) | (1 << StampBook.Boss);
            for (int i = 0; i < kits.Length; ++i)
            {
                kits[i].Album |= allWeapons;
                kits[i].Coins = 999;
                if (kits[i].Item == Supply.None) kits[i].Item = Supply.Microwave;
            }
        }

        internal void ApplyPerk(int slot, int perkIndex)
        {
            if (!ValidPlayer(slot) || perkIndex <= 0 || perkIndex >= CareerBook.Perks.Length) return;
            perks[slot] = perkIndex;
            if (perkIndex == 1)
            {
                // Demolitionist: starts with Overloaded Microwave ready!
                if (kits[slot].Item == Supply.None) kits[slot].Item = Supply.Microwave;
            }
            else if (perkIndex == 2)
            {
                // Blame Deflector: +40 starting coins + counter-stun pulse when struck
                kits[slot].Coins = Math.Min(9999, kits[slot].Coins + 40);
            }
            else if (perkIndex == 3)
            {
                // Stealth Slacker: starts with Coffee Spill + +25c per delivery
                if (kits[slot].Item == Supply.None) kits[slot].Item = Supply.CoffeeSpill;
            }
            else if (perkIndex == 4)
            {
                // Capitalist Boss: +120 starting coins + +25% all coin gains
                kits[slot].Coins = Math.Min(9999, kits[slot].Coins + 120);
            }
        }

        internal bool BossKeycardLocked()
        {
            return campaignStage > 0 && rooms.Length > 0 && rooms[0].Boss.Maximum > 0 && rooms[0].Boss.Alive;
        }

        internal void NoteKeycardLocked(int slot)
        {
            if (!ValidPlayer(slot)) return;
            if (kits[slot].Story != Bulletin.NoSpace || now - kits[slot].StoryAt >= 45)
                Tell(slot, Bulletin.NoSpace);
        }

        private void ClearSlow(int slot, int rescuer)
        {
            if (slot < 0 || slot >= kits.Length || kits[slot].SlowUntil <= now) return;
            bool wasDowned = kits[slot].Downed(now);
            if (rescuer >= 0 && rescuer < kits.Length && rescuer != slot)
            {
                Gain(rescuer, StampBook.Rescue);
                if (wasDowned)
                {
                    AwardCoins(rescuer, 45, 60);
                    kits[slot].BoostUntil = Math.Max(kits[slot].BoostUntil, now + 150);
                    Tell(rescuer, Bulletin.Rescued);
                    Tell(slot, Bulletin.Rescued);
                }
            }
            kits[slot].SlowUntil = Math.Max(1, Math.Min(kits[slot].SlowUntil, now));
            if (wasDowned) kits[slot].TumbleUntil = 0;
            burnoutAt[slot] = 0;
        }

        private bool TryReviveNearby(int slot, int floor)
        {
            for (int other = 0; other < people.Length; ++other)
            {
                if (other == slot || !On(other, floor) || !kits[other].Downed(now)) continue;
                if (people[slot].Position.DistanceTo(people[other].Position) > 2.15) continue;
                ClearSlow(other, slot);
                return true;
            }
            return false;
        }

        internal void Complete(Snapshot next, List<ChairAction> chairs)
        {
            if (slice != null) return;
            FinishJokes(next);
            RewardDeliveries(next, chairs);
            if (chairs != null)
                for (int i = 0; i < chairs.Count; ++i)
                {
                    var pass = chairs[i];
                    if (pass.Catcher < 0 || pass.Catcher == pass.Sender) continue;
                    Gain(pass.Catcher, StampBook.Relay);
                    Gain(pass.Sender, StampBook.Relay);
                    if (ValidPlayer(pass.Catcher) && ValidPlayer(pass.Sender))
                    {
                        ++alleyOopCount;
                        AwardCoins(pass.Catcher, ShowdownTuning.CoinAlleyOop, 65);
                        AwardCoins(pass.Sender, ShowdownTuning.CoinAlleyOop, 65);
                        Tell(pass.Catcher, Bulletin.AlleyOop);
                        Tell(pass.Sender, Bulletin.AlleyOop);
                        Gag(people[pass.Catcher].Floor, -1, -1, Mishap.AlleyOop, people[pass.Catcher].Position);
                        RecordHighlight(HighlightKind.AlleyOop, alleyOopCount);
                    }
                }
            if (next.Reason == RoundEnd.AllHome)
                for (int i = 0; i < kits.Length; ++i) if (active[i]) Gain(i, StampBook.Sweep);
        }

        private void SpawnSlicePaper(int owner, PlanPoint from, double yaw)
        {
            if (count >= shots.Length) return;
            shots[count++] = new PaperShot { Floor = 0, Owner = owner, Born = now, Weapon = Weapon.Paper, Position = from, Yaw = yaw };
        }

        private void StepSlicePaperShots()
        {
            var map = layout.For(0);
            var target = slice.Snapshot.DecoyPos;
            for (int i = count - 1; i >= 0; --i)
            {
                var p = shots[i];
                var step = PlanPoint.Forward(p.Yaw) * (p.Speed * GroundMotion.Step);
                var to = p.Position + step;
                bool arrived = to.DistanceTo(target) <= 0.55 || !map.Visible(p.Position, to) || now - p.Born >= 22;
                if (arrived)
                {
                    shots[i] = shots[--count];
                    continue;
                }
                p.Position = to;
                shots[i] = p;
            }
        }

        internal void Step(Snapshot before, PlayerIntent[] commands, int mask, CartBody cart, bool[] blocked = null)
        {
            state = before;
            now = before.Tick + 1;
            if (slice != null)
            {
                slice.Step(before, commands, blocked, cart, ref rooms[0], ref kits[0], SpawnSlicePaper);
                StepSlicePaperShots();
                return;
            }
            for (int i = 0; i < riders.Length; ++i)
            {
                if (riders[i].Active && riders[i].OnChair)
                {
                    lastSlideTick[i] = riders[i].SlideTick;
                    lastSlideSlot[i] = riders[i].SlideSlot;
                }
            }
            for (int f = 0; f < rooms.Length; ++f)
            {
                if ((mask & (1 << f)) == 0) continue;
                if (rooms[f].Number == 0) Open(f);
                if (rooms[f].DoorTick > 0) continue;
                var door = layout.For(f).Annex.HiddenDoor;
                bool reveal = cart.Floor == f && !cart.Riding && cart.Position.DistanceTo(door) < 3.65;
                for (int i = 0; i < riders.Length && !reveal; ++i)
                    reveal = riders[i].Active && riders[i].Floor == f && riders[i].Position.DistanceTo(door) < 4.0;
                for (int i = 0; i < people.Length; ++i)
                    if (On(i, f) && people[i].Position.DistanceTo(door) < 4.25)
                    {
                        Tell(i, Bulletin.Secret);
                        reveal = true;
                    }
                if (reveal)
                {
                    rooms[f].DoorTick = now;
                    AwardFloorCoins(f, -1, ShowdownTuning.CoinSecretDoor, 25);
                }
            }
            for (int i = 0; i < people.Length; ++i)
            {
                int f = people[i].Floor;
                if (!On(i, f)) { burst[i] = signing[i] = podiumTicks[i] = chuteTicks[i] = kits[i].RailAt = 0; wasUsing[i] = useEdge[i] = false; continue; }
                var cmd = commands[i];
                useEdge[i] = cmd.UseHeld && !wasUsing[i];
                if (!cmd.MissingPose) wasUsing[i] = cmd.UseHeld;
                RequestLeave(i, f);
                Dolly(i, f, cmd);
                var position = people[i].Position;
                PickUp(i, position, layout.For(f), ref rooms[f]);
                if ((cmd.Kit & KitKeys.Weapon) != 0) Cycle(i, true);
                if ((cmd.Kit & KitKeys.Wear) != 0) Cycle(i, false);
                if (cmd.Emote != EmoteKind.None) TriggerEmote(i, cmd.Emote);
                if (cmd.UseHeld && !kits[i].Downed(now)) TryReviveNearby(i, f);
                if (cmd.DropPressed && !kits[i].Downed(now)) DropSupplyToFloor(i, f);
                bool jetHandled = HandleJetInput(i, f, cmd.Kit, cart);
                if ((cmd.Kit & KitKeys.Tool) != 0 && !jetHandled) Use(i, f);
                if (((cmd.Kit & (KitKeys.Shop1 | KitKeys.Shop2 | KitKeys.Shop3)) != 0 || cmd.RerollPressed || cmd.GachaPressed) && !jetHandled)
                    HandleVending(i, f, cmd.Kit, cmd.RerollPressed, cmd.GachaPressed);
                if (!kits[i].Downed(now) && !state.Holders.ContainsKey(i) && !cmd.GrabPressed)
                    Fire(i, f, cmd.SlidePressed);
                else burst[i] = 0;
            }
            for (int f = 0; f < rooms.Length; ++f)
            {
                if (rooms[f].Number == 0) continue;
                Department(f, ref rooms[f], cart);
                StepJetFoam(f, ref rooms[f], cart);
                StepMagnetCart(f, cart);
                Personalities(f, ref rooms[f]);
                Encounter(f, ref rooms[f]);
                Politics(f, ref rooms[f]);
            }
            StepHotPotato();
            StepCartCrewCarry(cart, commands);
            StepChaosProps();
            StepBigEvents();
            Flight();
        }

        private void StepHotPotato()
        {
            // Campaign Stage Chaos: Coworker 0 is a Hot-Potato Overtime Bomb!
            // Hold > 5.5s without tossing [C] or seating -> comedic overheat blast!
            if (campaignStage <= 0 || riders.Length == 0 || !riders[0].Active) return;
            int holder = Reach.Owner(state, riders[0].Id);
            if (!ValidPlayer(holder) || !On(holder, riders[0].Floor))
            {
                hotPotatoTicks[0] = 0;
                return;
            }
            if (++hotPotatoTicks[0] < 275) return;
            hotPotatoTicks[0] = 0;
            int f = people[holder].Floor;
            var pos = people[holder].Position;
            AddProp(new ChaosProp { Kind = ChaosPropKind.BlastWave, Floor = f, Owner = holder,
                Born = now, FuseUntil = now + ShowdownTuning.MicrowaveWaveTicks, Position = pos, Target = pos });
            ApplyPlayerImpulse(holder, PlanPoint.Forward(people[holder].Yaw + Math.PI) * 9.5, ShowdownTuning.TumbleBlastTicks);
            for (int j = 0; j < ShowdownTuning.ActorsPerFloor; ++j)
            {
                var a = rooms[f].Actor(j);
                if (!a.Alive || a.Position.DistanceTo(pos) > 3.6) continue;
                if (!(j == 1 && a.Attack == Strike.Seal))
                {
                    Doze(ref a, Math.Max(a.Stunned, now + 80));
                    SetActor(f, j, a);
                }
            }
            Gag(f, -1, -1, Mishap.Explosion, pos);
            Tell(holder, Bulletin.MicrowaveBoom);
        }

        private void PickUp(int slot, PlanPoint pos, FloorMap map, ref DepartmentState room)
        {
            var site = map.Annex;
            int bit = 1 << slot;
            if ((room.WeaponMask & bit) == 0 && pos.DistanceTo(site.Armory) <= 1.42 && map.Visible(pos, site.Armory))
            {
                room.WeaponMask |= bit;
                Gain(slot, (int)room.Weapon);
                kits[slot].Weapon = room.Weapon;
                burst[slot] = 0;
                Tell(slot, Bulletin.Armory);
                CheckAutoCombos(slot);
            }
            if ((room.ItemMask & bit) == 0 && pos.DistanceTo(site.Tool) <= 1.27 &&
                map.Visible(pos, site.Tool) && Take(slot, room.Item)) room.ItemMask |= bit;
            if (room.Prize(now) && !kits[slot].Has(StampBook.Boss) &&
                pos.DistanceTo(room.Boss.Position) <= 1.52 && map.Visible(pos, room.Boss.Position))
            {
                Gain(slot, StampBook.Boss);
                kits[slot].Weapon = Weapon.Pan;
                burst[slot] = 0;
                Tell(slot, Bulletin.Jackpot);
                CheckAutoCombos(slot);
            }
            if (room.DoorTick == 0) return;
            int deptIndex = StampBook.Department(map.Number);
            if (deptIndex >= 0)
            {
                int record = 17 + deptIndex;
                if (!kits[slot].Has(record) && pos.DistanceTo(site.File) <= 1.32 && map.Visible(pos, site.File))
                {
                    Gain(slot, record);
                    Tell(slot, Bulletin.Archive);
                }
            }
            if ((room.LockerMask & bit) == 0 && pos.DistanceTo(site.Locker) <= 1.53 && map.Visible(pos, site.Locker))
            {
                room.LockerMask |= bit;
                kits[slot].Wear = room.Wear;
                Gain(slot, 3 + (int)room.Wear);
                Tell(slot, Bulletin.Equipped);
            }
            if ((room.SpareMask & bit) == 0 && pos.DistanceTo(site.Spare) < 1.15 &&
                map.Visible(pos, site.Spare) && Take(slot, room.Spare)) room.SpareMask |= bit;
        }

        private bool Take(int slot, Supply item)
        {
            if (kits[slot].Item != Supply.None)
            {
                if (now - kits[slot].StoryAt > 110) Tell(slot, Bulletin.BagFull);
                return false;
            }
            kits[slot].Item = item;
            Gain(slot, 6 + (int)item);
            Tell(slot, Bulletin.Found);
            CheckAutoCombos(slot);
            return true;
        }

        private void Cycle(int slot, bool gun)
        {
            int value = gun ? (int)kits[slot].Weapon : (int)kits[slot].Wear;
            int options = gun ? 5 : 4;
            for (int i = 1; i < options; ++i)
            {
                int next = (value + i) % options;
                if (gun ? next != 0 && !kits[slot].Has(StampBook.Gun((Weapon)next)) : next == 0 || !kits[slot].Has(3 + next)) continue;
                if (gun) { kits[slot].Weapon = (Weapon)next; burst[slot] = 0; }
                else kits[slot].Wear = (Workwear)next;
                Tell(slot, gun ? Bulletin.Armory : Bulletin.Equipped);
                return;
            }
            Tell(slot, gun ? Bulletin.NoWeapon : Bulletin.NoWear);
        }

        private void Use(int slot, int floor)
        {
            var player = people[slot];
            var tool = kits[slot].Item;
            if (tool == Supply.None) { Tell(slot, Bulletin.NoTool); return; }
            switch (tool)
            {
                case Supply.Tape:
                    if (!TapeStrip.Fits(layout.For(floor), player.Position, player.Yaw))
                    { Tell(slot, Bulletin.NoSpace); return; }
                    strips[slot] = new TapeStrip { Floor = floor, Yaw = player.Yaw, Until = now + 700,
                        Center = player.Position + PlanPoint.Forward(player.Yaw) * 2.15 };
                    Tell(slot, Bulletin.Placed);
                    break;
                case Supply.Bubble:
                    for (int i = 0; i < kits.Length; ++i)
                    {
                        if (!On(i, floor)) continue;
                        ClearSlow(i, slot);
                        kits[i].GuardUntil = now + 400;
                        Tell(i, Bulletin.Guard);
                    }
                    break;
                case Supply.Remote:
                    if (!Call(floor, slot, false)) { Tell(slot, Bulletin.NoTarget); return; }
                    Tell(slot, Bulletin.Call);
                    break;
                case Supply.Coffee:
                    for (int i = 0; i < kits.Length; ++i)
                    {
                        if (!On(i, floor)) continue;
                        ClearSlow(i, slot);
                        kits[i].RushUntil = now + 400;
                        Tell(i, Bulletin.Rush);
                    }
                    break;
                case Supply.Microwave:
                case Supply.CoffeeSpill:
                case Supply.Grapple:
                    if (!UseChaosSupply(slot, floor, tool)) return;
                    break;
            }
            kits[slot].Item = Supply.None;
        }
    }
}
