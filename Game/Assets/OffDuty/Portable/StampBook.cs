using System;
using System.Globalization;
using System.Text;
using System.Security.Cryptography;

namespace OffDuty.Play
{
    // One page per Windows profile, never a network credential or a combat stat.
    public sealed class StampBook
    {
        public const int Count = 30, Valid = (1 << Count) - 1;
        public const int Snitch = 23, Boss = 24, Rescue = 25, Reflect = 26, Chair = 27, Sweep = 28, Relay = 29;
        private const string Leaf = "staff-album-v1.txt";
        private static readonly string[] Titles = {
            "废稿纸团", "连发订书机", "公章重炮", "碎纸喷筒",
            "疾行跑鞋", "铁饭碗工牌", "快拆手套",
            "传送胶带", "回弹盾", "遥控办公椅", "特浓咖啡",
            "回转夜宵", "本人拒收", "集体午休", "一键散会", "直播同框", "顺风下班",
            "食堂秘方", "失物清单", "带薪午觉", "会议纪要", "直播花絮", "天台日记",
            "告密精落网", "黄金甩锅", "替你解围", "请您笑纳", "连椅带人", "一个不落", "同事签收"
        };
        private static readonly string[] Clues = {
            "空手右键扔纸团", "捡到蓝色订书机", "捡到红色公章炮", "捡到紫色喷筒",
            "暗室里找一双鞋", "暗室里找一张工牌", "暗室里找快拆手套",
            "拿到一卷黄胶带", "拿到一面回弹盾", "拿到一个遥控器", "拿到一杯特浓咖啡",
            "接到回转餐盘", "用分拣口滑送同事", "踩月亮让反派睡着", "踩讲台召集同事", "让同事入镜", "踩开天台风道",
            "去食堂暗室拿档案", "去快递暗室拿档案", "去午休暗室拿档案", "去会场暗室拿档案", "去直播暗室拿档案", "去花园暗室拿档案",
            "赶走告密精", "捡老板掉的金锅", "替队友清除减速", "开盾反弹攻击", "用滑椅撞反派", "送走全部同事", "接住队友滑来的椅子"
        };
        private static readonly string[] Files = {
            "画饼加水，够吃一年", "老板的良心，未找到", "正在梦里办公", "一致决定下次再议", "老板忘了关麦", "周报被风吹跑了"
        };
        public static string Note(int id)
        {
            return id >= 17 && id <= 22 ? Files[id-17] : Clue(id);
        }
        public static int Gun(Weapon weapon) { return weapon == Weapon.Pan ? Boss : (int)weapon; }
        private static readonly int[] Levels = { 0,5,12,20,28,30 };
        private static readonly string[] Ranks = { "见习搭子","溜号能手","摸鱼达人","救场队长","准点之星","全勤收藏家" };
        public static int Level(int mask)
        {
            int amount = Size(mask);
            int i = 0;
            while (i+1 < Levels.Length && amount >= Levels[i+1]) ++i;
            return i;
        }
        public static string Grade(int level) { return Ranks[level]; }
        public static int Needed(int level) { return Levels[Math.Min(Levels.Length-1, level+1)]; }
        private readonly PlayerFiles files;
        public int Mask { get; private set; }
        public bool Unsaved { get; private set; }
        internal bool Dirty { get; private set; }
        public static string Title(int i) { return Titles[i]; }
        public static string Clue(int i) { return Clues[i]; }
        public static int Department(int n)
        {
            switch(n) { case 3: return 0; case 8: return 1; case 12: return 2; case 16: return 3;
                case 23: return 4; case 38: return 5; default: return -1; }
        }

        // Derive personal hints locally. In particular a host has access to
        // the unopened locker, a guest does not. Their hints must agree.
        public static int OnFloor(DepartmentState room,int owned)
        {
            if(room.Number==0) return 0;
            int n=Department(room.Number);
            int clues=(1<<Gun(room.Weapon)) | (1<<(6+(int)room.Item));
            if(n>=0) clues|=1<<(11+n);
            if(room.Snitch.Alive) clues|=1<<Snitch;
            if(room.Boss.OutAt>0) clues|=1<<Boss;
            if(room.Found)
            {
                clues|=(1<<(3+(int)room.Wear)) | (1<<(6+(int)room.Spare));
                if(n>=0) clues|=1<<(17+n);
            }
            return clues & ~owned;
        }

        public static int Size(int bits)
        {
            int n = 0;
            for (bits &= Valid; bits != 0; bits &= bits - 1) ++n;
            return n;
        }

        internal StampBook(PlayerFiles files)
        {
            this.files = files;
            int bits;
            FileRead status;
            if (Read(out bits, out status))
            {
                Mask = bits;
                if (status == FileRead.Damaged) Dirty = true;
            }
            else Unsaved = true;
        }

        private static string Encode(int bits)
        {
            var code = "OD1-" + bits.ToString("X8", CultureInfo.InvariantCulture);
            using (var sha = SHA256.Create())
                return code + "-" + BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(code))).Replace("-", "");
        }

        private static bool Parse(string s, out int bits)
        {
            bits = 0;
            return s != null && s.Length == 77 && int.TryParse(s.Substring(4, 8), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out bits) && (bits & ~Valid) == 0 && Encode(bits) == s;
        }

        private bool Read(out int bits, out FileRead primaryStatus)
        {
            string s = files.Read(Leaf, out primaryStatus);
            bits = 0;
            if (primaryStatus == FileRead.Valid && Parse(s, out bits)) return true;
            if (primaryStatus == FileRead.Missing)
            {
                FileRead bakStatus;
                string bak = files.ReadBackup(Leaf, out bakStatus);
                if (bakStatus == FileRead.Valid && Parse(bak, out bits)) return true;
                bits = 0;
                return true;
            }
            if (primaryStatus == FileRead.Valid) primaryStatus = FileRead.Damaged;
            if (primaryStatus == FileRead.Damaged)
            {
                FileRead bakStatus;
                string bak = files.ReadBackup(Leaf, out bakStatus);
                if (bakStatus == FileRead.Valid && Parse(bak, out bits)) return true;
            }
            bits = 0;
            return false;
        }

        internal void Record(int bits)
        {
            bits &= Valid;
            if ((bits & ~Mask) == 0) return;
            Mask |= bits;
            Dirty = true;
        }

        public void Add(int bits)
        {
            bits &= Valid;
            if ((bits & ~Mask) == 0) return;
            Mask |= bits;
            Dirty = true;
            Save();
        }

        public bool Save()
        {
            int other;
            FileRead primaryStatus;
            if (!Read(out other, out primaryStatus))
            {
                if (primaryStatus == FileRead.Damaged)
                {
                    // Quarantine corrupt primary so new session stamps are never lost.
                    files.Quarantine(Leaf);
                    Unsaved = !files.Write(Leaf, Encode(Mask));
                    if (!Unsaved) Dirty = false;
                    return !Unsaved;
                }
                Unsaved = true;
                return false;
            }
            Mask |= other;
            bool needsWrite = other != Mask || primaryStatus == FileRead.Damaged ||
                (primaryStatus == FileRead.Missing && Mask != 0);
            if (primaryStatus == FileRead.Damaged) files.Quarantine(Leaf);
            Unsaved = needsWrite && !files.Write(Leaf, Encode(Mask));
            if (!Unsaved) Dirty = false;
            return !Unsaved;
        }
    }
}
