using System;
using System.Net;

namespace OffDuty.Desktop
{
    internal sealed partial class MenuDisplay
    {
        private void LanMenu()
        {
            if (flow.Page == GamePage.Room) { Room(); return; }
            bool tall = flow.Page == GamePage.Host || flow.Page == GamePage.Join;
            double topY = tall ? 66 : 110;
            double sheetH = tall ? 566 : 493;
            PaperSheet(280, topY, 720, sheetH, Ink);
            Symbol("team", 346, topY + 57, 40, Gold);
            string title = flow.Page == GamePage.Host ? "建个房间" :
                flow.Page == GamePage.Join ? "加入房间" : flow.Page == GamePage.Connecting ? "正在连接" : "一起玩";
            Type(title, 386, topY + 56, 33, White, 0);
            Type(flow.Tower?"四层随机局  /  1–4 人":"局域网  /  1–4 人", 952, topY + 58, 20, Green, 1);
            string note = "Esc 返回";
            if (flow.Page == GamePage.Lan)
            {
                Type("局域网或跨网直连，和朋友一起捞同事下班", 640, 253, 22, Ink);
                Button(0, "创建房间", "badge");
                Button(1, "加入房间", "team");
                Button(2, "回门外", "back");
            }
            else if (flow.Page == GamePage.Host)
            {
                Type("选择本机网络地址 · 可选房间口令与跨网直连", 640, 190, 20, Ink);
                Box(340, 212, 600, 56, Ink, 14);
                Type(flow.LocalAddress == null ? "未找到局域网地址" : flow.LocalAddress.ToString(), 640, 240, 27, Green);

                var passRect = MenuLayout.HostPasscodeRect();
                bool editPass = flow.HostPasscodeFocused;
                Box(passRect.X - 3, passRect.Y - 3, passRect.Width + 6, passRect.Height + 6, editPass ? Gold : 0xceb689, 13);
                Box(passRect.X, passRect.Y, passRect.Width, passRect.Height, Deep, 11);
                string passText = flow.HostPasscode.Length == 0 ? "可选口令（点此输入或留空）" : "口令  #" + flow.HostPasscode;
                Type(passText, passRect.X + 16, passRect.Y + 23, 18, flow.HostPasscode.Length == 0 ? 0x92abaa : Gold, 0, limit: passRect.Width - 28);
                if (editPass && (flow.Settings.ReducedMotion || time % 1 < .64))
                {
                    double cx = passRect.X + 18 + (flow.HostPasscode.Length > 0 ? Width(passText, 18) : 0);
                    Box(Math.Min(passRect.Right - 10, cx), passRect.Y + 11, 2.5, 24, Gold);
                }

                var genRect = MenuLayout.HostGenerateRect();
                Box(genRect.X, genRect.Y, genRect.Width, genRect.Height, 0x1a5e63, 11);
                Type("生成口令", genRect.X + genRect.Width * .5, genRect.Y + 23, 17, White);

                var clrRect = MenuLayout.HostClearRect();
                Box(clrRect.X, clrRect.Y, clrRect.Width, clrRect.Height, 0x5c4743, 11);
                Type("清空口令", clrRect.X + clrRect.Width * .5, clrRect.Y + 23, 16, Paper);

                var pubRect = MenuLayout.HostPublicRect();
                bool pub = flow.AllowPublicHost;
                Box(pubRect.X, pubRect.Y, pubRect.Width, pubRect.Height, pub ? 0x4f341b : 0x17444b, 11);
                Type("联机范围：", pubRect.X + 18, pubRect.Y + 23, 17, Paper, 0);
                Type(pub ? "允许跨网直连（穿透/公网）" : "仅局域网（默认）", pubRect.X + 112, pubRect.Y + 23, 17, pub ? Gold : Green, 0, limit: 380);
                Box(pubRect.Right - 72, pubRect.Y + 10, 54, 26, pub ? 0xd98a1e : 0x10867c, 13);
                Disk(pubRect.Right - 59 + (pub ? 28 : 0), pubRect.Y + 23, 9, White);

                Button(0, "创建房间", "play");
                Button(1, "切换地址", "repeat");
                Button(2, "仅限本机", "badge");
                Button(3, "返回", "back");
                note = "建房后，把邀请码（地址:端口 或 #口令）发给朋友";
            }
            else if (flow.Page == GamePage.Join)
            {
                Type("输入房主邀请码（IP:端口 或 IP:端口#口令）", 640, 224, 21, Ink);
                var field = layout.Item(0);
                bool focus = flow.Selection == 0;
                Box(field.X - 5, field.Y - 5, field.Width + 10, field.Height + 10, focus ? Gold : 0xceb689, 18);
                Box(field.X, field.Y, field.Width, field.Height, Deep, 14);
                string display = flow.Address.Length == 0 ? "例如 192.168.1.20:51234#A4K9" : flow.Address;
                Type(display, 363, field.Y + 34, 26, flow.Address.Length == 0 ? 0x92abaa : Green, 0, limit: field.Width - 40);
                if (focus && (flow.Settings.ReducedMotion || time % 1 < .64))
                    Box(Math.Min(field.Right - 14, 365 + (flow.Address.Length > 0 ? Width(display, 26) : 0)), field.Y + 16, 3, 36, Gold);
                Type("Ctrl + V 粘贴邀请码  ·  Shift+3 输入 #  ·  Delete 清空  ·  Enter 加入", 640, 358, 16, 0x3c6563);

                var pubRect = MenuLayout.JoinPublicRect();
                bool pub = flow.AllowPublicJoin;
                Box(pubRect.X, pubRect.Y, pubRect.Width, pubRect.Height, pub ? 0x4f341b : 0x17444b, 11);
                Type("跨网直连：", pubRect.X + 18, pubRect.Y + 24, 17, Paper, 0);
                Type(pub ? "已允许公网/穿透直连（请确认房主可信）" : "仅局域网（默认）· 点击切换跨网", pubRect.X + 112, pubRect.Y + 24, 16, pub ? Gold : Green, 0, limit: 400);
                Box(pubRect.Right - 72, pubRect.Y + 11, 54, 26, pub ? 0xd98a1e : 0x10867c, 13);
                Disk(pubRect.Right - 59 + (pub ? 28 : 0), pubRect.Y + 24, 9, White);

                Button(1, "加入房间", "team");
                Button(2, "返回", "back");
                note = pub ? "跨网直连已开启，只连接你信任的房主" : "默认只连接局域网房间，跨网需手动开启";
            }
            else
            {
                Type("正在等房主回应", 640, 282, 24);
                Type(flow.Address, 640, 345, 26, Teal);
                Button(0, "取消", "back");
            }
            bool message = flow.Notice.Length > 0;
            Type(message ? flow.Notice : note, 640, tall ? 604 : 573, 18, message ? 0xa43d2d : 0x446465, limit: 660);
        }

