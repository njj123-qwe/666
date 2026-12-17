using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public enum Gesture { None, Phone, Wave, Catch }

    // One confirmed action on this step. Catcher is -1 at launch.
    public struct ChairAction
    {
        public readonly int Tick, Floor, Sender, Catcher, SlideTick;
        public readonly string Id;

        internal ChairAction(int tick, PassengerBody rider, int catcher)
        {
            Tick = tick;
            Floor = rider.Floor;
            Sender = rider.SlideSlot;
            Catcher = catcher;
            SlideTick = rider.SlideTick;
            Id = rider.Id;
        }
    }

    public struct ChairPose
    {
        public readonly PlanPoint Position;
        public readonly bool Visible, Moving;

        internal ChairPose(PlanPoint position, bool moving)
        {
            Position = position;
            Visible = true;
            Moving = moving;
        }
    }

    public sealed class OfficeEffects
    {
        private static readonly ReadOnlyCollection<CuePulse> Empty = Array.AsReadOnly(new CuePulse[0]);
        private static readonly ReadOnlyCollection<ChairAction> NoChairs = Array.AsReadOnly(new ChairAction[0]);
        internal const int KeepTicks = Round.TicksPerSecond * 4 / 5;
        private readonly CartBody cart;
        private readonly ReadOnlyCollection<string> seats, delivered;
        public readonly bool Finished;
        public readonly long RoundId;
        public readonly int Tick;
        public readonly IncidentState Incident;
        public readonly int RemainingTicks, DurationTicks, Leader, SlipSide;
        public readonly int TrainTick;
        public readonly string Gear, Message;
        public readonly PlanPoint FocusPoint;
        public readonly ReadOnlyCollection<CuePulse> Recent;
        public readonly ReadOnlyCollection<ChairAction> ChairActions;
        public readonly CuePulse Pulse;
        public readonly TowerState Tower;
        public readonly ShowdownFrame Showdown;
        public int IncidentFloor { get { return Tower == null ? 0 : Tower.IncidentFloor; } }

        internal OfficeEffects(Snapshot state, string gear, CartBody cart, PassengerBody[] riders,
            OfficeEffects previous, TowerState tower = null, List<ChairAction> chairs = null, ShowdownFrame showdown = null)
        {
            ChairActions = chairs == null ? NoChairs : chairs.AsReadOnly();
            Tower = tower;
            Showdown = showdown;
            RoundId = state.RoundId;
            Tick = state.Tick;
            Incident = state.Incident;
            Gear = gear;
            this.cart = cart;
            seats = state.Seats;
            delivered = state.Delivered;
            Finished = state.Finished;
            SlipSide = state.Slip.Warn && !state.Finished ? (cart.YawRate > 0 ? -1 : 1) : 0;
            Pulse = new CuePulse(state, Edges(state, previous), tower, cart.Floor);
            Recent = History(previous == null || state.Reason == RoundEnd.HostLeft ? Empty : previous.Recent);
            Message = "";
            TrainTick = TrainCourse.Clock(Incident, 0);
            Leader = TrainCourse.Leader(TrainTick);
            bool warning = Incident.Phase == IncidentPhase.Warning;
            if (state.Finished || (!warning && Incident.Phase != IncidentPhase.Active)) return;
            if (warning)
            {
                RemainingTicks = Incident.WarningRemaining;
                DurationTicks = OffDuty.Rules.Incident.WarningTicks;
            }
            else
            {
                DurationTicks = Incident.Hazard == "T" ? OffDuty.Rules.Incident.TrainTicks : OffDuty.Rules.Incident.WaxTicks;
                RemainingTicks = DurationTicks - (Incident.Elapsed - OffDuty.Rules.Incident.WarningTicks);
            }
            switch (Incident.Hazard)
            {
                case "M":
                    foreach (var actor in riders)
                        if (actor.Id == Incident.Target) { FocusPoint = actor.Position; break; }
                    Message = "在吗？靠近红手机按 E 静音";
                    break;
                case "W":
                    FocusPoint = WaxLane.Center;
                    Message = warning ? "右横道要打蜡 · 可绕南侧" : "右横道打滑 · 提前刹车或绕南侧";
                    break;
                case "T":
                    FocusPoint = Chair(Math.Max(0, Leader), IncidentFloor).Position;
                    Message = warning ? "椅子要出发了 · 留意虚线" : "椅子下班 · 靠近头椅按 E 暂停";
                    break;
            }
        }

        private Cue Edges(Snapshot state, OfficeEffects previous)
        {
            if (previous == null) return Cue.OffDuty;
            if (state.Reason == RoundEnd.HostLeft) return Cue.None;
            Cue flags = state.Stamped.Count == 0 ? Cue.None : Cue.Delivered;
            if (state.Slip.SavedId != null) flags |= Cue.Rescue;
            if (state.Slip.DroppedId != null) flags |= Cue.Drop;
            if (SlipSide != 0 && previous.SlipSide == 0) flags |= Cue.Skid;
            if (cart.Nudge != 0) flags |= Cue.Nudge;
            bool boarded = (seats[0] != null && previous.seats[0] != seats[0]) ||
                (seats[1] != null && previous.seats[1] != seats[1]);
            if (boarded)
            {
                // Both seats share one physical sound source on this cart.
                var last = previous.Latest(Cue.Load, cart.Floor);
                if (last.Flags == Cue.None || Tick - last.Tick >= Round.TicksPerSecond / 5) flags |= Cue.Load;
            }
            if (Incident.Phase == IncidentPhase.Warning && Incident.StartTick == Tick)
            {
                if (Incident.Hazard == "M") flags |= Cue.Recall;
                if (Incident.Hazard == "W") flags |= Cue.Wax;
                if (Incident.Hazard == "T") flags |= Cue.Train;
            }
            if (Incident.Effect == Effect.Return) flags |= Cue.Return;
            if (Incident.Effect == Effect.Cancelled)
            {
                if (Incident.Hazard == "T") flags |= Cue.Stopped;
                if (Incident.Hazard == "M" && !state.Stamped.Contains(Incident.Target)) flags |= Cue.Muted;
            }
            return flags;
        }

        // Hold the most recent 0.8 seconds for captions, animation, and clients
        // rendering fewer than 50 frames/s. Unchanged collections are shared.
        private ReadOnlyCollection<CuePulse> History(ReadOnlyCollection<CuePulse> source)
        {
            int first = 0;
            while (first < source.Count && Tick - source[first].Tick >= KeepTicks) ++first;
            if (Pulse.Flags == Cue.None)
            {
                if (first == 0) return source;
                if (first == source.Count) return Empty;
            }
            var recent = new List<CuePulse>(source.Count - first + 1);
            for (int i = first; i < source.Count; ++i) recent.Add(source[i]);
            if (Pulse.Flags != Cue.None) recent.Add(Pulse);
            return recent.AsReadOnly();
        }

        public CuePulse Latest(Cue mask, int floor = -1)
        {
            for (int i = Recent.Count - 1; i >= 0; --i)
            {
                var pulse = Tower == null || floor < 0 ? Recent[i] : Recent[i].ForFloor(floor);
                if ((pulse.Flags & mask) != 0) return pulse;
            }
            return default(CuePulse);
        }

        public double Progress { get { return DurationTicks == 0 ? 0 : 1 - (double)RemainingTicks / DurationTicks; } }

        public double DirectionFrom(PlayerBody viewer)
        {
            if (viewer.Floor != IncidentFloor || viewer.RideTicks > 0) return 0;
            var d = FocusPoint - viewer.Position;
            return RemainingTicks == 0 || d.Length < 1e-8 ? 0 :
                GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - viewer.Yaw);
        }

        public string GearHint(PlayerBody viewer)
        {
            if (viewer.Floor != cart.Floor || viewer.RideTicks > 0 || cart.Riding) return "";
            var map = Tower == null ? OfficeLayout.Classic : Tower.Map(viewer.Floor);
            if (map == null || !Reach.Near(viewer.Position, cart.Handle, map) &&
                !Reach.Near(viewer.Position, cart.Position, map))
                return "";
            return Gear == "K" ? "蓝色脚刹 · 刹车距离缩短四分之一" : "橙色防滑垫 · 转弯时多撑 0.2 秒";
        }
        public bool Waxed(PlanPoint board, int floor = 0)
        {
            return WaxLane.Affects(Incident, board, floor, IncidentFloor);
        }

        public string MessageFor(PlayerBody viewer)
        {
            if (viewer.RideTicks > 0 || Message.Length == 0) return "";
            if (Tower == null || viewer.Floor == IncidentFloor) return Message;
            string shortText = Incident.Hazard == "T" ? "椅子列队" :
                Incident.Hazard == "W" ? "地板打蜡" : "同事接到电话";
            return Tower.Number(IncidentFloor).ToString("00") + "F · " + shortText;
        }

        internal string CaptionFor(CuePulse pulse, PlayerBody viewer)
        {
            if (viewer.RideTicks > 0) return "";
            if (Tower != null)
            {
                pulse = pulse.ForFloor(viewer.Floor);
                for (int i = Tower.Feedback.Count - 1; i >= 0; --i)
                {
                    var item = Tower.Feedback[i];
                    if (item.Tick < pulse.Tick) break;
                    if (item.Floor == viewer.Floor && item.Caption.Length > 0) return item.Caption;
                }
            }
            return pulse.Flags == Cue.OffDuty || (pulse.Flags & Cue.Delivered) != 0 ? "" : pulse.Caption;
        }

        public Gesture GestureFor(string id)
        {
            if (Finished || string.IsNullOrEmpty(id) || delivered.Contains(id)) return Gesture.None;
            if (id == "E" && seats.Contains(id))
            {
                var saved = Latest(Cue.Rescue).SavedId;
                if (saved != null && seats.Contains(saved)) return Gesture.Catch;
            }
            if (Incident.Phase != IncidentPhase.Warning ||
                Tower != null && Tower.FloorOf(id) != IncidentFloor) return Gesture.None;
            if (Incident.Hazard == "M" && Incident.Target == id) return Gesture.Phone;
            if (Incident.Hazard == "T" && id == "B") return Gesture.Wave;
            return Gesture.None;
        }

        public ChairPose Chair(int index, int floor = 0)
        {
            if (floor != IncidentFloor) return default(ChairPose);
            return TrainCourse.Pose(TrainTick, index, Incident.Hazard == "T" && Incident.Phase == IncidentPhase.Warning);
        }
    }
}
