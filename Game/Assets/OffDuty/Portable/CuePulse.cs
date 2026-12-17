using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    [Flags]
    public enum Cue
    {
        None = 0, OffDuty = 1, Load = 2, Skid = 4, Recall = 8, Delivered = 16, Wax = 32, Train = 64,
        Rescue = 128, Drop = 256, Return = 512, Muted = 1024, Stopped = 2048, Nudge = 4096
    }

    public struct CuePulse
    {
        private const Cue CartCues = Cue.Skid | Cue.Load | Cue.Rescue | Cue.Drop | Cue.Nudge;
        private const Cue IncidentCues = Cue.Train | Cue.Wax | Cue.Recall | Cue.Muted | Cue.Return | Cue.Stopped;
        public readonly int Tick, DeliveredCount;
        public readonly Cue Flags;
        public readonly string Actor, DroppedId, SavedId;
        // The cart can have moved floors by the time a slow viewer reads this
        // pulse. Keep the sources at emission. Each floor has at most two stamps.
        public readonly int CartFloor, IncidentFloor;
        private readonly int stampsByFloor;

        internal CuePulse(Snapshot state, Cue flags, TowerState tower = null, int cartFloor = 0)
        {
            Tick = state.Tick;
            Flags = flags;
            // M retains its target for the entire round. Only name it on the
            // phone edges or the exact stamp that cancelled that live call.
            var incident = state.Incident;
            bool stampedCaller = incident.Hazard == "M" && incident.Effect == Effect.Cancelled &&
                state.Stamped.Contains(incident.Target);
            Actor = stampedCaller || (flags & (Cue.Recall | Cue.Muted | Cue.Return)) != 0
                ? incident.Target : null;
            DeliveredCount = state.Stamped.Count;
            DroppedId = state.Slip.DroppedId;
            SavedId = state.Slip.SavedId;
            CartFloor = cartFloor;
            IncidentFloor = tower == null ? 0 : tower.IncidentFloor;
            stampsByFloor = 0;
            if (tower == null) stampsByFloor = DeliveredCount;
            else foreach (string id in state.Stamped) stampsByFloor += 1 << (tower.FloorOf(id) * 3);
        }

        private CuePulse(CuePulse source, int floor)
        {
            Tick = source.Tick;
            CartFloor = source.CartFloor;
            IncidentFloor = source.IncidentFloor;
            DeliveredCount = (source.stampsByFloor >> (floor * 3)) & 7;
            stampsByFloor = DeliveredCount << (floor * 3);
            Flags = source.Flags;
            if (floor != CartFloor) Flags &= ~CartCues;
            if (floor != IncidentFloor) Flags &= ~IncidentCues;
            if (DeliveredCount == 0) Flags &= ~Cue.Delivered;
            Actor = floor == IncidentFloor ? source.Actor : null;
            DroppedId = floor == CartFloor ? source.DroppedId : null;
            SavedId = floor == CartFloor ? source.SavedId : null;
        }

        public CuePulse ForFloor(int floor)
        {
            return floor >= 0 && floor < 4 ? new CuePulse(this, floor) : default(CuePulse);
        }

        // A slow frame can contain an old warning and a new stamp together.
        // Only the earned chord belongs on the result screen.
        internal CuePulse(CuePulse delivery) : this()
        {
            Tick = delivery.Tick;
            Flags = Cue.Delivered;
            DeliveredCount = delivery.DeliveredCount;
            stampsByFloor = delivery.stampsByFloor;
        }

        public string Caption
        {
            get
            {
                if ((Flags & Cue.Recall) != 0) return "在吗？开个短会";
                if ((Flags & Cue.Return) != 0) return "收到！跑回工位了";
                if ((Flags & Cue.Rescue) != 0) return "小叶扶住啦！";
                if ((Flags & Cue.Drop) != 0) return "滑下车了 · 可以再接";
                if ((Flags & Cue.Muted) != 0) return "手机已静音";
                if ((Flags & Cue.Stopped) != 0) return "椅子让路了";
                if ((Flags & Cue.Delivered) != 0) return DeliveredCount > 1 ? "一起盖章！" : "盖章！";
                if ((Flags & Cue.Train) != 0) return "椅轮声 · 椅子下班了";
                if ((Flags & Cue.Wax) != 0) return "刷地声 · 今晚打蜡";
                if ((Flags & Cue.Nudge) != 0) return "椅子轻轻顶了车头";
                if ((Flags & Cue.Skid) != 0) return "打滑了 · 空格刹车";
                if ((Flags & Cue.Load) != 0) return "咔哒 · 坐稳了";
                if ((Flags & Cue.OffDuty) != 0) return "叮！下班了";
                return "";
            }
        }
    }

    public sealed class CueReader
    {
        private readonly long round;
        private int through = -1;

        public CueReader(long roundId) { round = roundId; }

        // Use a fresh reader for a new round. A late packet cannot move the
        // receiver backwards. Even a silent viewer consumes these edges.
        public void Read(OfficeEffects frame, Action<CuePulse> onPulse, Action stopAlert = null, int floor = -1)
        {
            if (frame == null || frame.RoundId != round || frame.Tick <= through) return;
            if (frame.Finished && stopAlert != null) stopAlert();
            foreach (var pulse in frame.Recent)
            {
                if (pulse.Tick <= through) continue;
                through = pulse.Tick;
                if (onPulse == null) continue;
                var local = floor < 0 || frame.Tower == null ? pulse : pulse.ForFloor(floor);
                if (local.Flags == Cue.None) continue;
                if (!frame.Finished) onPulse(local);
                else if ((local.Flags & Cue.Delivered) != 0) onPulse(new CuePulse(local));
            }
            through = frame.Tick;
        }
    }
}
