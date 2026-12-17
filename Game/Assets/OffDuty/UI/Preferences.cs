using System;
using OffDuty.Play;
using UnityEngine;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    internal sealed class Preferences
    {
        private static readonly string[] Names = {
            "水平视野", "鼠标灵敏度", "抓放方式", "音量", "静音", "普通字幕", "减少动态"
        };
        private readonly OfficeUi ui;
        private readonly PlaySettings settings;
        private readonly Action apply, back;

        internal Preferences(OfficeUi ui, PlaySettings settings, Action apply, Action back)
        {
            this.ui = ui;
            this.settings = settings;
            this.apply = apply;
            this.back = back;
        }

        private Rect Slot(int i) => ui.Center(0, -180 + i * 51, 468, 43);
        private static string Flag(bool on) => on ? "开" : "关";

        internal void Draw(string teamNote = null)
        {
            Fill(new Rect(0, 0, ui.Width, ui.Height), Glass);
            ui.Ticket(ui.Center(0, 0, 562, 600));
            ui.Text(ui.Center(0, -248, 428, 68), "值班设置", 35, Ink, true);
            string[] values = {
                settings.HorizontalFov + "°", settings.Sensitivity + "%", settings.TapMode ? "点按切换" : "按住拖动",
                settings.Volume + "%", Flag(settings.Muted), Flag(settings.Subtitles), Flag(settings.ReducedMotion)
            };
            for (int i = 0; i < Names.Length; ++i)
            {
                var row = Slot(i);
                Fill(row, i == ui.Focus ? Orange : new Color32(237, 221, 192, 255));
                ui.Text(new Rect(row.x + 14, row.y, 205, row.height), Names[i], 21, Ink, true, TextAnchor.MiddleLeft);
                ui.Text(new Rect(row.center.x, row.y, 228, row.height), values[i], 21, Ink, true);
                Arrow(new Vector2(row.center.x + 24, row.center.y), -90, Ink);
                Arrow(new Vector2(row.xMax - 24, row.center.y), 90, Ink);
            }
            ui.Button(7, Slot(7), "恢复默认", 20);
            ui.Button(8, Slot(8), "完成", 20);
            ui.Text(ui.Center(0, 271, 514, 28), string.IsNullOrEmpty(teamNote) ?
                "左右键调节    Esc 返回    重要提示始终显示" : teamNote, 17, Ink);
        }

        internal void Update()
        {
            int chosen = ui.Navigate(9, Slot);
            if (Escape || chosen == 8) { back(); return; }
            if (chosen < 0 && (ui.Adjust == 0 || ui.Focus >= Names.Length)) return;
            int step = ui.Adjust == 0 ? 1 : ui.Adjust;
            switch (ui.Focus)
            {
                case 0: settings.HorizontalFov += step * 5; break;
                case 1: settings.Sensitivity += step * 5; break;
                case 2: settings.TapMode = !settings.TapMode; break;
                case 3: settings.Volume += step * 5; break;
                case 4: settings.Muted = !settings.Muted; break;
                case 5: settings.Subtitles = !settings.Subtitles; break;
                case 6: settings.ReducedMotion = !settings.ReducedMotion; break;
                case 7: settings.Reset(); break;
            }
            apply();
        }
    }
}
