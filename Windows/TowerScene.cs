using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        // Only the two authored furniture layouts are baked. The cart, directory,
        // toy positions, signs about the next stop and effects are live samples.
        private readonly List<TowerRoom> towerRooms=new List<TowerRoom>(4);
        private Canvas3D.DrawList towerShell,rooftopShell,towerLifts,towerGlow,rooftopGlow;
        private TowerLighting towerLighting;

        private sealed class TowerRoom : IDisposable
        {
            public readonly int Number,Layout;
            public readonly bool Open;
            public readonly OfficeFurniture Furniture=new OfficeFurniture();
            public Canvas3D.DrawList Shading;
            public Canvas3D.Texture Tiles;

            internal TowerRoom(FloorMap map)
            {
                Number=map.Number;
                Layout=map.Layout;
                Open=map.SideOpen;
            }

            public void Dispose()
            {
                Furniture.Dispose();
                if (Shading!=null) Shading.Dispose();
                if (Tiles!=null) Tiles.Dispose();
            }
        }

        private TowerRoom RoomFor(FloorMap map)
        {
            if (towerShell==null)
            {
                towerShell=Bake(m=>TowerShell(m,map));
                rooftopShell=Bake(m=>RooftopShell(m,map));
                towerLifts=Bake(m=>TowerLifts(m,map));
                towerGlow=Own(g.Compile(()=>TowerGlow(map)));
                rooftopGlow=Own(g.Compile(()=>RooftopGlow(map)));
            }
            // Maps are reconstructed by guests. Key the LRU by visible geometry,
            // not by reference, frame tick, sample history or the hidden itinerary.
            for (int i=towerRooms.Count-1;i>=0;i--)
            {
                var old=towerRooms[i];
                if (old.Number!=map.Number || old.Layout!=map.Layout || old.Open!=map.SideOpen) continue;
                if (i!=towerRooms.Count-1)
                {
                    towerRooms.RemoveAt(i);
                    towerRooms.Add(old);
                }
                return old;
            }
            if (towerRooms.Count==4)
            {
                towerRooms[0].Dispose();
                towerRooms.RemoveAt(0);
            }
            var room=new TowerRoom(map);
            try
            {
                // Reuse the fixed window light, tile finish and staging arrays.
                // Only furniture occlusion depends on the selected layout.
                if (towerLighting==null) towerLighting=new TowerLighting(map);
                var light=towerLighting;
                light.Begin(map);
                TowerFurniture(room.Furniture,light,map);
                room.Tiles=light.Bake(g);
                room.Shading=g.Compile(delegate
                {
                    light.DrawContacts();
                    DepartmentGlow(map);
                });
                towerRooms.Add(room);
                return room;
            }
            catch { room.Dispose(); throw; }
        }

        private CartPose DrawTower(int width,int height,Snapshot state,OfficeEffects fx,CartBody cart,
            View camera,int viewer,bool reduced)
        {
            int floor=camera.Floor;
            var map=fx.Tower.Map(floor);
            if (map==null)
            {
                if (ClientLog.StrictAssertions) throw new ArgumentException("观察者尚未到过这一层");
                ClientLog.WarnOnce("TowerScene.UnvisitedFloor." + floor, "Skipped drawing unvisited floor " + floor);
                return default(CartPose);
            }
            var room=RoomFor(map);
            var frustum=new OfficeFrustum(camera,width/(double)height);
            var pose=new CartPose(cart,state,fx,camera,viewer,width/(double)height);
            bool rooftop=map.Number==50;
            int skyClear=rooftop?0x0c1732:0xffbb7d;
            if(fx.Showdown!=null && fx.Showdown.EventActive(state.Tick))
            {
                int evTint=fx.Showdown.BigEvent==BigEventKind.TeamBuilding?0xffe07d:
                    fx.Showdown.BigEvent==BigEventKind.FireDrill?0xff7f63:
                    fx.Showdown.BigEvent==BigEventKind.Blackout?0x182438:
                    fx.Showdown.BigEvent==BigEventKind.SprinklerFlood?0x68c4dc:0x8c70c4;
                skyClear=OfficeMesh.Mix(skyClear,evTint,reduced?.18:.30);
            }
            else if(state.Remaining<=30*Round.TicksPerSecond)
            {
                // Deepening Friday 17:59 crimson-amber sunset as Overtime Lockdown closes in.
                skyClear=OfficeMesh.Mix(skyClear,rooftop?0x5c1824:0xe86452,reduced?.14:.26);
            }
            g.World(width,height,camera,skyClear);
            // Layered department atmospheric depth haze so every floor reads with rich spatial separation!
            int fogColor=rooftop?0x0c1836:
                map.Number==2?0x1f3644:
                map.Number==1?0x1b2b3b:
                map.Number==3?0x573f36:
                map.Number==28?0x2d3a54:
                map.Number==23?0x3a2444:0x3b4456;
            if(fx.Showdown!=null && fx.Showdown.EventActive(state.Tick) && fx.Showdown.BigEvent==BigEventKind.Blackout)
                fogColor=0x060b14;
            float fogStart=rooftop?22f:(map.Number==2 || map.Number==1)?14f:17f;
            float fogEnd=rooftop?74f:(map.Number==2 || map.Number==1)?54f:62f;
            g.SetFog(fogColor,fogStart,fogEnd);
            // Fill depth with the visible office first. All OfficeMesh faces
            // are opaque, so covered city and mirror pixels can be rejected
            // before shading. Leave translucent decals for the final pass.
            GL.glDisable(0x0be2);
            (rooftop?rooftopShell:towerShell).Draw();
            towerLifts.Draw();
            room.Furniture.Draw(ref frustum,false);
            DrawExhibit(map,reduced?0:fx.Tick);
            g.Push();
            g.Scale(1,-1,1);
            (rooftop?rooftopShell:towerShell).Draw();
            towerLifts.Draw();
            room.Furniture.Draw(ref frustum,true);
            DrawExhibit(map,reduced?0:fx.Tick);
            g.Pop();
            GL.glEnable(0x0be2);
            if(!rooftop)
            {
                g.ClearFog();
                TowerSkyline(map);
                g.SetFog(fogColor,fogStart,fogEnd);
            }
            g.TowerFloor(map,room.Tiles,rooftop?.978:.902);
            room.Shading.Draw();
            (rooftop?rooftopGlow:towerGlow).Draw();
            TowerSigns(map,fx.Tower,floor,state);
            DepartmentSigns(map);
            if(fx.Showdown==null || !fx.Showdown.SliceMode) DrawPads(map,fx,floor,reduced);
            if(fx.Showdown!=null) DrawAnnex(map,fx,floor,viewer,reduced);
            TowerFeedback(state,fx,floor,reduced);
            DrawHazards(fx,cart,reduced,floor);
            if (cart.Floor==floor && !cart.Riding) DrawCart(cart,pose,fx,reduced);
            else wheelTick=-1;
            return pose;
        }

        private void DrawExhibit(FloorMap map,int tick)
        {
            GL.glBegin(GL.Triangles);
            try { DepartmentArt.Motion(new OfficeMesh(g.Assets),map,tick); }
            finally { GL.glEnd(); }
        }

        // Floor text is borrowed for this draw only. A display list must never
        // retain a handle from the rolling HUD cache after its label is evicted.
        private void Plaque(string message,double x,double y,double z,double height,int tint,
            double yaw=0,double width=double.MaxValue)
        {
            var label=g.Label(message,64,true);
            double w=Math.Min(width,height*label.Width/label.Height)*.5;
            g.Push();
            g.Move(x,y,z);
            if (yaw!=0) g.RotateY(yaw);
            g.Image(label,new V3(-w,height*.5,0),new V3(w,height*.5,0),
                new V3(w,-height*.5,0),new V3(-w,-height*.5,0),tint);
            g.Pop();
        }

        // Actionable zones are passable. Nothing here changes the simulated
        // geometry. The arrow follows the very same direction used by motion.
        private void DrawPads(FloorMap map,OfficeEffects fx,int floor,bool reduced)
        {
            for(int index=0;index<map.Toys.Count;index++)
            {
                var pad=map.Toys[index];
                int tick=fx.Tick;
                var a=pad.Area;
                var phase=pad.Phase(tick);
                int trim=pad.Kind==ToyKind.Belt ? 0xffc258 : pad.Kind==ToyKind.Sofa ? 0xff9776 :
                    phase==ToyPhase.Warning ? 0xffb03f : phase==ToyPhase.Active ? 0x7ef6ff : 0x92b7c5;
                GroundRect(a.MinX,a.MinY,a.Width,a.Depth,0x243b4c,.89,.006);
                GroundRect(a.MinX,a.MinY,a.Width,.073,trim,1,.008);
                GroundRect(a.MinX,a.MaxY-.073,a.Width,.073,trim,1,.008);
                GroundRect(a.MinX,a.MinY,.073,a.Depth,trim,1,.008);
                GroundRect(a.MaxX-.073,a.MinY,.073,a.Depth,trim,1,.008);
                g.Push();
                g.Move(V3.At(pad.Center,.011));
                g.Face(Math.Atan2(pad.Direction.X,-pad.Direction.Y));
                GL.glBegin(GL.Triangles);
                try
                {
                    var mesh=new OfficeMesh(g.Assets);
                    if(pad.Kind!=ToyKind.Fan) DepartmentArt.PadTrim(mesh,pad.Kind,map.Number);
                    ToyArt.Draw(mesh,map,index,fx,floor,reduced);
                }
                finally { GL.glEnd(); }
                for (int j=-1;j<=1;j++)
                {
                    double z=j*.46;
                    int color=!reduced && phase==ToyPhase.Active && pad.Kind!=ToyKind.Sofa &&
                        tick/7%3==j+1?0xfff9d1:trim;
                    for (int s=-1;s<=1;s+=2)
                        g.Quad(new V3(0,0,z+.20),new V3(.53*s,0,z-.04),
                            new V3(.53*s,0,z-.20),new V3(0,0,z+.04),color);
                }
                g.Pop();
            }
        }
    }

}
