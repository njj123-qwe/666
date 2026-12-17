using System;
using System.Net;
using System.Net.Sockets;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Floor16), typeof(CarryController))]
    public sealed class RoundDriver : MonoBehaviour
    {
        [SerializeField] private AudioClip waxCue = null;
        [SerializeField] private AudioClip trainCue = null;
        [SerializeField] private int floorNumber = 16;
        private Floor16 floor;
        private CarryController controls;
        private Dolly dolly;
        private HandRig hands;
        private ToyParts parts;
        private PassengerView[] bodies;
        private readonly PlayerIntent[] solo = new PlayerIntent[1];
        private LocalSession session;
        private LocalHistory history;
        private OfficeUi ui;
        private Preferences preferences;
        private RoomMenu roomMenu;
        private OfficeView actors;
        private readonly Teammate[] teammates = new Teammate[4];
        private bool roomMenuOpen, background, release;
        private int sequence;
        private bool editing, previousTap, taught;
        private int roomMask;
        private float lastAspect;

        public OfficeSimulation Simulation => session.Simulation;
        public LanRoom Room { get; private set; }
        public SessionStage Stage => Room == null ? session.Stage : Room.Frame == null ? SessionStage.Door :
            Room.Summary == null ? SessionStage.Playing : SessionStage.Results;
        public bool Paused => Room == null ? session.Paused : roomMenuOpen;
        public PlaySettings Settings => history.Settings;
        public IncidentView Incidents { get; private set; }
        public Cues Sounds { get; private set; }
        public Lobby Lobby { get; private set; }
        public Hud Hud { get; private set; }
        public Result Result { get; private set; }

        private void Awake()
        {
            floor = GetComponent<Floor16>();
            controls = GetComponent<CarryController>();
            controls.CancelRequested = () => { if (Application.isFocused) Room?.RequestContinue(); };
            roomMask = floor.PlayerCamera.cullingMask;
            floor.PlayerCamera.cullingMask = 0;
            dolly = floor.Cart.gameObject.AddComponent<Dolly>();
            parts = new ToyParts(floor);
            hands = new HandRig(floor, parts);
            Incidents = new IncidentView(floor);
            Sounds = new Cues(floor, waxCue, trainCue);
            bodies = new PassengerView[floor.PassengerMarkers.Count];
            for (int i = 0; i < bodies.Length; ++i)
                bodies[i] = floor.PassengerMarkers[i].gameObject.AddComponent<PassengerView>();
            session = new LocalSession(new Deck(floor.Roster, Environment.TickCount));
            history = LocalHistory.ForPlayer();
            ui = new OfficeUi();
            Lobby = new Lobby(ui, floor.PlayerCamera, OpenDoor, floorNumber);
            roomMenu = new RoomMenu(ui, this);
            Result = new Result(ui, Rematch, ReturnToLobby);
            Hud = new Hud(ui, floor, Settings);
            preferences = new Preferences(ui, Settings, ApplySettings, FinishEditing);
            CloseDoor();
            ApplySettings();
        }

        public void ApplySettings()
        {
            controls.TapMode = Settings.TapMode;
            controls.Sensitivity = Settings.Sensitivity / 100f;
            Sounds.Configure(Settings.Volume / 100f, Settings.Muted);
            Incidents.Subtitles = Settings.Subtitles;
            Incidents.ReducedMotion = Settings.ReducedMotion;
            Lobby.Sound(Stage == SessionStage.Door && Application.isFocused, Settings.Volume / 100f, Settings.Muted);
            SetProjection();
            if (actors != null) Hud.Present(actors.Current);
        }

        private void SetProjection()
        {
            var camera = floor.PlayerCamera;
            lastAspect = camera.aspect;
            camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(Settings.HorizontalFov, Mathf.Max(.1f, lastAspect));
        }

        private Shift OpenDoor(int players)
        {
            if (editing || Room != null || Stage == SessionStage.Results) return null;
            if (Stage == SessionStage.Playing) return session.Shift;
            var shift = session.Open(players);
            if (shift != null) Bind();
            return shift;
        }

        // An external host can present its already confirmed selection. Only
        // the solo entry point draws from the local room's persistent deck.
        public void Open(Shift shift, long id)
        {
            if (Room != null || Stage != SessionStage.Door || editing) return;
            session.Begin(shift, id);
            if (session.Simulation != null) Bind();
        }

        private void Bind()
        {
            Lobby.Sound(false, 0, true);
            actors = new OfficeView(Simulation, Room);
            var state = actors.Current;
            dolly.Bind(actors);
            Incidents.Bind(actors);
            Sounds.Begin(state.RoundId);
            Hud.Bind(actors, !taught, Room == null && session.Shift.Practice);
            taught = true;
            for (int i = 0; i < bodies.Length; ++i)
            {
                if (i < state.Total) bodies[i].Bind(floor, actors, i, parts, Settings);
                else bodies[i].Unbind();
            }
            sequence = 0;
            roomMenuOpen = Room != null && !Application.isFocused;
            if (!roomMenuOpen) controls.Begin(state.RoundId);
            floor.PlayerCamera.cullingMask = roomMask;
            SetProjection();
            Present(state, false);
        }

        public bool Host(IPAddress ip, int port) => Connect(ip, port, true);
        public bool Join(IPAddress ip, int port) => Connect(ip, port, false);

        private bool Connect(IPAddress ip, int port, bool hosting)
        {
            if (Room != null || editing || Stage != SessionStage.Door) return false;
            try
            {
                var content = new Session(floor.Csv);
                Room = hosting ? LanRoom.Host(content, session, ip, port) : LanRoom.Join(content, ip, port);
            }
            catch (FormatException) { roomMenu.Notice = "班表损坏，只能单人练习"; return false; }
            catch (ArgumentException) { roomMenu.Notice = "请输入局域网地址和端口"; return false; }
            catch (SocketException) { roomMenu.Notice = "连接失败，请检查网络和地址"; return false; }
            background = Application.runInBackground;
            Application.runInBackground = true;
            roomMenu.EnterRoom();
            return true;
        }

        public bool StartRoom()
        {
            if (Room == null || !Room.Open()) return false;
            Bind();
            return true;
        }

        private void PollRoom()
        {
            Room.Pump(Time.unscaledDeltaTime);
            if (Room.Closed && Room.Summary == null)
            {
                string error = Room.Error;
                if (editing) FinishEditing();
                ReturnToLobby();
                roomMenu.Open();
                roomMenu.Notice = error;
                return;
            }
            else if (!Room.IsHost && Room.Frame != null && Result.Summary == null)
            {
                if (actors == null) Bind();
                else Present(actors.Current, false);
                if (Room.Summary != null) Finish(Room.Summary);
            }
            if (Room.Closed) Result.ClosedNotice = Room.Error;
        }

        private void FixedUpdate()
        {
            if (Room != null)
            {
                if (Stage != SessionStage.Playing || actors == null) return;
                int slot = actors.Slot;
                var input = controls.Active && !Paused ? controls.Read(slot) :
                    new PlayerIntent(actors.Current.RoundId, slot, sequence + 1) { GrabReleased = release };
                release = false;
                sequence = input.Sequence;
                Room.Step(input);
                if (Room.IsHost) Present(actors.Current, input.GrabPressed);
                else if (input.GrabPressed) Hud.Present(actors.Current, true);
                if (Room.Summary != null && Room.IsHost) Finish(Room.Summary);
                else if (Room.ExitTicks >= Round.TicksPerSecond) ReturnToLobby();
                return;
            }
            if (Stage != SessionStage.Playing || Paused || session.Shift.Players != 1 || !controls.Active) return;
            solo[0] = controls.Read(0);
            Tick(solo);
        }

        public Snapshot Tick(PlayerIntent[] intents)
        {
            if (Room != null) return Room.Frame?.State;
            if (Stage != SessionStage.Playing || Paused) return Simulation?.Current;
            var state = session.Tick(intents);
            bool pressed = false;
            if (intents != null)
                foreach (var input in intents)
                    if (input.RoundId == state.RoundId && input.Slot == 0) pressed |= input.GrabPressed;
            Present(state, pressed);
            if (state.Finished) Finish(session.Summary);
            return state;
        }

        private void Finish(RoundSummary summary)
        {
            if (editing) FinishEditing();
            roomMenuOpen = false;
            controls.End();
            floor.PlayerCamera.cullingMask = 0;
            bool remote = Room != null && !Room.IsHost;
            bool saved = !remote && summary.Recordable && history.Write(session.Shift, actors.Current);
            Result.Show(summary, saved ? history.Read(session.Shift) : null, saved, remote);
        }

        private void Present(Snapshot state, bool grabPressed)
        {
            var p = actors.Player(actors.Slot);
            var view = floor.PlayerCamera.transform;
            view.SetPositionAndRotation(Floor16.ToWorld(p.Position) + Vector3.up * 1.55f,
                Quaternion.Euler(-(float)p.Pitch * Mathf.Rad2Deg, (float)p.Yaw * Mathf.Rad2Deg, 0));
            dolly.Apply(state);
            state.Holders.TryGetValue(actors.Slot, out var held);
            PassengerView passenger = null;
            for (int i = 0; i < state.Total; ++i)
            {
                bodies[i].Apply(state);
                if (bodies[i].Id == held) passenger = bodies[i];
            }
            if (actors.Online)
            {
                for (int i = 0; i < teammates.Length; ++i)
                {
                    if (i == actors.Slot || !state.Connected.Contains(i))
                    {
                        teammates[i]?.Hide();
                        continue;
                    }
                    if (teammates[i] == null) teammates[i] = new Teammate(floor, parts, i);
                    teammates[i].Pose(actors, i, bodies, Settings.ReducedMotion);
                }
            }
            Incidents.Apply(state);
            if (!Paused) Sounds.Apply(actors.Effects);
            Hud.Present(state, grabPressed);
            bool driving = held == Reach.Handle && !state.Finished;
            Incidents.Signs.Align(dolly.ShowGrip(driving, Settings.HorizontalFov, floor.PlayerCamera.aspect));
            if (state.Finished) hands.Hide();
            else hands.Pose(dolly, driving, passenger, Settings);
        }

        public bool Pause()
        {
            if (Room == null)
            {
                if (!session.Pause()) return false;
            }
            else
            {
                if (Paused || Stage != SessionStage.Playing) return false;
                roomMenuOpen = true;
                release = true;
                Room.CancelExit();
            }
            previousTap = Settings.TapMode;
            controls.End();
            Sounds.Stop();
            ui.ResetFocus();
            return true;
        }

        public bool Resume()
        {
            if (Room != null)
            {
                if (editing || !Paused || Stage != SessionStage.Playing) return false;
                roomMenuOpen = false;
                controls.Begin(actors.Current.RoundId, sequence, release);
                release = false;
                return true;
            }
            if (editing || !session.Resume()) return false;
            int previous = Simulation.LastInputSequence(0, out _);
            bool drop = (!previousTap || !Settings.TapMode) && Simulation.Current.Holders.ContainsKey(0);
            controls.Begin(Simulation.Current.RoundId, Math.Max(0, previous), drop);
            return true;
        }

        private bool Rematch()
        {
            if (Room != null && Room.Closed)
            {
                ReturnToLobby();
                roomMenu.Open();
                return true;
            }
            if (Room == null ? !session.Rematch() : !Room.Rematch()) return false;
            CloseDoor();
            if (Room != null) roomMenu.EnterRoom();
            return true;
        }

        public bool ReturnToLobby()
        {
            if (Room != null) Disconnect();
            else if (!session.ReturnToLobby()) return false;
            CloseDoor();
            roomMenu.Close();
            return true;
        }

        private void Disconnect()
        {
            if (Room == null) return;
            Room.Dispose();
            Room = null;
            Application.runInBackground = background;
        }

        private void CloseDoor()
        {
            editing = false;
            actors = null;
            roomMenuOpen = release = false;
            foreach (var member in teammates) member?.Hide();
            controls.End();
            solo[0] = default;
            Sounds.End();
            Incidents.Clear();
            Hud.Clear();
            Result.Clear();
            dolly.Bind(null);
            dolly.ShowGrip(false, Settings.HorizontalFov, floor.PlayerCamera.aspect);
            hands.Hide();
            foreach (var body in bodies) body.Unbind();
            floor.Cart.SetPositionAndRotation(Floor16.ToWorld(OfficeLayout.CartStart), Quaternion.identity);
            floor.PlayerCamera.cullingMask = 0;
            floor.PlayerCamera.transform.SetPositionAndRotation(Floor16.ToWorld(OfficeLayout.PlayerStart) +
                Vector3.up * 1.55f, Quaternion.identity);
            Lobby.Sound(Application.isFocused, Settings.Volume / 100f, Settings.Muted);
            ui.ResetFocus();
        }

        private void Edit()
        {
            editing = true;
            ui.ResetFocus();
        }

        private void FinishEditing()
        {
            editing = false;
            Lobby.SaveUnavailable = !history.SaveSettings();
            ui.ResetFocus();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (session == null) return;
            if (!focused) Room?.DropShortcuts();
            if (!focused && Stage == SessionStage.Playing && !Pause()) controls.End();
            Lobby.Sound(focused && Stage == SessionStage.Door, Settings.Volume / 100f, Settings.Muted);
        }

        private void OnEnable()
        {
            if (session != null && Stage == SessionStage.Door)
                Lobby.Sound(Application.isFocused, Settings.Volume / 100f, Settings.Muted);
        }

        private void OnDisable()
        {
            if (session == null) return;
            if (Room != null) ReturnToLobby();
            if (Stage == SessionStage.Playing && !Paused) Pause();
            controls.End();
            Sounds.Stop();
            Lobby.Sound(false, 0, true);
        }

        private void OnDestroy()
        {
            Disconnect();
            Lobby?.Dispose();
            parts?.Dispose();
            ui?.Dispose();
        }

        private Rect PauseSlot(int i) => ui.Center(0, -37 + 67 * i, 318, 51);

        private void Update()
        {
            if (lastAspect != floor.PlayerCamera.aspect) SetProjection();
            if (Room != null)
            {
                if (Application.isFocused && Paused && Room.CanCancel && Keyboard.current != null &&
                    Keyboard.current.qKey.wasPressedThisFrame) Room.RequestContinue();
                PollRoom();
                if (Room == null) return;
            }
            if (!Application.isFocused) return;
            if (Room != null && Stage == SessionStage.Playing)
            {
                var key = Keyboard.current;
                if (key == null || !key.f9Key.isPressed) Room.CancelExit();
                if (!Paused && key != null && key.f9Key.wasPressedThisFrame && Room.PressExit())
                {
                    ReturnToLobby();
                    return;
                }
            }
            ui.Resize();
            if (editing) { preferences.Update(); return; }
            if (Stage == SessionStage.Door)
            {
                if (roomMenu.Active) roomMenu.Update();
                else Lobby.Update(Edit, roomMenu.Open);
            }
            else if (Stage == SessionStage.Results) Result.Update();
            else if (Paused)
            {
                int choice = ui.Navigate(3, PauseSlot);
                if (Escape || choice == 0) Resume();
                else if (choice == 1) Edit();
                else if (choice == 2) ReturnToLobby();
            }
            else if (Escape) Pause();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || ui == null) return;
            ui.Begin();
            try
            {
                if (Stage == SessionStage.Door)
                {
                    if (roomMenu.Active) { Lobby.DrawDoor(); roomMenu.Draw(); }
                    else Lobby.Draw();
                }
                else if (Stage == SessionStage.Results) Result.Draw();
                else if (!Paused) Hud.Draw();
                else if (!editing)
                {
                    Fill(new Rect(0, 0, ui.Width, ui.Height), Glass);
                    ui.Ticket(ui.Center(0, 0, 450, 363));
                    ui.Text(ui.Center(0, -113, 405, 61), Room == null ? "已暂停" : "联机中 · 计时继续", 33, Ink, true);
                    ui.Button(0, PauseSlot(0), "继续下班");
                    ui.Button(1, PauseSlot(1), "设 置");
                    ui.Button(2, PauseSlot(2), "回大厅");
                    string message = Room?.MenuVote ?? "";
                    if (message.Length == 0) message = Room?.DepartureNotice ?? "";
                    if (message.Length == 0 && Lobby.SaveUnavailable) message = "设置仅本次生效";
                    ui.Text(ui.Center(0, 151, 414, 26), message, 17, Ink);
                }
                if (editing) preferences.Draw(Room?.MenuVote);
            }
            finally { ui.End(); }
        }
    }
}
