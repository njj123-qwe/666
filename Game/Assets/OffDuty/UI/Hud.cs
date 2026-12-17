using System;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    public sealed class Hud
    {
        private readonly OfficeUi ui;
        private readonly Floor16 floor;
        private readonly PlaySettings settings;
        private PlayHints hints = new PlayHints();
        private OfficeView match;
        private bool practice, cartUsed;
        public string Prompt => hints.Prompt;
        public string Caption => hints.Caption;
        public string Gear => hints.Gear;
        public string Warning => hints.Warning;
        public string DepartureNotice => match?.Room?.DepartureNotice ?? "";

        internal Hud(OfficeUi ui, Floor16 floor, PlaySettings settings)
        {
            this.ui = ui;
            this.floor = floor;
            this.settings = settings;
        }

        internal void Bind(OfficeView sim, bool teach, bool isPractice)
        {
            match = sim;
            hints = new PlayHints(teach);
            practice = isPractice;
            cartUsed = false;
        }

        internal void Clear()
        {
            match = null;
            hints.Clear();
            practice = cartUsed = false;
        }

        public void Present(Snapshot state) => Present(state, false);

        internal void Present(Snapshot state, bool grabPressed)
        {
            if (match == null || state != match.Current) return;
            if (state.Finished) { Clear(); return; }
            if (state.Holders.TryGetValue(match.Slot, out string held) && held == Reach.Handle) cartUsed = true;
            hints.Present(state, match.Player(match.Slot), match.Cart, match.Effects, settings, match.Slot, grabPressed);
        }

        internal void Draw()
        {
            if (match == null) return;
            var state = match.Current;
            var viewer = match.Player(match.Slot);
            var fx = match.Effects;
            float left = .055f * ui.Width, top = .055f * ui.Height;
            var count = new Rect(left, top, 258, 58);
            var time = new Rect(ui.Width - left - 159, top, 159, 58);
            Fill(count, Glass);
            Fill(time, Glass);
            string quota = state.Passed ? "可以收工，还剩 " + (state.Total - state.Delivered.Count) + " 人" :
                "任意送达    " + state.Delivered.Count + " / " + state.Need;
            ui.Text(count, quota, 23, state.Passed ? Mint : Paper, true);
            ui.Text(time, Clock(state.Remaining, false), 32,
                state.Remaining <= 15 * Round.TicksPerSecond ? Orange : Paper, true);
            if (practice) ui.Text(new Rect(left, top + 64, 258, 36), "已切换到练习班", 19, Ink, true);
            if (match.Online) Crew(viewer, state, left, top);
            bool alert = Warning.Length > 0;
            if (alert) Alert(viewer, fx, top);
            string continued = match.Room?.VoteNotice ?? "";
            float proposal = top + (alert ? 104 : 29);
            if (state.VoteRemaining > 0)
            {
                var row = Note(proposal, 414, "准备收工  " + (state.VoteRemaining + 49) / 50 + " 秒" +
                    (match.Slot == 0 ? "" : "    Q  继续送人"), Orange);
                Meter(new Rect(row.x, row.yMax - 5, row.width, 5), state.VoteRemaining / (float)Round.VoteTicks, Orange);
            }
            else if (continued.Length > 0) Note(proposal, 414, continued, Mint);
            else if (!alert && state.Passed && match.Slot != 0)
                Note(top + 29, 414, "房主可发起收工，也可以继续接人", Mint);
            else if (!alert && state.Passed && !viewer.Focus.AtPanel)
                Note(top + 29, 414, "回电梯长按 E 收工，或继续接人", Mint);

            Focus();
            Directions(viewer, state, fx);
            if (viewer.Focus.UseTarget == null && Prompt.Length > 0 && state.VoteRemaining == 0 &&
                !(viewer.Focus.AtPanel && state.CooldownRemaining > 0 && match.Slot == 0))
            {
                var action = Note(ui.Y + 100, Mathf.Max(205, 24 * Prompt.Length + 54), Prompt, Paper);
                if ((state.HoldTicks > 0 && match.Slot == 0) || viewer.RecoveryTicks > 0)
                {
                    float progress = viewer.RecoveryTicks > 0 ? viewer.RecoveryTicks / (float)CartRecovery.ChargeTicks :
                        state.HoldTicks / (float)Round.ClockOutTicks;
                    Meter(new Rect(action.x, action.yMax - 5, action.width, 5), progress, Mint);
                }
            }
            float feedback = top + (alert && (state.VoteRemaining > 0 || continued.Length > 0) ? 164 : 107);
            if (hints.StampTicks > 0)
            {
                var row = Note(feedback, 328, hints.StampName + "   在绿区停稳 1 秒", Mint);
                Meter(new Rect(row.x, row.yMax - 5, row.width, 5), hints.StampTicks / (float)Round.DeliveryTicks, Mint);
            }
            else if (hints.StampedCount > 0)
            {
                var stamp = fx.Latest(Cue.Delivered);
                int n = Math.Min(hints.StampedCount, state.Delivered.Count);
                string text = n > 1 ? n + " 人一起盖章" :
                    PlayHints.NameOf(state.Delivered[state.Delivered.Count - 1]) + " 已送达";
                float pop = settings.ReducedMotion ? 0 : Mathf.Max(0, 9 - (state.Tick - stamp.Tick));
                Note(feedback, 250 + pop * 3, text, Mint, 24 + Mathf.RoundToInt(pop * .65f));
            }
            else
            {
                // The incident strip already contains its caption and action.
                // Leave room for genuinely different feedback like a rescue.
                Cue flags = fx.Recent.Count == 0 ? Cue.None : fx.Recent[fx.Recent.Count - 1].Flags;
                bool incident = (flags & (Cue.Recall | Cue.Wax | Cue.Train)) != 0;
                if (Caption.Length > 0 && !incident && (flags & Cue.Skid) == 0)
                    Note(feedback, 395, Caption, Paper, 19);
                else if (Gear.Length > 0)
                    Note(feedback, 511, Gear + (viewer.Focus.CanRecover ? "    长按 R 扶正" : ""), Paper, 19);
            }
        }

        private void Crew(PlayerBody viewer, Snapshot state, float left, float top)
        {
            var me = new Rect(ui.Width - left - 118, ui.Height - top - 48, 118, 43);
            Fill(me, Glass);
            ui.Text(me, (match.Slot + 1) + (match.Slot == 0 ? "   房主" : "   队员"), 20, Mint, true);
            var room = match.Room;
            if (DepartureNotice.Length != 0 || room.ExitHeld)
            {
                var note = new Rect(me.xMax - 334, me.y - 85, 334, 77);
                Fill(note, Glass);
                string text = DepartureNotice.Length > 0 ? DepartureNotice : "本班补时 " + state.ExtraTicks / 50 + " 秒";
                ui.Text(new Rect(note.x, note.y, note.width, 37), text, 19, Mint, true);
                ui.Text(new Rect(note.x, note.y + 35, note.width, 35),
                    room.ConfirmExit ? "按住 F9 一秒解散房间" : "F9 回大厅", 18, Paper);
                if (room.ExitHeld) Meter(new Rect(note.x, note.yMax - 5, note.width, 5), room.ExitTicks / 50f, Orange);
            }
            else if (state.ExtraTicks > 0)
            {
                me.y -= 48;
                Fill(me, Glass);
                ui.Text(me, "补时 " + state.ExtraTicks / 50 + " 秒", 18, Paper);
            }
            foreach (int i in state.Connected)
            {
                if (i == match.Slot) continue;
                var at = match.Player(i).Position;
                if (at.DistanceTo(viewer.Position) < Teammate.Clearance ||
                    !OfficeLayout.Visible(viewer.Position, at)) continue;
                var uv = floor.PlayerCamera.WorldToViewportPoint(Floor16.ToWorld(at) + Vector3.up * 1.86f);
                float x = ui.Width * uv.x, y = ui.Height * (1 - uv.y) - 13;
                if (uv.z <= 0 || x < left + 47 || x > ui.Width - left - 47 ||
                    y < top + 208 || y > ui.Height - top - 154 ||
                    (Mathf.Abs(x - ui.X) < 60 && Mathf.Abs(y - ui.Y) < 58)) continue;
                var tag = new Rect(x - 43, y - 16, 86, 32);
                Fill(tag, Glass);
                ui.Text(tag, (i + 1) + (i == 0 ? " 房主" : " 队友"), 17, Mint, true);
            }
        }

        private Rect Note(float y, float width, string text, Color color, int size = 21)
        {
            var box = new Rect(ui.X - width / 2, y - 25, width, 50);
            Fill(box, Glass);
            ui.Text(box, text, size, color, true);
            return box;
        }

        private void Alert(PlayerBody player, OfficeEffects fx, float top)
        {
            var box = new Rect(ui.X - 286, top, 572, 58);
            Fill(box, Glass);
            bool call = fx.Incident.Hazard == "M";
            string message = Warning;
            if (call) message = (settings.Subtitles ? "在吗？" : "来电 · ") +
                PlayHints.NameOf(fx.Incident.Target) +
                (player.Focus.UseTarget != null ? "    E 静音" : "    靠近按 E 静音");
            else if (player.Focus.UseTarget == RoundInput.Train) message = "椅子下班   ·   E 停下头椅";
            var accent = call ? (Color)new Color32(255, 142, 128, 255) : fx.Incident.Hazard == "T" ? Orange : Mint;
            Arrow(new Vector2(box.x + 30, box.center.y), (float)fx.DirectionFrom(player) * Mathf.Rad2Deg, accent);
            ui.Text(new Rect(box.x + 55, top, 417, 55), message, 21, Paper, true);
            int tenths = (fx.RemainingTicks * 10 + Round.TicksPerSecond - 1) / Round.TicksPerSecond;
            ui.Text(new Rect(box.xMax - 96, top, 88, 55), tenths / 10 + "." + tenths % 10 + " 秒", 21, accent, true);
            Meter(new Rect(box.x, box.yMax - 5, box.width, 5), 1 - (float)fx.Progress, accent);
        }

        private void Focus()
        {
            string target = hints.HighlightTarget;
            Bar(ui.X, ui.Y, 10, 10, Ink);
            Bar(ui.X, ui.Y, 6, 6, target != null ? Orange : Paper);
            if (target == null) return;
            Vector3 point = Floor16.ToWorld(match.Cart.Handle) + Vector3.up * 1.038f;
            if (target != Reach.Handle)
            {
                for (int i = 0; i < match.Current.Total; ++i)
                    if (match.Passenger(i).Id == target) point = floor.PassengerMarkers[i].position + Vector3.up * .15f;
            }
            var uv = floor.PlayerCamera.WorldToViewportPoint(point);
            if (uv.z <= 0) return;
            float x = Mathf.Clamp(uv.x, .08f, .92f) * ui.Width;
            float y = Mathf.Clamp(1 - uv.y, .16f, .91f) * ui.Height;
            for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
            {
                Bar(x + a * 12, y + b * 18, 15, 7, Ink);
                Bar(x + a * 18, y + b * 12, 7, 15, Ink);
                Bar(x + a * 12, y + b * 18, 15, 4, Orange);
                Bar(x + a * 18, y + b * 12, 4, 15, Orange);
            }
        }

        private void Directions(PlayerBody viewer, Snapshot state, OfficeEffects fx)
        {
            if (fx.SlipSide != 0)
            {
                float x = ui.X + fx.SlipSide * ui.Width * .3f;
                for (int i = -1; i <= 1; ++i) Bar(x + i * 18, ui.Y, 12, 54, Orange, fx.SlipSide * 30);
            }
            if (fx.RemainingTicks > 0 || fx.SlipSide != 0) return;
            double lift = PlayHints.Direction(viewer, OfficeSimulation.Panel) * Mathf.Rad2Deg;
            double handle = PlayHints.Direction(viewer, match.Cart.Handle) * Mathf.Rad2Deg;
            if (!viewer.Focus.AtPanel && Math.Abs(lift) > settings.HorizontalFov * .47)
                Edge("电梯", (float)lift, Mint);
            else if (!cartUsed && state.Tick < 8 * Round.TicksPerSecond && state.Holders.Count == 0 &&
                Math.Abs(handle) > settings.HorizontalFov * .5)
                Edge("推车", (float)handle, Orange);
        }

        private void Edge(string name, float direction, Color tint)
        {
            float left = direction > 0 ? ui.Width * .945f - 115 : ui.Width * .055f;
            Fill(new Rect(left, ui.Y - 23, 115, 46), Glass);
            Arrow(new Vector2(left + 25, ui.Y), direction, tint);
            ui.Text(new Rect(left + 45, ui.Y - 23, 65, 46), name, 19, tint, true);
        }
    }
}
