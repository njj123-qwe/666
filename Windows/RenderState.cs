using System;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class GameFlow
    {
        private readonly string clientDir;
        public readonly ClientSettings Client;
        private bool clientDirty;
        internal int SettingsTab { get; private set; }
        internal int ActiveMsaa { get; set; }
        internal bool SmoothRender { get; set; }
        internal bool GrabbedCoworkerInSession { get; private set; }
        internal readonly SubtitleQueue Subtitles = new SubtitleQueue();
        internal double RenderFraction { get { return Room != null ? roomClock.Fraction : clock.Fraction; } }

        private void ObserveClientHud(Snapshot state, OfficeEffects fx, PlayerBody p, int slot)
        {
            string held;
            if (state != null && state.Holders.TryGetValue(slot, out held) &&
                held != null && held != Reach.Handle)
                GrabbedCoworkerInSession = true;
            Subtitles.Observe(state, fx, p, slot, Settings.Subtitles, FloorSince);
        }

        internal void ToggleFullscreen()
        {
            Client.BorderlessFullscreen = !Client.BorderlessFullscreen;
            clientDirty = true;
            Save();
        }

        private void SyncSettingsTab()
        {
            if (Page != GamePage.Settings) return;
            if (Selection <= 6) SettingsTab = 0;
            else if (Selection <= 11) SettingsTab = 1;
        }

        private void SwitchSettingsTab(int tab)
        {
            tab = tab <= 0 ? 0 : 1;
            if (SettingsTab == tab) return;
            SettingsTab = tab;
            Select(tab == 0 ? 0 : 7);
        }

        private void AdjustClientSetting(int index, int direction)
        {
            switch (index)
            {
                case 7: Client.InvertY = !Client.InvertY; break;
                case 8: Client.ToggleOverlays = !Client.ToggleOverlays; break;
                case 9: Client.BorderlessFullscreen = !Client.BorderlessFullscreen; break;
                case 10: Client.VSync = !Client.VSync; break;
                case 11:
                    int s = Client.MsaaSamples;
                    Client.MsaaSamples = direction >= 0
                        ? (s == 0 ? 2 : s == 2 ? 4 : 0)
                        : (s == 0 ? 4 : s == 4 ? 2 : 0);
                    break;
                default: return;
            }
            clientDirty = true;
            Mixer.Select(true);
        }

        private long prevRound;
        private int prevTick = -1;
        private bool havePrev, sawFraction;
        private readonly PlayerBody[] prevPeople = new PlayerBody[4];
        private readonly PassengerBody[] prevRiders = new PassengerBody[7];
        private CartBody prevCart;
        private readonly PlayerBody[] soloPeople = new PlayerBody[4];
        private readonly PassengerBody[] soloRiders = new PassengerBody[7];
        private readonly PlayerBody[] renderPeople = new PlayerBody[4];
        private readonly PassengerBody[] renderRiders = new PassengerBody[7];

        internal void LookRaw(int dx, int dy)
        {
            if (Playing && !riding && !AlbumOpen)
                input.LookRaw(dx, dy, Settings.Sensitivity, Client.InvertY);
        }

        private int releaseGraceUntil;
        private const int ReleaseFireGraceTicks = 5; // ~100 ms at 50 Hz

        private void ResetSlideGrace()
        {
            releaseGraceUntil = 0;
        }

        // Ignore an accidental bare RMB fire immediately after releasing a held coworker
        // (unless the release was itself an RMB chair slide or green-lift delivery).
        private void UpdateReleaseGrace(Snapshot before, Snapshot state, OfficeEffects fx, int slot,
            bool slide, bool launched)
        {
            if (before == null || state == null) return;
            string prevHeld;
            if (!before.Holders.TryGetValue(slot, out prevHeld) || prevHeld == null ||
                prevHeld == Reach.Handle || state.Holders.ContainsKey(slot)) return;
            bool wasSlide = slide || launched;
            if (!wasSlide && fx.Tower != null)
            {
                for (int i = 0; i < fx.Tower.Feedback.Count; ++i)
                {
                    var ev = fx.Tower.Feedback[i];
                    if (ev.Kind == ToyCue.Launch && ev.Sender == slot &&
                        ev.Tick > before.Tick && ev.Tick <= state.Tick)
                    {
                        wasSlide = true;
                        break;
                    }
                }
            }
            if (!wasSlide && !state.Delivered.Contains(prevHeld))
                releaseGraceUntil = state.Tick + ReleaseFireGraceTicks;
        }

        private void ApplySlideGrace(ref PlayerIntent cmd, Snapshot current, int slot)
        {
            if (cmd.SlidePressed && current != null && current.Tick < releaseGraceUntil &&
                !current.Holders.ContainsKey(slot))
                cmd.SlidePressed = false;
        }

        private void ResetRenderHistory()
        {
            havePrev = sawFraction = false;
            prevTick = -1;
            prevRound = 0;
        }

        private void CapturePrevSolo(OfficeSimulation sim)
        {
            var state = sim.Current;
            prevRound = state.RoundId;
            prevTick = state.Tick;
            prevPeople[0] = sim.Player(0);
            for (int i = 0; i < state.Total; ++i) prevRiders[i] = sim.Passenger(i);
            prevCart = sim.Cart;
            havePrev = true;
        }

        private void CapturePrevRoom(RoomFrame frame)
        {
            if (frame == null) return;
            var state = frame.State;
            prevRound = state.RoundId;
            prevTick = state.Tick;
            int pCount = Math.Min(prevPeople.Length, frame.People.Length);
            for (int i = 0; i < pCount; ++i) prevPeople[i] = frame.People[i];
            int rCount = Math.Min(prevRiders.Length, Math.Min(state.Total, frame.Riders.Length));
            for (int i = 0; i < rCount; ++i) prevRiders[i] = frame.Riders[i];
            prevCart = frame.Cart;
            havePrev = true;
        }

        private static PlanPoint LerpPos(PlanPoint a, PlanPoint b, int floorA, int floorB,
            int rideA, int rideB, double t)
        {
            if (floorA != floorB || rideA != 0 || rideB != 0) return b;
            double dx = b.X - a.X, dy = b.Y - a.Y;
            if (dx * dx + dy * dy > 4.0) return b; // Skip interpolation on teleports / jumps > 2m.
            return new PlanPoint(a.X + dx * t, a.Y + dy * t);
        }

        private static double LerpAngle(double a, double b, double t)
        {
            double diff = Math.Atan2(Math.Sin(b - a), Math.Cos(b - a));
            return Math.Atan2(Math.Sin(a + diff * t), Math.Cos(a + diff * t));
        }

        internal View RenderViewFor(PlayerBody player, int slot, long roundId, bool allowInterp)
        {
            double alpha = RenderFraction;
            bool interp = allowInterp && havePrev && (SmoothRender || sawFraction) &&
                prevRound == roundId && prevTick >= 0;
            PlanPoint pos = interp
                ? LerpPos(prevPeople[slot].Position, player.Position, prevPeople[slot].Floor, player.Floor,
                    prevPeople[slot].RideTicks, player.RideTicks, alpha)
                : player.Position;
            double yaw = player.Yaw;
            double pitch = player.Pitch;
            if (Playing && !riding && !AlbumOpen)
            {
                double rawYaw = yaw + input.PendingYaw;
                yaw = Math.Atan2(Math.Sin(rawYaw), Math.Cos(rawYaw));
                pitch = Math.Max(-GameInput.PitchLimit, Math.Min(GameInput.PitchLimit, pitch + input.PendingPitch));
            }
            return new View(V3.At(pos, 1.55), yaw, pitch, Settings.HorizontalFov, player.Floor, player.RideTicks);
        }

        internal void PrepareSoloRender(OfficeSimulation sim, out View view, out CartBody cart,
            out PlayerBody[] people, out PassengerBody[] riders)
        {
            var state = sim.Current;
            soloPeople[0] = sim.Player(0);
            for (int i = 0; i < state.Total; ++i) soloRiders[i] = sim.Passenger(i);
            PrepareRender(state, sim.Cart, soloPeople, soloRiders, 0, true,
                out view, out cart, out people, out riders);
        }

        internal void PrepareRoomRender(RoomFrame frame, int slot, bool isHost, out View view,
            out CartBody cart, out PlayerBody[] people, out PassengerBody[] riders)
        {
            // Guests already receive smoothly interpolated poses from LanRoom.View (ViewBuffer);
            // only apply unconsumed local mouse look there without double-interpolating positions.
            PrepareRender(frame.State, frame.Cart, frame.People, frame.Riders, slot, isHost,
                out view, out cart, out people, out riders);
        }

        private void PrepareRender(Snapshot state, CartBody srcCart, PlayerBody[] srcPeople,
            PassengerBody[] srcRiders, int slot, bool allowInterp, out View view, out CartBody outCart,
            out PlayerBody[] outPeople, out PassengerBody[] outRiders)
        {
            double alpha = RenderFraction;
            bool interp = allowInterp && havePrev && (SmoothRender || sawFraction) &&
                prevRound == state.RoundId && prevTick >= 0;
            int pCount = Math.Min(renderPeople.Length, srcPeople.Length);
            for (int i = 0; i < pCount; ++i)
            {
                var cur = srcPeople[i];
                if (interp && i != slot)
                {
                    var prev = prevPeople[i];
                    cur.Position = LerpPos(prev.Position, cur.Position, prev.Floor, cur.Floor,
                        prev.RideTicks, cur.RideTicks, alpha);
                    if (prev.Floor == cur.Floor && prev.RideTicks == 0 && cur.RideTicks == 0 &&
                        prev.Position.DistanceTo(srcPeople[i].Position) <= 2.0)
                        cur.Yaw = LerpAngle(prev.Yaw, cur.Yaw, alpha);
                }
                renderPeople[i] = cur;
            }
            int rCount = Math.Min(renderRiders.Length, Math.Min(state.Total, srcRiders.Length));
            for (int i = 0; i < rCount; ++i)
            {
                var cur = srcRiders[i];
                if (interp && cur.Active && prevRiders[i].Active && prevRiders[i].Id == cur.Id)
                {
                    var prev = prevRiders[i];
                    cur.Position = LerpPos(prev.Position, cur.Position, prev.Floor, cur.Floor, 0, 0, alpha);
                }
                renderRiders[i] = cur;
            }
            outCart = srcCart;
            if (interp && !prevCart.Riding && !srcCart.Riding && prevCart.Floor == srcCart.Floor &&
                prevCart.Position.DistanceTo(srcCart.Position) <= 2.0)
            {
                outCart.Position = LerpPos(prevCart.Position, srcCart.Position, prevCart.Floor, srcCart.Floor, 0, 0, alpha);
                outCart.Yaw = LerpAngle(prevCart.Yaw, srcCart.Yaw, alpha);
            }
            view = RenderViewFor(srcPeople[slot], slot, state.RoundId, allowInterp);
            var local = renderPeople[slot];
            local.Position = new PlanPoint(view.Eye.X, view.Eye.Z);
            local.Yaw = view.Yaw;
            local.Pitch = view.Pitch;
            renderPeople[slot] = local;
            outPeople = renderPeople;
            outRiders = renderRiders;
        }
    }
}
