using System;

namespace OffDuty.Desktop
{
    // This is the local player's uniform glove, never a passenger preview.
    public sealed partial class OfficeCast
    {
        internal void ShowBadge(double time)
        {
            g.Hands();
            g.Move(.278,-.126+.003*Math.Sin(time*1.6),-.514);
            g.RotateZ(.164+.017*Math.Sin(time));
            g.RotateY(-.237);
            g.RotateX(.061);
            CharacterLights();
            try
            {
                var j=Joint.From(new V3(.085,-.102,-.017)).Turn(Math.PI+.27)
                    .Lean(-.51).Nod(-.26);
                GlovedHand(j.Size(.91,.93,.91),.49,.86);
                Forearm(j.P,new V3(.281,-.314,.087),j.Z,.96);
            }
            finally {glPopAttrib();}
            // Coloured employee pass and its punched suspension clip.
            g.Box(0,0,.002,.122,.163,.009,0xff7b18);
            g.Box(0,.068,.008,.035,.041,.009,0x293d49);
            g.Box(0,.062,.015,.029,.015,.01,0xffe6a3);
            g.Box(0,.09,.009,.021,.027,.009,0x869187);
            g.Move(0,0,.007);
            g.Rect(-.0545,-.069,.109,.115,0xffecc8);
            g.Move(0,0,.0001);
            g.Rect(-.0545,-.069,.109,.02,0xffae2a);
            g.Rect(-.046,-.034,.092,.006,0xba7455);
            g.Rect(-.046,-.042,.058,.004,0xcc9468);
            g.Rect(-.047,-.019,.051,.056,0x229487);
            g.Rect(.014,.028,.034,.007,0x15494f);
            g.Rect(.014,.016,.027,.005,0x39716a);
            for(int i=0;i<8;i++) g.Rect(.014+i*.004,-.016,i%3==0?.003:.0015,.018,0x253644);
            g.Oval(-.021,.015,.002,.013,.013,.001,0xffebbe);
            g.Oval(-.021,-.007,.002,.019,.01,.001,0xffebbe);
        }
    }
}
