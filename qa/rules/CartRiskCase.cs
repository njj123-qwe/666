using System;

namespace OffDuty.Rules.Tests
{
    internal static class CartRiskCase
    {
        public static void Run()
        {
            BrakeFactorsCombineOnlyWhenPresent();
            BrakingScalesWithSpeedSquaredUpToTheSpeedLimit();
            WarningBeginsAboveFiveAndSevenIsStillSafe();
            OutsidePassengerSlipsOnTheGearDeadline();
            AnEmptyOutsideSeatExposesTheOtherPassenger();
            ReturningToSevenRestartsTheCountdown();
            EmptyCartDoesNotWarnOrBuildRisk();
            TurningBackRestartsEvenForTheSamePassenger();
            EitherSeatChangingRestartsTheCountdown();
            ReverseSpeedStillUsesTheSignOfTheTurn();
            DropProtectsRemainingPassengerForExactlySeventyFiveSteps();
            RescueProtectsBothSeatsButCannotRepeat();
            FallingHerselfDoesNotSpendTheRescue();
            RemovingAndReseatingYeDoesNotRefreshHerRescue();
        }

        private static void Near(double expected, double actual)
        {
            Check.Eq(true, Math.Abs(expected - actual) <= 0.001,
                "braking metres expected " + expected + ", got " + actual);
        }

        private static void BrakeFactorsCombineOnlyWhenPresent()
        {
            var pad = new CartRisk("P");
            Near(1.5, pad.StopMeters(5.2, false, false));
            Near(1.8, pad.StopMeters(5.2, true, false));
            Near(2.25, pad.StopMeters(5.2, false, true));
            Near(2.7, pad.StopMeters(5.2, true, true));
            var brake = new CartRisk("K");
            Near(1.125, brake.StopMeters(5.2, false, false));
            Near(2.025, brake.StopMeters(5.2, true, true));
        }

        private static void BrakingScalesWithSpeedSquaredUpToTheSpeedLimit()
        {
            var cart = new CartRisk("P");
            Near(0, cart.StopMeters(0, true, true));
            Near(0.375, cart.StopMeters(2.6, false, false));
            Near(0.675, cart.StopMeters(-2.6, true, true));
            Near(2.7, cart.StopMeters(6, true, true));
        }

        private static void NoSlip(Slip result, int step)
        {
            Check.Eq(null, result.DroppedId, "unexpected drop at step " + step);
            Check.Eq(null, result.SavedId, "unexpected rescue at step " + step);
        }

        private static void WarningBeginsAboveFiveAndSevenIsStillSafe()
        {
            var cart = new CartRisk("K");
            Check.Eq(false, cart.Step(4, 1.25, "A", null).Warn);
            Check.Eq(true, cart.Step(4, -1.26, "A", null).Warn);
            for (int step = 1; step <= 30; ++step)
            {
                var warning = cart.Step(4, 1.75, "A", null);
                Check.Eq(true, warning.Warn);
                NoSlip(warning, step);
            }
        }

        private static Slip TurnUntil(CartRisk cart, int lastStep, double yaw, string left, string right)
        {
            for (int step = 1; step < lastStep; ++step)
                NoSlip(cart.Step(4, yaw, left, right), step);
            return cart.Step(4, yaw, left, right);
        }

        private static void Dropped(string id, Slip result)
        {
            Check.Eq(id, result.DroppedId);
            Check.Eq(null, result.SavedId);
        }

        private static void OutsidePassengerSlipsOnTheGearDeadline()
        {
            Dropped("A", TurnUntil(new CartRisk("K"), 23, 1.751, "A", "B"));
            Shift practice = new Deck(Roster.LoadOrPractice(null), 7).Draw(1);
            Dropped("B", TurnUntil(new CartRisk(practice.Gear), 33, -2, "A", "B"));
        }

        private static void AnEmptyOutsideSeatExposesTheOtherPassenger()
        {
            Dropped("N1", TurnUntil(new CartRisk("K"), 23, -2, "N1", null));
            Dropped("C", TurnUntil(new CartRisk("K"), 23, 2, null, "C"));
        }

