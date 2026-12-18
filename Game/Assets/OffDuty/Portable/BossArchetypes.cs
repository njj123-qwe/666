using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    public enum BossKind : byte
    {
        Classic = 0,
        SecurityChief = 1,
        HeadChef = 2,
        StreamProducer = 3,
        KpiAuditor = 4,
        CeoMech = 5
    }

    // 0.98 P1 Department & Campaign Signature Boss Archetypes (5 unique bosses + 3-phase CEO Finale).
    internal sealed partial class ShowdownPlay
    {
        private readonly int campaignStage;
        private readonly int[] ceoPhaseNotified;

        public static BossKind BossKindFor(int floorNumber, int stage)
        {
            if (floorNumber == 2) return BossKind.SecurityChief;
            if (stage <= 0) return BossKind.Classic;
            switch (floorNumber)
            {
                case 1: return BossKind.SecurityChief;
                case 3:
                case 8: return BossKind.HeadChef;
                case 16:
                case 23: return BossKind.StreamProducer;
                case 28:
                case 38: return BossKind.KpiAuditor;
                case 50: return BossKind.CeoMech;
                default: return BossKind.Classic;
            }
        }

        private int BossBaseHealth(BossKind kind, int players)
        {
            int extra = Math.Max(0, players - 1);
            switch (kind)
            {
                case BossKind.CeoMech: return 14 + extra * 2;
                case BossKind.KpiAuditor: return 10 + extra * 2;
                case BossKind.SecurityChief:
                case BossKind.HeadChef:
                case BossKind.StreamProducer: return 8 + extra * 2;
                default: return 6 + extra * 2;
            }
        }

        private bool ExecuteArchetypeStrike(int floor, BossKind kind, ref Manager foe, FloorMap map,
            Strike move, PlanPoint start, PlanPoint aim, bool furious)
        {
            if (kind == BossKind.Classic) return false;
            int phase = kind == BossKind.CeoMech
                ? (foe.Health * 3 <= foe.Maximum ? 3 : foe.Health * 3 <= foe.Maximum * 2 ? 2 : 1)
                : (furious ? 2 : 1);

            if (kind == BossKind.CeoMech && phase > ceoPhaseNotified[floor])
            {
                ceoPhaseNotified[floor] = phase;
                for (int i = 0; i < kits.Length; ++i)
                    if (On(i, floor)) Tell(i, phase == 2 ? Bulletin.CeoPhase2 : Bulletin.CeoPhase3);
                if (phase == 2)
                {
                    rooms[floor].FeatureAt = now; // Trigger Rooftop Rotor-Wind Overdrive!
                    AddProp(new ChaosProp
                    {
                        Kind = ChaosPropKind.Microwave,
                        Floor = floor,
                        Owner = 0,
                        Born = now,
                        FuseUntil = now + ShowdownTuning.MicrowaveFuseTicks,
                        Position = start,
                        Velocity = PlanPoint.Forward(foe.Yaw) * 7.5,
                        Target = aim
                    });
                }
            }

            if (move == Strike.Pie)
            {
                if (kind == BossKind.HeadChef)
                {
                    AddShot(floor, 0, Weapon.Paper, start, foe.Yaw, true);
                    if (furious)
                    {
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw - .26, true);
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw + .26, true);
                    }
                    // Chef flings a sizzling soup slick at target area!
                    var slick = GroundMotion.Slide(start, PlanPoint.Forward(foe.Yaw) * Math.Min(4.5, start.DistanceTo(aim)), 0.35, map);
                    AddProp(new ChaosProp
                    {
                        Kind = ChaosPropKind.CoffeeSpill,
                        Floor = floor,
                        Owner = 0,
                        Born = now,
                        FuseUntil = now + 450,
                        Position = slick,
                        Target = slick
                    });
                    return true;
                }
                if (kind == BossKind.StreamProducer)
                {
                    // 5-way viral barrage fan!
                    int spread = furious ? 2 : 1;
                    for (int k = -spread; k <= spread; ++k)
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw + k * .20, true);
                    return true;
                }
                if (kind == BossKind.KpiAuditor || (kind == BossKind.CeoMech && phase >= 3))
                {
                    AddShot(floor, 0, Weapon.Paper, start, foe.Yaw, false, 0, false, false, true);
                    AddShot(floor, 0, Weapon.Paper, start, foe.Yaw - .24, false, 0, false, false, true);
                    AddShot(floor, 0, Weapon.Paper, start, foe.Yaw + .24, false, 0, false, false, true);
                    return true;
                }
                if (kind == BossKind.SecurityChief)
                {
                    // High-speed patrol bumper dash towards target!
                    var dash = PlanPoint.Forward(foe.Yaw) * 4.2;
                    foe.Position = GroundMotion.Slide(start, dash, OfficeLayout.PassengerRadius, map);
                    AddShot(floor, 0, Weapon.Paper, foe.Position, foe.Yaw, true);
                    return true;
                }
                if (kind == BossKind.CeoMech)
                {
                    for (int k = -1; k <= 1; ++k)
                        AddShot(floor, 0, Weapon.Paper, start, foe.Yaw + k * .25, true);
                    return true;
                }
            }
            return false;
        }
    }
}
