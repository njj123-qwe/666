using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Rules
{
    public enum ToyKind { Belt, Fan, Sofa }

    public sealed class TowerFloor
    {
        internal static readonly ReadOnlyCollection<int> Numbers = new List<int> { 1, 3, 8, 12, 16, 23, 28, 38, 50 }.AsReadOnly();
        public static bool IsValidFloor(int number) { return number == 2 || Numbers.Contains(number); }
        public readonly int Number, Layout, MainVariant, SecondVariant;
        public readonly ToyKind MainKind, SecondKind;

        public static ToyKind MainFor(int number)
        {
            switch (number)
            {
                case 1: case 2: case 3: case 8: return ToyKind.Belt;
                case 12: case 16: case 28: return ToyKind.Sofa;
                case 23: case 38: case 50: return ToyKind.Fan;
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
            if (floor < 0 || floor >= TowerFloor.Numbers.Count) throw new ArgumentOutOfRangeException("floor");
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
        public int FloorCount { get { return Floors.Count; } }

        // A separate solo rehearsal. It does not draw from, reveal or alter
        // the next public itinerary and cannot be restored as a ranked ticket.
        public static Shift StudioRehearsal()
        {
            var floors = new[] {
                new TowerFloor(23, 0, 1, ToyKind.Sofa, 1), new TowerFloor(16, 1, 0, ToyKind.Belt, 1),
                new TowerFloor(8, 0, 1, ToyKind.Fan, 0), new TowerFloor(12, 0, 0, ToyKind.Fan, 1)
            };
            var places = new[] {
                new TowerPlace(0, 6), new TowerPlace(1, 2), new TowerPlace(2, 1), new TowerPlace(3, 5)
            };
            return new Shift("studio", "ABCD", "K", 1, Roster.TowerRevision, true, "studio",
                new TowerPlan(floors, places, 6, false));
        }

        // Unranked solo free-explore tour visiting all nine departments with no timeout.
        public static Shift FreeExplore()
        {
            var floors = new[] {
                new TowerFloor(1, 0, 0, ToyKind.Sofa, 0),
                new TowerFloor(28, 0, 1, ToyKind.Belt, 0),
                new TowerFloor(50, 0, 0, ToyKind.Sofa, 1),
                new TowerFloor(23, 0, 1, ToyKind.Sofa, 1),
                new TowerFloor(8, 0, 1, ToyKind.Fan, 0),
                new TowerFloor(3, 0, 0, ToyKind.Fan, 1),
                new TowerFloor(12, 0, 0, ToyKind.Fan, 0),
                new TowerFloor(16, 1, 0, ToyKind.Belt, 1),
                new TowerFloor(38, 0, 1, ToyKind.Belt, 0)
            };
            var places = new[] {
                new TowerPlace(0, 0), new TowerPlace(1, 2), new TowerPlace(2, 4), new TowerPlace(3, 6)
            };
            return new Shift("explore", "ABCD", "K", 1, Roster.TowerRevision, true, "explore",
                new TowerPlan(floors, places, 0, true), true);
        }

        // Unranked 4-player 28F Sky-Atrium interactive 3D pre-game Lobby Playground.
        public static Shift LobbyPlayground(int players = 4)
        {
            int p = Math.Max(1, Math.Min(4, players));
            var floors = new[] {
                new TowerFloor(28, 0, 1, ToyKind.Belt, 0),
                new TowerFloor(3, 0, 0, ToyKind.Fan, 1),
                new TowerFloor(16, 1, 0, ToyKind.Belt, 1),
                new TowerFloor(38, 0, 1, ToyKind.Belt, 0)
            };
            var places = new List<TowerPlace> {
                new TowerPlace(0, 0), new TowerPlace(1, 2), new TowerPlace(2, 3), new TowerPlace(3, 4)
            };
            for (int extra = 4; extra < Quota.For(p).Total; ++extra)
                places.Add(new TowerPlace(extra - 4, 5));
            return new Shift("lobby", "ABCD", "K", p, Roster.TowerRevision, true, "lobby",
                new TowerPlan(floors, places.ToArray(), 0, false), true);
        }

        // 0.98 Friday Escape 5-Stage Story Campaign (Stages 1..5, works solo or 1-4p co-op).
        // Each stage starts on its signature biome & Boss and culminates in Stage 5 Rooftop CEO Finale.
        public static Shift Campaign(int stage, int players = 1)
        {
            int s = Math.Max(1, Math.Min(5, stage));
            int p = Math.Max(1, Math.Min(4, players));
            TowerFloor[] floors;
            string hazard;
            switch (s)
            {
                case 1: // Logistics Basement: B2 Warehouse + B1 Parking + 03F Canteen + 08F Returns
                    floors = new[] {
                        new TowerFloor(2, 0, 0, ToyKind.Sofa, 0),
                        new TowerFloor(1, 0, 1, ToyKind.Fan, 0),
                        new TowerFloor(3, 0, 0, ToyKind.Fan, 1),
                        new TowerFloor(8, 1, 0, ToyKind.Sofa, 1)
                    };
                    hazard = "W";
                    break;
                case 2: // Pantry & Supply: 03F Canteen + 08F Returns + 12F Nap + 16F Conference
                    floors = new[] {
                        new TowerFloor(3, 1, 0, ToyKind.Sofa, 0),
                        new TowerFloor(8, 0, 1, ToyKind.Fan, 0),
                        new TowerFloor(12, 0, 0, ToyKind.Belt, 1),
                        new TowerFloor(16, 1, 0, ToyKind.Belt, 0)
                    };
                    hazard = "M";
                    break;
                case 3: // Media & Boardroom: 23F Live Studio + 16F Conference + 28F Atrium + 38F Garden
                    floors = new[] {
                        new TowerFloor(23, 0, 1, ToyKind.Sofa, 1),
                        new TowerFloor(16, 0, 0, ToyKind.Belt, 1),
                        new TowerFloor(28, 0, 1, ToyKind.Belt, 0),
                        new TowerFloor(38, 1, 0, ToyKind.Sofa, 0)
                    };
                    hazard = "T";
                    break;
                case 4: // Sky Atrium Audit: 28F Atrium + 38F Garden + B2 Warehouse + 50F Helipad
                    floors = new[] {
                        new TowerFloor(28, 1, 0, ToyKind.Fan, 0),
                        new TowerFloor(38, 0, 1, ToyKind.Belt, 1),
                        new TowerFloor(2, 1, 0, ToyKind.Fan, 1),
                        new TowerFloor(50, 0, 1, ToyKind.Sofa, 0)
                    };
                    hazard = "W";
                    break;
                default: // Stage 5 Finale: 50F Rooftop CEO Mech + 28F Atrium + 38F Garden + B1 Parking
                    floors = new[] {
                        new TowerFloor(50, 0, 0, ToyKind.Sofa, 1),
                        new TowerFloor(28, 0, 1, ToyKind.Belt, 0),
                        new TowerFloor(38, 0, 0, ToyKind.Belt, 1),
                        new TowerFloor(1, 1, 0, ToyKind.Fan, 0)
                    };
                    hazard = "T";
                    break;
            }
            var places = new List<TowerPlace> {
                new TowerPlace(0, 0), new TowerPlace(1, 2), new TowerPlace(2, 3), new TowerPlace(3, 4)
            };
            for (int extra = 4; extra < Quota.For(p).Total; ++extra)
                places.Add(new TowerPlace(extra - 4, 5));
            return new Shift(hazard + "ABCD", "ABCD", "K", p, Roster.TowerRevision, true, "campaign-" + s,
                new TowerPlan(floors, places.ToArray(), 0, false), false, s);
        }

        // Single-floor Vertical Slice ("Extraction Slice"): 6 living coworkers on 16F,
        // Quota 5/6, 240s, patrolling vision-cone Boss, and auto-cycling Green Elevator doors.
        public static Shift VerticalSlice()
        {
            var floors = new[] {
                new TowerFloor(16, 0, 0, ToyKind.Belt, 0),
                new TowerFloor(28, 0, 1, ToyKind.Belt, 0),
                new TowerFloor(8, 0, 1, ToyKind.Fan, 0),
                new TowerFloor(12, 0, 0, ToyKind.Fan, 1)
            };
            var places = new[] {
                new TowerPlace(0, 0), new TowerPlace(0, 1), new TowerPlace(0, 2),
                new TowerPlace(0, 3), new TowerPlace(0, 4), new TowerPlace(0, 5)
            };
            return new Shift("slice", "ABCDE", "K", 1, Roster.TowerRevision, true, "slice",
                new TowerPlan(floors, places, 0, false, true), false, 0, true, Quota.Custom(6, 5, 240));
        }

        public TowerPlan(TowerFloor[] floors, TowerPlace[] places) : this(floors, places, 0, false, false) {}

        private TowerPlan(TowerFloor[] floors, TowerPlace[] places, int firstDesk, bool allowExpanded, bool singleFloor = false)
        {
            int maxFloors = allowExpanded ? TowerFloor.Numbers.Count : 4;
            if (floors == null || floors.Length < 4 || floors.Length > maxFloors || (!allowExpanded && floors.Length != 4))
                throw new ArgumentException("Expected four floors", "floors");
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
            }
            if (singleFloor)
            {
                var used = new bool[7];
                for (int i = 0; i < Places.Count; ++i)
                {
                    if (Places[i].Floor != 0 || used[Places[i].Station])
                        throw new ArgumentException("Expected distinct floor-0 stations", "places");
                    used[Places[i].Station] = true;
                }
                return;
            }
            for (int i = 0; i < 4; ++i)
                if (Places[i].Floor != i || (i == 0 ? Places[i].Station != firstDesk : Places[i].Station == 0))
                    throw new ArgumentException("Expected one primary place per floor, starting nearby", "places");
            var extra = new bool[Floors.Count];
            for (int i = 4; i < Places.Count; ++i)
            {
                var p = Places[i];
                if (p.Floor >= Floors.Count || extra[p.Floor] || (p.Floor < 4 && p.Station == Places[p.Floor].Station))
                    throw new ArgumentException("Repeated extra floor or occupied station", "places");
                extra[p.Floor] = true;
            }
        }
    }
}
