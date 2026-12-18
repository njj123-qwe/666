using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public struct GloveSkin
    {
        public readonly string Name;
        public readonly int Cost, Primary, Secondary, Cuff;

        public GloveSkin(string name, int cost, int primary, int secondary, int cuff)
        {
            Name = name;
            Cost = cost;
            Primary = primary;
            Secondary = secondary;
            Cuff = cuff;
        }
    }

    public struct BonusTitle
    {
        public readonly string Name;
        public readonly int Cost;

        public BonusTitle(string name, int cost)
        {
            Name = name;
            Cost = cost;
        }
    }

    public struct HeadgearItem
    {
        public readonly string Name;
        public readonly int Cost, Primary, Accent;

        public HeadgearItem(string name, int cost, int primary, int accent)
        {
            Name = name;
            Cost = cost;
            Primary = primary;
            Accent = accent;
        }
    }

    public struct CartSkinItem
    {
        public readonly string Name;
        public readonly int Cost, Primary, Accent, Glow;

        public CartSkinItem(string name, int cost, int primary, int accent, int glow)
        {
            Name = name;
            Cost = cost;
            Primary = primary;
            Accent = accent;
            Glow = glow;
        }
    }

    public struct PerkItem
    {
        public readonly string Name, Desc;
        public readonly int Cost, Accent;

        public PerkItem(string name, string desc, int cost, int accent)
        {
            Name = name;
            Desc = desc;
            Cost = cost;
            Accent = accent;
        }
    }

    // Durable out-of-round progression (lifetime coins, glove skins, bonus titles,
    // 9-floor exploration and combo discovery). Stored separately from StampBook
    // so existing 30-stamp albums remain 100% compatible.
    public sealed class CareerBook
    {
        private const string Leaf = "career-v1.txt";
        public static readonly GloveSkin[] Skins = {
            new GloveSkin("经典工装橙", 0,   0xf48c32, 0xc75c18, 0x266f73),
            new GloveSkin("摸鱼薄荷绿", 220, 0x3ecaa8, 0x1d8a74, 0x1e3852),
            new GloveSkin("黄金总监金", 450, 0xffcd46, 0xc98218, 0x2b2148),
            new GloveSkin("赛博霓虹紫", 360, 0xc95bff, 0x6f26b8, 0x132c4f),
            new GloveSkin("车手碳纤黑", 320, 0x3f4756, 0xe84838, 0x1b202b),
            new GloveSkin("停机坪迷彩", 520, 0x6da652, 0x3f6435, 0x4b4236)
        };
        public static readonly BonusTitle[] Titles = {
            new BonusTitle("批假大师", 180),
            new BonusTitle("地下漂移王", 260),
            new BonusTitle("中庭速降侠", 280),
            new BonusTitle("改装狂人", 320),
            new BonusTitle("总监克星", 420),
            new BonusTitle("反加班传奇", 600)
        };
        public static readonly HeadgearItem[] Headgears = {
            new HeadgearItem("默认工牌", 0,   0x475569, 0x94a3b8),
            new HeadgearItem("熬夜防蓝光墨镜", 160, 0x0f172a, 0x38bdf8),
            new HeadgearItem("卷王冲刺红头带", 240, 0xdc2626, 0xfef08a),
            new HeadgearItem("大厂基建安全帽", 300, 0xfacc15, 0x1e293b),
            new HeadgearItem("董事长至尊金冠", 550, 0xf59e0b, 0xff2438)
        };
        public static readonly CartSkinItem[] CartSkins = {
            new CartSkinItem("标准物业推车", 0,   0x1b7a78, 0xff842d, 0x334155),
            new CartSkinItem("996 烈焰超跑涂装", 220, 0xdc2626, 0xfacc15, 0xff5a2c),
            new CartSkinItem("董事长黄金座驾", 440, 0xd97706, 0xfff08a, 0xffc83b),
            new CartSkinItem("赛博架构黑客车", 340, 0x0f172a, 0x22d3ee, 0x38bdf8)
        };
        public static readonly PerkItem[] Perks = {
            new PerkItem("准点打卡员", "标准出勤配置 · 无额外被动", 0, 0x64748b),
            new PerkItem("爆破实习生", "开局自带微波炉 · 爆破 +35 币", 150, 0xff5a2c),
            new PerkItem("甩锅战神", "开局 +40 币 · 受击反震眩晕加速", 250, 0xa855f7),
            new PerkItem("摸鱼大师", "开局带咖啡渍 · 每次送达 +25 币", 350, 0x10b981),
            new PerkItem("资本家之友", "开局 +120 币 · 全局金币 +25%", 500, 0xf59e0b)
        };

        private readonly PlayerFiles files;
        public int LifetimeCoins { get; private set; }
        public int SpentCoins { get; private set; }
        public int AvailableCoins { get { return Math.Max(0, LifetimeCoins - SpentCoins); } }
        public int TotalDelivered { get; private set; }
        public int TotalApprovals { get; private set; }
        public int TotalDirectors { get; private set; }
        public int UnlockedSkinsMask { get; private set; }
        public int EquippedSkin { get; private set; }
        public int UnlockedTitlesMask { get; private set; }
        public int EquippedTitle { get; private set; }
        public int UnlockedHeadgearMask { get; private set; }
        public int EquippedHeadgear { get; private set; }
        public int UnlockedCartMask { get; private set; }
        public int EquippedCart { get; private set; }
        public int UnlockedPerksMask { get; private set; }
        public int EquippedPerk { get; private set; }
        public int VisitedFloorsMask { get; private set; }
        public int DiscoveredModsMask { get; private set; }
        public int CampaignClearedMask { get; private set; }
        public bool Unsaved { get; private set; }

        internal CareerBook(PlayerFiles files)
        {
            this.files = files;
            ResetDefaults();
            Load();
        }

        private void ResetDefaults()
        {
            LifetimeCoins = SpentCoins = TotalDelivered = TotalApprovals = TotalDirectors = 0;
            UnlockedSkinsMask = 1;
            EquippedSkin = 0;
            UnlockedTitlesMask = 0;
            EquippedTitle = -1;
            UnlockedHeadgearMask = 1;
            EquippedHeadgear = 0;
            UnlockedCartMask = 1;
            EquippedCart = 0;
            UnlockedPerksMask = 1;
            EquippedPerk = 0;
            VisitedFloorsMask = 0;
            DiscoveredModsMask = 0;
            CampaignClearedMask = 0;
        }

        public static int FloorBit(int floorNumber)
        {
            if (floorNumber == 2) return 9;
            var list = TowerFloor.Numbers;
            for (int i = 0; i < list.Count; ++i)
                if (list[i] == floorNumber) return i;
            return -1;
        }

        public int CampaignClearedCount() { return PopCount(CampaignClearedMask & 31); }

        public bool RecordCampaignClear(int stage)
        {
            if (stage < 1 || stage > 5) return false;
            int bit = 1 << (stage - 1);
            if ((CampaignClearedMask & bit) != 0) return true;
            CampaignClearedMask |= bit;
            return Save();
        }

        public GloveSkin ActiveSkin()
        {
            return Skins[EquippedSkin >= 0 && EquippedSkin < Skins.Length ? EquippedSkin : 0];
        }

        public string ActiveTitleOrNull()
        {
            if (EquippedTitle >= 0 && EquippedTitle < Titles.Length && (UnlockedTitlesMask & (1 << EquippedTitle)) != 0)
                return Titles[EquippedTitle].Name;
            return null;
        }

        public int VisitedFloorCount() { return PopCount(VisitedFloorsMask & ((1 << TowerFloor.Numbers.Count) - 1)); }
        public int DiscoveredModCount() { return PopCount(DiscoveredModsMask & 15); }

        private static int PopCount(int bits)
        {
            int n = 0;
            for (; bits != 0; bits &= bits - 1) ++n;
            return n;
        }

        public bool RecordRun(int earnedCoins, int delivered, int approvals, int directorsDown, int visitedFloorNumbersMask, int modsMask)
        {
            if (earnedCoins < 0) earnedCoins = 0;
            if (delivered < 0) delivered = 0;
            if (approvals < 0) approvals = 0;
            if (directorsDown < 0) directorsDown = 0;
            int validFloors = (1 << (TowerFloor.Numbers.Count + 1)) - 1;
            int beforeL = LifetimeCoins, beforeD = TotalDelivered, beforeA = TotalApprovals,
                beforeDir = TotalDirectors, beforeF = VisitedFloorsMask, beforeM = DiscoveredModsMask;
            LifetimeCoins = Math.Min(9999999, LifetimeCoins + earnedCoins);
            TotalDelivered = Math.Min(999999, TotalDelivered + delivered);
            TotalApprovals = Math.Min(999999, TotalApprovals + approvals);
            TotalDirectors = Math.Min(999999, TotalDirectors + directorsDown);
            VisitedFloorsMask |= visitedFloorNumbersMask & validFloors;
            DiscoveredModsMask |= modsMask & 63;
            if (LifetimeCoins == beforeL && TotalDelivered == beforeD && TotalApprovals == beforeA &&
                TotalDirectors == beforeDir && VisitedFloorsMask == beforeF && DiscoveredModsMask == beforeM)
                return true;
            return Save();
        }

        public bool BuyOrEquipSkin(int index)
        {
            if (index < 0 || index >= Skins.Length) return false;
            int bit = 1 << index;
            if ((UnlockedSkinsMask & bit) == 0)
            {
                int cost = Skins[index].Cost;
                if (AvailableCoins < cost) return false;
                SpentCoins += cost;
                UnlockedSkinsMask |= bit;
            }
            EquippedSkin = index;
            return Save();
        }

        public bool BuyOrEquipTitle(int index)
        {
            if (index == -1)
            {
                EquippedTitle = -1;
                return Save();
            }
            if (index < 0 || index >= Titles.Length) return false;
            int bit = 1 << index;
            if ((UnlockedTitlesMask & bit) == 0)
            {
                int cost = Titles[index].Cost;
                if (AvailableCoins < cost) return false;
                SpentCoins += cost;
                UnlockedTitlesMask |= bit;
            }
            EquippedTitle = EquippedTitle == index ? -1 : index;
            return Save();
        }

        public bool BuyOrEquipHeadgear(int index)
        {
            if (index < 0 || index >= Headgears.Length) return false;
            int bit = 1 << index;
            if ((UnlockedHeadgearMask & bit) == 0)
            {
                int cost = Headgears[index].Cost;
                if (AvailableCoins < cost) return false;
                SpentCoins += cost;
                UnlockedHeadgearMask |= bit;
            }
            EquippedHeadgear = index;
            return Save();
        }

        public bool BuyOrEquipCartSkin(int index)
        {
            if (index < 0 || index >= CartSkins.Length) return false;
            int bit = 1 << index;
            if ((UnlockedCartMask & bit) == 0)
            {
                int cost = CartSkins[index].Cost;
                if (AvailableCoins < cost) return false;
                SpentCoins += cost;
                UnlockedCartMask |= bit;
            }
            EquippedCart = index;
            return Save();
        }

        public bool BuyOrEquipPerk(int index)
        {
            if (index < 0 || index >= Perks.Length) return false;
            int bit = 1 << index;
            if ((UnlockedPerksMask & bit) == 0)
            {
                int cost = Perks[index].Cost;
                if (AvailableCoins < cost) return false;
                SpentCoins += cost;
                UnlockedPerksMask |= bit;
            }
            EquippedPerk = index;
            return Save();
        }

        private void Load()
        {
            FileRead status;
            string text = files.Read(Leaf, out status);
            if (status == FileRead.Valid && TryDecode(text)) { Unsaved = false; return; }
            if (status == FileRead.Missing) { Unsaved = false; return; }
            if (status == FileRead.Damaged || status == FileRead.Valid)
            {
                FileRead bakStatus;
                string bak = files.ReadBackup(Leaf, out bakStatus);
                if (bakStatus == FileRead.Valid && TryDecode(bak)) { Unsaved = false; return; }
                ResetDefaults();
                Unsaved = true;
                return;
            }
            Unsaved = true;
        }

        public bool Save()
        {
            FileRead status;
            string existing = files.Read(Leaf, out status);
            if (status == FileRead.Unavailable) { Unsaved = true; return false; }
            if (status == FileRead.Damaged || (status == FileRead.Valid && !IsValid(existing)))
                files.Quarantine(Leaf);
            bool ok = files.Write(Leaf, Encode());
            Unsaved = !ok;
            return ok;
        }

        private string Encode()
        {
            string body = string.Format(CultureInfo.InvariantCulture,
                "career4|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}|{11}|{12}|{13}|{14}|{15}|{16}|{17}",
                LifetimeCoins, SpentCoins, TotalDelivered, TotalApprovals, TotalDirectors,
                UnlockedSkinsMask, EquippedSkin, UnlockedTitlesMask, EquippedTitle,
                VisitedFloorsMask, DiscoveredModsMask, CampaignClearedMask,
                UnlockedHeadgearMask, EquippedHeadgear, UnlockedCartMask, EquippedCart,
                UnlockedPerksMask, EquippedPerk);
            return body + "|" + Hash(body) + "\n";
        }

        private static bool IsValid(string text)
        {
            int a, b, c, d, e, f, g, h, i, j, k, m, hm, eh, cm, ec, pm, ep;
            return Parse(text, out a, out b, out c, out d, out e, out f, out g, out h, out i, out j, out k, out m,
                out hm, out eh, out cm, out ec, out pm, out ep);
        }

        private bool TryDecode(string text)
        {
            int life, spent, del, app, dir, skins, eqSkin, titles, eqTitle, floors, mods, camp, headMask, eqHead, cartMask, eqCart, perkMask, eqPerk;
            if (!Parse(text, out life, out spent, out del, out app, out dir,
                out skins, out eqSkin, out titles, out eqTitle, out floors, out mods, out camp,
                out headMask, out eqHead, out cartMask, out eqCart, out perkMask, out eqPerk)) return false;
            LifetimeCoins = life;
            SpentCoins = spent;
            TotalDelivered = del;
            TotalApprovals = app;
            TotalDirectors = dir;
            UnlockedSkinsMask = skins | 1;
            EquippedSkin = eqSkin;
            UnlockedTitlesMask = titles;
            EquippedTitle = eqTitle;
            VisitedFloorsMask = floors;
            DiscoveredModsMask = mods;
            CampaignClearedMask = camp & 31;
            UnlockedHeadgearMask = headMask | 1;
            EquippedHeadgear = eqHead;
            UnlockedCartMask = cartMask | 1;
            EquippedCart = eqCart;
            UnlockedPerksMask = perkMask | 1;
            EquippedPerk = eqPerk;
            return true;
        }

        private static bool Parse(string text, out int life, out int spent, out int del, out int app, out int dir,
            out int skins, out int eqSkin, out int titles, out int eqTitle, out int floors, out int mods, out int camp,
            out int headMask, out int eqHead, out int cartMask, out int eqCart, out int perkMask, out int eqPerk)
        {
            life = spent = del = app = dir = skins = eqSkin = titles = eqTitle = floors = mods = camp = 0;
            headMask = cartMask = perkMask = 1;
            eqHead = eqCart = eqPerk = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();
            string[] parts = trimmed.Split('|');
            bool v1 = parts.Length == 13 && parts[0] == "career1" && parts[12].Length == 64;
            bool v2 = parts.Length == 14 && parts[0] == "career2" && parts[13].Length == 64;
            bool v3 = parts.Length == 18 && parts[0] == "career3" && parts[17].Length == 64;
            bool v4 = parts.Length == 20 && parts[0] == "career4" && parts[19].Length == 64;
            if (!v1 && !v2 && !v3 && !v4) return false;
            int hashIdx = v4 ? 19 : v3 ? 17 : v2 ? 13 : 12;
            string body = string.Join("|", parts, 0, hashIdx);
            if (!string.Equals(Hash(body), parts[hashIdx], StringComparison.Ordinal)) return false;
            var inv = CultureInfo.InvariantCulture;
            if (!int.TryParse(parts[1], NumberStyles.Integer, inv, out life) || life < 0 ||
                !int.TryParse(parts[2], NumberStyles.Integer, inv, out spent) || spent < 0 || spent > life ||
                !int.TryParse(parts[3], NumberStyles.Integer, inv, out del) || del < 0 ||
                !int.TryParse(parts[4], NumberStyles.Integer, inv, out app) || app < 0 ||
                !int.TryParse(parts[5], NumberStyles.Integer, inv, out dir) || dir < 0 ||
                !int.TryParse(parts[6], NumberStyles.Integer, inv, out skins) || skins < 0 ||
                !int.TryParse(parts[7], NumberStyles.Integer, inv, out eqSkin) || eqSkin < 0 || eqSkin >= Skins.Length ||
                !int.TryParse(parts[8], NumberStyles.Integer, inv, out titles) || titles < 0 ||
                !int.TryParse(parts[9], NumberStyles.Integer, inv, out eqTitle) || eqTitle < -1 || eqTitle >= Titles.Length ||
                !int.TryParse(parts[10], NumberStyles.Integer, inv, out floors) || floors < 0 ||
                !int.TryParse(parts[11], NumberStyles.Integer, inv, out mods) || mods < 0)
                return false;
            if ((v2 || v3 || v4) && (!int.TryParse(parts[12], NumberStyles.Integer, inv, out camp) || camp < 0))
                return false;
            if (v3 || v4)
            {
                if (!int.TryParse(parts[13], NumberStyles.Integer, inv, out headMask) || headMask < 0 ||
                    !int.TryParse(parts[14], NumberStyles.Integer, inv, out eqHead) || eqHead < 0 || eqHead >= Headgears.Length ||
                    !int.TryParse(parts[15], NumberStyles.Integer, inv, out cartMask) || cartMask < 0 ||
                    !int.TryParse(parts[16], NumberStyles.Integer, inv, out eqCart) || eqCart < 0 || eqCart >= CartSkins.Length)
                    return false;
            }
            if (v4)
            {
                if (!int.TryParse(parts[17], NumberStyles.Integer, inv, out perkMask) || perkMask < 0 ||
                    !int.TryParse(parts[18], NumberStyles.Integer, inv, out eqPerk) || eqPerk < 0 || eqPerk >= Perks.Length)
                    return false;
            }
            return true;
        }

        private static string Hash(string body)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "");
        }
    }
}
