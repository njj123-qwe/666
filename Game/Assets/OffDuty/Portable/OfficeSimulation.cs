using System;
using System.Collections.Generic;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Only the local solo session or LAN host owns a simulation.
    public sealed class OfficeSimulation
    {
        public static readonly PlanPoint Panel = new PlanPoint(12, 3.15);
        private readonly Round round;
        private readonly PlayerBody[] people;
        private readonly PassengerBody[] riders;
        private readonly PassengerMotion passengerMotion;
        private readonly CartMotor motor;
        private readonly ToyJournal journal;
        private readonly PlayerIntent[] commands;
        private readonly int[] lastSequence;
        private readonly bool[] active;
        private readonly bool[] blocked;
        private readonly LiftRide[] rides;
        private readonly bool[] travelling;
        private readonly bool[] lastSlide, lastToss, lastReroll, lastDrop, lastGacha;
        private readonly KitKeys[] lastKit;
        private readonly ShowdownPlay showdown;
        private readonly int[] floors;
        private int visited = 1;
        public TowerLayout Layout { get; private set; }
        public Snapshot Current { get { return round.Current; } }
        public OfficeEffects Effects { get; private set; }
        public CartBody Cart { get; private set; }
        public PlayerBody Player(int slot) { return people[slot]; }
        public PassengerBody Passenger(int index) { return riders[index]; }
        public void SetChaosFriendlyFire(bool enabled) { if (showdown != null) showdown.ChaosFriendlyFire = enabled; }
        public bool BossKeycardLocked { get { return showdown != null && showdown.BossKeycardLocked(); } }
        public int CartCrewSlot { get { return showdown == null ? -1 : showdown.CartCrewSlot; } }
        internal void ForceDownPlayer(int slot) { if (showdown != null) showdown.ForceDownPlayer(slot); }
        internal void PrepareLobbySandbox()
        {
            if (showdown == null) return;
            showdown.PrepareLobbySandbox();
            Effects = new OfficeEffects(Current, Effects.Gear, Cart, riders, null, Effects.Tower, null, showdown.Frame());
        }
        internal void SetLobbyPlayerFloor(int slot, int floor, PlanPoint pos, double yaw)
        {
            if (slot < 0 || slot >= people.Length) return;
            people[slot].Floor = floor;
            people[slot].Position = pos;
            people[slot].Yaw = yaw;
        }
        public void ApplyCampaignLoadout(CampaignLoadout[] carry)
        {
            if (showdown == null || carry == null) return;
            showdown.ApplyLoadout(carry);
            Effects = new OfficeEffects(Current, Effects.Gear, Cart, riders, null, Effects.Tower, null, showdown.Frame());
        }
        public void ApplyPerk(int slot, int perkIndex)
        {
            if (showdown == null || perkIndex <= 0) return;
            showdown.ApplyPerk(slot, perkIndex);
            Effects = new OfficeEffects(Current, Effects.Gear, Cart, riders, null, Effects.Tower, null, showdown.Frame());
        }
        internal void GiveSupply(int slot, Supply item) { if (showdown != null) showdown.GiveSupply(slot, item); }
        internal bool TapMode(int slot) { return commands[slot].TapMode; }

        // A newly attached input bridge needs both the last consumed sequence
        // and the E level that the rules observed on the previous step.
        internal int LastInputSequence(int slot, out bool useHeld)
        {
            useHeld = commands[slot].UseHeld;
            return lastSequence[slot];
        }

        // Live openings frame both the nearest passenger and the lift at 75°.
        // Initialize actual movement and aim together before the first tick.
        public static OfficeSimulation Open(Shift shift, long roundId)
        {
            if (shift != null && shift.Slice)
                return new OfficeSimulation(shift, roundId, -0.18);
            bool rehearsal = shift != null && shift.Tower != null && shift.Practice && !shift.Explore;
            return new OfficeSimulation(shift, roundId, rehearsal ? Math.PI * .5 : -28 * Math.PI / 180);
        }

        public OfficeSimulation(Shift shift, long roundId) : this(shift, roundId, 0) { }

        private OfficeSimulation(Shift shift, long roundId, double yaw)
        {
            if (shift == null) throw new ArgumentNullException("shift");
            var ids = shift.Ids;
            SpawnPoint[] origins = null;
            if (shift.Tower != null)
            {
                Layout = TowerLayout.Build(shift.Tower);
                journal = new ToyJournal(Layout, ids.Length);
                origins = new SpawnPoint[ids.Length];
                for (int i = 0; i < ids.Length; ++i)
                {
                    var home = Layout.Home(i);
                    origins[i] = new SpawnPoint(home.X, home.Y, shift.Tower.Places[i].Floor);
                }
                floors = new int[shift.Players];
                rides = new LiftRide[shift.Players];
                for (int i = 0; i < rides.Length; ++i) rides[i] = new LiftRide();
            }
            round = new Round(shift, roundId, origins);
            people = new PlayerBody[shift.Players];
            commands = new PlayerIntent[people.Length];
            lastSequence = new int[people.Length];
            active = new bool[people.Length];
            blocked = new bool[people.Length];
            travelling = new bool[people.Length];
            lastSlide = new bool[people.Length];
            lastToss = new bool[people.Length];
            lastReroll = new bool[people.Length];
            lastDrop = new bool[people.Length];
            lastGacha = new bool[people.Length];
            lastKit = new KitKeys[people.Length];
            var offsets = new[] { new PlanPoint(), new PlanPoint(-.75, 0),
                                  new PlanPoint(.75, 0), new PlanPoint(0, .75) };
            bool studioRehearsal = shift.Practice && !shift.Explore && !shift.Slice && shift.Tower != null;
            for (int i = 0; i < people.Length; ++i)
            {
                active[i] = true;
                lastSequence[i] = -1;
                people[i] = new PlayerBody { Position = studioRehearsal ?
                    new PlanPoint(11.45,17.1) : OfficeLayout.PlayerStart + offsets[i], Yaw = yaw,
                    Pitch = studioRehearsal ? -.274 : -.10 };
            }
            Cart = new CartBody { Position = OfficeLayout.CartStart };
            motor = new CartMotor(shift.Gear);
            riders = new PassengerBody[ids.Length];
            passengerMotion = new PassengerMotion(ids.Length, Layout);
            for (int i = 0; i < ids.Length; ++i)
            {
                var origin = origins == null ? SpawnPoint.At(i) : origins[i];
                riders[i] = new PassengerBody { Id = ids[i], Active = true, Floor = origin.Floor,
                    Position = new PlanPoint(origin.X, origin.Y) };
            }
            var tower = Layout == null ? null : new TowerState(Layout, visited, riders, null);
            if (Layout != null) showdown = new ShowdownPlay(Layout, people, riders, active, travelling,
                shift.Explore, studioRehearsal, shift.CampaignStage, shift.Slice);
            Effects = new OfficeEffects(Current, shift.Gear, Cart, riders, null, tower, null,
                showdown == null ? null : showdown.Frame());
            UpdateFocus();
        }

        private FloorMap Map(int floor)
        {
            return Layout == null ? OfficeLayout.Classic : Layout.For(floor);
        }

        private void UpdateFocus()
        {
            bool sliceMode = showdown != null && showdown.IsSlice;
            for (int slot = 0; slot < people.Length; ++slot)
                people[slot].Focus = Current.Connected.Contains(slot)
                    ? Reach.Resolve(people[slot], slot, Current, Cart, riders, commands[slot].TapMode,
                        map: Map(people[slot].Floor), incidentFloor: Effects.IncidentFloor, sliceMode: sliceMode)
                    : default(Interaction);
        }

        private void AdvanceRides(Frame frame, ref CartBody cart)
        {
            if (showdown != null && showdown.IsSlice)
            {
                for (int slot = 0; slot < people.Length; ++slot)
                {
                    people[slot].RideTicks = 0;
                    people[slot].Floor = 0;
                    travelling[slot] = false;
                    floors[slot] = 0;
                }
                cart.Floor = 0;
                cart.Riding = false;
                frame.PlayerFloors = floors;
                frame.CartFloor = 0;
                frame.CartRiding = false;
                return;
            }
            bool fastLift = showdown != null && showdown.FastLift(frame.Tick);
            for (int slot = 0; slot < people.Length; ++slot)
            {
                if (!active[slot])
                {
                    people[slot].RideTicks = 0;
                    travelling[slot] = false;
                }
                else
                {
                    travelling[slot] = rides[slot].Advance(slot, Layout, Current, people,
                        ref commands[slot], ref cart, out blocked[slot], fastLift);
                    visited |= 1 << people[slot].Floor;
                }
                floors[slot] = people[slot].Floor;
            }
            frame.PlayerFloors = floors;
            frame.CartFloor = cart.Floor;
            frame.CartRiding = cart.Riding;
        }

        private void Publish(Snapshot next, List<ChairAction> chairActions = null)
        {
            TowerState tower = Effects.Tower;
            if (tower != null)
            {
                if (next.Finished)
                    for (int i = 0; i < people.Length; ++i) people[i].RideTicks = 0;
                var cart = Cart;
                int driver = Reach.Owner(next, Reach.Handle);
                if (next.Finished || driver < 0 || people[driver].RideTicks == 0) cart.Riding = false;
                Cart = cart;
                var feedback = next.Reason == RoundEnd.HostLeft ? null :
                    journal.Collect(round, visited, riders, passengerMotion, Cart, motor.Toys, chairActions);
                next = round.Current;
                tower = tower.Update(visited, next, riders, feedback);
                showdown.Complete(next, chairActions);
            }
            Effects = new OfficeEffects(next, Effects.Gear, Cart, riders, Effects, tower, chairActions,
                showdown == null ? null : showdown.Frame());
            UpdateFocus();
        }

        public Snapshot Tick(PlayerIntent[] intents, int[] disconnected = null)
        {
            if (Current.Finished) return Current;
            var frame = new Frame(Current.RoundId, Current.Tick + 1);
            if (disconnected != null) frame.Disconnected.AddRange(disconnected);
            if (frame.Disconnected.Contains(0))
            {
                var end = round.Step(frame);
                Publish(end);
                return end;
            }
            ReadInputs(frame, intents);
            Array.Clear(blocked, 0, blocked.Length);
            var cart = Cart;
            if (Layout != null) AdvanceRides(frame, ref cart);
            int driver = Reach.Owner(Current, Reach.Handle, active);
            bool iceFloor = showdown != null && showdown.SprinklerActive(frame.Tick);
            for (int slot = 0; slot < people.Length; ++slot)
                if (active[slot] && !travelling[slot] && slot != driver)
                {
                    var pMap = Map(people[slot].Floor);
                    GroundMotion.Walk(ref people[slot], commands[slot], Current.Holders.ContainsKey(slot),
                        pMap, showdown == null ? 1 : showdown.Scale(slot, frame.Tick));
                    if (showdown != null) showdown.ApplyExternalMotion(slot, ref people[slot], pMap, iceFloor);
                }
                else if (showdown != null && travelling[slot]) showdown.ClearPlayerMotion(slot);
            var cartMap = Map(cart.Floor);
            bool recovered = CartRecovery.Advance(ref cart, people, commands, active, driver, cartMap);
            if (recovered && Layout != null) motor.Toys.Park(cartMap, cart.Position, frame.Tick);
            bool jetBoost = showdown != null && showdown.JetBoosting(driver, frame.Tick);
            Cart = recovered || cart.Riding ? cart :
                motor.Move(cart, Current, driver, people, driver < 0 ? default(PlayerIntent) : commands[driver],
                    iceFloor || WaxLane.Affects(Current.Incident, cart.Position, cart.Floor, Effects.IncidentFloor),
                    cartMap, Effects.IncidentFloor, jetBoost);
            if (!recovered && !Cart.Riding && !jetBoost && showdown != null)
            {
                double struggle = showdown.CartStruggleWobble(Current, Cart, driver);
                if (struggle != 0 && Cart.Speed > 0.4)
                {
                    var wobbleCart = Cart;
                    wobbleCart.Yaw = GroundMotion.Wrap(wobbleCart.Yaw + struggle);
                    Cart = wobbleCart;
                }
            }
            frame.CartSpeed = Cart.RuleSpeed;
            frame.YawRadians = Cart.YawRate;
            if (recovered && driver >= 0)
            {
                people[driver].Velocity = new PlanPoint();
                blocked[driver] = true;
            }
            if (showdown != null)
            {
                showdown.Step(Current, commands, visited, Cart, blocked);
                if (showdown.IsSlice) frame.ExitClosed = showdown.SliceExitClosed;
                int extraVisited = showdown.ConsumeVisited();
                if (extraVisited != 0) visited |= extraVisited;
                if (floors != null)
                    for (int slot = 0; slot < people.Length; ++slot)
                        floors[slot] = people[slot].Floor;
                showdown.ConsumeRelocations(delegate(int idx)
                {
                    var r = riders[idx];
                    round.RelocatePassenger(r.Id, r.Floor, r.Position.X, r.Position.Y);
                    passengerMotion.Relocate(idx, r.Floor, r.Position);
                });
            }
            for (int i = 0; i < riders.Length; ++i)
            {
                if (!riders[i].Active) continue;
                frame.Passengers.Add(passengerMotion.Move(i, ref riders[i], Current, Cart, people, active, blocked, recovered, showdown));
            }
            SubmitHands(frame);
            var next = round.Step(frame);
            for (int i = 0; i < riders.Length; ++i)
            {
                if (next.Stamped.Contains(riders[i].Id)) riders[i].Active = false;
                if (next.Slip.DroppedId == riders[i].Id && riders[i].Floor == Cart.Floor)
                    passengerMotion.Eject(i, Cart);
            }
            Publish(next, Layout == null ? null : ResolveChairs(next));
            return Current;
        }

        // Only final ownership can start or stop a ride. A forced release, a
        // phone or a cart ejection is never evidence that a chair was sent.
        private List<ChairAction> ResolveChairs(Snapshot next)
        {
            List<ChairAction> actions = null;
            for (int i = 0; i < riders.Length; ++i)
            {
                var rider = riders[i];
                if (!rider.OnChair) continue;
                int owner = Reach.Owner(next, rider.Id);
                if (rider.Active && owner < 0 && !next.Returns.ContainsKey(rider.Id)) continue;
                if (owner >= 0 && rider.Rolling)
                {
                    if (actions == null) actions = new List<ChairAction>();
                    actions.Add(new ChairAction(next.Tick, rider, owner));
                }
                ChairSlide.Clear(ref riders[i]);
            }
            foreach (int slot in next.Connected)
            {
                string id = round.Slid(slot);
                if (id == null) continue;
                for (int i = 0; i < riders.Length; ++i)
                {
                    if (riders[i].Id != id) continue;
                    if (showdown != null && showdown.IsSlice)
                    {
                        ChairSlide.LaunchSliceThrow(ref riders[i], next.Tick, slot, people[slot].Yaw);
                    }
                    else
                    {
                        bool airToss = commands[slot].TossPressed;
                        bool rocket = !airToss && showdown != null && showdown.HasMod(slot, ComboMod.RocketChair);
                        ChairSlide.Launch(ref riders[i], next.Tick, slot, people[slot].Yaw, rocket, airToss);
                        if (rocket) showdown.MarkRocketChair(i, next.Tick);
                        if (airToss && showdown != null) showdown.NoteAirToss(slot);
                    }
                    if (actions == null) actions = new List<ChairAction>();
                    actions.Add(new ChairAction(next.Tick, riders[i], -1));
                    break;
                }
            }
            return actions;
        }

        private void SubmitHands(Frame frame)
        {
            int reserved = 0;
            for (int slot = 0; slot < people.Length; ++slot)
            {
                if (!active[slot]) continue;
                if (travelling[slot])
                {
                    frame.Inputs.Add(new RoundInput(slot, blocked[slot] ? HandAction.Release : HandAction.None)
                        { Cancel = commands[slot].Cancel, UseHeld = commands[slot].UseHeld });
                    continue;
                }
                string held;
                Current.Holders.TryGetValue(slot, out held);
                // Bodies have moved to frame.Tick. Test the chair at that same
                // instant, including the step where a new leader takes over.
                bool sliceMode = showdown != null && showdown.IsSlice;
                var focus = Reach.Resolve(people[slot], slot, Current, Cart, riders,
                    commands[slot].TapMode, reserved, active, frame.Tick - Current.Tick,
                    Map(people[slot].Floor), Effects.IncidentFloor, sliceMode);
                var action = Reach.Request(commands[slot], focus, held, blocked[slot], Layout != null);
                if (sliceMode)
                {
                    if (action.Hand == HandAction.Grab && showdown.SliceMeetingLocked(action.Target))
                        action = action.WithoutHand();
                    if (frame.ExitClosed) action.AtPanel = false;
                }
                if (action.UseHeld && showdown != null && showdown.BossKeycardLocked() &&
                    Current.Delivered.Count >= Current.Need && people[slot].Position.DistanceTo(Panel) <= 2.4)
                {
                    action.UseHeld = false;
                    showdown.NoteKeycardLocked(slot);
                }
                if (action.Hand == HandAction.Seat) reserved |= 1 << action.Seat;
                frame.Inputs.Add(action);
            }
        }

        private void ReadInputs(Frame frame, PlayerIntent[] intents)
        {
            for (int slot = 0; slot < people.Length; ++slot)
            {
                active[slot] = Current.Connected.Contains(slot) && !frame.Disconnected.Contains(slot);
                commands[slot] = new PlayerIntent(Current.RoundId, slot, -1);
            }
            if (intents == null) return;
            foreach (var input in intents)
            {
                int slot = input.Slot;
                if (slot < 0 || slot >= people.Length || !active[slot] || input.RoundId != Current.RoundId ||
                    !input.ValidAxes || input.Sequence <= lastSequence[slot]) continue;
                lastSequence[slot] = input.Sequence;
                commands[slot] = input;
            }
            if (Layout == null) return;
            for (int slot = 0; slot < people.Length; ++slot)
            {
                // Only an accepted sample may re-arm the right button.
                if (commands[slot].Sequence < 0 || commands[slot].MissingPose) continue;
                if (commands[slot].BeforeCut.Known) lastSlide[slot] = commands[slot].BeforeCut.Slide;
                if (commands[slot].BeforeCut.Known) lastToss[slot] = commands[slot].BeforeCut.Toss;
                if (commands[slot].BeforeCut.Known) lastReroll[slot] = commands[slot].BeforeCut.Reroll;
                if (commands[slot].BeforeCut.Known) lastDrop[slot] = commands[slot].BeforeCut.Drop;
                if (commands[slot].BeforeCut.Known) lastGacha[slot] = commands[slot].BeforeCut.Gacha;
                if (commands[slot].BeforeCut.Known) lastKit[slot] = commands[slot].BeforeCut.Kit;
                var buttons = commands[slot].Kit;
                commands[slot].Kit &= ~lastKit[slot];
                lastKit[slot] = buttons;
                bool pressed = commands[slot].SlidePressed;
                commands[slot].SlidePressed = pressed && !lastSlide[slot];
                lastSlide[slot] = pressed;
                bool tossed = commands[slot].TossPressed;
                commands[slot].TossPressed = tossed && !lastToss[slot];
                lastToss[slot] = tossed;
                bool rerolled = commands[slot].RerollPressed;
                commands[slot].RerollPressed = rerolled && !lastReroll[slot];
                lastReroll[slot] = rerolled;
                bool dropped = commands[slot].DropPressed;
                commands[slot].DropPressed = dropped && !lastDrop[slot];
                lastDrop[slot] = dropped;
                bool gacha = commands[slot].GachaPressed;
                commands[slot].GachaPressed = gacha && !lastGacha[slot];
                lastGacha[slot] = gacha;
            }
        }
    }
}
