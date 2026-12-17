using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class W3Case
    {
        internal static OfficeSimulation Meeting(Roster roster)
        {
            var sim=OfficeSimulation.Open(roster.Create("T1","P",4),308);
            // Meet in the main aisle. All four carriers aim and stop in the same place.
            for (int i=0;i<4;i++)
            {
                var player=new W3Ride(sim,i);
                player.Approach(i);
                player.Grab(i);
                if (i==0) player.Walk(12,13.3,-Math.PI/2);
                else
                {
                    if (i==2) player.Walk(20,4,Math.PI);
                    player.Walk(12,4,i==1?-Math.PI/2:Math.PI/2);
                }
                player.Walk(12,5.35,0);
                player.Step(12,pitch:-.1);
            }
            Check.That(sim.Current.Holders.Count==4,"Failed to meet all coworkers");
            return sim;
        }

        private static void Crowd(Roster roster)
        {
            var sim=Meeting(roster);
            for (int k=0;k<93;k++)
            {
                var input=new PlayerIntent[4];
                for (int i=0;i<4;i++)
                    input[i]=new PlayerIntent(sim.Current.RoundId,i,sim.Current.Tick+1) {Forward=k<34?1:0,GrabHeld=true};
                sim.Tick(input);
                if (sim.Current.Progress["A"]!=24) continue;
                Check.That(sim.Current.Progress["D"]>0,"Not simultaneous");
                for (int i=0;i<4;i++)
                using (var bare=Frame(sim,null,false,i))
                using (var photo=Frame(sim,"lift-"+i,true,i))
                {
                    // The shorter C has his eyes lower. Hair behind his scalp is harmless.
                    int blue=Count(photo,bare,542,i==2?412:274,735,528,c=>c.R<60 && c.G<80 && c.B>c.R*1.58 && c.B>40);
                    int skin=Count(photo,bare,542,274,735,528,c=>c.R>190 && c.R>c.G+21 && c.G>c.B+16);
                    Console.WriteLine("Shared lift, viewer {0}, navy hair {1}, skin {2}",i,blue,skin);
                    if (i!=1) Require(blue<800,"Another passenger covers the held coworker for slot "+i);
                    if (i==2)
                    {
                        int jacket=Count(photo,bare,475,525,552,608,c=>c.R>155 && c.G<89 && c.B>33);
                        Console.WriteLine("C behind D's sleeve "+jacket);
                        Require(jacket<180,"Red sleeve crosses C's face");
                    }
                    Require(skin>740,"My coworker is not visible at the lift");
                }
            }
            Check.That(sim.Current.Delivered.Count==4,"Expected four deliveries");
            Shot(sim,"lift-after");
        }
    }
}
