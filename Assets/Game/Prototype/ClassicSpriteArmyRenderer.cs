using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Instanced, camera-aligned unit cards with local directional clips and independent fallback art.</summary>
    public sealed class ClassicSpriteArmyRenderer : IDisposable
    {
        private const int Capacity = 256, MaxCorpses = 4096;
        [NoAutoStaticsCleanup] private static readonly ProfilerMarker RenderMarker = new ProfilerMarker("AOC.ClassicSprites.Submit");
        [NoAutoStaticsCleanup] private static readonly ProfilerMarker UploadMarker = new ProfilerMarker("AOC.ClassicSprites.AtlasUpload");
        private readonly Mesh quad;
        private readonly Material body, shadow;
        private readonly LocalClassicUnitPack local;
        private readonly LocalClassicShadowPack originalShadows;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Matrix4x4[] shadows = new Matrix4x4[Capacity];
        private readonly Vector4[] shadowTints = new Vector4[Capacity];
        private readonly Dictionary<int, History> history = new Dictionary<int, History>();
        private readonly List<int> retired = new List<int>();
        private readonly List<Corpse> corpses = new List<Corpse>();
        private readonly BodyBatch fallback;
        private readonly BodyBatch[] batches = new BodyBatch[18 * 4];
        private readonly BodyBatch[] shadowBatches = new BodyBatch[18 * 4];

        private struct History
        {
            public Position Position;
            public Vector3 Facing;
            public int Tick, StartTick, Cooldown, Windup, ClassIndex, Faction;
            public ClassicSpritePose Pose;
        }

        private struct Corpse
        {
            public History Last;
            public int StartTick;
            public LocalClassicUnitPack.Clip Clip;
        }

        private sealed class BodyBatch
        {
            internal readonly Material Material;
            internal readonly Matrix4x4[] Cards = new Matrix4x4[Capacity];
            internal readonly Vector4[] Frames = new Vector4[Capacity], Tints = new Vector4[Capacity];
            internal int Count;
            internal float LastDepthScale = 1f;

            /// <summary>Allocate reusable arrays once per material, not per unit or draw.</summary>
            internal BodyBatch(Material material) { Material = material; }
        }

        public int VisibleCount { get; private set; }
        public int BatchCount { get; private set; }
        public int LocalVisibleCount { get; private set; }
        public int VisibleCorpseCount { get; private set; }
        public int LocalShadowCount { get; private set; }
        internal float VisualScale { get; set; } = 1f;
        internal long UnitAtlasBytes => local?.ResidentBytes ?? 0;
        internal long ShadowAtlasBytes => originalShadows?.ResidentBytes ?? 0;
        internal int ResidentUnitAtlases => local?.ResidentCount ?? 0;
        internal int ResidentShadowAtlases => originalShadows?.ResidentCount ?? 0;
        internal int CompactShadowAtlases => originalShadows?.SingleChannelCount ?? 0;
        internal int PendingAtlases => (local?.Pending ?? 0) + (originalShadows?.Pending ?? 0);
        internal int FailedAtlases => (local?.FailedCount ?? 0) + (originalShadows?.FailedCount ?? 0);
        internal double UploadMilliseconds { get; private set; }
        private Vector3 cameraRight, cameraUp, cameraForward, shadowRight, shadowUp;
        private Quaternion cameraRotation;
        private int shadowCount, lastPruneTick = -60, lastObservedTick = -1;
        private float spriteDepthScale = 1f;

        /// <summary>Load the independent atlas, shared shadow material and optional local animation cache.</summary>
        public ClassicSpriteArmyRenderer(bool useLocal = false, bool optimizedLoading = true)
        {
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            Texture2D texture = Resources.Load<Texture2D>("AocClassicUnits");
            if (!SystemInfo.supportsInstancing || shader == null || !shader.isSupported || texture == null ||
                texture.width != ClassicSpriteAnimation.AtlasWidth || texture.height != ClassicSpriteAnimation.AtlasHeight)
                throw new InvalidOperationException("Classic sprite shader, atlas or instancing unavailable.");
            body = new Material(shader) { name = "Classic unit atlas", enableInstancing = true, mainTexture = texture };
            fallback = new BodyBatch(body);
            if (useLocal) { local = new LocalClassicUnitPack(shader, streaming: optimizedLoading); originalShadows = new LocalClassicShadowPack(shader, streaming: optimizedLoading, compact: optimizedLoading); }
            shadow = new Material(shader) { name = "Classic ground shadow", enableInstancing = true, renderQueue = 2460 };
            shadow.SetFloat("_Shadow", 1); shadow.SetFloat("_ZWrite", 0);
            shadow.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shadow.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            quad = new Mesh { name = "Classic sprite card" };
            quad.vertices = new[] { new Vector3(-.5f,-.125f,0), new Vector3(.5f,-.125f,0),
                new Vector3(.5f,.875f,0), new Vector3(-.5f,.875f,0) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0,2,1,0,3,2 }; quad.RecalculateBounds();
        }

        /// <summary>Observe stable identities on simulation ticks, resetting stale histories after leaving visibility.</summary>
        private History Observe(Match match, UnitState unit)
        {
            bool exists = history.TryGetValue(unit.Id, out History h);
            if (exists && h.Tick == match.Tick) return h;
            exists = exists && match.Tick - h.Tick <= 5;
            Vector3 delta = exists ? new Vector3(unit.Position.X-h.Position.X,0,unit.Position.Z-h.Position.Z) : Vector3.zero;
            ClassicSpritePose pose = delta.sqrMagnitude > 0 ? ClassicSpritePose.Walk : ClassicSpritePose.Idle;
            if (unit.ClassId == ClassicUnitClass.Legacy ? unit.Cooldown > 0 : unit.AttackWindup > 0 || (unit.Cooldown > 0 && delta.sqrMagnitude == 0))
            {
                pose = ClassicSpritePose.Attack;
                if (match.TryGetUnit(unit.AttackWindup > 0 ? unit.PendingAttackTarget : unit.TargetId, out UnitState target)
                    && target.Alive && match.CanSeeUnit(0,target))
                    delta = new Vector3(target.Position.X-unit.Position.X,0,target.Position.Z-unit.Position.Z);
            }
            bool newAttack = pose == ClassicSpritePose.Attack &&
                (unit.ClassId == ClassicUnitClass.Legacy ? unit.Cooldown > h.Cooldown :
                    unit.AttackWindup > 0 && (h.Windup <= 0 || unit.AttackWindup > h.Windup));
            if (!exists || pose != h.Pose || newAttack) h.StartTick = match.Tick;
            if (delta.sqrMagnitude > 0) h.Facing = delta;
            else if (!exists) h.Facing = Vector3.zero;
            h.Position = unit.Position; h.Tick = match.Tick; h.Pose = pose; h.Cooldown = unit.Cooldown;
            h.Windup = unit.AttackWindup; h.ClassIndex = LocalClassicUnitPack.ClassIndex(unit.ClassId, match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0);
            h.Faction = unit.Faction;
            history[unit.Id] = h;
            return h;
        }

        /// <summary>Project cached world movement into the current camera plane, preserving all twelve directions.</summary>
        private float Heading(Vector3 facing)
        {
            if (facing.sqrMagnitude == 0) return 180f;
            return Mathf.Atan2(Vector3.Dot(facing,cameraRight),
                Vector3.Dot(facing,cameraUp)) * Mathf.Rad2Deg;
        }

        /// <summary>Observe retired visible identities only; corpses are bounded, transient presentation snapshots.</summary>
        private void ObserveRetirements(Match match)
        {
            if (lastObservedTick == match.Tick) return;
            lastObservedTick = match.Tick;
            bool prune = match.Tick - lastPruneTick >= 60;
            if (prune) lastPruneTick = match.Tick;
            if (local == null && !prune && history.Count <= match.UnitCount) return;
            retired.Clear();
            foreach (var pair in history)
            {
                History h = pair.Value;
                if (!match.TryGetUnit(pair.Key,out UnitState u) || !u.Alive)
                {
                    if (local != null && corpses.Count < MaxCorpses && match.Tick - h.Tick <= 5 &&
                        (match.Fog == null || match.Fog.At(0,h.Position) == FogState.Visible))
                    {
                        var clip = local.Get(h.ClassIndex,3);
                        if (clip != null || local.IsPending(h.ClassIndex,3)) corpses.Add(new Corpse { Last = h, StartTick = match.Tick, Clip = clip });
                    }
                    retired.Add(pair.Key);
                }
                else if (prune && match.Tick - h.Tick > 60) retired.Add(pair.Key);
            }
            foreach (int id in retired) history.Remove(id);
        }

        /// <summary>Draw visible living units and recent local deaths; strategic presentation remains separate.</summary>
        internal void Render(Match match, HashSet<int> selected, Camera camera, ChunkTerrainRenderer chunks, bool strategic, float depthScale = 1f)
        {
            using var renderProfile = RenderMarker.Auto();
            // Publish at most one body and one shadow per frame, even when the game is paused.
            long uploadStart = System.Diagnostics.Stopwatch.GetTimestamp();
            using (UploadMarker.Auto()) { local?.Pump(); originalShadows?.Pump(); }
            UploadMilliseconds = (System.Diagnostics.Stopwatch.GetTimestamp()-uploadStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            Transform transform = camera.transform;
            cameraRight = transform.right; cameraUp = transform.up; cameraForward = transform.forward;
            cameraRotation = transform.rotation;
            if (cameraForward.y < -.05f)
            {
                shadowRight = cameraRight - cameraForward * (cameraRight.y/cameraForward.y);
                shadowUp = cameraUp - cameraForward * (cameraUp.y/cameraForward.y);
            }
            spriteDepthScale = depthScale;
            VisibleCount = BatchCount = LocalVisibleCount = VisibleCorpseCount = LocalShadowCount = shadowCount = 0;
            if (strategic)
            {
                history.Clear(); corpses.Clear(); lastObservedTick = -1;
                return;
            }
            ObserveRetirements(match);
            for (int i=0;i<match.UnitCount;i++)
            {
                UnitState unit=match.UnitAt(i);
                if (!unit.Alive || (Match.IsWaterUnit(unit.ClassId) || Match.IsWildlife(unit.ClassId)) || !chunks.IsVisible(unit.Position) || !match.CanSeeUnit(0,unit)) continue;
                History h=Observe(match,unit);
                float size=unit.Kind==UnitKind.Cavalry ? 2.8f : unit.Kind==UnitKind.Hero ? 2.5f : 2.15f;
                Vector3 foot=new Vector3(unit.Position.X/1000f,chunks.GroundHeight(unit.Position)+.06f,unit.Position.Z/1000f);
                float heading = Heading(h.Facing);
                Color tint=ClassicPlayerColors.At(unit.Faction);
                bool isSelected = selected.Contains(unit.Id);
                var color = new Vector4(tint.r,tint.g,tint.b,isSelected?1:0);
                int pose = (int)h.Pose;
                var clip = local?.Get(h.ClassIndex,pose);
                bool hasOriginalShadow = false;
                if (clip != null)
                {
                    hasOriginalShadow = DrawLocal(clip,h.ClassIndex,pose,match.Tick-h.StartTick,heading,foot,color,camera);
                    LocalVisibleCount++;
                }
                else
                {
                    int dir = Mathf.RoundToInt(heading / 45f) & 7;
                    Vector4 frame = ClassicSpriteAnimation.Frame(unit.ClassId == ClassicUnitClass.Wagon ? UnitKind.Cavalry : unit.Kind,
                        match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,dir,ClassicSpriteAnimation.Pose(h.Pose,match.Tick-h.StartTick));
                    AddBody(fallback,Matrix4x4.TRS(foot,cameraRotation,Vector3.one*size),frame,color,camera);
                }
                if (!hasOriginalShadow || isSelected)
                {
                    shadows[shadowCount]=Matrix4x4.TRS(foot + Vector3.up*.015f - Vector3.forward*(size*.48f*.375f),
                        Quaternion.Euler(90,0,0),new Vector3(size*.67f,size*.48f,1));
                    shadowTints[shadowCount] = new Vector4(hasOriginalShadow ? 0 : 1,0,0,color.w);
                    shadowCount++;
                    if (shadowCount == Capacity) FlushShadows(camera);
                }
                VisibleCount++;
            }

            // Do not infer death for hidden units; only draw while the last location remains visible.
            for (int i = corpses.Count - 1; i >= 0; i--)
            {
                Corpse corpse = corpses[i];
                int elapsed = match.Tick - corpse.StartTick;
                bool visible = match.Fog == null || match.Fog.At(0,corpse.Last.Position) == FogState.Visible;
                if (corpse.Clip == null && visible)
                {
                    corpse.Clip = local.Get(corpse.Last.ClassIndex,3);
                    if (corpse.Clip == null && local.IsPending(corpse.Last.ClassIndex,3) && elapsed < 5*Match.TicksPerSecond) continue;
                    corpses[i] = corpse;
                }
                if (corpse.Clip == null || !visible || (long)elapsed * 1000 / Match.TicksPerSecond >= corpse.Clip.Data.duration)
                {
                    int last = corpses.Count - 1;
                    corpses[i] = corpses[last]; corpses.RemoveAt(last);
                    continue;
                }
                Position pos = corpse.Last.Position;
                if (!chunks.IsVisible(pos)) continue;
                Vector3 foot = new Vector3(pos.X/1000f,chunks.GroundHeight(pos)+.06f,pos.Z/1000f);
                Color tint = ClassicPlayerColors.At(corpse.Last.Faction);
                DrawLocal(corpse.Clip,corpse.Last.ClassIndex,3,elapsed,Heading(corpse.Last.Facing),foot,
                    new Vector4(tint.r,tint.g,tint.b,0),camera);
                VisibleCorpseCount++;
            }
            FlushBody(fallback,camera);
            foreach (BodyBatch batch in batches) if (batch != null) FlushBody(batch,camera);
            foreach (BodyBatch batch in shadowBatches) if (batch != null) FlushBody(batch,camera);
            FlushShadows(camera);
        }

        /// <summary>Select a directional frame and batch by the actual shared atlas, independent of dense slot order.</summary>
        private bool DrawLocal(LocalClassicUnitPack.Clip clip, int classIndex, int pose, int elapsed,
            float heading, Vector3 foot, Vector4 color, Camera camera)
        {
            int index = clip.Sample(elapsed,heading,pose < 2);
            int slot = classIndex * 4 + pose;
            BodyBatch batch = batches[slot];
            if (batch == null) batches[slot] = batch = new BodyBatch(clip.Material);
            AddBody(batch,clip.Data.entries[index].Matrix(foot,cameraRight,cameraUp,cameraForward,cameraRotation,clip.Data.pixelsPerWorldUnit / VisualScale),
                clip.Frames[index],color,camera);
            if (cameraForward.y >= -.05f) return false;
            var atlas = originalShadows?.Unit(classIndex,pose,clip);
            if (atlas == null) return false;
            LocalShadowCount++;
            BodyBatch shadowBatch = shadowBatches[slot];
            if (shadowBatch == null) shadowBatches[slot] = shadowBatch = new BodyBatch(atlas.Material);
            AddBody(shadowBatch,LocalClassicShadowPack.GroundMatrix(atlas.Data.entries[index],
                foot - Vector3.up*.035f,shadowRight,shadowUp,atlas.Data.pixelsPerWorldUnit / VisualScale),atlas.Frames[index],Vector4.zero,camera);
            return true;
        }

        /// <summary>Append a card to its fixed-capacity material batch.</summary>
        private void AddBody(BodyBatch batch, Matrix4x4 matrix, Vector4 frame, Vector4 tint, Camera camera)
        {
            int i = batch.Count++;
            batch.Cards[i] = matrix; batch.Frames[i] = frame; batch.Tints[i] = tint;
            if (batch.Count == Capacity) FlushBody(batch,camera);
        }

        /// <summary>Submit a bounded instancing batch; depth writes resolve opaque sprite overlap provisionally.</summary>
        private void FlushBody(BodyBatch batch, Camera camera)
        {
            if (batch.Count == 0) return;
            block.Clear();
            block.SetVectorArray("_Frame",batch.Frames); block.SetVectorArray("_Tint",batch.Tints);
            // Keep the shared scalar on the material; the property block contains only instanced values.
            if (batch.LastDepthScale != spriteDepthScale)
            {
                batch.Material.SetFloat("_SpriteDepthScale", spriteDepthScale);
                batch.LastDepthScale = spriteDepthScale;
            }
            Graphics.DrawMeshInstanced(quad,0,batch.Material,batch.Cards,batch.Count,block,
                ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            BatchCount++; batch.Count = 0;
        }

        /// <summary>Retain the existing ground selection and provisional shadow independent of local body clips.</summary>
        private void FlushShadows(Camera camera)
        {
            if (shadowCount == 0) return;
            block.Clear();
            block.SetVectorArray("_Tint",shadowTints);
            Graphics.DrawMeshInstanced(quad,0,shadow,shadows,shadowCount,block,
                ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            BatchCount++; shadowCount = 0;
        }

        /// <summary>Release match-owned GPU objects and animation history.</summary>
        public void Dispose()
        {
            originalShadows?.Dispose();
            local?.Dispose();
            UnityEngine.Object.Destroy(quad); UnityEngine.Object.Destroy(body); UnityEngine.Object.Destroy(shadow);
            history.Clear(); corpses.Clear();
        }
    }
}
