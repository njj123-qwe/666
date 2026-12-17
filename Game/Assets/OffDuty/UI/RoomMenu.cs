using System.Net;
using OffDuty.Net;
using UnityEngine;
using UnityEngine.InputSystem;
using static OffDuty.Game.OfficeUi;

namespace OffDuty.Game
{
    // Only the address and generic room details appear here. The names of
    // passengers, equipment and incidents never reach this door view.
    internal sealed class RoomMenu
    {
        private enum Page { Closed, Lan, Host, Join, Room }
        private readonly OfficeUi ui;
        private readonly RoundDriver driver;
        private Page page;
        private IPAddress[] interfaces;
        private int nic;
        private string address = "";
        private bool joined;
        internal string Notice { get; set; }
        internal bool Active => page != Page.Closed;
        private LanRoom Room => driver.Room;

        internal RoomMenu(OfficeUi ui, RoundDriver driver)
        {
            this.ui = ui;
            this.driver = driver;
        }

        private void Switch(Page target, int index = 0)
        {
            page = target;
            Notice = "";
            ui.ResetFocus(index);
        }

        internal void Open() => Switch(Page.Lan);
        internal void Close() => Switch(Page.Closed, 1);
        internal void EnterRoom()
        {
            joined = Room.Joined;
            Switch(Page.Room);
        }

        private Rect Slot(int i)
        {
            float y = page == Page.Room ? 51 : -49;
            return ui.Center(0, y + i * 60, 422, 49);
        }

        private static readonly Key[] Digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] Pad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        private void InputAddress()
        {
            var key = Keyboard.current;
            if (key == null) return;
            string value = address;
            if (key.ctrlKey.isPressed && key.vKey.wasPressedThisFrame)
            {
                value = (GUIUtility.systemCopyBuffer ?? "").Trim().Replace('：', ':');
                if (!LanAddress.TryRead(value, out _))
                {
                    address = "";
                    Notice = "请粘贴完整的局域网地址和端口";
                    return;
                }
            }
            else if (key.deleteKey.wasPressedThisFrame) value = "";
            else if (key.backspaceKey.wasPressedThisFrame && value.Length != 0)
                value = value.Substring(0, value.Length - 1);
            else if (value.Length < 21)
            {
                if (key.periodKey.wasPressedThisFrame || key.numpadPeriodKey.wasPressedThisFrame) value += ".";
                else if (key.semicolonKey.wasPressedThisFrame || key.numpadDivideKey.wasPressedThisFrame) value += ":";
                else for (int i = 0; i < Digits.Length; ++i)
                    if (key[Digits[i]].wasPressedThisFrame || key[Pad[i]].wasPressedThisFrame) { value += i; break; }
            }
            if (address == value) return;
            address = value;
            Notice = "";
            ui.ResetFocus();
        }

        internal void Update()
        {
            if (page == Page.Lan)
            {
                int choice = ui.Navigate(3, Slot);
                if (Escape || choice == 2) Close();
                else if (choice == 0) { interfaces = LanAddress.Local(); nic = 0; Switch(Page.Host); }
                else if (choice == 1) Switch(Page.Join);
            }
            else if (page == Page.Host)
            {
                int choice = ui.Navigate(4, Slot);
                if (Escape || choice == 3) Open();
                else if (choice == 2) driver.Host(IPAddress.Loopback, 0);
                else if (choice >= 0)
                {
                    if (interfaces.Length == 0) Notice = "未找到局域网地址，请检查网络连接";
                    else if (choice == 0) driver.Host(interfaces[nic], 0);
                    else if (interfaces.Length == 1) Notice = "只有这一个局域网地址";
                    else { nic = (nic + 1) % interfaces.Length; Notice = ""; }
                }
            }
            else if (page == Page.Join)
            {
                InputAddress();
                int choice = ui.Navigate(3, Slot);
                bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                if (Escape || choice == 2) Switch(Page.Lan, 1);
                else if (choice == 1 || (choice == 0 && !clicked))
                {
                    if (LanAddress.TryRead(address, out var endpoint)) driver.Join(endpoint.Address, endpoint.Port);
                    else Notice = "请输入局域网地址和端口，中间用冒号隔开";
                }
            }
            else if (page == Page.Room)
            {
                if (joined != Room.Joined) EnterRoom();
                if (Room.ReadyToOpen) Notice = "";
                int choice = ui.Navigate(!joined ? 1 : Room.IsHost ? 3 : 2, Slot);
                if (Escape || choice == 1 || (!joined && choice == 0)) driver.ReturnToLobby();
                else if (choice >= 0)
                {
                    Notice = "";
                    if (choice == 2 || !Room.IsHost) Room.ToggleReady();
                    else if (!driver.StartRoom()) Notice = Room.Ready ? "请等队友准备" : "请先准备";
                }
            }
        }

