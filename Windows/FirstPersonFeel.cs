using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Continuous high-refresh (60/120/144/240Hz) First-Person Body & Weapon Feel engine.
    // Replaces stiff 50Hz "rail-camera" gliding with organic human presence:
    //  - Smooth Figure-8 walking head-bob + gentle idle breathing
    //  - Responsive A/D strafe body roll tilt & turn banking
    //  - Crisp on-foot [Space] jump hop arc + spring landing dip
    //  - Spring-damped mouse-look weapon & hand inertia sway
    //  - Subtle sprint/rush dynamic FOV glide (zero mutation to deterministic simulation rules!)
    internal sealed class FirstPersonFeel
    {
        private double lastSeconds = -1;
        private double lastYaw, lastPitch;
        private bool haveAngles;

        // Smoothed kinematic state (continuous wall-clock seconds, independent of 50Hz tick boundary)
        private double smoothSpeed;
        private double smoothVelX, smoothVelZ;
        private double stridePhase;
        private double bobWeight;
        private double strafeRoll;
        private double turnRoll;
        private double swayX, swayY;
        private double sprintBlend;

        // On-foot jump hop + spring landing cushion
        private double jumpHeight;
        private double jumpVel;
        private double landDip;
        private double landDipVel;
        private bool prevSpaceHeld;

        // Outputs consumed by GameScreen (camera) and FirstPersonHands (arms/weapons)
        internal double EyeOffsetX { get; private set; }
        internal double EyeOffsetY { get; private set; }
        internal double EyeOffsetZ { get; private set; }
        internal double RollOffset { get; private set; }
        internal double FovOffset { get; private set; }
        internal double HandSwayX { get; private set; }
        internal double HandSwayY { get; private set; }
        internal double HandBobX { get; private set; }
        internal double HandBobY { get; private set; }
        internal double HandJumpY { get; private set; }
        internal double StridePhase { get { return stridePhase; } }
        internal double JumpHeight { get { return jumpHeight; } }
        internal bool Airborne { get { return jumpHeight > 0.005 || jumpVel > 0; } }

        internal void Reset()
        {
            lastSeconds = -1;
            haveAngles = false;
            smoothSpeed = smoothVelX = smoothVelZ = stridePhase = bobWeight = 0;
            strafeRoll = turnRoll = swayX = swayY = sprintBlend = 0;
            jumpHeight = jumpVel = landDip = landDipVel = 0;
            prevSpaceHeld = false;
            ClearOutputs();
        }

        private void ClearOutputs()
        {
            EyeOffsetX = EyeOffsetY = EyeOffsetZ = RollOffset = FovOffset = 0;
            HandSwayX = HandSwayY = HandBobX = HandBobY = HandJumpY = 0;
        }

        internal void TriggerJump()
        {
            if (jumpHeight <= 0.02 && jumpVel <= 0)
            {
                jumpVel = 4.35; // Crisp ~0.58s athletic office hop (~0.62m peak)
                landDip = Math.Min(landDip, -0.025);
            }
        }

        internal void Step(double seconds, View view, PlayerBody player, bool driving, bool spaceHeld,
            bool shiftHeld, bool reducedMotion)
        {
            double dt = lastSeconds < 0 ? 0.016 : seconds - lastSeconds;
            lastSeconds = seconds;
            if (dt < 0 || dt > 0.15) dt = 0.016;

            if (reducedMotion || player.RideTicks > 0)
            {
                ClearOutputs();
                haveAngles = false;
                jumpHeight = jumpVel = landDip = landDipVel = 0;
                prevSpaceHeld = spaceHeld;
                return;
            }

            // 1. Trigger crisp on-foot hop when pressing [Space] while NOT driving the cart!
            if (spaceHeld && !prevSpaceHeld && !driving)
                TriggerJump();
            prevSpaceHeld = spaceHeld;

            // Integrate jump gravity + spring landing dip
            if (driving)
            {
                jumpHeight = 0;
                jumpVel = 0;
            }
            else if (jumpHeight > 0 || jumpVel > 0)
            {
                jumpHeight += jumpVel * dt;
                jumpVel -= 15.2 * dt;
                if (jumpHeight <= 0)
                {
                    double impact = Math.Min(1.0, Math.Abs(jumpVel) / 4.5);
                    jumpHeight = 0;
                    jumpVel = 0;
                    landDipVel -= 1.35 * impact;
                }
            }
            // Critically-damped spring for landing cushion recovery
            double springAcc = -landDip * 145.0 - landDipVel * 18.0;
            landDipVel += springAcc * dt;
            landDip += landDipVel * dt;
            if (landDip < -0.13) landDip = -0.13;
            if (landDip > 0.04) landDip = 0.04;

            // 2. Smooth velocity projection + subtle head-inertia cushion on abrupt 0<->4.5 m/s start/stop!
            double speed = player.Velocity.Length;
            double kSpeed = 1.0 - Math.Exp(-14.0 * dt);
            smoothSpeed += (speed - smoothSpeed) * kSpeed;
            double kVel = 1.0 - Math.Exp(-18.0 * dt);
            smoothVelX += (player.Velocity.X - smoothVelX) * kVel;
            smoothVelZ += (player.Velocity.Y - smoothVelZ) * kVel;
            // Subtle ±4cm physical momentum cushion eliminates robotic instant-stop brick-wall feeling with zero input lag
            double lagX = Math.Max(-0.045, Math.Min(0.045, (smoothVelX - player.Velocity.X) * 0.011));
            double lagZ = Math.Max(-0.045, Math.Min(0.045, (smoothVelZ - player.Velocity.Y) * 0.011));

            var fwd = PlanPoint.Forward(view.Yaw);
            var right = PlanPoint.Right(view.Yaw);
            double localForward = player.Velocity.X * fwd.X + player.Velocity.Y * fwd.Y;
            double localStrafe = player.Velocity.X * right.X + player.Velocity.Y * right.Y;

            // 3. Strafe Roll Tilt + Turn Banking (the signature feel of smooth modern 1st-person games!)
            double targetStrafeRoll = driving
                ? 0
                : Math.Max(-0.028, Math.Min(0.028, -localStrafe * 0.0058));
            double kRoll = 1.0 - Math.Exp(-11.5 * dt);
            strafeRoll += (targetStrafeRoll - strafeRoll) * kRoll;

            double yawRate = 0, pitchRate = 0;
            if (haveAngles && dt > 0.0005)
            {
                double dYaw = Math.Atan2(Math.Sin(view.Yaw - lastYaw), Math.Cos(view.Yaw - lastYaw));
                double dPitch = view.Pitch - lastPitch;
                yawRate = Math.Max(-14.0, Math.Min(14.0, dYaw / dt));
                pitchRate = Math.Max(-12.0, Math.Min(12.0, dPitch / dt));
            }
            lastYaw = view.Yaw;
            lastPitch = view.Pitch;
            haveAngles = true;

            double targetTurnRoll = Math.Max(-0.020, Math.Min(0.020, -yawRate * 0.0032));
            turnRoll += (targetTurnRoll - turnRoll) * (1.0 - Math.Exp(-12.0 * dt));

            // 4. Weapon & First-Person Hands Look-Sway spring (hands lag smoothly behind mouse whips!)
            double targetSwayX = Math.Max(-0.048, Math.Min(0.048, -yawRate * 0.0068 - localStrafe * 0.0035));
            double targetSwayY = Math.Max(-0.036, Math.Min(0.036, -pitchRate * 0.0055));
            double kSway = 1.0 - Math.Exp(-11.0 * dt);
            swayX += (targetSwayX - swayX) * kSway;
            swayY += (targetSwayY - swayY) * kSway;

            // 5. Natural Figure-8 Walking Head-Bob + subtle alive idle breathing
            bool onGroundWalking = !driving && jumpHeight <= 0.01 && smoothSpeed > 0.25;
            double walkTarget = onGroundWalking ? Math.Min(1.0, smoothSpeed / 4.2) : 0;
            bobWeight += (walkTarget - bobWeight) * (1.0 - Math.Exp(-10.5 * dt));

            double targetSprint = (!driving && shiftHeld && localForward > 1.8) ? 1.0 : 0.0;
            sprintBlend += (targetSprint - sprintBlend) * (1.0 - Math.Exp(-7.5 * dt));

            if (bobWeight > 0.005)
                stridePhase += Math.Max(1.6, smoothSpeed) * (1.0 + 0.14 * sprintBlend) * dt * 2.25;

            double stepSin = Math.Sin(stridePhase);
            double stepCos = Math.Cos(stridePhase);
            // Smooth grounded step dip: gentle downward weight on each footfall + subtle lateral weight shift
            double bobY = (Math.Abs(stepCos) - 0.65) * 0.056 * bobWeight;
            double bobSide = stepSin * 0.020 * bobWeight;
            // Alive idle breathing so standing still never feels like a frozen security camera
            double breatheY = Math.Sin(seconds * 1.95) * 0.0085 * (1.0 - 0.5 * bobWeight);

            EyeOffsetX = right.X * bobSide + (driving ? 0 : lagX);
            EyeOffsetZ = right.Y * bobSide + (driving ? 0 : lagZ);
            EyeOffsetY = bobY + breatheY + jumpHeight + landDip;
            RollOffset = strafeRoll + turnRoll + stepSin * 0.0055 * bobWeight;
            FovOffset = sprintBlend * 4.2;

            // Counter-phased organic hand figure-8 + jump/land inertia lag
            HandSwayX = swayX;
            HandSwayY = swayY;
            HandBobX = -stepSin * 0.014 * bobWeight;
            HandBobY = (Math.Abs(stepCos) - 0.5) * 0.016 * bobWeight + Math.Sin(seconds * 1.95 - 0.4) * 0.004;
            HandJumpY = Math.Max(-0.065, Math.Min(0.055, -jumpVel * 0.010 + landDip * 0.55));
        }
    }
}
