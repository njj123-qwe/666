using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;

namespace OffDuty.Game
{
    // Scene lifetime only. Editor and unattended imports must never pollute a
    // player's local scores. Tests can pass a profile in an isolated folder.
    public sealed class LocalHistory
    {
        private readonly PlayerProfile profile;
        public readonly PlaySettings Settings;

        public LocalHistory(PlayerProfile profile)
        {
            this.profile = profile;
            Settings = profile.Load();
        }

        internal static LocalHistory ForPlayer()
        {
            return new LocalHistory(Application.isEditor || Application.isBatchMode ?
                new PlayerProfile(null) : PlayerProfile.ForCurrentUser());
        }

        public bool SaveSettings() => profile.Save(Settings);
        public bool Write(Shift shift, Snapshot state) => profile.History.Write(shift, state);
        public BestRun Read(Shift shift) => profile.History.Read(shift);
    }
}
