using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Shared combat, weapon, CC, and pool tuning constants.
    // Durations are expressed in seconds * Round.TicksPerSecond (50 Hz host clock).
    internal static class ShowdownTuning
    {
        internal const int FloorCount = 4;
        internal const int ActorsPerFloor = 4;
        internal const int DeputiesPerFloor = 2;
        internal const int DeputySlots = FloorCount * DeputiesPerFloor;

        // Recovery and hurt gating.
        internal const int RecoveryTicks = (int)(0.80 * Round.TicksPerSecond + 0.5);       // 40 ticks (0.80s)
        internal const int HurtGateTicks = (int)(0.92 * Round.TicksPerSecond + 0.5);       // 46 ticks (0.92s)

        // Projectile pool reservation (total <= ShowdownFrame.Limit = 32).
        internal const int EnemyShotReserve = 6;
        internal const int MaxPlayerShots = ShowdownFrame.Limit - EnemyShotReserve;        // 26 player + >=6 enemy

        // Weapon cooldowns and damage balance.
        internal const int PaperCooldownTicks = (int)(0.36 * Round.TicksPerSecond + 0.5);    // 18 ticks (0.36s)
        internal const int StaplerCooldownTicks = (int)(0.66 * Round.TicksPerSecond + 0.5);  // 33 ticks (0.66s)
        internal const int CannonCooldownTicks = (int)(0.94 * Round.TicksPerSecond + 0.5);   // 47 ticks (0.94s)
        internal const int ShredderCooldownTicks = (int)(0.54 * Round.TicksPerSecond + 0.5); // 27 ticks (0.54s)
        internal const int PanCooldownTicks = (int)(1.12 * Round.TicksPerSecond + 0.5);      // 56 ticks (1.12s)

        internal const int CannonDirectDamage = 3;
        internal const int CannonSplashDamage = 2;
        internal const int PanDamage = 3;
        internal const int ShredderMaxHitsPerTarget = 2;
        internal const int ShredderBossInterruptStep = 3;

        // Coworker trait CC balance & per-target diminishing returns.
        internal const int SleeperCooldownTicks = (int)(3.24 * Round.TicksPerSecond + 0.5);    // 162 ticks
        internal const int DefaultTraitCooldownTicks = (int)(6.30 * Round.TicksPerSecond + 0.5); // 315 ticks
        internal const int SleeperStunTicks = (int)(2.10 * Round.TicksPerSecond + 0.5);        // 105 ticks (non-boss)
        internal const int SleeperBossStunBaseTicks = (int)(1.00 * Round.TicksPerSecond + 0.5);  // 50 ticks (tier 0)
        internal const int SleeperBossStunMidTicks = (int)(0.70 * Round.TicksPerSecond + 0.5);   // 35 ticks (tier 1)
        internal const int SleeperBossStunMinTicks = (int)(0.50 * Round.TicksPerSecond + 0.5);   // 25 ticks (tier 2+)

        internal const int SlackerBossStunBaseTicks = (int)(1.60 * Round.TicksPerSecond + 0.5);  // 80 ticks (tier 0)
        internal const int SlackerBossStunMidTicks = (int)(1.00 * Round.TicksPerSecond + 0.5);   // 50 ticks (tier 1)
        internal const int SlackerBossStunMinTicks = (int)(0.70 * Round.TicksPerSecond + 0.5);   // 35 ticks (tier 2+)

        internal const int NonBossTraitImmunityTicks = (int)(2.00 * Round.TicksPerSecond + 0.5);  // 100 ticks after stun
        internal const int BossTraitImmunityBaseTicks = (int)(4.00 * Round.TicksPerSecond + 0.5); // 200 ticks after stun
        internal const int BossTraitImmunityStepTicks = (int)(0.50 * Round.TicksPerSecond + 0.5); // +25 ticks per DR tier
        internal const int BossTraitDecayTicks = (int)(15.0 * Round.TicksPerSecond + 0.5);        // 750 ticks DR reset

        // Hit shape dimensions.
        internal const double SealRadius = 2.45;
        internal const double ReportBackMargin = -.28;
        internal const double ReportRange = 13.0;
        internal const double ReportBaseHalfWidth = .84;
        internal const double ReportSpreadSlope = .096;

        // 0.7 Economy, Vending Machine, and Combo Mod tuning.
        internal const int CostWeaponMod = 80;
        internal const int CostMobilityMod = 70;
        internal const int CostEmergencySupply = 50;
        internal const int CoinDelivery = 100;
        internal const int CoinSlideBonus = 40;
        internal const int CoinRelayBonus = 50;
        internal const int CoinLeaveApproval = 60;
        internal const int CoinSecretDoor = 50;
        internal const int CoinRivalDown = 35;
        internal const int CoinBossDown = 120;
        internal const int CoinDirectorDown = 200;
        internal const int CoinChuteDrop = 45;
        internal const int StunStaplerTicks = (int)(2.40 * Round.TicksPerSecond + 0.5);       // 120 ticks
        internal const int StunStaplerBossTicks = (int)(1.20 * Round.TicksPerSecond + 0.5);   // 60 ticks
        internal const int RicochetMaxBounces = 3;
        internal const double RocketChairSpeedScale = 1.45;
        internal const int JetCartDurationTicks = (int)(2.20 * Round.TicksPerSecond + 0.5);   // 110 ticks
        internal const int JetCartCooldownTicks = (int)(5.00 * Round.TicksPerSecond + 0.5);   // 250 ticks
        internal const int CrossFloorHelpTicks = (int)(5.00 * Round.TicksPerSecond + 0.5);    // 250 ticks

        // 0.8 Random Big Events & KPI Director Boss tuning.
        internal const int EventTeamBuildingTicks = (int)(20.0 * Round.TicksPerSecond + 0.5); // 1000 ticks
        internal const int EventFireDrillTicks = (int)(18.0 * Round.TicksPerSecond + 0.5);    // 900 ticks
        internal const int EventAuditTicks = (int)(35.0 * Round.TicksPerSecond + 0.5);        // 1750 ticks
        internal const int DirectorBaseHealth = 8;
        internal const double AuditWaveRadius = 3.2;

        // 0.95 P0 Chaos Physics, High-Risk Gadgets, Air-Toss, Style Rank & Roguelite Shop tuning.
        internal const int CostReroll = 20;
        internal const int CostMicrowave = 55;
        internal const int CostCoffeeSpill = 40;
        internal const int CostGrapple = 50;
        internal const int CostOverclock = 90;
        internal const int CostMagnetCart = 75;
        internal const int CostCoffeeRush = 45;
        internal const int MicrowaveFuseTicks = (int)(2.30 * Round.TicksPerSecond + 0.5);     // 115 ticks
        internal const int MicrowaveWaveTicks = (int)(0.44 * Round.TicksPerSecond + 0.5);     // 22 ticks
        internal const double MicrowaveBlastRadius = 4.8;
        internal const double MicrowaveFriendlyRadius = 4.4;
        internal const int MicrowaveDamage = 4;
        internal const int MicrowaveBossDamage = 3;
        internal const int CoffeeSpillDurationTicks = (int)(16.0 * Round.TicksPerSecond + 0.5); // 800 ticks
        internal const double CoffeeSpillRadius = 2.3;
        internal const int SlipDurationTicks = (int)(1.70 * Round.TicksPerSecond + 0.5);      // 85 ticks
        internal const int TumbleBlastTicks = (int)(0.76 * Round.TicksPerSecond + 0.5);       // 38 ticks
        internal const int TumbleSealTicks = (int)(0.40 * Round.TicksPerSecond + 0.5);        // 20 ticks
        internal const double GrappleRange = 11.5;
        internal const int GrappleBeamTicks = (int)(0.36 * Round.TicksPerSecond + 0.5);       // 18 ticks
        internal const int AirTossTicks = (int)(0.52 * Round.TicksPerSecond + 0.5);           // 26 ticks
        internal const double AirTossSpeed = 11.4;
        internal const double AirTossClearance = 1.50;
        internal const int EmoteDurationTicks = (int)(2.80 * Round.TicksPerSecond + 0.5);     // 140 ticks
        internal const int CoinAlleyOop = 60;
        internal const int CoinMicrowaveMulti = 45;
        internal const double MagnetCartRadius = 2.45;
    }

    // Shared planar hit-volume queries used by boss/snitch attacks, crossfire, and projectiles.
    internal static class HitShapes
    {
        internal static bool InCircle(FloorMap map, PlanPoint center, PlanPoint target, double radius)
        {
            return target.DistanceTo(center) <= radius && map.Visible(center, target);
        }

        internal static bool InCone(PlanPoint origin, PlanPoint axis, PlanPoint target,
            double minAlong, double maxAlong, double baseHalfWidth, double spreadSlope)
        {
            var d = target - origin;
            double along = d.X * axis.X + d.Y * axis.Y;
            if (along < minAlong || along > maxAlong) return false;
            return Math.Abs(d.X * axis.Y - d.Y * axis.X) <= baseHalfWidth + Math.Max(0, along) * spreadSlope;
        }

        internal static bool InReportCone(PlanPoint origin, PlanPoint axis, PlanPoint target)
        {
            return InCone(origin, axis, target,
                ShowdownTuning.ReportBackMargin, ShowdownTuning.ReportRange,
                ShowdownTuning.ReportBaseHalfWidth, ShowdownTuning.ReportSpreadSlope);
        }

        internal static bool SegmentHitsCircle(PlanPoint from, PlanPoint to, PlanPoint center, double radius)
        {
            var d = to - from;
            var a = center - from;
            double f = (a.X * d.X + a.Y * d.Y) / Math.Max(1e-8, d.X * d.X + d.Y * d.Y);
            return (from + d * Math.Max(0, Math.Min(1, f))).DistanceTo(center) <= radius;
        }
    }
}
