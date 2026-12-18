using System;
using System.Collections.Generic;
using System.IO;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    // Only the host may send an extended frame. All counts and IDs have
    // closed ranges; no arbitrary strings, reflection or object decoding.
    internal static class ViewWire
    {
        private static readonly string[] Hazards = { "", "M", "W", "T" };

        private static void Put(BinaryWriter w, PlanPoint p) { w.Write(p.X); w.Write(p.Y); }
        internal static void Id(BinaryWriter w, string id) { w.Write((byte)Array.IndexOf(Wire.Targets, id)); }

        internal static byte[] Write(RoomFrame sample, int[] acknowledged)
        {
            var s = sample.State;
            var tower = sample.Effects.Tower;
            using (var buffer = new MemoryStream(1024))
            using (var w = new BinaryWriter(buffer))
            {
                w.Write(Wire.Extended);
                w.Write((ushort)0);
                w.Write(tower == null ? Wire.View : Wire.TowerView);
                w.Write(s.RoundId);
                w.Write(s.Tick);
                w.Write((byte)sample.People.Length);
                int mask = 0;
                foreach (var slot in s.Connected) mask |= 1 << slot;
                w.Write((byte)mask);
                w.Write((byte)sample.VoluntaryMask);
                w.Write((byte)sample.TapMask);
                w.Write((ushort)s.Points);
                w.Write((byte)s.Reason);
                w.Write((byte)s.HoldTicks);
                w.Write((byte)s.VoteRemaining);
                w.Write((byte)s.CooldownRemaining);
                w.Write(s.MustRelease);
                w.Write(s.CanUnload);
                w.Write(sample.Effects.Gear == "K");
                for (int i = 0; i < sample.People.Length; ++i)
                {
                    w.Write(acknowledged[i]);
                    string held;
                    s.Holders.TryGetValue(i, out held);
                    Id(w, held);
                }
                Id(w, s.Seats[0]);
                Id(w, s.Seats[1]);
                w.Write((byte)s.Delivered.Count);
                foreach (string id in s.Delivered) Id(w, id);
                // The ordered delivery list always ends with this step's stamps.
                w.Write((byte)s.Stamped.Count);
                int stories = 0;
                foreach (string text in s.Highlights)
                {
                    int i = RoundEvents.StoryIndex(text);
                    if (i >= 0) stories |= 1 << i;
                }
                if (tower == null) w.Write((byte)stories);
                else w.Write((ushort)stories);
                var incident = s.Incident;
                w.Write((byte)Array.IndexOf(Hazards, incident.Hazard));
                Id(w, incident.Target);
                w.Write((ushort)incident.StartTick);
                w.Write((byte)incident.Phase);
                w.Write((byte)incident.Effect);
                w.Write(s.Slip.Warn);
                Id(w, s.Slip.DroppedId);
                Id(w, s.Slip.SavedId);
                w.Write((byte)s.Returns.Count);
                foreach (var item in s.Returns)
                {
                    Id(w, item.Key);
                    w.Write((byte)item.Value.LockTicks);
                    w.Write(item.Value.Walking);
                }

                var cart = sample.Cart;
                Put(w, cart.Position);
                Put(w, cart.Velocity);
                w.Write(cart.Yaw);
                w.Write(cart.YawRate);
                w.Write(cart.Nudge);
                w.Write(cart.Speed);
                w.Write((byte)cart.RecoveryCooldown);
                foreach (var p in sample.People)
                {
                    Put(w, p.Position);
                    Put(w, p.Velocity);
                    w.Write(p.Yaw);
                    w.Write(p.Pitch);
                    w.Write((byte)p.RecoveryTicks);
                }
                if (tower != null) TowerWire.WriteDirectory(w, sample);
                foreach (var p in sample.Riders)
                {
                    if (tower != null && !tower.Visited(p.Floor)) { Id(w, null); continue; }
                    Id(w, p.Id);
                    w.Write((byte)s.Progress[p.Id]);
                    Put(w, p.Position);
                    Put(w, p.Velocity);
                    w.Write(p.Yaw);
                    if (tower != null) TowerWire.WriteRider(w, p);
                }
                if (tower != null) { ShowdownWire.Write(w, sample.Effects); TowerWire.WriteActions(w, sample.Effects); }
                // Variable-length tails already clamp to Wire.MaxView; enforce a hard
                // ceiling here so the host never crashes with an unhandled exception.
                int total = (int)Math.Min(buffer.Length, Wire.MaxView + Wire.ExtendedHeaderBytes);
                if (buffer.Length > total) buffer.SetLength(total);
                buffer.Position = Wire.FrameHeaderBytes;
                w.Write((ushort)(total - Wire.ExtendedHeaderBytes));
                return buffer.ToArray();
            }
        }

        internal static RoomFrame Read(byte[] data, RoomFrame previous)
        {
            if (data == null || data.Length > Wire.MaxView || data.Length == 0) return null;
            bool tower = data[0] == Wire.TowerView;
            if (!tower && data[0] != Wire.View || previous != null && tower != (previous.Effects.Tower != null))
                return null;
            try
            {
                using (var r = new BinaryReader(new MemoryStream(data, 1, data.Length - 1)))
                {
                    var frame = Decode(r, previous, tower);
                    return r.BaseStream.Position == r.BaseStream.Length ? frame : null;
                }
            }
            catch (EndOfStreamException) { return null; }
            catch (InvalidDataException) { return null; }
        }

        internal static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid room view.");
        }

        internal static int Byte(BinaryReader r, int maximum)
        {
            int value = r.ReadByte();
            Require(value <= maximum);
            return value;
        }

        internal static bool Flag(BinaryReader r) { return Byte(r, 1) != 0; }
        internal static string Id(BinaryReader r, bool cart = false)
        {
            int id = Byte(r, Wire.Targets.Length - 1);
            Require(id != 1 || cart);
            return Wire.Targets[id];
        }

        internal static double Number(BinaryReader r, double limit)
        {
            double value = r.ReadDouble();
            Require(Math.Abs(value) <= limit);
            return value;
        }

        private static PlanPoint Position(BinaryReader r, bool tower)
        {
            if (!tower) return new PlanPoint(Number(r, 32), Number(r, 24));
            var p = new PlanPoint(Number(r, DepartmentLayout.East), Number(r, DepartmentLayout.South));
            Require(p.X >= DepartmentLayout.West && p.Y >= 0);
            return p;
        }

        private static PlanPoint Speed(BinaryReader r)
        {
            return new PlanPoint(Number(r, 1500), Number(r, 1500));
        }

        private static RoomFrame Decode(BinaryReader r, RoomFrame previous, bool tower)
        {
            long round = r.ReadInt64();
            int tick = r.ReadInt32();
            int players = Byte(r, 4);
            Require(round > 0 && tick >= 0 && players > 0);
            int total = Quota.For(players).Total;
            int mask = Byte(r, (1 << players) - 1);
            int voluntary = Byte(r, (1 << players) - 1);
            int tap = Byte(r, (1 << players) - 1);
            Require((voluntary & mask) == 0);
            var active = new List<int>();
            for (int i = 0; i < players; ++i)
                if ((mask & (1 << i)) != 0) active.Add(i);
            int points = r.ReadUInt16();
            var reason = (RoundEnd)Byte(r, (int)RoundEnd.HostLeft);
            bool hostLeft = reason == RoundEnd.HostLeft;
            Require(hostLeft ? mask == 0 : (mask & 1) != 0);
            int hold = Byte(r, Round.ClockOutTicks);
            int vote = Byte(r, Round.VoteTicks);
            int cooldown = Byte(r, Round.CooldownTicks);
            bool release = Flag(r), unload = Flag(r);
            string gear = Flag(r) ? "K" : "P";
            int extraTicks = !hostLeft ? -1 : previous == null ? 0 : previous.State.ExtraTicks;
            int limit = hostLeft
                ? (previous == null ? Quota.For(1).LimitTicks : Quota.For(players).LimitTicks + extraTicks)
                : Quota.For(active.Count).LimitTicks;
            Require(tick <= limit && (reason != RoundEnd.Timeout || tick == limit));
            if (previous != null)
            {
                Require(round == previous.State.RoundId && tick > previous.State.Tick && !previous.State.Finished &&
                    total == previous.State.Total && gear == previous.Effects.Gear && points >= previous.State.Points);
                foreach (int i in active) Require(previous.State.Connected.Contains(i));
                Require((voluntary & previous.VoluntaryMask) == previous.VoluntaryMask);
                for (int i = 1; i < players; ++i)
                    if (((voluntary ^ previous.VoluntaryMask) & (1 << i)) != 0)
                        Require(previous.State.Connected.Contains(i));
            }
            var hands = new Dictionary<int, string>();
            var ack = new int[players];
            var claimed = new HashSet<string>();
            for (int i = 0; i < players; ++i)
            {
                ack[i] = r.ReadInt32();
                Require(ack[i] >= -1 && (!tower || previous == null ||
                    previous.Acknowledged == null || ack[i] >= previous.Acknowledged[i]));
                string held = Id(r, true);
                if (held == null) continue;
                Require(active.Contains(i) && claimed.Add(held));
                hands.Add(i, held);
            }
            var seats = new[] { Id(r), Id(r) };
            foreach (string seat in seats) if (seat != null) Require(claimed.Add(seat));
            int count = Byte(r, total);
            var delivered = new List<string>();
            for (int i = 0; i < count; ++i)
            {
                string id = Id(r);
                Require(id != null && claimed.Add(id));
                delivered.Add(id);
            }
            int stampedCount = Byte(r, count);
            var stamped = delivered.GetRange(count - stampedCount, stampedCount);
            Require(points >= count * 100 && points <= count * 100 + 190);
            Require((reason == RoundEnd.AllHome) == (count == total));
            if (previous != null)
            {
                Require(count - stampedCount == previous.State.Delivered.Count);
                for (int i = 0; i < count - stampedCount; ++i)
                    Require(delivered[i] == previous.State.Delivered[i]);
            }
            var stories = new List<string>();
            int flags = tower ? r.ReadUInt16() : Byte(r, 31);
            int storyCount = tower ? (int)RoundEvents.Story.Catch + 1 : 5;
            Require(flags < (1 << storyCount));
            if (tower)
            {
                Require(tick > 0 || flags == 0);
                if (previous != null)
                    foreach (string text in previous.State.Highlights)
                    {
                        int index = RoundEvents.StoryIndex(text);
                        Require(index < 0 || (flags & (1 << index)) != 0);
                    }
            }
            for (int i = 0; i < storyCount; ++i)
                if ((flags & (1 << i)) != 0) stories.Add(RoundEvents.StoryText(i));
            if (flags == 0) stories.Add("本班 " + total + " 人");
            string hazard = Hazards[Byte(r, 3)], target = Id(r);
            int start = r.ReadUInt16();
            var phase = (IncidentPhase)Byte(r, (int)IncidentPhase.Done);
            var effect = (Effect)Byte(r, (int)Effect.Done);
            Require(start <= tick && (target == null) == (phase == IncidentPhase.Idle) &&
                (target == null) == (hazard.Length == 0) && (target == null) == (start == 0));
            if (previous != null && previous.State.Incident.Target != null)
                Require(target == previous.State.Incident.Target && hazard == previous.State.Incident.Hazard &&
                    start == previous.State.Incident.StartTick);
            var incident = new IncidentState(hazard, target, start, tick, phase, effect);
            var slip = new Slip(Flag(r), Id(r), Id(r));
            var returns = new Dictionary<string, ReturnState>();
            if (Flag(r))
            {
                string id = Id(r);
                Require(id != null && id == target && hazard == "M");
                returns.Add(id, new ReturnState(Byte(r, Round.ReturnLockTicks), Flag(r)));
            }

            var cart = new CartBody {
                Position = Position(r, tower), Velocity = Speed(r), Yaw = Number(r, 7),
                YawRate = Number(r, 400), Nudge = Number(r, 7), Speed = Number(r, 18),
                RecoveryCooldown = Byte(r, CartRecovery.CooldownTicks)
            };
            var people = new PlayerBody[players];
            for (int i = 0; i < players; ++i)
                people[i] = new PlayerBody {
                    Position = Position(r, tower), Velocity = Speed(r), Yaw = Number(r, 7), Pitch = Number(r, 2),
                    RecoveryTicks = Byte(r, CartRecovery.ChargeTicks)
                };
            var directory = tower ? new TowerWire(r, previous, ref cart, people) : null;
            var riders = new PassengerBody[total];
            var progress = new Dictionary<string, int>();
            for (int i = 0; i < riders.Length; ++i)
            {
                string id = Id(r);
                if (tower && id == null)
                {
                    Require(previous == null || previous.Riders[i].Id == null ||
                        directory.CanHideViaChute(previous.Riders[i].Floor));
                    riders[i].Floor = -1;
                    continue;
                }
                Require(id != null && !progress.ContainsKey(id) && (previous == null ||
                    tower && previous.Riders[i].Id == null || previous.Riders[i].Id == id));
                int time = Byte(r, Round.DeliveryTicks);
                Require((time == Round.DeliveryTicks) == delivered.Contains(id));
                progress.Add(id, time);
                riders[i] = new PassengerBody {
                    Id = id, Active = time != Round.DeliveryTicks,
                    Position = Position(r, tower), Velocity = Speed(r), Yaw = Number(r, 7)
                };
                if (tower) directory.ReadRider(r, ref riders[i], i, people.Length, tick, previous);
            }
            foreach (string id in claimed) Require(id == Reach.Handle || progress.ContainsKey(id));
            if (target != null) Require(progress.ContainsKey(target));
            if (slip.DroppedId != null) Require(progress.ContainsKey(slip.DroppedId));
            if (slip.SavedId != null) Require(progress.ContainsKey(slip.SavedId));
            var state = new Snapshot(round, tick, players, active, points, reason, hold, vote, cooldown,
                release, unload, hands, seats, progress, delivered, stamped, stories, incident, slip, returns, extraTicks);
            List<ChairAction> chairs = null;
            ShowdownFrame showdown = null;
            var building = tower ? directory.Finish(r, state, people, riders, cart, previous, out chairs, out showdown) : null;

            // Reuse the host's read-only presentation logic on the exact
            // confirmed pose, not the interpolated or predicted camera.
            foreach (int slot in active)
                people[slot].Focus = Reach.Resolve(people[slot], slot, state, cart, riders, (tap & (1 << slot)) != 0,
                    map: tower ? building.Map(people[slot].Floor) : OfficeLayout.Classic,
                    incidentFloor: tower ? building.IncidentFloor : 0);
            var fx = new OfficeEffects(state, gear, cart, riders, previous == null ? null : previous.Effects, building, chairs, showdown);
            return new RoomFrame(state, fx, cart, people, riders, ack, tap, voluntary);
        }
    }
}
