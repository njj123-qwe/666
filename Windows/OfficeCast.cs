using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One cast per active canvas. Draw after the room, before Ui(). Pose history
    // tracks simulation ticks only, never presentation frequency or wall time.
    public sealed partial class OfficeCast : IDisposable
    {
        private readonly Canvas3D g;
        private readonly List<Canvas3D.DrawList> resources=new List<Canvas3D.DrawList>();
        private readonly double[] matrix=new double[16];
        private readonly PlayerBody[] people=new PlayerBody[4];
        private readonly PassengerBody[] riders=new PassengerBody[7];
        private FloorMap activeMap=OfficeLayout.Classic;
        private int activeFloor;
        private bool disposed,hasRocketChair;
        internal FirstPersonFeel Feel;
        internal double RenderTime, RenderAlpha;

        private bool OnStage(PlayerBody p)
        {
            return !activeMap.IsTower || p.Floor==activeFloor && p.RideTicks==0;
        }

        private bool OnStage(PassengerBody p)
        {
            return p.Active && p.Id!=null && (!activeMap.IsTower || p.Floor==activeFloor);
        }

        [DllImport("opengl32")] private static extern void glPushAttrib(uint mask);
        [DllImport("opengl32")] private static extern void glPopAttrib();
        private static readonly float[] Skylight={ .54f,.53f,.59f,1 };
        private static readonly float[] FrontLight={ .48f,.44f,.38f,1 };
        private static readonly float[] NearLight={ -.08f,.23f,.97f,0 };
        private static readonly float[] WarmLight={ .32f,.27f,.17f,1 };
        private static readonly float[] BackLight={ .56f,.31f,.10f,1 };
        private static readonly float[] West={ -.76f,.63f,.05f,0 };
        private static readonly float[] Edge={ -.5f,.69f,-.89f,0 };

        // A soft key near the eye keeps expressions legible against the sunset.
        // Preserve the room lighting for subsequent world draws.
        private static void CharacterLights()
        {
            glPushAttrib(0x2041); // GL_ENABLE_BIT | GL_LIGHTING_BIT | GL_CURRENT_BIT
            GL.glDisable(0x0be2); // Body surfaces are opaque. Blend only the contact shadows.
            GL.glEnable(GL.Lighting);
            GL.glLightModelfv(0x0b53,Skylight);
            GL.glLightfv(GL.Sun,GL.Diffuse,WarmLight);
            GL.glLightfv(GL.Sun,GL.Position,West);
            GL.glEnable(GL.Sun+2);
            GL.glPushMatrix();
            GL.glLoadIdentity();
            GL.glLightfv(GL.Rim,GL.Diffuse,BackLight);
            GL.glLightfv(GL.Rim,GL.Position,Edge);
            GL.glLightfv(GL.Sun+2,GL.Diffuse,FrontLight);
            GL.glLightfv(GL.Sun+2,GL.Position,NearLight);
            GL.glPopMatrix();
        }

        public OfficeCast(Canvas3D canvas)
        {
            if (canvas==null) throw new ArgumentNullException("canvas");
            g=canvas;
            try { MakeGloves(); Tailor(); StaffWardrobe(); }
            catch { Dispose(); throw; }
        }

        private Canvas3D.DrawList Bake(bool far,Action<CharacterMesh> build)
        {
            var mesh=g.Compile(delegate {
                GL.glBegin(GL.Triangles);
                try { build(new CharacterMesh(far)); }
                finally { GL.glEnd(); }
            });
            resources.Add(mesh);
            return mesh;
        }

        public void Draw(OfficeSimulation sim,CartPose pose,int viewer=-1,bool reducedMotion=false)
        {
            var state=sim.Current;
            for (int i=0;i<state.Connected.Count;i++)
            {
                int slot=state.Connected[i];
                people[slot]=sim.Player(slot);
            }
            for (int i=0;i<state.Total;i++) riders[i]=sim.Passenger(i);
            Draw(state,sim.Effects,sim.Cart,people,riders,pose,viewer,reducedMotion);
        }

        public void Draw(Snapshot state,OfficeEffects effects,CartBody cart,PlayerBody[] players,
            PassengerBody[] passengers,CartPose pose,int viewer=-1,bool reducedMotion=false)
        {
            if (disposed) throw new ObjectDisposedException("OfficeCast");
            if (state.RoundId!=effects.RoundId || state.Tick!=effects.Tick)
            {
                if (ClientLog.StrictAssertions) throw new ArgumentException("画面状态与演出时间不一致");
                ClientLog.WarnOnce("OfficeCast.Mismatch", "Skipped OfficeCast draw due to round/tick mismatch");
                return;
            }
            if (!state.Connected.Contains(viewer)) viewer=-1;
            var camera=viewer<0 ? g.Camera : g.Camera.OnFloorOf(players[viewer]);
            int floor=effects.Tower==null ? 0 : camera.Floor;
            var map=effects.Tower==null ? OfficeLayout.Classic : effects.Tower.Map(floor);
            if (map==null || effects.Tower!=null && camera.RideTicks>0)
            {
                Reset();
                return;
            }
            // A transfer can occur between rendered snapshots. Never ease a
            // sleeve, passenger pose or steering grip across a floor change.
            if (floor!=activeFloor || map.IsTower!=activeMap.IsTower ||
                map.Number!=activeMap.Number || map.Layout!=activeMap.Layout) Reset();
            activeFloor=floor;
            activeMap=map;
            hasRocketChair=false;
            if(effects.Showdown!=null)
                for(int k=0;k<effects.Showdown.Count;++k)
                    if(effects.Showdown.Kit(k).HasMod(ComboMod.RocketChair)) { hasRocketChair=true; break; }
            Advance(state,effects,cart,players,passengers);
            CharacterLights();
            try
            {
                contacts=0;
                Figures(state,players,passengers,viewer,pose,reducedMotion,effects.Showdown);
                if(effects.Showdown!=null) ShowdownFigures(players,effects.Showdown,state.Tick,viewer,reducedMotion);
                if (viewer>=0)
                    FirstPerson(pose,viewer,players[viewer],state.Tick,reducedMotion,effects.Showdown,
                        state.Holders.ContainsKey(viewer));
                if(activeMap.IsTower) PassingChairs(pose);
                DrawContacts();
                if(activeMap.IsTower && hasRocketChair) DrawRocketExhaust(state.Tick,reducedMotion);
            }
            finally { glPopAttrib(); }
        }

        public void Dispose()
        {
            if(opacity!=null) opacity.Dispose();
            for (int i=resources.Count-1;i>=0;i--) resources[i].Dispose();
            resources.Clear();
            disposed=true;
        }
    }
}
