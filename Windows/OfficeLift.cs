using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private const double Door = 2.84;
        private const double SpeakerX = 13.545, SpeakerZ = 2.91, SpeakerY = 2.265;
        private const int Ink = 0x153844, Ivory = 0xffedcb;

        private static void Lift(OfficeMesh m)
        {
            // North service core, flush behind the lift. The usable west and east passages
            // stay entirely clear, including the space behind the freestanding cabin.
            m.Box(12,1.6,.01,8,3.2,.09,0x356261);
            m.Panel(12,1.65,.106,8,3.10,0x375955,0x75aaa0);
            m.Panel(12,.15,.11,8,.30,0x406562,0x293d45);
            m.Box(12,3.017,.115,8,.258,.066,0x285652);
            for (int s=-1; s<=1; s+=2)
            {
                m.Box(12+3.915*s,1.6,.127,.17,3.2,.12,0xffddb4);
                m.Box(12+2.898*s,2.809,.16,.93,.057,.12,0xd39872);
                m.Tile(12+2.898*s,2.777,.16,.82,.071,0xffe6a3);
            }
            WallClock(m.Place(9.14,1.81,.18));
            var t = m.Place(12,0,Door);
            t.Kit("EN_Lift",p => Is(p,"arrow_") || Is(p,"mark_") || Is(p,"panel_") ? -2 : -1);
            // Back wall panels, reflected strips, skirting and brass handrail.
            t.Panel(0,1.29,-2.729,2.09,2.58,0x9bffb5,0x268867);
            t.Panel(0,1.27,-2.714,2.08,2.52,0x65dea0,0x1e735c);
            t.Panel(0,.091,-2.701,2.08,.16,0x429776,0x174d45);
            t.Panel(0,2.526,-2.702,2.08,.082,0x2d594d);
            t.Panel(0,1.006,-2.702,2.08,.098,0x1a6c58,0x37926e);
            t.Box(0,1.06,-2.656,1.94,.054,.06,0xecc298);
            t.Panel(0,1.071,-2.621,1.90,.017,0xffedb5);
            for (int s=-1; s<=1; s+=2)
            {
                t.Panel(.52*s,1.295,-2.707,.014,2.57,0x339567,0x185147);
                t.Panel(.537*s,1.295,-2.707,.012,2.57,0x95fcc1,0x43966f);
                t.Box(.77*s,1.06,-2.682,.047,.048,.118,0xf6d9ac);
                // Inner panels and back-lit door jamb. The handrail remains the kit rail.
                var side = t.Place(1.043*s,0,0,-s*Math.PI*.5);
                side.Panel(-1.39*s,1.3,0,2.65,2.58,0x57c694,0x175c52);
                side.Panel(-1.39*s,.123,.007,2.67,.19,0x25856b,0x20463f);
                side.Panel(-1.39*s,1.008,.007,2.67,.084,0x1e7058,0x368262);
                for (int j=1; j<=3; ++j) side.Panel((-j*.806-.079)*s,1.29,.009,.017,2.57,0x258162);
                t.Box(1.206*s,1.56,-1.41,.15,3.12,2.8,0x3c807d);
                t.Box(1.16*s,2.968,-1.42,.18,.46,2.84,0x357c71);
                var shell = t.Place(1.249*s,0,0,s*Math.PI*.5);
                shell.Panel(1.39*s,1.6,0,2.83,3.2,0x2f5356,0x629f8d);
                shell.Panel(1.39*s,.1,.004,2.83,.20,0x34484b);
                shell.Panel(1.39*s,1.02,.004,2.83,.057,0xe6b875);
                // Gloss bands reflect the sun and the polished green cabin.
                int[] bands = { 0x955337,0xf4af62,0x966659,0x885149,0xffc672,0xffe2a0,0xd28144,0x74433e };
                double[] y = { 0,.22,.71,1.06,1.61,1.715,1.847,2.73 };
                for (int k=1; k<y.Length; ++k)
                    t.Panel(1.18*s,(y[k]+y[k-1])*.5,.183,.14,y[k]-y[k-1],bands[k],bands[k-1]);
                t.Panel(1.242*s,1.348,.186,.018,2.696,0xffd77d,0xc38963);
                t.Panel(1.119*s,1.348,.186,.02,2.696,0xffdb94,0x9e7856);
                t.Panel(1.079*s,1.29,.169,.045,2.56,0xeaffd1,0x6fffad);
                t.Box(1.145*s,.089,.147,.207,.178,.099,0x794f43);
            }
            t.Box(0,2.98,0,2.5,.394,.33,0x298782);
            t.Panel(0,2.756,.2,2.503,.353,0x8e5455,0xffc370);
            t.Panel(0,2.879,.204,2.503,.076,0xffda83,0xaf685a);
            t.Panel(0,2.602,.205,2.492,.03,0xffefb5);
            t.Box(0,2.816,.219,1.604,.467,.093,0x194446);
            t.Panel(0,2.816,.272,1.56,.428,0x09735c,0x133b47);
            t.Panel(0,3.016,.276,1.536,.020,0x6bf7be);
            t.Panel(0,2.616,.276,1.536,.021,0x84fcb5);
            Up(t.Place(-.477,2.823,.279),.34,0xbcffc7);
            t.Tile(0,2.561,-1.384,2.117,2.82,0x325147,0x153e42);
            for (int i=-1; i<=1; ++i)
            for (int j=0; j<3; ++j)
            {
                t.Tile(i*.64,2.553,-.44-.86*j,.297,.428,0x6fdaa0);
                t.Tile(i*.64,2.547,-.44-.86*j,.26,.38,0xfbffe1);
            }
            // Draw the true trigger, including the short apron outside the steel threshold.
            var zone = OfficeLayout.Delivery;
            double mid = zone.Center.Y;
            m.Tile(12,.024,mid,zone.Width,zone.Depth,0x249d6b,0x4eed94);
            m.Tile(12,.025,mid,zone.Width-.104,zone.Depth-.114,0x1d7b59,0x279a60);
            m.Tile(12,.026,2.323,.278,1.201,0xe5ffb6);
            m.Tri(new V3(11.43,.026,1.73),new V3(12.57,.026,1.73),new V3(12,.026,1.03),0xf0ffb3);
            m.Tile(12,.026,3.265,2.1,.069,0xc0ffbf);
            for (int s=-1; s<=1; s+=2)
            {
                m.Tile(12+1.415*s,.003,8.84,.113,11.86,0xfec776,0xe7a869);
                m.Tile(12+1.431*s,.004,8.84,.022,11.86,0xffdc8c,0xf5bd70);
            }
            // Card reader and the speaker sit to the right of the clear opening.
            var reader = t.Place(1.169,1.41,.218);
            reader.Box(0,0,0,.205,.501,.059,0x182b36);
            reader.Panel(0,.055,.033,.175,.332,0x244444,0x232e3c);
            Up(reader.Place(0,.139,.035),.122,0xffb33e);
            reader.Panel(0,-.013,.038,.102,.017,0xf4874a);
            reader.Panel(0,-.129,.035,.15,.064,0x3bdcb4);
            var speaker = m.Place(SpeakerX,SpeakerY,SpeakerZ);
            speaker.Box(0,.604,-.056,.061,.635,.066,0x96684d);
            speaker.Box(-.162,.214,-.068,.514,.116,.067,0x354549);
            speaker.Kit("PR_Speaker",p=>Is(p,"light_") ? 0x744245 : -1);
        }

        private static void Up(OfficeMesh t, double w, int rgb)
        {
            t.Tri(new V3(-w*.5,0,0),new V3(w*.5,0,0),new V3(0,w*.5,0),rgb);
            t.Panel(0,-w*.22,0,w*.4,w*.45,rgb);
        }

        private static void WallClock(OfficeMesh t)
        {
            t.Rod(new V3(0,0,-.074),new V3(0,0,.019),.601,0x202c36,36);
            t.Disk(0,0,.021,.579,.579,0xae764b,36);
            t.Disk(0,0,.025,.553,.553,0xffdeb0,36);
            for (int i=0; i<12; ++i)
            {
                var h = t.Tilt(i*Math.PI/6);
                h.Panel(0,.48,.03,i%3==0?.032:.019,i%3==0?.107:.068,0x312936);
            }
            t.Panel(0,.208,.039,.026,.519,0x342d32);
            t.Panel(0,-.176,.04,.055,.322,0x282534);
            t.Disk(0,0,.045,.051,.051,0x332333);
            t.Disk(0,0,.046,.023,.023,0xdf5b35);
        }

        private void LiftFeedback(Snapshot state, OfficeEffects fx, bool reduced)
        {
            int amount = 0;
            foreach (var passenger in state.Progress)
                if (passenger.Value<Round.DeliveryTicks) amount = Math.Max(amount,passenger.Value);
            var stamped = fx.Latest(Cue.Delivered);
            double flash = stamped.Flags==Cue.None ? 0 : 1-(fx.Tick-stamped.Tick)/40.0;
            if (amount>0 || flash>0)
            {
                double progress = flash>0 ? 1 : amount/(double)Round.DeliveryTicks;
                g.Shadow(12,.032,2.07,1.39,1.71,0xbcff8b,.13+.38*progress);
                g.Box(11.012+.988*progress,.036,3.245,1.976*progress,.01,.139,0xeaffb6);
                for (int s=-1; s<=1; s+=2)
                    g.Box(12+1.079*s,1.296*progress,3.03,.04,2.556*progress,.029,0xe8ff82);
                if (flash>0)
                {
                    Halo(12,1.75,.206,.92,.79,0xbcff9d,.49*flash);
                    g.Push();
                    g.Move(12,1.693,.225);
                    double k = reduced ? 1 : 1+.17*Math.Sin(flash*Math.PI);
                    g.Scale(k,k,1);
                    g.Rod(new V3(0,0,-.02),new V3(0,0,0),.365,0x12675b);
                    g.Rod(new V3(-.225,.021,.029),new V3(-.077,-.127,.029),.043,0xf6ffd5);
                    g.Rod(new V3(-.077,-.127,.029),new V3(.213,.163,.029),.043,0xf6ffd5);
                    g.Oval(-.077,-.127,.029,.043,.043,.043,0xf6ffd5);
                    g.Pop();
                }
            }
            if (fx.Incident.Hazard=="M" && fx.Incident.Phase==IncidentPhase.Warning)
            {
                double pulse = reduced ? .9 : .77+.23*Math.Cos(fx.Tick*.122);
                Halo(SpeakerX,SpeakerY+.21,SpeakerZ+.164,.61,.49,0xff2725,.54*pulse);
                Halo(SpeakerX+.191,SpeakerY+.30,SpeakerZ+.168,.222,.219,0xff3a2f,pulse);
                g.Box(SpeakerX+.191,SpeakerY+.30,SpeakerZ+.179,.087,.047,.018,0xffd197);
                for (int i=0; i<3; ++i)
                {
                    double y = SpeakerY+.20;
                    double x = SpeakerX+.366+.087*i;
                    g.Rod(new V3(x,y-.068-.03*i,SpeakerZ),new V3(x,y+.068+.03*i,SpeakerZ),
                        .023,0xff5943,pulse);
                }
            }
        }

        private void Halo(double x, double y, double z, double w, double h, int color, double opacity)
        {
            g.Push();
            g.Move(x,y,z);
            g.RotateX(Math.PI*.5);
            g.Shadow(0,0,0,w,h,color,opacity);
            g.Pop();
        }
    }
}
