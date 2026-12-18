using System;

namespace OffDuty.Play
{
    public enum AwardKind : byte
    {
        ClockOutPro = 0,
        CeoSlayer = 1,
        OffDutyGod = 2,
        MicrowaveMenace = 3,
        AlleyOopMvp = 4,
        FriendlyHazard = 5,
        ForkliftFury = 6,
        BossBaitMaster = 7,
        RicochetLegend = 8,
        DriftKing = 9
    }

    // 1.0 P2 End-of-Round Workplace Chaos Awards Ceremony summary.
    public struct RoundAward
    {
        public readonly AwardKind Kind;
        public readonly int StylePoints, StyleGrade, ChaosHits;
        public readonly double StyleMultiplier;

        public RoundAward(AwardKind kind, int stylePoints, int styleGrade, double styleMultiplier, int chaosHits)
        {
            Kind = kind;
            StylePoints = stylePoints;
            StyleGrade = styleGrade;
            StyleMultiplier = styleMultiplier;
            ChaosHits = chaosHits;
        }

        public static RoundAward Evaluate(ShowdownFrame frame, int slot)
        {
            if (frame == null || slot < 0 || slot >= frame.Count)
                return new RoundAward(AwardKind.ClockOutPro, 0, 0, 1.0, 0);
            var k = frame.Kit(slot);
            int grade = k.StyleGrade();
            double mult = k.StyleMultiplier();
            AwardKind kind = AwardKind.ClockOutPro;
            switch (frame.Highlight)
            {
                case HighlightKind.CeoDefeated: kind = AwardKind.CeoSlayer; break;
                case HighlightKind.StyleGod: kind = AwardKind.OffDutyGod; break;
                case HighlightKind.MicrowaveBlast: kind = AwardKind.MicrowaveMenace; break;
                case HighlightKind.AlleyOop: kind = AwardKind.AlleyOopMvp; break;
                case HighlightKind.FriendlyChaos: kind = AwardKind.FriendlyHazard; break;
                case HighlightKind.ForkliftKo: kind = AwardKind.ForkliftFury; break;
                case HighlightKind.ApprovedRail: kind = AwardKind.BossBaitMaster; break;
                case HighlightKind.RicochetChain: kind = AwardKind.RicochetLegend; break;
                case HighlightKind.JetDrift:
                case HighlightKind.RocketStrike: kind = AwardKind.DriftKing; break;
                default:
                    if (grade >= 5) kind = AwardKind.OffDutyGod;
                    else if (k.ChaosHits >= 2) kind = AwardKind.FriendlyHazard;
                    break;
            }
            return new RoundAward(kind, k.StylePoints, grade, mult, k.ChaosHits);
        }
    }
}
