using System;

namespace OffDuty.Play
{
    // Roles describe office behaviour. A deputy's place in the cast is separate
    // from its role, which is drawn only when the team opens that floor.
    public enum Role : byte { None, Credit, Flatter, Blame, Meeting, Monitor, Overtime, Snitch, Boss, Director }
    public enum Trait : byte { None, Sleeper, Racer, Lost, Shy, Slacker, Workaholic, Clinger }
    public enum Detour : byte { None, WrongLift, Credit, Meeting }
    public enum Mishap : byte
    {
        None, Seal, Pie, Photo, Deflect, Meeting, Charge, Bubble, Applause, Credit, Bait, Disguise,
        Taped, Ricochet, Rocket, Foam, Chute, Director,
        Explosion, CoffeeSlip, Grappled, AlleyOop
    }

    public struct Deputy
    {
        public Role Role;
        public Manager Body;
        public int Until;
        public bool Working(int tick) { return Body.Active(tick) && Body.Stunned <= tick && Until > tick; }
        public bool Guarding(int tick) { return Role == Role.Flatter && Working(tick); }
        public const double CameraRadius = 2.45;
    }

    public static class OfficeComedy
    {
        public static string Name(Role kind)
        {
            switch (kind)
            {
                case Role.Credit: return "抢功精";
                case Role.Flatter: return "马屁精";
                case Role.Blame: return "甩锅王";
                case Role.Meeting: return "会议狂魔";
                case Role.Monitor: return "监控狂";
                case Role.Overtime: return "卷王";
                case Role.Snitch: return "告密精";
                case Role.Boss: return "画饼老板";
                case Role.Director: return "KPI 总监";
                default: return "同事";
            }
        }

        public static string Nick(Trait kind)
        {
            switch (kind)
            {
                case Trait.Sleeper: return "带薪睡神";
                case Trait.Racer: return "转椅车神";
                case Trait.Lost: return "路痴";
                case Trait.Shy: return "社恐";
                case Trait.Slacker: return "摸鱼高手";
                case Trait.Workaholic: return "死忠卷王";
                case Trait.Clinger: return "抱柱社恐";
                default: return "";
            }
        }

        public static string Habit(Trait kind)
        {
            switch (kind)
            {
                case Trait.Sleeper: return "拖着走，鼻涕泡催眠追兵";
                case Trait.Racer: return "滑椅撞沙发，再加一脚油";
                case Trait.Lost: return "途中松手，会往蓝梯跑";
                case Trait.Shy: return "遇老板钻纸箱，掩护拖行";
                case Trait.Slacker: return "被盯上就敲键盘，骗过老板";
                case Trait.Workaholic: return "松手就冲回工位改 PPT，快用滑椅送走";
                case Trait.Clinger: return "经过家具就抱住不放，滑走挣脱爆奖金";
                default: return "";
            }
        }

        public static int Display(Trait kind)
        {
            return kind == Trait.Shy ? 146 : kind == Trait.Slacker ? 110 :
                   kind == Trait.Lost || kind == Trait.Workaholic ? 78 :
                   kind == Trait.Sleeper || kind == Trait.Clinger ? 69 : 52;
        }

        public static string Tip(Role role)
        {
            switch (role)
            {
                case Role.Credit: return "抢滑椅送绿梯，扔纸团骗走他";
                case Role.Flatter: return "鼓掌替老板挡一击，先打断他";
                case Role.Blame: return "举锅转嫁攻击，借他砸老板";
                case Role.Meeting: return "开会拉人，老板也得来";
                case Role.Monitor: return "拍照告状，骗他拍自己人";
                case Role.Overtime: return "越晚冲得越快，借他撞人";
                case Role.Snitch: return "躲开扇形，骗他拍到老板";
                case Role.Boss: return "站请假单，红圈锁定就跑";
                case Role.Director: return "躲激光扇形与红圈，打跑爆大奖";
                default: return "";
            }
        }

