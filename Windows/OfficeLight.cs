using System;
using System.Collections.Generic;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private readonly Dictionary<string,Canvas3D.Texture> signs = new Dictionary<string,Canvas3D.Texture>();
        private Canvas3D.DrawList accents;

        private void BuildAccents()
        {
            foreach (string text in new[] {
                "出口","16","茶水间","打印区","会议室","办公区","摸鱼部","绕行",
                "EXIT","PANTRY","PRINT BAY","MEETING","DESKS","FLOOR 16","DETOUR"
            })
                signs.Add(text,Own(g.MakeLabel(text,72,true)));
            accents = Own(g.Compile(Details));
        }

        private void Letter(string text, double x, double y, double z, double h, int color, double angle = 0)
        {
            var label = signs[text];
            double w = .5*h*label.Width/label.Height;
            g.Push();
            g.Move(x,y,z);
            if (angle!=0) g.RotateY(angle);
            g.Image(label,new V3(-w,.5*h,0),new V3(w,.5*h,0),new V3(w,-.5*h,0),new V3(-w,-.5*h,0),color);
            g.Pop();
        }

        private void Details()
        {
            SignLetters();
            GlassGlints(0,16,Math.PI*.5,8,true);
            GlassGlints(24,0,-Math.PI*.5,8,false);
            GlassGlints(0,0,0,12,false);
            GlassGlints(24,16,Math.PI,12,false);
            Letter(Loc.T("EXIT","出口"),12.155,2.833,Door+.284,.44,0xd3ffcc);
            Letter("16",14.875,1.793,.152,1.485,0xffdba6);
            Halo(9.192,1.747,.15,.783,.754,0x2d2332,.56);
            // Soft pool below each office lamp, visible also from low camera angles.
            GL.glBlendFunc(0x0302,1);
            for (int i=0; i<8; ++i)
            for (int j=0; j<5; ++j)
            {
                double x = 1.5+3*i, z=1.6+j*3.2;
                g.Shadow(x,2.834,z,.53,1.092,0x61d6c5,.21);
                g.Shadow(x,3.015,z,1.23,1.72,0x60bfb0,.15);
                g.Shadow(x,.006,z,1.25,1.88,0x88bebb,.072);
            }
            Halo(12,2.818,Door+.291,1.188,.427,0x58fbb8,.15);
            Halo(12,2.356,.167,1.391,.982,0x93f6ad,.35);
            Halo(12,1.79,.168,.774,.944,0xacffaf,.24);
            for (int s=-1; s<=1; s+=2)
            {
                Halo(12+1.079*s,1.316,Door+.191,.227,1.845,0x47fb98,.42);
                Halo(12+1.191*s,1.695,Door+.197,.196,.538,0xff9951,.37);
                g.Shadow(12+1.127*s,.011,3.459,.461,1.834,0xff9348,.38);
            }
            g.Shadow(12,.034,3.091,1.655,2.923,0x67ffb1,.20);
            g.Shadow(12,.012,4.582,1.274,2.908,0x5eeed2,.17);
            g.Push();
            var sun = Horizon(SunAngle,4.52,108);
            g.Move(sun);
            g.RotateY(SunAngle);
            Halo(0,0,0,24,17,0xff8a44,.128);
            Halo(0,0,.03,11.8,11.8,0xffb35d,.23);
            Halo(0,0,.06,5.9,5.9,0xffd671,.234);
            g.Pop();
            Halo(9.106,2.658,.188,.822,.626,0xffae5c,.231);
            Halo(14.86,2.658,.188,.822,.626,0xffae5c,.231);
            GL.glBlendFunc(0x0302,0x0303);
        }

        private void GlassGlints(double x, double z, double yaw, int panes, bool warm)
        {
            g.Push();
            g.Move(x,0,z);
            g.RotateY(yaw);
            int tint = warm ? 0xffc595 : 0x85e2d4;
            for (int i=0; i<panes; ++i)
            {
                if (panes==12 && i>=4 && i<8) continue;
                double start=i*2;
                g.Gradient(new V3(start,2.94,0),new V3(start+2,2.94,0),
                    new V3(start+2,.45,0),new V3(start,.45,0),0xffcfa9,0xffcfa9,0x5a6893,0x5a6893,warm?.051:.11);
                double left=start+.17+.39*(i%3);
                for (int j=0; j<2; ++j)
                {
                    double width=j==0?.185:.036;
                    g.Quad(new V3(left+.52,2.95,.002),new V3(left+.52+width,2.95,.002),
                           new V3(left+width,.49,.002),new V3(left,.49,.002),tint,j==0?.081:.125);
                    left+=.252;
                }
                g.Quad(new V3(start+.15,2.21,.004),new V3(start+.76,2.21,.004),
                       new V3(start+.81,2.245,.004),new V3(start+.19,2.245,.004),0xffffdc,.143);
                if (warm)
                {
                    GL.glBlendFunc(0x0302,1);
                    Halo(start+.22,2.19,.176,.52,1.56,0xff833d,.19);
                    Halo(start+1.07,2.745,.179,1.39,.847,0xff702e,.27);
                    GL.glBlendFunc(0x0302,0x0303);
                }
            }
            g.Pop();
        }
    }
}
