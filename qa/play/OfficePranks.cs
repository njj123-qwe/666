using System;
using System.Linq;
using OffDuty.Rules.Tests;

namespace OffDuty.Play
{
    // Test assembly only. Place the cast before the first tick. All attacks,
    // impacts, counterplay, drops and rewards use the real host update.
    internal sealed partial class ShowdownPlay
    {
        internal void PlaceCast(DepartmentState opening) { rooms[0]=opening; }
    }
}

namespace OffDuty.Play.Tests
{
    internal static partial class ShowdownCase
    {
        private static Manager StandAt(double x,double y,int hp=3,int freeze=0)
        {
            return new Manager { Position=new PlanPoint(x,y), Health=hp, Maximum=hp, Stunned=freeze };
        }

        private static Scene Stage(Role actor,Manager other,Manager boss,Role second=Role.Flatter)
        {
            var s=new Scene(floor=>floor.Number==3);
            var d=s.Room;
            d.Snitch=new Manager();
            d.Boss=boss;
            d.Left=new Deputy { Role=actor,Body=StandAt(12,17.5) };
            d.Right=new Deputy { Role=second,Body=other };
            s.Engine.PlaceCast(d);
            s.Team[0].Position=new PlanPoint(8,17.5);
            return s;
        }

        private static void ActionStart(Scene s)
        {
            s.Next();
            Check.Eq(Strike.Trick,s.Room.Left.Body.Attack,"windup "+s.Room.Left.Role);
            int end=s.Room.Left.Body.ImpactAt;
            s.Wait(end-s.Tick-1);
            Check.Eq(0,s.Room.Left.Body.Impact);
            s.Next();
            Check.Eq(end,s.Room.Left.Body.Impact);
        }

        private static void Pranks()
        {
            var empty=new Manager();
            var boss=StandAt(11,14,6,260);
            var thief=Stage(Role.Credit,empty,empty);
            thief.Face(thief.Room.Left.Body.Position);
            thief.Next(fire:true);thief.Wait(11);
            Check.Eq(Mishap.Bait,thief.Room.Clash);
            Check.Eq(2,thief.Room.Left.Body.Health);
            Check.Eq(true,thief.Room.Left.Body.Stunned>thief.Tick+135);

            var guard=Stage(Role.Flatter,empty,boss,Role.Meeting);
            ActionStart(guard);
            Check.Eq(true,guard.Room.Applause(guard.Tick));
            guard.Face(boss.Position);
            guard.Next(fire:true);guard.Wait(13);
            Check.Eq(Mishap.Applause,guard.Room.Clash);
            Check.Eq(6,guard.Room.Boss.Health);
            Check.Eq(2,guard.Room.Left.Body.Health);
            Check.Eq(false,guard.Room.Applause(guard.Tick));
            guard.Wait(9);guard.Next(fire:true);guard.Wait(13);
            Check.Eq(5,guard.Room.Boss.Health,"second shot must reach the boss");

            var pan=Stage(Role.Blame,empty,boss);
            ActionStart(pan);
            pan.Face(pan.Room.Left.Body.Position);
            pan.Next(fire:true);pan.Wait(13);
            Check.Eq(Mishap.Deflect,pan.Room.Clash);
            Check.Eq(Role.Boss,pan.Room.Victim);
            Check.Eq(3,pan.Room.Left.Body.Health);
            Check.Eq(5,pan.Room.Boss.Health);
            Check.Eq(false,pan.Room.Left.Working(pan.Tick));

            var meetup=Stage(Role.Meeting,empty,StandAt(12,14,6));
            var pos=meetup.Room.Boss.Position;
            ActionStart(meetup);
            Check.Eq(Mishap.Meeting,meetup.Room.Clash);
            Check.Eq(Role.Boss,meetup.Room.Victim);
            Check.Eq(6,meetup.Room.Boss.Health);
            Check.Eq(true,meetup.Room.Boss.Position.Y>pos.Y && meetup.Room.Boss.Stunned>meetup.Tick);
            Check.Eq(Strike.Waiting,meetup.Room.Boss.Attack);

            var cam=Stage(Role.Monitor,StandAt(8,16.3,3,200),empty,Role.Overtime);
            ActionStart(cam);
            cam.Next();
            Check.Eq(Mishap.Photo,cam.Room.Clash);
            Check.Eq(Role.Overtime,cam.Room.Victim);
            Check.Eq(0,cam.Me.HurtAt);
            Check.Eq(0,cam.Room.Left.Until);

            var dodge=Stage(Role.Monitor,empty,empty);
            dodge.Next();
            var target=dodge.Room.Left.Body.Aim;
            dodge.Team[0].Position=new PlanPoint(5,17.5);
            dodge.Wait(Manager.Duration(Strike.Trick));
            Check.Eq(true,dodge.Room.Left.Working(dodge.Tick));
            dodge.Face(target);
            dodge.Next(fire:true);dodge.Wait(10);
            Check.Eq(0,dodge.Room.Left.Until);
            Check.Eq(0,dodge.Me.HurtAt);
            Check.Eq(Bulletin.Interrupt,dodge.Me.Story);

            var dash=Stage(Role.Overtime,StandAt(10,17.5,3,205),empty,Role.Blame);
            ActionStart(dash);dash.Wait(12);
            Check.Eq(Mishap.Charge,dash.Room.Clash);
            Check.Eq(Role.Blame,dash.Room.Victim);
            Check.Eq(true,dash.Room.Right.Body.Position.X<9);
            Check.Eq(true,dash.Room.Left.Body.Stunned>dash.Tick);
            Check.Eq(0,dash.Me.HurtAt);
            Check.Eq(0,dash.Clock.Current.Points);

            // An armed deputy can also bounce the boss's projectile. No free
            // prize or damage for a pure AI-on-AI hit.
            var pie=Stage(Role.Blame,empty,StandAt(16,17.5,6));
            var d=pie.Room;
            d.Left.Until=180;
            pie.Engine.PlaceCast(d);
            pie.Wait(94);
            Check.Eq(Mishap.Deflect,pie.Room.Clash);
            Check.Eq(Role.Boss,pie.Room.Victim);
            Check.Eq(true,pie.Room.Boss.Stunned>pie.Tick);
            Check.Eq(6,pie.Room.Boss.Health);
            Check.Eq(0,pie.Me.HurtAt);

            var forge=Stage(Role.Meeting,empty,StandAt(12,14,1,100));
            forge.Face(forge.Room.Boss.Position);
            forge.Next(fire:true);forge.Wait(39);
            Check.Eq(true,forge.Room.Prize(forge.Tick));
            forge.Team[0].Position=forge.Room.Boss.Position;
            forge.Next();
            Check.Eq(Weapon.Pan,forge.Me.Weapon);
            forge.Face(forge.Map.Annex.Form);
            forge.Next(fire:true);forge.Wait(22);
            Check.Eq(true,forge.Room.Approved && forge.Room.Forged && forge.Map.SideOpen);
            Check.Eq(0,forge.Clock.Current.Points);
            int at=forge.Room.SignedAt;
            forge.Wait(70);forge.Next(fire:true);forge.Wait(30);
            Check.Eq(at,forge.Room.SignedAt);
            Check.Eq(at+400,forge.Me.RushUntil,"one approval per floor");
            Console.WriteLine("OK six tricks, decoy, second shot, friendly pie, photo, meeting, charge and pan approval");
        }
    }
}
