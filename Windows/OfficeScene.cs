using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // One instance per WGL canvas. Reuse across rounds, viewports and cameras.
    public sealed partial class OfficeScene : IDisposable
    {
        private readonly Canvas3D g;
        private readonly List<IDisposable> resources = new List<IDisposable>();
        private readonly Canvas3D.DrawList outside, room, reflected, contacts;
        private readonly Canvas3D.Texture floor;
        private bool disposed;
        internal double RenderAlpha;

        public OfficeScene(Canvas3D canvas)
        {
            if (canvas == null) throw new ArgumentNullException("canvas");
            g = canvas;
            try
            {
                var shadows = new FloorLighting();
                outside = Bake(Exterior);
                room = Bake(m => { Shell(m); Lift(m); Workspaces(m,shadows); });
                reflected = Bake(Reflections);
                contacts = Own(g.Compile(shadows.DrawContacts));
                floor = Own(shadows.Bake(g));
                BuildCart();
                BuildAccents();
                BuildHazards();
            }
            catch { Dispose(); throw; }
        }

        private T Own<T>(T resource) where T : IDisposable
        {
            resources.Add(resource);
            return resource;
        }

        private Canvas3D.DrawList Bake(Action<OfficeMesh> draw)
        {
            return Own(g.Compile(() =>
            {
                GL.glBegin(GL.Triangles);
                try { draw(new OfficeMesh(g.Assets)); }
                finally { GL.glEnd(); }
            }));
        }

        public static double FloorY(PlanPoint p)
        {
            return OfficeLayout.Delivery.Contains(p) ? .024 : 0;
        }

        public CartPose Draw(int width, int height, OfficeSimulation sim, View camera, int viewer = -1,
            bool reducedMotion = false)
        {
            if (sim.Effects.Tower!=null && sim.Current.Connected.Contains(viewer))
                camera=camera.OnFloorOf(sim.Player(viewer));
            return Draw(width,height,sim.Current,sim.Effects,sim.Cart,camera,viewer,reducedMotion);
        }

        public CartPose Draw(int width, int height, Snapshot state, OfficeEffects effects, CartBody cart,
            View camera, int viewer = -1, bool reducedMotion = false)
        {
            if (disposed) throw new ObjectDisposedException("OfficeScene");
            if (state.RoundId != effects.RoundId || state.Tick != effects.Tick)
            {
                if (ClientLog.StrictAssertions) throw new ArgumentException("画面状态与演出时间不一致");
                ClientLog.WarnOnce("OfficeScene.Mismatch", "Skipped OfficeScene draw due to round/tick mismatch");
                return default(CartPose);
            }
            if (effects.Tower!=null)
                return DrawTower(width,height,state,effects,cart,camera,viewer,reducedMotion);
            g.World(width,height,camera,0xffbb7d);
            outside.Draw();
            reflected.Draw();
            g.Floor(floor,.921);
            room.Draw();
            contacts.Draw();
            accents.Draw();
            LiftFeedback(state,effects,reducedMotion);
            DrawHazards(effects,cart,reducedMotion);
            var pose = new CartPose(cart,state,effects,camera,viewer,width/(double)height);
            DrawCart(cart,pose,effects,reducedMotion);
            return pose;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var level in towerRooms) level.Dispose();
            towerRooms.Clear();
            towerLighting=null;
            for (int i=resources.Count-1; i>=0; --i) resources[i].Dispose();
            resources.Clear();
            disposed = true;
        }
    }

    // Model +Z faces north at heading zero. Expose all attachments in world space;
    // positive distances here always mean the driver's right, not model +X.
    public struct CartPose
    {
        private readonly CartBody cart;
        private readonly double deck;
        public readonly V3 Handle;
        public readonly bool Driving;
        public readonly double Yaw;

        internal CartPose(CartBody body, Snapshot state, OfficeEffects effects, View camera, int viewer, double aspect)
        {
            cart = body;
            Yaw = cart.Yaw;
            string held;
            Driving = viewer >= 0 && state.Holders.TryGetValue(viewer,out held) && held == "cart" &&
                (effects.Tower==null || !cart.Riding && cart.Floor==camera.Floor && camera.RideTicks==0);
            double y = OfficeScene.FloorY(cart.Position);
            double grip = Driving ? HandProjection.GripHeight((int)Math.Round(camera.Fov),aspect) : HandProjection.OriginalHeight;
            Handle = V3.At(cart.Handle,grip+y);
            deck = y + (effects.Gear == "P" ? .322 : .303);
        }

        public V3 Grip(double rightMetres) { return Handle + V3.At(PlanPoint.Right(Yaw)*rightMetres,0); }
        public V3 Seat(int index)
        {
            if (index < 0 || index > 1) throw new ArgumentOutOfRangeException("index");
            return V3.At(cart.Seat(index),deck);
        }
    }
}
