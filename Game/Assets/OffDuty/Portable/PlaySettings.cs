using System;
using System.Globalization;

namespace OffDuty.Play
{
    // Both adapters use horizontal degrees, volume percent and a sensitivity
    // multiplier in percent. No Unity camera types or user paths live here.
    public sealed class PlaySettings
    {
        private int fov, volume, sensitivity;
        public int HorizontalFov
        {
            get { return fov; }
            set { fov = Math.Max(75, Math.Min(105, value)); }
        }
        public int Volume
        {
            get { return volume; }
            set { volume = Math.Max(0, Math.Min(100, value)); }
        }
        public int Sensitivity
        {
            get { return sensitivity; }
            set { sensitivity = Math.Max(25, Math.Min(250, value)); }
        }
        public bool Muted, TapMode, ReducedMotion, Subtitles;

        public PlaySettings() { Reset(); }

        public void Reset()
        {
            HorizontalFov = 85;
            Volume = 80;
            Sensitivity = 100;
            Muted = TapMode = ReducedMotion = false;
            Subtitles = true;
        }

        internal string Encode()
        {
            return string.Format(CultureInfo.InvariantCulture, "prefs1|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                HorizontalFov, Volume, Sensitivity, Muted ? 1 : 0, Subtitles ? 1 : 0,
                TapMode ? 1 : 0, ReducedMotion ? 1 : 0);
        }

        internal static PlaySettings Decode(string text)
        {
            var p = new PlaySettings();
            if (string.IsNullOrEmpty(text)) return p;
            var fields = text.Split('|');
            int angle, gain, speed;
            if (fields.Length != 8 || !Number(fields[1], out angle) || !Number(fields[2], out gain) ||
                !Number(fields[3], out speed)) return p;
            p.HorizontalFov = angle;
            p.Volume = gain;
            p.Sensitivity = speed;
            p.Muted = fields[4] == "1";
            p.Subtitles = fields[5] == "1";
            p.TapMode = fields[6] == "1";
            p.ReducedMotion = fields[7] == "1";
            // Version, flags and range must all be canonical. A partial write
            // cannot silently change one control or turn off sound.
            return p.Encode() == text ? p : new PlaySettings();
        }

        private static bool Number(string field, out int result)
        {
            return int.TryParse(field, NumberStyles.None, CultureInfo.InvariantCulture, out result);
        }
    }
}