        public static string Punchline(DepartmentState d)
        {
            string from = Name(d.Instigator);
            string who = Name(d.Victim);
            switch (d.Clash)
            {
                case Mishap.Seal: return "加班章盖在了" + who + "头上！";
                case Mishap.Pie: return who + "吃到了老板画的饼！";
                case Mishap.Photo: return from + "举报了" + who + "！";
                case Mishap.Deflect: return "这口锅，" + who + "接了！";
                case Mishap.Meeting: return who + "被拉去开会了！";
                case Mishap.Charge: return "卷王撞飞了" + who + "！";
                case Mishap.Bubble: return who + "被鼻涕泡催眠了…";
                case Mishap.Applause: return "马屁精替老板挡了一下！";
                case Mishap.Credit: return "抢功精帮忙送人，绿梯前接手！";
                case Mishap.Bait: return "抢功精抱走了你的废稿！";
                case Mishap.Disguise: return "老板以为大家还在上班！";
                case Mishap.Taped: return who + "被胶带五花大绑了！";
                case Mishap.Ricochet: return "金锅连环弹飞了" + who + "！";
                case Mishap.Rocket: return "火箭转椅呼啸着撞飞了" + who + "！";
                case Mishap.Foam: return who + "踩进灭火泡沫摔了个仰面朝天！";
                case Mishap.Chute: return "同事坐着中庭滑道直降下一层！";
                case Mishap.Director: return "KPI 总监突击查岗，全场警报！";
                case Mishap.Explosion: return "过载微波炉“叮”一声把半屋子人掀翻了！";
                case Mishap.CoffeeSlip: return who + "踩中滚烫咖啡渍原地劈叉！";
                case Mishap.Grappled: return "工牌伸缩抓钩一把把目标扯了回来！";
                case Mishap.AlleyOop: return "空中抛接同事，丝滑空接得分！";
                default: return "";
            }
        }

        public static string ComboName(ComboMod mod)
        {
            switch (mod)
            {
                case ComboMod.StunStapler: return "定身枪";
                case ComboMod.RicochetPan: return "连续反弹神锅";
                case ComboMod.RocketChair: return "火箭座椅";
                case ComboMod.JetCart: return "喷射推车";
                case ComboMod.Overclock: return "武器超频";
                case ComboMod.MagnetCart: return "磁吸推车";
                default: return "";
            }
        }

        public static string ComboRecipe(ComboMod mod)
        {
            switch (mod)
            {
                case ComboMod.StunStapler: return "订书机 + 胶带 · 命中原地定身";
                case ComboMod.RicochetPan: return "金锅 + 回弹盾 · 连续弹射追击";
                case ComboMod.RocketChair: return "办公椅 + 风机 · 滑椅高速喷射撞飞";
                case ComboMod.JetCart: return "推车 + 灭火器 · Shift/G 喷泡沫漂移";
                case ComboMod.Overclock: return "售货机超频核心 · 武器伤害+1且射速更快";
                case ComboMod.MagnetCart: return "售货机磁吸套件 · 推车自动吸附近同事";
                default: return "";
            }
        }

        public static string BigEventTitle(BigEventKind kind)
        {
            switch (kind)
            {
                case BigEventKind.TeamBuilding: return "突发事件 · 全员紧急团建！";
                case BigEventKind.FireDrill: return "突发事件 · 全楼消防演习！";
                case BigEventKind.YearEndAudit: return "突发事件 · 年终突击检查！";
                case BigEventKind.Blackout: return "突发事件 · 全楼跳闸大停电！";
                case BigEventKind.SprinklerFlood: return "突发事件 · 消防喷淋冰面漂移！";
                case BigEventKind.DeliveryStorm: return "突发事件 · 加班外卖盲盒空投雨！";
                default: return "";
            }
        }

