using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal static class Reach
    {
        internal const string Handle = "cart";
        private const double Grip = 2.1, Use = 2.4, Snap = 1.25;

        internal static int Owner(Snapshot state, string id, bool[] active = null)
        {
            for (int i = 0; i < state.Connected.Count; ++i)
            {
                int slot = state.Connected[i];
                if (active != null && !active[slot]) continue;
                string held;
                if (state.Holders.TryGetValue(slot, out held) && held == id) return slot;
            }
            return -1;
        }

        internal static bool Near(PlanPoint from, PlanPoint to, FloorMap map = null)
        {
            return from.DistanceTo(to) <= Use + 1e-9 && (map ?? OfficeLayout.Classic).Visible(from, to);
        }

        // Target height influences close calls, but a shoulder or strap near the
        // reticle works even without pointing exactly at the centre of a torso.
        private static double Aim(PlayerBody p, PlanPoint target, double height, bool seated, FloorMap map)
        {
            var d = target - p.Position;
            double range = d.Length;
            if (range > Grip + 1e-9 || !map.Visible(p.Position, target)) return double.MaxValue;
            double yaw = Math.Abs(GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - p.Yaw));
            double pitch = Math.Abs(Math.Atan2(height - 1.55, range) - p.Pitch);
            double cone = seated ? .31 : .58;
            if (range > .15 && yaw > cone + .24 / Math.Max(.25, range)) return double.MaxValue;
            if (pitch > 1.12 && range > .55) return double.MaxValue;
            return yaw + .14 * pitch + range * .035 + (seated ? .055 : 0);
        }

        private static int FreeSeat(PlanPoint player, PlanPoint body, CartBody cart, Snapshot state,
            int reserved, FloorMap map)
        {
            if (body.DistanceTo(cart.Position) > Snap || !Near(player, cart.Position, map) ||
                !map.Visible(body, cart.Position)) return -1;
            for (int seat = 0; seat < 2; ++seat)
                if (state.Seats[seat] == null && (reserved & (1 << seat)) == 0 &&
                    map.CanPass(body, cart.Seat(seat), OfficeLayout.PassengerRadius)) return seat;
            return -1;
        }

        internal static Interaction Resolve(PlayerBody p, int slot, Snapshot state, CartBody cart,
            PassengerBody[] riders, bool tap, int reserved = 0, bool[] active = null, int stepOffset = 0,
            FloorMap map = null, int incidentFloor = 0, bool sliceMode = false)
        {
            if (p.RideTicks > 0) return default(Interaction);
            if (map == null) map = OfficeLayout.Classic;
            string held;
            state.Holders.TryGetValue(slot, out held);
            int driver = Owner(state, Handle, active);
            bool localCart = cart.Floor == p.Floor && !cart.Riding;
            var focus = new Interaction {
                Seat = -1, Prompt = "",
                AtLift = !sliceMode && LiftRide.AtGate(p, map, held == Handle, cart),
                AtPanel = Near(p.Position, OfficeSimulation.Panel, map),
                CanRecover = localCart && cart.RecoveryCooldown == 0 && (driver < 0 || driver == slot) &&
                    (Near(p.Position, cart.Handle, map) || Near(p.Position, cart.Position, map))
            };
            double best = double.MaxValue;
            if (held != null)
            {
                focus.Target = held;
                focus.Hand = HandAction.Release;
                focus.Prompt = held == Handle ? "A/D 转向 · 空格刹车" : (tap ? "再点左键放下" : "松手放下");
            }
            else if (localCart && driver < 0)
            {
                // A visible rail is not enough if the player's body cannot
                // follow the straight approach to the driving position.
                double handle = Aim(p, cart.Handle, 1.04, false, map);
                if (handle < double.MaxValue && map.CanPass(p.Position, cart.Trail, OfficeLayout.PlayerRadius))
                {
                    best = handle;
                    focus.Target = Handle;
                    focus.Hand = HandAction.Grab;
                    focus.Prompt = tap ? "左键推车" : "按住左键推车";
                }
            }

            foreach (var rider in riders)
            {
                if (!rider.Active || rider.Floor != p.Floor) continue;
                if (incidentFloor == p.Floor && state.Incident.Hazard == "M" &&
                    state.Incident.Phase == IncidentPhase.Warning && state.Incident.Target == rider.Id &&
                    Near(p.Position, rider.Position, map))
                    focus.UseTarget = rider.Id;
                if (localCart && held == rider.Id)
                {
                    int open = FreeSeat(p.Position, rider.Position, cart, state, reserved, map);
                    if (open >= 0)
                    {
                        focus.Seat = open;
                        focus.Hand = HandAction.Seat;
                        focus.Prompt = tap ? "再点左键装车" : "松手装车";
                    }
                    else if (rider.Position.DistanceTo(cart.Position) <= Snap && state.Seats[0] != null &&
                        state.Seats[1] != null) focus.Prompt = "车已满 · 可直接送往电梯";
                }
                if (map.IsTower && held == rider.Id)
                {
                    focus.Stamping = rider.Sample().InExit || state.Progress[rider.Id] > 0;
                    focus.Prompt = focus.Stamping ? "正在送达" : focus.Prompt + " · 右键滑送";
                }
                if (held != null || Owner(state, rider.Id, active) >= 0) continue;
                int seat = state.Seats.IndexOf(rider.Id);
                if (seat >= 0 && !localCart) continue;
                double score = Aim(p, rider.Position, seat >= 0 ? 1.03 : 1.18, seat >= 0, map);
                if (score >= best) continue;
                best = score;
                focus.Target = rider.Id;
                focus.Seat = seat;
                focus.Hand = HandAction.None;
                focus.Stamping = rider.Sample().InExit && !state.Returns.ContainsKey(rider.Id);
                ReturnState back;
                if (state.Returns.TryGetValue(rider.Id, out back) && back.LockTicks > 0)
                    focus.Prompt = "同事正在返岗";
                else if (focus.Stamping)
                    focus.Prompt = "正在送达";
                else if (seat >= 0 && !state.CanUnload)
                    focus.Prompt = "先帮我刹车";
                else
                {
                    focus.Hand = seat >= 0 ? HandAction.Take : HandAction.Grab;
                    focus.Prompt = seat >= 0 ? "左键接下同事" : (tap ? "左键拖人" : "按住左键拖人");
                    if (rider.Rolling) focus.Prompt = "左键接住";
                }
            }
            int time = TrainCourse.Clock(state.Incident, stepOffset);
            int lead = TrainCourse.Leader(time);
            if (incidentFloor == p.Floor && lead >= 0 && Near(p.Position, TrainCourse.Sample(time, lead), map))
            {
                focus.UseTarget = RoundInput.Train;
                focus.Prompt = "E 停下椅子";
            }
            else if (focus.UseTarget != null) focus.Prompt = "E 静音";
            else if (slot == 0 && state.Passed && focus.AtPanel) focus.Prompt = "长按 E 收工";
            else if (focus.AtLift && (held == null || held == Handle))
                focus.Prompt = "按 F 去下一层";
            return focus;
        }

        internal static RoundInput Request(PlayerIntent input, Interaction focus, string held, bool forceRelease,
            bool tower = false)
        {
            var hand = HandAction.None;
            if (held != null)
            {
                if (forceRelease) hand = HandAction.Release;
                else if (tower && (input.SlidePressed || input.TossPressed) && held != Handle && !focus.Stamping &&
                    (input.Target == null || input.Target == held)) hand = HandAction.Slide;
                else if (input.TapMode ? input.GrabPressed : input.GrabReleased) hand = focus.Hand;
            }
            else if (input.GrabPressed && !focus.Stamping && focus.Target != null &&
                     (input.Target == null || input.Target == focus.Target))
            {
                // The new speed and exit samples may unlock a rider on this very
                // step. Round checks the parking gate and stamp before deciding.
                hand = focus.Seat >= 0 ? HandAction.Take : HandAction.Grab;
            }
            return new RoundInput(input.Slot, hand, focus.Target, focus.Seat) {
                UseHeld = input.UseHeld, InteractWith = focus.UseTarget,
                AtPanel = focus.AtPanel, Cancel = input.Cancel
            };
        }
    }
}
