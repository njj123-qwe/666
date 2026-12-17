using System;
using System.Collections.Generic;

namespace OffDuty.Rules
{
    public sealed class Score
    {
        private readonly HashSet<string> remaining;
        private readonly int need;

        public Score(string[] ids, int need)
        {
            remaining = new HashSet<string>(ids, StringComparer.Ordinal);
            this.need = need;
        }

        public int Count { get; private set; }
        public bool Passed { get { return Count >= need; } }
        public bool AllHome { get { return remaining.Count == 0; } }

        public bool Stamp(string id)
        {
            if (!remaining.Remove(id)) return false;
            Count++;
            return true;
        }
    }
}