        private void Room()
        {
            var room = flow.Room;
            PaperSheet(280, 57, 720, 597, Ink);
            Type(flow.Tower?"四层随机局   /   等候开门":"十六楼   /   等候开门", 326, 115, 28, White, 0);
            Type(room.Count + " / 4 人", 949, 114, 24, Green, 1);
            Type("邀请码", 337, 197, 20, 0x365856, 0);
            Box(414, 175, 368, 44, Deep, 11);
            Type(room.InviteString, 598, 197, 22, Gold, limit: 348);
            var copyRect = MenuLayout.RoomCopyRect();
            Box(copyRect.X, copyRect.Y, copyRect.Width, copyRect.Height, 0x11786b, 11);
            Type("复制邀请码", copyRect.X + copyRect.Width * .5, copyRect.Y + 22, 17, White);
            string scope = IPAddress.IsLoopback(room.Address) ? "仅限本机" :
                room.AllowPublic ? "跨网直连已开" : "仅局域网";
            string lockTag = string.IsNullOrEmpty(room.Passcode) ? "免口令" : "口令 #" + room.Passcode;
            string hint = scope + "  ·  " + lockTag + "  ·  " +
                (IPAddress.IsLoopback(room.Address) ? "其他电脑无法加入" :
                 room.IsHost ? "朋友粘贴上方邀请码即可加入" : "已连接到房主房间");
            Type(hint, 640, 247, 17, 0x4c6763, limit: 640);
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
