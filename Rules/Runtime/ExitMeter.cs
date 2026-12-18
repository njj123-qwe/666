using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    // Measure each roster member once per step. Missing or conflicting readings
    // break a run, and a completed run can never be restarted.
    internal sealed class ExitMeter
    {
        private readonly string[] ids;
        private readonly SpawnPoint[] origins;
        private readonly int maxFloors;
        private readonly PassengerSample[] readings, lastValid;
        private readonly bool[] seen, moved, external;
        private readonly int[] counts;
        private ReadOnlyDictionary<string, int> published;

        internal ExitMeter(string[] ids, SpawnPoint[] starts, int floorCount = 4)
        {
            this.ids = ids;
            maxFloors = Math.Max(4, floorCount);
            if (starts != null && starts.Length != ids.Length) throw new ArgumentException("Missing origin", "starts");
            origins = starts == null ? new SpawnPoint[ids.Length] : (SpawnPoint[])starts.Clone();
            for (int i = 0; i < ids.Length; ++i)
            {
                if (starts == null) origins[i] = SpawnPoint.At(i);
                var point = origins[i];
                if (!Finite(point.X) || !Finite(point.Y) || point.Floor < 0 || point.Floor >= maxFloors)
                    throw new ArgumentException("Invalid origin", "starts");
            }
            readings = new PassengerSample[ids.Length];
            lastValid = new PassengerSample[ids.Length];
            seen = new bool[ids.Length];
            moved = new bool[ids.Length];
            external = new bool[ids.Length];
            counts = new int[ids.Length];
        }

        internal void Relocate(string id, int floor, double x, double y)
        {
            int index = Array.IndexOf(ids, id);
            if (index < 0 || floor < 0 || floor >= maxFloors || !Finite(x) || !Finite(y)) return;
            origins[index] = new SpawnPoint(x, y, floor);
            readings[index] = default(PassengerSample);
            lastValid[index] = default(PassengerSample);
            external[index] = true;
            if (counts[index] != 0 && counts[index] != Round.DeliveryTicks)
            {
                counts[index] = 0;
                published = null;
            }
        }

        internal void Read(List<PassengerSample> passengers)
        {
            Array.Clear(readings, 0, ids.Length);
            Array.Clear(seen, 0, ids.Length);
            foreach (var sample in passengers)
            {
                int index = Array.IndexOf(ids, sample.Id);
                if (index < 0) continue;
                external[index] |= sample.ExternalMotion;
                readings[index] = seen[index] || sample.Floor != origins[index].Floor ||
                    !Finite(sample.X) || !Finite(sample.Y) || !Finite(sample.Speed)
                    ? default(PassengerSample) : sample;
                seen[index] = true;
            }
            for (int i = 0; i < ids.Length; ++i)
            {
                var sample = readings[i];
                moved[i] = false;
                if (sample.Id == null) continue;
                // After external motion the next reliable position is a new
                // baseline. Staying there, releasing or regrabbing is not a drag.
                moved[i] = !external[i] && (lastValid[i].Id == null ||
                    lastValid[i].X != sample.X || lastValid[i].Y != sample.Y);
                lastValid[i] = sample;
                external[i] = false;
            }
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        internal bool MovedByHand(int index) { return moved[index]; }

        internal int FloorOf(string id)
        {
            int index = Array.IndexOf(ids, id);
            return index < 0 ? -1 : origins[index].Floor;
        }

        // A missing or ambiguous sample breaks the streak but cannot prove
        // that a previously locked passenger has left the lift or sped up.
        internal bool Locked(int index) { return InExit(lastValid[index]); }

        internal static bool InExit(PassengerSample sample)
        {
            return sample.Id != null && sample.X >= 10.95 && sample.X <= 13.05 &&
                sample.Y >= 0.25 && sample.Y <= 3.3 && Math.Abs(sample.Speed) < 0.65;
        }

        internal double FromSpawn(int index)
        {
            var sample = readings[index];
            if (sample.Id == null) return double.NaN;
            var origin = origins[index];
            double dx = sample.X - origin.X, dy = sample.Y - origin.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        internal bool Advance(int index, bool returning)
        {
            if (counts[index] == Round.DeliveryTicks) return false;
            int next = !returning && InExit(readings[index]) ? counts[index] + 1 : 0;
            if (next != counts[index]) published = null;
            counts[index] = next;
            return next == Round.DeliveryTicks;
        }

        internal ReadOnlyDictionary<string, int> Publish()
        {
            if (published != null) return published;
            var progress = new Dictionary<string, int>(ids.Length, StringComparer.Ordinal);
            for (int i = 0; i < ids.Length; ++i) progress.Add(ids[i], counts[i]);
            return published = new ReadOnlyDictionary<string, int>(progress);
        }
    }
}