        private static void ReturningToSevenRestartsTheCountdown()
        {
            var cart = new CartRisk("K");
            NoSlip(TurnUntil(cart, 22, 2, "A", "B"), 22);
            NoSlip(cart.Step(4, 1.75, "A", "B"), 23);
            Dropped("A", TurnUntil(cart, 23, 2, "A", "B"));
        }

        private static void EmptyCartDoesNotWarnOrBuildRisk()
        {
            var cart = new CartRisk("K");
            for (int step = 1; step <= 40; ++step)
            {
                var empty = cart.Step(4, 2, null, null);
                Check.Eq(false, empty.Warn);
                NoSlip(empty, step);
            }
            Dropped("A", TurnUntil(cart, 23, 2, "A", null));
        }

        private static void TurningBackRestartsEvenForTheSamePassenger()
        {
            var cart = new CartRisk("K");
            NoSlip(TurnUntil(cart, 22, 2, "A", null), 22);
            Dropped("A", TurnUntil(cart, 23, -2, "A", null));
        }

        private static void EitherSeatChangingRestartsTheCountdown()
        {
            var cart = new CartRisk("K");
            NoSlip(TurnUntil(cart, 22, 2, "A", "B"), 22);
            NoSlip(TurnUntil(cart, 22, 2, "C", "B"), 22);
            Dropped("C", TurnUntil(cart, 23, 2, "C", null));
        }

        private static void ReverseSpeedStillUsesTheSignOfTheTurn()
        {
            var cart = new CartRisk("K");
            for (int step = 1; step <= 22; ++step)
                NoSlip(cart.Step(-2, 4, "A", "N2"), step);
            Dropped("A", cart.Step(-2, 4, "A", "N2"));
        }

        private static void Saved(string id, Slip result)
        {
            Check.Eq(id, result.SavedId);
            Check.Eq(null, result.DroppedId);
        }

        private static void DropProtectsRemainingPassengerForExactlySeventyFiveSteps()
        {
            var seats = new Ownership(new[] { "A", "B" });
            Check.Eq(true, seats.Grab(0, "A"));
            Check.Eq(true, seats.Seat(0, 0));
            Check.Eq(true, seats.Grab(0, "B"));
            Check.Eq(true, seats.Seat(0, 1));
            var cart = new CartRisk("K");
            var slip = TurnUntil(cart, 23, 2, seats.Occupant(0), seats.Occupant(1));
            Dropped("A", slip);
            seats.Detach(slip.DroppedId);
            NoSlip(TurnUntil(cart, 75, 2, seats.Occupant(0), seats.Occupant(1)), 75);
            Dropped("B", TurnUntil(cart, 23, 2, seats.Occupant(0), seats.Occupant(1)));
        }

        private static void RescueProtectsBothSeatsButCannotRepeat()
        {
            var cart = new CartRisk("K");
            Saved("A", TurnUntil(cart, 23, 2, "A", "E"));
            NoSlip(TurnUntil(cart, 75, 2, "A", "E"), 75);
            Dropped("A", TurnUntil(cart, 23, 2, "A", "E"));
        }

        private static void FallingHerselfDoesNotSpendTheRescue()
        {
            var cart = new CartRisk("K");
            Dropped("E", TurnUntil(cart, 23, -2, "A", "E"));
            NoSlip(TurnUntil(cart, 75, 2, "A", null), 75);
            Saved("A", TurnUntil(cart, 23, 2, "A", "E"));
        }

        private static void RemovingAndReseatingYeDoesNotRefreshHerRescue()
        {
            var cart = new CartRisk("P");
            Saved("C", TurnUntil(cart, 33, -2, "E", "C"));
            NoSlip(TurnUntil(cart, 75, -2, null, null), 75);
            Dropped("N1", TurnUntil(cart, 33, -2, "E", "N1"));
        }
    }
}
