namespace OffDuty.Play
{
    // Roles describe office behaviour. A deputy's place in the cast is separate
    // from its role, which is drawn only when the team opens that floor.
    public enum Role : byte { None, Credit, Flatter, Blame, Meeting, Monitor, Overtime, Snitch, Boss }
    public enum Trait : byte { None, Sleeper, Racer, Lost, Shy, Slacker }
    public enum Detour : byte { None, WrongLift, Credit, Meeting }
    public enum Mishap : byte { None, Seal, Pie, Photo, Deflect, Meeting, Charge, Bubble, Applause, Credit, Bait, Disguise }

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
                default: return "";
            }
        }

        public static int Display(Trait kind)
        {
            return kind == Trait.Shy ? 146 : kind == Trait.Slacker ? 110 :
                   kind == Trait.Lost ? 78 : kind == Trait.Sleeper ? 69 : 52;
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
                default: return "";
            }
        }
    }
}
