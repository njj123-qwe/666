using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    // Shared by the source suite and the independent installed-player probes.
    internal static partial class C1Case
    {
        internal static void Press(GameFlow game, params Keys[] keys)
        {
            foreach (var key in keys)
            {
                game.Key(key,true);
                game.Key(key,false);
            }
        }
    }
}