        private void Header(string title, string detail)
        {
            ui.Text(ui.Center(0, -203, 507, 61), title, 34, Ink, true);
            ui.Text(ui.Center(0, -135, 515, 51), detail, 21, Ink, true);
        }

        internal void Draw()
        {
            ui.Ticket(ui.Center(0, 0, 580, 540));
            if (page == Page.Lan)
            {
                Header("局域网组队", "仅与同一可信网络里的朋友一起玩");
                ui.Button(0, Slot(0), "创建房间");
                ui.Button(1, Slot(1), "加入房间");
                ui.Button(2, Slot(2), "返回");
            }
            else if (page == Page.Host)
            {
                Header("创建房间", interfaces.Length == 0 ? "当前没有局域网地址" : "本机地址    " + interfaces[nic]);
                ui.Button(0, Slot(0), "用此地址建房");
                ui.Button(1, Slot(1), "切换地址");
                ui.Button(2, Slot(2), "仅限本机");
                ui.Button(3, Slot(3), "返回");
            }
            else if (page == Page.Join)
            {
                Header("加入房间", "输入房主的地址和端口，也可按 Ctrl + V 粘贴");
                ui.Button(0, Slot(0), address.Length == 0 ? "192.168.1.5:50123" : address + (ui.Focus == 0 ? "|" : ""));
                ui.Button(1, Slot(1), "加入");
                ui.Button(2, Slot(2), "返回");
                ui.Text(ui.Center(0, 140, 470, 43), "退格删除一位    Delete 清空", 18, Ink);
            }
            else if (!joined)
            {
                Header("正在连接", Room.Address + ":" + Room.Port);
                ui.Button(0, Slot(0), "取消");
            }
            else
            {
                Header("十六楼    /    " + Room.Count + " 人", Room.Address + ":" + Room.Port +
                    (IPAddress.IsLoopback(Room.Address) ? "   仅限本机" : ""));
                for (int i = 0; i < 4; ++i)
                {
                    bool here = Room.HasPlayer(i), me = i == Room.Slot;
                    bool ready = me ? Room.Ready : (Room.ReadyMask & (1 << i)) != 0;
                    var box = ui.Center(-180 + i * 120, -57, 110, 82);
                    Fill(box, here ? Ink : Shadow);
                    ui.Text(ui.Center(-180 + i * 120, -75, 110, 38), (i + 1) + (me ? " · 我" :
                        i == 0 ? " 房主" : here ? " 队友" : " 空位"), 19, here ? Paper : Ink, true);
                    if (here) ui.Text(ui.Center(-180 + i * 120, -39, 110, 38),
                        ready ? "已准备" : "待准备", 17, ready ? Mint : Orange);
                }
                string action = Room.Ready ? "取消准备" : "准备";
                ui.Button(0, Slot(0), Room.IsHost ? "房主开门" : action);
                ui.Button(1, Slot(1), "离开房间");
                if (Room.IsHost) ui.Button(2, Slot(2), action);
                else ui.Text(Slot(2), Room.WaitingForHost ? "正在等房主回到房间" : "全部准备后，由房主开门", 19, Ink);
            }
            ui.Text(ui.Center(0, 230, 542, 43), Notice, 19, Coral, true);
        }
    }
}
