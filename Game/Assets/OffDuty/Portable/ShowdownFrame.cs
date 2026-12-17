using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    [Flags]
    public enum KitKeys : byte { None = 0, Tool = 1, Weapon = 2, Wear = 4 }
    public enum Weapon : byte { Paper, Stapler, Cannon, Shredder, Pan }
    public enum Workwear : byte { None, Shoes, Badge, Gloves }
    public enum Supply : byte { None, Tape, Bubble, Remote, Coffee }
    public enum Strike : byte { Waiting, Report, Pie, Seal, Trick }
    public enum Bulletin : byte
    {
        None, Armory, Equipped, Found, BagFull, NoSpace, NoTarget, Placed, Guard, Call, Rush,
        Secret, Banquet, Return, Nap, Dismiss, Live, Gust, Hit, Reported, Blocked, Rescued,
        Interrupt, SnitchDown, ChiefDown, ChairHit, NoWeapon, NoWear, NoTool, Miss, Rebound, Archive, Jackpot,
        CalledBoss, Approved, Shortcut, Rail, Alight, RivalDown, Bait, PassBack, Asleep, Hide, FakeWork, Confused, Camera, Dash
    }

    // All times are on the 50 Hz host clock. Values returned to a renderer are copies.
    public struct StaffKit
    {
        public Weapon Weapon;
        public Workwear Wear;
        public Supply Item;
        public int Album, FiredAt, ReadyAt, HurtAt, GuardUntil, RushUntil, SlowUntil, ArmorReady;
        public int StoryAt, HitAt, FoundAt, RailAt;
        public Bulletin Story;
        public bool Has(int bit) { return bit >= 0 && bit < StampBook.Count && (Album & (1 << bit)) != 0; }
        public bool Hurt(int tick) { return SlowUntil > tick; }
        public bool Recovering(int tick) { return SlowUntil > 0 && tick >= SlowUntil && tick < SlowUntil + ShowdownTuning.RecoveryTicks; }
        internal double Stride(int tick)
        {
            if (RailAt > 0) return 0;
            double scale = Wear == Workwear.Shoes ? 1.19 : 1;
            if (RushUntil > tick) scale += .37;
            return Hurt(tick) ? scale * .54 : scale;
        }
        public bool Shield(int tick) { return GuardUntil > tick || Wear == Workwear.Badge && ArmorReady <= tick; }
    }

    public struct Manager
    {
        public PlanPoint Position, Aim;
        public double Yaw;
        public int Health, Maximum, Wakes, WindUp, Ready, Stunned, HitAt, OutAt, Impact;
        public Strike Attack;
        public bool Walking;
        public bool Alive { get { return Health > 0; } }
        public bool Active(int tick) { return Alive && tick >= Wakes; }
        public int ImpactAt { get { return WindUp + Duration(Attack); } }
        public static int Duration(Strike move)
        {
            return move == Strike.Report ? 76 : move == Strike.Seal ? 72 : move == Strike.Trick ? 62 : 54;
        }
    }

    public struct DepartmentState
    {
        public int Number, DoorTick, FeatureAt, WeaponMask, ItemMask, LockerMask, SpareMask;
        public int EffectAt, ImpactAt;
        public PlanPoint Effect, Impact;
        public Weapon Weapon;
        public Workwear Wear;
        public Supply Item, Spare;
        public Manager Snitch, Boss;
        public Deputy Left, Right;
        public int SignedAt, ClashAt;
        public bool Forged;
        public Mishap Clash;
        public Role Instigator, Victim;
        public PlanPoint ClashHere;
        public bool Approved { get { return SignedAt > 0; } }
        public Manager Actor(int index)
        {
            return index == 0 ? Snitch : index == 1 ? Boss : index == 2 ? Left.Body : Right.Body;
        }
        public Role Job(int index)
        {
            return index == 0 ? Role.Snitch : index == 1 ? Role.Boss : index == 2 ? Left.Role : Right.Role;
        }
        public bool Applause(int tick)
        {
            return Boss.Alive && (Left.Guarding(tick) || Right.Guarding(tick));
        }
        public bool Found { get { return DoorTick != 0; } }
        public bool Prize(int tick) { return Boss.OutAt != 0 && tick - Boss.OutAt >= 26; }
        public bool Wind(int tick) { return Number == 38 && FeatureAt != 0 && tick - FeatureAt < 400; }
        public bool Ready(int tick)
        {
            if (FeatureAt == 0) return true;
            return tick - FeatureAt >= (Number == 8 ? 125 : Number == 3 ? 270 :
                Number == 23 ? 350 : Number == 38 ? 425 : 600);
        }
    }

    public struct TapeStrip
    {
        public int Floor, Until;
        public double Yaw;
        public PlanPoint Center;
        public bool Contains(PlanPoint p)
        {
            var d = p - Center;
            var u = PlanPoint.Forward(Yaw);
            return Math.Abs(d.X * u.X + d.Y * u.Y) <= 1.94 && Math.Abs(d.X * u.Y - d.Y * u.X) <= .83;
        }
        public static bool Fits(FloorMap map, PlanPoint from, double yaw)
        {
            var end = from + PlanPoint.Forward(yaw) * 4.12;
            return map.CanPass(from, end, .82) && !map.Delivery.IntersectsSweep(from, end, .82) &&
                !map.BlueLift.IntersectsSweep(from, end, .82);
        }
    }

    public struct PaperShot
    {
        public int Floor, Owner, Born;
        public bool Pie;
        internal bool Returning;
        internal int Struck, BurstId;
        public Weapon Weapon;
        public PlanPoint Position;
        public double Yaw;
        public double Speed { get { return Pie ? 8.6 : Weapon == Weapon.Stapler ? 30 :
            Weapon == Weapon.Cannon ? 17 : Weapon == Weapon.Pan ? 24 : Weapon == Weapon.Shredder ? 23 : 21; } }
        public int Life { get { return Pie ? 100 : Weapon == Weapon.Pan ? 70 : Weapon == Weapon.Shredder ? 18 : Weapon == Weapon.Stapler ? 31 : 48; } }
    }

    public sealed class ShowdownFrame
    {
        public const int Limit = 32;
        private readonly StaffKit[] crew;
        private readonly DepartmentState[] rooms;
        private readonly TapeStrip[] strips;
        private readonly PaperShot[] shots;
        public readonly int ShotCount;
        public int Count { get { return crew.Length; } }
        public StaffKit Kit(int slot) { return crew[slot]; }
        public TapeStrip Strip(int slot) { return strips[slot]; }
        public DepartmentState Floor(int floor) { return rooms[floor]; }
        public PaperShot Shot(int index) { return shots[index]; }

        internal ShowdownFrame(StaffKit[] crew, DepartmentState[] rooms, TapeStrip[] strips,
            PaperShot[] shots, int count, bool copy)
        {
            ShotCount = count;
            if (copy)
            {
                this.crew = (StaffKit[])crew.Clone();
                this.rooms = (DepartmentState[])rooms.Clone();
                this.strips = (TapeStrip[])strips.Clone();
                this.shots = count == 0 ? Empty : new PaperShot[count];
                if (count != 0) Array.Copy(shots, this.shots, count);
            }
            else
            {
                this.crew = crew;
                this.rooms = rooms;
                this.strips = strips;
                this.shots = shots;
            }
        }

        private static readonly PaperShot[] Empty = new PaperShot[0];
    }
}
