using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Play;

// Feasibility only: can the current boss target a point in the actual 23F
// back aisle? There is NO new door, item, camera rail or stamp trigger here.
static class StudioCheck
{
    static PlanPoint paper, safe;
    static int reached,locked,impact,delay;
    static IEnumerable<PlayerIntent> TrySeal(OfficeSimulation sim,Leg pilot) {
        foreach(var u in pilot.Deliver(0))yield return u;
        foreach(var u in pilot.Travel(1))yield return u;
        foreach(var u in pilot.To(paper,.12))yield return u;
        reached=sim.Current.Tick;
        while(sim.Current.Tick<reached+800) {
            var boss=sim.Effects.Showdown.Floor(1).Boss;
            if(boss.Attack==Strike.Seal && boss.Aim.DistanceTo(paper)<=1.2 && boss.ImpactAt>sim.Current.Tick+delay) {
                locked=boss.WindUp;
                impact=boss.ImpactAt;
                for(int d=0;d<delay;d++)yield return pilot.Stay();
                foreach(var u in pilot.To(safe,.12))yield return u;
                while(sim.Current.Tick<impact+1)yield return pilot.Stay();
                yield break;
            }
            yield return pilot.Stay();
        }
    }
    public static void Main() {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        var deck=Deck.ForTower(Roster.Parse(File.ReadAllText("Data/shifts.csv")),914077);
        var seen=new HashSet<string>();
        Console.WriteLine("order,site,delay,arrival,locked,impact,waitTicks,landed,distance,hitOnImpact,slowedDuringWait");
        for(int i=0;i<16000&&seen.Count<360;i++) {
            var s=deck.Draw(1);
            if(!seen.Add(string.Join(".",s.Tower.Floors.Select(f=>f.Number))))continue;
            if(s.Tower.Floors[1].Number!=23||s.Tower.Floors[1].Layout!=0||s.Tower.Places[1].Station!=6)continue;
            foreach(string site in new[]{"rear","aisle"})
            foreach(int reaction in new[]{10,20}) {
                paper=site=="rear"?new PlanPoint(21.4,32.8):new PlanPoint(16,17.1);
                safe=site=="rear"?new PlanPoint(18.2,32.65):new PlanPoint(16.4,20.3);
                reached=locked=impact=0;
                delay=reaction;
                var sim=OfficeSimulation.Open(s,51070+i);
                var graphs=new Dictionary<int,WalkNet>();
                var pilot=new Leg(sim,0,f=>{
                    if(!graphs.ContainsKey(f))graphs.Add(f,new WalkNet(sim.Layout.For(f).CanPass,.79));
                    return graphs[f];
                },s.Ids);
                bool landed=false,hurt=false;
                double clearance=-1;
                int slow=0;
                foreach(var u in TrySeal(sim,pilot)) {
                    var before=pilot.Me;
                    var now=sim.Tick(new[]{u});
                    pilot.Observe(before);
                    var scene=sim.Effects.Showdown;
                    if(reached>0&&scene.Kit(0).Hurt(now.Tick))slow++;
                    if(impact>0&&now.Tick==impact) {
                        // The room's Impact field is for a pizza. Stamp time and target belong to the boss.
                        var boss=scene.Floor(1).Boss;
                        landed=boss.Impact==now.Tick&&boss.WindUp==locked&&
                            boss.Impact==locked+Manager.Duration(Strike.Seal)&&boss.Aim.DistanceTo(paper)<=1.2;
                        clearance=pilot.Me.Position.DistanceTo(boss.Aim);
                        hurt=scene.Kit(0).HurtAt==now.Tick;
                    }
                }
                Console.WriteLine(string.Join(",",seen.Count,site,reaction,reached,locked,impact,impact>0?impact-reached:-1,
                    landed,clearance.ToString("F2"),hurt,slow));
            }
        }
        if(seen.Count!=360)throw new Exception("incomplete sample");
    }
}
