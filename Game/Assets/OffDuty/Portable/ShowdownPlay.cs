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
        private readonly Pursuit[] way;
        private readonly PlayerBody[] people;
        private readonly PassengerBody[] riders;
        private readonly bool[] active, riding;
        private int now, count;
        private Snapshot state;
        private int guns, apparel, items;
        private BigEventKind bigEvent = BigEventKind.None;
        private int eventAt = 0, eventUntil = 0;
        private int directorFloor = -1;
        private Manager director = default(Manager);
        private HighlightKind highlight = HighlightKind.None;
        private int highlightCount = 0;

        internal ShowdownPlay(TowerLayout layout, PlayerBody[] people, PassengerBody[] riders,
            bool[] active, bool[] riding)
        {
            this.layout = layout;
            this.people = people;
            this.riders = riders;
            this.active = active;
            this.riding = riding;
            int fc = layout.FloorCount;
            rooms = new DepartmentState[fc];
            kits = new StaffKit[people.Length];
            strips = new TapeStrip[people.Length];
            repeat = new int[people.Length];
            burst = new int[people.Length];
            burstYaw = new double[people.Length];
            signing = new int[people.Length];
            looking = new int[people.Length];
            wasUsing = new bool[people.Length];
            podiumTicks = new int[people.Length];
            lastBash = new int[riders.Length];
            lastMat = new int[riders.Length];
            lastGust = new int[riders.Length];
            wingCalls = new int[riders.Length];
            callBy = new int[riders.Length];
            backAtDesk = new int[riders.Length];
            detours = new Pursuit[riders.Length];
            destinations = new PlanPoint[riders.Length];
            attacks = new int[fc];
            pursuit = new Pursuit[fc * ShowdownTuning.DeputiesPerFloor];
            provoked = new int[fc * ShowdownTuning.DeputiesPerFloor];
            traitImmuneUntil = new int[fc * ShowdownTuning.ActorsPerFloor];
            bossTraitTier = new int[fc];
            bossTraitLastAt = new int[fc];
            way = new Pursuit[fc * 2 + riders.Length];
            for (int i = 0; i < way.Length; ++i) way[i] = new Pursuit();
            Open(0);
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
            var room = new DepartmentState { Number = map.Number,
                Weapon = (Weapon)Choose(ref guns, 3, draw.Next()),
                Wear = (Workwear)Choose(ref apparel, 3, draw.Next()),
                Item = (Supply)Choose(ref items, 4, draw.Next()) };
            room.Spare = (Supply)(1 + ((int)room.Item + draw.Next(3)) % 4);
            if (floor != 1) room.Snitch = Spawn(floor, false);
            if (floor == 1 || floor == 3) room.Boss = Spawn(floor, true);
            Cast(floor, mix, ref room);
            rooms[floor] = room;
        }

        internal ShowdownFrame Frame()
        {
            return new ShowdownFrame(kits, rooms, strips, shots, count, true,
                bigEvent, eventAt, eventUntil, directorFloor, director, highlight, highlightCount);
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

        // End an active slow while starting the 0.8 s recovery protection window now.
        // Keeping SlowUntil > 0 preserves Recovering() even if now == 0.
        private void ClearSlow(int slot, int rescuer)
        {
            if (slot < 0 || slot >= kits.Length || kits[slot].SlowUntil <= now) return;
            if (rescuer >= 0 && rescuer < kits.Length && rescuer != slot)
                Gain(rescuer, StampBook.Rescue);
            kits[slot].SlowUntil = Math.Max(1, Math.Min(kits[slot].SlowUntil, now));
        }

        internal void Complete(Snapshot next, List<ChairAction> chairs)
        {
            FinishJokes(next);
            if (chairs != null)
                for (int i = 0; i < chairs.Count; ++i)
                {
                    var pass = chairs[i];
                    if (pass.Catcher < 0 || pass.Catcher == pass.Sender) continue;
                    Gain(pass.Catcher, StampBook.Relay);
                    Gain(pass.Sender, StampBook.Relay);
                }
            if (next.Reason == RoundEnd.AllHome)
                for (int i = 0; i < kits.Length; ++i) if (active[i]) Gain(i, StampBook.Sweep);
        }

        internal void Step(Snapshot before, PlayerIntent[] commands, int mask, CartBody cart)
        {
            state = before;
            now = before.Tick + 1;
            for (int f = 0; f < 4; ++f)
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
                if (reveal) rooms[f].DoorTick = now;
            }
            for (int i = 0; i < people.Length; ++i)
            {
                int f = people[i].Floor;
                if (!On(i, f)) { burst[i] = signing[i] = podiumTicks[i] = kits[i].RailAt = 0; wasUsing[i] = false; continue; }
                var cmd = commands[i];
                RequestLeave(i, f);
                Dolly(i, f, cmd);
                var position = people[i].Position;
                PickUp(i, position, layout.For(f), ref rooms[f]);
                if ((cmd.Kit & KitKeys.Weapon) != 0) Cycle(i, true);
                if ((cmd.Kit & KitKeys.Wear) != 0) Cycle(i, false);
                if ((cmd.Kit & KitKeys.Tool) != 0) Use(i, f);
                if (!state.Holders.ContainsKey(i) && !cmd.GrabPressed)
                    Fire(i, f, cmd.SlidePressed);
                else burst[i] = 0;
            }
            for (int f = 0; f < 4; ++f)
            {
                if (rooms[f].Number == 0) continue;
                Department(f, ref rooms[f], cart);
                Personalities(f, ref rooms[f]);
                Encounter(f, ref rooms[f]);
                Politics(f, ref rooms[f]);
            }
            Flight();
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
            }
            kits[slot].Item = Supply.None;
        }
    }
}
