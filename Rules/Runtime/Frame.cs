using System.Collections.Generic;

namespace OffDuty.Rules
{
    // Index in Shift.Ids, shared by scene placement, drag distance and return walking.
    public struct SpawnPoint
    {
        private static readonly SpawnPoint[] Slots = {
            new SpawnPoint(10, 12), new SpawnPoint(4, 4), new SpawnPoint(19.7, 10),
            new SpawnPoint(20.7, 3.8), new SpawnPoint(4, 10), new SpawnPoint(8, 13.8),
            new SpawnPoint(20, 8.9)
        };
        public readonly double X, Y;
        public readonly int Floor;

        public SpawnPoint(double x, double y, int floor = 0) { X = x; Y = y; Floor = floor; }

        public static SpawnPoint At(int index) { return Slots[index]; }
    }

    public enum HandAction { None, Grab, Release, Seat, Take, Slide }

    // Physics validates reach and line of sight. Take names both the passenger
    // and seat so that a late command cannot take the wrong passenger.
    public struct RoundInput
    {
        public const string Train = "train";
        public readonly int Slot, Seat;
        public readonly HandAction Hand;
        public readonly string Target;
        public bool UseHeld, AtPanel, Cancel;
        // A visible phone's passenger ID or Train when in range of the lead chair.
        public string InteractWith;

        public RoundInput(int slot, HandAction hand = HandAction.None, string target = null, int seat = -1)
        {
            Slot = slot;
            Hand = hand;
            Target = target;
            Seat = seat;
            UseHeld = AtPanel = Cancel = false;
            InteractWith = null;
        }

        internal RoundInput WithoutHand()
        {
            return new RoundInput(Slot) { UseHeld = UseHeld, InteractWith = InteractWith,
                AtPanel = AtPanel, Cancel = Cancel };
        }

        // A slot may supply hand and E separately. Choose at most one hand
        // command, without letting a later duplicate erase an interaction.
        internal RoundInput Merge(RoundInput other)
        {
            int order = string.CompareOrdinal(other.Target, Target);
            bool earlier = order < 0 || (order == 0 &&
                (other.Hand < Hand || other.Hand == Hand && other.Seat < Seat));
            // Only a valid holder's slide reaches Merge. It replaces a simultaneous
            // ordinary release, including a release aimed at an empty cart seat.
            if ((other.Hand == HandAction.Slide) != (Hand == HandAction.Slide))
                earlier = other.Hand == HandAction.Slide;
            var result = other.Hand != HandAction.None && (Hand == HandAction.None || earlier) ? other : this;
            result.UseHeld = UseHeld || other.UseHeld;
            result.AtPanel = (AtPanel && UseHeld) || (other.AtPanel && other.UseHeld);
            result.Cancel = Cancel || other.Cancel;
            string target = UseHeld ? InteractWith : null;
            if (other.UseHeld && !string.IsNullOrEmpty(other.InteractWith) &&
                (string.IsNullOrEmpty(target) || string.CompareOrdinal(other.InteractWith, target) < 0))
                target = other.InteractWith;
            result.InteractWith = target;
            return result;
        }
    }

    // One authority sample after physics. Map coordinates are in metres, speeds in m/s.
    public struct PassengerSample
    {
        public readonly string Id;
        public readonly double X, Y, Speed;
        public readonly int Floor;
        // Mark every displacement caused by collision, reset or other external motion.
        // Later stationary samples do not need this flag, even after a release.
        public readonly bool ExternalMotion;
        // The same inclusive lift bounds and strict speed gate used by scoring.
        public bool InExit { get { return ExitMeter.InExit(this); } }

        public PassengerSample(string id, double x, double y, double speed, bool externalMotion = false, int floor = 0)
        {
            Id = id;
            X = x;
            Y = y;
            Speed = speed;
            ExternalMotion = externalMotion;
            Floor = floor;
        }
    }

    // The host may reuse its lists after Step. No input collections escape to the HUD.
    public sealed class Frame
    {
        public readonly long RoundId;
        public readonly int Tick;
        public readonly List<PassengerSample> Passengers = new List<PassengerSample>(7);
        public readonly List<RoundInput> Inputs = new List<RoundInput>(4);
        public readonly List<int> Disconnected = new List<int>();
        public double CartSpeed, YawRadians;
        // Optional authority data for a building with local coordinates on each floor.
        public int[] PlayerFloors;
        public int CartFloor;
        public bool CartRiding;
        // When true (e.g. Vertical Slice auto-cycling elevator doors shut), stamping is paused.
        public bool ExitClosed;

        public Frame(long roundId, int tick)
        {
            RoundId = roundId;
            Tick = tick;
        }
    }
}
