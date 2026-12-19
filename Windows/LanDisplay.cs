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
            Symbol("team", 344, topY + 52, 36, Gold);
            string title = flow.Page == GamePage.Host ? Loc.T("HOST ROOM", "创建房间") :
                flow.Page == GamePage.Join ? Loc.T("JOIN ROOM", "加入房间") :
                flow.Page == GamePage.Connecting ? Loc.T("CONNECTING...", "正在连接") : Loc.T("CO-OP MULTIPLAYER", "一起玩");
            Type(title, 382, topY + 52, 28, White, 0, limit: 350);
            Type(flow.Tower ? OffDuty.Net.SteamPlatform.StatusLabel(Loc.IsEn) : Loc.T("LAN · 1–4P", "局域网 · 1–4 人"),
                956, topY + 52, 16, OffDuty.Net.SteamPlatform.IsActive ? Gold : Green, 1, limit: 290);
            string note = Loc.T("Esc Back", "Esc 返回");
            if (flow.Page == GamePage.Lan)
            {
                Type(Loc.T("Team up over LAN or Direct Connect to rescue coworkers!", "局域网或跨网直连，和朋友一起捞同事下班"),
                    640, 248, 19, Ink, bold: false);
                Button(0, Loc.T("HOST ROOM", "创建房间"), "badge");
                Button(1, Loc.T("JOIN ROOM", "加入房间"), "team");
                Button(2, Loc.T("MAIN MENU", "回门外"), "back");
            }
            else if (flow.Page == GamePage.Host)
            {
                Type(Loc.T("Choose network adapter · Optional passcode & Cross-Net", "选择本机网络地址 · 可选房间口令与跨网直连"),
                    640, 188, 17, Ink, bold: false);
                Box(340, 212, 600, 56, Ink, 14);
                Type(flow.LocalAddress == null ? Loc.T("No LAN address found", "未找到局域网地址") : flow.LocalAddress.ToString(),
                    640, 240, 25, Green);

                var passRect = MenuLayout.HostPasscodeRect();
                bool editPass = flow.HostPasscodeFocused;
                Box(passRect.X - 3, passRect.Y - 3, passRect.Width + 6, passRect.Height + 6, editPass ? Gold : 0xceb689, 13);
                Box(passRect.X, passRect.Y, passRect.Width, passRect.Height, Deep, 11);
                string passText = flow.HostPasscode.Length == 0
                    ? Loc.T("Optional passcode (click or leave empty)", "可选口令（点此输入或留空）")
                    : Loc.T("Code  #", "口令  #") + flow.HostPasscode;
                Type(passText, passRect.X + 16, passRect.Y + 23, 16, flow.HostPasscode.Length == 0 ? 0x92abaa : Gold, 0, limit: passRect.Width - 28);
                if (editPass && (flow.Settings.ReducedMotion || time % 1 < .64))
                {
                    double cx = passRect.X + 18 + (flow.HostPasscode.Length > 0 ? Width(passText, 16) : 0);
                    Box(Math.Min(passRect.Right - 10, cx), passRect.Y + 11, 2.5, 24, Gold);
                }

                var genRect = MenuLayout.HostGenerateRect();
                Box(genRect.X, genRect.Y, genRect.Width, genRect.Height, 0x1a5e63, 11);
                Type(Loc.T("Generate", "生成口令"), genRect.X + genRect.Width * .5, genRect.Y + 23, 15, White);

                var clrRect = MenuLayout.HostClearRect();
                Box(clrRect.X, clrRect.Y, clrRect.Width, clrRect.Height, 0x5c4743, 11);
                Type(Loc.T("Clear", "清空"), clrRect.X + clrRect.Width * .5, clrRect.Y + 23, 15, Paper);

                var pubRect = MenuLayout.HostPublicRect();
                bool pub = flow.AllowPublicHost;
                Box(pubRect.X, pubRect.Y, pubRect.Width, pubRect.Height, pub ? 0x4f341b : 0x17444b, 11);
                Type(Loc.T("Scope:", "范围："), pubRect.X + 18, pubRect.Y + 23, 16, Paper, 0);
                Type(pub ? Loc.T("Cross-Net Direct (Public / VPN)", "允许跨网直连（公网/穿透）") : Loc.T("LAN Only (Default)", "仅局域网（默认）"),
                    pubRect.X + 86, pubRect.Y + 23, 16, pub ? Gold : Green, 0, limit: 400);
                Box(pubRect.Right - 72, pubRect.Y + 10, 54, 26, pub ? 0xd98a1e : 0x10867c, 13);
                Disk(pubRect.Right - 59 + (pub ? 28 : 0), pubRect.Y + 23, 9, White);

                Button(0, Loc.T("CREATE ROOM", "创建房间"), "play");
                Button(1, Loc.T("SWITCH IP", "切换地址"), "repeat");
                Button(2, Loc.T("LOCALHOST", "仅限本机"), "badge");
                Button(3, Loc.T("BACK", "返回"), "back");
                note = Loc.T("Share the Invite Code (IP:PORT or IP:PORT#CODE) with friends", "建房后，把邀请码发给朋友即可加入");
            }
            else if (flow.Page == GamePage.Join)
            {
                Type(Loc.T("Enter Host Invite (IP:PORT or IP:PORT#CODE)", "输入房主邀请码（IP:端口 或 IP:端口#口令）"), 640, 222, 18, Ink);
                var field = layout.Item(0);
                bool focus = flow.Selection == 0;
                Box(field.X - 5, field.Y - 5, field.Width + 10, field.Height + 10, focus ? Gold : 0xceb689, 18);
                Box(field.X, field.Y, field.Width, field.Height, Deep, 14);
                string display = flow.Address.Length == 0 ? Loc.T("e.g. 192.168.1.20:51234#A4K9", "例如 192.168.1.20:51234#A4K9") : flow.Address;
                Type(display, 363, field.Y + 34, 24, flow.Address.Length == 0 ? 0x92abaa : Green, 0, limit: field.Width - 40);
                if (focus && (flow.Settings.ReducedMotion || time % 1 < .64))
                    Box(Math.Min(field.Right - 14, 365 + (flow.Address.Length > 0 ? Width(display, 24) : 0)), field.Y + 16, 3, 36, Gold);
                Type(Loc.T("Ctrl+V Paste · Shift+3 for # · Delete Clear · Enter Join", "Ctrl+V 粘贴 · Shift+3 输入 # · Delete 清空 · Enter 加入"),
                    640, 358, 14, 0x3c6563, bold: false);

                var pubRect = MenuLayout.JoinPublicRect();
                bool pub = flow.AllowPublicJoin;
                Box(pubRect.X, pubRect.Y, pubRect.Width, pubRect.Height, pub ? 0x4f341b : 0x17444b, 11);
                Type(Loc.T("Cross-Net:", "跨网直连："), pubRect.X + 18, pubRect.Y + 24, 15, Paper, 0);
                Type(pub ? Loc.T("Enabled (Only join trusted hosts)", "已允许公网直连（请确认房主可信）")
                    : Loc.T("LAN Only · Click to allow Cross-Net", "仅局域网 · 点击开启跨网"),
                    pubRect.X + 114, pubRect.Y + 24, 15, pub ? Gold : Green, 0, limit: 390);
                Box(pubRect.Right - 72, pubRect.Y + 11, 54, 26, pub ? 0xd98a1e : 0x10867c, 13);
                Disk(pubRect.Right - 59 + (pub ? 28 : 0), pubRect.Y + 24, 9, White);

                Button(1, Loc.T("JOIN", "加入房间"), "team");
                Button(2, Loc.T("BACK", "返回"), "back");
                note = pub ? Loc.T("Cross-Net enabled — only connect to trusted hosts", "跨网直连已开启，只连接你信任的房主")
                    : Loc.T("LAN-only by default — toggle above for direct internet IP", "默认仅局域网，跨网请点击上方开关");
            }
            else
            {
                Type(Loc.T("Waiting for host response...", "正在等房主回应"), 640, 282, 22);
                Type(flow.Address, 640, 345, 24, Teal);
                Button(0, Loc.T("CANCEL", "取消"), "back");
            }
            bool message = flow.Notice.Length > 0;
            Type(message ? flow.Notice : note, 640, tall ? 604 : 573, 15, message ? 0xa43d2d : 0x446465, bold: false, limit: 660);
        }

        private void Room()
        {
            var room = flow.Room;
            if (flow.LobbyRoam)
            {
                RoomPlaygroundHud(room);
                return;
            }
            PaperSheet(280, 57, 720, 597, Ink);
            string roomTitle = !flow.Tower ? Loc.T("CO-OP LOBBY  /  16F", "十六楼  /  等候开门") :
                room.CampaignStage > 0
                    ? Loc.T("CO-OP CAMPAIGN  /  STAGE " + room.CampaignStage, "联机战役  /  第 " + room.CampaignStage + " 关")
                    : Loc.T("CO-OP LOBBY  /  4 FLOORS", "四层随机局  /  等候开门");
            Type(roomTitle, 326, 110, 22, White, 0, limit: 250);
            if (flow.Tower)
            {
                var wdRect = MenuLayout.RoomWardrobeRect();
                Box(wdRect.X, wdRect.Y, wdRect.Width, wdRect.Height, 0x165b63, 10);
                Type(Loc.T("[B] Gear", "[B] 换装天赋"), wdRect.X + wdRect.Width * .5, wdRect.Y + 19, 13.5, Gold, limit: wdRect.Width - 10);
                var pgRect = MenuLayout.RoomPlaygroundRect();
                Box(pgRect.X, pgRect.Y, pgRect.Width, pgRect.Height, 0xd98a1e, 10);
                Type(Loc.T("[Tab] 3D Lobby ▶", "[Tab] 3D 游乐场 ▶"), pgRect.X + pgRect.Width * .5, pgRect.Y + 19, 13.5, Ink, limit: pgRect.Width - 10);
            }
            Type(room.Count + " / 4", 949, 110, 23, Green, 1);
            Type(Loc.T("Invite", "邀请码"), 326, 197, 16, 0x365856, 0);
            Box(394, 175, 280, 44, Deep, 11);
            Type(room.InviteString, 534, 197, 18, Gold, limit: 264);
            var copyRect = MenuLayout.RoomCopyRect();
            Box(copyRect.X, copyRect.Y, copyRect.Width, copyRect.Height, 0x11786b, 11);
            Type(Loc.T("Copy", "复制邀请"), copyRect.X + copyRect.Width * .5, copyRect.Y + 22, 15, White, limit: copyRect.Width - 10);
            var inviteRect = MenuLayout.RoomSteamInviteRect();
            bool steamLive = OffDuty.Net.SteamPlatform.IsActive;
            Box(inviteRect.X, inviteRect.Y, inviteRect.Width, inviteRect.Height, steamLive ? 0x1d4ed8 : 0x264659, 11);
            Type(Loc.T("[I] Steam Invite", "[I] Steam 邀请"), inviteRect.X + inviteRect.Width * .5, inviteRect.Y + 22, 14, steamLive ? Gold : White, limit: inviteRect.Width - 10);
            string scope = IPAddress.IsLoopback(room.Address) ? Loc.T("Localhost", "仅限本机") :
                room.AllowPublic ? Loc.T("Cross-Net", "跨网直连") : Loc.T("LAN Only", "仅局域网");
            string lockTag = string.IsNullOrEmpty(room.Passcode) ? Loc.T("Open", "免口令") : "#" + room.Passcode;
            string hint = scope + "  ·  " + lockTag + "  ·  " +
                (IPAddress.IsLoopback(room.Address) ? Loc.T("Local testing only", "其他电脑无法加入") :
                 room.IsHost ? Loc.T("Friends paste the invite code or join via Steam", "朋友粘贴邀请码或通过 Steam 邀请加入")
                 : Loc.T("Connected to host lobby", "已连接到房主房间"));
            Type(hint, 640, 236, 14, 0x4c6763, bold: false, limit: 640);
            if (flow.Tower && room.IsHost)
            {
                var modeRect = MenuLayout.RoomModeRect();
                bool camp = room.CampaignStage > 0;
                Box(modeRect.X, modeRect.Y, modeRect.Width, modeRect.Height, camp ? 0x5c2414 : 0x17444b, 10);
                string modeLabel = camp
                    ? Loc.T("Mode: ", "模式：") + Loc.CampaignStageName(room.CampaignStage) + (room.CampaignCarry != null && room.CampaignStage > 1 ? Loc.T(" ★Gear", " ★携装") : "")
                    : Loc.T("Mode: Random 4-Floor Shift  ▸", "模式：随机四层大厂班表  ▸");
                Type(modeLabel, modeRect.X + 14, modeRect.Y + 17, 14, camp ? Gold : Green, 0, limit: modeRect.Width - 26);
                var ffRect = MenuLayout.RoomFfRect();
                bool ff = room.ChaosFriendlyFire;
                Box(ffRect.X, ffRect.Y, ffRect.Width, ffRect.Height, ff ? 0x6b2218 : 0x243b47, 10);
                Type(ff ? Loc.T("Friendly Fire: ON", "友伤整活：开") : Loc.T("Friendly Fire: OFF", "友伤整活：关"),
                    ffRect.X + 12, ffRect.Y + 17, 14, ff ? 0xffb36b : 0xb8cbd4, 0, limit: ffRect.Width - 52);
                Box(ffRect.Right - 42, ffRect.Y + 7, 34, 20, ff ? 0xd94826 : 0x556b73, 10);
                Disk(ffRect.Right - 32 + (ff ? 14 : 0), ffRect.Y + 17, 7, White);
            }
            int cardTop = flow.Tower && room.IsHost ? 298 : 282;
            int cardH = flow.Tower && room.IsHost ? 156 : 171;
            for (int i = 0; i < 4; ++i)
            {
                bool joined = room.HasPlayer(i), me = i == room.Slot;
                bool ready = i == room.Slot ? room.Ready : (room.ReadyMask & (1 << i)) != 0;
                int x = 337 + i * 155;
                Box(x, cardTop, 140, cardH, me ? Ink : joined ? 0xd8e9d8 : 0xf3dbb4, 15);
                Disk(x + 70, cardTop + 44, 28, joined ? CrewColors[i] : 0xe7c99d);
                Type((i + 1).ToString(), x + 70, cardTop + 43, 27, joined ? Ink : 0x8e7358);
                string who = joined ? flow.CrewDisplayName(i) : "";
                if (joined && who == "P" + (i + 1)) who = i == 0 ? Loc.T("Host", "房主") : Loc.T("Crew", "队友");
                Type(!joined ? Loc.T("Open", "空位") : who + (me ? Loc.T(" (You)", " · 我") : ""),
                    x + 70, cardTop + 96, 17, me ? White : Ink, limit: 126);
                if (joined)
                {
                    if (ready) Check(x + 30, cardTop + 131, .76, me ? Green : 0x146055);
                    Type(ready ? Loc.T("Ready", "已准备") : Loc.T("Waiting", "准备中"), x + (ready ? 78 : 70), cardTop + 131, 15,
                        me ? (ready ? Green : Gold) : (ready ? 0x146055 : 0x915027));
                }
            }
            string description = room.IsHost ?
                room.ReadyToOpen ? Loc.T("All crew ready — open the doors!", "全员准备好了，可以开门")
                    : !room.Ready ? Loc.T("Ready up to start", "准备好再开门")
                    : Loc.T("Waiting for crew to ready up...", "请等队友准备") :
                room.WaitingForHost ? Loc.T("Host is checking results — you can ready up", "房主还在看成绩，可以先准备") :
                room.Ready ? Loc.T("Ready! Waiting for Host...", "已准备，等房主开门") : Loc.T("Ready up when set", "准备好后，房主就可以开门");
            Type(flow.Notice.Length > 0 ? flow.Notice : description, 340, 503, 17, Ink, 0, bold: false, limit: 388);
            if (room.IsHost) Button(2, room.Ready ? Loc.T("UNREADY", "取消准备") : Loc.T("READY", "准备"), room.Ready ? "repeat" : "check");
            Button(0, room.IsHost ? Loc.T("START SHIFT", "开门") : room.Ready ? Loc.T("UNREADY", "取消准备") : Loc.T("READY", "准备"),
                room.IsHost ? "play" : room.Ready ? "repeat" : "check");
            Button(1, room.IsHost ? Loc.T("CLOSE ROOM", "解散房间") : Loc.T("LEAVE", "离开房间"), "back");
        }

        private void RoomPlaygroundHud(OffDuty.Net.LanRoom room)
        {
            // Sleek top control strip while roaming live inside the 3D 28F Atrium Lobby Playground!
            Box(24, 16, 1232, 62, Deep, 14, .86);
            Box(24, 74, 1232, 3, Gold, 0, .92);
            Type(Loc.T("28F 3D LOBBY PLAYGROUND", "28F 3D 备战游乐场"), 46, 37, 17, Gold, 0, limit: 270);
            Type(Loc.T("Invite: ", "邀请码：") + room.InviteString, 46, 60, 13, 0xb8d4d2, 0, bold: false, limit: 300);

            // Live crew ready pills
            for (int i = 0; i < 4; ++i)
            {
                bool joined = room.HasPlayer(i);
                bool ready = i == room.Slot ? room.Ready : (room.ReadyMask & (1 << i)) != 0;
                double px = 368 + i * 94;
                Box(px, 26, 84, 40, joined ? (ready ? 0x0f5c52 : 0x263f4a) : 0x16242c, 10, .92);
                Disk(px + 20, 46, 11, joined ? CrewColors[i] : 0x3b4d54);
                Type("P" + (i + 1), px + 20, 46, 11, joined ? Ink : 0x7f9399);
                Type(!joined ? "—" : ready ? Loc.T("OK", "就绪") : "...", px + 56, 46, 13,
                    !joined ? 0x5c7278 : ready ? Green : Gold);
            }

            // Quick hotkeys right side
            string startHint = room.IsHost
                ? (room.ReadyToOpen ? Loc.T("[Enter] START SHIFT!", "[Enter] 立刻开门！") : Loc.T("[R] Ready · [Tab] Menu", "[R] 准备 · [Tab] 房间菜单"))
                : (room.Ready ? Loc.T("READY! · [Tab] Menu", "已准备！· [Tab] 房间菜单") : Loc.T("[R] Ready Up · [Tab] Menu", "[R] 点击准备 · [Tab] 菜单"));
            Box(760, 26, 476, 40, room.IsHost && room.ReadyToOpen ? 0x0f766e : 0x17323d, 10, .92);
            Type(startHint, 998, 46, 15, room.IsHost && room.ReadyToOpen ? Gold : White, limit: 456);

            // Crisp center crosshair dot
            Disk(640, 360, 4.5, Deep, .75);
            Disk(640, 360, 2.5, Gold, .95);

            // Bottom sandbox controls + active weapon/gadget pill (clean non-truncated layout!)
            Box(120, 650, 1040, 48, Deep, 12, .86);
            string gear = "";
            if (flow.Lobby != null)
            {
                int me = Math.Max(0, Math.Min(3, room.Slot));
                var kit = flow.Lobby.Sim.Effects.Showdown.Kit(me);
                string toolName = kit.Item == OffDuty.Play.Supply.None ? Loc.T("Reloading", "充能中") : Loc.ToolShort(kit.Item);
                gear = Loc.WeaponShort(kit.Weapon) + " · " + toolName + "  |  ";
            }
            Type(gear + Loc.T("[WASD] Walk · [Space] Jump · [RMB] Shoot · [1] Guns · [G] Throw · [B] Gear · [Tab] Menu",
                "[WASD] 走动 · [空格] 跳跃 · [右键] 试枪 · [1] 切武器 · [G] 无限道具 · [B] 换装 · [Tab] 菜单"),
                640, 674, 14, Paper, limit: 1012);
            if (flow.EmoteWheelOpen)
            {
                Box(430, 560, 420, 74, Deep, 12, .92);
                Type(Loc.T("VOICE EMOTES [1-6]: 1 Help · 2 Catch · 3 Boss · 4 Sorry · 5 Lift · 6 Nice!",
                    "双语喜剧语音 [1-6]：1救命 · 2接人 · 3老板 · 4抱歉 · 5进梯 · 6干得漂亮！"),
                    640, 597, 14, Gold, limit: 396);
            }
        }
    }
}
