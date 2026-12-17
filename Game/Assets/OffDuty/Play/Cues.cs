using System;
using System.Collections.Generic;
using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    // The clips live in the scene, never in an editor-only lookup or a file
    // at a developer path. Keep alerts independent so E can cut a call short.
    public sealed class Cues
    {
        private readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();
        private readonly AudioSource alert;
        private readonly Action<CuePulse> play;
        private readonly Action stopAlert;
        private CueReader reader;
        public AudioSource Source { get; }

        internal Cues(Floor16 floor, AudioClip wax, AudioClip train)
        {
            foreach (var clip in floor.Sounds)
            {
                if (!clip || !clip.name.StartsWith("SFX_", StringComparison.Ordinal) ||
                    !Enum.TryParse(clip.name.Substring(4), out Cue key))
                    throw new InvalidOperationException("Missing office sound");
                clips.Add(key, clip);
            }
            clips.Add(Cue.Wax, wax);
            clips.Add(Cue.Train, train);
            foreach (var cue in new[] { Cue.OffDuty, Cue.Load, Cue.Skid, Cue.Recall, Cue.Delivered, Cue.Wax, Cue.Train })
                if (!Clip(cue) || Clip(cue).name != "SFX_" + cue)
                    throw new InvalidOperationException("Missing or misbound sound for " + cue);
            Source = AddSource(floor.PlayerCamera, 128);
            alert = AddSource(floor.PlayerCamera, 16);
            play = Play;
            stopAlert = alert.Stop;
        }

        private static AudioSource AddSource(Camera camera, int priority)
        {
            var source = camera.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.priority = priority;
            return source;
        }

        public AudioClip Clip(Cue cue) => clips[cue];

        public void Configure(float volume, bool muted)
        {
            alert.volume = Source.volume = Mathf.Clamp01(volume);
            alert.mute = Source.mute = muted;
            if (muted || volume <= 0) Stop();
        }

        internal void Begin(long round)
        {
            Stop();
            reader = new CueReader(round);
        }

        public void Stop()
        {
            alert.Stop();
            Source.Stop();
        }

        internal void End()
        {
            Stop();
            reader = null;
        }

        public void Apply(OfficeEffects frame) => reader?.Read(frame, play, stopAlert);

        private void Play(CuePulse pulse)
        {
            if (Source.mute || Source.volume <= 0) return;
            var flags = pulse.Flags;
            if ((flags & (Cue.Muted | Cue.Stopped)) != 0 ||
                ((flags & Cue.Delivered) != 0 && pulse.Actor != null)) alert.Stop();
            if ((flags & Cue.Recall) != 0) alert.PlayOneShot(Clip(Cue.Recall), .92f);
            if ((flags & Cue.Train) != 0) alert.PlayOneShot(Clip(Cue.Train), .80f);
            if ((flags & Cue.Wax) != 0) alert.PlayOneShot(Clip(Cue.Wax), .75f);
            float gain = (flags & Cue.Recall) != 0 ? .25f : .76f;
            if ((flags & Cue.OffDuty) != 0) Source.PlayOneShot(Clip(Cue.OffDuty), gain);
            if ((flags & Cue.Load) != 0) Source.PlayOneShot(Clip(Cue.Load), gain * .74f);
            if ((flags & Cue.Skid) != 0) Source.PlayOneShot(Clip(Cue.Skid), gain * .6f);
            if ((flags & Cue.Delivered) != 0) Source.PlayOneShot(Clip(Cue.Delivered), gain);
        }
    }
}
