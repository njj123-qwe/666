using System;
using System.IO;
using OffDuty.Play;

namespace OffDuty.Net
{
    // Protocol 7. Values are full confirmed poses. Quantization is display-only:
    // cm for coordinates and 1/10000 rad for headings. Never feed these back
    // into the host. Unknown floors do not occupy a record in the stream.
    internal static class ShowdownWire
    {
        internal const int ShotEntryBytes = 12;
        internal const int PropEntryBytes = 15;
        private const int MaxComboModMask = (int)(ComboMod.StunStapler | ComboMod.RicochetPan |
            ComboMod.RocketChair | ComboMod.JetCart | ComboMod.Overclock | ComboMod.MagnetCart);
        private const int MaxShotFlagsMask = 15;
        private const int MaxJetAhead = 400;
        private const int MaxBoostAhead = 1000;
        private const int MaxSlowAhead = 150;
        private const int MaxTumbleAhead = 200;
        private const int MaxSlipAhead = 250;
        private const int MaxBigEventAhead = 2000;
        private const int MaxPropFuseAhead = 900;

        private static ushort ClampUShort(int value)
        {
            return (ushort)(value <= 0 ? 0 : value >= ushort.MaxValue ? ushort.MaxValue : value);
        }

        private static void Put(BinaryWriter w, PlanPoint p)
        {
            w.Write((short)Math.Round(p.X * 100));
            w.Write((short)Math.Round(p.Y * 100));
        }
        private static PlanPoint Point(BinaryReader r)
        {
            var p = new PlanPoint(r.ReadInt16() * .01, r.ReadInt16() * .01);
            ViewWire.Require(p.X >= DepartmentLayout.West && p.X <= DepartmentLayout.East &&
                p.Y >= 0 && p.Y <= DepartmentLayout.South);
            return p;
        }
        private static double Angle(BinaryReader r)
        {
            int yaw = r.ReadInt16();
            ViewWire.Require(Math.Abs(yaw) <= 31416);
            return yaw * .0001;
        }
        private static int Time(BinaryReader r, int limit)
        {
            int tick = r.ReadUInt16();
            ViewWire.Require(tick <= limit);
            return tick;
        }
        private static int Floor(BinaryReader r, FloorMap[] maps)
        {
            int f = ViewWire.Byte(r, 3);
            ViewWire.Require(maps[f] != null);
            return f;
        }
        private static void ManagerPose(BinaryWriter w, Manager b)
        {
            w.Write((byte)b.Maximum);
            if (b.Maximum == 0) return;
            w.Write((byte)b.Health);
            w.Write((byte)b.Attack);
            w.Write(b.Walking);
            w.Write((ushort)b.Wakes);
            w.Write((ushort)b.WindUp);
            w.Write((ushort)b.Stunned);
            w.Write((ushort)b.Ready);
            w.Write((ushort)b.HitAt);
            w.Write((ushort)b.OutAt);
            w.Write((ushort)b.Impact);
            Put(w, b.Position);
            Put(w, b.Aim);
            w.Write((short)Math.Round(b.Yaw * 10000));
        }
        private static Manager ManagerPose(BinaryReader r, int tick, bool chief, int n, FloorMap map,
            bool deputy = false, bool hostLeft = false, bool director = false)
        {
            int maxCap = director ? ShowdownTuning.DirectorBaseHealth + (n - 1) * 2 : chief ? 26 : 12;
            var b = new Manager { Maximum = ViewWire.Byte(r, maxCap) };
            if (b.Maximum == 0) return b;
            // Enemies scale Maximum HP by connected player count k in 1..n at spawn/hire time.
            ViewWire.Require(director
                ? b.Maximum >= ShowdownTuning.DirectorBaseHealth &&
                  b.Maximum <= ShowdownTuning.DirectorBaseHealth + (n - 1) * 2 &&
                  (b.Maximum - ShowdownTuning.DirectorBaseHealth) % 2 == 0
                : deputy
                    ? b.Maximum >= 3 && b.Maximum <= 3 + n / 3
                    : chief
                        ? b.Maximum >= 6 && b.Maximum <= 14 + (n - 1) * 2 && (b.Maximum % 2) == 0
                        : b.Maximum >= 2 && b.Maximum <= 2 + n / 3);
            b.Health = ViewWire.Byte(r, b.Maximum);
            b.Attack = (Strike)ViewWire.Byte(r, (int)Strike.Audit);
            b.Walking = ViewWire.Flag(r);
            b.Wakes = Time(r, tick + 180);
            b.WindUp = Time(r, tick);
            b.Stunned = Time(r, tick + 310);
            b.Ready = Time(r, tick + 345);
            b.HitAt = Time(r, tick);
            b.OutAt = Time(r, tick);
            b.Impact = Time(r, tick);
            b.Position = Point(r);
            b.Aim = Point(r);
            b.Yaw = Angle(r);
            ViewWire.Require(map.CanStand(b.Position, .30) && b.Alive == (b.OutAt == 0) &&
                (b.Attack == Strike.Waiting || b.Active(tick) && b.Stunned <= tick && b.WindUp > 0 &&
                 (hostLeft ? b.ImpactAt >= tick : b.ImpactAt > tick) &&
                  (director || chief ? b.Attack == Strike.Laser || b.Attack == Strike.Audit || b.Attack == Strike.Pie || b.Attack == Strike.Seal
                  : deputy ? b.Attack == Strike.Trick
                  : b.Attack == Strike.Report)));
            return b;
        }

