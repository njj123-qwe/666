using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeCast
    {
        private readonly PlanPoint[] marks=new PlanPoint[11], origins=new PlanPoint[11];
        private readonly bool[] shown=new bool[11];
        private readonly double[] mobility=new double[11];
        private readonly int[] lanes=new int[11];

        // People can occupy the same simulated disk (especially while stamping).
        // Separate overlapping costumes only, keeping the camera, drive position,
        // trolley seats and rule samples untouched. A carrier and rider prefer the
        // same lane so arms never reach across somebody else's face.
        private void Arrange(Snapshot state,PlayerBody[] players,PassengerBody[] bodies,int viewer)
        {
            Array.Clear(shown,0,shown.Length);
            for (int i=0;i<state.Total;i++)
            {
                if (!OnStage(bodies[i]) || state.Delivered.Contains(bodies[i].Id)) continue;
                shown[i]=true;
                marks[i]=origins[i]=bodies[i].Position;
                mobility[i]=motion[i].Seat>=0 || motion[i].Owner>=0 && motion[i].Owner==viewer?0:1;
                lanes[i]=motion[i].Owner<0?4+i:motion[i].Owner;
            }
            for (int k=0;k<state.Connected.Count;k++)
            {
                int slot=state.Connected[k];
                if (!OnStage(players[slot])) continue;
                int i=slot+7;
                marks[i]=origins[i]=players[slot].Position;
                // Local bodies are invisible. Keep other actors on their game
                // positions when a player intentionally walks right through them.
                shown[i]=slot!=viewer;
                mobility[i]=motion[i].Wheel>.4?0:1;
                lanes[i]=slot;
            }
            int held=viewer<0?-1:motion[7+viewer].Passenger;
            if (held>=0)
            {
                var axis=origins[held]-origins[viewer+7];
                if (axis.Length>.1)
                {
                    var forward=axis*(1/axis.Length);
                    var right=new PlanPoint(-forward.Y,forward.X);
                    for (int i=0;i<state.Total;i++) if (i!=held && shown[i])
                    {
                        var diff=origins[i]-origins[held];
                        if (diff.Length>.64) continue;
                        int lane=(lanes[i]+4-viewer)%4;
                        var offset=lane==3?forward*.66:right*(lane==1?-.65:.65)-forward*.030;
                        Separate(i,(offset-diff)*Smooth((.64-diff.Length)/.41));
                    }
                }
            }
            for (int step=0;step<7;step++)
            {
                bool touched=false;
                for (int i=0;i<11;i++) if (shown[i])
                for (int j=i+1;j<11;j++) if (shown[j])
                {
                    double total=mobility[i]+mobility[j];
                    if (total==0) continue;
                    PlanPoint delta=marks[j]-marks[i];
                    double gap=delta.Length;
                    if (gap>=.597) continue;
                    if (gap<.17)
                    {
                        double sign=lanes[j]<lanes[i]?-1:1;
                        delta=new PlanPoint(sign,.48*((lanes[j]&1)-(lanes[i]&1)));
                    }
                    var n=delta*((.60-gap)/(total*delta.Length));
                    Separate(i,n*(-mobility[i]));
                    Separate(j,n*mobility[j]);
                    touched=true;
                }
                if (!touched) break;
            }
            if (held<0) return;
            // Carriers at the very same point are hidden by proximity, but
            // their hands must still follow the side their passenger occupies.
            for (int i=0;i<state.Total;i++)
            {
                int slot=motion[i].Owner;
                if (!shown[i] || slot<0 || slot==viewer) continue;
                int who=slot+7;
                double gap=origins[who].DistanceTo(origins[viewer+7]);
                if (gap>=.59) continue;
                shown[who]=false;
                var heading=PlanPoint.Right(motion[slot+7].Yaw);
                var offset=marks[i]-origins[i];
                var across=offset.X*heading.X+offset.Y*heading.Y;
                marks[who]=origins[who]+heading*across;
            }
        }

        private void Separate(int index,PlanPoint delta)
        {
            if (mobility[index]==0) return;
            PlanPoint p=marks[index]+delta;
            var offset=p-origins[index];
            if (offset.Length>.82) p=origins[index]+offset*(.82/offset.Length);
            if (OfficeLayout.Delivery.Contains(origins[index]))
                p=new PlanPoint(Clamp(p.X,11.31,12.69),Clamp(p.Y,.5,3.3));
            if (activeMap.CanPass(origins[index],p,.301)) marks[index]=p;
        }
    }
}
