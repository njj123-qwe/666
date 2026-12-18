using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        // Draw the real new room before its first reveal. The two opaque leaves
        // overlap at the seam through step 29. A five-tick frame can jump
        // straight from 24 to 29 and must still show the arrival sign.
        internal void Ride(PlayerBody viewer,OfficeEffects effects,bool still)
        {
            int left=viewer.RideTicks;
            if(effects.Tower==null || left==0) return;
            Begin(Math.Min(G.Width/960.0,G.Height/630.0));
            int elapsed=LiftRide.Duration-left;
            double closed=still?1:Math.Min(1,Math.Min(elapsed/12.0,left/6.0));
            closed=closed*closed*(3-2*closed);
            double edge=Mid*closed;
            // Keep the low-motion cabin stationary and fade the world at each end.
            double opacity=still?Math.Min(1,Math.Min(elapsed/4.0,left/4.0)):1;
            for(int side=-1;side<=1;side+=2)
            {
                double x=side<0?edge:W-edge;
                At(x,0);
                G.Scale(-side,1,1);
                Band(-Mid-2,-2,Mid+3,H+4,0x184961,0x0d293e,opacity);
                Band(-Mid-2,H*.13,Mid-22,H*.66,0x337892,0x173d5b,.89*opacity);
                Box(-Mid-2,H*.13,Mid-22,4,0x88d6de,0,.7*opacity);
                for(int stripe=0;stripe<4;stripe++)
                {
                    double y=H*(.24+.034*stripe);
                    Stroke(-Mid-25,y+Mid*.24,-27,y,11,0x73ddfc,.082*opacity);
                }
                Box(-Mid-2,H*.72,Mid-20,12,0x17344a,0,opacity);
                Box(-Mid-2,H*.72,Mid-20,4,0xffcb70,0,opacity);
                Box(-26,-2,4,H+4,0x79c6d6,0,opacity);
                Box(-19,-2,12,H+4,0x133041,0,opacity);
                Box(-13,-2,6,H+4,0x60e5ff,0,opacity);
                Box(-5,-2,6,H+4,0x071f2f,0,opacity);
                Back();
            }
            if(closed<1 || opacity<1) return;
            double yMid=H*.49;
            Box(Mid-220,yMid-55,440,120,0x071f2f,22,.55);
            Box(Mid-220,yMid-62,440,120,0x89cee1,22);
            Box(Mid-215,yMid-57,430,110,Deep,18);
            Box(Mid-204,yMid-46,83,88,0x195d98,12);
            Arrow(Mid-180,yMid-5,0,1.28,White);
            Arrow(Mid-145,yMid+3,Math.PI,1.28,White);
            bool arrived=left<=LiftRide.Opening;
            string title=arrived?Department(effects.Tower.Number(viewer.Floor)):Loc.T("ELEVATOR","正在换楼");
            Type(title,Mid-98,yMid-13,32,White,0,limit:294);
            int total=Math.Min(9,Math.Max(4,effects.Tower.FloorCount));
            double segW=(288.0-(total-1)*6)/total;
            for(int i=0;i<total;i++)
                Box(Mid-96+i*(segW+6),yMid+20,segW,8,
                    i==viewer.Floor?Gold:effects.Tower.Visited(i)?Blue:0x32616e,4);
        }
    }
}
