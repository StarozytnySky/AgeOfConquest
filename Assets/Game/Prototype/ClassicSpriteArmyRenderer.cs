using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Instanced camera-aligned cutout cards with feet anchors, depth testing and separate ground shadows.</summary>
    public sealed class ClassicSpriteArmyRenderer : IDisposable
    {
        private const int Capacity = 256;
        private readonly Mesh quad;
        private readonly Material body, shadow;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Matrix4x4[] cards = new Matrix4x4[Capacity], shadows = new Matrix4x4[Capacity];
        private readonly Vector4[] frames = new Vector4[Capacity], tints = new Vector4[Capacity];
        private readonly Dictionary<int, History> history = new Dictionary<int, History>();
        private readonly List<int> retired = new List<int>();
        private struct History
        {
            public Position Position;
            public int Direction, Tick, StartTick, Cooldown;
            public ClassicSpritePose Pose;
        }
        public int VisibleCount { get; private set; }
        public int BatchCount { get; private set; }
        private int count, lastPruneTick = -60;

        /// <summary>Load shared original sample atlas and allocate two shared materials, not per-unit objects.</summary>
        public ClassicSpriteArmyRenderer()
        {
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            Texture2D texture = Resources.Load<Texture2D>("AocClassicUnits");
            if (!SystemInfo.supportsInstancing || shader == null || !shader.isSupported || texture == null ||
                texture.width != ClassicSpriteAnimation.AtlasWidth || texture.height != ClassicSpriteAnimation.AtlasHeight)
                throw new InvalidOperationException("Classic sprite shader, atlas or instancing unavailable.");
            body = new Material(shader) { name = "Classic unit atlas", enableInstancing = true, mainTexture = texture };
            shadow = new Material(shader) { name = "Classic ground shadow", enableInstancing = true, renderQueue = 2460 };
            shadow.SetFloat("_Shadow", 1); shadow.SetFloat("_ZWrite", 0);
            shadow.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shadow.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            quad = new Mesh { name = "Classic sprite card" };
            // The authored foot anchor remains 7/8 from top regardless of atlas resolution.
            quad.vertices = new[] { new Vector3(-.5f,-.125f,0), new Vector3(.5f,-.125f,0),
                new Vector3(.5f,.875f,0), new Vector3(-.5f,.875f,0) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0,2,1,0,3,2 }; quad.RecalculateBounds();
        }

        /// <summary>Update facing on simulation ticks, using stable IDs and actual displacement rather than render slots.</summary>
        private History Observe(Match match, UnitState unit, Camera camera)
        {
            bool exists = history.TryGetValue(unit.Id, out History h);
            if (exists && h.Tick == match.Tick) return h;
            Vector3 delta = exists ? new Vector3(unit.Position.X-h.Position.X,0,unit.Position.Z-h.Position.Z) : Vector3.zero;
            ClassicSpritePose pose = delta.sqrMagnitude > 0 ? ClassicSpritePose.Walk : ClassicSpritePose.Idle;
            if (unit.ClassId == ClassicUnitClass.Legacy ? unit.Cooldown > 0 : unit.AttackWindup > 0 || (unit.Cooldown > 0 && delta.sqrMagnitude == 0))
            {
                pose = ClassicSpritePose.Attack;
                if (match.TryGetUnit(unit.AttackWindup > 0 ? unit.PendingAttackTarget : unit.TargetId, out UnitState target) && target.Alive)
                    delta = new Vector3(target.Position.X-unit.Position.X,0,target.Position.Z-unit.Position.Z);
            }
            if (!exists || pose != h.Pose || unit.Cooldown > h.Cooldown) h.StartTick = match.Tick;
            h.Direction = ClassicSpriteAnimation.Direction(new Vector2(Vector3.Dot(delta,camera.transform.right),
                Vector3.Dot(delta,camera.transform.up)), exists ? h.Direction : 4);
            h.Position = unit.Position; h.Tick = match.Tick; h.Pose = pose; h.Cooldown = unit.Cooldown;
            history[unit.Id] = h;
            return h;
        }

        /// <summary>Draw only visible, currently known living units; strategic presentation remains separate.</summary>
        internal void Render(Match match, HashSet<int> selected, Camera camera, ChunkTerrainRenderer chunks, bool strategic)
        {
            VisibleCount = BatchCount = count = 0;
            if (strategic) return;
            if (match.Tick - lastPruneTick >= 60 || history.Count > match.UnitCount)
            {
                lastPruneTick = match.Tick;
                retired.Clear();
                foreach (var pair in history)
                    if (!match.TryGetUnit(pair.Key,out UnitState u) || !u.Alive) retired.Add(pair.Key);
                foreach (int id in retired) history.Remove(id);
            }
            for (int i=0;i<match.UnitCount;i++)
            {
                UnitState unit=match.UnitAt(i);
                if (!unit.Alive || !match.CanSeeUnit(0,unit) || !chunks.IsVisible(unit.Position)) continue;
                History h=Observe(match,unit,camera);
                float size=unit.Kind==UnitKind.Cavalry ? 2.8f : unit.Kind==UnitKind.Hero ? 2.5f : 2.15f;
                Vector3 foot=new Vector3(unit.Position.X/1000f,chunks.GroundHeight(unit.Position)+.06f,unit.Position.Z/1000f);
                cards[count]=Matrix4x4.TRS(foot,camera.transform.rotation,Vector3.one*size);
                shadows[count]=Matrix4x4.TRS(foot + Vector3.up*.015f - Vector3.forward*(size*.48f*.375f),
                    Quaternion.Euler(90,0,0),new Vector3(size*.67f,size*.48f,1));
                frames[count]=ClassicSpriteAnimation.Frame(unit.ClassId == ClassicUnitClass.Wagon ? UnitKind.Cavalry : unit.Kind,unit.Faction,h.Direction,ClassicSpriteAnimation.Pose(h.Pose,match.Tick-h.StartTick));
                Color tint=unit.Faction==0 ? new Color(.15f,.55f,.95f) : new Color(.85f,.20f,.12f);
                tints[count]=new Vector4(tint.r,tint.g,tint.b,selected.Contains(unit.Id)?1:0);
                count++; VisibleCount++;
                if (count==Capacity) Flush(camera);
            }
            if (count>0) Flush(camera);
        }

        /// <summary>Submit a bounded instancing batch; depth writes resolve opaque sprite overlap across batches.</summary>
        private void Flush(Camera camera)
        {
            block.SetVectorArray("_Frame",frames); block.SetVectorArray("_Tint",tints);
            Graphics.DrawMeshInstanced(quad,0,body,cards,count,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            Graphics.DrawMeshInstanced(quad,0,shadow,shadows,count,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            BatchCount+=2; count=0;
        }

        /// <summary>Release match-owned GPU objects and animation history.</summary>
        public void Dispose()
        {
            UnityEngine.Object.Destroy(quad); UnityEngine.Object.Destroy(body); UnityEngine.Object.Destroy(shadow);
            history.Clear();
        }
    }
}
