using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;
using OffDuty.Net;

namespace OffDuty.Play.Tests
{
    internal static partial class ShowdownCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));

        internal static void Run()
        {
            LootAndBlindSpots();
            EchoesAndRewards();
            RunKit();
            Pranks();
            RunRooms();
            RunChase();
            RunWire();
            RunCollection();
        }

        private static void LootAndBlindSpots()
        {
            var deck = Deck.ForTower(Shifts, 408);
            int arms = 0, wear = 0, tools = 0;
            for (int i = 0; i < 192; ++i)
            {
                var shift = deck.Draw(i % 4 + 1);
                var play = OfficeSimulation.Open(shift, i + 1);
                var other = OfficeSimulation.Open(deck.Restore(shift.Ticket), i + 1);
                var room = play.Effects.Showdown.Floor(0);
                Check.Eq(other.Effects.Showdown.Floor(0).Weapon, room.Weapon);
                Check.Eq(other.Effects.Showdown.Floor(0).Item, room.Item);
                arms |= 1 << (int)room.Weapon;
                wear |= 1 << (int)room.Wear;
                tools |= 1 << (int)room.Item;
                Check.Eq(0, room.DoorTick);
                int open=StampBook.OnFloor(room,0);
                Check.Eq(0,open & ((1 << (3+(int)room.Wear)) | (1 << (6+(int)room.Spare)) |
                    (1 << (17+StampBook.Department(room.Number))) | (1 << StampBook.Boss)),
                    "Gleam on the map should never reveal a closed archive");
                Check.Eq(0,StampBook.OnFloor(room,open));
                var discovered=room;
                discovered.DoorTick=1;
                int extra=StampBook.OnFloor(discovered,open);
                Check.Eq(StampBook.Department(room.Number)>=0?3:2,StampBook.Size(extra));
                Check.Eq(0,StampBook.OnFloor(play.Effects.Showdown.Floor(3),0));
                Check.Eq(0, play.Effects.Showdown.Floor(2).Number);
                Check.Eq(Weapon.Paper, play.Effects.Showdown.Kit(0).Weapon);
                Check.Eq(0, play.Effects.Showdown.ShotCount);
                var bytes = ViewWire.Write(new RoomFrame(play), new int[4]);
                var frame = ViewWire.Read(bytes.Skip(3).ToArray(), null);
                Check.Eq(true, frame != null);
                Check.Eq(0, frame.Effects.Showdown.Floor(1).Number);
                Check.Eq(room.Weapon, frame.Effects.Showdown.Floor(0).Weapon);
                Check.Eq(room.Item, frame.Effects.Showdown.Floor(0).Item);
            }
            Check.Eq(14, arms);
            Check.Eq(14, wear);
            Check.Eq(30, tools);
        }

        private static void EchoesAndRewards()
        {
            var play = OfficeSimulation.Open(Deck.ForTower(Shifts, 5).Draw(1), 8);
            var old = play.Effects.Showdown;
            play.Tick(new[] { new PlayerIntent(8, 0, 1) { SlidePressed = true } });
            Check.Eq(0, old.ShotCount);
            Check.Eq(1, play.Effects.Showdown.ShotCount);
            Check.Eq(1, play.Effects.Showdown.Kit(0).FiredAt);
            for (int i = 2; i < 72; ++i)
                play.Tick(new[] { new PlayerIntent(8, 0, i) { SlidePressed = true } });
            Check.Eq(1, play.Effects.Showdown.Kit(0).FiredAt, "one click is one shot");
            play.Tick(new[] { new PlayerIntent(8, 0, 72) });
            play.Tick(new[] { new PlayerIntent(8, 0, 73) { SlidePressed = true } });
            Check.Eq(73, play.Effects.Showdown.Kit(0).FiredAt);
        }
    }
}
