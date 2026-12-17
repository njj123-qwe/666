using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    public enum ToyKind { Belt, Fan, Sofa }

    public sealed class TowerFloor
    {
        internal static readonly ReadOnlyCollection<int> Numbers = new List<int> { 3, 8, 12, 16, 23, 38 }.AsReadOnly();
        public readonly int Number, Layout, MainVariant, SecondVariant;
        public readonly ToyKind MainKind, SecondKind;

        public static ToyKind MainFor(int number)
        {
            switch (number)
            {
                case 3: case 8: return ToyKind.Belt;
                case 12: case 16: return ToyKind.Sofa;
                case 23: case 38: return ToyKind.Fan;
                default: throw new ArgumentOutOfRangeException("number");
            }
        }

        public TowerFloor(int number, int layout, int mainVariant, ToyKind secondKind, int secondVariant)
        {
            MainKind = MainFor(number);
            if (layout < 0 || layout > 1) throw new ArgumentOutOfRangeException("layout");
            if (mainVariant < 0 || mainVariant > 1) throw new ArgumentOutOfRangeException("mainVariant");
            if (secondVariant < 0 || secondVariant > 1) throw new ArgumentOutOfRangeException("secondVariant");
            if (secondKind == MainKind || secondKind < ToyKind.Belt || secondKind > ToyKind.Sofa)
                throw new ArgumentOutOfRangeException("secondKind");
            Number = number;
            Layout = layout;
            MainVariant = mainVariant;
            SecondKind = secondKind;
            SecondVariant = secondVariant;
        }
    }

    public struct TowerPlace
    {
        // Floor is an index in this trip, not the number on the elevator.
        public readonly int Floor, Station;

        public TowerPlace(int floor, int station)
        {
            if (floor < 0 || floor > 3) throw new ArgumentOutOfRangeException("floor");
            if (station < 0 || station > 6 || (station == 0 && floor != 0))
                throw new ArgumentOutOfRangeException("station");
            Floor = floor;
            Station = station;
        }
    }

    // Geometry only. Shift keeps the private event, people and replay ticket.
    public sealed class TowerPlan
    {
        public readonly ReadOnlyCollection<TowerFloor> Floors;
        public readonly ReadOnlyCollection<TowerPlace> Places;

        public TowerPlan(TowerFloor[] floors, TowerPlace[] places)
        {
            if (floors == null || floors.Length != 4) throw new ArgumentException("Expected four floors", "floors");
            if (places == null || places.Length < 4 || places.Length > 7)
                throw new ArgumentException("Expected four to seven places", "places");
            // Array.AsReadOnly exposes its backing array through ICollection.SyncRoot on .NET Framework.
            Floors = new List<TowerFloor>(floors).AsReadOnly();
            Places = new List<TowerPlace>(places).AsReadOnly();
            for (int i = 0; i < Floors.Count; ++i)
            {
                if (Floors[i] == null) throw new ArgumentException("Missing floor", "floors");
                for (int n = 0; n < i; ++n)
                    if (Floors[n].Number == Floors[i].Number) throw new ArgumentException("Repeated floor", "floors");
                if (Places[i].Floor != i || (Places[i].Station == 0) != (i == 0))
                    throw new ArgumentException("Expected one primary place per floor, starting nearby", "places");
            }
            var extra = new bool[4];
            for (int i = 4; i < Places.Count; ++i)
            {
                var p = Places[i];
                if (extra[p.Floor] || p.Station == Places[p.Floor].Station)
                    throw new ArgumentException("Repeated extra floor or occupied station", "places");
                extra[p.Floor] = true;
            }
        }
    }
}
