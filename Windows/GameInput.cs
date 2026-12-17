using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One buffer for the current player. Clear on every change of focus or input context.
    public sealed class GameInput
    {
        private IntentBuffer pending=new IntentBuffer();
        private IntentBuffer grip=new IntentBuffer();
        private bool w,a,s,d;
        private bool release;
        public bool MouseHeld {get;private set;}

        public void Clear(bool releaseHeld=false)
        {
            CrossFloor(false);
            release=releaseHeld;
        }

        internal void ClearExceptGrip()
        {
            pending=new IntentBuffer();
            w=a=s=d=false;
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
                case Keys.F:pending.SetLift(down); break;
                case Keys.E:pending.SetUse(down); break;
                case Keys.R:pending.SetRecover(down); break;
                case Keys.Space:pending.SetBrake(down); break;
                case Keys.Q:pending.SetCancel(down); break;
            }
            pending.Forward=(w?1:0)-(s?1:0);
            pending.Strafe=(d?1:0)-(a?1:0);
        }

        public void Look(int dx,int dy,int sensitivity)
        {
            double gain=.0025*sensitivity/100;
            pending.Look(dx*gain,dy*-gain);
        }

        public PlayerIntent Read(long round,int slot,int sequence,bool tap)
        {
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
