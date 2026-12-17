using System;
using System.Net;

namespace OffDuty.Desktop
{
    internal sealed partial class MenuDisplay
    {
        private void LanMenu()
        {
            if (flow.Page == GamePage.Room) { Room(); return; }
            PaperSheet(280, 110, 720, 493, Ink);
            Symbol("team", 346, 167, 40, Gold);
            string title = flow.Page == GamePage.Host ? "建个房间" :
                flow.Page == GamePage.Join ? "加入房间" : flow.Page == GamePage.Connecting ? "正在连接" : "一起玩";
            Type(title, 386, 166, 33, White, 0);
            Type(flow.Tower?"四层随机局  /  1–4 人":"局域网  /  1–4 人", 952, 168, 20, Green, 1);
            string note = "Esc 返回";
            if (flow.Page == GamePage.Lan)
            {
                Type("和朋友连上同一个可信的局域网", 640, 253, 22, Ink);
                Button(0, "创建房间", "badge");
                Button(1, "加入房间", "team");
                Button(2, "回门外", "back");
            }
            else if (flow.Page == GamePage.Host)
            {
                Type("选择和队友同一网络的本机地址", 640, 253, 22, Ink);
                Box(340, 288, 600, 69, Ink, 15);
                Type(flow.LocalAddress == null ? "未找到局域网地址" : flow.LocalAddress.ToString(), 640, 321, 29, Green);
                Button(0, "创建房间", "play");
                Button(1, "切换地址", "repeat");
                Button(2, "仅限本机", "badge");
                Button(3, "返回", "back");
                note = "建房后，把房间地址和端口告诉朋友";
            }
            else if (flow.Page == GamePage.Join)
            {
                Type("输入房主给你的地址和端口", 640, 259, 23, Ink);
                var field = layout.Item(0);
                bool focus = flow.Selection == 0;
                Box(field.X - 5, field.Y - 5, field.Width + 10, field.Height + 10, focus ? Gold : 0xceb689, 18);
                Box(field.X, field.Y, field.Width, field.Height, Deep, 14);
                string display = flow.Address.Length == 0 ? "例如 192.168.1.20:51234" : flow.Address;
                Type(display, 363, 345, 30, flow.Address.Length == 0 ? 0x92abaa : Green, 0);
                if (focus && (flow.Settings.ReducedMotion || time % 1 < .64))
                    Box(365 + (flow.Address.Length > 0 ? Width(display, 30) : 0), 327, 3, 36, Gold);
                Type("Ctrl + V 粘贴    ·    Delete 清空    ·    Enter 加入", 640, 425, 19, 0x3c6563);
                Button(1, "加入房间", "team");
                Button(2, "返回", "back");
                note = "只连接可信的局域网房间";
            }
            else
            {
                Type("正在等房主回应", 640, 282, 24);
                Type(flow.Address, 640, 345, 28, Teal);
                Button(0, "取消", "back");
            }
            bool message = flow.Notice.Length > 0;
            Type(message ? flow.Notice : note, 640, 573, 18, message ? 0xa43d2d : 0x446465, limit: 660);
        }

        private void Room()
        {
            var room = flow.Room;
            PaperSheet(280, 57, 720, 597, Ink);
            Type(flow.Tower?"四层随机局   /   等候开门":"十六楼   /   等候开门", 326, 115, 28, White, 0);
            Type(room.Count + " / 4 人", 949, 114, 24, Green, 1);
            Type("房间地址", 337, 199, 20, 0x365856, 0);
            Type(room.Address + ":" + room.Port, 940, 197, 28, Ink, 1);
            string hint = IPAddress.IsLoopback(room.Address) ? "仅限本机，其他电脑无法加入" :
                room.IsHost ? "朋友输入上面的完整地址就能加入" : "已连接到房主的局域网";
            Type(hint, 640, 247, 18, 0x4c6763);
            for (int i = 0; i < 4; ++i)
            {
                bool joined = room.HasPlayer(i), me = i == room.Slot;
                bool ready = i == room.Slot ? room.Ready : (room.ReadyMask & (1 << i)) != 0;
                int x = 337 + i * 155;
                Box(x, 282, 140, 171, me ? Ink : joined ? 0xd8e9d8 : 0xf3dbb4, 15);
                Disk(x + 70, 329, 30, joined ? CrewColors[i] : 0xe7c99d);
                Type((i + 1).ToString(), x + 70, 328, 30, joined ? Ink : 0x8e7358);
                string who = i == 0 ? "房主" : "队友";
                Type(!joined ? "空位" : who + (me ? " · 我" : ""), x + 70, 385, 21, me ? White : Ink);
                if (joined)
                {
                    if (ready) Check(x + 34, 423, .84, me ? Green : 0x146055);
                    Type(ready ? "已准备" : "准备中", x + (ready ? 80 : 70), 423, 17,
                        me ? (ready ? Green : Gold) : (ready ? 0x146055 : 0x915027));
                }
            }
            string description = room.IsHost ?
                room.ReadyToOpen ? "全员准备好了，可以开门" : !room.Ready ? "准备好再开门" : "请等队友准备" :
                room.WaitingForHost ? "房主还在查看成绩，可以先准备" :
                room.Ready ? "已准备，等房主开门" : "准备好后，房主就可以开门";
            Type(flow.Notice.Length > 0 ? flow.Notice : description, 340, 503, 20, Ink, 0, limit: 380);
            if (room.IsHost) Button(2, room.Ready ? "取消准备" : "准备", room.Ready ? "repeat" : "check");
            Button(0, room.IsHost ? "开门" : room.Ready ? "取消准备" : "准备",
                room.IsHost ? "play" : room.Ready ? "repeat" : "check");
            Button(1, room.IsHost ? "解散房间" : "离开房间", "back");
        }
    }
}
