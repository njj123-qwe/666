using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One buffer for the current player. Clear on every change of focus or input context.
    public sealed class GameInput
    {
        internal const double StandardGain = .0025;
        internal const double MouseGain = .0018;
        internal const double PitchLimit = 1.22;

        private IntentBuffer pending=new IntentBuffer();
        private IntentBuffer grip=new IntentBuffer();
        private double pendingYaw, pendingPitch;
        private double padForward, padStrafe;
        private bool w,a,s,d,d5Held,shiftBoost;
        private bool release;
        public bool MouseHeld {get;private set;}
        internal double PendingYaw {get{return pendingYaw;}}
        internal double PendingPitch {get{return pendingPitch;}}

        public void Clear(bool releaseHeld=false)
        {
            CrossFloor(false);
            release=releaseHeld;
        }

        internal void ClearExceptGrip()
        {
            pending=new IntentBuffer();
            pendingYaw=pendingPitch=padForward=padStrafe=0;
            w=a=s=d=d5Held=shiftBoost=false;
        }

        // A passenger starts fresh on arrival. The driver may still be holding
        // the same empty cart, or release its handle while the doors are shut.
        internal void CrossFloor(bool driving)
        {
            ClearExceptGrip();
            if(driving) return;
            grip=new IntentBuffer();
            MouseHeld=false;
        }

        public void Key(Keys key,bool down)
        {
            switch(key)
            {
                case Keys.W:w=down; break;
                case Keys.A:a=down; break;
                case Keys.S:s=down; break;
                case Keys.D:d=down; break;
                case Keys.LButton:MouseHeld=down;grip.SetGrab(down); break;
                case Keys.RButton:pending.SetSlide(down); break;
                case Keys.G:pending.SetTool(down); break;
                case Keys.D1:pending.SetWeapon(down); break;
                case Keys.D2:pending.SetWear(down); break;
                case Keys.D3:pending.SetShop1(down); break;
                case Keys.D4:pending.SetShop2(down); break;
                case Keys.D5:d5Held=down; pending.SetShop3(d5Held || shiftBoost); break;
                case Keys.D6:pending.SetReroll(down); break;
                case Keys.D7:pending.SetGacha(down); break;
                case Keys.T:pending.SetDrop(down); break;
                case Keys.C:pending.SetToss(down); break;
                case Keys.F:pending.SetLift(down); break;
                case Keys.E:pending.SetUse(down); break;
                case Keys.R:pending.SetRecover(down); break;
                case Keys.Space:pending.SetBrake(down); break;
                case Keys.Q:pending.SetCancel(down); break;
            }
            UpdateAxes();
        }

        internal void SetGamepadMove(double forward,double strafe)
        {
            padForward=forward;
            padStrafe=strafe;
            UpdateAxes();
        }

        private void UpdateAxes()
        {
            double kf=(w?1:0)-(s?1:0);
            double ks=(d?1:0)-(a?1:0);
            pending.Forward=kf!=0?kf:padForward;
            pending.Strafe=ks!=0?ks:padStrafe;
        }

        internal void SetBoost(bool held)
        {
            if(shiftBoost==held) return;
            shiftBoost=held;
            pending.SetShop3(d5Held || shiftBoost);
        }

        internal void TriggerEmote(EmoteKind kind)
        {
            pending.TriggerEmote(kind);
        }

        internal void TriggerToss()
        {
            pending.SetToss(true);
            pending.SetToss(false);
        }

        private void AccumulateLook(double yawDelta,double pitchDelta)
        {
            pendingYaw+=yawDelta;
            pendingPitch+=pitchDelta;
            pending.Look(yawDelta,pitchDelta);
        }

        public void Look(int dx,int dy,int sensitivity)
        {
            Look(dx,dy,sensitivity,false);
        }

        internal void Look(int dx,int dy,int sensitivity,bool invertY)
        {
            double gain=StandardGain*sensitivity/100;
            AccumulateLook(dx*gain,dy*(invertY?gain:-gain));
        }

        internal void LookRaw(int dx,int dy,int sensitivity,bool invertY)
        {
            double gain=MouseGain*sensitivity/100;
            AccumulateLook(dx*gain,dy*(invertY?gain:-gain));
        }

        internal void LookRadians(double yawDelta,double pitchDelta)
        {
            AccumulateLook(yawDelta,pitchDelta);
        }

        public PlayerIntent Read(long round,int slot,int sequence,bool tap)
        {
            pendingYaw=pendingPitch=0;
            if(release)
            {
                // Reach handles tap and hold differently. A real release here
                // also covers a changed grab mode while the game was paused.
                release=false;
                return new PlayerIntent(round,slot,sequence) { GrabReleased=true };
            }
            pending.TapMode=tap;
            var sample=pending.Read(round,slot,sequence);
            var left=grip.Read(round,slot,sequence);
            sample.GrabHeld=left.GrabHeld;
            sample.GrabPressed=left.GrabPressed;
            sample.GrabReleased=left.GrabReleased;
            return sample;
        }
    }
}
