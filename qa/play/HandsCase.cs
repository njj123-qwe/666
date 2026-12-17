using System;
using System.IO;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class HandsCase
    {
        public static void Run()
        {
            LocalGripAndPalmsFitInTheLowerFifthAtEveryFov();
            KitDeckAndRemoteGripKeepTheirAuthoredHeight();
        }

        private static void LocalGripAndPalmsFitInTheLowerFifthAtEveryFov()
        {
            var r = new Route();
            r.Drive();
            var eye = r.Player;
            double distance = eye.Position.DistanceTo(r.Sim.Cart.Handle);
            Route.Near(.515, distance);
            Route.Near(-.1, eye.Pitch);
            foreach (double aspect in new[] { 4.0 / 3, 16.0 / 9, 21.0 / 9 })
            foreach (int degrees in new[] { 75, 85, 105 })
            {
                double height = HandProjection.GripHeight(degrees, aspect);
                double half = Math.Atan(Math.Tan(degrees * Math.PI / 360) / aspect);
                double angle = Math.Atan2(height - 1.55, distance) - eye.Pitch;
                double y = .5 - .5 * Math.Tan(angle) / Math.Tan(half);
                Check.Eq(true, y > .8 && y < .93, "grip out of frame at " + degrees + " / " + aspect + ": " + y);
                double top = Math.Atan2(height + .082 - 1.55, distance) - eye.Pitch;
                Check.Eq(true, top < -half * .20, "palm blocks the view ahead");
                if (degrees == 85 && Math.Abs(aspect - 16.0 / 9) < .001)
                    Console.WriteLine("85 deg 16:9 grip {0:F3}m projects to {1:P1} of screen height", height, y);
            }
        }

        private static void KitDeckAndRemoteGripKeepTheirAuthoredHeight()
        {
            const string model = "../../Game/Assets/OffDuty/Art/Models/PR_Cart";
            var kit = KitMesh.Parse(File.ReadAllText(model + ".obj"), File.ReadAllText(model + ".mtl"));
            double height = HandProjection.GripHeight(85, 16.0 / 9);
            bool center = false;
            foreach (var part in kit.Parts)
            foreach (int index in part.Indices)
            {
                double y = kit.Vertices[index].Y;
                Route.Near(y, HandProjection.RailY(y, 1.038), "unmodified kit");
                double changed = HandProjection.RailY(y, height);
                if (part.Name.StartsWith("bar_") || part.Name.StartsWith("grip_"))
                {
                    Route.Near(y - 1.038, changed - height, "same shaft radius");
                    center = true;
                }
                else if (!part.Name.StartsWith("cap_") && !part.Name.StartsWith("band_") &&
                    !part.Name.StartsWith("rail_"))
                    Route.Near(y, changed, "deck, wheel or housing moved");
            }
            Check.Eq(true, center);
        }
    }
}
