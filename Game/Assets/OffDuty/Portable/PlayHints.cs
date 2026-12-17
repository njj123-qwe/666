using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One instance per viewer. Present the authoritative focus, never do
    // another raycast or infer whether a moving seat is available.
    public sealed class PlayHints
    {
        private readonly bool teach;
        private bool touched;
        private int approachUntil, slideHelpUntil;
        public string Prompt { get; private set; }
        public bool SlideHelp { get; private set; }
        public string HighlightTarget { get; private set; }
        public string Gear { get; private set; }
        public string Caption { get; private set; }
        public string Warning { get; private set; }
        public string StampName { get; private set; }
        public int StampTicks { get; private set; }
        public int StampedCount { get; private set; }

        public PlayHints(bool tutorial = true)
        {
            teach = tutorial;
            Clear();
        }

        public void Clear()
        {
            Prompt = Gear = Caption = Warning = StampName = "";
            HighlightTarget = null;
            StampTicks = StampedCount = approachUntil = slideHelpUntil = 0;
            touched = SlideHelp = false;
        }

        public static string NameOf(string id)
        {
            switch (id)
            {
                case "A": return "小方";
                case "B": return "阿蓝";
                case "C": return "袁叔";
                case "D": return "林姐";
                case "E": return "小叶";
                case "N1": return "同事 1 号";
                case "N2": return "同事 2 号";
                case "N3": return "同事 3 号";
                case Reach.Handle: return "车把";
                default: return "";
            }
        }

        public static double Direction(PlayerBody viewer, PlanPoint point)
        {
            var delta = point - viewer.Position;
            return delta.Length < .001 ? 0 :
                GroundMotion.Wrap(Math.Atan2(delta.X, -delta.Y) - viewer.Yaw);
        }

        public void Present(Snapshot state, PlayerBody viewer, CartBody cart, OfficeEffects fx,
            PlaySettings settings, int slot = 0, bool grabPressed = false)
        {
            Present(state, viewer, cart, fx, settings, slot, grabPressed, false);
        }

        internal void Present(Snapshot state, PlayerBody viewer, CartBody cart, OfficeEffects fx,
            PlaySettings settings, int slot, bool grabPressed, bool emptySlide, bool launched = false)
        {
            if (state == null || state.Finished || fx == null || fx.RoundId != state.RoundId || fx.Tick != state.Tick)
            {
                Clear();
                return;
            }
            var focus = viewer.Focus;
            touched |= state.Holders.ContainsKey(slot);
            if (viewer.RideTicks > 0) approachUntil = slideHelpUntil = 0;
            else if (grabPressed && focus.Target == null && !state.Holders.ContainsKey(slot))
                approachUntil = state.Tick + Round.TicksPerSecond;
            if (fx.Tower != null && viewer.RideTicks == 0)
            {
                if (launched || state.Holders.ContainsKey(slot) && state.Holders[slot] != Reach.Handle) slideHelpUntil = 0;
                else if (emptySlide) slideHelpUntil = state.Tick + Round.TicksPerSecond;
            }
            HighlightTarget = focus.Hand == HandAction.Grab || focus.Hand == HandAction.Take ? focus.Target : null;
            SlideHelp = state.Tick < slideHelpUntil;
            Warning = fx.MessageFor(viewer);
            bool localCart = cart.Floor == viewer.Floor && !cart.Riding;
            Prompt = ActionText(state, viewer, fx, settings.TapMode, slot, localCart);
            bool nearRail = localCart && (focus.Target == Reach.Handle || Math.Abs(Direction(viewer, cart.Handle)) < .42);
            Gear = nearRail && Warning.Length == 0 && fx.SlipSide == 0 ? fx.GearHint(viewer) : "";

            StampTicks = 0;
            StampName = "";
            foreach (var progress in state.Progress)
            {
                if (fx.Tower != null && fx.Tower.FloorOf(progress.Key) != viewer.Floor) continue;
                if (progress.Value <= StampTicks || progress.Value >= Round.DeliveryTicks) continue;
                StampTicks = progress.Value;
                StampName = NameOf(progress.Key);
            }
            StampedCount = fx.Latest(Cue.Delivered, viewer.Floor).DeliveredCount;
            Caption = "";
            if (!settings.Subtitles) return;
            var last = fx.Latest(~Cue.None, viewer.Floor);
            Caption = fx.CaptionFor(last, viewer);
        }

        private string ActionText(Snapshot state, PlayerBody viewer, OfficeEffects fx, bool tap, int slot, bool localCart)
        {
            var f = viewer.Focus;
            bool tower = fx.Tower != null;
            if (viewer.RideTicks > 0) return viewer.RideTicks > LiftRide.Opening ? "电梯运行中" : "到站开门";
            string name = NameOf(f.Target);
            string press = tap ? "点左键" : "按住左键";
            if (f.UseTarget != null) return f.UseTarget == RoundInput.Train ? "E 停下椅子" :
                "E 静音 · " + NameOf(f.UseTarget);
            if (localCart && fx.SlipSide != 0) return "转弯太急 · 空格刹车";
            if (tower && f.Stamping) return "绿区停稳 1 秒，自动送达";
            if (!string.IsNullOrEmpty(viewer.LiftReason)) return viewer.LiftReason;
            if (viewer.RecoveryTicks > 0) return "长按 R 扶正中";
            if (state.Passed && f.AtPanel && slot == 0)
                return state.MustRelease ? "先松开 E，再长按收工" : "长按 E 收工 · 也可以再跑一趟";
            if (f.AtLift)
            {
                if (state.Holders.ContainsKey(slot) && f.Target != Reach.Handle) return "先松手或送达同事，再按 F";
                if (f.Target == Reach.Handle && f.Hand == HandAction.Release &&
                    (state.Seats[0] != null || state.Seats[1] != null)) return "车上有人 · 先送达或松开车把";
                return "按 F 去下一层";
            }
            if (SlideHelp)
                return state.Holders.ContainsKey(slot) ? "先松开车把，左键抓人后才能滑送" :
                    fx.Showdown != null ? "右键攻击 · 想滑送，先用左键抓人" : "先用左键抓人，再点右键滑送";
            if (f.Hand == HandAction.Grab) return press + (f.Target == Reach.Handle ? "推车" : "拖 " + name);
            if (f.Hand == HandAction.Take) return press + "接下 " + name;
            if (f.Hand == HandAction.Seat) return (tap ? "再点左键" : "松手") + "装车 · " + (tower ? "右键滑送" : name);
            if (f.Hand == HandAction.Release && f.Target != Reach.Handle)
            {
                if (tower)
                {
                    if (localCart && state.Seats[0] != null && state.Seats[1] != null)
                        return "车已满 · 拖去绿梯或点右键滑送";
                    return "拖进绿梯停稳 1 秒 · 右键滑送";
                }
                if (localCart && state.Seats[0] != null && state.Seats[1] != null) return "车已满 · 可直接送往电梯";
                return name + (tap ? " · 再点左键放下" : " · 松手放下") + "，在绿区停稳";
            }
            if (!string.IsNullOrEmpty(f.Prompt))
                return name.Length == 0 ? f.Prompt : name + " · " + f.Prompt;
            if (state.Tick < approachUntil) return "靠近同事后" + press;
            if (teach && tower && fx.Tower.Remaining(viewer.Floor) == 0 && !state.Passed)
                return "本层送完了 · 去蓝梯按 F 换楼";
            if (teach && !touched && state.Tick < 8 * Round.TicksPerSecond && state.Delivered.Count == 0)
            {
                if (tower) return "靠近同事 · 瞄准后" + press + "拖走";
                return tap ? "点左键拖人，再点装车" : "按住左键拖人，松手装车";
            }
            return "";
        }
    }
}
