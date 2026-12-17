using System;

namespace OffDuty.Play
{
    // A view-model adjustment only. Keep the driver's hands on the same
    // mesh and let the bar leave the screen naturally as the player looks up.
    public static class HandProjection
    {
        public const double OriginalHeight = 1.038;

        public static double GripHeight(int horizontalFov, double aspect)
        {
            if (!(aspect > 0) || horizontalFov < 75 || horizontalFov > 105) return OriginalHeight;
            double vertical = Math.Tan(horizontalFov * Math.PI / 360) / Math.Max(1, aspect);
            double distance = CartBody.TrailOffset - CartBody.HandleOffset;
            // At the normal -0.10 rad pitch, put the bar at 90% screen height.
            double below = distance * Math.Tan(.10 + Math.Atan(.8 * vertical));
            return Math.Max(OriginalHeight, 1.55 - below);
        }

        public static double RailY(double y, double height)
        {
            // Only the two uprights cross this interval in PR_Cart. The
            // sockets end at .349 m and the bands begin above .85 m.
            double amount = Math.Max(0, Math.Min(1, (y - .35) / .5));
            return y + amount * (height - OriginalHeight);
        }
    }
}
