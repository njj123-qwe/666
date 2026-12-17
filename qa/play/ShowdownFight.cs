using System;
using System.Linq;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static partial class ShowdownCase
    {
        private static void RunChase()
        {
            foreach(Weapon type in new[]{Weapon.Paper,Weapon.Stapler,Weapon.Cannon,Weapon.Shredder})
            {
                var s=new Scene(d=>d.Weapon==type || type==Weapon.Paper);
                if(type!=Weapon.Paper)
                {
                    s.Team[0].Position=s.Map.Annex.Armory;
                    s.Next();
                }
                s.Team[0].Position=new PlanPoint(12,13.2);
                s.Team[0].Yaw=Math.PI;
                s.Next(KitKeys.None,true);
                int initial=s.Tick;
                Check.Eq(type==Weapon.Shredder?5:1,s.View.ShotCount);
                Check.Eq(true,s.Me.Has((int)type));
                s.Wait(10);
                Check.Eq(type==Weapon.Stapler?initial+10:initial,s.Me.FiredAt);
                Check.Eq(true,s.Me.ReadyAt>s.Tick);
            }

            var dodge=new Scene(d=>d.Number!=3);
            dodge.Wait(175);
            Check.Eq(Strike.Report,dodge.Room.Snitch.Attack);
            dodge.Team[0].Position=new PlanPoint(12,2.4);
            dodge.Wait(90);
            Check.Eq(false,dodge.Room.Boss.Alive || dodge.Me.Hurt(dodge.Tick));
            var interrupt=new Scene(d=>d.Number!=3);
            interrupt.Wait(169);
            interrupt.Face(interrupt.Room.Snitch.Position);
            interrupt.Next(KitKeys.None,true);
            interrupt.Wait(24);
            Check.Eq(1,interrupt.Room.Snitch.Health);
            Check.Eq(Strike.Waiting,interrupt.Room.Snitch.Attack);
            Check.Eq(true,interrupt.Room.Snitch.Stunned>interrupt.Tick);
            interrupt.Next(KitKeys.None,true);
            interrupt.Wait(29);
            Check.Eq(false,interrupt.Room.Snitch.Alive || interrupt.Room.Boss.Alive);
            Check.Eq(true,interrupt.Me.Has(StampBook.Snitch));

            // Even when the boss and the reporter take turns, a carrier
            // gets a real interval at walking pace before another slow.
            var cornered=new Scene(d=>d.Number!=3);
            int impacts=0,lastEnd=0;
            for(int i=0;i<1420;++i)
            {
                cornered.Next();
                var k=cornered.Me;
                if(k.HurtAt!=cornered.Tick || !k.Hurt(cornered.Tick)) continue;
                Check.Eq(true,k.HurtAt>=lastEnd+40,"another slow before a recovery window at "+k.HurtAt+
                    " after "+lastEnd);
                lastEnd=k.SlowUntil;
                ++impacts;
            }
            Check.Eq(true,impacts>=4,"no sustained attack scenario");

            // The ring is locked to the original target. Test just inside
            // and just outside the rendered 2.45 metre warning.
            foreach(double offset in new[]{2.44,2.46})
            {
                var edge=new Scene(d=>d.Number==3);
                edge.Wait(332);
                var boss=edge.Room.Boss;
                Check.Eq(Strike.Seal,boss.Attack);
                edge.Team[0].Position=boss.Aim+new PlanPoint(0,offset);
                edge.Wait(boss.ImpactAt-edge.Tick);
                Check.Eq(offset<2.45,edge.Me.Hurt(edge.Tick),"seal edge "+offset);
            }
            var attack=new Scene(d=>d.Number!=3);
            attack.Wait(246);
            Check.Eq(true,attack.Room.Boss.Alive && attack.Me.Hurt(attack.Tick));
            Check.Eq(true,attack.Engine.Scale(0,attack.Tick)<.6);
            attack.Team[0].Position=new PlanPoint(12,17);
            // Remove the caller before the second report can grant a
            // brief immunity window at exactly the stamp impact.
            attack.Crowd[attack.First].Position=attack.Room.Snitch.Position;
            ChairSlide.Launch(ref attack.Crowd[attack.First],attack.Tick,0,Math.PI);
            attack.Next();
            ChairSlide.Clear(ref attack.Crowd[attack.First]);
            attack.Wait(94);
            Check.Eq(Strike.Pie,attack.Room.Boss.Attack);
            int release=attack.Room.Boss.ImpactAt;
            attack.Wait(release-attack.Tick);
            Check.Eq(true,attack.View.ShotCount>0 && attack.View.Shot(0).Pie);
            attack.Wait(42);
            Check.Eq(true,attack.Me.Hurt(attack.Tick));
            attack.Wait(40);
            Check.Eq(Strike.Seal,attack.Room.Boss.Attack);
            attack.Wait(attack.Room.Boss.ImpactAt-attack.Tick);
            Check.Eq(attack.Tick+98,attack.Me.SlowUntil);
            for(int i=0;i<18 && attack.Room.Boss.Alive;++i)
            {
                attack.Face(attack.Room.Boss.Position);
                attack.Next(KitKeys.None,true);
                attack.Wait(19);
            }
            Check.Eq(false,attack.Room.Boss.Alive);
            Check.Eq(true,!attack.Me.Has(StampBook.Boss) && attack.Me.RushUntil>attack.Tick);
            attack.Wait(31);
            attack.Team[0].Position=attack.Room.Boss.Position;
            attack.Next();
            Check.Eq(Weapon.Pan,attack.Me.Weapon);
            Check.Eq(true,attack.Me.Has(StampBook.Boss));
            attack.Next(KitKeys.Weapon);
            Check.Eq(Weapon.Paper,attack.Me.Weapon);
            attack.Next(KitKeys.Weapon);
            Check.Eq(Weapon.Pan,attack.Me.Weapon);
            attack.Team[0].Position=new PlanPoint(12,6);
            attack.Team[0].Yaw=Math.PI;
            attack.Wait(25);
            attack.Next(KitKeys.None,true);
            Check.Eq(Weapon.Pan,attack.View.Shot(0).Weapon);
            attack.Wait(20);
            Check.Eq(true,attack.View.Shot(0).Position.Y>14);
            attack.Wait(20);
            Check.Eq(true,attack.View.Shot(0).Position.Y<12);
            attack.Wait(18);
            Check.Eq(0,attack.View.ShotCount);
            int outAt=attack.Room.Boss.OutAt;
            attack.Wait(336);
            Check.Eq(outAt,attack.Room.Boss.OutAt,"no infinite spawns");
            var bash=new Scene(d=>true);
            bash.Crowd[bash.First].Position=bash.Room.Snitch.Position;
            ChairSlide.Launch(ref bash.Crowd[bash.First],1,0,0);
            bash.Next();
            Check.Eq(true,bash.Me.Has(StampBook.Chair) && bash.Me.Has(StampBook.Snitch));
            Check.Eq(true,bash.Crowd[bash.First].Rolling);
            RunTools();
            Console.WriteLine("OK shots · report · dodge · interrupt · pie · seal · chair · wear · tools");
        }

        private static void RunTools()
        {
            var wall=new Scene(d=>d.Item==Supply.Tape);
            wall.Team[0].Position=wall.Map.Annex.Tool;
            wall.Team[0].Yaw=0;
            wall.Next(KitKeys.Tool);
            Check.Eq(Supply.Tape,wall.Me.Item,"blocked placement is free");
            wall.Team[0].Position=new PlanPoint(12,10);
            wall.Next(KitKeys.Tool);
            Check.Eq(Supply.None,wall.Me.Item);
            var strip=wall.View.Strip(0);
            Check.Eq(true,strip.Until==wall.Tick+700);
            wall.Crowd[wall.First].Position=strip.Center;
            ChairSlide.Launch(ref wall.Crowd[wall.First],1,0,Math.PI*.5);
            wall.Next();
            Check.Eq(-11.6,wall.Crowd[wall.First].Velocity.Y);

            var guard=new Scene(d=>d.Item==Supply.Bubble,2);
            guard.Team[0].Position=guard.Map.Annex.Tool;
            guard.Next(KitKeys.Tool);
            guard.Team[0].Position=new PlanPoint(12,14);
            Check.Eq(true,guard.View.Kit(1).Shield(1));
            guard.Wait(250);
            Check.Eq(false,guard.Room.Boss.Alive);
            Check.Eq(true,guard.Me.Has(StampBook.Reflect)||guard.View.Kit(1).Has(StampBook.Reflect));

            var drink=new Scene(d=>d.Item==Supply.Coffee,2);
            drink.Team[0].Position=drink.Map.Annex.Tool;
            drink.Next();
            drink.Team[0].Position=new PlanPoint(12,2);
            drink.Wait(245);
            Check.Eq(true,drink.View.Kit(1).Hurt(drink.Tick));
            drink.Next(KitKeys.Tool);
            Check.Eq(true,drink.Me.Has(StampBook.Rescue) && drink.View.Kit(1).RushUntil>drink.Tick);
            Check.Eq(false,drink.View.Kit(1).Hurt(drink.Tick));
            var help=new Scene(d=>d.Number!=3,2);
            help.Team[0].Position=new PlanPoint(12,2);
            help.Wait(246);
            Check.Eq(true,help.View.Kit(1).Hurt(help.Tick));
            help.Team[0].Position=new PlanPoint(11.25,15.54);
            help.Face(help.Team[1].Position);
            help.Next(KitKeys.None,true);
            help.Wait(6);
            Check.Eq(true,help.Me.Has(StampBook.Rescue) && !help.View.Kit(1).Hurt(help.Tick));

            var remote=new Scene(d=>d.Item==Supply.Remote);
            int i=remote.First;
            remote.Team[0].Position=remote.Map.Annex.Tool;
            remote.Crowd[i].Active=false;
            remote.Next(KitKeys.Tool);
            Check.Eq(Supply.Remote,remote.Me.Item);
            remote.Crowd[i].Active=true;
            remote.Next(KitKeys.Tool);
            Check.Eq(Supply.None,remote.Me.Item);
            Check.Eq(true,remote.Engine.Called(i));
            var goal=remote.Team[0].Position;
            for(int t=0;t<380 && remote.Engine.Called(i);++t)
            {
                remote.Engine.Guide(i,ref remote.Crowd[i]);
                remote.Next();
            }
            Check.Eq(true,remote.Crowd[i].Position.DistanceTo(goal)<1.17,"remote called through the office");

            foreach(Workwear kind in new[]{Workwear.Shoes,Workwear.Badge,Workwear.Gloves})
            {
                var s=new Scene(d=>d.Wear==kind && d.Number!=3);
                s.Team[0].Position=s.Map.Annex.HiddenDoor;
                s.Next();
                s.Team[0].Position=s.Map.Annex.Locker;
                s.Next();
                Check.Eq(kind,s.Me.Wear);
                if(kind==Workwear.Shoes) Check.Eq(1.19,s.Engine.Scale(0,s.Tick));
                if(kind==Workwear.Badge)
                {
                    s.Team[0].Position=OfficeLayout.PlayerStart;
                    s.Wait(245);
                    Check.Eq(true,s.Me.ArmorReady>s.Tick && !s.Me.Hurt(s.Tick) && !s.Room.Boss.Alive);
                }
                if(kind==Workwear.Gloves)
                {
                    s.Next(KitKeys.None,true);
                    Check.Eq(12,s.Me.ReadyAt-s.Tick);
                }
            }
        }
    }
}
