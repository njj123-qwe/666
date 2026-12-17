using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OffDuty.Play;
using OffDuty.Rules;

class OpeningAudit
{
    class Observations
    {
        public readonly int[] gun = new int[3], gear = new int[3], item = new int[4], sides = new int[2];
        public readonly HashSet<int> loadouts = new HashSet<int>();
        public void Add(DepartmentState r, int side)
        {
            gun[(int)r.Weapon-1]++;
            gear[(int)r.Wear-1]++;
            item[(int)r.Item-1]++;
            sides[side]++;
            loadouts.Add((int)r.Weapon*1000 + (int)r.Wear*100 + (int)r.Item*10 + (int)r.Spare);
        }
        public string Report()
        {
            return "n="+gun.Sum()+" gun="+string.Join("/",gun)+" gear="+string.Join("/",gear)+
                " tool="+string.Join("/",item)+" hidden="+string.Join("/",sides)+" sets="+loadouts.Count;
        }
    }

    static void Check(bool success, string text)
    {
        if (!success) throw new Exception(text);
    }

    static void Main()
    {
        var deck = Deck.ForTower(Roster.Parse(File.ReadAllText("Data/shifts.csv")),20261217);
        var stats = new SortedDictionary<int,Observations>();
        var aggregate = new Observations();
        var paths = new HashSet<string>();
        var designs = new HashSet<string>();
        var places = new HashSet<string>();
        string lastOrder = "none";
        int lastStart = -1;
        const int n = 36000;
        for(int i=1;i<=n;++i)
        {
            var ticket = deck.Draw((i-1)%4+1);
            var order = ticket.Tower.Floors.Select(f=>f.Number).ToArray();
            string structure = string.Join("/",order.OrderBy(x=>x));
            Check(order.Distinct().Count()==4 && order[0]!=lastStart && lastOrder!=structure,"repeat");
            lastStart = order[0];
            lastOrder = structure;
            paths.Add(string.Join("/",order));
            var play = OfficeSimulation.Open(ticket,i);
            var v = play.Effects.Showdown;
            var r = v.Floor(0);
            Check(r.Number==order[0] && !r.Found && r.Spare!=r.Item, "opening mismatch or duplicate spare");
            Check(r.Snitch.Alive && !r.Boss.Alive,"unexpected rivals");
            for (int j=1;j<4;j++) Check(v.Floor(j).Number==0,"early reveal");
            if (!stats.ContainsKey(r.Number)) stats.Add(r.Number,new Observations());
            int side = play.Layout.For(0).Annex.HiddenDoor.X<12 ? 0 : 1;
            stats[r.Number].Add(r,side);
            aggregate.Add(r,side);
            var h = ticket.Tower.Floors[0];
            designs.Add(h.Number+"-"+h.Layout+h.MainVariant+(int)h.SecondKind+h.SecondVariant);
            foreach(var p in ticket.Tower.Places) places.Add(order[p.Floor]+"/"+p.Station);
        }
        foreach(var x in stats) Console.WriteLine("{0:D2}F {1}",x.Key,x.Value.Report());
        Console.WriteLine("All "+aggregate.Report());
        Console.WriteLine("tickets="+n+" routes="+paths.Count+" first floor configurations="+designs.Count+
            " desks="+places.Count);
        Check(paths.Count==360 && designs.Count==96 && stats.Count==6 && places.Count==42,"coverage");
        foreach(var x in stats.Values) Check(x.sides.Min()>0,"hidden door");
        Console.WriteLine("PASS 36000 openings, no repeated first stop or consecutive identical floor set, no premature disclosure");
    }
}
