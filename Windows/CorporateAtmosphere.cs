using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal struct CorporatePing
    {
        internal bool Active;
        internal bool Urgent;
        internal int Kind;
        internal int Accent;
        internal int Age;
        internal int Duration;
        internal int KeyTick;
        internal string Sender;
        internal string Body;
        internal string Clock;
        internal string Initial;
    }

    // Purely client-side Big Tech overtime atmosphere scheduler.
    // Driven strictly by authoritative Snapshot/OfficeEffects ticks so replays,
    // LAN clients, and tests remain 100% deterministic with zero protocol overhead.
    internal static class CorporateChat
    {
        private const int PeriodicStart = 55;
        private const int PeriodicInterval = 1350; // ~27s between ambient corporate IM pings
        private const int PeriodicDuration = 260;  // ~5.2s visible
        private const int PeriodicKinds = 8;

        internal static CorporatePing Evaluate(Snapshot state, OfficeEffects fx, int floor, bool explore)
        {
            var ping = new CorporatePing();
            if (state == null || fx == null || state.Finished || state.Tick < PeriodicStart) return ping;
            int floorNum = fx.Tower != null ? fx.Tower.Number(floor) : 16;
            string clock = Loc.CorporateClockShort(state.Remaining);
            BigEventKind bigEvent = fx.Showdown != null ? fx.Showdown.BigEvent : BigEventKind.None;

            // 1. Final 30 seconds: CEO Overtime Lockdown panic ping!
            if (!explore && state.Remaining <= 30 * Round.TicksPerSecond && state.Remaining > 22 * Round.TicksPerSecond)
            {
                int age = 30 * Round.TicksPerSecond - state.Remaining;
                return Make(100, true, 0xff5245, age, 8 * Round.TicksPerSecond, state.Tick - age, floorNum, bigEvent, clock, "!");
            }

            // 2. Final 60 seconds: PM Friday 17:59 "quick 5-min sync" warning!
            if (!explore && state.Remaining <= 60 * Round.TicksPerSecond && state.Remaining > 53 * Round.TicksPerSecond)
            {
                int age = 60 * Round.TicksPerSecond - state.Remaining;
                return Make(101, true, 0xff9a3c, age, 7 * Round.TicksPerSecond, state.Tick - age, floorNum, bigEvent, clock, "P");
            }

            // 3. Reactive gameplay corporate memos (PTO approved / KPI Director / Big Events).
            if (fx.Showdown != null)
            {
                var room = fx.Showdown.Floor(floor);
                if (room.Approved && room.SignedAt > 0 && state.Tick - room.SignedAt >= 0 && state.Tick - room.SignedAt < 240)
                {
                    int age = state.Tick - room.SignedAt;
                    return Make(102, false, 0x5effb8, age, 240, room.SignedAt, floorNum, bigEvent, clock, "H");
                }
                if (fx.Showdown.DirectorFloor == floor && fx.Showdown.Director.Alive && fx.Showdown.EventAt > 0 &&
                    state.Tick - fx.Showdown.EventAt >= 0 && state.Tick - fx.Showdown.EventAt < 250)
                {
                    int age = state.Tick - fx.Showdown.EventAt;
                    return Make(103, true, 0xff4d88, age, 250, fx.Showdown.EventAt, floorNum, bigEvent, clock, "K");
                }
                if (fx.Showdown.EventActive(state.Tick) && fx.Showdown.EventAt > 0 &&
                    state.Tick - fx.Showdown.EventAt >= 0 && state.Tick - fx.Showdown.EventAt < 240)
                {
                    int age = state.Tick - fx.Showdown.EventAt;
                    return Make(104, false, 0x66e8ff, age, 240, fx.Showdown.EventAt, floorNum, bigEvent, clock, "I");
                }
            }

            // 4. Periodic Friday 17:57-17:59 high-pressure domestic Fortune-500 CorpDing / 飞钉 bombardment.
            int elapsed = state.Tick - PeriodicStart;
            int cycle = elapsed / PeriodicInterval;
            int phase = elapsed % PeriodicInterval;
            if (phase < PeriodicDuration)
            {
                int kind = (cycle + Math.Abs(floorNum)) % PeriodicKinds;
                int accent = kind == 0 || kind == 1 || kind == 4 ? 0xe63939 : kind == 2 || kind == 3 || kind == 7 ? 0xf59e0b : 0x3b82f6;
                string initial = kind == 0 ? "P9" : kind == 1 ? "P0" : kind == 2 ? "行" : kind == 3 ? "HR" : kind == 4 ? "PM" : kind == 5 ? "门" : kind == 6 ? "急" : "会";
                if (Loc.IsEn)
                    initial = kind == 0 ? "P9" : kind == 1 ? "P0" : kind == 2 ? "AD" : kind == 3 ? "HR" : kind == 4 ? "PM" : kind == 5 ? "ID" : kind == 6 ? "!!" : "MT";
                int keyTick = PeriodicStart + cycle * PeriodicInterval;
                return Make(kind, kind == 1 || kind == 4, accent, phase, PeriodicDuration, keyTick, floorNum, bigEvent, clock, initial);
            }

            return ping;
        }

        private static CorporatePing Make(int kind, bool urgent, int accent, int age, int duration, int keyTick,
            int floorNum, BigEventKind bigEvent, string clock, string initial)
        {
            return new CorporatePing
            {
                Active = true,
                Urgent = urgent,
                Kind = kind,
                Accent = accent,
                Age = age,
                Duration = duration,
                KeyTick = keyTick,
                Sender = Loc.WorkChatSender(kind),
                Body = Loc.WorkChatBody(kind, floorNum, bigEvent),
                Clock = clock,
                Initial = initial
            };
        }

        // Detects whether a new WorkChat IM ping or PA Overtime chime fired in [fromTick, nowTick].
        internal static bool FiredInWindow(Snapshot state, OfficeEffects fx, int floor, int fromTick, out bool paChime)
        {
            paChime = false;
            if (state == null || fx == null || state.Finished || fromTick > state.Tick) return false;
            var cur = Evaluate(state, fx, floor, false);
            if (!cur.Active) return false;
            if (cur.KeyTick >= fromTick && cur.KeyTick <= state.Tick)
            {
                paChime = cur.Kind == 100 || cur.Kind == 101;
                return true;
            }
            return false;
        }
    }
}
