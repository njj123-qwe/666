using System;
using System.IO;
using System.Linq;

namespace OffDuty.Desktop.Tests
{
    internal static partial class Record
    {
        private static void Adventure(string encoder,bool lesson=false)
        {
            string title=lesson?"34-paid-leave":"33-after-hours";
            Action<OfficeAssets,Action<GameFlow,short[]>,string> run=ShowdownSceneCase.Record;
            if(lesson) run=ShowdownSceneCase.Lesson;
            var assets=OfficeAssets.Load();
            Directory.CreateDirectory(title);
            string audio=Path.Combine(title,"play.wav");
            int ticks=0;
            var bytes=new byte[3840];
            using(var wav=new BinaryWriter(File.Create(audio)))
            using(var cues=new StreamWriter(Path.Combine(title,"play.csv")))
            {
                wav.Write(new byte[44]);
                cues.WriteLine("time,tick,x,y,weapon,wear,tool,evidence,reporter,boss,attack,story,left,right,clash,signed,rail,guard,points");
                run(assets,(g,mix)=>
                {
                    var game=g.Session.Simulation;
                    if(game!=null)
                    {
                        var k=game.Effects.Showdown.Kit(0);
                        var p=game.Player(0);
                        var room=game.Effects.Showdown.Floor(p.Floor);
                        cues.WriteLine("{0:F2},{1},{2:F3},{3:F3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18}",
                            ticks*.02,game.Current.Tick,p.Position.X,p.Position.Y,k.Weapon,k.Wear,k.Item,k.Album,
                            room.Snitch.Health,room.Boss.Health,room.Boss.Attack,k.Story,room.Left.Role,
                            room.Right.Role,room.Clash,room.SignedAt,k.RailAt,k.GuardUntil,game.Current.Points);
                    }
                    Buffer.BlockCopy(mix,0,bytes,0,bytes.Length);
                    wav.Write(bytes);
                    ++ticks;
                },Path.Combine(title,"audio-profile"));
                int length=ticks*bytes.Length;
                Check.That(wav.BaseStream.Length==44+length,"Audio length");
                wav.BaseStream.Position=0;
                wav.Write(0x46464952); wav.Write(36+length); wav.Write(0x45564157);
                wav.Write(0x20746d66); wav.Write(16); wav.Write((short)1); wav.Write((short)2);
                wav.Write(48000); wav.Write(192000); wav.Write((short)4); wav.Write((short)16);
                wav.Write(0x61746164); wav.Write(length);
            }
            using(var screen=new TowerScreen(assets,1280,720))
            using(var capture=new Capture(screen,1,title,encoder,audio))
            using(var wav=new BinaryReader(File.OpenRead(audio)))
            {
                var game=new GameFlow[1];
                wav.BaseStream.Position=44;
                run(assets,(g,mix)=>
                {
                    Buffer.BlockCopy(mix,0,bytes,0,bytes.Length);
                    Check.That(wav.ReadBytes(bytes.Length).SequenceEqual(bytes),"Sound diverged during film");
                    game[0]=g;
                    capture.Draw(game,capture.Frames,capture.Frames%125==0);
                },Path.Combine(title,"film-profile"));
                Check.That(capture.Frames==ticks && wav.BaseStream.Position==wav.BaseStream.Length,
                    "Unmatched game frames in the movie");
                FrameCapture.CheckGl();
            }
            Console.WriteLine("Adventure gameplay {0} frames · {1:F2} seconds · stereo PCM matched",ticks,ticks*.02);
        }
    }
}
