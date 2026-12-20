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
        private readonly List<(int id, Matrix4x4 matrix)> catapultPickCards = new List<(int, Matrix4x4)>();
        private readonly Dictionary<int,(Matrix4x4 matrix,ClassicBuildingHitMask mask,Vector4 frame)> ruinPickCards = new Dictionary<int,(Matrix4x4,ClassicBuildingHitMask,Vector4)>();
        private readonly Dictionary<int,Matrix4x4> unitPickCards = new Dictionary<int,Matrix4x4>();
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
        private readonly List<Match.UnitCasualtyVisual> casualtyEvents = new List<Match.UnitCasualtyVisual>();
        private int lastCasualtyTick = -1;
        private readonly HashSet<int> renderedShips = new HashSet<int>();
        private readonly HashSet<long> renderedCampTroops = new HashSet<long>();
        private readonly HashSet<int> renderedWildlife = new HashSet<int>();
        private readonly HashSet<int> renderedNativeGuards = new HashSet<int>();
        private readonly HashSet<Position> renderedItemBags = new HashSet<Position>();

        /// <summary>Report an actually submitted neutral animal body, never an atlas request.</summary>
        internal bool HasWildlifeBody(int id) => renderedWildlife.Contains(id);
        internal bool HasNativeGuardBody(int id) => renderedNativeGuards.Contains(id);

        /// <summary>Combine the camp and its local stable identity without overlapping other camps.</summary>
        internal static long CampTroopKey(int camp, int id) => ((long)camp << 32) | (uint)id;

        /// <summary>Suppress the fallback label only after an original body has been submitted.</summary>
        internal bool HasCampTroopBody(int camp, int id) => renderedCampTroops.Contains(CampTroopKey(camp,id));

        /// <summary>Choose observed movement, then a recent strike, otherwise idle; never schedule damage.</summary>
        internal static int CampTroopPose(TeutonTroopState troop, int tick, int attackDuration)
        {
            if (troop.LastMoveTick >= 0 && troop.LastMoveTick == tick) return 1;
            if (troop.LastStrikeTick >= 0 && troop.LastStrikeTick <= tick &&
                (long)(tick-troop.LastStrikeTick)*1000/Match.TicksPerSecond < attackDuration) return 2;
            return 0;
        }
        internal bool HasSiegeStoneArt { get; private set; }
        internal int VisibleArrowCount { get; private set; }
        internal int VisibleWorldEffectCount { get; private set; }
        internal int VisibleMistCount { get; private set; }
        internal int VisibleDamagePreviewCount { get; private set; }
        internal int VisibleSiegeLayerCount { get; private set; }
        internal int VisibleWaterStepsCount { get; private set; }
        private const int WaterStepLifetime = 800 * Match.TicksPerSecond / 1000;
        private const int WaterStepInterval = 400 * Match.TicksPerSecond / 1000;
        private const int WaterStepCapacity = 512;
        private readonly WaterStep[] waterSteps = new WaterStep[WaterStepCapacity];
        private int waterStepCount;
        private struct WaterStep
        {
            internal Position Position;
            internal Vector3 Facing;
            internal int Tick;
        }

        /// <summary>Only suppress the fallback hull once a real body has been submitted in this frame.</summary>
        internal bool HasShipBody(int id) => renderedShips.Contains(id);
        private readonly BodyBatch fallback;
        private readonly BodyBatch[] batches = new BodyBatch[LocalClassicUnitPack.ClassCount * 4];
        private readonly BodyBatch[] shadowBatches = new BodyBatch[LocalClassicUnitPack.ClassCount * 4];
        private readonly byte[] reflectionCompatibility = new byte[8];

        private struct History
        {
            public Position Position, PreviousPosition;
            public bool Interpolatable;
            public Vector3 Facing;
            public int Tick, StartTick, Cooldown, ClassIndex, Faction, FallbackClass, LastWaterStepProbeTick;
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
        internal long DroppedCorpseAdmissions { get; private set; }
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
            try
            {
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
            catch
            {
                try { Dispose(); }
                catch (Exception cleanupError) { Debug.LogWarning("Renderer initialization cleanup failed: " + cleanupError.Message); }
                throw;
            }
        }

        /// <summary>Observe stable identities on simulation ticks, resetting stale histories after leaving visibility.</summary>
        private History Observe(Match match, UnitState unit, bool waterPreview)
        {
            bool exists = history.TryGetValue(unit.Id, out History h);
            if (exists && h.Tick == match.Tick) return h;
            long gap = (long)match.Tick - h.Tick;
            exists = exists && gap > 0 && gap <= 5;
            bool travelled = exists && ObservedTravel(h.Position, unit.Position, match.GetUnitSpec(unit).Speed, gap);
            // A teleport or a holder transition is not evidence of walking. Reset the sampled
            // timeline and position together; never interpolate across an unobserved discontinuity.
            if (exists && !unit.Position.Equals(h.Position) && !travelled) exists = false;
            h.PreviousPosition = exists ? h.Position : unit.Position;
            h.Interpolatable = travelled && gap == 1;
            Vector3 delta = travelled ? new Vector3(unit.Position.X-h.Position.X,0,unit.Position.Z-h.Position.Z) : Vector3.zero;
            if (!exists) h.LastWaterStepProbeTick = match.Tick - (unit.Id & 7);
            // Presentation-only: never create ripples for hidden or newly observed units.
            if (waterPreview && h.Interpolatable &&
                WaterStepDue(match.Tick,h.LastWaterStepProbeTick) && match.NativePlan != null &&
                !Match.IsWaterUnit(unit.ClassId) && !Match.IsFlyingAnimal(unit.ClassId) &&
                unit.ClassId != ClassicUnitClass.Wagon)
            {
                // Throttle dry-ground probes as well as successful emissions.
                h.LastWaterStepProbeTick = match.Tick;
                if (waterStepCount < WaterStepCapacity &&
                    TryWaterStepPoint(match.NativePlan.Assembly,unit.Position,out Position wetPoint) &&
                    (match.Fog == null || match.Fog.At(0,wetPoint) == FogState.Visible))
                    waterSteps[waterStepCount++] = new WaterStep { Position=wetPoint,Facing=delta,Tick=match.Tick };
            }
            ClassicSpritePose pose = delta.sqrMagnitude > 0 ? ClassicSpritePose.Walk : ClassicSpritePose.Idle;
            if (unit.ClassId == ClassicUnitClass.Legacy ? unit.Cooldown > 0 : unit.AttackWindup > 0 || (unit.Cooldown > 0 && delta.sqrMagnitude == 0))
            {
                pose = ClassicSpritePose.Attack;
                int targetId = unit.AttackWindup > 0 ? unit.PendingAttackTarget :
                    unit.TrainingPartnerId >= 0 ? unit.TrainingPartnerId : unit.TargetId;
                if (match.TryGetUnit(targetId, out UnitState target)
                    && target.Alive && match.CanSeeUnit(0,target))
                    delta = new Vector3(target.Position.X-unit.Position.X,0,target.Position.Z-unit.Position.Z);
            }
            bool structureAttack = match.TryGetStructureAttackVisual(0,unit.Id,out int structureStart,out Position structureTarget);
            if (!structureAttack) structureAttack=match.TryGetNeutralAttackVisual(0,unit.Id,out structureStart,out structureTarget);
            if (structureAttack)
            {
                pose = ClassicSpritePose.Attack;
                delta = new Vector3(structureTarget.X-unit.Position.X,0,structureTarget.Z-unit.Position.Z);
            }
            bool newLegacyAttack = pose == ClassicSpritePose.Attack && unit.ClassId == ClassicUnitClass.Legacy &&
                unit.Cooldown > h.Cooldown;
            if (structureAttack) h.StartTick = structureStart;
            else if (pose == ClassicSpritePose.Attack && unit.ClassId != ClassicUnitClass.Legacy)
                h.StartTick = match.Tick - AttackElapsedTicks(unit);
            else if (!exists || pose != h.Pose || newLegacyAttack) h.StartTick = match.Tick;
            if (delta.sqrMagnitude > 0)
                h.Facing = exists && pose == ClassicSpritePose.Walk && h.Pose == ClassicSpritePose.Walk
                    ? StabilizeWalkFacing(h.Facing, delta) : delta;
            else if (!exists)
                h.Facing = match.TryGetNativeInitialFacing(unit.Id,out var direction)
                    ? new Vector3(direction.X,0,direction.Z) : Vector3.zero;
            h.Position = unit.Position; h.Tick = match.Tick; h.Pose = pose; h.Cooldown = unit.Cooldown;
            h.ClassIndex = ResolveVisualClass(match,unit);
            h.Faction = unit.Faction;
            history[unit.Id] = h;
            return h;
        }

        /// <summary>Recognize bounded displacement between observations, not a teleport or a stale visibility gap.
        /// The two-times-spec allowance is a presentation guard, not a gameplay speed limit.</summary>
        internal static bool ObservedTravel(Position previous, Position current, int speed, long gap)
        {
            if (gap <= 0 || gap > 5 || speed <= 0 || previous.Equals(current)) return false;
            double dx = (double)current.X - previous.X, dz = (double)current.Z - previous.Z;
            double bound = 2.0 * speed * gap;
            return dx * dx + dz * dz <= bound * bound;
        }

        /// <summary>Filter small walking-direction fluctuations without delaying deliberate reversals.
        /// This is presentation only; attack facing remains immediate.</summary>
        internal static Vector3 StabilizeWalkFacing(Vector3 previous, Vector3 movement)
        {
            if (previous.sqrMagnitude == 0 || movement.sqrMagnitude == 0) return movement;
            Vector3 from = previous.normalized, to = movement.normalized;
            // Do not smooth large turns, including a deliberate reversal.
            if (Vector3.Dot(from, to) <= .5f) return movement;
            return (from * .5f + to * .5f).normalized;
        }

        /// <summary>Recover the current attack animation phase from the simulation countdown,
        /// including attacks whose first render frames were skipped. Structure orders use their own start tick.</summary>
        internal static int AttackElapsedTicks(UnitState unit)
        {
            if (unit.AttackWindup > 0)
                return Math.Max(0, ClassicCombat.ActionFor(unit.ClassId) - unit.AttackWindup);
            int period = ClassicCombat.PeriodFor(unit.ClassId);
            return period - Mathf.Clamp(unit.Cooldown,0,period);
        }

        /// <summary>Resolve the source identity once per observation, preserving authored civilian variants.</summary>
        private static int ResolveVisualClass(Match match, UnitState unit)
        {
            match.TryGetNativeUnitVisualClass(unit.Id,out string sourceClass);
            return LocalClassicUnitPack.AuthoredClassIndex(unit.ClassId,
                match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,unit.Id,sourceClass);
        }

        /// <summary>Interpolate consecutive observed positions without extrapolating or mutating the match.</summary>
        internal static Position InterpolatePosition(Position previous, Position current, float alpha)
        {
            alpha = float.IsNaN(alpha) ? 1f : Mathf.Clamp01(alpha);
            return new Position(Mathf.RoundToInt(Mathf.Lerp(previous.X, current.X, alpha)),
                Mathf.RoundToInt(Mathf.Lerp(previous.Z, current.Z, alpha)));
        }

        /// <summary>Project cached world movement into the current camera plane, preserving all twelve directions.</summary>
        private float Heading(Vector3 facing)
        {
            if (facing.sqrMagnitude == 0) return 180f;
            return Mathf.Atan2(Vector3.Dot(facing,cameraRight),
                Vector3.Dot(facing,cameraUp)) * Mathf.Rad2Deg;
        }

        /// <summary>Wait for the authored death clip, or use its base hero only if the optional clip is unavailable.</summary>
        private LocalClassicUnitPack.Clip ResolveDeathClip(ref History h)
        {
            var clip = local.Get(h.ClassIndex,3);
            if (clip != null || local.IsPending(h.ClassIndex,3) || h.FallbackClass < 0) return clip;
            h.ClassIndex = h.FallbackClass;
            h.FallbackClass = -1;
            return local.Get(h.ClassIndex,3);
        }

        /// <summary>Remove expired entries before admitting new casualties, including after a strategic view.</summary>
        private void PruneCorpses(Match match)
        {
            for (int i=corpses.Count-1;i>=0;i--)
            {
                var corpse = corpses[i];
                int elapsed = match.Tick-corpse.StartTick;
                int duration = corpse.Clip?.Data.duration ?? Match.UnitCasualtyRetentionTicks*1000/Match.TicksPerSecond;
                if (elapsed >= 0 && LocalClassicUnitPack.EffectAlive(elapsed,duration)) continue;
                int last = corpses.Count-1;
                corpses[i] = corpses[last];
                corpses.RemoveAt(last);
            }
        }

        /// <summary>Consume authoritative field-death events, retaining historical facing only as a visual hint.</summary>
        private void ObserveRetirements(Match match)
        {
            if (lastObservedTick == match.Tick) return;
            lastObservedTick = match.Tick;
            PruneCorpses(match);
            if (local != null)
            {
                match.CopyObservedUnitCasualtyVisuals(lastCasualtyTick,casualtyEvents);
                lastCasualtyTick = match.Tick;
                foreach (var casualty in casualtyEvents)
                {
                    UnitState unit = casualty.Unit;
                    if (!history.TryGetValue(unit.Id,out History h) || casualty.DeathTick-h.Tick > 5)
                    {
                        h = default;
                        if (match.TryGetNativeInitialFacing(unit.Id,out var direction))
                            h.Facing = new Vector3(direction.X,0,direction.Z);
                    }
                    h.Position = unit.Position; h.Faction = unit.Faction;
                    h.ClassIndex = LocalClassicUnitPack.AuthoredClassIndex(unit.ClassId,
                        match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,unit.Id,casualty.SourceClass);
                    h.FallbackClass = LocalClassicUnitPack.IsHeroVariant(h.ClassIndex)
                        ? LocalClassicUnitPack.ClassIndex(unit.ClassId,match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,unit.Id)
                        : -1;
                    bool visible = match.Fog == null || match.Fog.At(0,unit.Position) == FogState.Visible;
                    // Retain already observed deaths while obscured, but do not load their art until visible again.
                    var clip = visible ? ResolveDeathClip(ref h) : null;
                    if (visible && clip == null && !local.IsPending(h.ClassIndex,3)) continue;
                    if (clip != null && !LocalClassicUnitPack.EffectAlive(match.Tick-casualty.DeathTick,clip.Data.duration)) continue;
                    if (corpses.Count >= MaxCorpses) { DroppedCorpseAdmissions++; continue; }
                    corpses.Add(new Corpse { Last = h, StartTick = casualty.DeathTick, Clip = clip });
                }
            }
            if (match.Tick-lastPruneTick < 60 && history.Count <= match.UnitCount) return;
            lastPruneTick = match.Tick;
            retired.Clear();
            foreach (var pair in history)
                if (!match.TryGetUnit(pair.Key,out UnitState u) || !u.Alive || match.Tick-pair.Value.Tick > 60)
                    retired.Add(pair.Key);
            foreach (int id in retired) history.Remove(id);
        }

        /// <summary>Request the static port clip even when tactical unit rendering is suspended.</summary>
        internal LocalClassicUnitPack.Clip OverviewPort(Match match, int owner)
        {
            bool roman = owner >= 0 && match.NationOf(owner) == Civilization.Roman;
            return local?.Get(LocalClassicUnitPack.StructureIndex(ClassicStructureKind.Shipyard,roman,match.Environment.Season),0);
        }

        /// <summary>Draw visible living units and recent local deaths; strategic presentation remains separate.</summary>
        internal void Render(Match match, HashSet<int> selected, Camera camera, ChunkTerrainRenderer chunks, bool strategic, float depthScale = 1f, bool layeredServices = false, bool reducedEffects = false, bool combatEffectPreview = false, bool environmentMotionPreview = false, float movementAlpha = 1f)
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
            catapultPickCards.Clear(); unitPickCards.Clear(); ruinPickCards.Clear();
            renderedShips.Clear(); renderedCampTroops.Clear(); renderedWildlife.Clear(); renderedNativeGuards.Clear(); HasSiegeStoneArt = false;
            VisibleArrowCount = VisibleWorldEffectCount = VisibleMistCount = VisibleDamagePreviewCount = VisibleSiegeLayerCount = VisibleWaterStepsCount = 0;
            // Do not allocate presentation history in headless matches or if the optional art is absent.
            var arrow = !strategic && local?.HasArrowArt == true ? local.Get(LocalClassicUnitPack.Arrow1Index,0) : null;
            var fireArrow = !strategic && local?.HasFireArrowArt == true ? local.Get(LocalClassicUnitPack.FireArrowIndex,0) : null;
            var arrow2 = !strategic && local?.HasArrowArt == true ? local.Get(LocalClassicUnitPack.Arrow1Index+1,0) : null;
            var arrow3 = !strategic && local?.HasArrowArt == true ? local.Get(LocalClassicUnitPack.Arrow1Index+2,0) : null;
            match.SetArrowPresentation(!strategic && local != null &&
                (arrow != null || arrow2 != null || arrow3 != null || fireArrow != null ||
                 local.IsPending(LocalClassicUnitPack.Arrow1Index,0) || local.IsPending(LocalClassicUnitPack.Arrow1Index+1,0) ||
                 local.IsPending(LocalClassicUnitPack.Arrow1Index+2,0) || local.IsPending(LocalClassicUnitPack.FireArrowIndex,0)));
            match.SetWorldEffectPresentation(!strategic && (local?.HasWorldEffectArt == true || combatEffectPreview && !reducedEffects && local?.HasCatapultDestroyArt == true));
            match.SetUnitCasualtyPresentation(local != null);
            bool waterPreview = environmentMotionPreview && !reducedEffects && !strategic && local?.HasWorldEffectArt == true;
            if (!waterPreview) waterStepCount = 0;
            else PruneWaterSteps(match.Tick);
            if (strategic)
            {
                history.Clear(); lastObservedTick = -1;
                return;
            }
            ObserveRetirements(match);
            for (int i=0;i<match.UnitCount;i++)
            {
                UnitState unit=match.UnitAt(i);
                if (!unit.Alive || !chunks.IsVisible(unit.Position) || !match.CanSeeUnit(0,unit)) continue;
                bool ship = Match.IsWaterUnit(unit.ClassId), animal = Match.IsWildlife(unit.ClassId);
                if ((ship || animal) && local == null) continue;
                History h=Observe(match,unit,waterPreview);
                float size=unit.Kind==UnitKind.Cavalry ? 2.8f : unit.Kind==UnitKind.Hero ? 2.5f : 2.15f;
                Position visualPosition = h.Interpolatable
                    ? InterpolatePosition(h.PreviousPosition, unit.Position, movementAlpha) : unit.Position;
                if (!visualPosition.Equals(unit.Position) &&
                    (!chunks.IsVisible(visualPosition) || match.Fog != null && match.Fog.At(0,visualPosition) != FogState.Visible))
                    visualPosition = unit.Position;
                Vector3 foot=new Vector3(visualPosition.X/1000f,chunks.GroundHeight(visualPosition)+.06f,visualPosition.Z/1000f);
                float heading = Heading(h.Facing);
                Color tint=ClassicPlayerColors.At(match,unit.Faction);
                bool isSelected = selected.Contains(unit.Id);
                var color = new Vector4(tint.r,tint.g,tint.b,isSelected?1:0);
                int pose = LocalClassicUnitPack.AvailablePose(h.ClassIndex,(int)h.Pose);
                if (ship || Match.IsFlyingAnimal(unit.ClassId)) foot.y = chunks.SurfaceHeight(visualPosition) + (Match.IsFlyingAnimal(unit.ClassId) ? 2f : .12f);
                int renderClass = h.ClassIndex;
                int elapsed = pose == 0 && h.Pose != ClassicSpritePose.Idle ? match.Tick : match.Tick-h.StartTick;
                LocalClassicUnitPack.Clip clip = null;
                if (local != null && (unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest) &&
                    match.TryGetMageVisualAction(0,unit.Id,out bool teaching,out int actionElapsed,out Position target))
                {
                    int actionClass = LocalClassicUnitPack.MageActionStart +
                        (unit.ClassId == ClassicUnitClass.RPriest ? 2 : 0) + (teaching ? 1 : 0);
                    clip = local.Get(actionClass,0);
                    if (local.HasWorldEffectArt)
                        local.Get(LocalClassicUnitPack.EffectIndex(teaching ? ClassicWorldEffectKind.Teach : ClassicWorldEffectKind.Heal),0);
                    if (clip != null)
                    {
                        renderClass = actionClass; pose = 0; elapsed = actionElapsed;
                        var direction = new Vector3(target.X-unit.Position.X,0,target.Z-unit.Position.Z);
                        if (direction.sqrMagnitude > 0) heading = Heading(direction);
                    }
                }
                if (clip == null && local != null && (unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest) &&
                    match.TryGetRitualVisualAction(0,unit.Id,out int ritualElapsed,out Position ritualTarget))
                {
                    int actionClass = unit.ClassId == ClassicUnitClass.RPriest ? LocalClassicUnitPack.PriestRitualIndex : LocalClassicUnitPack.DruidRitualIndex;
                    clip = local.Get(actionClass,0);
                    if (clip != null)
                    {
                        renderClass = actionClass; pose = 0; elapsed = ritualElapsed;
                        var direction = new Vector3(ritualTarget.X-unit.Position.X,0,ritualTarget.Z-unit.Position.Z);
                        if (direction.sqrMagnitude > 0) heading = Heading(direction);
                    }
                }
                if (clip == null && local != null && unit.ClassId == ClassicUnitClass.GVikingLord && h.Pose == ClassicSpritePose.Idle &&
                    match.TryGetCaptureVisualAction(0,unit.Id,out Position captureTarget))
                {
                    clip = local.Get(LocalClassicUnitPack.VikingTauntIndex,0);
                    if (clip != null)
                    {
                        renderClass = LocalClassicUnitPack.VikingTauntIndex; pose = 0; elapsed = match.Tick%Match.LoyaltyInterval;
                        var direction = new Vector3(captureTarget.X-unit.Position.X,0,captureTarget.Z-unit.Position.Z);
                        if (direction.sqrMagnitude > 0) heading = Heading(direction);
                    }
                }
                if (clip == null) clip = local?.Get(h.ClassIndex,pose);
                if (clip == null && LocalClassicUnitPack.IsHeroVariant(h.ClassIndex))
                {
                    // Older local packs and an exhausted variant budget retain the original base hero art.
                    renderClass = LocalClassicUnitPack.ClassIndex(unit.ClassId,
                        match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,unit.Id);
                    clip = local?.Get(renderClass,pose);
                }
                // Keep native identity while movement/attack art streams, instead of flashing a generic body.
                if (clip == null && pose != 0)
                {
                    pose = 0;
                    elapsed = match.Tick;
                    renderClass = h.ClassIndex;
                    clip = local?.Get(renderClass,pose);
                    if (clip == null && LocalClassicUnitPack.IsHeroVariant(renderClass))
                    {
                        renderClass = LocalClassicUnitPack.ClassIndex(unit.ClassId,
                            match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,unit.Id);
                        clip = local?.Get(renderClass,pose);
                    }
                }
                if (clip == null && (ship || animal)) continue;
                bool hasOriginalShadow = false;
                if (clip != null)
                {
                    hasOriginalShadow = DrawLocal(clip,renderClass,pose,elapsed,heading,foot,color,camera,
                        Match.IsFlyingAnimal(unit.ClassId) ? SupplementalFoot(chunks,visualPosition,.06f) : (Vector3?)null,
                        unitId:unit.Id);
                    LocalVisibleCount++;
                    if (ship) renderedShips.Add(unit.Id);
                }
                else
                {
                    int dir = Mathf.RoundToInt(heading / 45f) & 7;
                    Vector4 frame = ClassicSpriteAnimation.Frame(unit.ClassId == ClassicUnitClass.Wagon ? UnitKind.Cavalry : unit.Kind,
                        match.NationOf(unit.Faction) == Civilization.Roman ? 1 : 0,dir,ClassicSpriteAnimation.Pose(h.Pose,match.Tick-h.StartTick));
                    var matrix = Matrix4x4.TRS(foot,cameraRotation,Vector3.one*size);
                    unitPickCards[unit.Id]=matrix;
                    AddBody(fallback,matrix,frame,color,camera);
                }
                if (ship ? isSelected : !hasOriginalShadow || isSelected)
                {
                    Vector3 shadowOrigin = Match.IsFlyingAnimal(unit.ClassId) ? SupplementalFoot(chunks,visualPosition,.06f) : foot;
                    shadows[shadowCount]=Matrix4x4.TRS(shadowOrigin + Vector3.up*.015f - Vector3.forward*(size*.48f*.375f),
                        Quaternion.Euler(90,0,0),new Vector3(size*.67f,size*.48f,1));
                    shadowTints[shadowCount] = new Vector4(hasOriginalShadow || ship ? 0 : 1,0,0,color.w);
                    shadowCount++;
                    if (shadowCount == Capacity) FlushShadows(camera);
                }
                VisibleCount++;
            }

            DrawSupplementalWorld(match,camera,chunks,layeredServices,combatEffectPreview && !reducedEffects,movementAlpha);
            DrawCampTroops(match,camera,chunks);
            DrawNativeGuards(match,camera,chunks);
            DrawCampCasualties(match,camera,chunks);
            if (arrow != null || arrow2 != null || arrow3 != null || fireArrow != null)
                DrawArrows(match,camera,chunks,arrow,arrow2,arrow3,fireArrow,movementAlpha);
            DrawWorldEffects(match,camera,chunks,combatEffectPreview && !reducedEffects);
            if (combatEffectPreview && !reducedEffects) DrawDamagePreview(match,camera,chunks);
            DrawMist(match,camera,chunks,reducedEffects);
            DrawGroundItemBags(match,camera,chunks);
            if (waterPreview) DrawWaterSteps(match,camera,chunks);

            // Do not infer death for hidden units; only draw while the last location remains visible.
            for (int i = corpses.Count - 1; i >= 0; i--)
            {
                Corpse corpse = corpses[i];
                int elapsed = match.Tick - corpse.StartTick;
                bool visible = match.Fog == null || match.Fog.At(0,corpse.Last.Position) == FogState.Visible;
                if (corpse.Clip == null && visible)
                {
                    corpse.Clip = ResolveDeathClip(ref corpse.Last);
                    corpses[i] = corpse;
                    if (corpse.Clip == null && local.IsPending(corpse.Last.ClassIndex,3) &&
                        elapsed < Match.UnitCasualtyRetentionTicks) continue;
                }
                if (!visible) continue;
                if (corpse.Clip == null || !LocalClassicUnitPack.EffectAlive(elapsed,corpse.Clip.Data.duration))
                {
                    int last = corpses.Count - 1;
                    corpses[i] = corpses[last]; corpses.RemoveAt(last);
                    continue;
                }
                Position pos = corpse.Last.Position;
                if (!chunks.IsVisible(pos)) continue;
                Vector3 foot = new Vector3(pos.X/1000f,chunks.GroundHeight(pos)+.06f,pos.Z/1000f);
                if (corpse.Last.ClassIndex == 23 || corpse.Last.ClassIndex == 24) foot.y = chunks.SurfaceHeight(pos)+.12f;
                Color tint = ClassicPlayerColors.At(match,corpse.Last.Faction);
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
            float heading, Vector3 foot, Vector4 color, Camera camera, Vector3? shadowFoot = null, int catapultId = -1, int unitId = -1)
        {
            int index = clip.Sample(elapsed,heading,LocalClassicUnitPack.LoopsWhileActive(classIndex,pose));
            if (classIndex == 23 || classIndex == 24)
            {
                int reflectionIndex = classIndex == 23 ? LocalClassicUnitPack.ShipLReflectionIndex : LocalClassicUnitPack.ShipSReflectionIndex;
                var reflection = local.Get(reflectionIndex,pose);
                if (reflection != null)
                {
                    int slot = (classIndex-23)*4 + pose;
                    if (reflectionCompatibility[slot] == 0)
                        reflectionCompatibility[slot] = LocalClassicUnitPack.CompatibleTimeline(clip.Data,reflection.Data) ? (byte)1 : (byte)2;
                    if (reflectionCompatibility[slot] == 1)
                        SubmitLocalBody(reflection,reflectionIndex,pose,index,foot,color,camera);
                }
            }
            return DrawLocalFrame(clip,classIndex,pose,index,foot,color,camera,shadowFoot,catapultId,unitId);
        }

        /// <summary>Submit a known frame without inventing time for construction progress.</summary>
        private bool DrawLocalFrame(LocalClassicUnitPack.Clip clip, int classIndex, int pose, int index,
            Vector3 foot, Vector4 color, Camera camera, Vector3? shadowFoot = null, int catapultId = -1, int unitId = -1)
        {
            int slot = classIndex * 4 + pose;
            Matrix4x4 matrix=SubmitLocalBody(clip,classIndex,pose,index,foot,color,camera);
            if (unitId>=0) unitPickCards[unitId]=matrix;
            if (catapultId>=0) catapultPickCards.Add((catapultId,matrix));
            if (cameraForward.y >= -.05f) return false;
            var atlas = originalShadows?.Unit(classIndex,pose,clip);
            if (atlas == null) return false;
            LocalShadowCount++;
            BodyBatch shadowBatch = shadowBatches[slot];
            if (shadowBatch == null) shadowBatches[slot] = shadowBatch = new BodyBatch(atlas.Material);
            AddBody(shadowBatch,LocalClassicShadowPack.GroundMatrix(atlas.Data.entries[index],
                (shadowFoot ?? foot) - Vector3.up*.035f,shadowRight,shadowUp,atlas.Data.pixelsPerWorldUnit / VisualScale),atlas.Frames[index],Vector4.zero,camera);
            return true;
        }

        /// <summary>Return the visible body card bounds, excluding shadows and reflections.
        /// Projection uses the same interpolated position and cropped frame as rendering.</summary>
        internal bool TryUnitScreenBounds(int id, Camera camera,out Rect rect)
        {
            rect=default;
            if (!unitPickCards.TryGetValue(id,out Matrix4x4 matrix)) return false;
            Vector3 a=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(-.5f,-.125f,0)));
            Vector3 b=camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(.5f,.875f,0)));
            if (a.z<=0 || b.z<=0) return false;
            rect=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
            return rect.width>0 && rect.height>0;
        }

        /// <summary>Hit the currently rendered construction tent, turning or completed artillery body.</summary>
        internal int PickCatapult(Match match, Camera camera, Vector2 screen)
        {
            int result = -1; float best = float.PositiveInfinity;
            foreach (var card in catapultPickCards)
                if (match.CanSeeStructure(0,card.id) && match.StructureAt(card.id).Alive &&
                    ClassicSettlementRenderer.HitBuildingCard(camera,card.matrix,screen,out float depth) && depth < best)
                { result=card.id; best=depth; }
            return result;
        }

        /// <summary>Pick the currently rendered interactive ruin card, not decorative ruins.</summary>
        internal bool HitRuin(int id,Camera camera,Vector2 point) =>
            ruinPickCards.TryGetValue(id,out var card) &&
            ClassicSettlementRenderer.HitBuildingCard(camera,card.matrix,point,card.mask,card.frame,out _);

        internal bool HasRuinCard(int id) => ruinPickCards.ContainsKey(id);

        internal bool HasCatapultCard(int id)
        {
            foreach (var card in catapultPickCards) if (card.id==id) return true;
            return false;
        }

        /// <summary>Submit a body-only layer; reflections and command feedback never acquire a second shadow.</summary>
        private Matrix4x4 SubmitLocalBody(LocalClassicUnitPack.Clip clip,int classIndex,int pose,int index,
            Vector3 foot,Vector4 color,Camera camera)
        {
            int slot = classIndex * 4 + pose;
            BodyBatch batch = batches[slot];
            if (batch == null) batches[slot] = batch = new BodyBatch(clip.Material);
            Matrix4x4 matrix=clip.Data.entries[index].Matrix(foot,cameraRight,cameraUp,cameraForward,cameraRotation,
                clip.Data.pixelsPerWorldUnit / VisualScale);
            AddBody(batch,matrix,clip.Frames[index],color,camera);
            return matrix;
        }

        /// <summary>Render bounded neutral wildlife, independently owned services, ruins and siege engines.</summary>
        private void DrawSupplementalWorld(Match match, Camera camera, ChunkTerrainRenderer chunks, bool layeredServices, bool combatEffectPreview, float movementAlpha)
        {
            if (local == null || (!local.HasSupplement && !local.HasFidelity)) return;
            var neutral = new Vector4(1,1,1,0);
            for (int i = 0; i < match.WildlifeCount; i++)
            {
                var animal = match.WildlifeAt(i);
                if (!animal.Neutral || !chunks.IsVisible(animal.Position) || match.Fog != null && match.Fog.At(0,animal.Position) != FogState.Visible) continue;
                int index = LocalClassicUnitPack.ClassIndex(animal.ClassId,0);
                int pose = animal.Wandering ? 1 : 0;
                int elapsed = match.Tick;
                if (animal.ClassId == ClassicUnitClass.Wolf && !animal.Wandering && animal.NextHuntStrike > 0)
                {
                    int strikeTick = animal.NextHuntStrike-ClassicCombat.PeriodFor(animal.ClassId);
                    var attack = local.Get(index,2);
                    if (attack != null && strikeTick >= 0 && strikeTick <= match.Tick &&
                        (long)(match.Tick-strikeTick)*1000/Match.TicksPerSecond < attack.Data.duration)
                    { pose = 2; elapsed = match.Tick-strikeTick; }
                }
                var clip = local.Get(index,pose);
                if (clip == null && pose != 0) { pose = 0; elapsed = match.Tick; clip = local.Get(index,0); }
                if (clip == null) continue;
                var foot = SupplementalFoot(chunks,animal.Position,Match.IsFlyingAnimal(animal.ClassId) ? 2f : .06f);
                float heading = Heading(new Vector3(animal.Facing.X,0,animal.Facing.Z));
                DrawLocal(clip,index,pose,elapsed,heading,foot,neutral,camera,
                    Match.IsFlyingAnimal(animal.ClassId) ? SupplementalFoot(chunks,animal.Position,.06f) : (Vector3?)null);
                renderedWildlife.Add(animal.Id);
            }
            for (int i = 0; i < match.StructureCount; i++)
            {
                var structure = match.StructureAt(i);
                if (layeredServices && (uint)structure.Kind < ClassicResearch.ServiceCount) continue;
                if (!structure.Alive || !match.CanSeeStructure(0,i) || !chunks.IsVisible(structure.Position)) continue;
                int owner = match.StructureOwner(i);
                int founder = structure.Kind == ClassicStructureKind.Shipyard ? structure.Owner : structure.Site >= 0 ? match.SettlementAt(structure.Site).HomeFaction : owner;
                bool roman = founder >= 0 && match.NationOf(founder) == Civilization.Roman;
                // Match the settlement renderer's stable founding nation when a neutral site has no founding player.
                if (founder < 0 && structure.Site >= 0) roman = ClassicSettlementRenderer.FoundingNation(match.SettlementAt(structure.Site).Id,-1) == 1;
                int index = LocalClassicUnitPack.StructureIndex(structure.Kind,roman,match.Environment.Season);
                if (index < 0) continue;
                Color tint = ClassicPlayerColors.At(match,owner);
                var color = new Vector4(tint.r,tint.g,tint.b,0);
                Vector3 foot = SupplementalFoot(chunks,structure.Position,.08f);
                if (structure.Kind == ClassicStructureKind.Catapult)
                {
                    // Warm the short-lived destruction clip while its parent is still visible.
                    if (combatEffectPreview && local.HasCatapultDestroyArt)
                    {
                        var destruction = local.Get(LocalClassicUnitPack.CatapultDestroyIndex,0);
                        if (destruction != null) originalShadows?.Unit(LocalClassicUnitPack.CatapultDestroyIndex,0,destruction);
                    }
                    if (structure.Built)
                    {
                        local.Get(index,0);
                        var stoneArt = local.Get(LocalClassicUnitPack.SiegeStoneIndex,0);
                        if (stoneArt != null) originalShadows?.Unit(LocalClassicUnitPack.SiegeStoneIndex,0,stoneArt);
                        if (local.HasWorldEffectArt)
                            local.Get(LocalClassicUnitPack.EffectIndex(ClassicWorldEffectKind.SiegeExplosion),0);
                    }
                    Position facing = Match.CatapultDirectionVector(structure.CatapultFacing);
                    float heading = Heading(new Vector3(facing.X,0,facing.Z));
                    if (!structure.Built)
                    {
                        var build = local.Get(index,1);
                        if (build != null)
                        {
                            int row = ConstructionRow(structure.Health,structure.MaximumHealth,build.Data.rows);
                            DrawLocalFrame(build,index,1,row*build.Data.directions,foot,color,camera,catapultId:structure.Id);
                        }
                        continue;
                    }
                    if (Match.TryCatapultTurnPose(structure,match.Tick,out int from,out int to,out int turnElapsed))
                    {
                        Position fromVector = Match.CatapultDirectionVector(from), toVector = Match.CatapultDirectionVector(to);
                        float fromHeading = Heading(new Vector3(fromVector.X,0,fromVector.Z));
                        float toHeading = Heading(new Vector3(toVector.X,0,toVector.Z));
                        int fromColumn = LocalClassicUnitPack.Direction(fromHeading,8), toColumn = LocalClassicUnitPack.Direction(toHeading,8);
                        int delta = (toColumn-fromColumn+8)%8;
                        var turn = local.Get(LocalClassicUnitPack.CatapultTurnIndex,0);
                        if (turn != null && LocalClassicUnitPack.ValidCatapultTurnClip(turn.Data) && (delta == 1 || delta == 7))
                        {
                            // Source rotation columns end at the next idle column. Reverse playback starts there.
                            bool reverse = delta == 7;
                            int frame = LocalClassicUnitPack.CatapultTurnFrame(turn.Data,turnElapsed,reverse ? toHeading : fromHeading,reverse);
                            DrawLocalFrame(turn,LocalClassicUnitPack.CatapultTurnIndex,0,frame,foot,color,camera,catapultId:structure.Id);
                            continue;
                        }
                        heading = turnElapsed * 2 < Match.CatapultTurnStepTicks ? fromHeading : toHeading;
                    }
                    int elapsed = match.Tick-structure.AttackStartTick;
                    if (structure.AttackStartTick > 0 && elapsed >= 0)
                    {
                        var fire = local.Get(index,2);
                        if (fire != null && (long)elapsed*1000/Match.TicksPerSecond < fire.Data.duration)
                        { DrawLocal(fire,index,2,elapsed,heading,foot,color,camera,catapultId:structure.Id); continue; }
                    }
                    var idle = local.Get(index,0);
                    if (idle != null) DrawLocal(idle,index,0,0,heading,foot,color,camera,catapultId:structure.Id);
                    continue;
                }
                var body = local.Get(index,0);
                if (body != null) DrawLocal(body,index,0,0,180f,foot,color,camera);
            }
            for (int site=0;site<match.StonehengeCount;site++)
            {
                Position point=match.StonehengeAt(site);
                if (!match.CanSeeStonehenge(0,site) || !chunks.IsVisible(point)) continue;
                int stonehengeIndex = match.StonehengeSecondVariantAt(site) ? LocalClassicUnitPack.StonehengeSecondIndex : LocalClassicUnitPack.StonehengeIndex;
                var stonehenge = local.Get(stonehengeIndex,0);
                if (stonehenge != null) DrawLocal(stonehenge,stonehengeIndex,0,0,180f,
                    SupplementalFoot(chunks,point,.08f),neutral,camera);
            }
            if (match.SiegeProjectileCount > 0)
            {
                int stoneIndex = LocalClassicUnitPack.SiegeStoneIndex;
                var stone = local.Get(stoneIndex,0);
                HasSiegeStoneArt = stone != null;
                if (stone != null) for (int i = 0; i < match.SiegeProjectileCount; i++)
                {
                    var shot = match.SiegeProjectileAt(i);
                    float progress = SiegeProgress(shot,match.Tick,movementAlpha);
                    var ground = SiegeGround(shot,progress);
                    if (!chunks.IsVisible(ground) || match.Fog != null && match.Fog.At(0,ground) != FogState.Visible) continue;
                    Vector3 point = SupplementalFoot(chunks,ground,SiegeLift(progress));
                    DrawLocal(stone,stoneIndex,0,match.Tick-shot.LaunchTick,180f,point,neutral,camera,
                        SupplementalFoot(chunks,ground,.06f));
                }
            }
            int ruinIndex = match.NativePlan != null ? LocalClassicUnitPack.NativeRuinIndex : LocalClassicUnitPack.RuinIndex(match.Environment.Season);
            for (int i = 0; i < match.RuinCount; i++)
            {
                var ruin = match.RuinAt(i);
                if (!match.CanSeeRuin(0,i) || !chunks.IsVisible(ruin.Position)) continue;
                var clip = local.Get(ruinIndex,0);
                if (clip != null)
                {
                    Vector3 foot = SupplementalFoot(chunks,ruin.Position,.08f);
                    int frame = clip.Sample(0,180f,LocalClassicUnitPack.LoopsWhileActive(ruinIndex,0));
                    DrawLocalFrame(clip,ruinIndex,0,frame,foot,neutral,camera);
                    ruinPickCards[i] = (clip.Data.entries[frame].Matrix(foot,cameraRight,cameraUp,cameraForward,cameraRotation,
                        clip.Data.pixelsPerWorldUnit / VisualScale),clip.HitMask,clip.Frames[frame]);
                }
            }
        }

        /// <summary>Draw independent neutral guards with existing class atlases and fog filtering.</summary>
        private void DrawNativeGuards(Match match,Camera camera,ChunkTerrainRenderer chunks)
        {
            if (local==null) return;
            Color tint=ClassicPlayerColors.At(match,-1);
            var color=new Vector4(tint.r,tint.g,tint.b,0);
            for (int i=0;i<match.NativeGuardCount;i++)
            {
                var guard=match.NativeGuardAt(i);
                if (!chunks.IsVisible(guard.Position) || match.Fog!=null && match.Fog.At(0,guard.Position)!=FogState.Visible) continue;
                int index=LocalClassicUnitPack.ClassIndex(guard.ClassId,0);
                if (index<0) continue;
                int pose=guard.Alive ? 0 : 3, elapsed=guard.Alive ? match.Tick : match.Tick-guard.DeathTick;
                if (guard.Alive && guard.LastStrikeTick>=0)
                {
                    var attack=local.Get(index,2);
                    if (attack!=null && LocalClassicUnitPack.EffectAlive(match.Tick-guard.LastStrikeTick,attack.Data.duration))
                    { pose=2; elapsed=match.Tick-guard.LastStrikeTick; }
                }
                var clip=local.Get(index,pose);
                if (clip==null && guard.Alive) { pose=0; elapsed=match.Tick; clip=local.Get(index,0); }
                if (clip==null || !guard.Alive && !LocalClassicUnitPack.EffectAlive(elapsed,clip.Data.duration)) continue;
                DrawLocal(clip,index,pose,elapsed,Heading(new Vector3(guard.Facing.X,0,guard.Facing.Z)),
                    SupplementalFoot(chunks,guard.Position,.06f),color,camera);
                if (guard.Alive) renderedNativeGuards.Add(guard.SourceId);
                else VisibleCorpseCount++;
            }
        }

        /// <summary>Render visible independent Teutons using the original class-specific directional clips.</summary>
        private void DrawCampTroops(Match match, Camera camera, ChunkTerrainRenderer chunks)
        {
            if (local == null || !local.HasFidelity) return;
            for (int camp = 0; camp < match.TeutonCampCount; camp++)
            {
                var tent = match.TeutonCampAt(camp);
                for (int i = 0; i < match.TeutonTroopCount(camp); i++)
                {
                    var troop = match.TeutonTroopAt(camp,i);
                    if (!troop.Alive || !troop.Outside || !chunks.IsVisible(troop.Position) ||
                        (match.Fog != null && match.Fog.At(0,troop.Position) != FogState.Visible)) continue;
                    Color tint = ClassicPlayerColors.At(match,troop.Uprising ? -1 : tent.Owner);
                    var color = new Vector4(tint.r,tint.g,tint.b,0);
                    int index = LocalClassicUnitPack.ClassIndex(troop.ClassId,0);
                    if (index < 0) continue;
                    var attack = troop.LastStrikeTick >= 0 && troop.LastMoveTick != match.Tick
                        ? local.Get(index,2) : null;
                    int pose = CampTroopPose(troop,match.Tick,attack?.Data.duration ?? 0);
                    var clip = pose == 2 ? attack : local.Get(index,pose);
                    if (clip == null && pose != 0) { pose = 0; clip = local.Get(index,0); }
                    if (clip == null) continue;
                    int elapsed = pose == 2 ? match.Tick-troop.LastStrikeTick :
                        pose == 1 ? match.Tick-troop.MoveStartTick : match.Tick;
                    DrawLocal(clip,index,pose,elapsed,Heading(new Vector3(troop.Facing.X,0,troop.Facing.Z)),
                        SupplementalFoot(chunks,troop.Position,.06f),color,camera);
                    renderedCampTroops.Add(CampTroopKey(camp,troop.Id));
                }
            }
        }

        /// <summary>Draw original death clips from explicit events, even after roster removal or skipped render frames.</summary>
        private void DrawCampCasualties(Match match, Camera camera, ChunkTerrainRenderer chunks)
        {
            if (local == null || !local.HasFidelity) return;
            for (int i = 0; i < match.TeutonCasualtyCount; i++)
            {
                var casualty = match.TeutonCasualtyAt(i);
                if (!casualty.IsVisibleAtTick(match.Tick) || !chunks.IsVisible(casualty.Position) ||
                    (match.Fog != null && match.Fog.At(0,casualty.Position) != FogState.Visible)) continue;
                int index = LocalClassicUnitPack.ClassIndex(casualty.ClassId,0);
                if (index < 0) continue;
                var clip = local.Get(index,3);
                int elapsed = match.Tick-casualty.DeathTick;
                if (clip == null || (long)elapsed*1000 >= (long)clip.Data.duration*Match.TicksPerSecond) continue;
                Color tint = ClassicPlayerColors.At(match,casualty.Owner);
                DrawLocal(clip,index,3,elapsed,Heading(new Vector3(casualty.Facing.X,0,casualty.Facing.Z)),
                    SupplementalFoot(chunks,casualty.Position,.06f),new Vector4(tint.r,tint.g,tint.b,0),camera);
                VisibleCorpseCount++;
            }
        }

        /// <summary>Submit the original accepted-order effect; rejected or unavailable art uses the HUD pulse.</summary>
        internal bool DrawOrderFeedback(Vector3 point, float elapsedSeconds, Camera camera)
        {
            if (local == null || elapsedSeconds < 0f || elapsedSeconds >= .7f) return false;
            int index = LocalClassicUnitPack.FeedbackIndex;
            var clip = local.Get(index,0);
            if (clip == null) return false;
            int elapsed = Mathf.FloorToInt(elapsedSeconds * Match.TicksPerSecond);
            // Do not loop or hold the last frame for the remainder of the local feedback window.
            if (!LocalClassicUnitPack.EffectAlive(elapsed,clip.Data.duration)) return true;
            SubmitLocalBody(clip,index,0,clip.Sample(elapsed,180f,false),
                point+Vector3.up*.08f,new Vector4(1,1,1,0),camera);
            FlushBody(batches[index*4],camera);
            return true;
        }

        /// <summary>Interpolate the cosmetic trace without scheduling a hit or following a moved target.</summary>
        internal static Position ArrowGround(ClassicArrowVisual shot, float progress) => new Position(
            Mathf.RoundToInt(Mathf.Lerp(shot.Origin.X,shot.Target.X,Mathf.Clamp01(progress))),
            Mathf.RoundToInt(Mathf.Lerp(shot.Origin.Z,shot.Target.Z,Mathf.Clamp01(progress))));

        /// <summary>Choose an available ordinary variant without substituting an ordinary arrow for fire.</summary>
        internal static int AvailableArrowVariant(int requested,bool arrow1,bool arrow2,bool arrow3,bool fire)
        {
            if (requested == 3) return fire ? 3 : -1;
            if (requested < 0 || requested > 2) return -1;
            for (int i=0;i<3;i++)
            {
                int variant = (requested+i)%3;
                if (variant == 0 ? arrow1 : variant == 1 ? arrow2 : arrow3) return variant;
            }
            return -1;
        }

        /// <summary>Draw the original directional arrow clip and ground shadow for visible committed attacks.</summary>
        private void DrawArrows(Match match, Camera camera, ChunkTerrainRenderer chunks, LocalClassicUnitPack.Clip arrow, LocalClassicUnitPack.Clip arrow2, LocalClassicUnitPack.Clip arrow3, LocalClassicUnitPack.Clip fireArrow, float movementAlpha)
        {
            for (int i = 0; i < match.ArrowVisualCount; i++)
            {
                var shot = match.ArrowVisualAt(i);
                int variant = AvailableArrowVariant(Match.ArrowPresentationVariant(shot),
                    arrow != null,arrow2 != null,arrow3 != null,fireArrow != null);
                if (variant < 0) continue;
                var clip = variant == 3 ? fireArrow : variant == 2 ? arrow3 : variant == 1 ? arrow2 : arrow;
                int elapsed = match.Tick - shot.Tick;
                int duration = Match.ArrowPresentationTicks(shot.Kind);
                if (elapsed < 0 || elapsed >= duration) continue;
                var point = ArrowGround(shot,ProjectileProgress(elapsed,duration-1,movementAlpha));
                if (!chunks.IsVisible(point) || match.Fog != null && match.Fog.At(0,point) != FogState.Visible) continue;
                float heading = Heading(new Vector3(shot.Target.X-shot.Origin.X,0,shot.Target.Z-shot.Origin.Z));
                int frame = clip.Sample(elapsed,heading,false);
                var foot = SupplementalFoot(chunks,point,.08f);
                DrawLocalFrame(clip,LocalClassicUnitPack.Arrow1Index+variant,0,frame,foot,new Vector4(1,1,1,0),camera,foot);
                VisibleArrowCount++;
            }
        }

        /// <summary>Draw one closed source leather bag per visible loose-item position; chest graphics remain independent.</summary>
        private void DrawGroundItemBags(Match match,Camera camera,ChunkTerrainRenderer chunks)
        {
            renderedItemBags.Clear();
            if (match.GroundItemCount == 0 || local?.HasFidelity != true) return;
            var clip = local.Get(LocalClassicUnitPack.ItemBagIndex,0);
            if (clip == null) return;
            for (int i=0;i<match.GroundItemCount;i++)
            {
                var item = match.GroundItemAt(i);
                if (item.InNativeChest || !chunks.IsVisible(item.Position) || !match.CanSeeItem(0,item) || !renderedItemBags.Add(item.Position)) continue;
                DrawLocalFrame(clip,LocalClassicUnitPack.ItemBagIndex,0,0,SupplementalFoot(chunks,item.Position,.08f),new Vector4(1,1,1,0),camera);
            }
        }

        /// <summary>Render the source intro and looping cloud at visible active ritual centers.
        /// Reduced effects suppress this optional atmosphere; no gameplay or fog-of-war state is modified.</summary>
        private void DrawMist(Match match, Camera camera, ChunkTerrainRenderer chunks, bool reducedEffects)
        {
            if (local == null || reducedEffects) return;
            for (int i=0;i<match.ActiveRitualCount;i++)
            {
                if (!match.TryGetMistVisual(0,i,out Position center,out int elapsed) || !chunks.IsVisible(center)) continue;
                // Request both phases on the first visible ritual so streaming can prepare the loop early.
                var intro = local.Get(LocalClassicUnitPack.FogIntroIndex,0);
                var loop = local.Get(LocalClassicUnitPack.FogLoopIndex,0);
                int index = LocalClassicUnitPack.MistClipIndex(elapsed,out int phaseTicks);
                var clip = index == LocalClassicUnitPack.FogIntroIndex ? intro : loop;
                if (clip == null || !LocalClassicUnitPack.ValidMistClip(clip.Data)) continue;
                int frame = clip.Sample(phaseTicks,180f,false);
                DrawLocalFrame(clip,index,0,frame,SupplementalFoot(chunks,center,.10f),new Vector4(1,1,1,0),camera);
                VisibleMistCount++;
            }
        }

        /// <summary>Use shallow water at the foot or one 250mm native navigation cell away.
        /// The neighbor rule is visual shoreline feedback, not a navigation or wading rule.</summary>
        private static bool TryWaterStepPoint(NativeWorldAssembly assembly,Position origin,out Position point)
        {
            for (int i=0;i<5;i++)
            {
                Position candidate=new Position(origin.X+(i==1?250:i==2?-250:0),
                    origin.Z+(i==3?250:i==4?-250:0));
                if (!assembly.World.Contains(candidate) || assembly.Sample(NativeGridLayer.Terrain,candidate)!=12) continue;
                point=candidate;
                return true;
            }
            point=default;
            return false;
        }

        /// <summary>Enforce a provisional 400ms emission interval without overflowing tick arithmetic.</summary>
        internal static bool WaterStepDue(int tick,int previous) => (long)tick-previous >= WaterStepInterval;

        /// <summary>Compact the fixed event array once per draw; no allocation or authoritative state changes.</summary>
        private void PruneWaterSteps(int tick)
        {
            int kept=0;
            for (int i=0;i<waterStepCount;i++)
            {
                WaterStep step=waterSteps[i];
                if (step.Tick <= tick && (long)tick-step.Tick < WaterStepLifetime) waterSteps[kept++]=step;
            }
            waterStepCount=kept;
        }

        /// <summary>Draw only still-visible shallow-water footprints using the exact stored animation lifetime.</summary>
        private void DrawWaterSteps(Match match,Camera camera,ChunkTerrainRenderer chunks)
        {
            if (waterStepCount == 0) return;
            var clip=local.Get(LocalClassicUnitPack.WaterStepsIndex,0);
            if (clip == null || !LocalClassicUnitPack.ValidWaterStepsClip(clip.Data)) return;
            for (int i=0;i<waterStepCount;i++)
            {
                WaterStep step=waterSteps[i];
                if (!chunks.IsVisible(step.Position) || match.Fog != null && match.Fog.At(0,step.Position) != FogState.Visible) continue;
                int elapsed = match.Tick-step.Tick;
                if (!LocalClassicUnitPack.EffectAlive(elapsed,clip.Data.duration)) continue;
                DrawLocalFrame(clip,LocalClassicUnitPack.WaterStepsIndex,0,
                    clip.Sample(elapsed,Heading(step.Facing),false),
                    SupplementalFoot(chunks,step.Position,.025f),new Vector4(1,1,1,0),camera);
                VisibleWaterStepsCount++;
            }
        }

        /// <summary>Draw bounded one-shot feedback from actual action events using the local effect atlases.</summary>
        private void DrawWorldEffects(Match match, Camera camera, ChunkTerrainRenderer chunks, bool preview)
        {
            if (local == null || (!local.HasWorldEffectArt && !local.HasCatapultDestroyArt)) return;
            for (int i=0;i<match.WorldEffectCount;i++)
            {
                var effect = match.WorldEffectAt(i);
                if (!chunks.IsVisible(effect.Position) || match.Fog != null && match.Fog.At(0,effect.Position) != FogState.Visible) continue;
                int elapsed = match.Tick-effect.Tick;
                var point = SupplementalFoot(chunks,effect.Position,.10f);
                int index = LocalClassicUnitPack.EffectIndex(effect.Kind);
                if (effect.Kind == ClassicWorldEffectKind.CatapultDestroyed)
                {
                    if (!preview || !local.HasCatapultDestroyArt || !LocalClassicUnitPack.EffectAlive(elapsed,LocalClassicUnitPack.CatapultDestroyDurationMs)) continue;
                    var clip = local.Get(index,0);
                    if (clip == null || !LocalClassicUnitPack.ValidCatapultDestroyClip(clip.Data)) continue;
                    Color tint = ClassicPlayerColors.At(match,effect.Owner);
                    float heading = Heading(new Vector3(effect.Facing.X,0,effect.Facing.Z));
                    DrawLocalFrame(clip,index,0,clip.Sample(elapsed,heading,false),point,new Vector4(tint.r,tint.g,tint.b,0),camera);
                    VisibleSiegeLayerCount++;
                    continue;
                }
                if (DrawEffectClip(index,elapsed,false,point,camera)) VisibleWorldEffectCount++;
                // Optional comparison only: the source supplies these clips, not their launch/impact scheduling.
                if (preview && effect.Kind == ClassicWorldEffectKind.SiegeExplosion)
                {
                    if (DrawEffectClip(LocalClassicUnitPack.SiegeFireIndex,elapsed,false,point,camera)) VisibleSiegeLayerCount++;
                    if (DrawEffectClip(LocalClassicUnitPack.SiegeSmokeIndex,elapsed,false,point,camera)) VisibleSiegeLayerCount++;
                }
            }
        }

        /// <summary>Submit a source effect only while its validated timeline is active.</summary>
        private bool DrawEffectClip(int index,int elapsed,bool loop,Vector3 point,Camera camera)
        {
            if (elapsed < 0) return false;
            var clip = local.Get(index,0);
            if (clip == null || (!loop && !LocalClassicUnitPack.EffectAlive(elapsed,clip.Data.duration))) return false;
            DrawLocalFrame(clip,index,0,clip.Sample(elapsed,180f,loop),point,new Vector4(1,1,1,0),camera);
            return true;
        }

        /// <summary>Diagnostic thresholds, not original building damage rules. Exclude unfinished and destroyed objects.</summary>
        internal static int DamagePreviewLevel(ClassicStructureState structure)
        {
            if (!structure.Alive || !structure.Built || structure.MaximumHealth <= 0 ||
                structure.Kind == ClassicStructureKind.Wall || structure.Kind == ClassicStructureKind.Gate) return 0;
            long health = (long)structure.Health*4;
            return health <= (long)structure.MaximumHealth*2 ? 2 : health <= (long)structure.MaximumHealth*3 ? 1 : 0;
        }

        /// <summary>Draw optional source fire and smoke at visible damaged structure centers without modifying gameplay.</summary>
        private void DrawDamagePreview(Match match, Camera camera, ChunkTerrainRenderer chunks)
        {
            if (local?.HasWorldEffectArt != true) return;
            for (int i=0;i<match.StructureCount;i++)
            {
                var structure = match.StructureAt(i);
                int level = DamagePreviewLevel(structure);
                if (level == 0 || !chunks.IsVisible(structure.Position) ||
                    match.Fog != null && match.Fog.At(0,structure.Position) != FogState.Visible) continue;
                int phase = (int)(((long)match.Tick + (long)i*17) % 1000000);
                Vector3 point = SupplementalFoot(chunks,structure.Position,.10f);
                if (DrawEffectClip(LocalClassicUnitPack.SmokeStartIndex+i%3,phase,true,point,camera)) VisibleDamagePreviewCount++;
                if (level == 2 && DrawEffectClip(LocalClassicUnitPack.FireStartIndex+i%3,phase,true,point,camera)) VisibleDamagePreviewCount++;
            }
        }

        /// <summary>Map positive construction health to a bounded physical frame without integer overflow.</summary>
        internal static int ConstructionRow(int health, int maximumHealth, int rows)
        {
            if (maximumHealth <= 0 || rows <= 1 || health <= 1) return 0;
            return (int)Math.Min(rows-1L, ((long)health-1)*rows/maximumHealth);
        }

        /// <summary>Interpolate only the already elapsed interval. Keep launch and terminal samples exact.</summary>
        internal static float ProjectileProgress(long elapsed, long duration, float alpha)
        {
            if (elapsed <= 0) return 0f;
            duration = Math.Max(1L,duration);
            if (elapsed >= duration) return 1f;
            alpha = float.IsNaN(alpha) ? 1f : Mathf.Clamp01(alpha);
            return (float)((elapsed - 1 + (double)alpha) / duration);
        }

        /// <summary>Share the existing provisional siege trajectory between original sprites and fallback markers.</summary>
        internal static float SiegeProgress(SiegeProjectile shot, int tick, float alpha = 1f) =>
            ProjectileProgress((long)tick-shot.LaunchTick,(long)shot.ImpactTick-shot.LaunchTick,alpha);

        /// <summary>Interpolate the horizontal footprint, independently of the visual height.</summary>
        internal static Position SiegeGround(SiegeProjectile shot,float progress) => new Position(
            Mathf.RoundToInt(Mathf.Lerp(shot.Origin.X,shot.Impact.X,progress)),
            Mathf.RoundToInt(Mathf.Lerp(shot.Origin.Z,shot.Impact.Z,progress)));

        /// <summary>Keep the current provisional arc; this does not change impact timing or damage.</summary>
        internal static float SiegeLift(float progress) => 1+Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI)*4;

        /// <summary>Anchor supplementary cards to the visible surface, including water.</summary>
        private static Vector3 SupplementalFoot(ChunkTerrainRenderer chunks, Position position, float lift) =>
            new Vector3(position.X/1000f,chunks.SurfaceHeight(position)+lift,position.Z/1000f);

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

        private bool disposed;

        /// <summary>Release match-owned GPU objects and animation history.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { originalShadows?.Dispose(); }
            finally
            {
                try { local?.Dispose(); }
                finally
                {
                    UnityEngine.Object.Destroy(quad); UnityEngine.Object.Destroy(body); UnityEngine.Object.Destroy(shadow);
                    history.Clear(); corpses.Clear();
                }
            }
        }
    }
}
