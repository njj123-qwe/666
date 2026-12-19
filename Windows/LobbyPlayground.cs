using System;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Interactive 3D pre-game Corporate Lobby Playground rendered behind the Co-op Room UI
    // (3rd-person cosmetic showcase by default; press [Tab] to roam in 1st-person, shoot all
    // 5 weapons, toss infinite Microwaves/Coffee/Grapples, push the painted cart, & spam emotes).
    internal sealed class LobbyPlayground
    {
        private static readonly Supply[] SandboxGadgets = { Supply.Microwave, Supply.CoffeeSpill, Supply.Grapple };
        private static readonly PlanPoint[] PeerSpots = {
            new PlanPoint(12.0, 10.6),
            new PlanPoint(10.2, 11.4),
            new PlanPoint(13.8, 11.4),
            new PlanPoint(12.0, 12.6)
        };

        private readonly OfficeSimulation sim;
        private readonly FrameClock clock = new FrameClock();
        private readonly PlayerIntent[] intents = new PlayerIntent[4];
        private readonly PlayerBody[] renderPeople = new PlayerBody[4];
        private readonly PlayerBody[] prevPeople = new PlayerBody[4];
        private readonly PassengerBody[] renderRiders = new PassengerBody[7];
        private readonly bool[] peerWasReady = new bool[4];
        private CartBody prevCart;
        private bool havePrev;
        private int sequence, gadgetCycle, replenishTicks;
        private int lastLocalSlot = -1;

        internal OfficeSimulation Sim { get { return sim; } }
        internal double RenderFraction { get { return clock.Fraction; } }

        internal LobbyPlayground(bool chaosFriendlyFire)
        {
            sim = OfficeSimulation.Open(TowerPlan.LobbyPlayground(4), 777001L);
            sim.SetChaosFriendlyFire(chaosFriendlyFire);
            sim.PrepareLobbySandbox();
            // Park idle bots out of view on floor 1 until real teammates join the room.
            for (int i = 0; i < 4; ++i)
                sim.SetLobbyPlayerFloor(i, i == 0 ? 0 : 1, PeerSpots[i], i == 0 ? 0.2 : Math.PI);
            sim.Tick(null);
        }

        internal void ResetClock() { clock.Reset(); }

        internal void Step(TimeSpan elapsed, LanRoom room, GameInput input, PlaySettings settings,
            GameMixer mixer, bool roam, bool focused)
        {
            if (room == null) return;
            sim.SetChaosFriendlyFire(room.ChaosFriendlyFire);
            int local = Math.Max(0, Math.Min(3, room.Slot));
            if (local != lastLocalSlot)
            {
                sim.SetLobbyPlayerFloor(local, 0, PeerSpots[local], -0.28);
                lastLocalSlot = local;
            }
            int steps = clock.Advance(elapsed);
            if (steps <= 0) return;
            for (int step = 0; step < steps; ++step)
            {
                for (int p = 0; p < 4; ++p) prevPeople[p] = sim.Player(p);
                prevCart = sim.Cart;
                havePrev = true;
                ++sequence;
                for (int i = 0; i < 4; ++i)
                {
                    bool joined = room.HasPlayer(i);
                    if (i == local)
                    {
                        intents[i] = roam
                            ? input.Read(sim.Current.RoundId, i, sequence, settings.TapMode)
                            : new PlayerIntent(sim.Current.RoundId, i, sequence);
                        continue;
                    }
                    if (!joined)
                    {
                        if (sim.Player(i).Floor == 0)
                            sim.SetLobbyPlayerFloor(i, 1, PeerSpots[i], Math.PI);
                        intents[i] = new PlayerIntent(sim.Current.RoundId, i, sequence);
                        peerWasReady[i] = false;
                        continue;
                    }
                    if (sim.Player(i).Floor != 0)
                        sim.SetLobbyPlayerFloor(i, 0, PeerSpots[i], Math.Atan2(12.0 - PeerSpots[i].X, -(10.2 - PeerSpots[i].Y)));
                    bool ready = (room.ReadyMask & (1 << i)) != 0;
                    var bot = new PlayerIntent(sim.Current.RoundId, i, sequence);
                    if (ready && !peerWasReady[i]) bot.Emote = EmoteKind.Nice;
                    peerWasReady[i] = ready;
                    intents[i] = bot;
                }
                sim.Tick(intents);
                // Auto-replenish infinite cycling chaos gadgets (Microwave -> Coffee -> Grapple) while roaming!
                var localKit = sim.Effects.Showdown.Kit(local);
                if (localKit.Item == Supply.None)
                {
                    if (++replenishTicks >= 45)
                    {
                        replenishTicks = 0;
                        gadgetCycle = (gadgetCycle + 1) % SandboxGadgets.Length;
                        sim.GiveSupply(local, SandboxGadgets[gadgetCycle]);
                    }
                }
                else replenishTicks = 0;
                if (roam && mixer != null)
                {
                    int n = Math.Min(renderRiders.Length, sim.Current.Total);
                    for (int r = 0; r < n; ++r) renderRiders[r] = sim.Passenger(r);
                    mixer.Listen(sim.Current, sim.Effects, local, intents[local].Brake, focused,
                        sim.Player(local), sim.Cart, default(PassengerBody), renderRiders);
                }
            }
        }

        internal void PrepareRender(LanRoom room, bool roam, double seconds, PlaySettings settings,
            GameInput input, out View view, out CartBody cart, out PlayerBody[] people, out PassengerBody[] riders, out int viewer)
        {
            int local = room == null ? 0 : Math.Max(0, Math.Min(3, room.Slot));
            double alpha = havePrev ? clock.Fraction : 1.0;
            for (int i = 0; i < 4; ++i) renderPeople[i] = sim.Player(i);
            int n = Math.Min(renderRiders.Length, sim.Current.Total);
            for (int r = 0; r < n; ++r) renderRiders[r] = sim.Passenger(r);
            cart = sim.Cart;
            if (havePrev && prevCart.Floor == cart.Floor && prevCart.Position.DistanceTo(cart.Position) <= 2.0)
            {
                cart.Position = new PlanPoint(
                    prevCart.Position.X + (cart.Position.X - prevCart.Position.X) * alpha,
                    prevCart.Position.Y + (cart.Position.Y - prevCart.Position.Y) * alpha);
                double cd = Math.Atan2(Math.Sin(cart.Yaw - prevCart.Yaw), Math.Cos(cart.Yaw - prevCart.Yaw));
                cart.Yaw = Math.Atan2(Math.Sin(prevCart.Yaw + cd * alpha), Math.Cos(prevCart.Yaw + cd * alpha));
            }
            people = renderPeople;
            riders = renderRiders;
            if (roam)
            {
                viewer = local;
                var me = renderPeople[local];
                PlanPoint pos = me.Position;
                if (havePrev && prevPeople[local].Floor == me.Floor && prevPeople[local].Position.DistanceTo(me.Position) <= 2.0)
                    pos = new PlanPoint(
                        prevPeople[local].Position.X + (me.Position.X - prevPeople[local].Position.X) * alpha,
                        prevPeople[local].Position.Y + (me.Position.Y - prevPeople[local].Position.Y) * alpha);
                double yaw = me.Yaw + (input != null ? input.PendingYaw : 0);
                yaw = Math.Atan2(Math.Sin(yaw), Math.Cos(yaw));
                double pitch = Math.Max(-GameInput.PitchLimit, Math.Min(GameInput.PitchLimit, me.Pitch + (input != null ? input.PendingPitch : 0)));
                me.Position = pos;
                me.Yaw = yaw;
                me.Pitch = pitch;
                renderPeople[local] = me;
                view = new View(V3.At(pos, 1.55), yaw, pitch, settings.HorizontalFov, me.Floor, me.RideTicks);
            }
            else
            {
                // Scenic 3rd-person showcase orbiting your 3D crewmate (with equipped 3D headgear) & painted 3D cart!
                viewer = -1;
                var anchor = (renderPeople[local].Position + cart.Position) * 0.5;
                double angle = settings.ReducedMotion ? 0.52 : 0.42 + Math.Sin(seconds * 0.28) * 0.42;
                double dist = 4.65;
                var eye = new V3(anchor.X + Math.Sin(angle) * dist, 2.35, anchor.Y + Math.Cos(angle) * dist);
                double yaw = Math.Atan2(anchor.X - eye.X, -(anchor.Y - eye.Z));
                view = new View(eye, yaw, -0.24, 62, 0, 0);
            }
        }
    }
}
