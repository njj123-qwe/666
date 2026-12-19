using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    [Flags]
    public enum KitKeys : byte { None = 0, Tool = 1, Weapon = 2, Wear = 4, Shop1 = 8, Shop2 = 16, Shop3 = 32 }
    public enum Weapon : byte { Paper, Stapler, Cannon, Shredder, Pan }
    public enum Workwear : byte { None, Shoes, Badge, Gloves }
    public enum Supply : byte { None, Tape, Bubble, Remote, Coffee, Microwave, CoffeeSpill, Grapple }
    public enum EmoteKind : byte { None = 0, Help = 1, Catch = 2, Boss = 3, Sorry = 4, GoLift = 5, Nice = 6 }
    public enum ShopOffer : byte
    {
        WeaponMod = 0, MobilityMod = 1, SupplyPack = 2,
        Microwave = 3, CoffeeSpill = 4, Grapple = 5,
        Overclock = 6, MagnetCart = 7, CoffeeRush = 8
    }
    public enum ChaosPropKind : byte { None = 0, Microwave = 1, CoffeeSpill = 2, GrappleBeam = 3, BlastWave = 4, DeliveryCrate = 5 }
    public enum Strike : byte { Waiting, Report, Pie, Seal, Trick, Laser, Audit }
    [Flags]
    public enum ComboMod : byte
    {
        None = 0, StunStapler = 1, RicochetPan = 2, RocketChair = 4, JetCart = 8,
        Overclock = 16, MagnetCart = 32
    }
    public enum BigEventKind : byte
    {
        None = 0, TeamBuilding = 1, FireDrill = 2, YearEndAudit = 3,
        Blackout = 4, SprinklerFlood = 5, DeliveryStorm = 6
    }
    public enum HighlightKind : byte
    {
        None = 0, ApprovedRail = 1, RocketStrike = 2, StunBoss = 3, RicochetChain = 4,
        JetDrift = 5, ChuteDrop = 6, DirectorDown = 7, RelayHero = 8, Crossfire = 9, Shopaholic = 10,
        AlleyOop = 11, MicrowaveBlast = 12, GrappleSave = 13, FriendlyChaos = 14, StyleGod = 15,
        CeoDefeated = 16, ForkliftKo = 17
    }
    public enum Bulletin : byte
    {
        None, Armory, Equipped, Found, BagFull, NoSpace, NoTarget, Placed, Guard, Call, Rush,
        Secret, Banquet, Return, Nap, Dismiss, Live, Gust, Hit, Reported, Blocked, Rescued,
        Interrupt, SnitchDown, ChiefDown, ChairHit, NoWeapon, NoWear, NoTool, Miss, Rebound, Archive, Jackpot,
        CalledBoss, Approved, Shortcut, Rail, Alight, RivalDown, Bait, PassBack, Asleep, Hide, FakeWork, Confused, Camera, Dash,
        BuyMod, BuyMobility, BuySupply, NoCoins, ComboStun, ComboPan, ComboChair, ComboCart,
        JetBoost, DriftPad, ChuteSend, ChuteDrop, RotorWind, CrossHelp,
        EventParty, EventDrill, EventAudit, DirectorIn, DirectorDown, AuditLaser, AuditWave, Taped,
        ThrowMicrowave, MicrowaveBoom, SpillPlaced, Slipped, GrappleYank, AlleyOop, FriendlyBlast,
        ShopReroll, WeaponOverclock, EmotePing, StyleUp, CoworkerToss,
        EventBlackout, EventSprinkler, EventDelivery, ForkliftRam, CrateLoot,
        CeoPhase2, CeoPhase3, CeoDown, WorkaholicBolt, ClingerPop
    }

    public struct CampaignLoadout
    {
        public Weapon Weapon;
        public byte WeaponTier;
        public Workwear Wear;
        public Supply Item;
        public ComboMod Mods;
        public int Coins, StylePoints, Album;

        public static CampaignLoadout FromKit(StaffKit kit)
        {
            return new CampaignLoadout
            {
                Weapon = kit.Weapon,
                WeaponTier = kit.WeaponTier,
                Wear = kit.Wear,
                Item = kit.Item,
                Mods = kit.Mods,
                Coins = kit.Coins,
                StylePoints = kit.StylePoints,
                Album = kit.Album
            };
        }
    }

    // All times are on the 50 Hz host clock. Values returned to a renderer are copies.
    public struct StaffKit
    {
        public Weapon Weapon;
        public Workwear Wear;
        public Supply Item;
        public ComboMod Mods;
        public int Album, FiredAt, ReadyAt, HurtAt, GuardUntil, RushUntil, SlowUntil, ArmorReady;
        public int StoryAt, HitAt, FoundAt, RailAt;
        public int Coins, StylePoints, JetUntil, BoostUntil;
        public int TumbleUntil, SlipUntil, EmoteAt, ChaosHits;
        public EmoteKind Emote;
        public byte WeaponTier;
        public Bulletin Story;
        public bool Has(int bit) { return bit >= 0 && bit < StampBook.Count && (Album & (1 << bit)) != 0; }
        public bool HasMod(ComboMod mod) { return (Mods & mod) != 0; }
        public bool Hurt(int tick) { return SlowUntil > tick; }
        public bool Tumbling(int tick) { return TumbleUntil > tick; }
        public bool Slipping(int tick) { return SlipUntil > tick; }
        public bool Downed(int tick) { return SlowUntil > tick && TumbleUntil - tick > 65; }
        public bool EmoteActive(int tick) { return Emote != EmoteKind.None && EmoteAt > 0 && tick - EmoteAt < ShowdownTuning.EmoteDurationTicks; }
        public bool Recovering(int tick) { return SlowUntil > 0 && tick >= SlowUntil && tick < SlowUntil + ShowdownTuning.RecoveryTicks; }
        public int StyleGrade()
        {
            return StylePoints >= 700 ? 5 : StylePoints >= 450 ? 4 : StylePoints >= 280 ? 3 :
                StylePoints >= 150 ? 2 : StylePoints >= 60 ? 1 : 0;
        }
        public double StyleMultiplier()
        {
            switch (StyleGrade())
            {
                case 5: return 2.00;
                case 4: return 1.75;
                case 3: return 1.50;
                case 2: return 1.30;
                case 1: return 1.15;
                default: return 1.00;
            }
        }
        public static string StyleGradeName(int grade)
        {
            switch (grade)
            {
                case 5: return "SSS";
                case 4: return "S";
                case 3: return "A";
                case 2: return "B";
                case 1: return "C";
                default: return "D";
            }
        }
        public static int StyleNextThreshold(int grade)
        {
            switch (grade)
            {
                case 0: return 60;
                case 1: return 150;
                case 2: return 280;
                case 3: return 450;
                case 4: return 700;
                default: return 700;
            }
        }
        public static int StylePrevThreshold(int grade)
        {
            switch (grade)
            {
                case 1: return 60;
                case 2: return 150;
                case 3: return 280;
                case 4: return 450;
                case 5: return 700;
                default: return 0;
            }
        }
        internal double Stride(int tick)
        {
            if (RailAt > 0) return 0;
            if (Downed(tick)) return .18;
            double scale = Wear == Workwear.Shoes ? 1.19 : 1;
            if (RushUntil > tick) scale += .37;
            if (BoostUntil > tick) scale += .20;
            if (Slipping(tick)) scale += .15;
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
            return move == Strike.Report ? 76 : move == Strike.Seal ? 72 : move == Strike.Audit ? 74 :
                move == Strike.Laser ? 64 : move == Strike.Trick ? 62 : 54;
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
        public int SignedAt, ClashAt, ChuteAt;
        public byte ShopRerolls;
        public ShopOffer ShopOffer0, ShopOffer1, ShopOffer2;
        public BossKind BossArchetype;
        public bool Forged;
        public ShopOffer Offer(int index)
        {
            return index == 0 ? ShopOffer0 : index == 1 ? ShopOffer1 : ShopOffer2;
        }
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
        public bool Wind(int tick) { return (Number == 38 || Number == 50) && FeatureAt != 0 && tick - FeatureAt < 400; }
        public bool Ready(int tick)
        {
            if (FeatureAt == 0) return true;
            return tick - FeatureAt >= (Number == 8 ? 125 : Number == 1 ? 200 : Number == 3 ? 270 :
                Number == 28 ? 250 : Number == 23 ? 350 : (Number == 38 || Number == 50) ? 425 : 600);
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
        public bool Pie, Stun, Ricochet, Laser;
        internal bool Returning;
        internal int Struck, BurstId, Bounces;
        public Weapon Weapon;
        public PlanPoint Position;
        public double Yaw;
        public double Speed { get { return Laser ? 19.5 : Pie ? 8.6 : Weapon == Weapon.Stapler ? 30 :
            Weapon == Weapon.Cannon ? 17 : Weapon == Weapon.Pan ? 24 : Weapon == Weapon.Shredder ? 23 : 21; } }
        public int Life { get { return Laser ? 52 : Pie ? 100 : Weapon == Weapon.Pan ? (Ricochet ? 110 : 70) :
            Weapon == Weapon.Shredder ? 18 : Weapon == Weapon.Stapler ? 31 : 48; } }
    }

    public struct ChaosProp
    {
        public ChaosPropKind Kind;
        public int Floor, Owner, Born, FuseUntil;
        public PlanPoint Position, Velocity, Target;
    }

    public sealed class ShowdownFrame
    {
        public const int Limit = 32;
        public const int MaxProps = 12;
        private readonly StaffKit[] crew;
        private readonly DepartmentState[] rooms;
        private readonly TapeStrip[] strips;
        private readonly PaperShot[] shots;
        private readonly ChaosProp[] props;
        public readonly int ShotCount, PropCount;
        public readonly BigEventKind BigEvent;
        public readonly int EventAt, EventUntil;
        public readonly int DirectorFloor;
        public readonly Manager Director;
        public readonly HighlightKind Highlight;
        public readonly int HighlightCount;
        public readonly bool ChaosFriendlyFire;
        public readonly int CampaignStage;
        public readonly SliceState Slice;
        public bool SliceMode { get { return Slice.Active; } }
        public int Count { get { return crew.Length; } }
        public int FloorCount { get { return rooms.Length; } }
        public bool EventActive(int tick) { return BigEvent != BigEventKind.None && EventUntil > tick; }
        public bool BlackoutActive(int tick) { return BigEvent == BigEventKind.Blackout && EventUntil > tick; }
        public bool SprinklerActive(int tick) { return BigEvent == BigEventKind.SprinklerFlood && EventUntil > tick; }
        public StaffKit Kit(int slot) { return crew[slot]; }
        public TapeStrip Strip(int slot) { return strips[slot]; }
        public DepartmentState Floor(int floor) { return rooms[floor]; }
        public PaperShot Shot(int index) { return shots[index]; }
        public ChaosProp Prop(int index) { return props[index]; }

        internal ShowdownFrame(StaffKit[] crew, DepartmentState[] rooms, TapeStrip[] strips,
            PaperShot[] shots, int count, bool copy)
            : this(crew, rooms, strips, shots, count, copy, BigEventKind.None, 0, 0, -1, default(Manager), HighlightKind.None, 0, null, 0, true) { }

        internal ShowdownFrame(StaffKit[] crew, DepartmentState[] rooms, TapeStrip[] strips,
            PaperShot[] shots, int count, bool copy,
            BigEventKind bigEvent, int eventAt, int eventUntil,
            int directorFloor, Manager director, HighlightKind highlight, int highlightCount)
            : this(crew, rooms, strips, shots, count, copy, bigEvent, eventAt, eventUntil, directorFloor, director, highlight, highlightCount, null, 0, true) { }

        internal ShowdownFrame(StaffKit[] crew, DepartmentState[] rooms, TapeStrip[] strips,
            PaperShot[] shots, int count, bool copy,
            BigEventKind bigEvent, int eventAt, int eventUntil,
            int directorFloor, Manager director, HighlightKind highlight, int highlightCount,
            ChaosProp[] props, int propCount, bool chaosFriendlyFire, int campaignStage = 0,
            SliceState slice = default(SliceState))
        {
            ShotCount = count;
            PropCount = propCount;
            BigEvent = bigEvent;
            EventAt = eventAt;
            EventUntil = eventUntil;
            DirectorFloor = directorFloor;
            Director = director;
            Highlight = highlight;
            HighlightCount = highlightCount;
            ChaosFriendlyFire = chaosFriendlyFire;
            CampaignStage = campaignStage;
            Slice = slice;
            if (copy)
            {
                this.crew = (StaffKit[])crew.Clone();
                this.rooms = (DepartmentState[])rooms.Clone();
                this.strips = (TapeStrip[])strips.Clone();
                this.shots = count == 0 ? Empty : new PaperShot[count];
                if (count != 0) Array.Copy(shots, this.shots, count);
                this.props = propCount == 0 ? EmptyProps : new ChaosProp[propCount];
                if (propCount != 0 && props != null) Array.Copy(props, this.props, propCount);
            }
            else
            {
                this.crew = crew;
                this.rooms = rooms;
                this.strips = strips;
                this.shots = shots;
                this.props = props ?? EmptyProps;
            }
        }

        private static readonly PaperShot[] Empty = new PaperShot[0];
        private static readonly ChaosProp[] EmptyProps = new ChaosProp[0];
    }
}
