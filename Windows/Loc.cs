using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public enum UiLang : byte { En = 0, Zh = 1 }

    // Client-side presentation localization. Portable rules stay canonical so
    // replay/protocol/play tests remain unchanged while the Steam client renders
    // crisp English by default with instant EN / ZH switching.
    internal static class Loc
    {
        internal static UiLang Lang = UiLang.En;
        internal static bool IsEn { get { return Lang == UiLang.En; } }

        internal static void Sync(ClientSettings settings)
        {
            Lang = settings != null ? settings.Language : UiLang.En;
        }

        internal static string T(string en, string zh)
        {
            return Lang == UiLang.En ? en : zh;
        }

        internal static string AppTitle()
        {
            return IsEn ? "OFF DUTY!" : "下班了，捞人！";
        }

        internal static string Coworker(string id)
        {
            if (!IsEn) return PlayHints.NameOf(id);
            switch (id)
            {
                case "A": return "Alex";
                case "B": return "Ben";
                case "C": return "Carl";
                case "D": return "Dana";
                case "E": return "Eli";
                case "N1": return "Temp #1";
                case "N2": return "Temp #2";
                case "N3": return "Temp #3";
                case Reach.Handle: return "Cart";
                default: return "";
            }
        }

        internal static string FloorName(int number)
        {
            if (!IsEn) return DepartmentArt.For(number).Name;
            switch (number)
            {
                case 1: return "Parking";
                case 2: return "Warehouse";
                case 3: return "Canteen";
                case 8: return "Mailroom";
                case 12: return "Nap Lounge";
                case 16: return "Town Hall";
                case 23: return "Live Studio";
                case 28: return "Sky Atrium";
                case 38: return "Sky Garden";
                case 50: return "Helipad";
                default: return "Office";
            }
        }

        internal static string FloorTitle(int number)
        {
            var art = DepartmentArt.For(number);
            return IsEn ? art.Code + " " + FloorName(number) : art.Title;
        }

        internal static string FloorAside(int number)
        {
            if (!IsEn) return DepartmentArt.For(number).Aside;
            switch (number)
            {
                case 1: return "DRIFT & CHARGE";
                case 2: return "FORKLIFT & BELTS";
                case 3: return "NIGHT SNACK BAR";
                case 8: return "RETURN TO SENDER";
                case 12: return "DO NOT DISTURB";
                case 16: return "ONE MORE SLIDE";
                case 23: return "ON AIR · CHAIRS";
                case 28: return "EXPRESS CHUTE";
                case 38: return "ROOFTOP BREEZE";
                case 50: return "NO OVERTIME";
                default: return "OFF DUTY";
            }
        }

        internal static string ArchiveRoom(int number)
        {
            if (!IsEn)
            {
                return number == 1 ? "车库值班室" : number == 2 ? "叉车总控室" : number == 3 ? "后厨储藏间" : number == 8 ? "退件仓库" :
                    number == 12 ? "枕头备品间" : number == 16 ? "资料室" : number == 23 ? "器材间" :
                    number == 28 ? "中庭VIP金库" : number == 38 ? "花房工具间" : number == 50 ? "总裁保险柜" : "暗室";
            }
            switch (number)
            {
                case 1: return "GARAGE BOOTH";
                case 2: return "FREIGHT CONTROL";
                case 3: return "PANTRY VAULT";
                case 8: return "LOST PARCELS";
                case 12: return "PILLOW CLOSET";
                case 16: return "ARCHIVE VAULT";
                case 23: return "PROP ROOM";
                case 28: return "VIP ATRIUM SAFE";
                case 38: return "GARDEN SHED";
                case 50: return "CEO SAFE";
                default: return "SECRET ROOM";
            }
        }

        internal static string RoleName(Role role)
        {
            if (!IsEn) return OfficeComedy.Name(role);
            switch (role)
            {
                case Role.Credit: return "Credit Thief";
                case Role.Flatter: return "Yes-Man";
                case Role.Blame: return "Blame King";
                case Role.Meeting: return "Meeting Fiend";
                case Role.Monitor: return "Cam Creep";
                case Role.Overtime: return "Crunch Pro";
                case Role.Snitch: return "The Snitch";
                case Role.Boss: return "Big Boss";
                case Role.Director: return "KPI Director";
                default: return "Staff";
            }
        }

        internal static string RoleShortTip(Role role)
        {
            if (!IsEn) return OfficeComedy.Tip(role);
            switch (role)
            {
                case Role.Credit: return "Steals your chair";
                case Role.Flatter: return "Shields Big Boss";
                case Role.Blame: return "Reflects shots";
                case Role.Meeting: return "Pulls crew away";
                case Role.Monitor: return "Drops spy cams";
                case Role.Overtime: return "Rushes fast";
                case Role.Snitch: return "Calls Big Boss";
                case Role.Boss: return "Dodge pie & stamp";
                case Role.Director: return "Dodge lasers & wave";
                default: return "";
            }
        }

        internal static string TraitName(Trait trait)
        {
            if (!IsEn) return OfficeComedy.Nick(trait);
            switch (trait)
            {
                case Trait.Sleeper: return "Sleepyhead";
                case Trait.Racer: return "Chair Racer";
                case Trait.Lost: return "Lost Soul";
                case Trait.Shy: return "Box Hider";
                case Trait.Slacker: return "Slacker";
                case Trait.Workaholic: return "Workaholic";
                case Trait.Clinger: return "Desk Clinger";
                default: return "";
            }
        }

        internal static string TraitHabit(Trait trait)
        {
            if (!IsEn) return OfficeComedy.Habit(trait);
            switch (trait)
            {
                case Trait.Sleeper: return "Bubbles nap rivals";
                case Trait.Racer: return "Boosts off sofas";
                case Trait.Lost: return "Wanders wrong lift";
                case Trait.Shy: return "Hides near Boss";
                case Trait.Slacker: return "Fakes work near Boss";
                case Trait.Workaholic: return "Bolts back for PPT";
                case Trait.Clinger: return "Clings to desks";
                default: return "";
            }
        }

        internal static string WeaponShort(Weapon w)
        {
            if (!IsEn) return StampBook.Title(StampBook.Gun(w));
            switch (w)
            {
                case Weapon.Stapler: return "Stapler";
                case Weapon.Cannon: return "Cannon";
                case Weapon.Shredder: return "Shredder";
                case Weapon.Pan: return "Gold Pan";
                default: return "Paper";
            }
        }

        internal static string WearShort(Workwear w)
        {
            if (!IsEn) return w == Workwear.None ? "" : StampBook.Title(3 + (int)w);
            switch (w)
            {
                case Workwear.Shoes: return "Shoes";
                case Workwear.Badge: return "Badge";
                case Workwear.Gloves: return "Gloves";
                default: return "";
            }
        }

        internal static string ToolShort(Supply s)
        {
            if (!IsEn)
            {
                if (s == Supply.Microwave) return "微波炉";
                if (s == Supply.CoffeeSpill) return "咖啡渍";
                if (s == Supply.Grapple) return "抓钩";
                return s == Supply.None ? "" : StampBook.Title(6 + (int)s);
            }
            switch (s)
            {
                case Supply.Tape: return "Tape";
                case Supply.Bubble: return "Shield";
                case Supply.Remote: return "Remote";
                case Supply.Coffee: return "Coffee";
                case Supply.Microwave: return "Microwave";
                case Supply.CoffeeSpill: return "Spill";
                case Supply.Grapple: return "Grapple";
                default: return "";
            }
        }

        internal static string ModShort(ComboMod mod)
        {
            switch (mod)
            {
                case ComboMod.StunStapler: return T("STUN", "定身");
                case ComboMod.RicochetPan: return T("BOUNCE", "弹锅");
                case ComboMod.RocketChair: return T("ROCKET", "火箭");
                case ComboMod.JetCart: return T("JET", "喷车");
                case ComboMod.Overclock: return T("OC+", "超频");
                case ComboMod.MagnetCart: return T("MAG", "磁吸");
                default: return "";
            }
        }

        internal static string ShopOfferName(ShopOffer offer)
        {
            switch (offer)
            {
                case ShopOffer.WeaponMod: return T("Weapon Mod", "武器改装");
                case ShopOffer.MobilityMod: return T("Mobility Mod", "滑椅·推车改装");
                case ShopOffer.SupplyPack: return T("Supply Pack", "应急大补给");
                case ShopOffer.Microwave: return T("Boom Microwave", "过载微波炉");
                case ShopOffer.CoffeeSpill: return T("Coffee Spill", "湿滑咖啡渍");
                case ShopOffer.Grapple: return T("Badge Grapple", "工牌抓钩");
                case ShopOffer.Overclock: return T("Weapon Lv+", "武器超频升阶");
                case ShopOffer.MagnetCart: return T("Magnet Cart", "磁吸推车套件");
                case ShopOffer.CoffeeRush: return T("Team Rush!", "全员咖啡狂飙");
                default: return T("Supply", "补给");
            }
        }

        internal static string AwardTitle(AwardKind kind)
        {
            switch (kind)
            {
                case AwardKind.CeoSlayer: return T("CEO MECH SLAYER", "终极总裁终结者");
                case AwardKind.OffDutyGod: return T("SSS OFF-DUTY GOD", "SSS 摸鱼之神");
                case AwardKind.MicrowaveMenace: return T("MICROWAVE MENACE", "职场爆破狂魔");
                case AwardKind.AlleyOopMvp: return T("ALLEY-OOP MVP", "空中抛接灌篮王");
                case AwardKind.FriendlyHazard: return T("FRIENDLY FIRE HAZARD", "最佳友尽内鬼");
                case AwardKind.ForkliftFury: return T("FORKLIFT FURY", "仓库叉车战神");
                case AwardKind.BossBaitMaster: return T("PTO BAIT MASTER", "骗假影帝");
                case AwardKind.RicochetLegend: return T("GOLDEN PAN LEGEND", "甩锅连弹大师");
                case AwardKind.DriftKing: return T("DRIFT KING", "推车秋名山车神");
                default: return T("PUNCTUAL PRO", "准点下班达人");
            }
        }

        internal static string EmoteText(EmoteKind kind)
        {
            switch (kind)
            {
                case EmoteKind.Help: return T("HELP!", "救命！");
                case EmoteKind.Catch: return T("CATCH!", "接住！");
                case EmoteKind.Boss: return T("BOSS!", "老板来了！");
                case EmoteKind.Sorry: return T("SORRY!", "误伤抱歉！");
                case EmoteKind.GoLift: return T("GO LIFT!", "进电梯！");
                case EmoteKind.Nice: return T("NICE!", "干得漂亮！");
                default: return "";
            }
        }

        internal static string BigEventTitle(BigEventKind kind)
        {
            if (!IsEn) return OfficeComedy.BigEventTitle(kind);
            switch (kind)
            {
                case BigEventKind.TeamBuilding: return "TEAM BUILDING";
                case BigEventKind.FireDrill: return "FIRE DRILL";
                case BigEventKind.YearEndAudit: return "YEAR-END AUDIT";
                case BigEventKind.Blackout: return "POWER BLACKOUT";
                case BigEventKind.SprinklerFlood: return "SPRINKLER ICE";
                case BigEventKind.DeliveryStorm: return "LOOT DROP STORM";
                default: return "";
            }
        }

        internal static string BigEventShortHint(BigEventKind kind)
        {
            switch (kind)
            {
                case BigEventKind.TeamBuilding: return T("1.5x Coins + Speed", "1.5×币 · 加速");
                case BigEventKind.FireDrill: return T("Fast Lifts · Rivals Flee", "极速换层 · 反派乱窜");
                case BigEventKind.YearEndAudit: return T("KPI Director Incoming!", "KPI 总监空降查岗！");
                case BigEventKind.Blackout: return T("Flashlight Mode · +50% Style", "手电摸黑 · 花式分+50%");
                case BigEventKind.SprinklerFlood: return T("Slippery Ice Floor!", "全地板冰面漂移！");
                case BigEventKind.DeliveryStorm: return T("Crates Bonk Rivals + Loot!", "空投砸反派 · 碰箱领神器");
                default: return "";
            }
        }

        internal static string BossArchetypeName(BossKind kind)
        {
            switch (kind)
            {
                case BossKind.SecurityChief: return T("Security Chief", "保安拖车队长");
                case BossKind.HeadChef: return T("Executive Chef", "大锅饭总厨");
                case BossKind.StreamProducer: return T("Hype Producer", "带货运营总监");
                case BossKind.KpiAuditor: return T("KPI Auditor", "KPI 激光审计官");
                case BossKind.CeoMech: return T("OVERTIME CEO MECH", "终极加班总裁机甲");
                default: return RoleName(Role.Boss);
            }
        }

        internal static string CampaignStageName(int stage)
        {
            switch (stage)
            {
                case 1: return T("Stage 1 · B2 Warehouse", "第1关 · B2 地下仓库");
                case 2: return T("Stage 2 · Pantry Run", "第2关 · 食堂与后勤");
                case 3: return T("Stage 3 · Live Broadcast", "第3关 · 会议与直播间");
                case 4: return T("Stage 4 · Sky Atrium", "第4关 · 中庭高空审计");
                case 5: return T("Stage 5 · 50F CEO Finale", "第5关 · 50F 总裁终局战");
                default: return T("Friday Escape", "周五逃离大厦");
            }
        }

        internal static string FeatureName(int number)
        {
            if (!IsEn)
            {
                int dept = StampBook.Department(number);
                if (dept >= 0) return StampBook.Title(11 + dept);
                return number == 1 ? "漂移充电桩" : number == 28 ? "跨层滑道" : number == 50 ? "停机坪强风" : "部门机关";
            }
            switch (number)
            {
                case 1: return "DRIFT PAD";
                case 2: return "FORKLIFT TURBO";
                case 3: return "SNACK BELT";
                case 8: return "RETURN CHUTE";
                case 12: return "NAP MOON";
                case 16: return "PODIUM";
                case 23: return "STUDIO CAM";
                case 28: return "FLOOR CHUTE";
                case 38: return "WIND VENT";
                case 50: return "ROTOR WIND";
                default: return "GADGET";
            }
        }

        internal static string FeatureHint(int number)
        {
            if (!IsEn)
            {
                switch (number)
                {
                    case 1: return "踩过漂移充电桩，移速与推车瞬间充能";
                    case 3: return "碰巡回餐盘，附近队友一起加速";
                    case 8: return "滑进分拣口，直达绿梯前";
                    case 12: return "踩月亮，本层反派睡 6 秒";
                    case 16: return "站讲台，召集同事去绿梯";
                    case 23: return "带同事入镜，全层获反弹盾";
                    case 28: return "滑进跨层滑道，直降下一层绿梯";
                    case 38: return "踩风道，送滑椅直奔绿梯";
                    case 50: return "踩旋翼风，顺风滑送直奔绿梯";
                    default: return "触发本层特色机关";
                }
            }
            switch (number)
            {
                case 1: return "Step on Drift Pad for instant speed + cart charge";
                case 3: return "Touch Snack Tray to speed up nearby crew";
                case 8: return "Slide coworker into Mail Chute straight to Exit";
                case 12: return "Step on Moon to put rivals to sleep (6s)";
                case 16: return "Stand on Podium to rally crew to Exit";
                case 23: return "Pose on camera for a floor-wide Reflect Shield";
                case 28: return "Drop coworkers down Chute to the next floor";
                case 38: return "Step on Vent to blast chairs toward Exit";
                case 50: return "Trigger Rotor Gust for tailwind chair launch";
                default: return "Activate floor gadget";
            }
        }

        private static readonly string[] EnStampTitles = {
            "Paper Wad", "Auto Stapler", "Stamp Cannon", "Shredder",
            "Sprint Shoes", "Iron Badge", "Quick Gloves",
            "Speed Tape", "Bounce Shield", "Chair Remote", "Espresso",
            "Snack Boost", "Return Chute", "Group Nap", "Dismiss All", "On Air", "Tailwind",
            "Secret Recipe", "Lost Ledger", "Paid Nap", "Board Notes", "Bloopers", "Roof Diary",
            "Snitch Down", "Golden Pan", "Got Your Back", "Right Back!", "Chair KO", "Full Sweep", "Clean Catch"
        };

        private static readonly string[] EnStampClues = {
            "Throw paper empty-handed", "Pick up Auto Stapler", "Pick up Stamp Cannon", "Pick up Shredder",
            "Find Shoes in vault", "Find Badge in vault", "Find Gloves in vault",
            "Grab Speed Tape", "Grab Bounce Shield", "Grab Chair Remote", "Grab Espresso",
            "Catch a snack tray", "Slide via Mail Chute", "Step on Nap Moon", "Rally at Podium", "Pose in Live Studio", "Open Roof Vent",
            "Canteen vault file", "Mailroom vault file", "Nap Lounge vault file", "Town Hall vault file", "Studio vault file", "Garden vault file",
            "Knock out the Snitch", "Grab Boss's Gold Pan", "Cure a slowed ally", "Reflect an attack", "Bonk rival with chair", "Deliver every coworker", "Catch a slid chair"
        };

        private static readonly string[] EnStampNotes = {
            "Empty promises, extra sauce", "Boss's conscience: 404", "Working in dreams",
            "Agreed to table it", "Boss left mic on", "Report blew away"
        };

        private static readonly string[] EnStampGrades = {
            "Rookie", "Clock Watcher", "Slacker Pro", "Clutch Lead", "On-Time Star", "Off-Duty Ace"
        };

        private static readonly string[] EnSets = { "GUN", "GEAR", "TOOL", "FLOOR", "VAULT", "FEAT" };
        private static readonly string[] ZhSets = { "武器", "装备", "道具", "部门", "暗室", "挑战" };

        internal static string StampSet(int group)
        {
            return IsEn ? EnSets[group] : ZhSets[group];
        }

        internal static string StampTitle(int id)
        {
            if (id < 0 || id >= StampBook.Count) return "";
            return IsEn ? EnStampTitles[id] : StampBook.Title(id);
        }

        internal static string StampClue(int id)
        {
            if (id < 0 || id >= StampBook.Count) return "";
            return IsEn ? EnStampClues[id] : StampBook.Clue(id);
        }

        internal static string StampNote(int id)
        {
            if (id < 0 || id >= StampBook.Count) return "";
            if (!IsEn) return StampBook.Note(id);
            return id >= 17 && id <= 22 ? EnStampNotes[id - 17] : EnStampClues[id];
        }

        internal static string StampGrade(int level)
        {
            if (!IsEn) return StampBook.Grade(level);
            return EnStampGrades[Math.Max(0, Math.Min(EnStampGrades.Length - 1, level))];
        }

        private static readonly string[] EnSkinNames = {
            "Classic Orange", "Slacker Mint", "Director Gold", "Cyber Neon", "Carbon Racer", "Helipad Camo"
        };

        private static readonly string[] EnTitleNames = {
            "Leave Master", "Drift King", "Chute Ace", "Mod Maniac", "KPI Buster", "Clock-Out Legend"
        };

        internal static string SkinName(int index)
        {
            if (index < 0 || index >= CareerBook.Skins.Length) return "";
            return IsEn ? EnSkinNames[index] : CareerBook.Skins[index].Name;
        }

        internal static string TitleName(int index)
        {
            if (index < 0 || index >= CareerBook.Titles.Length) return "";
            return IsEn ? EnTitleNames[index] : CareerBook.Titles[index].Name;
        }

        internal static string ActiveTitle(CareerBook career)
        {
            if (career == null || career.EquippedTitle < 0 || career.EquippedTitle >= CareerBook.Titles.Length) return null;
            if ((career.UnlockedTitlesMask & (1 << career.EquippedTitle)) == 0) return null;
            return TitleName(career.EquippedTitle);
        }

        internal static string Punchline(DepartmentState d)
        {
            if (!IsEn) return OfficeComedy.Punchline(d);
            string a = RoleName(d.Instigator), b = RoleName(d.Victim);
            switch (d.Clash)
            {
                case Mishap.Seal: return "Boss stamped " + b + "!";
                case Mishap.Pie: return "Boss pied " + b + "!";
                case Mishap.Photo: return "Snitch caught " + b + "!";
                case Mishap.Deflect: return a + " bounced it into " + b + "!";
                case Mishap.Meeting: return "Boss dragged to a meeting!";
                case Mishap.Charge: return "Crunch Pro bowled " + b + "!";
                case Mishap.Bubble: return "Sleepyhead napped " + b + "!";
                case Mishap.Applause: return "Yes-Man shielded Boss!";
                case Mishap.Credit: return "Credit Thief stole the chair!";
                case Mishap.Bait: return "Credit Thief grabbed trash!";
                case Mishap.Disguise: return "Slacker faked work — Boss walked off!";
                case Mishap.Taped: return b + " taped in place!";
                case Mishap.Ricochet: return "Gold Pan ricochet chain!";
                case Mishap.Rocket: return "Rocket Chair blasted " + b + "!";
                case Mishap.Foam: return b + " slipped on jet foam!";
                case Mishap.Chute: return "Express Chute drop!";
                case Mishap.Director: return "KPI Director dropped in!";
                default: return "";
            }
        }

        internal static string HighlightText(HighlightKind kind, int count)
        {
            if (!IsEn) return OfficeComedy.HighlightText(kind, count);
            switch (kind)
            {
                case HighlightKind.ApprovedRail: return "Highlight: Tricked Boss into approving PTO (" + count + "x)";
                case HighlightKind.RocketStrike: return "Highlight: Rocket Chair bowled " + count + " rival(s)";
                case HighlightKind.StunBoss: return "Highlight: Taped a Boss mid-attack (" + count + "x)";
                case HighlightKind.RicochetChain: return "Highlight: Golden Pan bounced " + count + "x in one throw";
                case HighlightKind.JetDrift: return "Highlight: Jet Cart foam wiped out rivals";
                case HighlightKind.ChuteDrop: return "Highlight: Express Chute drop delivery (" + count + "x)";
                case HighlightKind.DirectorDown: return "Highlight: Sent the KPI Director packing!";
                case HighlightKind.RelayHero: return "Highlight: Clutch chair relay catch (" + count + "x)";
                case HighlightKind.Crossfire: return "Highlight: Rivals friendly-fired " + count + "x";
                case HighlightKind.Shopaholic: return "Highlight: Vending machine spree (" + count + " buys)";
                case HighlightKind.AlleyOop: return "Highlight: Air-toss Alley-Oop catch (" + count + "x)!";
                case HighlightKind.MicrowaveBlast: return "Highlight: Overloaded Microwave blasted " + count + " rivals!";
                case HighlightKind.GrappleSave: return "Highlight: Clutch Badge Grapple pull (" + count + "x)!";
                case HighlightKind.FriendlyChaos: return "Highlight: Friendly-fire slapstick chaos (" + count + "x)!";
                case HighlightKind.StyleGod: return "Highlight: Reached SSS OFF DUTY GOD rank!";
                case HighlightKind.CeoDefeated: return "Highlight: Defeated the 50F Overtime CEO Mech!";
                case HighlightKind.ForkliftKo: return "Highlight: Rammed rivals with the B2 Turbo Forklift!";
                default: return "";
            }
        }

        internal static string BulletinText(Bulletin story, StaffKit k, DepartmentState room)
        {
            if (!IsEn) return ZhBulletin(story, k, room);
            switch (story)
            {
                case Bulletin.CalledBoss: return "Boss incoming — dodge the red ring!";
                case Bulletin.Approved: return "PTO Approved! Shortcut open + 8s boost";
                case Bulletin.Shortcut: return "Pan forged PTO! Shortcut open + 8s boost";
                case Bulletin.Rail: return "Camera rail launched — straight to Exit!";
                case Bulletin.Alight: return "Arrived! Hold in green zone 1s";
                case Bulletin.RivalDown: return "Rival knocked out!";
                case Bulletin.Bait: return "Credit Thief stole a paper wad!";
                case Bulletin.PassBack: return "Friendly fire! Hit their own!";
                case Bulletin.Asleep: return "Sleepyhead napped a rival!";
                case Bulletin.Hide: return "Box Hider ducked past Boss!";
                case Bulletin.FakeWork: return "Slacker faked work — Boss moved on!";
                case Bulletin.Confused: return "Lost Soul headed the wrong way!";
                case Bulletin.Camera: return "Spotted by cam — shoot it with RMB!";
                case Bulletin.Dash: return "Ramming hit! Sidestep next time";
                case Bulletin.Archive:
                    int dept = StampBook.Department(room.Number);
                    return dept < 0 ? "Secret file found! Bonus coins!" : StampTitle(17 + dept) + " · " + StampNote(17 + dept);
                case Bulletin.Jackpot: return "Golden Pan! Boomerang hit both ways";
                case Bulletin.Armory: return WeaponShort(k.Weapon) + " equipped!";
                case Bulletin.Equipped: return WearShort(k.Wear) + " equipped!";
                case Bulletin.Found: return ToolShort(k.Item) + " picked up! [G] to use";
                case Bulletin.BagFull: return "Tool slot full — press [G] to use";
                case Bulletin.NoSpace: return "Need 4m clear path for Speed Tape";
                case Bulletin.NoTarget: return "No idle coworker on this floor";
                case Bulletin.Placed: return "Speed Tape laid — slide chairs on it!";
                case Bulletin.Guard: return "Bounce Shield active (8s)";
                case Bulletin.Call: return "Remote called a coworker!";
                case Bulletin.Rush: return "Espresso boost! Speed +8s";
                case Bulletin.Secret: return "Vault opened! Grab rare gear inside";
                case Bulletin.Banquet: return "Snack boost! Nearby crew sped up";
                case Bulletin.Return: return "Express mailed to Exit Lift!";
                case Bulletin.Nap: return "Nap Moon! Rivals asleep (6s)";
                case Bulletin.Dismiss: return "Meeting adjourned — crew heading to Exit!";
                case Bulletin.Live: return "On Air! Floor-wide Reflect Shield";
                case Bulletin.Gust: return "Vent on — chairs ride the wind!";
                case Bulletin.Hit: return "Overtime slow! Shoot back or get rescued";
                case Bulletin.Reported: return "Snitched on! Watch for Big Boss";
                case Bulletin.Blocked: return "Iron Badge blocked the hit!";
                case Bulletin.Rescued: return "Slow cleared!";
                case Bulletin.Interrupt: return "Interrupted!";
                case Bulletin.SnitchDown: return "Snitch out — slow cleared!";
                case Bulletin.ChiefDown: return k.Has(StampBook.Boss) ? "Boss out — floor speed boost!" : "Boss out — grab the Golden Pan!";
                case Bulletin.ChairHit: return "Chair KO!";
                case Bulletin.NoWeapon: return "Hold [Tab] to spot weapons";
                case Bulletin.NoWear: return "Check vaults in back for gear";
                case Bulletin.NoTool: return "Find tools near Exit or vaults";
                case Bulletin.Miss: return "Blocked ahead";
                case Bulletin.Rebound: return "Reflected right back!";
                case Bulletin.BuyMod: return "Weapon mod installed!";
                case Bulletin.BuyMobility: return "Mobility mod installed!";
                case Bulletin.BuySupply: return "Supply pack equipped!";
                case Bulletin.NoCoins: return "Not enough coins";
                case Bulletin.ComboStun: return "COMBO: Stun Stapler unlocked!";
                case Bulletin.ComboPan: return "COMBO: Ricochet Pan unlocked!";
                case Bulletin.ComboChair: return "COMBO: Rocket Chair unlocked!";
                case Bulletin.ComboCart: return "COMBO: Jet Cart unlocked! [Shift]";
                case Bulletin.JetBoost: return "Jet Foam Boost! Rivals slip behind";
                case Bulletin.DriftPad: return "Drift Pad charged! Speed surge";
                case Bulletin.ChuteSend: return "Sent down Express Chute!";
                case Bulletin.ChuteDrop: return "Coworker landed from above!";
                case Bulletin.RotorWind: return "Rotor Gust! Ride the tailwind";
                case Bulletin.CrossHelp: return "Cross-floor assist! Bonus coins";
                case Bulletin.EventParty: return "TEAM BUILDING! 1.5x Coins + Speed";
                case Bulletin.EventDrill: return "FIRE DRILL! Super-fast lifts";
                case Bulletin.EventAudit: return "YEAR-END AUDIT! KPI Director incoming";
                case Bulletin.DirectorIn: return "KPI Director dropped in! Dodge lasers";
                case Bulletin.DirectorDown: return "KPI Director defeated! +200 Coins";
                case Bulletin.AuditLaser: return "Hit by KPI laser!";
                case Bulletin.AuditWave: return "Hit by KPI audit wave!";
                case Bulletin.Taped: return "Taped! Rival frozen in place";
                case Bulletin.ThrowMicrowave: return "Microwave armed — STAND BACK! (2.3s)";
                case Bulletin.MicrowaveBoom: return "DING!! Microwave blasted the room!";
                case Bulletin.SpillPlaced: return "Hot Coffee Spill splashed — watch your step!";
                case Bulletin.Slipped: return "WHOA! Slipped on hot coffee!";
                case Bulletin.GrappleYank: return "YOINK! Badge Grapple pull!";
                case Bulletin.AlleyOop: return "ALLEY-OOP! Clean mid-air catch (+60 Coins)";
                case Bulletin.FriendlyBlast: return "FRIENDLY CHAOS! Watch the blast zone!";
                case Bulletin.ShopReroll: return "Vending shelf restocked!";
                case Bulletin.WeaponOverclock: return "WEAPON OVERCLOCK! +1 DMG & faster fire";
                case Bulletin.EmotePing: return EmoteText(k.Emote);
                case Bulletin.StyleUp: return "STYLE UP! Rank " + StaffKit.StyleGradeName(k.StyleGrade()) + " (x" + k.StyleMultiplier().ToString("0.00") + " Coins)";
                case Bulletin.CoworkerToss: return "AIR TOSS! Catch on the other side!";
                case Bulletin.EventBlackout: return "POWER BLACKOUT! Flashlight on · +50% Style!";
                case Bulletin.EventSprinkler: return "SPRINKLER FLOOD! Entire floor is slippery ice!";
                case Bulletin.EventDelivery: return "LOOT DROP STORM! Grab crates for chaos gear!";
                case Bulletin.ForkliftRam: return "TURBO FORKLIFT! Watch the central lane!";
                case Bulletin.CrateLoot: return "MYSTERY CRATE! Equipped Chaos Gadget +35 Coins";
                case Bulletin.CeoPhase2: return "CEO PHASE 2! Rotor overdrive + Microwave toss!";
                case Bulletin.CeoPhase3: return "CEO PHASE 3! GOLDEN OVERDRIVE — FINISH HIM!";
                case Bulletin.CeoDown: return "CEO DEFEATED!! +400 Coins · Chopper Ready!";
                case Bulletin.WorkaholicBolt: return "Workaholic ran back to save PPT! Catch them!";
                case Bulletin.ClingerPop: return "Popped Desk Clinger loose! +25 Coins";
                default: return "";
            }
        }

        private static string ZhBulletin(Bulletin story, StaffKit k, DepartmentState room)
        {
            switch (story)
            {
                case Bulletin.CalledBoss: return "老板来了 · 躲开红圈";
                case Bulletin.Approved: return "老板批假成功！近路已开 · 加速 8 秒";
                case Bulletin.Shortcut: return "金锅代签成功！近路已开 · 加速 8 秒";
                case Bulletin.Rail: return "摄影滑轨出发 · 直达绿梯";
                case Bulletin.Alight: return "到站了 · 绿区停稳 1 秒";
                case Bulletin.RivalDown: return "击退反派！";
                case Bulletin.Bait: return "抢功精连废稿都抢！";
                case Bulletin.PassBack: return "甩锅砸到自己人！";
                case Bulletin.Asleep: return "睡神吹泡泡 · 追兵睡着了";
                case Bulletin.Hide: return "社恐钻箱 · 老板没看见";
                case Bulletin.FakeWork: return "摸鱼装忙 · 老板收手了";
                case Bulletin.Confused: return "路痴走反了！快拉住";
                case Bulletin.Camera: return "被拍到了 · 右键打掉镜头";
                case Bulletin.Dash: return "被卷王撞到了！";
                case Bulletin.Archive:
                    int dept = StampBook.Department(room.Number);
                    return dept < 0 ? "绝密档案 · 摸鱼币奖金！" : StampBook.Title(17 + dept) + " · " + StampBook.Note(17 + dept);
                case Bulletin.Jackpot: return "捡到黄金甩锅！飞出回程都能打";
                case Bulletin.Armory: return "已装备 " + StampBook.Title(StampBook.Gun(k.Weapon));
                case Bulletin.Equipped: return "已穿上 " + StampBook.Title(3 + (int)k.Wear);
                case Bulletin.Found: return "拾取 " + StampBook.Title(6 + (int)k.Item) + " · 按 G 使用";
                case Bulletin.BagFull: return "道具栏满 · 按 G 先用";
                case Bulletin.NoSpace: return "前方空间不足 4 米";
                case Bulletin.NoTarget: return "本层无空闲同事";
                case Bulletin.Placed: return "加速带铺好了！";
                case Bulletin.Guard: return "回弹盾开启 · 8 秒";
                case Bulletin.Call: return "遥控成功 · 同事赶来中";
                case Bulletin.Rush: return "咖啡加速 · 8 秒";
                case Bulletin.Secret: return "暗门打开了！";
                case Bulletin.Banquet: return "夜宵加速！";
                case Bulletin.Return: return "快递已发出 · 绿梯签收";
                case Bulletin.Nap: return "带薪午休 · 反派睡着了";
                case Bulletin.Dismiss: return "一键散会 · 前往绿梯";
                case Bulletin.Live: return "同框成功 · 全层反弹盾";
                case Bulletin.Gust: return "风道启动！";
                case Bulletin.Hit: return "加班减速 · 可射击反击";
                case Bulletin.Reported: return "遭到举报 · 小心老板";
                case Bulletin.Blocked: return "铁饭碗工牌挡住了！";
                case Bulletin.Rescued: return "解围成功！";
                case Bulletin.Interrupt: return "打断了！";
                case Bulletin.SnitchDown: return "告密精溜了 · 解除减速";
                case Bulletin.ChiefDown: return k.Has(StampBook.Boss) ? "老板溜了 · 全层加速" : "老板跑了！快捡黄金甩锅";
                case Bulletin.ChairHit: return "连椅带人命中！";
                case Bulletin.NoWeapon: return "按 Tab 找武器";
                case Bulletin.NoWear: return "后排暗室找装备";
                case Bulletin.NoTool: return "绿梯前找道具";
                case Bulletin.Miss: return "前方有遮挡";
                case Bulletin.Rebound: return "反弹成功！";
                case Bulletin.BuyMod: return "武器改装已安装！";
                case Bulletin.BuyMobility: return "机动改装已安装！";
                case Bulletin.BuySupply: return "应急补给已就位！";
                case Bulletin.NoCoins: return "摸鱼币不足";
                case Bulletin.ComboStun: return "组合解锁 · 定身枪！";
                case Bulletin.ComboPan: return "组合解锁 · 连环反弹神锅！";
                case Bulletin.ComboChair: return "组合解锁 · 火箭座椅！";
                case Bulletin.ComboCart: return "组合解锁 · 喷射推车！";
                case Bulletin.JetBoost: return "泡沫喷射加速！";
                case Bulletin.DriftPad: return "漂移充电桩充能！";
                case Bulletin.ChuteSend: return "送进跨层滑道！";
                case Bulletin.ChuteDrop: return "楼上同事空降抵达！";
                case Bulletin.RotorWind: return "停机坪螺旋桨强风！";
                case Bulletin.CrossHelp: return "跨层支援 · 奖金到账";
                case Bulletin.EventParty: return "突发事件 · 全员团建（1.5×币）";
                case Bulletin.EventDrill: return "突发事件 · 消防演习（极速换层）";
                case Bulletin.EventAudit: return "突发事件 · 年终突击检查！";
                case Bulletin.DirectorIn: return "KPI 总监空降本层！";
                case Bulletin.DirectorDown: return "击退 KPI 总监！+200 币";
                case Bulletin.AuditLaser: return "被 KPI 激光扫中！";
                case Bulletin.AuditWave: return "被审计冲击波命中！";
                case Bulletin.Taped: return "胶带定身命中！";
                case Bulletin.ThrowMicrowave: return "过载微波炉已扔出——快闪开！(2.3秒)";
                case Bulletin.MicrowaveBoom: return "叮！！过载微波炉掀翻全场！";
                case Bulletin.SpillPlaced: return "湿滑咖啡渍已泼洒——小心打滑！";
                case Bulletin.Slipped: return "哎呀！踩中咖啡渍打滑了！";
                case Bulletin.GrappleYank: return "咻！工牌抓钩隔空拉回！";
                case Bulletin.AlleyOop: return "空中接力！丝滑抛接成功（+60币）";
                case Bulletin.FriendlyBlast: return "友军整活！误伤起飞！";
                case Bulletin.ShopReroll: return "售货机已刷新货架！";
                case Bulletin.WeaponOverclock: return "武器超频升级！伤害+1 射速提升";
                case Bulletin.EmotePing: return EmoteText(k.Emote);
                case Bulletin.StyleUp: return "花式评级提升！当前 " + StaffKit.StyleGradeName(k.StyleGrade()) + "（×" + k.StyleMultiplier().ToString("0.00") + " 币）";
                case Bulletin.CoworkerToss: return "高抛同事！对面队友快接住！";
                case Bulletin.EventBlackout: return "全楼跳闸大停电！手电开启 · 花式分+50%";
                case Bulletin.EventSprinkler: return "消防喷淋爆管！全地板变成超滑冰面！";
                case Bulletin.EventDelivery: return "加班外卖盲盒雨！快去捡高危道具！";
                case Bulletin.ForkliftRam: return "暴走叉车加速冲锋！小心中路！";
                case Bulletin.CrateLoot: return "捡到空投盲盒！获得整活神器 +35 币";
                case Bulletin.CeoPhase2: return "总裁二阶段！旋翼狂风 + 扔出过载微波炉！";
                case Bulletin.CeoPhase3: return "总裁三阶段！黄金暴走激光模式——干翻他！";
                case Bulletin.CeoDown: return "终极总裁已击倒！！+400 币 · 直升机已就位！";
                case Bulletin.WorkaholicBolt: return "死忠卷王逃回工位改 PPT 了！快追！";
                case Bulletin.ClingerPop: return "成功拔下抱柱社恐！+25 币";
                default: return "";
            }
        }

        // Translates portable Chinese prompts/captions from PlayHints & ToyFeedback into clean English.
        internal static string TranslatePortable(string text)
        {
            if (!IsEn || string.IsNullOrEmpty(text)) return text ?? "";
            if (text.Contains("顺风")) return "Tailwind Stamp!";
            if (text.Contains("反弹")) return "Bounce Stamp!";
            if (text.Contains("接住")) return "Clean Catch!";
            if (text.Contains("接力")) return "Chair Relay!";
            if (text.Contains("沙发")) return "Sofa Bounce!";
            if (text.Contains("风机") || text.Contains("风道")) return "Wind Boost!";
            if (text.Contains("传送带")) return "Belt Boost!";
            if (text.Contains("电梯运行")) return "Riding lift...";
            if (text.Contains("到站开门")) return "Doors opening";
            if (text.Contains("绿区停稳")) return "Hold in Exit 1s";
            if (text.Contains("转弯太急")) return "Sharp turn — [Space] Brake!";
            if (text.Contains("请先松开") || text.Contains("松手") && text.Contains("换楼")) return "Drop coworker before using Lift";
            if (text.Contains("先下车")) return "Unload before lift";
            if (text.Contains("蓝梯")) return "Use Blue Lift [F]";
            if (text.Contains("按 F")) return "[F] Next Floor";
            if (text.Contains("拖人")) return "[LMB] Grab · [RMB] Slide";
            if (text.Contains("装车")) return "Load onto Cart";
            if (text.Contains("滑送")) return "[RMB] Slide Chair";
            if (text.Contains("放下")) return "Release to Drop";
            if (text.Contains("静音")) return "[E] Mute Phone";
            if (text.Contains("停下椅子")) return "[E] Stop Chairs";
            if (text.Contains("攻击")) return "[LMB] Grab · [RMB] Fire";
            if (text.Contains("全员下班") || text.Contains("本班")) return text;
            return text;
        }

        // Converts remaining shift ticks into a Friday corporate wall clock counting up to 18:00:00 Overtime Lockdown.
        // Strictly quantized by whole seconds ((remaining + 49) / 50) so per-tick lift transition snapshots stay identical.
        internal static string CorporateClock(int remainingTicks)
        {
            int seconds = Math.Max(0, (remainingTicks + 49) / 50);
            int clockSec = Math.Max(0, 18 * 3600 - seconds);
            int hh = clockSec / 3600;
            int mm = (clockSec / 60) % 60;
            int ss = clockSec % 60;
            return hh.ToString("00") + ":" + mm.ToString("00") + ":" + ss.ToString("00");
        }

        internal static string CorporateClockShort(int remainingTicks)
        {
            int seconds = Math.Max(0, (remainingTicks + 49) / 50);
            int clockSec = Math.Max(0, 18 * 3600 - seconds);
            int hh = clockSec / 3600;
            int mm = (clockSec / 60) % 60;
            return hh.ToString("00") + ":" + mm.ToString("00");
        }

        internal static string FloorSlogan(int number)
        {
            switch (number)
            {
                case 1: return T("NO SLEEP · ONLY SHIP", "赋能车库 · 冲刺 OKR");
                case 2: return T("996 LOGISTICS · SHIP FAST", "996 极速仓 · 闭环交付");
                case 3: return T("FREE PIZZA = OVERTIME", "免费夜宵 = 准点加班");
                case 8: return T("FRIDAY 17:59 HOTFIX", "周五 17:59 紧急发版");
                case 12: return T("NAP 5M · CODE 12H", "午休五分 · 搬砖半日");
                case 16: return T("SYNERGY · ALIGN · PIVOT", "对齐颗粒度 · 抓手闭环");
                case 23: return T("WE ARE A FAMILY (STAY!)", "公司是我家 · 996 靠大家");
                case 28: return T("QUICK 18:05 SYNC?", "下班前简单过个需求");
                case 38: return T("TOUCH GRASS AFTER Q4", "等做完这版就放假");
                case 50: return T("CEO MANDATORY 6PM SYNC", "总裁 18:00 紧急全员会");
                default: return T("CLOCK OUT BY 18:00", "18:00 前准点跑路");
            }
        }

        internal static string WorkChatApp()
        {
            return T("WorkChat", "飞钉办公");
        }

        internal static string WorkChatSender(int kind)
        {
            switch (kind)
            {
                case 100: return T("CEO · @channel", "总裁 · @所有人");
                case 101: return T("PM · @here", "产品经理 · @所有人");
                case 102: return T("HR · OA System", "OA 审批助手");
                case 103: return T("KPI Director", "KPI 总监");
                case 104: return T("IT · Ops Alert", "IT 运维通知");
                case 0: return T("PM · Sarah", "产品 · Kevin");
                case 1: return T("Tech Lead", "技术总监");
                case 2: return T("HR · Culture", "HR · 文化组");
                case 3: return T("CEO · All-Hands", "CEO · 全员群");
                case 4: return T("Jira Bot", "需求看板机器人");
                case 5: return T("HQ Security", "行政 · 门禁组");
                case 6: return T("Intern · #random", "实习生 · 摸鱼群");
                default: return T("Calendar Bot", "飞钉日程提醒");
            }
        }

        internal static string WorkChatBody(int kind, int floorNumber, BigEventKind bigEvent)
        {
            switch (kind)
            {
                case 100: return T("30s to 18:00! Lock all exit lifts!", "30秒后锁死电梯！今晚谁都不许走！");
                case 101: return T("17:59! Quick 5-min sync before leaving?", "17:59 了！下班前对齐 5 分钟颗粒度？");
                case 102: return T("WAIT—Boss actually signed a PTO slip?!", "警告！老板居然手滑批准了请假单？！");
                case 103: return T("Surprise Q4 review! Nobody clocks out!", "Q4 突击绩效面谈！一个都别想溜！");
                case 104:
                    if (bigEvent == BigEventKind.Blackout)
                        return T("Power out — grab a flashlight & ship!", "机房跳闸了，打手电继续写需求！");
                    if (bigEvent == BigEventKind.SprinklerFlood)
                        return T("Sprinklers burst! Ice floor — watch out!", "消防喷淋爆管！地板结冰注意防滑！");
                    if (bigEvent == BigEventKind.DeliveryStorm)
                        return T("Overtime takeout crates dropping in!", "加班盲盒空投到了，快去抢神器！");
                    if (bigEvent == BigEventKind.FireDrill)
                        return T("Fire drill! Lifts on turbo — escape now!", "消防演习！电梯极速模式趁乱跑路！");
                    return T("Mandatory Friday Team Building! 1.5x coins!", "周五强制团建！全员摸鱼币 1.5 倍！");
                case 0: return T("Got 5 mins to align on Q4 synergy? :)", "下班前简单过下新需求，真的很快 :)");
                case 1: return T("Who pushed to prod at 17:58?! Stay on!", "谁周五 17:58 合并的代码？！今晚封版！");
                case 2: return T("Free lukewarm pizza in 03F! Enjoy OT!", "20:00 免费夜宵已到茶水间，大家加油！");
                case 3: return T("Rush hour traffic is bad — work till 9!", "晚高峰打车不好打，不如在公司赋能！");
                case 4: return T("12 new P0 blockers assigned to you!", "刚给你指派了 12 个 P0 紧急线上单！");
                case 5: return T("Badge gates lock at 18:00:00 sharp.", "18:00 整准时锁死下班刷卡闸机。");
                case 6: return T("RUN!! Boss grabbed the Overtime Stamp!", "快跑！！老板拎着加班公章出会议室了！");
                default: return T("Reminder: 18:05 'Optional' Friday Retro", "日程：18:05《周五复盘与抓手闭环会》");
            }
        }
    }
}
