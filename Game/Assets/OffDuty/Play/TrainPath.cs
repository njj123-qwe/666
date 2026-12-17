using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    public static class TrainPath
    {
        // elapsedTicks counts from movement, after the four-second warning.
        public static Vector3 Sample(int elapsedTicks, int chair)
        {
            return Floor16.ToWorld(TrainCourse.Sample(elapsedTicks, chair));
        }
    }
}