        private static void Assistant(BinaryWriter w, Deputy a)
        {
            w.Write((byte)a.Role);
            w.Write((ushort)a.Until);
            ManagerPose(w, a.Body);
        }

        private static Deputy Assistant(BinaryReader r, int tick, int n, FloorMap map, bool hostLeft = false)
        {
            var a = new Deputy { Role = (Role)ViewWire.Byte(r, (int)Role.Overtime),
                Until = Time(r, tick + 275), Body = ManagerPose(r, tick, false, n, map, true, hostLeft) };
            ViewWire.Require(a.Role != Role.None && a.Body.Maximum > 0);
            return a;
        }

        internal static void Write(BinaryWriter w, OfficeEffects fx)
        {
            var a = fx.Showdown;
            for (int i = 0; i < a.Count; ++i)
            {
                var kit = a.Kit(i);
                w.Write((byte)kit.Weapon); w.Write((byte)kit.Wear); w.Write((byte)kit.Item);
                w.Write(kit.Album);
                w.Write((ushort)kit.FiredAt); w.Write((ushort)kit.ReadyAt); w.Write((ushort)kit.HurtAt);
                w.Write((ushort)kit.GuardUntil); w.Write((ushort)kit.RushUntil);
                w.Write((ushort)kit.SlowUntil); w.Write((ushort)kit.ArmorReady);
                w.Write((ushort)kit.StoryAt); w.Write((ushort)kit.HitAt);
                w.Write((ushort)kit.FoundAt); w.Write((byte)kit.Story);
                w.Write((ushort)kit.RailAt);
                w.Write((byte)((int)kit.Mods & MaxComboModMask));
                w.Write(ClampUShort(kit.Coins));
                w.Write(ClampUShort(kit.StylePoints));
                w.Write(ClampUShort(kit.JetUntil));
                w.Write(ClampUShort(kit.BoostUntil));
                w.Write(ClampUShort(kit.TumbleUntil));
                w.Write(ClampUShort(kit.SlipUntil));
                w.Write(ClampUShort(kit.EmoteAt));
                w.Write((byte)kit.Emote);
                w.Write(kit.WeaponTier);
                w.Write(ClampUShort(kit.ChaosHits));
                var strip = a.Strip(i);
                bool present = strip.Until > fx.Tick;
                w.Write(present);
                if (!present) continue;
                Put(w, strip.Center);
                w.Write((ushort)strip.Until);
                w.Write((byte)strip.Floor);
                w.Write((short)Math.Round(10000 * strip.Yaw));
            }
            for (int f = 0; f < 4; ++f)
            {
                if (!fx.Tower.Visited(f)) continue;
                var d = a.Floor(f);
                w.Write((byte)d.Weapon); w.Write((byte)d.Item);
                w.Write((ushort)d.DoorTick); w.Write((ushort)d.FeatureAt);
                w.Write((byte)d.ItemMask); w.Write((byte)d.WeaponMask);
                if (d.Found)
                {
                    w.Write((byte)d.Wear); w.Write((byte)d.Spare);
                    w.Write((byte)d.LockerMask); w.Write((byte)d.SpareMask);
                }
                w.Write((ushort)d.EffectAt); Put(w, d.Effect);
                w.Write((ushort)d.ImpactAt); Put(w, d.Impact);
                ManagerPose(w, d.Snitch);
                ManagerPose(w, d.Boss);
                Assistant(w, d.Left);
                Assistant(w, d.Right);
                w.Write((ushort)d.SignedAt);
                w.Write(d.Forged);
                w.Write((ushort)d.ClashAt);
                w.Write((byte)d.Clash);
                w.Write((byte)d.Instigator);
                w.Write((byte)d.Victim);
                Put(w, d.ClashHere);
                w.Write(ClampUShort(d.ChuteAt));
                w.Write(d.ShopRerolls);
                w.Write((byte)d.ShopOffer0);
                w.Write((byte)d.ShopOffer1);
                w.Write((byte)d.ShopOffer2);
                w.Write((byte)d.BossArchetype);
            }
            w.Write((byte)a.BigEvent);
            w.Write(ClampUShort(a.EventAt));
            w.Write(ClampUShort(a.EventUntil));
            sbyte dirFloor = a.DirectorFloor >= 0 && a.DirectorFloor < 4 && fx.Tower.Visited(a.DirectorFloor)
                ? (sbyte)a.DirectorFloor : (sbyte)-1;
            w.Write(dirFloor);
            if (dirFloor >= 0) ManagerPose(w, a.Director);
            w.Write((byte)a.Highlight);
            w.Write(ClampUShort(a.HighlightCount));
            w.Write(a.ChaosFriendlyFire);
            w.Write((byte)Math.Max(0, Math.Min(5, a.CampaignStage)));
            int propCount = Math.Min(a.PropCount, ShowdownFrame.MaxProps);
            long spareForProps = Wire.MaxView + Wire.ExtendedHeaderBytes - w.BaseStream.Position - 4;
            int maxPropsByBytes = spareForProps <= 0 ? 0 : (int)Math.Min(ShowdownFrame.MaxProps, spareForProps / PropEntryBytes);
            propCount = Math.Min(propCount, maxPropsByBytes);
            w.Write((byte)propCount);
            for (int i = 0; i < propCount; ++i)
            {
                var pr = a.Prop(i);
                w.Write((byte)pr.Kind);
                w.Write((byte)pr.Floor);
                w.Write((byte)pr.Owner);
                w.Write(ClampUShort(pr.Born));
                w.Write(ClampUShort(pr.FuseUntil));
                Put(w, pr.Position);
                Put(w, pr.Target);
            }
            // Reserve 3 bytes for shotCount + TowerWire chairCount + feedbackCount.
            long spare = Wire.MaxView + Wire.ExtendedHeaderBytes - w.BaseStream.Position - 3;
            int maxByBytes = spare <= 0 ? 0 : (int)Math.Min(ShowdownFrame.Limit, spare / ShotEntryBytes);
            int shotCount = Math.Min(a.ShotCount, Math.Min(ShowdownFrame.Limit, maxByBytes));
            w.Write((byte)shotCount);
            for (int i = 0; i < shotCount; ++i)
            {
                var p = a.Shot(i);
                byte flags = (byte)((p.Pie ? 1 : 0) | (p.Stun ? 2 : 0) | (p.Ricochet ? 4 : 0) | (p.Laser ? 8 : 0));
                w.Write((byte)p.Floor); w.Write((byte)p.Owner); w.Write((byte)p.Weapon);
                w.Write(flags); w.Write((ushort)p.Born); Put(w, p.Position);
                w.Write((short)Math.Round(10000 * p.Yaw));
            }
        }

