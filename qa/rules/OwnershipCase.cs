namespace OffDuty.Rules.Tests
{
    internal static class OwnershipCase
    {
        public static void Run()
        {
            FirstGrabKeepsThePassenger();
            EachPlayerCanHoldOnlyOneTarget();
            OnlyOnePlayerCanSteer();
            GrabRejectsUnknownTargetsAndInvalidSlots();
            DisconnectReleasesOnlyThatHand();
            SeatingMovesThePassengerOutOfTheHand();
            FullSeatsPreserveAllOwners();
            CannotSeatTheHandleOrAnEmptyHand();
            UnloadingRequiresFifteenConsecutiveSlowSteps();
            OnePlayerTakesEachPassengerWhileDriverKeepsSteering();
            ExitLockAndBusyHandsBlockUnloading();
            SoloDriverCanReleaseAndTake();
            AutomaticDetachBypassesManualUnloadingRules();
            AutomaticDetachFreesTheHoldingPlayer();
        }

        private static void FirstGrabKeepsThePassenger()
        {
            var state = new Ownership(new[] { "A", "B" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(false, state.Grab(1, "A"));
            Check.Eq("A", state.Held(0));
            Check.Eq(null, state.Held(1));
        }

        private static void EachPlayerCanHoldOnlyOneTarget()
        {
            var state = new Ownership(new[] { "A", "B" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(false, state.Grab(0, "B"));
            Check.Eq(false, state.Grab(0, "cart"));
            Check.Eq("A", state.Held(0));
            Check.Eq(true, state.Grab(1, "cart"));
            Check.Eq(false, state.Grab(1, "B"));
            Check.Eq("cart", state.Held(1));
        }

        private static void OnlyOnePlayerCanSteer()
        {
            var state = new Ownership(new[] { "A" });
            Check.Eq(true, state.Grab(0, "cart"));
            Check.Eq(false, state.Grab(3, "cart"));
            Check.Eq("cart", state.Held(0));
            Check.Eq(null, state.Held(3));
        }

        private static void GrabRejectsUnknownTargetsAndInvalidSlots()
        {
            var state = new Ownership(new[] { "A", "N3" });
            Check.Eq(false, state.Grab(0, null));
            Check.Eq(false, state.Grab(0, ""));
            Check.Eq(false, state.Grab(0, "a"));
            Check.Eq(false, state.Grab(0, "B"));
            Check.Eq(false, state.Grab(-1, "A"));
            Check.Eq(false, state.Grab(4, "cart"));
            Check.Eq(true, state.Grab(3, "N3"));
            Check.Eq("N3", state.Held(3));
        }

        private static void DisconnectReleasesOnlyThatHand()
        {
            var state = new Ownership(new[] { "A" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(true, state.Grab(1, "cart"));
            state.Release(1);
            Check.Eq(null, state.Held(1));
            Check.Eq("A", state.Held(0));
            Check.Eq(true, state.Grab(3, "cart"));
            state.Release(0);
            Check.Eq(true, state.Grab(2, "A"));
            Check.Eq("cart", state.Held(3));
        }

        private static void SeatingMovesThePassengerOutOfTheHand()
        {
            var state = new Ownership(new[] { "A" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(false, state.Seat(0, -1));
            Check.Eq(false, state.Seat(0, 2));
            Check.Eq(true, state.Seat(0, 0));
            Check.Eq(null, state.Held(0));
            Check.Eq("A", state.Occupant(0));
            Check.Eq(false, state.Grab(1, "A"));
            state.Release(0);
            Check.Eq("A", state.Occupant(0));
        }

        private static Ownership LoadedCart()
        {
            var state = new Ownership(new[] { "A", "B", "C" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(true, state.Seat(0, 0));
            Check.Eq(true, state.Grab(1, "B"));
            Check.Eq(true, state.Seat(1, 1));
            return state;
        }

        private static void FullSeatsPreserveAllOwners()
        {
            var state = LoadedCart();
            Check.Eq(true, state.Grab(2, "C"));
            Check.Eq(false, state.Seat(2, 0));
            Check.Eq(false, state.Seat(2, 1));
            Check.Eq("A", state.Occupant(0));
            Check.Eq("B", state.Occupant(1));
            Check.Eq("C", state.Held(2));
        }

        private static void CannotSeatTheHandleOrAnEmptyHand()
        {
            var state = new Ownership(new[] { "A" });
            Check.Eq(false, state.Seat(0, 0));
            Check.Eq(true, state.Grab(1, "cart"));
            Check.Eq(false, state.Seat(1, 1));
            Check.Eq(null, state.Occupant(0));
            Check.Eq(null, state.Occupant(1));
            Check.Eq("cart", state.Held(1));
        }

        private static void AdvanceCart(Ownership state, int steps, double speed)
        {
            for (int i = 0; i < steps; i++) state.UpdateCart(speed);
        }

        private static void UnloadingRequiresFifteenConsecutiveSlowSteps()
        {
            foreach (double speed in new[] { 0.65, -0.65, 2.0, -2.0, double.NaN })
            {
                var state = LoadedCart();
                Check.Eq(false, state.Take(0, 0, false));
                AdvanceCart(state, 15, 0.0);
                state.UpdateCart(speed);
                Check.Eq(false, state.Take(0, 0, false), "speed " + speed);
                AdvanceCart(state, 14, 0.64);
                Check.Eq(false, state.Take(0, 0, false), "14 steps after " + speed);
                Check.Eq("A", state.Occupant(0));
                Check.Eq(null, state.Held(0));
                state.UpdateCart(-0.64);
                Check.Eq(true, state.Take(0, 0, false), "15 steps after " + speed);
                Check.Eq("A", state.Held(0));
                Check.Eq(null, state.Occupant(0));
            }
        }

        private static void OnePlayerTakesEachPassengerWhileDriverKeepsSteering()
        {
            var state = LoadedCart();
            Check.Eq(true, state.Grab(3, "cart"));
            AdvanceCart(state, 15, 0.64);
            Check.Eq(true, state.Take(0, 1, false));
            Check.Eq(false, state.Take(1, 1, false));
            Check.Eq(false, state.Grab(2, "B"));
            Check.Eq("B", state.Held(0));
            Check.Eq(null, state.Held(1));
            Check.Eq(null, state.Occupant(1));
            Check.Eq(true, state.Take(1, 0, false));
            Check.Eq("A", state.Held(1));
            Check.Eq(null, state.Occupant(0));
            Check.Eq("cart", state.Held(3));
        }

        private static void ExitLockAndBusyHandsBlockUnloading()
        {
            var state = LoadedCart();
            AdvanceCart(state, 20, -0.64);
            Check.Eq(true, state.Grab(0, "C"));
            Check.Eq(true, state.Grab(1, "cart"));
            Check.Eq(false, state.Take(0, 0, false));
            Check.Eq(false, state.Take(1, 0, false));
            Check.Eq(false, state.Take(2, 0, true));
            Check.Eq("C", state.Held(0));
            Check.Eq("cart", state.Held(1));
            Check.Eq(null, state.Held(2));
            Check.Eq("A", state.Occupant(0));
            Check.Eq(true, state.Take(2, 0, false));
        }

        private static void SoloDriverCanReleaseAndTake()
        {
            var state = new Ownership(new[] { "A" });
            Check.Eq(true, state.Grab(0, "A"));
            Check.Eq(true, state.Seat(0, 1));
            Check.Eq(true, state.Grab(0, "cart"));
            state.Release(0);
            AdvanceCart(state, 15, 0);
            Check.Eq(false, state.Take(0, 0, false));
            Check.Eq(false, state.Take(0, 2, false));
            Check.Eq(false, state.Take(4, 1, false));
            Check.Eq(true, state.Take(0, 1, false));
            Check.Eq("A", state.Held(0));
        }

        private static void AutomaticDetachBypassesManualUnloadingRules()
        {
            var state = LoadedCart();
            Check.Eq(true, state.Grab(2, "cart"));
            state.UpdateCart(3.0);
            Check.Eq(false, state.Take(0, 1, true));
            state.Detach("B");
            Check.Eq(null, state.Occupant(1));
            Check.Eq("A", state.Occupant(0));
            Check.Eq("cart", state.Held(2));
            Check.Eq(true, state.Grab(0, "B"));
            Check.Eq(true, state.Seat(0, 1));
        }

        private static void AutomaticDetachFreesTheHoldingPlayer()
        {
            var state = LoadedCart();
            Check.Eq(true, state.Grab(3, "C"));
            state.Detach("C");
            state.Detach("C");
            Check.Eq(null, state.Held(3));
            Check.Eq(true, state.Grab(1, "C"));
            Check.Eq("A", state.Occupant(0));
            Check.Eq("B", state.Occupant(1));
        }
    }
}
