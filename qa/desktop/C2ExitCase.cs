using System;
using System.Net;
using System.Windows.Forms;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class C2ExitCase
    {
        public static void Run()
        {
            var assets = OfficeAssets.Load();
            using (var room = new C2Room(assets, 2, "clean"))
            {
                var shift = room.Host.Session.Shift;
                new C2Trip(room.Host, () => room.Step()).ReachPanel();
                room.Host.Key(Keys.E, true);
                room.Step(200);
                room.Wait(() => room.Guest.Page == GamePage.Results);
                var result = room.Guest.Room.Summary;
                Check.That(result.Passed && result.Points == 400 && room.Profiles[0].History.Read(shift).HighScore == 400,
                    "clean receipt");
                C1Case.Press(room.Host, Keys.Escape);
                room.Wait(() => room.Guest.Room == null || room.Guest.Room.Closed);
                Check.That(room.Guest.Page == GamePage.Results && room.Guest.Room.Summary == result,
                    "host departing after the bell erased the guest's receipt");
                Check.That(room.Profiles[0].History.Read(shift).HighScore == 400 && room.Profiles[1].History.Read(shift) == null,
                    "lost or copied record");
                C1Case.Press(room.Guest, Keys.Enter);
                Check.That(room.Guest.Room == null && room.Guest.Page == GamePage.Lan, "regroup after closure");
            }
            using (var room = new C2Room(assets, 3, "left"))
            {
                var host = room.Host;
                var guest = room.Guest;
                int port = host.Room.Port;
                host.Key(Keys.F9, true);
                C1Case.Press(room.Players[2], Keys.Escape, Keys.End, Keys.Enter);
                room.Step(61);
                host.Key(Keys.F9, false);
                Check.That(host.Playing && room.State.ExtraTicks == 1250, "shortcut held before anyone left");
                host.Key(Keys.F9, true);
                room.Step(32);
                Check.That(host.Playing, "accidental tap ended everyone's shift");
                host.Focus(false);
                room.Step(30);
                host.Focus(true);
                C1Case.Press(host, Keys.Escape);
                room.Step(2);
                Check.That(host.Playing, "focus loss did not cancel F9 hold");
                using (var late = new GameFlow(new Deck(assets.Roster, 3), new Play.PlayerProfile(null),
                    new GameMixer(assets), assets.Csv))
                {
                    Check.That(late.Join(IPAddress.Loopback, port), "rejoin setup");
                    C1Case.Wait(host, late, () => late.Room == null);
                    Check.That(late.Page == GamePage.Join && late.Notice.Contains("出发"), "rejoin during live play");
                }
                var sim = room.Sim;
                host.Key(Keys.F9, true);
                room.Step(50);
                room.Wait(() => guest.Room == null);
                Check.That(host.Page == GamePage.Door && guest.Page == GamePage.Door &&
                    guest.Notice.Contains("关闭") && sim.Current.Reason == RoundEnd.HostLeft && !sim.Current.Recordable,
                    "explicit disband");
            }
        }
    }
}
