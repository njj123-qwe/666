using System;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OffDuty.Game
{
    // One 1280 × 720 minimum design space. The outside margins expand on
    // taller and wider screens. Drawing and pointer hit tests use the same units.
    internal sealed class OfficeUi : IDisposable
    {
        internal static readonly Color Ink = new Color32(18, 60, 67, 255);
        internal static readonly Color Paper = new Color32(255, 242, 211, 255);
        internal static readonly Color Mint = new Color32(114, 248, 192, 255);
        internal static readonly Color Orange = new Color32(255, 133, 53, 255);
        internal static readonly Color Coral = new Color32(213, 65, 50, 255);
        internal static readonly Color Glass = new Color32(10, 48, 55, 235);
        internal static readonly Color Shadow = new Color32(3, 26, 34, 96);
        private readonly Font font;
        private GUIStyle label;
        private Vector2 lastPointer;
        private Matrix4x4 original;
        private float scale;
        internal float Width { get; private set; }
        internal float Height { get; private set; }
        internal float X => Width / 2;
        internal float Y => Height / 2;
        internal int Focus { get; private set; }
        internal int Adjust { get; private set; }
        internal static bool Escape => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        internal OfficeUi()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei",
                "SimHei", "SimSun", "Arial" }, 30);
            Resize();
        }

        internal void Resize()
        {
            scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            Width = Screen.width / scale;
            Height = Screen.height / scale;
        }

        internal Rect Center(float dx, float dy, float width, float height)
        {
            return new Rect(X + dx - width / 2, Y + dy - height / 2, width, height);
        }

        internal void ResetFocus(int index = 0)
        {
            Focus = index;
            lastPointer = Pointer();
        }

        private Vector2 Pointer()
        {
            if (Mouse.current == null) return new Vector2(-1, -1);
            var p = Mouse.current.position.ReadValue();
            return new Vector2(p.x / scale, Height - p.y / scale);
        }

        // Use the Input System directly so the buttons also work with the
        // legacy input manager disabled. Focus changes only on genuine motion.
        internal int Navigate(int count, Func<int, Rect> bounds, bool horizontal = false)
        {
            Adjust = 0;
            var key = Keyboard.current;
            if (key != null)
            {
                if (key.upArrowKey.wasPressedThisFrame || (horizontal && key.leftArrowKey.wasPressedThisFrame))
                    Focus = (Focus + count - 1) % count;
                if (key.downArrowKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame ||
                    (horizontal && key.rightArrowKey.wasPressedThisFrame)) Focus = (Focus + 1) % count;
                if (!horizontal && key.leftArrowKey.wasPressedThisFrame) Adjust = -1;
                if (!horizontal && key.rightArrowKey.wasPressedThisFrame) Adjust = 1;
                if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame ||
                    key.spaceKey.wasPressedThisFrame) return Focus;
            }
            var pointer = Pointer();
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (click || (pointer - lastPointer).sqrMagnitude > .01f)
            {
                lastPointer = pointer;
                for (int i = 0; i < count; ++i)
                {
                    var area = bounds(i);
                    if (!area.Contains(pointer)) continue;
                    Focus = i;
                    if (!click) break;
                    // The value and its two arrows occupy the right half of
                    // the settings row. The midpoint between them is at 75%.
                    Adjust = pointer.x < area.x + area.width * .75f ? -1 : 1;
                    return i;
                }
            }
            return -1;
        }

        internal void Begin()
        {
            Resize();
            original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (label == null)
                label = new GUIStyle { font = font, wordWrap = false, clipping = TextClipping.Clip };
        }

        internal void End() => GUI.matrix = original;
        public void Dispose() { if (font) UnityEngine.Object.Destroy(font); }

        internal void Text(Rect rect, string text, int size, Color tint, bool bold = false,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            label.alignment = align;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.normal.textColor = tint;
            GUI.Label(rect, text, label);
        }

        internal static void Fill(Rect area, Color tint)
        {
            var before = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = before;
        }

        internal static void Bar(float x, float y, float width, float height, Color tint, float turn = 0)
        {
            var before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.TRS(new Vector3(x, y), Quaternion.Euler(0, 0, turn), Vector3.one);
            Fill(new Rect(-width / 2, -height / 2, width, height), tint);
            GUI.matrix = before;
        }

        internal static void Arrow(Vector2 at, float turn, Color tint)
        {
            var before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.TRS(at, Quaternion.Euler(0, 0, turn), Vector3.one);
            Fill(new Rect(-2, -10, 4, 23), tint);
            Bar(-5, -6, 16, 5, tint, -45);
            Bar(5, -6, 16, 5, tint, 45);
            GUI.matrix = before;
        }

        internal static void Meter(Rect area, float amount, Color tint)
        {
            Fill(area, Shadow);
            area.width *= Mathf.Clamp01(amount);
            Fill(area, tint);
        }

        internal void Ticket(Rect rect)
        {
            Fill(new Rect(rect.x + 7, rect.y + 10, rect.width, rect.height), Shadow);
            Fill(rect, Paper);
            Fill(new Rect(rect.x, rect.y, rect.width, 8), Orange);
            Bar(rect.center.x, rect.y, 98, 21, Ink);
            Bar(rect.center.x, rect.y - 3, 76, 4, Mint);
        }

        internal void Button(int id, Rect rect, string title, int size = 23)
        {
            bool focus = id == Focus;
            Fill(new Rect(rect.x, rect.y + 4, rect.width, rect.height), Shadow);
            Fill(rect, focus ? Orange : Ink);
            if (focus)
            {
                Arrow(new Vector2(rect.x + 23, rect.center.y), 90, Ink);
                Fill(new Rect(rect.xMax - 12, rect.y + 8, 4, rect.height - 16), Ink);
            }
            Text(rect, title, size, focus ? Ink : Paper, true);
        }

        internal static string Clock(int ticks, bool precise)
        {
            int seconds = precise ? ticks / Round.TicksPerSecond :
                (ticks + Round.TicksPerSecond - 1) / Round.TicksPerSecond;
            string value = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            return precise ? value + "." + (ticks % Round.TicksPerSecond * 100 / Round.TicksPerSecond)
                .ToString("00") : value;
        }
    }
}
