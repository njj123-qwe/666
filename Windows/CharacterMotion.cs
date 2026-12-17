using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeCast
    {
        private struct Motion
        {
            public double Yaw, Lean, Swing, Stride, Tug, Sit, Tip, Rock, Phone, Wave, Catch, Slip, Free, Walk;
            public double Ready, Wheel, Lift, Running;
            public double Send, Receive;
            public SlideChair Chair;
            public int Seat, Boarded, Owner, Passenger;
            public bool Touched;
        }

        // Slots 0–6 follow the roster order. Slots 7–10 follow player slot numbers,
        // including holes after disconnect. Positions always come from the simulation.
        private readonly Motion[] motion=new Motion[11];
        private int lastTick=-1;
        private long round;
        private static double Clamp(double x,double low,double high) { return Math.Min(high,Math.Max(low,x)); }
        private static double Mix(double x,double y,double t) { return x+(y-x)*t; }
        private static V3 Mix(V3 x,V3 y,double t) { return x+(y-x)*t; }
        private static double Smooth(double q) { q=Clamp(q,0,1); return q*q*(3-2*q); }
        private static double Angle(double q) { return Math.Atan2(Math.Sin(q),Math.Cos(q)); }
        private static double SeatYaw(double heading,int seat) { return heading+Math.PI+(seat==0?1:-1)*1.01; }

        public void Reset()
        {
            Array.Clear(motion,0,motion.Length);
            Array.Clear(poses,0,poses.Length);
            Array.Clear(shown,0,shown.Length);
            lastTick=-1;
            round=0;
        }

        private void Advance(Snapshot state,OfficeEffects fx,CartBody cart,PlayerBody[] players,PassengerBody[] bodies)
        {
            int tick=state.Tick;
            if (round!=state.RoundId || tick<lastTick) Reset();
            if (lastTick==tick) return;
            round=state.RoundId;
            bool first=lastTick<0;
            int dt=first?1:tick-lastTick;
            lastTick=tick;
            double ease=first?1:1-Math.Pow(.73,dt);
            double limb=first?1:1-Math.Pow(.63,dt);
            var rescue=fx.Latest(Cue.Rescue,activeFloor);
            bool helping=rescue.SavedId!=null && fx.GestureFor("E")==Gesture.Catch;
            var drop=fx.Latest(Cue.Drop,activeFloor);
            var loading=fx.Latest(Cue.Load,activeFloor);
            for (int k=0;k<state.Connected.Count;k++)
            {
                int slot=state.Connected[k];
                var p=players[slot];
                if (!OnStage(p)) { motion[7+slot]=default(Motion); continue; }
                string held;
                state.Holders.TryGetValue(slot,out held);
                bool grab=p.Focus.Hand==HandAction.Grab || p.Focus.Hand==HandAction.Take;
                var m=motion[7+slot];
                m.Yaw=p.Yaw;
                m.Ready=Mix(m.Ready,grab && held==null?1:0,ease);
                m.Wheel=Mix(m.Wheel,held=="cart"?1:0,limb);
                m.Tug=Mix(m.Tug,held!=null && held!="cart"?1:0,limb);
                m.Walk=Mix(m.Walk,Math.Min(1,p.Velocity.Length/4.5),ease);
                m.Stride+=m.Walk*dt*.29;
                m.Passenger=-1;
                m.Send=m.Receive=0;
                if(fx.Tower!=null)
                foreach(var e in fx.Tower.Feedback)
                {
                    if(e.Floor!=activeFloor) continue;
                    int age=tick-e.Tick;
                    if(e.Kind==ToyCue.Launch && e.Sender==slot && held==null)
                        m.Send=Smooth((age+1)/4.0)*(1-Smooth((age-5)/12.0));
                    if(e.Kind==ToyCue.Catch && e.Catcher==slot && held==e.Id)
                        m.Receive=Smooth((age+1)/3.0)*(1-Smooth((age-4)/13.0));
                }
                motion[7+slot]=m;
            }
            for (int i=0;i<state.Total;i++)
            {
                var b=bodies[i];
                if (!OnStage(b)) continue;
                var m=motion[i];
                int seat=state.Seats.IndexOf(b.Id),owner=-1;
                for (int k=0;k<state.Connected.Count;k++)
                {
                    int slot=state.Connected[k];
                    string held;
                    if (OnStage(players[slot]) && state.Holders.TryGetValue(slot,out held) && held==b.Id)
                    {
                        owner=slot;
                        motion[7+slot].Passenger=i;
                        break;
                    }
                }
                ReturnState returning;
                bool running=state.Returns.TryGetValue(b.Id,out returning) && returning.Walking;
                bool ejected=drop.DroppedId==b.Id && owner<0 && seat<0 && !running;
                int age=tick-drop.Tick;
                m.Slip=ejected?1-Smooth(age/28.0):0;
                // The rail has a seat even while a colleague is in hand. Only
                // animate the copy, leaving catches and delivery with the host.
                if(owner>=0 && fx.Showdown!=null && fx.Showdown.Kit(owner).RailAt>0)
                {
                    b.SlideTick=fx.Showdown.Kit(owner).RailAt;
                    b.SlideMetres=Math.Max(0,tick-b.SlideTick-9)*CameraRail.Step;
                }
                if(fx.Tower!=null) m.Chair.Advance(b,fx,dt,first);
                m.Touched|=owner>=0 || seat>=0 || running || ejected || b.Yaw!=0 || b.OnChair;
                double yaw=m.Touched?b.Yaw:AtRest[i];
                if (seat>=0)
                {
                    if (first || seat!=m.Seat)
                        m.Boarded=loading.Flags!=Cue.None?loading.Tick:first || dt>9?tick-24:tick;
                    int boarded=tick-m.Boarded;
                    m.Sit=Smooth((boarded+1)/9.0);
                    m.Lift=boarded>25?0:Math.Sin(Math.PI*Math.Min(1,boarded/10.0))*.138+
                        (boarded>10?Math.Sin((boarded-10)/15.0*Math.PI*2)*.018:0);
                    yaw=SeatYaw(cart.Yaw,seat);
                }
                else
                {
                    m.Lift=0;
                    m.Sit=Mix(m.Sit,0,ease);
                    if (ejected) m.Sit=1-Smooth(age/17.0);
                    if (owner>=0)
                    {
                        var aim=players[owner].Position-b.Position;
                        yaw=Math.Atan2(aim.X,-aim.Y);
                    }
                }
                // Rotate with the actual board throughout a turn. Damp only the
                // change between walking and boarding, never the wheel heading.
                if (first || seat>=0 && m.Sit>.99) m.Yaw=yaw;
                else if (b.OnChair) m.Yaw+=Clamp(Angle(yaw-m.Yaw)*limb,-.436*dt,.436*dt);
                else m.Yaw+=Angle(yaw-m.Yaw)*limb;
                m.Seat=seat;
                m.Owner=owner;
                m.Tug=Mix(m.Tug,owner>=0?1:0,limb);
                m.Walk=Mix(m.Walk,seat<0 && !b.OnChair?Math.Min(1,b.Velocity.Length/2.6):0,ease);
                m.Running=Mix(m.Running,running?1:0,ease);
                m.Stride+=m.Walk*dt*(running?.32:.235);
                double speed=Math.Min(1,Math.Abs(cart.Speed)/4.5);
                double bank=seat<0?0:Clamp(cart.YawRate*.4,-1,1)*speed;
                double previous=m.Lean;
                m.Lean=Mix(previous,bank,ease);
                m.Swing=Mix(m.Swing,previous,first?1:1-Math.Pow(.83,dt));
                m.Tip=Mix(m.Tip,seat<0?0:cart.Speed/5.2,ease);
                m.Rock=Mix(m.Rock,m.Tip,first?1:1-Math.Pow(.81,dt));

                var gesture=fx.GestureFor(b.Id);
                m.Phone=Mix(m.Phone,gesture==Gesture.Phone?1:0,limb);
                m.Wave=Mix(m.Wave,gesture==Gesture.Wave?1:0,ease);
                bool pair=helping && (b.Id=="E" || b.Id==rescue.SavedId);
                m.Catch=pair?Smooth((tick-rescue.Tick+1)/6.0)*Smooth((40-tick+rescue.Tick)/11.0):0;
                int progress;
                m.Free=state.Progress.TryGetValue(b.Id,out progress)?Smooth((progress-10)/19.0):0;
                motion[i]=m;
            }
        }
    }
}
