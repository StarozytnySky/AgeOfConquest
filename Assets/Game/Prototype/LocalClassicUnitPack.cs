using System;
using System.IO;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Local, presentation-only directional animation atlases with a bounded match-owned GPU cache.</summary>
    internal sealed class LocalClassicUnitPack : IDisposable
    {
        private const long Budget = 320L * 1024 * 1024;
        // Independent cap: supplemental assets must never starve the original unit cache.
        private const long SupplementBudget = 272L * 1024 * 1024;
        private const long FidelityBudget = 160L * 1024 * 1024;
        // Additional authored hero identities must not consume the shared effect/service budget.
        private const long HeroVariantBudget = 240L * 1024 * 1024; // Worst audited strategic map uses 228 MiB.
        private const long TeutonBudget = 80L * 1024 * 1024;
        internal const int BaseClassCount = 18, FidelityStart = 53, ClassCount = 121;
        internal const int CatapultIndex = 25;
        internal const int StonehengeSecondIndex = 95, NativeRuinIndex = 96;
        internal const int SpecialClipStart = 97, SpecialClipEnd = 106, ItemBagIndex = 107;
        internal const int DruidRitualIndex = 97, PriestRitualIndex = 98, VikingTauntIndex = 99;
        /// <summary>Fixed local-only comparison clips, without invented simulation transitions.</summary>
        internal static bool IsSpecialClip(int index) => index >= SpecialClipStart && index <= SpecialClipEnd;
        internal const int StonehengeIndex = 57, FeedbackIndex = 58, SiegeStoneIndex = 59;
        internal const int ShipLReflectionIndex = 60, ShipSReflectionIndex = 61;
        internal const int TeutonArcherIndex = 62, TeutonMetalIndex = 63;
        internal const int TraderIndex = 64, Arrow1Index = 65, FireArrowIndex = 68;
        internal const int MageActionStart = 69, MageActionEnd = 72;
        /// <summary>Recognize the four appended native mage action slots.</summary>
        internal static bool IsMageAction(int index) => index >= MageActionStart && index <= MageActionEnd;
        internal const int WorldEffectStart = 73, WorldEffectEnd = 94;
        internal const int WaterStepsIndex = WorldEffectStart + 13, FogIntroIndex = WorldEffectEnd - 1, FogLoopIndex = WorldEffectEnd;
        internal const int MistClipDurationMs = Match.MistAnimationMs;
        internal const int CatapultDestroyIndex = 108, CatapultTurnIndex = 109, Lightning3Index = WorldEffectStart + 16;
        internal const int HeroVariantStart = 110, HeroVariantEnd = 120;
        internal const int CatapultTurnDurationMs = Match.CatapultTurnDurationMs;

        /// <summary>Recognize the additional source hero models without changing the existing base IDs.</summary>
        internal static bool IsHeroVariant(int index) => index >= HeroVariantStart && index <= HeroVariantEnd;

        /// <summary>Use the shared physical rotation rows; the source right animation reverses them.</summary>
        internal static bool ValidCatapultTurnClip(Descriptor data)
        {
            if (data == null || data.rows != 7 || data.directions != 8 || data.duration != CatapultTurnDurationMs ||
                data.durations == null || data.timelineRows == null || data.durations.Length != 7 ||
                data.timelineRows.Length != 7) return false;
            for (int i=0;i<7;i++) if (data.durations[i] != 72 || data.timelineRows[i] != i) return false;
            return true;
        }

        /// <summary>Sample the reverse-remapped source rows without allocating a second body or shadow atlas.</summary>
        internal static int CatapultTurnFrame(Descriptor data,int elapsedTicks,float heading,bool reverse)
        {
            int frame = FrameIndex(data,elapsedTicks,heading,false);
            return reverse ? (data.rows-1-frame/data.directions)*data.directions+frame%data.directions : frame;
        }
        internal const int SiegeFireIndex = WorldEffectStart + 7, SiegeSmokeIndex = WorldEffectStart + 8;
        internal const int FireStartIndex = WorldEffectStart + 10, SmokeStartIndex = WorldEffectStart + 17;
        // Source XML declares 385 ms / 7x1; the actual RLE contains 10x8.
        // This preview uses the declared 55 ms per frame on the physical rows, not native timing.
        internal const int CatapultDestroyDurationMs = 550;

        /// <summary>Validate the physical destruction grid and explicitly provisional 55 ms row timeline.</summary>
        internal static bool ValidCatapultDestroyClip(Descriptor data)
        {
            if (data == null || data.rows != 10 || data.directions != 8 || data.duration != CatapultDestroyDurationMs ||
                data.durations == null || data.timelineRows == null || data.durations.Length != 10 || data.timelineRows.Length != 10) return false;
            for (int i=0;i<10;i++) if (data.durations[i] != 55 || data.timelineRows[i] != i) return false;
            return true;
        }

        /// <summary>Use ordinary alpha for source normal-mode effects; clouds retain the provisional additive blend.</summary>
        internal static bool NormalEffectBlend(int index) =>
            index >= WorldEffectStart && index <= WorldEffectStart+2 ||
            index >= SiegeFireIndex && index <= WaterStepsIndex;

        /// <summary>Check one-shot lifetime using integer simulation time, never a clamped final frame.</summary>
        internal static bool EffectAlive(int elapsedTicks,int durationMs) =>
            elapsedTicks >= 0 && durationMs > 0 && (long)elapsedTicks*1000 < (long)durationMs*Match.TicksPerSecond;

        /// <summary>Original Mist script plays animation one once, then repeats animation two until removal.</summary>
        internal static int MistClipIndex(int elapsedTicks, out int clipTicks)
        {
            const int introTicks = MistClipDurationMs * Match.TicksPerSecond / 1000;
            int elapsed = Math.Max(0,elapsedTicks);
            if (elapsed < introTicks) { clipTicks = elapsed; return FogIntroIndex; }
            clipTicks = (elapsed-introTicks) % introTicks;
            return FogLoopIndex;
        }

        /// <summary>Require the original fixed effect grid and timeline before rendering a Mist phase.</summary>
        internal static bool ValidMistClip(Descriptor data)
        {
            if (data == null || data.rows != 15 || data.directions != 1 || data.duration != MistClipDurationMs ||
                data.durations == null || data.timelineRows == null || data.durations.Length != 15 || data.timelineRows.Length != 15) return false;
            for (int i=0;i<15;i++) if (data.durations[i] != 100 || data.timelineRows[i] != i) return false;
            return true;
        }

        /// <summary>Require the audited 4x8 normal-mode Watersteps timeline.</summary>
        internal static bool ValidWaterStepsClip(Descriptor data)
        {
            if (data == null || data.rows != 4 || data.directions != 8 || data.duration != 800 ||
                data.durations == null || data.timelineRows == null || data.durations.Length != 4 || data.timelineRows.Length != 4) return false;
            for (int i=0;i<4;i++) if (data.durations[i] != 200 || data.timelineRows[i] != i) return false;
            return true;
        }

        private const long WorldEffectBudget = 32L * 1024 * 1024;

        /// <summary>Recognize the appended one-shot world effect slots.</summary>
        internal static bool IsWorldEffect(int index) => index >= WorldEffectStart && index <= WorldEffectEnd;

        /// <summary>Translate a simulation feedback kind to its fixed local atlas slot.</summary>
        internal static int EffectIndex(ClassicWorldEffectKind kind) => kind switch
        {
            ClassicWorldEffectKind.Lightning3 => Lightning3Index,
            ClassicWorldEffectKind.CatapultDestroyed => CatapultDestroyIndex,
            _ => WorldEffectStart + (int)kind
        };

        private const long TraderBudget = 32L * 1024 * 1024;
        private const long ProjectileBudget = 48L * 1024 * 1024;
        [NoAutoStaticsCleanup] // Stable local-only extension IDs.
        internal static readonly string[] FidelityIds = {
            "GVillager", "GWVillager", "RVillager", "RWVillager", "Stonehenge",
            "Feedback", "SiegeStone", "ShipLReflection", "ShipSReflection", "TeutonArcher", "TeutonMetal",
            "Trader", "Arrow1", "Arrow2", "Arrow3", "FireArrow",
            "GDruidHeal", "GDruidTeach", "RPriestHeal", "RPriestTeach",
            "HealEffect", "TeachEffect", "SiegeExplosion", "Damage1", "Damage2", "Lightning", "Lightning2",
            "SiegeFire", "SiegeSmoke", "ChimneySmoke", "Fire0", "Fire1", "Fire2", "WaterSteps",
            "DeathMagic", "DeathMagic2", "Lightning3", "Smoke1", "Smoke2", "Smoke3", "Fog1", "Fog2", "Stonehenge2", "Ruins1",
            "GDruidBeforeSacrifice", "RPriestSacrifice", "VikingTaunt", "CrowIdle2", "CrowFlightOut", "CrowAlighting",
            "CrowToAlighting", "CrowToFlightOut", "EagleTurnLeft", "EagleTurnRight", "ItemBag", "CatapultDestroy", "CatapultTurn",
            "GHero02", "GHero03", "GHeroWoman", "NHero01", "NHero02", "RHero08", "RHero09", "RHero10", "RHero11", "Keltill", "Larax"
        };
        [NoAutoStaticsCleanup] // Fixed reference IDs, never match state.
        internal static readonly string[] Ids = {
            "GSwordsman", "GArcher", "GAxeman", "GSpearman", "GHorseman", "GWFighter",
            "GVikingLord", "GDruid", "RHastatus", "RArcher", "RGladiator", "RPrinciple",
            "RScout", "RPraetorian", "RLiberatus", "RPriest", "HeroGaul", "HeroRoman"
        };
        [NoAutoStaticsCleanup] // Fixed supplemental IDs, ordered by kind, nation and season.
        internal static readonly string[] ExtraIds = {
            "Wolf", "Deer", "Eagle", "Crow", "GGhost", "ShipL", "ShipS", "Catapult",
            "BarracksGAS", "BarracksGW", "BarracksRAS", "BarracksRW",
            "BlacksmithGAS", "BlacksmithGW", "BlacksmithRAS", "BlacksmithRW",
            "TavernGAS", "TavernGW", "TavernRAS", "TavernRW",
            "ArenaGAS", "ArenaGW", "ArenaRAS", "ArenaRW",
            "ReligionGAS", "ReligionGW", "ReligionRAS", "ReligionRW",
            "ShipyardGAS", "ShipyardGW", "ShipyardRAS", "ShipyardRW",
            "RuinS", "RuinA", "RuinW"
        };
        [NoAutoStaticsCleanup] // Fixed clip names.
        internal static readonly string[] Poses = { "idle", "walk", "attack", "death" };

        [Serializable]
        internal sealed class Entry
        {
            public int x, y, width, height, left, top;

            /// <summary>Inset UVs to the center of the outer pixels and invert the source Y axis.</summary>
            internal Vector4 Frame(int w, int h) =>
                new Vector4((x + .5f) / w, (h - y - height + .5f) / h,
                    (width - 1f) / w, (height - 1f) / h);

            /// <summary>Keep the original projected origin and crop size in the shared card convention.</summary>
            internal Matrix4x4 Matrix(Vector3 origin, Camera camera, float pixelsPerUnit) =>
                Matrix(origin,camera.transform.right,camera.transform.up,camera.transform.forward,camera.transform.rotation,pixelsPerUnit);

            /// <summary>Use the cached camera basis for repeated unit cards within a frame.</summary>
            internal Matrix4x4 Matrix(Vector3 origin, Vector3 right, Vector3 up, Vector3 forward, Quaternion rotation, float pixelsPerUnit)
            {
                Vector3 anchor = origin + right * ((left + width * .5f) / pixelsPerUnit)
                    - up * ((top + height * .875f) / pixelsPerUnit);
                // All opaque pixels share the XML origin depth, independent of crop size.
                // Tactical shaders remap that depth ahead of ground; do not lift crop geometry.
                anchor -= forward * .02f;
                return Matrix4x4.TRS(anchor, rotation,
                    new Vector3(width / pixelsPerUnit, height / pixelsPerUnit, 1));
            }
        }

        [Serializable]
        internal sealed class Descriptor
        {
            public int schema, width, height, rows, directions, duration, actionTime;
            public string pose, sha256;
            public float pixelsPerWorldUnit;
            public int[] durations, timelineRows;
            public Entry[] entries;
        }

        internal sealed class Clip : IDisposable
        {
            internal readonly Descriptor Data;
            internal readonly Texture2D Texture;
            internal readonly Material Material;
            internal readonly Vector4[] Frames;
            internal ClassicBuildingHitMask HitMask;
            private readonly byte[] rowsByMillisecond;

            /// <summary>Cache atlas UVs once; no frame metadata allocations during rendering.</summary>
            internal Clip(Descriptor data, Texture2D texture, Material material)
            {
                Data = data; Texture = texture; Material = material;
                Frames = new Vector4[data.entries.Length];
                for (int i = 0; i < Frames.Length; i++) Frames[i] = data.entries[i].Frame(data.width, data.height);
                rowsByMillisecond = BuildTimeline(data);
            }

            /// <summary>Resolve the exact precomputed animation row without searching the timeline per unit.</summary>
            internal int Sample(int ticks, float heading, bool loop) => SampleTimeline(Data, rowsByMillisecond, ticks, heading, loop);

            /// <summary>Release owned GPU resources.</summary>
            public void Dispose()
            {
                UnityEngine.Object.Destroy(Material);
                UnityEngine.Object.Destroy(Texture);
            }
        }

        private readonly Shader shader;
        private readonly bool hasGraphics, hasSupplement, hasFidelity;
        private readonly string root;
        private readonly ClassicAtlasQueue<Prepared> queue;
        private readonly bool[] pending = new bool[ClassCount * 4];
        internal int Pending => queue?.Pending ?? 0;
        internal bool HasSupplement => hasSupplement;
        internal bool HasFidelity => hasFidelity;
        internal bool HasArrowArt { get; }
        internal bool HasFireArrowArt { get; }
        internal bool HasWorldEffectArt { get; }
        internal bool HasCatapultDestroyArt { get; }
        private readonly bool hasFidelityCatapult;
        internal long ResidentBytes => bytes;
        internal int ResidentCount { get; private set; }
        internal int FailedCount { get; private set; }
        internal bool IsPending(int classIndex, int pose) => classIndex >= 0 && classIndex < ClassCount && pose >= 0 && pose < Poses.Length && pending[classIndex * Poses.Length + pose];

        private sealed class Prepared
        {
            internal Descriptor Data;
            internal ClassicAtlasPixels Pixels;
            internal string Name;
        }
        private readonly Clip[] clips = new Clip[ClassCount * 4];
        private readonly bool[] attempted = new bool[ClassCount * 4];
        private long bytes, supplementalBytes, fidelityBytes, teutonBytes, traderBytes, projectileBytes, worldEffectBytes, heroVariantBytes;
        private bool disposed;

        /// <summary>Create an empty cache; no original asset is required to start a match.</summary>
        internal LocalClassicUnitPack(Shader shader, bool streaming = false)
        {
            this.shader = shader;
            hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            root = LocalClassicTerrainPack.LocalRoot;
            hasSupplement = Directory.Exists(Path.Combine(root,"supplement"));
            hasFidelity = Directory.Exists(Path.Combine(root,"fidelity"));
            for (int i=Arrow1Index;i<FireArrowIndex;i++)
            {
                string arrowPath = Path.Combine(root,"fidelity",FidelityIds[i-FidelityStart],"idle");
                if (hasFidelity && File.Exists(arrowPath+".json") && File.Exists(arrowPath+".png")) { HasArrowArt = true; break; }
            }
            string firePath = Path.Combine(root,"fidelity","FireArrow","idle");
            HasFireArrowArt = hasFidelity && File.Exists(firePath+".json") && File.Exists(firePath+".png");
            hasFidelityCatapult = hasFidelity && HasCatapultClip("idle") && HasCatapultClip("walk") && HasCatapultClip("attack");
            string destroyPath = Path.Combine(root,"fidelity","CatapultDestroy","idle");
            HasCatapultDestroyArt = hasFidelity && File.Exists(destroyPath+".json") && File.Exists(destroyPath+".png");
            for (int i=WorldEffectStart;i<=Lightning3Index;i++)
            {
                string path = Path.Combine(root,"fidelity",FidelityIds[i-FidelityStart],"idle");
                if (File.Exists(path+".json") && File.Exists(path+".png")) { HasWorldEffectArt = true; break; }
            }
            if (streaming && hasGraphics) queue = new ClassicAtlasQueue<Prepared>();
        }

        /// <summary>Only select the new catapult body set when every existing pose is available.</summary>
        private bool HasCatapultClip(string pose) =>
            File.Exists(Path.Combine(root,"fidelity","Catapult",pose+".json")) &&
            File.Exists(Path.Combine(root,"fidelity","Catapult",pose+".png"));

        /// <summary>Resolve known classes; legacy and other unsupported classes retain their independent art.</summary>
        internal static int ClassIndex(ClassicUnitClass id, int faction, int unitId = 0)
        {
            int value = (int)id;
            if (value >= (int)ClassicUnitClass.GSwordsman && value <= (int)ClassicUnitClass.RPriest)
                return value - (int)ClassicUnitClass.GSwordsman;
            if (id == ClassicUnitClass.Hero) return faction == 1 ? 17 : 16;
            switch (id)
            {
                case ClassicUnitClass.Peasant: return FidelityStart + (faction == 1 ? 2 : 0) + (unitId & 1);
                case ClassicUnitClass.Wagon: return TraderIndex;
                case ClassicUnitClass.TeutonArcher: return TeutonArcherIndex;
                case ClassicUnitClass.TeutonWolf:
                case ClassicUnitClass.TeutonMetal: return TeutonMetalIndex;
                case ClassicUnitClass.Wolf: return 18;
                case ClassicUnitClass.Deer: return 19;
                case ClassicUnitClass.Eagle: return 20;
                case ClassicUnitClass.Crow: return 21;
                case ClassicUnitClass.GGhost: return 22;
                case ClassicUnitClass.ShipL: return 23;
                case ClassicUnitClass.ShipS: return 24;
                default: return -1;
            }
        }

        /// <summary>Prefer the original authored civilian identity over the generated parity-based variant.</summary>
        internal static int AuthoredClassIndex(ClassicUnitClass id, int nation, int unitId, string sourceClass)
        {
            if (id == ClassicUnitClass.Peasant && sourceClass != null)
            {
                if (string.Equals(sourceClass,"GVillager",StringComparison.OrdinalIgnoreCase)) return FidelityStart;
                if (string.Equals(sourceClass,"GWVillager",StringComparison.OrdinalIgnoreCase)) return FidelityStart+1;
                if (string.Equals(sourceClass,"RVillager",StringComparison.OrdinalIgnoreCase)) return FidelityStart+2;
                if (string.Equals(sourceClass,"RWVillager",StringComparison.OrdinalIgnoreCase)) return FidelityStart+3;
            }
            if (id == ClassicUnitClass.Hero && !string.IsNullOrEmpty(sourceClass))
            {
                // Class XML aliases point to the same physical entity; do not infer a generated roster.
                if (string.Equals(sourceClass,"GHero01",StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(sourceClass,"GHero24",StringComparison.OrdinalIgnoreCase)) return 16;
                if (string.Equals(sourceClass,"RHero6",StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(sourceClass,"RHero24",StringComparison.OrdinalIgnoreCase)) return 17;
                if (string.Equals(sourceClass,"GHero21",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart;
                if (string.Equals(sourceClass,"GHero22",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+1;
                if (string.Equals(sourceClass,"GHero23",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+2;
                if (string.Equals(sourceClass,"GHero20",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+3;
                if (string.Equals(sourceClass,"RHero20",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+5;
                if (string.Equals(sourceClass,"RHero22",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+6;
                if (string.Equals(sourceClass,"RHero21",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+7;
                if (string.Equals(sourceClass,"RHero23",StringComparison.OrdinalIgnoreCase)) return HeroVariantStart+8;
                for (int i=HeroVariantStart;i<=HeroVariantEnd;i++)
                    if (string.Equals(sourceClass,FidelityIds[i-FidelityStart],StringComparison.OrdinalIgnoreCase)) return i;
            }
            return ClassIndex(id,nation,unitId);
        }

        /// <summary>Resolve a fixed supplemental structure ID; walls and gates retain the existing atlas.</summary>
        internal static int StructureIndex(ClassicStructureKind kind, bool roman, WorldSeason season)
        {
            if (kind == ClassicStructureKind.Catapult) return CatapultIndex;
            int service = kind == ClassicStructureKind.Shipyard ? 5 : (int)kind;
            if (service < 0 || service >= 6 || (kind != ClassicStructureKind.Shipyard && service >= 5)) return -1;
            return 26 + service * 4 + (roman ? 2 : 0) + (season == WorldSeason.Winter ? 1 : 0);
        }

        /// <summary>Choose the original season-specific ruin sample.</summary>
        internal static int RuinIndex(WorldSeason season) => 50 + (season == WorldSeason.Winter ? 2 : season == WorldSeason.Autumn ? 1 : 0);

        /// <summary>Map absent native attack clips to idle without repeatedly requesting nonexistent files.</summary>
        internal static int AvailablePose(int classIndex, int pose) =>
            classIndex == CatapultIndex && pose == 3 ? 0 : (IsProjectile(classIndex) || IsMageAction(classIndex) || IsWorldEffect(classIndex) || IsSpecialClip(classIndex) || classIndex == CatapultDestroyIndex || classIndex == CatapultTurnIndex || classIndex == ItemBagIndex || classIndex == StonehengeSecondIndex || classIndex == NativeRuinIndex) ? 0 :
            ((classIndex >= 19 && classIndex <= 24) || (classIndex >= FidelityStart && classIndex < StonehengeIndex) || classIndex == TraderIndex) && pose == 2 ? 0 : pose;

        /// <summary>Use the same playback policy for active runtime clips and their comparison gallery.
        /// Continuous mage actions and the three implemented ritual/taunt poses repeat while active;
        /// unsupported bird transitions and one-shot effects must not silently loop.</summary>
        internal static bool LoopsWhileActive(int classIndex, int pose) =>
            pose < 2 && pose >= 0 && !IsProjectile(classIndex) && !IsWorldEffect(classIndex) &&
            (!IsSpecialClip(classIndex) || classIndex <= VikingTauntIndex) &&
            classIndex != ItemBagIndex && classIndex != FeedbackIndex &&
            classIndex != CatapultDestroyIndex && classIndex != CatapultTurnIndex;

        /// <summary>Recognize only the four fixed source projectile assets.</summary>
        internal static bool IsProjectile(int classIndex) => classIndex >= Arrow1Index && classIndex <= FireArrowIndex;

        /// <summary>Resolve the original row-major direction column. Zero faces down; indices increase toward screen left.</summary>
        internal static int Direction(float heading, int directions) =>
            ((Mathf.RoundToInt(heading * directions / 360f) % directions + directions / 2) % directions + directions) % directions;

        /// <summary>Sample original positive frame durations with looped idle/walk and clamped attack/death.</summary>
        internal static int FrameIndex(Descriptor d, int elapsedTicks, float heading, bool loop)
        {
            long ms = (long)Mathf.Max(0, elapsedTicks) * 1000 / Match.TicksPerSecond;
            int time = (int)(loop ? ms % d.duration : Math.Min(ms, d.duration - 1L));
            int row = d.timelineRows[d.timelineRows.Length - 1];
            for (int i = 0; i < d.durations.Length; i++)
            {
                if (time < d.durations[i]) { row = d.timelineRows[i]; break; }
                time -= d.durations[i];
            }
            return row * d.directions + Direction(heading, d.directions);
        }

        /// <summary>Require identical frame grids and timing before sharing body frame indices with a secondary layer.</summary>
        internal static bool CompatibleTimeline(Descriptor body, Descriptor layer)
        {
            if (body == null || layer == null || body.rows != layer.rows || body.directions != layer.directions ||
                body.duration != layer.duration || body.actionTime != layer.actionTime ||
                body.pixelsPerWorldUnit != layer.pixelsPerWorldUnit ||
                body.durations == null || layer.durations == null || body.timelineRows == null || layer.timelineRows == null ||
                body.durations.Length != body.timelineRows.Length || layer.durations.Length != layer.timelineRows.Length ||
                body.durations.Length != layer.durations.Length)
                return false;
            for (int i=0;i<body.durations.Length;i++)
                if (body.durations[i] != layer.durations[i] || body.timelineRows[i] != layer.timelineRows[i]) return false;
            return true;
        }

        /// <summary>Expand the validated timeline once; original durations and repeated/reversed rows are preserved.</summary>
        internal static byte[] BuildTimeline(Descriptor d)
        {
            var rows = new byte[d.duration];
            int start = 0;
            for (int i = 0; i < d.durations.Length; i++)
            {
                int end = start + d.durations[i];
                for (; start < end; start++) rows[start] = (byte)d.timelineRows[i];
            }
            return rows;
        }

        /// <summary>Sample the cached row using the same loop and clamp rules as FrameIndex.</summary>
        internal static int SampleTimeline(Descriptor d, byte[] rows, int ticks, float heading, bool loop)
        {
            long ms = (long)Mathf.Max(0,ticks) * 1000 / Match.TicksPerSecond;
            int time = (int)(loop ? ms % d.duration : Math.Min(ms,d.duration-1L));
            return rows[time] * d.directions + Direction(heading,d.directions);
        }

        /// <summary>Validate all manifest bounds before allocating textures; known identifiers are never taken from paths.</summary>
        internal static bool Valid(Descriptor d, string pose, bool supplemental = false, bool projectile = false)
        {
            if (d == null || d.schema != 1 || d.pose != pose || !PowerOfTwo(d.width) || !PowerOfTwo(d.height) ||
                d.rows < 1 || d.rows > 64 || (projectile ? d.directions != 32 || d.rows != 16 || pose != "idle" : d.directions != 8 && d.directions != 12 && !(supplemental && d.directions == 1)) ||
                !(d.pixelsPerWorldUnit >= 16 && d.pixelsPerWorldUnit <= 128) ||
                string.IsNullOrEmpty(d.sha256) || d.sha256.Length != 64 ||
                d.duration <= 0 || d.duration > 60000 || d.actionTime < 0 || d.actionTime > d.duration ||
                d.durations == null || d.timelineRows == null || d.durations.Length < 1 ||
                d.durations.Length > 128 || d.durations.Length != d.timelineRows.Length ||
                d.entries == null || d.entries.Length != d.rows * d.directions) return false;
            long total = 0;
            for (int i = 0; i < d.durations.Length; i++)
            {
                if (d.durations[i] <= 0 || d.durations[i] > 60000 ||
                    d.timelineRows[i] < 0 || d.timelineRows[i] >= d.rows) return false;
                total += d.durations[i];
            }
            if (total != d.duration) return false;
            for (int i = 0; i < d.entries.Length; i++)
            {
                Entry e = d.entries[i];
                if (e == null || e.width < 1 || e.height < 1 || e.width > (supplemental ? 1024 : 512) || e.height > (supplemental ? 1024 : 512) ||
                    e.x < 2 || e.y < 2 || e.x > d.width - e.width - 2 || e.y > d.height - e.height - 2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                for (int j = 0; j < i; j++)
                {
                    Entry other = d.entries[j];
                    if (e.x < other.x + other.width + 2 && e.x + e.width + 2 > other.x &&
                        e.y < other.y + other.height + 2 && e.y + e.height + 2 > other.y) return false;
                }
            }
            return true;
        }

        /// <summary>Only bounded power-of-two atlas dimensions are accepted.</summary>
        private static bool PowerOfTwo(int n) => n >= 64 && n <= 4096 && (n & (n - 1)) == 0;

        /// <summary>Request each known clip once per match; gameplay never blocks for pending clips.</summary>
        internal Clip Get(int classIndex, int pose)
        {
            if (disposed || classIndex < 0 || classIndex >= ClassCount || pose < 0 || pose >= Poses.Length || !hasGraphics) return null;
            bool extra = classIndex >= BaseClassCount;
            bool catapult = classIndex == CatapultIndex && hasFidelityCatapult;
            bool fidelity = classIndex >= FidelityStart || catapult;
            if ((IsProjectile(classIndex) || IsMageAction(classIndex) || IsWorldEffect(classIndex) || IsSpecialClip(classIndex) || classIndex == CatapultDestroyIndex || classIndex == CatapultTurnIndex || classIndex == ItemBagIndex || classIndex == StonehengeSecondIndex || classIndex == NativeRuinIndex) && pose != 0 || classIndex == TraderIndex && pose == 2 || classIndex == CatapultIndex && pose == 3) return null;
            if (fidelity ? !hasFidelity : extra && !hasSupplement) return null;
            int slot = classIndex * Poses.Length + pose;
            if (attempted[slot]) return clips[slot];
            attempted[slot] = true;
            string id = catapult ? "Catapult" : fidelity ? FidelityIds[classIndex - FidelityStart] : extra ? ExtraIds[classIndex - BaseClassCount] : Ids[classIndex];
            string name = id + " " + Poses[pose];
            string path = Path.Combine(root,fidelity ? "fidelity" : extra ? "supplement" : "units",id,Poses[pose]);
            string poseName = Poses[pose];
            if ((IsHeroVariant(classIndex) || classIndex == CatapultTurnIndex) &&
                (!File.Exists(path+".json") || !File.Exists(path+".png"))) return null;
            if (queue != null)
            {
                pending[slot] = true;
                queue.Enqueue(slot, () => Read(path,poseName,name,true,extra,IsProjectile(classIndex)));
                return null;
            }
            try { return Install(slot,Read(path,poseName,name,false,extra,IsProjectile(classIndex))); }
            catch (Exception ex) { Fail(ex); return null; }
        }

        /// <summary>Read, validate and decode without creating Unity objects; string JsonUtility is worker-safe.</summary>
        private static Prepared Read(string path, string pose, string name, bool fastDecode, bool supplemental, bool projectile)
        {
            if (!File.Exists(path + ".json")) return null;
            var d = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                LocalClassicTerrainPack.ReadBounded(path + ".json",256*1024)));
            if (!Valid(d,pose,supplemental,projectile)) throw new InvalidDataException("Invalid unit descriptor.");
            return new Prepared { Data = d, Name = name, Pixels = ClassicAtlasPixels.Read(path+".png",d.sha256,d.width,d.height,false,fastDecode) };
        }

        /// <summary>Publish at most one completed clip per frame on the main thread.</summary>
        internal void Pump()
        {
            if (queue == null || !queue.TryTake(out var result)) return;
            pending[result.Slot] = false;
            try
            {
                if (result.Error != null) Fail(result.Error);
                else Install(result.Slot,result.Value);
            }
            catch (Exception ex) { Fail(ex); }
            finally { queue.Advance(); }
        }

        /// <summary>Enforce the existing resident budget, then create the immutable shared texture and material.</summary>
        private Clip Install(int slot, Prepared value)
        {
            if (value == null) { FailedCount++; return null; }
            Descriptor d = value.Data;
            long size = value.Pixels.ByteCount(d.width,d.height);
            bool extra = slot >= BaseClassCount * Poses.Length;
            bool fidelity = slot >= FidelityStart * Poses.Length;
            int classIndex = slot / Poses.Length;
            bool teuton = classIndex == TeutonArcherIndex || classIndex == TeutonMetalIndex;
            bool trader = classIndex == TraderIndex, projectile = IsProjectile(classIndex);
            bool effect = IsWorldEffect(classIndex), heroVariant = IsHeroVariant(classIndex);
            if (size > (heroVariant ? HeroVariantBudget-heroVariantBytes : effect ? WorldEffectBudget-worldEffectBytes : projectile ? ProjectileBudget - projectileBytes : trader ? TraderBudget - traderBytes : teuton ? TeutonBudget - teutonBytes :
                fidelity ? FidelityBudget - fidelityBytes : extra ? SupplementBudget - supplementalBytes :
                Budget - (bytes - supplementalBytes - fidelityBytes - teutonBytes - traderBytes - projectileBytes - worldEffectBytes - heroVariantBytes)))
                throw new InvalidDataException("Unit texture cache budget exceeded.");
            Texture2D texture = null;
            Material material = null;
            try
            {
                texture = value.Pixels.Upload(value.Name,d.width,d.height);
                texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
                material = new Material(shader) { name = value.Name, enableInstancing = true, mainTexture = texture };
                material.SetFloat("_TeamRemap",0); material.SetFloat("_IndexedTeam",1);
                if (classIndex == ShipLReflectionIndex || classIndex == ShipSReflectionIndex)
                {
                    material.renderQueue = 2445;
                    material.SetFloat("_Opacity",.5f); // Original reflection layer percent=50.
                    material.SetFloat("_SourceAlpha",1);
                    material.SetFloat("_ZWrite",0);
                    material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                }
                if (classIndex == FeedbackIndex)
                {
                    // A local order marker is an overlay, never an opaque occluder.
                    material.renderQueue = 3000;
                    material.SetFloat("_ZWrite",0);
                    material.SetFloat("_TeamRemap",0);
                    material.SetFloat("_IndexedTeam",0);
                    material.SetFloat("_SourceAlpha",1);
                    material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                }
                if (effect)
                {
                    // Kind 5 source color samples are decoded, but native blend semantics are unknown.
                    // Normal-mode source art uses ordinary alpha; clouds remain an additive approximation.
                    material.renderQueue = 3000;
                    material.SetFloat("_ZWrite",0);
                    material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend",(float)(NormalEffectBlend(classIndex)
                        ? BlendMode.OneMinusSrcAlpha : BlendMode.One));
                }
                var clip = new Clip(d,texture,material);
                bool port = classIndex >= StructureIndex(ClassicStructureKind.Shipyard,false,WorldSeason.Spring) &&
                    classIndex <= StructureIndex(ClassicStructureKind.Shipyard,true,WorldSeason.Winter);
                if (value.Pixels.Raw && (port || classIndex==NativeRuinIndex || classIndex==RuinIndex(WorldSeason.Spring) ||
                    classIndex==RuinIndex(WorldSeason.Autumn) || classIndex==RuinIndex(WorldSeason.Winter)))
                    clip.HitMask=new ClassicBuildingHitMask(d.width,d.height,value.Pixels.Bytes,value.Pixels.SingleChannel);
                clips[slot] = clip; bytes += size;
                if (heroVariant) heroVariantBytes += size; else if (effect) worldEffectBytes += size; else if (projectile) projectileBytes += size; else if (trader) traderBytes += size; else if (teuton) teutonBytes += size; else if (fidelity) fidelityBytes += size; else if (extra) supplementalBytes += size;
                ResidentCount++;
                return clip;
            }
            catch
            {
                if (material != null) UnityEngine.Object.Destroy(material);
                if (texture != null) UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        /// <summary>Keep packaged fallback available for failed local assets.</summary>
        private void Fail(Exception ex)
        {
            FailedCount++;
            Debug.LogWarning("Local classic unit clip unavailable; using packaged art. " + ex.Message);
        }

        /// <summary>Dispose every clip exactly once at match teardown.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            queue?.Dispose();
            Array.Clear(pending,0,pending.Length);
            foreach (Clip clip in clips) clip?.Dispose();
            Array.Clear(clips, 0, clips.Length);
            bytes = supplementalBytes = fidelityBytes = teutonBytes = traderBytes = projectileBytes = worldEffectBytes = heroVariantBytes = 0; ResidentCount = 0;
        }
    }
}
