using System;
using System.Windows.Forms;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class C2VoteCase
    {
        public static void Run()
        {
            using (var room = new C2Room(OfficeAssets.Load(), 2))
            {
                new C2Trip(room.Host, () => room.Step()).ReachPanel();
                room.Host.Key(Keys.E, true);
                room.Step(49);
                Check.That(room.State.HoldTicks == 49 && room.State.VoteRemaining == 0, "short E proposed");
                room.Host.Key(Keys.E, false);
                room.Step();
                Check.That(room.State.HoldTicks == 0, "release resets");
                room.Host.Key(Keys.E, true);
                room.Step(49);
                C1Case.Press(room.Guest, Keys.Q);
                // Q was pressed when no proposal had been displayed. A new
                // host frame may arrive before the next local input sample.
                room.Host.Advance(C2Room.Tick);
                room.Wait(() => room.Guest.Room.Frame.State.VoteRemaining == 150);
                room.Host.Key(Keys.E, false);
                Check.That(room.State.VoteRemaining == 150, "a Q before the vote must not veto an upcoming vote");
                C1Case.Press(room.Host, Keys.Q);
                room.Step(149);
                Check.That(room.State.VoteRemaining == 1, "host cannot veto or a pre-vote Q was replayed");
                // The host receives these six samples before the same step.
                // Q has no dependency on the earlier look/grab order.
                room.Guest.Advance(TimeSpan.FromMilliseconds(100));
                C1Case.Press(room.Guest, Keys.Q);
                room.Guest.Advance(C2Room.Tick);
                room.Host.Advance(C2Room.Tick);
                room.Guest.Advance(TimeSpan.Zero);
                Check.That(room.State.CooldownRemaining == 250 && !room.State.Finished,
                    "Q blocked behind earlier ordinary controls at the deadline, got " + room.State.Reason);
                room.Wait(() => room.Guest.Room.Frame.State.CooldownRemaining == 250);
                room.Step(249);
                Check.That(room.State.CooldownRemaining == 1, "cancel wait");
                room.Step();
                room.Host.Key(Keys.E, true);
                room.Step(50);
                room.Host.Key(Keys.E, false);
                Check.That(room.State.VoteRemaining == 150, "next vote never opens");
                C1Case.Press(room.Guest, Keys.Escape, Keys.Down, Keys.Enter);
                room.Step(10);
                Check.That(room.Guest.Page == GamePage.Settings && room.State.VoteRemaining == 140, "settings paused vote");
                C1Case.Press(room.Guest, Keys.Q);
                room.Step();
                Check.That(room.State.CooldownRemaining == 250 && room.Guest.Page == GamePage.Settings,
                    "visible Q in menu must continue without moving");
                C1Case.Press(room.Guest, Keys.Escape, Keys.Escape);
                room.Step(250);
                foreach (int menus in new[] { 0, 1, 2 })
                {
                    room.Host.Key(Keys.E, true);
                    room.Step(50);
                    room.Host.Key(Keys.E, false);
                    if (menus > 0) C1Case.Press(room.Guest, Keys.Escape);
                    if (menus == 2) C1Case.Press(room.Guest, Keys.Down, Keys.Enter);
                    room.Step(27);
                    Check.That(room.Guest.Room.CanCancel && room.State.VoteRemaining == 123, "unseen proposal");
                    C1Case.Press(room.Guest, Keys.Q);
                    room.Guest.Advance(TimeSpan.FromMilliseconds(9));
                    C1Case.Press(room.Guest, Keys.Escape);
                    room.Guest.Advance(TimeSpan.FromMilliseconds(11));
                    room.Host.Advance(C2Room.Tick);
                    Check.That(room.State.CooldownRemaining == 250, "menu transition erased Q from page " + menus);
                    if (room.Guest.Page == GamePage.Pause) C1Case.Press(room.Guest, Keys.Escape);
                    room.Step(250);
                }
                room.Host.Key(Keys.E, true);
                room.Step(50);
                room.Host.Key(Keys.E, false);
                C1Case.Press(room.Guest, Keys.Q);
                room.Guest.Focus(false);
                room.Guest.Focus(true);
                C1Case.Press(room.Guest, Keys.Escape);
                room.Step(150);
                C1Case.Press(room.Guest, Keys.Q);
                room.Step();
                Check.That(room.State.Reason == RoundEnd.ClockOut, "late Q cannot undo a result");
                Console.WriteLine("49 E + release, 50 E, early and host Q ignored, deadline Q, menu Q, 3 Esc transitions, focus reset");
            }
        }
    }
}
