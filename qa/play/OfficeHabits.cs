using System;
using System.Collections.Generic;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static partial class LeaveCase
    {
        private static void Acting()
        {
            foreach(var kind in new[]{Trait.Sleeper,Trait.Racer,Trait.Lost,Trait.Shy,Trait.Slacker})
            {
                Trip trip=null;
                for(int seed=1;seed<800;++seed)
                {
                    var shift=Deck.ForTower(Shifts,seed).Draw(1);
                    if(shift.Hazard=="M") continue; // no phone summons during the setup
                    var game=OfficeSimulation.Open(shift,8031);
                    var floor=game.Layout.For(0);
                    if(game.Passenger(0).Trait!=kind || game.Passenger(0).Id=="D" ||
                        kind==Trait.Racer && floor.Toys[1].Kind!=ToyKind.Sofa) continue;
                    trip=new Trip(game);
                    Console.Write("Habit {0} seed {1} ",kind,seed);
                    break;
                }
                Check.Eq(true,trip!=null,"missing "+kind);
                var t=trip;
                t.Walk(P(12,12));
                if(kind==Trait.Sleeper) t.Wait(169);
                var input=t.Input();
                input.YawDelta=GroundMotion.Wrap(-Math.PI*.5-t.Player.Yaw);
                input.GrabPressed=input.GrabHeld=true;
                t.Next(input);
                Check.Eq(t.Sim.Passenger(0).Id,t.Sim.Current.Holders[0]);
                input=t.Input();
                input.YawDelta=-t.Player.Yaw;
                t.Next(input);
                if(kind==Trait.Lost)
                {
                    t.Wait(24);
                    input=t.Input();
                    input.GrabHeld=false;input.GrabReleased=true;
                    t.Next(input);
                    var start=t.Sim.Passenger(0);
                    Check.Eq(Detour.WrongLift,start.Detour);
                    t.Wait(34);
                    var stray=t.Sim.Passenger(0);
                    Check.Eq(true,stray.Position.DistanceTo(t.Map.BlueArrival)<start.Position.DistanceTo(t.Map.BlueArrival));
                    t.Wait(61);
                    Check.Eq(Detour.None,t.Sim.Passenger(0).Detour);
                    Check.Eq(0,t.Sim.Passenger(0).Floor);
                }
                if(kind==Trait.Racer)
                {
                    t.Walk(P(12,19.1));
                    t.Wait(50);
                    t.Wait((305-t.Tick%180)%180);
                    Check.Eq(true,t.Map.Toys[1].Contains(t.Sim.Passenger(0).Position),"pad="+t.Map.Toys[1].Center+" rider="+t.Sim.Passenger(0).Position+" hand="+t.Sim.Current.Holders.Count+"  "+t.Room.Number);
                    input=t.Input();
                    input.SlidePressed=true;
                    t.Next(input);
                    t.Wait();
                    var chair=t.Sim.Passenger(0);
                    Check.Eq(t.Tick,chair.TraitAt,"no sofa kick");
                    Check.Eq(true,chair.Rolling && chair.Velocity.Length>12.5);
                    t.Wait(150);
                }
                if(kind==Trait.Sleeper)
                {
                    for(int i=0;i<80 && t.Sim.Passenger(0).TraitAt==0;i++)
                    {
                        input=t.Input();
                        input.YawDelta=GroundMotion.Wrap(Math.Atan2(t.Room.Snitch.Position.X-t.Player.Position.X,
                            t.Player.Position.Y-t.Room.Snitch.Position.Y)-t.Player.Yaw);
                        input.Forward=1;
                        t.Next(input);
                    }
                    Check.Eq(Mishap.Bubble,t.Room.Clash);
                    Check.Eq(true,t.Room.Snitch.Stunned>t.Tick);
                }
                if(kind==Trait.Shy || kind==Trait.Slacker)
                {
                    while(t.Tick<520 && t.Sim.Passenger(0).TraitAt==0) t.Wait();
                    Check.Eq(true,t.Room.Boss.Alive,"no report");
                    Check.Eq(Strike.Waiting,t.Room.Boss.Attack);
                    if(kind==Trait.Slacker)
                    {
                        Check.Eq(Mishap.Disguise,t.Room.Clash);
                        Check.Eq(true,t.Room.Boss.Stunned>t.Tick);
                    }
                    else
                    {
                        Check.Eq(Bulletin.Hide,t.Kit.Story);
                        t.Wait(96);
                        Check.Eq(0,t.Room.Boss.WindUp);
                    }
                }
                Check.Eq(true,t.Sim.Passenger(0).TraitAt>0,"trait never active "+kind);
                Console.WriteLine("active tick {0}",t.Sim.Passenger(0).TraitAt);
            }
        }

        private static void Draws()
        {
            var deck=Deck.ForTower(Shifts,4911);
            var pairs=new HashSet<int>();
            var variety=new HashSet<string>();
            var byRole=new int[7];
            var byTrait=new int[6];
            for(int i=0;i<3600;++i)
            {
                int n=i%4+1;
                var shift=deck.Draw(n);
                var sim=OfficeSimulation.Open(shift,i+5600);
                var team=Enumerable.Range(0,n).Select(sim.Player).ToArray();
                var people=Enumerable.Range(0,n+3).Select(sim.Passenger).ToArray();
                var show=new ShowdownPlay(sim.Layout,team,people,Enumerable.Repeat(true,n).ToArray(),new bool[n]);
                var first=show.Frame().Floor(0);
                int a=(int)first.Left.Role,b=(int)first.Right.Role;
                pairs.Add(Math.Min(a,b)*10+Math.Max(a,b));
                byRole[a]++;byRole[b]++;byTrait[(int)people[0].Trait]++;
                Check.Eq(true,people.Skip(1).Take(3).All(p=>p.Trait==Trait.None),"spoiler");
                show.Step(sim.Current,new PlayerIntent[n],15,sim.Cart);
                var frame=show.Frame();
                var roles=Enumerable.Range(0,4).SelectMany(f=>new[]{frame.Floor(f).Left.Role,frame.Floor(f).Right.Role}).ToArray();
                var traits=people.Take(4).Select(p=>p.Trait).ToArray();
                Check.Eq(6,roles.Take(6).Distinct().Count());
                Check.Eq(2,roles.Skip(6).Distinct().Count());
                Check.Eq(4,traits.Distinct().Count());
                foreach(var group in people.GroupBy(p=>p.Floor))
                    Check.Eq(group.Count(),group.Select(p=>p.Trait).Distinct().Count());
                variety.Add(String.Join("/",roles)+"-"+String.Join("/",traits));
                if(i%27==0)
                {
                    var replay=OfficeSimulation.Open(deck.Restore(shift.Ticket),i+9000);
                    Check.Eq(people[0].Trait,replay.Passenger(0).Trait);
                    Check.Eq(first.Left.Role,replay.Effects.Showdown.Floor(0).Left.Role);
                    Check.Eq(first.Right.Role,replay.Effects.Showdown.Floor(0).Right.Role);
                }
            }
            Console.WriteLine("3600 tours. Opening pairs {0}/15, first role exposures {1}; first traits {2}; distinct full casts {3}",
                pairs.Count,String.Join("/",byRole.Skip(1)),String.Join("/",byTrait.Skip(1)),variety.Count);
            Check.Eq(15,pairs.Count);
            Check.Eq(true,variety.Count>3000);
        }
    }
}