        internal static ShowdownFrame Read(BinaryReader r, FloorMap[] maps, int n, int tick, RoomFrame previous, bool hostLeft = false)
        {
            var before = previous == null ? null : previous.Effects.Showdown;
            var kits = new StaffKit[n];
            var strips = new TapeStrip[n];
            for (int i = 0; i < n; ++i)
            {
                // Trusted-LAN assumption: the host is authoritative for each
                // player's showdown album bitmask. Guests persist earned bits
                // locally after validating against StampBook.Valid below.
                var k = new StaffKit { Weapon = (Weapon)ViewWire.Byte(r, (int)Weapon.Pan), Wear = (Workwear)ViewWire.Byte(r, 3),
                    Item = (Supply)ViewWire.Byte(r, (int)Supply.Grapple), Album = r.ReadInt32(), FiredAt = Time(r, tick),
                    ReadyAt = Time(r, tick + 56), HurtAt = Time(r, tick), GuardUntil = Time(r, tick + 400),
                    RushUntil = Time(r, tick + 400), SlowUntil = Time(r, tick + MaxSlowAhead), ArmorReady = Time(r, tick + 510),
                    StoryAt = Time(r, tick), HitAt = Time(r, tick), FoundAt = Time(r, tick),
                    Story = (Bulletin)ViewWire.Byte(r, (int)Bulletin.ClingerPop), RailAt = Time(r, tick),
                    Mods = (ComboMod)ViewWire.Byte(r, MaxComboModMask), Coins = r.ReadUInt16(),
                    StylePoints = r.ReadUInt16(), JetUntil = Time(r, tick + MaxJetAhead),
                    BoostUntil = Time(r, tick + MaxBoostAhead),
                    TumbleUntil = Time(r, tick + MaxTumbleAhead),
                    SlipUntil = Time(r, tick + MaxSlipAhead),
                    EmoteAt = Time(r, tick),
                    Emote = (EmoteKind)ViewWire.Byte(r, (int)EmoteKind.Nice),
                    WeaponTier = (byte)ViewWire.Byte(r, 2),
                    ChaosHits = r.ReadUInt16() };
                int old = before == null ? 0 : before.Kit(i).Album;
                ViewWire.Require((k.Album & ~StampBook.Valid) == 0 && (k.Album & old) == old &&
                    (k.Weapon == Weapon.Paper || k.Has(StampBook.Gun(k.Weapon))) &&
                    (k.Wear == Workwear.None || k.Has(3 + (int)k.Wear)) &&
                    (k.Item == Supply.None || (int)k.Item > 4 || k.Has(6 + (int)k.Item)));
                kits[i] = k;
                if (!ViewWire.Flag(r)) continue;
                strips[i] = new TapeStrip { Center = Point(r), Until = Time(r, tick + 700),
                    Floor = Floor(r, maps), Yaw = Angle(r) };
                ViewWire.Require(strips[i].Until > tick);
            }
            var rooms = new DepartmentState[4];
            int mask = (1 << n) - 1;
            for (int f = 0; f < 4; ++f)
            {
                if (maps[f] == null) continue;
                var d = new DepartmentState { Number = maps[f].Number, Weapon = (Weapon)ViewWire.Byte(r, 3),
                    Item = (Supply)ViewWire.Byte(r, 4), DoorTick = Time(r, tick), FeatureAt = Time(r, tick),
                    ItemMask = ViewWire.Byte(r, mask), WeaponMask = ViewWire.Byte(r, mask) };
                ViewWire.Require(d.Weapon != Weapon.Paper && d.Item != Supply.None);
                if (d.Found)
                {
                    d.Wear = (Workwear)ViewWire.Byte(r, 3); d.Spare = (Supply)ViewWire.Byte(r, 4);
                    d.LockerMask = ViewWire.Byte(r, mask); d.SpareMask = ViewWire.Byte(r, mask);
                    ViewWire.Require(d.Wear != Workwear.None && d.Spare != Supply.None && d.Item != d.Spare);
                }
                if (before != null && before.Floor(f).Number != 0)
                {
                    var p = before.Floor(f);
                    ViewWire.Require(d.Weapon == p.Weapon && d.Item == p.Item &&
                        (!p.Found || d.DoorTick == p.DoorTick && d.Wear == p.Wear && d.Spare == p.Spare) &&
                        (p.LockerMask & ~d.LockerMask) == 0 && (p.SpareMask & ~d.SpareMask) == 0 &&
                        (p.ItemMask & ~d.ItemMask) == 0 && (p.WeaponMask & ~d.WeaponMask) == 0);
                }
                d.EffectAt = Time(r, tick); d.Effect = Point(r);
                d.ImpactAt = Time(r, tick); d.Impact = Point(r);
                d.Snitch = ManagerPose(r, tick, false, n, maps[f], false, hostLeft);
                d.Boss = ManagerPose(r, tick, true, n, maps[f], false, hostLeft);
                d.Left = Assistant(r, tick, n, maps[f], hostLeft);
                d.Right = Assistant(r, tick, n, maps[f], hostLeft);
                d.SignedAt = Time(r, tick);
                d.Forged = ViewWire.Flag(r);
                d.ClashAt = Time(r, tick);
                d.Clash = (Mishap)ViewWire.Byte(r, (int)Mishap.AlleyOop);
                d.Instigator = (Role)ViewWire.Byte(r, (int)Role.Director);
                d.Victim = (Role)ViewWire.Byte(r, (int)Role.Director);
                d.ClashHere = Point(r);
                d.ChuteAt = Time(r, tick);
                d.ShopRerolls = r.ReadByte();
                d.ShopOffer0 = (ShopOffer)ViewWire.Byte(r, (int)ShopOffer.CoffeeRush);
                d.ShopOffer1 = (ShopOffer)ViewWire.Byte(r, (int)ShopOffer.CoffeeRush);
                d.ShopOffer2 = (ShopOffer)ViewWire.Byte(r, (int)ShopOffer.CoffeeRush);
                d.BossArchetype = (BossKind)ViewWire.Byte(r, (int)BossKind.CeoMech);
                ViewWire.Require(d.Left.Role != d.Right.Role && maps[f].SideOpen == d.Approved &&
                    (!d.Approved || d.Found && d.SignedAt >= d.DoorTick) && (!d.Forged || d.Approved) &&
                    (d.Clash == Mishap.None) == (d.ClashAt == 0));
                if (before != null && before.Floor(f).Number != 0)
                {
                    var p = before.Floor(f);
                    ViewWire.Require(d.Left.Role == p.Left.Role && d.Right.Role == p.Right.Role &&
                        (!p.Approved || d.SignedAt == p.SignedAt && d.Forged == p.Forged));
                }
                rooms[f] = d;
            }
            var bigEvent = (BigEventKind)ViewWire.Byte(r, (int)BigEventKind.DeliveryStorm);
            int eventAt = Time(r, tick);
            int eventUntil = Time(r, tick + MaxBigEventAhead);
            ViewWire.Require(eventUntil == 0 ? (bigEvent == BigEventKind.None || eventAt == 0) : eventUntil >= eventAt);
            int directorFloor = r.ReadSByte();
            ViewWire.Require(directorFloor >= -1 && directorFloor <= 3 && (directorFloor < 0 || maps[directorFloor] != null));
            var director = directorFloor >= 0
                ? ManagerPose(r, tick, false, n, maps[directorFloor], false, hostLeft, true)
                : default(Manager);
            var highlight = (HighlightKind)ViewWire.Byte(r, (int)HighlightKind.ForkliftKo);
            int highlightCount = r.ReadUInt16();
            bool chaosFriendlyFire = ViewWire.Flag(r);
            int campaignStage = ViewWire.Byte(r, 5);
            var props = new ChaosProp[ViewWire.Byte(r, ShowdownFrame.MaxProps)];
            for (int i = 0; i < props.Length; ++i)
            {
                var kind = (ChaosPropKind)ViewWire.Byte(r, (int)ChaosPropKind.DeliveryCrate);
                int floor = Floor(r, maps);
                int owner = ViewWire.Byte(r, n - 1);
                int born = Time(r, tick);
                int fuse = Time(r, tick + MaxPropFuseAhead);
                var pos = Point(r);
                var target = Point(r);
                ViewWire.Require(kind != ChaosPropKind.None && fuse >= born);
                props[i] = new ChaosProp { Kind = kind, Floor = floor, Owner = owner,
                    Born = born, FuseUntil = fuse, Position = pos, Target = target };
            }
            var shots = new PaperShot[ViewWire.Byte(r, ShowdownFrame.Limit)];
            for (int i = 0; i < shots.Length; ++i)
            {
                int floor = Floor(r, maps);
                int owner = ViewWire.Byte(r, n - 1);
                var weapon = (Weapon)ViewWire.Byte(r, (int)Weapon.Pan);
                int flags = ViewWire.Byte(r, MaxShotFlagsMask);
                var p = new PaperShot { Floor = floor, Owner = owner, Weapon = weapon,
                    Pie = (flags & 1) != 0, Stun = (flags & 2) != 0,
                    Ricochet = (flags & 4) != 0, Laser = (flags & 8) != 0,
                    Born = Time(r, tick), Position = Point(r), Yaw = Angle(r) };
                ViewWire.Require(p.Born > 0 && (hostLeft ? tick - p.Born <= p.Life : tick - p.Born < p.Life) &&
                    (!p.Pie || p.Weapon == Weapon.Paper) && !(p.Pie && p.Laser));
                shots[i] = p;
            }
            return new ShowdownFrame(kits, rooms, strips, shots, shots.Length, false,
                bigEvent, eventAt, eventUntil, directorFloor, director, highlight, highlightCount,
                props, props.Length, chaosFriendlyFire, campaignStage);
        }
    }
}
