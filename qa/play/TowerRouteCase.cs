using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OffDuty.Rules;

namespace OffDuty.Play.Tests
{
    // One iterator per pair of hands. Make progress only through normal input
    // samples, sharing one clock and one set of people across all floors.
    internal static class TowerRouteCase
    {
        private static readonly PlanPoint Hall = new PlanPoint(12,5);
        private static readonly PlanPoint Blue = new PlanPoint(16.8,5);

        public static void Run()
        {
            Verify(Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv")),false);
        }

        private static void Expect(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }

        private static string Desk(Shift shift, int index, bool variants)
        {
            var place = shift.Tower.Places[index];
            var floor = shift.Tower.Floors[place.Floor];
            string id = floor.Number+"F-"+floor.Layout+"-"+place.Station;
            return variants ? id+"-"+floor.MainVariant+"-"+floor.SecondKind+floor.SecondVariant : id;
        }

        internal static void Verify(Roster roster, bool variants)
        {
            var desks = new HashSet<string>();
            var first = new HashSet<int>();
            var incidents = new HashSet<string>();
            var gears = new HashSet<string>();
            int leavesChecked=0, falseWins=0, total=0;
            int expected = variants ? 1008 : 126;
            var phone = new Journey(roster,127,1);
            phone.Play(-1, ignorePhone:true);
            Console.WriteLine("Recovered missed call, all-home step="+phone.State.Tick);
            var disconnected = new Journey(roster,508,4);
            disconnected.Play(0, disconnect:true);
            Console.WriteLine("After departure step={0} extra={1} delivered={2} eligible={3}",disconnected.State.Tick,
                disconnected.State.ExtraTicks,disconnected.State.Delivered.Count,disconnected.State.Recordable);
            var checkedToys = new HashSet<ToyKind>();
            foreach (int toySeed in new[]{14,17,0})
                checkedToys.Add(new Journey(roster,toySeed,1).EmptyCart());
            Expect(checkedToys.Count==3,"Missing a no-driver test");
            for (int players=1; players<=4; ++players)
            {
                var times = new List<int>();
                // Rotate every passenger out of the same shift to prove that
                // none is required. Then try all-home and one below target.
                int seed = 127 * players;
                for (int leave=-1; leave<players+3; ++leave)
                {
                    var game = new Journey(roster,seed,players);
                    game.Play(leave);
                    times.Add(game.State.Tick);
                    if (leave>=0) ++leavesChecked;
                    ++total;
                }
                var shortRun = new Journey(roster,seed,players);
                shortRun.Play(players+2, shortByOne:true);
                if (shortRun.State.Passed || shortRun.State.Recordable || shortRun.State.Points!=100*(players+1))
                    ++falseWins;
                Console.WriteLine("players={0} seed={1} full+rotation={2} ticks={3}..{4} short={5}/{6} {7} at {8}",
                    players,seed,times.Count,times.Min(),times.Max(),shortRun.State.Delivered.Count,
                    shortRun.State.Need,shortRun.State.Reason,shortRun.State.Tick);
            }

            // Select complete real draws. Count a desk only after its occupant
            // has been brought back and stamped. No mutation of a drawn ticket.
            int min=int.MaxValue, max=0, farthestSeed=0;
            double farthest=0;
            var distances = new Dictionary<string,double>();
            for (int seed=0; seed<10000 && desks.Count<expected; ++seed)
            {
                var shift = Deck.ForTower(roster,seed).Draw(4);
                if (Enumerable.Range(0,7).All(i => desks.Contains(Desk(shift,i,variants)))) continue;
                var game = new Journey(roster,seed,4);
                game.Play(-1);
                min=Math.Min(min,game.State.Tick);
                max=Math.Max(max,game.State.Tick);
                ++total;
                foreach (int i in Enumerable.Range(0,7))
                {
                    if (!desks.Add(Desk(game.Shift,i,variants))) continue;
                    double walk = game.Metres(i);
                    distances[Desk(game.Shift,i,false)]=walk;
                    if (walk>farthest) { farthest=walk; farthestSeed=seed; }
                }
                first.Add(game.Shift.Tower.Floors[0].Number);
                incidents.Add(game.State.Incident.Hazard);
                gears.Add(game.Shift.Gear);
            }
            int missedStations=expected-desks.Count;
            Console.WriteLine("Longest station to hall walk={0:F2} m seed={1}",farthest,farthestSeed);
            Console.WriteLine("runs={0} desks={1} missedStations={2} leavesChecked={3} falseWins={4} " +
                "four-player all-home ticks={5}..{6} departments={7} incidents={8} gears={9}",total,desks.Count,
                missedStations,leavesChecked,falseWins,min,max,first.Count,string.Concat(incidents),string.Concat(gears));
            Expect(missedStations==0 && leavesChecked>=22 && falseWins==0,"Incomplete routes or false wins");
            Expect(first.SetEquals(new[]{1,3,8,12,16,23,28,38,50}) && incidents.SetEquals(new[]{"W","T","M"}) &&
                gears.SetEquals(new[]{"P","K"}),"Missing opening, event or attachment");
            int longSeed=0;
            double longest=0;
            for (int seed=0; seed<10000; ++seed)
            {
                var solo=Deck.ForTower(roster,seed).Draw(1);
                double length=Enumerable.Range(1,3).Sum(i=>distances[Desk(solo,i,false)]);
                if (length>longest) { longest=length; longSeed=seed; }
            }
            var longRun=new Journey(roster,longSeed,1);
            longRun.Play(0);
            Console.WriteLine("Longest of 10000 solo draws leaving first: seed={0} one-way walks={1:F2} m " +
                "step={2} remaining={3}",longSeed,longest,longRun.State.Tick,longRun.State.Remaining);
        }

        // Find a walkable path on a one-metre grid. Clear direct segments
        // remove staircase turns. All walking and carrying still use collision.
        internal static List<PlanPoint> Route(FloorMap map, PlanPoint goal)
        {
            var earlier = new Dictionary<PlanPoint,PlanPoint>();
            var queue = new Queue<PlanPoint>();
            earlier[Hall]=Hall;
            queue.Enqueue(Hall);
            while (queue.Count>0)
            {
                var p = queue.Dequeue();
                if (map.CanPass(p,goal,1.1))
                {
                    var result = new List<PlanPoint>{goal};
                    while (!p.Equals(Hall))
                    {
                        var next = earlier[p];
                        if (!map.CanPass(next,result[result.Count-1],1.1)) result.Add(p);
                        p=next;
                    }
                    result.Add(Hall);
                    result.Reverse();
                    return result;
                }
                for (int x=-1; x<=1; ++x)
                for (int y=-1; y<=1; ++y)
                {
                    var q=p+new PlanPoint(x,y);
                    if (earlier.ContainsKey(q) || !map.CanPass(p,q,1.1)) continue;
                    earlier[q]=p;
                    queue.Enqueue(q);
                }
            }
            throw new Exception("No safe route on "+map.Number+"F to "+goal);
        }

        private sealed class Journey
        {
            internal readonly Shift Shift;
            private readonly OfficeSimulation sim;
            internal Snapshot State { get { return sim.Current; } }
            private readonly int seed;

            internal Journey(Roster roster, int seed, int players)
            {
                this.seed=seed;
                Shift=Deck.ForTower(roster,seed).Draw(players);
                sim=OfficeSimulation.Open(Shift,1);
            }

            internal double Metres(int index)
            {
                var rider=sim.Passenger(index);
                var path=Route(sim.Layout.For(rider.Floor),sim.Layout.Home(index));
                double length=0;
                for (int i=1;i<path.Count;++i) length+=path[i-1].DistanceTo(path[i]);
                return length;
            }

            internal void Play(int leave, bool shortByOne=false, bool ignorePhone=false, bool disconnect=false)
            {
                try
                {
                    var tasks = new List<int>[Shift.Players-(disconnect?1:0)];
                    for (int slot=0; slot<tasks.Length; ++slot) tasks[slot]=new List<int>();
                    int expected=State.Total-(leave<0?0:1)-(shortByOne?1:0);
                    for (int floor=0; floor<4; ++floor)
                    for (int i=0; i<State.Total; ++i)
                    {
                        if (i==leave || shortByOne && i==leave-1 || Shift.Tower.Places[i].Floor!=floor) continue;
                        tasks[(floor+(i<4?0:1))%tasks.Length].Add(i);
                    }
                    var routes=Enumerable.Range(0,tasks.Length).Select(i=>
                        Worker(i,tasks[i],leave>=0,ignorePhone).GetEnumerator()).ToArray();
                    var samples=new PlayerIntent[tasks.Length];
                    int incidents=0;
                    while (!State.Finished)
                    {
                        for (int i=0; i<tasks.Length; ++i)
                        {
                            samples[i]=routes[i].MoveNext()?routes[i].Current:Input(i);
                            if (!ignorePhone && sim.Player(i).Focus.UseTarget==State.Incident.Target && State.Incident.Hazard=="M")
                                samples[i].UseHeld=true;
                        }
                        sim.Tick(samples, disconnect && State.Tick==19 ? new[]{3}:null);
                        if (State.Incident.StartTick==State.Tick) ++incidents;
                        if (shortByOne) Expect(!State.Passed && State.VoteRemaining==0,"False positive below target");
                    }
                    var want=shortByOne?RoundEnd.Timeout:leave<0?RoundEnd.AllHome:RoundEnd.ClockOut;
                    Expect(State.Reason==want && State.Delivered.Count==expected && State.Points==100*expected+(leave<0?100:0) &&
                        State.Delivered.Distinct().Count()==expected && State.Passed!=shortByOne && incidents==1 &&
                        State.Incident.Hazard==Shift.Hazard && State.Recordable==(!shortByOne && !disconnect) &&
                        State.ExtraTicks==(disconnect?750:0),
                        "Expected "+want+" stamped="+expected+" got "+State.Reason+" "+string.Join("/",State.Delivered)+
                        " points="+State.Points+" incidents="+incidents);
                    for (int i=0; i<State.Total; ++i)
                        Expect(sim.Passenger(i).Active==(i==leave || shortByOne && i==leave-1),"Wrong passenger "+i);
                }
                catch (Exception e)
                {
                    throw new Exception("seed="+seed+" players="+Shift.Players+" leave="+leave+" short="+shortByOne+
                        " step="+State.Tick+" ticket="+Shift.Ticket+" "+e.Message);
                }
            }

            private PlayerIntent Input(int slot)
            {
                return new PlayerIntent(State.RoundId,slot,State.Tick+1) { GrabHeld=State.Holders.ContainsKey(slot) };
            }

            private IEnumerable<PlayerIntent> Walk(int slot, PlanPoint goal, double stop=0)
            {
                int start=State.Tick;
                for (;;)
                {
                    var player=sim.Player(slot);
                    var delta=goal-player.Position;
                    if (delta.Length<=stop+1e-6) yield break;
                    Expect(State.Tick-start<850,"Stuck slot="+slot+" at "+player.Position+" toward "+goal);
                    var input=Input(slot);
                    double yaw=Math.Atan2(delta.X,-delta.Y)+(input.GrabHeld?Math.PI:0);
                    input.YawDelta=Math.Atan2(Math.Sin(yaw-player.Yaw),Math.Cos(yaw-player.Yaw));
                    double stride=input.GrabHeld?-.052:.09;
                    input.Forward=Math.Min(1,(delta.Length-stop)/Math.Abs(stride))*Math.Sign(stride);
                    yield return input;
                }
            }

            private IEnumerable<PlayerIntent> Worker(int slot, List<int> jobs, bool clockOut, bool ignorePhone)
            {
                foreach (int index in jobs)
                {
                    var rider=sim.Passenger(index);
                    while (sim.Player(slot).Floor!=rider.Floor)
                    {
                        if (!sim.Player(slot).Focus.AtLift)
                        {
                            foreach (var u in Walk(slot,Hall)) yield return u;
                            foreach (var u in Walk(slot,Blue)) yield return u;
                            foreach (var u in Walk(slot,new PlanPoint(16.8,2.4))) yield return u;
                        }
                        int floor=sim.Player(slot).Floor;
                        for (int t=0; t<35; ++t)
                        {
                            var lift=Input(slot);
                            lift.LiftPressed=t==0;
                            yield return lift;
                        }
                        Expect(sim.Player(slot).Floor==(floor+1)%4 && sim.Player(slot).RideTicks==0,"Missed F");
                    }
                    if (sim.Player(slot).Focus.AtLift) foreach (var u in Walk(slot,Blue)) yield return u;
                    var route=Route(sim.Layout.For(rider.Floor),rider.Position);
                    if (index==0) route.RemoveAt(0);
                    for (int i=0; i<route.Count; ++i)
                        foreach (var u in Walk(slot,route[i],i==route.Count-1?1.35:0)) yield return u;
                    var diff=rider.Position-sim.Player(slot).Position;
                    var grip=Input(slot);
                    grip.YawDelta=Math.Atan2(diff.X,-diff.Y)-sim.Player(slot).Yaw;
                    grip.GrabHeld=grip.GrabPressed=true;
                    yield return grip;
                    Expect(State.Holders.ContainsKey(slot) && State.Holders[slot]==rider.Id,
                        "Missed grab "+rider.Id+" at "+rider.Position+" from "+sim.Player(slot).Position+
                        " now at "+sim.Passenger(index).Position+" detour="+sim.Passenger(index).Detour+
                        " cast="+sim.Effects.Showdown.Floor(rider.Floor).Left.Role+"/"+sim.Effects.Showdown.Floor(rider.Floor).Right.Role);
                    if (index==0) route.Insert(0,Hall);
                    if (index==0 && ignorePhone)
                    {
                        foreach (var u in Walk(slot,Hall)) yield return u;
                        while (State.Tick<400) yield return Input(slot);
                        Expect(!State.Holders.ContainsKey(slot) && State.Incident.Hazard=="M" &&
                            sim.Passenger(0).Position.DistanceTo(rider.Position)<.001,
                            "Unanswered caller did not return");
                        foreach (var u in Walk(slot,rider.Position,1.35)) yield return u;
                        grip=Input(slot);
                        grip.GrabHeld=grip.GrabPressed=true;
                        yield return grip;
                        Expect(State.Holders.ContainsKey(slot),"Could not pick up a returned caller");
                    }
                    for (int i=route.Count-2; i>=0; --i)
                        foreach (var u in Walk(slot,route[i])) yield return u;
                    foreach (var u in Walk(slot,OfficeSimulation.Panel)) yield return u;
                    for (int t=0; sim.Passenger(index).Active; ++t)
                    {
                        Expect(t<110 && State.Holders.ContainsKey(slot),
                            "Lost "+rider.Id+" at "+sim.Passenger(index).Position+" en route from "+rider.Position);
                        var input=Input(slot);
                        input.YawDelta=-sim.Player(slot).Yaw;
                        yield return input;
                    }
                    yield return Input(slot);
                }
                if (slot==0 && clockOut)
                {
                    foreach (var u in Walk(slot,Hall)) yield return u;
                    // Keep the host at the panel and attempt E even when short.
                    while (true)
                    {
                        var input=Input(slot);
                        input.UseHeld=true;
                        yield return input;
                    }
                }
            }

            private void Steer(double throttle, double turn=0)
            {
                var input=Input(0);
                input.Forward=throttle;
                input.Strafe=turn;
                input.Brake=turn!=0;
                sim.Tick(new[]{input});
            }

            private void Pivot(double heading)
            {
                var d=heading-sim.Cart.Yaw;
                d=Math.Atan2(Math.Sin(d),Math.Cos(d));
                int n=(int)Math.Ceiling(Math.Abs(d)/.048);
                for (int i=0;i<n;++i) Steer(0,d/(n*.048));
            }

            private void Roll(double metres)
            {
                int n=(int)Math.Ceiling(Math.Abs(metres)*50);
                for (int i=1;i<=n+20;++i)
                    Steer(metres*50/n/(metres>0?5.2:2)*Math.Min(1,Math.Min(i,n+20-i)/20.0));
            }

            // Reach the pad with the real handle. Release it just inside the
            // edge, before the next contact sample. No clamping input for 3 cycles.
            internal ToyKind EmptyCart()
            {
                var map=sim.Layout.For(0);
                var pad=map.Toys[0];
                foreach (var u in Walk(0,sim.Cart.Trail)) sim.Tick(new[]{u});
                var grip=Input(0);
                grip.YawDelta=-sim.Player(0).Yaw;
                grip.GrabHeld=grip.GrabPressed=true;
                sim.Tick(new[]{grip});
                Expect(State.Holders.ContainsKey(0) && State.Holders[0]=="cart","Did not grab empty cart");
                Roll(-1.6);
                Pivot(-pad.Direction.X*Math.PI/2);
                Roll(Math.Abs(pad.Center.X-sim.Cart.Position.X));
                Pivot(Math.PI);
                while (State.Tick%180!=110) Steer(0);
                for (int i=0; i<45 && !pad.Contains(sim.Cart.Position); ++i) Steer(.65);
                var release=Input(0);
                release.GrabReleased=true;
                release.GrabHeld=false;
                sim.Tick(new[]{release});
                string context="seed="+seed+" "+pad.Kind+" release="+State.Tick;
                Expect(State.Holders.Count==0 && pad.Contains(sim.Cart.Position),context+" did not release on pad");
                int hits=0, last=0;
                var start=sim.Cart.Position;
                for (int t=1;t<=540;++t)
                {
                    sim.Tick(null);
                    Expect(State.Holders.Count==0 && sim.Cart.Velocity.Length<=5.201,context+" at "+State.Tick);
                    if (sim.Effects.Tower.Feedback.Any(f=>f.Id=="cart" && f.Tick==State.Tick)) ++hits;
                    if (sim.Cart.Velocity.Length>.0001) last=t;
                }
                double travel=(sim.Cart.Position.X-start.X)*pad.Direction.X;
                Console.WriteLine("empty {0} hits={1} lastMove={2}/540 along={3:F3}m",context,hits,last,travel);
                Expect(hits==1 && travel>.1 && last>1 && last<100 && State.Points==0,context+" natural stop or reboost");
                return pad.Kind;
            }
        }
    }
}
