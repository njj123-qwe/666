using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    // Tower protocol 7. ViewWire owns the shared clock, score, incident,
    // ownership and pose format. No shift, ticket, future map or bag is needed.
    internal sealed class TowerWire
    {
        internal const int MaxFeedback = 200;
        internal const int ChairEntryBytes = 5;
        internal const int FeedbackEntryBytes = 6;
        private const int ChuteFloorNumber = 28;
        private const int FireDrillLiftDuration = 18;
        private const int FireDrillMinTransfer = FireDrillLiftDuration - LiftRide.Opening;
        private static readonly string[] Notices = { null, "", LiftRide.Outside, LiftRide.Occupied,
            LiftRide.Loaded, LiftRide.Recovering, LiftRide.Gripping, LiftRide.Moving, LiftRide.Blocked };
        private readonly FloorMap[] maps = new FloorMap[4];
        private readonly int[] headCount = new int[4];
        private readonly int mask;

        private bool IsChuteFloor(int floor)
        {
            return floor >= 0 && floor < 4 && maps[floor] != null && maps[floor].Number == ChuteFloorNumber;
        }

        private bool HasChuteAbove(int floor)
        {
            return IsChuteFloor((floor + 3) % 4);
        }

        private int ChuteFloor()
        {
            for (int i = 0; i < 4; ++i)
                if (IsChuteFloor(i)) return i;
            return -1;
        }

        internal bool CanHideViaChute(int oldFloor)
        {
            return IsChuteFloor(oldFloor) && maps[(oldFloor + 1) % 4] == null;
        }

        private static bool HopIncludes(int start, int stops, int target)
        {
            if (target < 0 || stops <= 0) return false;
            for (int k = 0; k < stops; ++k)
                if ((start + k) % 4 == target) return true;
            return false;
        }

        private static bool FireDrillPossible(RoomFrame previous, ShowdownFrame showdown)
        {
            if (showdown != null && showdown.BigEvent == BigEventKind.FireDrill)
                if (previous == null || showdown.EventUntil > previous.State.Tick) return true;
            if (previous != null && previous.Effects.Showdown != null &&
                previous.Effects.Showdown.BigEvent == BigEventKind.FireDrill &&
                previous.Effects.Showdown.EventUntil > previous.State.Tick) return true;
            return false;
        }

        internal static void WriteDirectory(BinaryWriter w, RoomFrame frame)
        {
            var tower = frame.Effects.Tower;
            w.Write((byte)tower.VisitedMask);
            for (int i = 0; i < 4; ++i) w.Write((byte)tower.Remaining(i));
            for (int i = 0; i < 4; ++i)
            {
                var map = tower.Map(i);
                if (map == null) continue;
                w.Write((byte)map.Number);
                w.Write((byte)map.Layout);
                w.Write((byte)map.Toys[0].Variant);
                w.Write((byte)map.Toys[1].Kind);
                w.Write((byte)map.Toys[1].Variant);
                w.Write(map.SideOpen);
            }
            w.Write((byte)frame.Cart.Floor);
            w.Write(frame.Cart.Riding);
            w.Write(frame.Cart.RuleSpeed);
            foreach (var p in frame.People)
            {
                w.Write((byte)p.Floor);
                w.Write((byte)p.RideTicks);
                w.Write((byte)Array.IndexOf(Notices, p.LiftReason));
            }
        }

        private static FloorMap ReadMap(BinaryReader r, FloorMap known)
        {
            int number = r.ReadByte();
            int layout = ViewWire.Byte(r, 1);
            int main = ViewWire.Byte(r, 1);
            var kind = (ToyKind)ViewWire.Byte(r, (int)ToyKind.Sofa);
            int second = ViewWire.Byte(r, 1);
            ViewWire.Require(TowerFloor.IsValidFloor(number) && TowerFloor.MainFor(number) != kind);
            bool open = ViewWire.Flag(r);
            if (known != null)
            {
                ViewWire.Require(known.Number == number && known.Layout == layout && known.Toys[0].Variant == main &&
                    known.Toys[1].Kind == kind && known.Toys[1].Variant == second && (!known.SideOpen || open));
                if (known.SideOpen == open) return known;
            }
            return DepartmentLayout.Build(new TowerFloor(number, layout, main, kind, second), open);
        }

        private int Floor(BinaryReader r)
        {
            int floor = ViewWire.Byte(r, 3);
            ViewWire.Require(maps[floor] != null);
            return floor;
        }

        internal TowerWire(BinaryReader r, RoomFrame previous, ref CartBody cart, PlayerBody[] people)
        {
            var known = previous == null ? null : previous.Effects.Tower;
            mask = ViewWire.Byte(r, 15);
            // The ring always opens at 0 and advances one stop at a time.
            ViewWire.Require((mask == 1 || mask == 3 || mask == 7 || mask == 15) &&
                (known == null || (mask & known.VisitedMask) == known.VisitedMask));
            for (int i = 0; i < 4; ++i) headCount[i] = ViewWire.Byte(r, 4);
            for (int i = 0; i < 4; ++i)
            {
                if ((mask & (1 << i)) == 0) continue;
                maps[i] = ReadMap(r, known == null ? null : known.Map(i));
                for (int j = 0; j < i; ++j) ViewWire.Require(maps[j].Number != maps[i].Number);
            }
            for (int i = 0; i < 4; ++i)
                ViewWire.Require(headCount[i] <= (HasChuteAbove(i) ? 4 : 2));
            cart.Floor = Floor(r);
            cart.Riding = ViewWire.Flag(r);
            cart.RuleSpeed = ViewWire.Number(r, 20);
            ViewWire.Require(maps[cart.Floor].CanStand(cart.Position, OfficeLayout.CartRadius) &&
                cart.Velocity.Length <= 20 && Math.Abs(cart.Yaw) <= Math.PI);
            for (int i = 0; i < people.Length; ++i)
            {
                var p = people[i];
                p.Floor = Floor(r);
                p.RideTicks = ViewWire.Byte(r, LiftRide.Duration - 1);
                p.LiftReason = Notices[ViewWire.Byte(r, Notices.Length - 1)];
                ViewWire.Require(maps[p.Floor].CanStand(p.Position, OfficeLayout.PlayerRadius) &&
                    p.Velocity.Length <= 20 && Math.Abs(p.Pitch) <= 1.22);
                if (p.RideTicks > 0) ViewWire.Require(p.RecoveryTicks == 0 && p.LiftReason == "" && p.Velocity.Length == 0);
                people[i] = p;
            }
        }

        internal static void WriteRider(BinaryWriter w, PassengerBody p)
        {
            w.Write((byte)p.Floor);
            w.Write((byte)p.Trait);
            w.Write((ushort)p.TraitAt);
            w.Write((ushort)p.RailAt);
            w.Write((byte)p.Detour);
            w.Write((ushort)p.DetourUntil);
            w.Write((ushort)p.SlideTick);
            if (p.OnChair)
            {
                w.Write((byte)p.SlideSlot);
                w.Write(p.SlideMetres);
                w.Write((byte)Math.Max(0, Math.Min(255, p.TossTicks)));
            }
        }

        internal void ReadRider(BinaryReader r, ref PassengerBody p, int index, int players, int tick, RoomFrame previous)
        {
            p.Floor = Floor(r);
            bool chutedFromPrimary = index < 4 && IsChuteFloor(index) && p.Floor == (index + 1) % 4;
            ViewWire.Require(index < 4 ? (p.Floor == index || chutedFromPrimary) && p.Id.Length == 1 : p.Id == "N" + (index - 3));
            if (previous != null && previous.Riders[index].Id != null)
            {
                int oldFloor = previous.Riders[index].Floor;
                bool chuted = IsChuteFloor(oldFloor) && p.Floor == (oldFloor + 1) % 4;
                ViewWire.Require(oldFloor == p.Floor || chuted);
            }
            ViewWire.Require(p.Velocity.Length <= 22 && Math.Abs(p.Yaw) <= Math.PI + .05);
            p.Trait = (Trait)ViewWire.Byte(r, (int)Trait.Clinger);
            p.TraitAt = r.ReadUInt16();
            p.RailAt = r.ReadUInt16();
            p.Detour = (Detour)ViewWire.Byte(r, (int)Detour.Meeting);
            p.DetourUntil = r.ReadUInt16();
            ViewWire.Require(p.Trait != Trait.None && p.TraitAt <= tick && p.RailAt <= tick &&
                p.DetourUntil <= tick + 172 && (p.Detour == Detour.None) == (p.DetourUntil == 0) &&
                (previous == null || previous.Riders[index].Id == null || previous.Riders[index].Trait == p.Trait));
            p.SlideTick = r.ReadUInt16();
            if (p.RailAt != 0) ViewWire.Require(p.OnChair && maps[p.Floor].SideOpen &&
                maps[p.Floor].Number == 23 && p.RailAt >= p.SlideTick);
            if (p.SlideTick == 0)
            {
                ViewWire.Require(maps[p.Floor].CanStand(p.Position, OfficeLayout.PassengerRadius));
                return;
            }
            ViewWire.Require(p.Active && p.SlideTick <= tick);
            p.SlideSlot = ViewWire.Byte(r, players - 1);
            p.SlideMetres = ViewWire.Number(r, .44 * (tick - p.SlideTick));
            p.TossTicks = ViewWire.Byte(r, ShowdownTuning.AirTossTicks + 4);
            ViewWire.Require(p.SlideMetres >= 0 && (p.TossTicks > 0
                ? maps[p.Floor].CanPassHigh(p.Position, p.Position, OfficeLayout.PassengerRadius, ShowdownTuning.AirTossClearance)
                : maps[p.Floor].CanStand(p.Position, OfficeLayout.PassengerRadius)));
        }

        private static void WriteFeedbackEntry(BinaryWriter w, int tick, ToyFeedback e)
        {
            w.Write((byte)((int)e.Kind << 4 | Array.IndexOf(Wire.Targets, e.Id)));
            w.Write((byte)Math.Max(0, Math.Min(byte.MaxValue, tick - e.Tick)));
            w.Write((byte)(e.Floor << 2 | (e.Pad + 1)));
            w.Write((byte)((e.Sender + 1) << 3 | (e.Catcher + 1)));
            w.Write((ushort)e.SlideTick);
        }

        // Two separate sets. A self-catch changes the pose, but deliberately
        // does not count as a team highlight. Keep the 40-step feedback tail
        // intact even when the renderer skips several messages in one pump.
        internal static void WriteActions(BinaryWriter w, OfficeEffects fx)
        {
            var chairs = fx.ChairActions;
            long spareChairs = Wire.MaxView + Wire.ExtendedHeaderBytes - w.BaseStream.Position - 2;
            int maxChairs = spareChairs <= 0 ? 0 : (int)Math.Min(4, spareChairs / ChairEntryBytes);
            int chairCount = Math.Min(chairs.Count, maxChairs);
            w.Write((byte)chairCount);
            for (int i = 0; i < chairCount; ++i)
            {
                var edge = chairs[i];
                ViewWire.Id(w, edge.Id);
                w.Write((byte)edge.Sender);
                w.Write((byte)(edge.Catcher + 1));
                w.Write((ushort)edge.SlideTick);
            }
            var feedback = fx.Tower.Feedback;
            long spareFeedback = Wire.MaxView + Wire.ExtendedHeaderBytes - w.BaseStream.Position - 1;
            int maxByBytes = spareFeedback <= 0 ? 0 : (int)Math.Min(MaxFeedback, spareFeedback / FeedbackEntryBytes);
            int limit = Math.Min(MaxFeedback, maxByBytes);
            if (feedback.Count <= limit)
            {
                w.Write((byte)feedback.Count);
                for (int i = 0; i < feedback.Count; ++i) WriteFeedbackEntry(w, fx.Tick, feedback[i]);
                return;
            }
            // Degrade gracefully instead of overflowing byte or MaxView: truncate
            // excess feedback while retaining current-tick chair action entries.
            var required = new List<ToyFeedback>(4);
            for (int i = 0; i < feedback.Count; ++i)
            {
                var e = feedback[i];
                if (e.Tick == fx.Tick && (e.Kind == ToyCue.Launch || e.Kind == ToyCue.Catch))
                    required.Add(e);
            }
            var kept = new List<ToyFeedback>(limit);
            int prefixLimit = Math.Max(0, limit - required.Count);
            for (int i = 0; i < feedback.Count && kept.Count < prefixLimit; ++i)
            {
                var e = feedback[i];
                if (e.Tick == fx.Tick && (e.Kind == ToyCue.Launch || e.Kind == ToyCue.Catch)) continue;
                kept.Add(e);
            }
            for (int i = 0; i < required.Count && kept.Count < limit; ++i)
                kept.Add(required[i]);
            w.Write((byte)kept.Count);
            for (int i = 0; i < kept.Count; ++i) WriteFeedbackEntry(w, fx.Tick, kept[i]);
        }

        private static bool TryFind(PassengerBody[] riders, string id, out PassengerBody found)
        {
            if (id != null)
            {
                for (int i = 0; i < riders.Length; ++i)
                    if (riders[i].Id == id) { found = riders[i]; return true; }
            }
            found = default(PassengerBody);
            return false;
        }

        private static PassengerBody Find(PassengerBody[] riders, string id)
        {
            PassengerBody found;
            if (TryFind(riders, id, out found)) return found;
            throw new InvalidDataException("Unknown passenger");
        }

        private static List<ChairAction> ReadActions(BinaryReader r, Snapshot state, PassengerBody[] riders,
            PlayerBody[] people)
        {
            int count = ViewWire.Byte(r, people.Length);
            var result = count == 0 ? null : new List<ChairAction>(count);
            int slots = 0;
            for (int i = 0; i < count; ++i)
            {
                var p = Find(riders, ViewWire.Id(r));
                int sender = ViewWire.Byte(r, people.Length - 1);
                int catcher = ViewWire.Byte(r, people.Length) - 1;
                int start = r.ReadUInt16();
                int slot = catcher < 0 ? sender : catcher;
                ViewWire.Require(p.Active && state.Connected.Contains(slot) && (slots & (1 << slot)) == 0 &&
                    people[slot].Floor == p.Floor && people[slot].RideTicks == 0);
                slots |= 1 << slot;
                if (catcher < 0)
                    ViewWire.Require(p.SlideTick == state.Tick && p.SlideTick > 0 && p.SlideSlot == sender &&
                        start == state.Tick);
                else
                {
                    ViewWire.Require(!p.OnChair && Reach.Owner(state, p.Id) == catcher && start > 0 && start < state.Tick);
                    p.SlideSlot = sender;
                    p.SlideTick = start;
                }
                result.Add(new ChairAction(state.Tick, p, catcher));
            }
            foreach (var p in riders)
                if (p.OnChair && p.SlideTick == state.Tick)
                    ViewWire.Require((slots & (1 << p.SlideSlot)) != 0);
            return result;
        }

        // Per step at most four launches/catches. A particular pad cools
        // down for 50 steps, longer than the history. Leave room for contacts,
        // relays and stamps as well. The packet budget includes the protocol 6 combat snapshot.
        private ReadOnlyCollection<ToyFeedback> ReadFeedback(BinaryReader r, Snapshot state,
            PassengerBody[] riders, int players, List<ChairAction> chairs, RoomFrame previous)
        {
            int count = ViewWire.Byte(r, MaxFeedback);
            var prior = previous == null ? TowerState.NoFeedback : previous.Effects.Tower.Feedback;
            int first = 0;
            while (first < prior.Count && state.Tick - prior[first].Tick >= OfficeEffects.KeepTicks) ++first;
            int kept = prior.Count - first;
            ViewWire.Require(count >= kept);
            if (count == 0)
            {
                ViewWire.Require(chairs == null || chairs.TrueForAll(c => c.Sender == c.Catcher));
                return TowerState.NoFeedback;
            }
            var result = new List<ToyFeedback>(count);
            int lastTick = 0;
            int actions = 0;
            for (int i = 0; i < count; ++i)
            {
                int code = r.ReadByte();
                var kind = (ToyCue)(code >> 4);
                int tag = code & 15;
                ViewWire.Require(kind <= ToyCue.BounceStamp && tag > 0 && tag < Wire.Targets.Length);
                string id = Wire.Targets[tag];
                int tick = state.Tick - ViewWire.Byte(r, OfficeEffects.KeepTicks - 1);
                int place = ViewWire.Byte(r, 15);
                int floor = place >> 2, pad = (place & 3) - 1;
                int slots = r.ReadByte();
                int sender = (slots >> 3) - 1, catcher = (slots & 7) - 1;
                int start = r.ReadUInt16();
                ViewWire.Require(tick > 0 && tick >= lastTick && maps[floor] != null && pad < 2 &&
                    sender < players && catcher < players && start <= tick && (sender < 0) == (start == 0));
                if (id == Reach.Handle) ViewWire.Require(start == 0);
                else
                {
                    PassengerBody rider;
                    if (TryFind(riders, id, out rider))
                        ViewWire.Require(rider.Floor == floor || (IsChuteFloor(floor) && rider.Floor == (floor + 1) % 4));
                    else
                        ViewWire.Require(CanHideViaChute(floor));
                }
                bool action = kind == ToyCue.Launch || kind == ToyCue.Catch;
                ViewWire.Require(action == (pad == -1) && (kind == ToyCue.Catch) == (catcher >= 0));
                if (action)
                {
                    ViewWire.Require(start > 0 && sender != catcher && (kind == ToyCue.Launch) == (start == tick));
                    if (tick == state.Tick)
                    {
                        ViewWire.Require(chairs != null && chairs.Exists(c => c.Id == id && c.Sender == sender &&
                            c.Catcher == catcher && c.SlideTick == start));
                        ++actions;
                    }
                }
                else
                {
                    var toy = maps[floor].Toys[pad];
                    if (kind >= ToyCue.Belt && kind <= ToyCue.Sofa)
                        ViewWire.Require((int)toy.Kind == (int)kind - (int)ToyCue.Belt && toy.Phase(tick) == ToyPhase.Active);
                    else
                    {
                        ViewWire.Require(start > 0 && start < tick);
                        if (kind != ToyCue.Relay)
                            ViewWire.Require(state.Delivered.Contains(id) &&
                                toy.Kind == (kind == ToyCue.WindStamp ? ToyKind.Fan : ToyKind.Sofa));
                    }
                }
                var item = new ToyFeedback(kind, tick, floor, id, pad, start, sender, catcher);
                if (i < kept) ViewWire.Require(item.Equals(prior[first + i]));
                else
                {
                    ViewWire.Require(previous == null || tick > previous.State.Tick);
                    for (int j = i - 1; j >= 0 && result[j].Tick == tick; --j)
                        ViewWire.Require(result[j].Id != id || result[j].Kind != kind);
                }
                result.Add(item);
                lastTick = tick;
            }
            if (chairs != null)
                foreach (var chair in chairs)
                    if (chair.Sender != chair.Catcher) --actions;
            ViewWire.Require(actions == 0);
            return first == 0 && kept == count ? prior : result.AsReadOnly();
        }

        private static void CheckIncident(Snapshot state)
        {
            var incident = state.Incident;
            bool phone = incident.Hazard == "M", train = incident.Hazard == "T";
            switch (incident.Phase)
            {
                case IncidentPhase.Idle:
                    ViewWire.Require(incident.Effect == Effect.None);
                    break;
                case IncidentPhase.Warning:
                    ViewWire.Require(!state.Finished && incident.Effect == Effect.None &&
                        incident.WarningRemaining > 0);
                    break;
                case IncidentPhase.Active:
                    ViewWire.Require(!state.Finished && !phone && incident.Elapsed >= Incident.WarningTicks &&
                        incident.Elapsed < Incident.WarningTicks + (train ? Incident.TrainTicks : Incident.WaxTicks) &&
                        incident.Effect == (train ? Effect.Train : Effect.Wax));
                    break;
                case IncidentPhase.Cancelled:
                    ViewWire.Require((phone || train) && (incident.Effect == Effect.Cancelled || incident.Effect == Effect.None));
                    break;
                case IncidentPhase.Returned:
                    ViewWire.Require(phone && incident.Elapsed >= Incident.WarningTicks &&
                        (incident.Effect == Effect.Return || incident.Effect == Effect.None));
                    break;
                case IncidentPhase.Done:
                    ViewWire.Require((state.Finished || !phone && incident.Elapsed >= Incident.WarningTicks +
                        (train ? Incident.TrainTicks : Incident.WaxTicks)) &&
                        (incident.Effect == Effect.None || incident.Effect == Effect.Done));
                    break;
            }
            ViewWire.Require(state.Returns.Count == 0 || !state.Finished && incident.Phase == IncidentPhase.Returned);
        }

        // Minimum elapsed steps from idle. A floor changes when the doors
        // start opening, but another trip must wait for the full countdown.
        // End of round or departure clears any unfinished countdown.
        // Stepping down the 28F chute advances one floor in a single step;
        // FireDrill shortens lift rides from 35 ticks to 18 ticks.
        private static int PriorHopCost(int floor, int stops, int chuteFloor, int dur)
        {
            if (stops == 0) return 0;
            return HopIncludes(floor, stops, chuteFloor) ? 1 + (stops - 1) * dur : stops * dur;
        }

        private static int FromIdle(int floor, PlayerBody now, bool interrupted, int chuteFloor, bool drill)
        {
            int dur = drill ? FireDrillLiftDuration : LiftRide.Duration;
            int stops = (now.Floor - floor + 4) % 4;
            if (now.RideTicks == 0)
            {
                if (stops == 0) return 0;
                if (HopIncludes(floor, stops, chuteFloor))
                {
                    int liftStops = stops - 1;
                    bool lastIsLift = liftStops > 0 && (floor + stops - 1) % 4 != chuteFloor;
                    return 1 + liftStops * dur - (interrupted && lastIsLift ? LiftRide.Opening : 0);
                }
                return stops * dur - (interrupted ? LiftRide.Opening : 0);
            }
            int currentElapsed = drill
                ? (now.RideTicks < FireDrillLiftDuration
                    ? Math.Max(1, (FireDrillLiftDuration - now.RideTicks + 1) / 2)
                    : Math.Max(1, (LiftRide.Duration - now.RideTicks + 1) / 2))
                : LiftRide.Duration - now.RideTicks;
            if (now.RideTicks <= LiftRide.Opening)
            {
                int shifted = (stops + 3) % 4;
                int shiftedCost = PriorHopCost(floor, shifted, chuteFloor, dur) + currentElapsed;
                if (!drill) return shiftedCost;
                int unshiftedCost = PriorHopCost(floor, stops, chuteFloor, dur) + currentElapsed;
                return Math.Min(shiftedCost, unshiftedCost);
            }
            return PriorHopCost(floor, stops, chuteFloor, dur) + currentElapsed;
        }

        private static bool PossibleRide(RoomFrame previous, int slot, PlayerBody now, int elapsed,
            bool departed, bool finished, int chuteFloor, bool drill)
        {
            bool interrupted = finished || departed;
            if (previous == null) return FromIdle(0, now, interrupted, chuteFloor, drill) <= elapsed;
            var old = previous.People[slot];
            if (!previous.State.Connected.Contains(slot)) return old.Floor == now.Floor;
            if (old.RideTicks == 0)
            {
                int minimum = FromIdle(old.Floor, now, interrupted, chuteFloor, drill);
                if (minimum == 0 || elapsed > minimum) return true;
                if (elapsed < minimum) return false;
                // Stepping into the 28F chute changes floors directly without being at the blue lift.
                if (old.Floor == chuteFloor && now.Floor != old.Floor) return true;
                // No spare step to walk to a gate or let go of a passenger.
                string held;
                previous.State.Holders.TryGetValue(slot, out held);
                return (held == null || held == Reach.Handle) && LiftRide.AtGate(old,
                    previous.Effects.Tower.Map(old.Floor), held == Reach.Handle, previous.Cart);
            }

            // A departure anywhere in the gap may precede the change of floor.
            if (departed && old.Floor == now.Floor) return true;
            int transfer = old.RideTicks - LiftRide.Opening;
            int destination = transfer > 0 ? (old.Floor + 1) % 4 : old.Floor;
            if (elapsed < old.RideTicks)
            {
                int floor = elapsed < transfer ? old.Floor : destination;
                if (floor == now.Floor && (interrupted || now.RideTicks == old.RideTicks - elapsed)) return true;
                if (drill)
                {
                    if (interrupted && (now.Floor == old.Floor || now.Floor == destination)) return true;
                    if (now.RideTicks > 0 && now.RideTicks < old.RideTicks &&
                        (now.Floor == old.Floor || now.Floor == destination)) return true;
                    int fastFinish = (old.RideTicks + 1) / 2;
                    if (elapsed >= fastFinish &&
                        FromIdle(destination, now, interrupted, chuteFloor, true) <= elapsed - fastFinish)
                        return true;
                }
            }
            else if (FromIdle(destination, now, interrupted, chuteFloor, drill) <= elapsed - old.RideTicks) return true;

            // A blocked berth ends a ride at its origin, exactly on the
            // transfer step. A later frame may already show a fresh attempt.
            int minTransfer = drill ? Math.Max(1, (transfer + 1) / 2) : transfer;
            if (transfer <= 0 || elapsed < minTransfer) return false;
            if (!drill && elapsed == transfer && now.LiftReason != LiftRide.Blocked) return false;
            if (!drill && !interrupted && now.RideTicks == 0 && elapsed - transfer < LiftRide.NoticeDuration &&
                string.IsNullOrEmpty(now.LiftReason)) return false;
            return FromIdle(old.Floor, now, interrupted, chuteFloor, drill) <= elapsed - minTransfer;
        }

        private void CheckTravel(Snapshot state, PlayerBody[] people, CartBody cart, int driver,
            RoomFrame previous, ShowdownFrame showdown)
        {
            int gap = state.Tick - (previous == null ? 0 : previous.State.Tick);
            int chuteFloor = ChuteFloor();
            bool drill = FireDrillPossible(previous, showdown);
            int present = 0;
            for (int i = 0; i < people.Length; ++i)
            {
                var p = people[i];
                present |= 1 << p.Floor;
                bool departed = !state.Connected.Contains(i);
                if (p.RideTicks > 0)
                    ViewWire.Require(!state.Finished && !departed && (driver == i || !state.Holders.ContainsKey(i)));
                // Disconnection and host exit happen before motion. Other
                // endings happen after the final movement has been resolved.
                int steps = gap - (departed || state.Reason == RoundEnd.HostLeft ? 1 : 0);
                ViewWire.Require(PossibleRide(previous, i, p, steps, departed, state.Finished, chuteFloor, drill));
            }
            if (previous == null) return;
            // In one ride's worth of steps a visitor cannot already have
            // continued to the next stop. Departed slots keep their floor.
            int oneRide = drill ? FireDrillMinTransfer
                : chuteFloor >= 0 ? LiftRide.Duration - LiftRide.Opening
                : LiftRide.Duration;
            if (gap <= oneRide)
                ViewWire.Require((mask & ~(previous.Effects.Tower.VisitedMask | present)) == 0);
            int oldDriver = Reach.Owner(previous.State, Reach.Handle);
            int minStartedAgo = (drill ? FireDrillLiftDuration : LiftRide.Duration) - (driver >= 0 ? people[driver].RideTicks : 0);
            if (cart.Riding && minStartedAgo >= 0 && gap <= minStartedAgo)
                ViewWire.Require(oldDriver == driver);
            if (cart.Floor == previous.Cart.Floor) return;

            // A cart crosses with a driver. The driver may release it on a
            // later step, even while the doors are opening. Another player
            // can then drive it, so do not insist on a single driver in a gap.
            int stops = (cart.Floor - previous.Cart.Floor + 4) % 4;
            if (drill)
            {
                ViewWire.Require(gap >= 1 && (previous.Cart.Riding ||
                    gap >= (stops - 1) * FireDrillLiftDuration + FireDrillMinTransfer));
                return;
            }
            int first = LiftRide.Duration - LiftRide.Opening;
            if (previous.Cart.Riding && previous.People[oldDriver].RideTicks > LiftRide.Opening)
                first = previous.People[oldDriver].RideTicks - LiftRide.Opening;
            ViewWire.Require(gap >= first + (stops - 1) * (LiftRide.Duration - LiftRide.Opening));
            if (gap <= LiftRide.Duration - LiftRide.Opening)
                ViewWire.Require(oldDriver >= 0 && people[oldDriver].Floor == cart.Floor);
            if (gap == first && !state.Finished) ViewWire.Require(driver == oldDriver && cart.Riding);
        }

        internal TowerState Finish(BinaryReader r, Snapshot state, PlayerBody[] people, PassengerBody[] riders,
            CartBody cart, RoomFrame previous, out List<ChairAction> chairs, out ShowdownFrame showdown)
        {
            showdown = ShowdownWire.Read(r, maps, people.Length, state.Tick, previous, state.Reason == RoundEnd.HostLeft);
            CheckIncident(state);
            var slip = state.Slip;
            if (slip.DroppedId != null)
                ViewWire.Require(slip.Warn && slip.SavedId == null && !state.Seats.Contains(slip.DroppedId) &&
                    Find(riders, slip.DroppedId).Floor == cart.Floor);
            if (slip.SavedId != null)
                ViewWire.Require(slip.Warn && state.Seats.Contains(slip.SavedId) &&
                    slip.SavedId != "E" && state.Seats.Contains("E"));
            if (slip.Warn) ViewWire.Require(slip.DroppedId != null ||
                state.Seats[0] != null || state.Seats[1] != null);
            ViewWire.Require(state.Tick > 0 || mask == 1 && state.Holders.Count == 0 && state.Delivered.Count == 0 &&
                state.Seats[0] == null && state.Seats[1] == null);
            ViewWire.Require(state.Finished ? state.HoldTicks == 0 && state.CooldownRemaining == 0 &&
                state.VoteRemaining == 0 && !state.MustRelease : state.Remaining > 0);
            ViewWire.Require(state.Passed || state.Reason != RoundEnd.ClockOut &&
                state.VoteRemaining == 0 && state.CooldownRemaining == 0 && state.HoldTicks == 0);
            int bonus = state.Points - state.Delivered.Count * 100 - (state.Reason == RoundEnd.AllHome ? 100 : 0);
            ViewWire.Require(bonus >= 0 && bonus % 30 == 0 && bonus / 30 <= state.Delivered.Count / 2);
            int driver = Reach.Owner(state, Reach.Handle);
            ViewWire.Require(cart.Riding == (driver >= 0 && people[driver].RideTicks > 0));
            if (driver >= 0) ViewWire.Require(people[driver].Floor == cart.Floor);
            if (cart.Riding) ViewWire.Require(state.Seats[0] == null && state.Seats[1] == null &&
                cart.Speed == 0 && cart.Velocity.Length == 0 && cart.Position.DistanceTo(
                    people[driver].Position + PlanPoint.Forward(cart.Yaw) * CartBody.TrailOffset) <= .011);
            CheckTravel(state, people, cart, driver, previous, showdown);
            int[] visible = new int[4], active = new int[4];
            for (int i = 0; i < riders.Length; ++i)
            {
                var p = riders[i];
                if (i < 4) ViewWire.Require(maps[i] == null ? p.Id == null : p.Id != null || CanHideViaChute(i));
                if (p.Id == null) continue;
                ++visible[p.Floor];
                if (p.Active) ++active[p.Floor];
                int owner = Reach.Owner(state, p.Id);
                bool seated = state.Seats.Contains(p.Id);
                bool returning = state.Returns.ContainsKey(p.Id);
                if (owner >= 0) ViewWire.Require(people[owner].Floor == p.Floor);
                if (seated) ViewWire.Require(cart.Floor == p.Floor);
                if (returning) ViewWire.Require(owner < 0 && !seated && p.Active);
                if (p.OnChair) ViewWire.Require(owner < 0 && !seated && !returning);
            }
            int chuteFloor = ChuteFloor();
            int chuteDest = chuteFloor >= 0 ? (chuteFloor + 1) % 4 : -1;
            bool drill = FireDrillPossible(previous, showdown);
            int chutedCount = 0;
            if (previous != null && chuteFloor >= 0)
            {
                for (int k = 0; k < riders.Length; ++k)
                {
                    var prevR = previous.Riders[k];
                    if (prevR.Id == null || prevR.Floor != chuteFloor) continue;
                    if (riders[k].Id == null ? maps[chuteDest] == null : riders[k].Floor == chuteDest)
                        ++chutedCount;
                }
            }
            int total = state.Delivered.Count;
            for (int i = 0; i < 4; ++i)
            {
                total += headCount[i];
                int maxRiders = HasChuteAbove(i) ? 4 : 2;
                int liftsNeeded = i - (chuteFloor >= 0 && chuteFloor < i ? 1 : 0);
                int minVisitTick = i == 0 ? 0
                    : liftsNeeded <= 0 ? 1
                    : drill ? (liftsNeeded - 1) * FireDrillLiftDuration + FireDrillMinTransfer
                    : liftsNeeded * LiftRide.Duration - LiftRide.Opening;
                if (maps[i] == null) ViewWire.Require(headCount[i] > 0);
                else ViewWire.Require(active[i] == headCount[i] && visible[i] <= maxRiders &&
                    state.Tick >= minVisitTick);
                if (previous != null)
                {
                    int before = previous.Effects.Tower.Remaining(i);
                    foreach (var id in state.Stamped) if (Find(riders, id).Floor == i) --before;
                    if (i == chuteFloor) before -= chutedCount;
                    if (i == chuteDest) before += chutedCount;
                    ViewWire.Require(headCount[i] == before);
                }
            }
            ViewWire.Require(total == riders.Length);
            for (int i = 0; i < people.Length; ++i)
            {
                int rail = showdown.Kit(i).RailAt;
                if (rail == 0) continue;
                var map = maps[people[i].Floor];
                ViewWire.Require(map.SideOpen && map.Number == 23 && people[i].RideTicks == 0 &&
                    rail >= showdown.Floor(people[i].Floor).SignedAt);
            }
            chairs = ReadActions(r, state, riders, people);
            var history = ReadFeedback(r, state, riders, people.Length, chairs, previous);
            return new TowerState(maps, mask, headCount, riders, state.Incident.Target, history);
        }
    }
}