        public static string BigEventHint(BigEventKind kind)
        {
            switch (kind)
            {
                case BigEventKind.TeamBuilding: return "全员加速 · 沙发弹力翻倍 · 赚币 ×1.5";
                case BigEventKind.FireDrill: return "蓝梯极速换层 · 反派集体慌乱撤退";
                case BigEventKind.YearEndAudit: return "KPI 总监空降查岗 · 打跑必爆 200 币与改装！";
                case BigEventKind.Blackout: return "全图断电仅剩手电 · 花式分额外 +50%！";
                case BigEventKind.SprinklerFlood: return "全地板变超滑冰面 · 漂移加速爽翻天！";
                case BigEventKind.DeliveryStorm: return "盲盒空投砸晕反派 · 碰箱领高危整活道具！";
                default: return "";
            }
        }

        public static string HighlightText(HighlightKind kind, int count)
        {
            switch (kind)
            {
                case HighlightKind.ApprovedRail: return "本局最离谱：骗老板亲手批假，还坐着摄影滑轨溜了！";
                case HighlightKind.DirectorDown: return "本局最离谱：正面干翻空降 KPI 总监，顺走全额奖金！";
                case HighlightKind.RocketStrike: return "本局最离谱：火箭转椅高速起飞，沿途撞飞 " + Math.Max(1, count) + " 个反派！";
                case HighlightKind.RicochetChain: return "本局最离谱：一口神锅连续弹射 " + Math.Max(2, count) + " 次，反派集体背锅！";
                case HighlightKind.StunBoss: return "本局最离谱：胶带定身枪把老板五花大绑在走廊里！";
                case HighlightKind.JetDrift: return "本局最离谱：灭火器喷射推车一路漂移，追兵全滑倒！";
                case HighlightKind.ChuteDrop: return "本局最离谱：从中庭跨层滑道直接把同事滑进了下一层！";
                case HighlightKind.RelayHero: return "本局最离谱：花式滑椅丝滑接力，全队配合拉满！";
                case HighlightKind.Crossfire: return "本局最离谱：借刀反派互相坑害了 " + Math.Max(1, count) + " 次！";
                case HighlightKind.Shopaholic: return "本局最离谱：售货机狂买 " + Math.Max(1, count) + " 次改装，武装到牙齿下班！";
                case HighlightKind.AlleyOop: return "本局最离谱：队友跨桌空中抛接同事 " + Math.Max(1, count) + " 次，堪称职场灌篮！";
                case HighlightKind.MicrowaveBlast: return "本局最离谱：一只过载微波炉“叮”一声轰飞 " + Math.Max(2, count) + " 个职场反派！";
                case HighlightKind.GrappleSave: return "本局最离谱：工牌抓钩上演极限隔空捞人 " + Math.Max(1, count) + " 次！";
                case HighlightKind.FriendlyChaos: return "本局最离谱：高危整活误伤队友 " + Math.Max(1, count) + " 次，友谊的小船当场翻了！";
                case HighlightKind.StyleGod: return "本局最离谱：花式操作拉满 SSS 摸鱼之神评级，赏金直接翻倍！";
                case HighlightKind.CeoDefeated: return "本局最离谱：50F 屋顶三阶段干翻加班总裁机甲，乘直升机光荣下班！";
                case HighlightKind.ForkliftKo: return "本局最离谱：在 B2 地下仓库召唤暴走叉车，把反派全撞飞了！";
                default: return "";
            }
        }

        public static string FloorTitle(int number)
        {
            switch (number)
            {
                case 1: return "B1 地下停车场";
                case 2: return "B2 地下物流仓库";
                case 3: return "03F 深夜食堂";
                case 8: return "08F 快递部";
                case 12: return "12F 午休中心";
                case 16: return "16F 大会场";
                case 23: return "23F 直播间";
                case 28: return "28F 公司中庭";
                case 38: return "38F 空中花园";
                case 50: return "50F 屋顶停机坪";
                default: return number.ToString("00") + "F 办公层";
            }
        }
    }
}
