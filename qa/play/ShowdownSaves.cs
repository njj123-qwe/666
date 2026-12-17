using System;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;
using OffDuty.Net;

namespace OffDuty.Play.Tests
{
    internal static partial class ShowdownCase
    {
        private static void RunCollection()
        {
            string root=Path.GetFullPath("collect-"+Guid.NewGuid().ToString("N"));
            var one=new PlayerProfile(root);
            int[] milestones={0,5,12,20,28,30};
            for(int i=1;i<milestones.Length;i++)
            {
                int bits=(1<<milestones[i])-1;
                Check.Eq(i-1,StampBook.Level(bits-1));
                Check.Eq(i,StampBook.Level(bits));
                Check.Eq(milestones[i],StampBook.Needed(i-1));
            }
            var two=new PlayerProfile(root);
            Check.Eq(0,one.Album.Mask);
            Check.Eq(false,one.Album.Unsaved);
            one.Album.Add(1|(1<<29));
            two.Album.Add(2);
            var read=new PlayerProfile(root);
            Check.Eq(3,StampBook.Size(read.Album.Mask));
            Check.Eq(3|(1<<29),read.Album.Mask);
            read.Album.Add(-1);
            Check.Eq(StampBook.Valid,new PlayerProfile(root).Album.Mask);
            Check.Eq(StampBook.Count,StampBook.Size(-1));
            Check.Eq(0,Directory.GetFiles(root,"*.tmp").Length,"no temporary files");
            string file=Directory.GetFiles(root).Single(f=>!f.EndsWith(".bak",StringComparison.OrdinalIgnoreCase));
            string bak=file+".bak";
            Check.Eq(true,File.Exists(bak),"replace must retain .bak");
            // 1. Primary corrupt, .bak valid: recover from .bak and preserve corrupt primary via quarantine on save.
            File.WriteAllText(file,"OD1-FAKE");
            var recovered=new PlayerProfile(root);
            Check.Eq(false,recovered.Album.Unsaved,"valid .bak should recover album");
            Check.Eq(3|(1<<29),recovered.Album.Mask,"recovered previous backup mask");
            Check.Eq("OD1-FAKE",File.ReadAllText(file),"read alone must not overwrite primary");
            Check.Eq(true,recovered.Album.Save(),"saving recovered album should quarantine corrupt primary");
            Check.Eq(3|(1<<29),new PlayerProfile(root).Album.Mask,"repaired primary reloads cleanly");
            var quarantined=Directory.GetFiles(root,"*.damaged-*");
            Check.Eq(1,quarantined.Length,"corrupt primary quarantined");
            Check.Eq("OD1-FAKE",File.ReadAllText(quarantined[0]),"quarantined copy preserves original corrupt content");
            // 2. Both primary and .bak corrupt: starts Unsaved, Add(16) quarantines primary and persists new stamps!
            File.WriteAllText(file,"OD1-FAKE-2");
            File.WriteAllText(bak,"OD1-BAD-BAK");
            var broken=new PlayerProfile(root);
            Check.Eq(true,broken.Album.Unsaved);
            Check.Eq(0,broken.Album.Mask);
            broken.Album.Add(16);
            Check.Eq(false,broken.Album.Unsaved,"quarantine allows saving new stamps after double corruption");
            Check.Eq(16,broken.Album.Mask);
            Check.Eq(16,new PlayerProfile(root).Album.Mask,"new stamps persist after quarantine");
            Check.Eq(true,Directory.GetFiles(root,"*.damaged-*").Any(f=>File.ReadAllText(f)=="OD1-FAKE-2"),
                "second corrupt primary preserved in quarantine");
            // 3. Locked corrupt file cannot be quarantined or overwritten: stays Unsaved with in-memory stamps.
            File.WriteAllText(file,"OD1-LOCKED");
            File.WriteAllText(bak,"OD1-BAD-BAK");
            using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None))
            {
                var locked=new PlayerProfile(root);
                Check.Eq(true,locked.Album.Unsaved);
                locked.Album.Add(32);
                Check.Eq(true,locked.Album.Unsaved);
                Check.Eq(32,locked.Album.Mask);
            }
            Check.Eq("OD1-LOCKED",File.ReadAllText(file),"locked file untouched");
            var legacy=Path.Combine(root,"last-tower-trip.txt");
            File.WriteAllText(legacy,"0.3 ticket");
            Check.Eq(true,broken.History.WriteTrip(Deck.ForTower(Shifts,13).Draw(1)));
            Check.Eq("0.3 ticket",File.ReadAllText(legacy),"leave earlier release's replay alone");
            var offline=new PlayerProfile(null);
            offline.Album.Add(1024);
            Check.Eq(true,offline.Album.Unsaved);
            Check.Eq(1024,offline.Album.Mask);
            // 4. Deferred Record() defers disk I/O until Save() flushes it.
            string deferDir=Path.GetFullPath("collect-defer-"+Guid.NewGuid().ToString("N"));
            var deferred=new PlayerProfile(deferDir);
            deferred.Album.Record(4);
            Check.Eq(true,deferred.Album.Dirty);
            Check.Eq(false,Directory.Exists(deferDir),"Record must not perform synchronous disk I/O");
            Check.Eq(true,deferred.Album.Save());
            Check.Eq(false,deferred.Album.Dirty);
            Check.Eq(4,new PlayerProfile(deferDir).Album.Mask,"Save flushes deferred stamps");
            Console.WriteLine("OK album reload, merge, mask, backup, quarantine, deferred flush and locked/unavailable storage");
        }

        private static void RunWire()
        {
            var slow=OfficeSimulation.Open(Deck.ForTower(Shifts,441).Draw(2),139);
            for(int t=0;t<246;t++) slow.Tick(null);
            var slowed=slow.Effects.Showdown.Kit(0).Hurt(246)?0:1;
            var latest=ViewWire.Read(ViewWire.Write(new RoomFrame(slow),new int[4]).Skip(3).ToArray(),null);
            var local=new ViewBuffer();
            local.Add(latest,slowed);
            var move=new PlayerIntent(139,slowed,260){Forward=1};
            local.Predict(move);
            local.Advance(.02,246);
            slow.Tick(new[]{move});
            Check.Eq(true,latest.Effects.Showdown.Kit(slowed).Hurt(246));
            Check.Eq(true,local.Display.People[slowed].Position.DistanceTo(slow.Player(slowed).Position)<.00001,
                "guest predicted past a confirmed slowdown");
            int peak=0,shots=0,stamps=0,threats=0;
            var deck=Deck.ForTower(Shifts,1061);
            for(int n=1;n<=4;n++)
            {
                var sim=OfficeSimulation.Open(deck.Draw(n),800+n);
                var ack=new int[4];
                RoomFrame known=null;
                for(int t=1;t<=860;++t)
                {
                    var inputs=new PlayerIntent[n];
                    for(int i=0;i<n;++i)
                    {
                        var goal=sim.Layout.For(0).Annex.Armory;
                        var p=sim.Player(i);
                        var delta=goal-p.Position;
                        double turn=GroundMotion.Wrap(Math.Atan2(delta.X,-delta.Y)-p.Yaw);
                        inputs[i]=new PlayerIntent(800+n,i,t) { SlidePressed=t%10==2, Forward=t<32 && delta.Length>.4?1:0,
                            YawDelta=t<34?turn:0, Kit=t==377||t==477?KitKeys.Weapon:KitKeys.None };
                        ack[i]=t;
                    }
                    sim.Tick(inputs);
                    byte[] data=ViewWire.Write(new RoomFrame(sim),ack).Skip(3).ToArray();
                    peak=Math.Max(peak,data.Length);
                    var next=ViewWire.Read(data,known);
                    Check.Eq(true,next!=null,"real packet "+n+"/"+t);
                    var v=next.Effects.Showdown;
                    Check.Eq(sim.Effects.Showdown.Kit(n-1).Album,v.Kit(n-1).Album);
                    Check.Eq(sim.Effects.Showdown.Floor(0).Boss.Health,v.Floor(0).Boss.Health);
                    Check.Eq(0,v.Floor(3).Number);
                    Check.Eq(Workwear.None,v.Floor(0).Wear);
                    Check.Eq(Supply.None,v.Floor(0).Spare);
                    shots=Math.Max(shots,v.ShotCount);
                    stamps|=v.Kit(0).Album;
                    if(v.Floor(0).Snitch.Attack!=Strike.Waiting || v.Floor(0).Boss.Attack!=Strike.Waiting) ++threats;
                    if(t==72)
                    {
                        byte[] marker;
                        using(var memory=new MemoryStream())
                        using(var w=new BinaryWriter(memory))
                        { ShowdownWire.Write(w,sim.Effects); marker=memory.ToArray(); }
                        int at=Enumerable.Range(0,data.Length-marker.Length+1)
                            .Single(j=>data.Skip(j).Take(marker.Length).SequenceEqual(marker));
                        foreach(int index in new[]{0,1,2,6,27,28})
                        {
                            var bad=(byte[])data.Clone(); bad[at+index]=255;
                            Check.Eq(true,ViewWire.Read(bad,known)==null,"bad kit byte "+index);
                        }
                        Check.Eq(true,ViewWire.Read(data.Take(at+marker.Length-1).ToArray(),known)==null);
                    }
                    known=next;
                }
            }
            Check.Eq(true,shots>=4 && threats>0 && StampBook.Size(stamps)>1 && peak<=Wire.MaxView);
            Console.WriteLine("OK 3440 confirmed frames · largest {0} bytes · {1} shots · {2} warning frames",peak,shots,threats);
        }
    }
}
