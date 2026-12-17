using System;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4RideCase
    {
        public static void Run()
        {
            var assets=OfficeAssets.Load();
            foreach(bool tap in new[]{false,true})
            {
                var game=W4InputCase.Make(assets,tap?"tap":"press");
                if(tap)
                {
                    W4InputCase.Press(game,Keys.Down);
                    W4InputCase.Press(game,Keys.Down);
                    W4InputCase.Press(game,Keys.Enter);
                    for(int i=0;i<6;i++) 
                    {
                        if(i==2 || i==5) W4InputCase.Press(game,Keys.Space);
                        W4InputCase.Press(game,Keys.Down);
                    }
                    W4InputCase.Press(game,Keys.Escape);
                    W4InputCase.Press(game,Keys.Up);
                    W4InputCase.Press(game,Keys.Up);
                }
                Check.That(game.Settings.TapMode==tap && game.Settings.Muted==tap,"Missed control mode");
                W4InputCase.Press(game,Keys.Enter);
                foreach(var hazard in new[]{"M","T","W"})
                {
                    Check.That(game.Session.Shift.Hazard==hazard,"Unexpected draw");
                    new W4Ride(game,delegate{}).Play();
                    if(hazard=="W") break;
                    W4InputCase.Press(game,Keys.Enter);
                    W4InputCase.Wait(game,15);
                }
            }
        }
    }
}
