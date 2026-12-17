using System;

namespace OffDuty.Rules
{
    public struct Slip
    {
        public readonly bool Warn;
        public readonly string DroppedId, SavedId;

        internal Slip(bool warn, string dropped = null, string saved = null)
        {
            Warn = warn;
            DroppedId = dropped;
            SavedId = saved;
        }
    }

    // One instance per round. Ownership alone decides who is seated.
    public sealed class CartRisk
    {
        private const double MaxSpeed = 5.2;
        private const int GraceTicks = 75;
        private readonly double brakeFactor;
        private readonly int slipTicks;
        private int dangerTicks, graceRemaining;
        private bool rescueUsed;
        private bool wasRightTurn;
        private string previousLeft, previousRight;

        public CartRisk(string gear)
        {
            brakeFactor = gear == "K" ? 0.75 : 1;
            slipTicks = gear == "P" ? 33 : 23;
        }

        public double StopMeters(double speed, bool yuan, bool wax)
        {
            double fraction = Math.Min(1, Math.Abs(speed) / MaxSpeed);
            double fullStop = 1.5 * (yuan ? 1.2 : 1) * (wax ? 1.5 : 1) * brakeFactor;
            return fullStop * fraction * fraction;
        }

        // Sample seats after stamps and returns, once per 0.02 s, even when empty.
        // Positive yaw (rad/s) turns right, putting the left seat on the outside.
        public Slip Step(double speed, double yawRadians, string left, string right)
        {
            bool occupied = left != null || right != null;
            double lateral = occupied ? Math.Abs(speed * yawRadians) : 0;
            bool warn = lateral > 5;
            if (graceRemaining > 0)
            {
                --graceRemaining;
                return new Slip(warn);
            }

            bool rightTurn = yawRadians > 0;
            if (rightTurn != wasRightTurn || left != previousLeft || right != previousRight)
                dangerTicks = 0;
            wasRightTurn = rightTurn;
            previousLeft = left;
            previousRight = right;
            dangerTicks = lateral > 7 ? dangerTicks + 1 : 0;
            if (dangerTicks < slipTicks) return new Slip(warn);

            dangerTicks = 0;
            graceRemaining = GraceTicks;
            string rider = rightTurn ? left ?? right : right ?? left;
            if (!rescueUsed && rider != "E" && (left == "E" || right == "E"))
            {
                rescueUsed = true;
                return new Slip(true, saved: rider);
            }
            return new Slip(true, dropped: rider);
        }
    }
}
