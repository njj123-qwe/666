using System;
using OffDuty.Rules;
using UnityEngine;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    // The closed door has no reference to a roster, simulation, deck or story.
    // Only the explicit commit to open can obtain a selection.
    public sealed class Lobby : IDisposable
    {
        private readonly OfficeUi ui;
        private readonly Func<int, Shift> open;
        private readonly int floorNumber;
        private readonly AudioClip roomTone;
        public AudioSource Ambience { get; }
        internal bool SaveUnavailable { get; set; }

        internal Lobby(OfficeUi ui, Camera camera, Func<int, Shift> open, int floorNumber)
        {
            this.ui = ui;
            this.open = open;
            this.floorNumber = floorNumber;
            Ambience = camera.gameObject.AddComponent<AudioSource>();
            Ambience.playOnAwake = false;
            Ambience.loop = true;
            Ambience.spatialBlend = 0;
            // A fixed, seamless ventilation sound. Independent of the draw.
            const int hz = 22050;
            var data = new float[hz * 4];
            var noise = new System.Random(16);
            float soft = 0, bass = 0;
            for (int i = 0; i < data.Length; ++i)
            {
                soft += ((float)noise.NextDouble() - .5f - soft) * .057f;
                bass += (soft - bass) * .019f;
                float edge = Mathf.Min(i, data.Length - 1 - i);
                data[i] = (soft - bass) * .45f * Mathf.Clamp01(edge / 1100);
            }
            roomTone = AudioClip.Create("Hall ventilation", data.Length, 1, hz, false);
            roomTone.SetData(data, 0);
            Ambience.clip = roomTone;
        }

        public Shift Open(int players) => open(players);

        internal void Sound(bool outside, float volume, bool muted)
        {
            Ambience.mute = muted;
            Ambience.volume = volume;
            if (!outside || muted || volume <= 0) Ambience.Stop();
            else if (!Ambience.isPlaying) Ambience.Play();
        }

        public void Dispose()
        {
            if (Ambience) Ambience.Stop();
            if (roomTone) UnityEngine.Object.Destroy(roomTone);
        }

        private Rect Slot(int slot) => ui.Center(-294, 31 + 53 * slot, 322, 45);

        internal void Update(Action preferences, Action connect)
        {
            switch (ui.Navigate(4, Slot))
            {
                case 0: Open(1); break;
                case 1: connect(); break;
                case 2: preferences(); break;
                case 3: Application.Quit(); break;
            }
        }

        internal void Draw()
        {
            DrawDoor();
            ui.Ticket(ui.Center(-294, 0, 414, 522));
            ui.Text(ui.Center(-294, -214, 340, 26), "十 六 楼    /    下 班 打 卡", 18, Ink, true);
            ui.Text(ui.Center(-294, -141, 376, 96), "下班了，", 64, Ink, true);
            ui.Text(ui.Center(-286, -63, 376, 108), "捞人！", 83, Coral, true);
            for (int i = 0; i < 13; ++i) Bar(ui.X - 444 + i * 25, ui.Y - 1, 13, 2, Shadow);
            ui.Button(0, Slot(0), "一人下班", 25);
            ui.Button(1, Slot(1), "局域网组队");
            ui.Button(2, Slot(2), "设 置");
            ui.Button(3, Slot(3), "退 出");
            ui.Text(ui.Center(-294, 235, 384, 30), SaveUnavailable ? "设置仅本次生效" :
                "方向键选择    回车确认", 16, Ink);
            ui.Text(ui.Center(185, 294, 695, 36), "W A S D  移动     鼠标  看向     左键  抓放     Esc  暂停",
                19, Paper, true);
        }

        internal void DrawDoor()
        {
            Fill(new Rect(0, 0, ui.Width, ui.Height), new Color32(38, 108, 106, 255));
            float x = ui.X + 132, y = ui.Y;
            for (int i = -10; i <= 10; ++i)
                Bar(x + i * 184, y, 2, ui.Height, new Color32(19, 79, 80, 175));
            for (int i = 0; i < 7; ++i)
                Bar(ui.X - 460, y - 334 + 72 * i, 930, 31, new Color32(255, 207, 115, 44), -24);
            Fill(new Rect(0, y + 230, ui.Width, ui.Height - y - 230), Ink);
            Bar(ui.X, y + 230, ui.Width, 12, new Color32(200, 150, 94, 255));
            Bar(x + 10, y + 6, 636, 560, Shadow);
            Bar(x, y - 22, 622, 543, new Color32(205, 157, 105, 255));
            Bar(x, y - 25, 602, 536, Paper);
            Bar(x, y - 21, 579, 528, Ink);
            for (int side = -1; side <= 1; side += 2)
            {
                Bar(x + 141 * side, y + 6, 275, 458, side < 0 ?
                    new Color32(50, 127, 123, 255) : new Color32(36, 112, 111, 255));
                Bar(x + 269 * side, y + 6, 12, 455, Shadow);
                Bar(x + 255 * side, y + 6, 3, 455, new Color32(240, 235, 190, 107));
                Bar(x + 242 * side, y + 6, 2, 455, Shadow);
                Bar(x + 5 * side, y + 6, 4, 455, new Color32(242, 189, 98, 255));
            }
            Bar(x, y + 6, 3, 456, Paper);
            Bar(x, y - 253, 110, 42, Glass);
            Arrow(new Vector2(x - 29, y - 253), 0, Mint);
            ui.Text(new Rect(x - 10, y - 277, 59, 48), floorNumber.ToString(), 30, Mint, true);
            Bar(x + 376, y + 19, 75, 135, Shadow);
            Bar(x + 372, y + 14, 72, 131, Paper);
            Bar(x + 372, y + 14, 58, 117, Ink);
            Arrow(new Vector2(x + 372, y - 12), 0, Orange);
            Arrow(new Vector2(x + 372, y + 37), 180, Paper);
            Bar(x + 372, y - 166, 157, 59, Shadow);
            Bar(x + 369, y - 170, 157, 59, Ink);
            ui.Text(new Rect(x + 293, y - 197, 149, 54), "18:00", 34, Paper, true);
        }
    }
}
