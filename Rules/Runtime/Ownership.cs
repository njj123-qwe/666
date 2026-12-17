using System;
using System.Collections.Generic;

namespace OffDuty.Rules
{
    // The host applies requests serially in step and player-slot order.
    public sealed class Ownership
    {
        private const string Cart = "cart";
        private const double UnloadSpeedLimit = 0.65;
        private const int RequiredSlowSteps = 15;
        private readonly HashSet<string> passengers;
        private readonly string[] hands = new string[4];
        private readonly string[] seats = new string[2];
        private int slowSteps;
        public bool CanUnload { get { return slowSteps >= RequiredSlowSteps; } }

        public Ownership(string[] ids)
        {
            passengers = new HashSet<string>(ids, StringComparer.Ordinal);
        }

        public string Held(int slot)
        {
            return ValidSlot(slot) ? hands[slot] : null;
        }

        public string Occupant(int seat)
        {
            return ValidSeat(seat) ? seats[seat] : null;
        }

        public bool Grab(int slot, string target)
        {
            if (!ValidSlot(slot) || hands[slot] != null) return false;
            if (target != Cart && !passengers.Contains(target)) return false;
            if (Array.IndexOf(hands, target) >= 0 || Array.IndexOf(seats, target) >= 0) return false;
            hands[slot] = target;
            return true;
        }

        public void Release(int slot)
        {
            if (ValidSlot(slot)) hands[slot] = null;
        }

        internal bool CanSlide(int slot, string target)
        {
            return passengers.Contains(target) && Held(slot) == target;
        }

        // Delivery, return and slipping remove a passenger regardless of cart speed.
        public void Detach(string id)
        {
            if (!passengers.Contains(id)) return;
            int slot = Array.IndexOf(hands, id);
            if (slot >= 0) hands[slot] = null;
            int seat = Array.IndexOf(seats, id);
            if (seat >= 0) seats[seat] = null;
        }

        public bool Seat(int slot, int seat)
        {
            string rider = Held(slot);
            if (rider == null || rider == Cart || !ValidSeat(seat) || seats[seat] != null) return false;
            hands[slot] = null;
            seats[seat] = rider;
            return true;
        }

        // Call once per fixed step, even while the cart is empty.
        public void UpdateCart(double speed)
        {
            slowSteps = Math.Abs(speed) < UnloadSpeedLimit
                ? Math.Min(RequiredSlowSteps, slowSteps + 1)
                : 0;
        }

        public bool Take(int slot, int seat, bool exitLocked)
        {
            if (exitLocked || !CanUnload) return false;
            if (!ValidSlot(slot) || hands[slot] != null) return false;
            string rider = Occupant(seat);
            if (rider == null) return false;
            seats[seat] = null;
            hands[slot] = rider;
            return true;
        }

        private bool ValidSlot(int slot)
        {
            return slot >= 0 && slot < hands.Length;
        }

        private bool ValidSeat(int seat)
        {
            return seat >= 0 && seat < seats.Length;
        }
    }
}
