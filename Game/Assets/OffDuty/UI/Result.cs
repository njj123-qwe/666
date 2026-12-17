using System;
using OffDuty.Play;
using UnityEngine;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    public sealed class Result
    {
        private readonly OfficeUi ui;
        private readonly Func<bool> rematch, lobby;
        private BestRun best;
        private bool saved, guest;
        private int openedFrame;
        public RoundSummary Summary { get; private set; }
        internal string ClosedNotice { get; set; }

        internal Result(OfficeUi ui, Func<bool> rematch, Func<bool> lobby)
        {
            this.ui = ui;
            this.rematch = rematch;
            this.lobby = lobby;
        }

        public bool Rematch() => Summary != null && rematch();

        internal void Show(RoundSummary result, BestRun record, bool written, bool remote = false)
        {
            openedFrame = Time.frameCount;
            Summary = result;
            best = record;
            saved = written;
            guest = remote;
            ClosedNotice = "";
            ui.ResetFocus();
        }

        internal void Clear()
        {
            Summary = null;
            best = null;
            saved = false;
            ClosedNotice = "";
        }

        private Rect Slot(int i) => ui.Center(i == 0 ? -126 : 126, 199, 236, 58);

        internal void Update()
        {
            // FixedUpdate can finish the shift before this frame's menu input.
            if (Time.frameCount == openedFrame) return;
            int choice = ui.Navigate(2, Slot, true);
            if (Escape || choice == 1) lobby();
            else if (choice == 0) Rematch();
        }

        internal void Draw()
        {
            Fill(new Rect(0, 0, ui.Width, ui.Height), Ink);
            ui.Ticket(ui.Center(0, 0, 578, 552));
            ui.Text(ui.Center(0, -227, 473, 44), "十六楼    /    本班工牌", 21, Ink, true);
            ui.Text(ui.Center(0, -162, 456, 92), Summary.Passed ? "收工！" : "时间到", 59,
                Summary.Passed ? Ink : Coral, true);
            if (Summary.Passed)
            {
                Bar(ui.X + 177, ui.Y - 170, 82, 59, Coral, -10);
                Bar(ui.X + 177, ui.Y - 170, 73, 50, Paper, -10);
                Bar(ui.X + 166, ui.Y - 164, 23, 7, Coral, 38);
                Bar(ui.X + 184, ui.Y - 171, 37, 7, Coral, -59);
            }
            Bar(ui.X, ui.Y - 110, 482, 2, Shadow);
            ui.Text(ui.Center(0, -75, 478, 54),
                "送达  " + Summary.Delivered + " / " + Summary.Total + "       " +
                Summary.Points + " 分       " + Clock(Summary.Ticks, true), 23, Ink, true);
            ui.Text(ui.Center(0, -31, 478, 40),
                "返岗 " + Summary.Returns + " 次       滑落 " + Summary.Drops + " 次", 19, Ink);
            Fill(ui.Center(0, 31, 486, 66), Ink);
            ui.Text(ui.Center(0, 31, 468, 62), Summary.Story, 29, Mint, true);
            string note = Summary.Passed ? "本班不计纪录" : "再试一班，换位同事也可以";
            if (Summary.ExtraTicks > 0) note = Summary.BonusNotice;
            else if (guest) note = "联机成绩由房主管理";
            else if (Summary.Recordable && !saved) note = "未能保存本班纪录";
            else if (best != null) note = "最快  " + Clock(best.FastestTicks, true) + "     最高  " + best.HighScore + " 分";
            bool closed = !string.IsNullOrEmpty(ClosedNotice);
            ui.Text(ui.Center(0, closed ? 93 : 111, 480, 43), note, 21, Ink);
            if (closed) ui.Text(ui.Center(0, 133, 480, 36), ClosedNotice, 18, Coral);
            ui.Button(0, Slot(0), closed ? "重新组队" : "再来一班");
            ui.Button(1, Slot(1), "回大厅");
        }
    }
}
