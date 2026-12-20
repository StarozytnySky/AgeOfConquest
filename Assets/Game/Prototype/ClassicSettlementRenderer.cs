using System;
using System.Collections.Generic;
using System.Globalization;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Compact CPU copy of the opaque texels used by the classic body shader.</summary>
    internal sealed class ClassicBuildingHitMask
    {
        private readonly int width, height;
        private readonly System.Collections.BitArray opaque;
        private readonly byte[] alpha;

        internal ClassicBuildingHitMask(int width,int height,Color32[] pixels,bool bilinear=false)
        {
            this.width=width; this.height=height;
            if (pixels.Length!=checked(width*height)) throw new ArgumentException("Invalid body mask dimensions.");
            if (bilinear)
            {
                alpha=new byte[pixels.Length];
                for (int i=0;i<pixels.Length;i++) alpha[i]=pixels[i].a;
            }
            else
            {
                opaque=new System.Collections.BitArray(pixels.Length);
                for (int i=0;i<pixels.Length;i++) opaque[i]=pixels[i].a>=115;
            }
        }

        /// <summary>Build a compact alpha mask directly from a canonical decoded atlas.</summary>
        internal ClassicBuildingHitMask(int width,int height,byte[] pixels,bool singleChannel)
        {
            this.width=width; this.height=height;
            int count=checked(width*height);
            if (pixels.Length!=checked(count*(singleChannel?1:4))) throw new ArgumentException("Invalid body mask dimensions.");
            opaque=new System.Collections.BitArray(count);
            for (int i=0;i<count;i++) opaque[i]=pixels[singleChannel?i:i*4+3]>=115;
        }

        /// <summary>Sample the same half-texel inset frame and filtering as the body atlas.</summary>
        internal bool Contains(Vector4 frame,Vector2 uv)
        {
            float px=(frame.x+uv.x*frame.z)*width, py=(frame.y+uv.y*frame.w)*height;
            if (alpha!=null)
            {
                float ax=px-.5f, ay=py-.5f;
                int x0=Mathf.FloorToInt(ax), y0=Mathf.FloorToInt(ay);
                float a=Mathf.Lerp(AlphaAt(x0,y0),AlphaAt(x0+1,y0),ax-x0);
                float b=Mathf.Lerp(AlphaAt(x0,y0+1),AlphaAt(x0+1,y0+1),ax-x0);
                return Mathf.Lerp(a,b,ay-y0)>=.45f*255f;
            }
            int x=Mathf.Clamp(Mathf.FloorToInt(px),0,width-1);
            int y=Mathf.Clamp(Mathf.FloorToInt(py),0,height-1);
            return opaque[y*width+x];
        }

        private byte AlphaAt(int x,int y) => alpha[Mathf.Clamp(y,0,height-1)*width+Mathf.Clamp(x,0,width-1)];
    }

    /// <summary>Independent baked settlement clusters, retaining their founding style through ownership changes.</summary>
    public sealed class ClassicSettlementRenderer : IDisposable
    {
        public const int Cell = 512, AtlasWidth = 2048, AtlasHeight = 1024;
        private const int Capacity = WorldSettlements.MaximumCount;
        private readonly bool[] enabledSites;
        private readonly int[] nations;
        private readonly Matrix4x4[] cards = new Matrix4x4[Capacity];
        private readonly Vector4[] frames = new Vector4[Capacity], tints = new Vector4[Capacity];
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Mesh card;
        private readonly Material material;
        private readonly LocalClassicArchitecturePack local;
        private readonly ClassicBuildingHitMask packagedHitMask;
        private LocalClassicArchitecturePack centerLayers;
        private Material centerBodyMaterial, centerFloorMaterial;
        private readonly List<int> visibleLayeredCenters = new List<int>();
        private readonly WorldSeason centerSeason;
        private bool centerLayerLoadAttempted;
        internal bool CenterLayerPreview { get; private set; }
        internal int VisibleCenterLayerCount { get; private set; }
        internal long CenterLayerBytes => centerLayers == null ? 0L : 4L*centerLayers.Width*centerLayers.Height;

        /// <summary>Opt into independent central building layers without replacing the verified composite fallback.</summary>
        internal void ToggleCenterLayerPreview()
        {
            if (local == null) return;
            if (!centerLayerLoadAttempted)
            {
                centerLayerLoadAttempted=true;
                centerLayers=LocalClassicArchitecturePack.TryLoadCenterLayers(centerSeason);
                if (centerLayers != null && !Mathf.Approximately(centerLayers.PixelsPerUnit,local.PixelsPerUnit))
                { centerLayers.Dispose(); centerLayers=null; }
                if (centerLayers != null)
                {
                    centerBodyMaterial=new Material(material) { name="Native central building layers",mainTexture=centerLayers.Texture };
                    centerFloorMaterial=new Material(centerBodyMaterial) { name="Native central floor layer",renderQueue=2435 };
                    centerFloorMaterial.SetFloat("_ZWrite",0);
                }
            }
            CenterLayerPreview=centerLayers != null && !CenterLayerPreview;
        }

        private readonly LocalClassicArchitecturePack wallBodies, wallSilhouettes;
        private readonly Material wallMaterial, wallShadowMaterial;
        private readonly LocalClassicArchitecturePack serviceBodies, serviceShadows;
        private readonly Material serviceMaterial, serviceShadowMaterial;
        private readonly LocalClassicArchitecturePack nativeBodies, nativeShadows, nativeFish, nativeMotion, nativeWreck;
        private LocalClassicArchitecturePack nativeVegetation;
        private readonly Material nativeMaterial, nativeShadowMaterial, nativeFishMaterial, nativeMotionMaterial, nativeWreckBodyMaterial, nativeWreckReflectionMaterial, nativeWreckShadowMaterial;
        private Material nativeVegetationMaterial;
        private readonly int[] nativeFishFrames;
        private readonly int[] nativeMotionStarts, nativeMotionRows;
        private readonly List<NativeDecorPlacement>[] nativeMotionStatic, nativeWreckStatic;
        private readonly int[] nativeWreckStarts;
        private int[] nativeVegetationStarts;
        private List<NativeDecorPlacement>[] nativeVegetationStatic;
        private readonly WorldSeason nativeSeason;
        private bool vegetationLoadAttempted;
        internal bool VegetationPreview { get; private set; }
        internal bool UsesNativeVegetation => nativeVegetation != null;
        internal int VisibleAnimatedVegetationCount { get; private set; }

        /// <summary>Load the optional comparison only on demand; older packs retain their original static sprites.</summary>
        internal void SetVegetationPreview(bool enabled)
        {
            VegetationPreview = false;
            if (!enabled || nativeStatic == null) return;
            if (!vegetationLoadAttempted)
            {
                vegetationLoadAttempted = true;
                nativeVegetation = LocalClassicArchitecturePack.TryLoadNativeDecor(nativeSeason,false,vegetation:true);
                if (nativeVegetation == null) return;
                nativeVegetationMaterial = new Material(nativeMaterial) { name = "Authored vegetation preview", mainTexture = nativeVegetation.Texture };
                nativeVegetationStarts = new int[nativeBodies.EntryCount]; Array.Fill(nativeVegetationStarts,-1);
                for (int i=0;i<nativeBodies.EntryCount;i++)
                    nativeVegetationStarts[i] = nativeVegetation.Find(nativeBodies.At(i).id+"-vegetation-00");
                nativeVegetationStatic = new List<NativeDecorPlacement>[nativeStatic.Length];
                for (int chunk=0;chunk<nativeStatic.Length;chunk++)
                {
                    var items=nativeStatic[chunk];
                    if (items == null) continue;
                    int kept=0;
                    for (int i=0;i<items.Count;i++)
                    {
                        var item=items[i];
                        if (nativeVegetationStarts[item.Body]<0) { items[kept++]=item; continue; }
                        if (nativeVegetationStatic[chunk]==null) nativeVegetationStatic[chunk]=new List<NativeDecorPlacement>();
                        nativeVegetationStatic[chunk].Add(item);
                    }
                    if (kept<items.Count) items.RemoveRange(kept,items.Count-kept);
                }
            }
            VegetationPreview = UsesNativeVegetation;
        }
        internal int VisibleAnimatedFishCount { get; private set; }
        internal int VisibleAnimatedWreckCount { get; private set; }
        internal bool UsesNativeWrecks => nativeWreck != null;
        private readonly List<NativeDecorPlacement>[] nativeStatic, nativeFishStatic;
        private readonly int[] nativeVillageSlots;
        private readonly int[] nativeTowerSlots;
        internal bool UsesNativeDecor => nativeMaterial != null;
        internal int VisibleNativeDecorCount { get; private set; }
        internal int MissingNativeDecorCount { get; private set; }
        internal long NativeDecorAtlasBytes => !UsesNativeDecor ? 0L : 4L *
            (nativeBodies.Width * nativeBodies.Height + (nativeShadows == null ? 0 : nativeShadows.Width * nativeShadows.Height) +
                (nativeFish == null ? 0 : nativeFish.Width * nativeFish.Height) +
                (nativeMotion == null ? 0 : nativeMotion.Width * nativeMotion.Height) +
                (nativeWreck == null ? 0 : nativeWreck.Width * nativeWreck.Height) +
                (nativeVegetation == null ? 0 : nativeVegetation.Width * nativeVegetation.Height));

        private readonly struct NativeDecorPlacement
        {
            internal readonly Position Position;
            internal readonly int Body, Shadow, Site;
            internal readonly bool VisibleOnly;
            internal readonly int DirectionX, DirectionY;
            internal NativeDecorPlacement(Position position,int body,int shadow,bool visibleOnly,int directionX,int directionY,int site=-1)
            { Position=position; Body=body; Shadow=shadow; VisibleOnly=visibleOnly; DirectionX=directionX; DirectionY=directionY; Site=site; }
        }
        internal bool UsesServiceLayers => serviceMaterial != null && serviceShadowMaterial != null;
        internal int VisibleServiceCount { get; private set; }
        internal long ServiceAtlasBytes => UsesServiceLayers ?
            4L * (serviceBodies.Width * serviceBodies.Height + serviceShadows.Width * serviceShadows.Height) : 0L;
        internal int VisibleDirectionalWallCount { get; private set; }
        internal int VisibleGateCount { get; private set; }
        internal int VisibleOpenGateCount { get; private set; }
        internal bool UsesDirectionalWalls => wallMaterial != null && wallShadowMaterial != null;
        internal long DirectionalWallBytes => UsesDirectionalWalls ?
            4L * (wallBodies.Width * wallBodies.Height + wallSilhouettes.Width * wallSilhouettes.Height) : 0L;
        private readonly LocalClassicShadowPack shadowPack;
        private readonly LocalClassicShadowPack.Atlas shadowAtlas;
        private readonly float architectureShadowRadius;
        private readonly Matrix4x4[] shadowCards = new Matrix4x4[Capacity];
        private readonly Vector4[] shadowFrames = new Vector4[Capacity];
        public int VisibleCount { get; private set; }
        internal bool UsesLocalArt => local != null;
        internal bool UsesLocalShadows => shadowAtlas != null;
        internal bool UsesLocalMapObjects => local?.HasMapObjects == true;
        internal long ShadowResidentBytes => shadowPack?.ResidentBytes ?? 0;
        internal int CompactShadowAtlases => shadowPack?.SingleChannelCount ?? 0;
        internal float VisualScale { get; set; } = 1f;
        private readonly bool generatedCourts, sourceCourts;
        // A 45 degree camera projects the two rotated axes onto one source pixel.
        private float SourcePixels => 1000f / (1.41421356f * GeneratedSettlementLayout.SourceScale * VisualScale);
        private float CourtPixels(SettlementKind kind) =>
            sourceCourts && Match.IsTownHall(kind) ? SourcePixels :
            generatedCourts && Match.IsTownHall(kind) ? EffectivePixelsPerUnit / .64f : EffectivePixelsPerUnit;

        private float EffectivePixelsPerUnit => local.PixelsPerUnit / VisualScale;

        /// <summary>Bound projected architecture overhang from the loaded body and shadow crops,
        /// including optional preview atlases. The packaged reference art retains its existing envelope.</summary>
        internal float PresentationOverhang
        {
            get
            {
                if (local == null) return 0f;
                float radius = Mathf.Max(local.MaximumCropRadius, architectureShadowRadius);
                if (UsesDirectionalWalls)
                    radius = Mathf.Max(radius, Mathf.Max(wallBodies.MaximumCropRadius, wallSilhouettes.MaximumCropRadius));
                if (UsesServiceLayers)
                    radius = Mathf.Max(radius, Mathf.Max(serviceBodies.MaximumCropRadius, serviceShadows.MaximumCropRadius));
                radius = Mathf.Max(radius, nativeBodies?.MaximumCropRadius ?? 0f);
                radius = Mathf.Max(radius, nativeShadows?.MaximumCropRadius ?? 0f);
                radius = Mathf.Max(radius, nativeMotion?.MaximumCropRadius ?? 0f);
                radius = Mathf.Max(radius, nativeWreck?.MaximumCropRadius ?? 0f);
                radius = Mathf.Max(radius, nativeFish?.MaximumCropRadius ?? 0f);
                if (CenterLayerPreview) radius = Mathf.Max(radius, centerLayers?.MaximumCropRadius ?? 0f);
                if (VegetationPreview) radius = Mathf.Max(radius, nativeVegetation?.MaximumCropRadius ?? 0f);
                return radius * VisualScale + Mathf.Abs(bodyLift) + .02f;
            }
        }
        private readonly float bodyLift;

        /// <summary>Load the original asset pack; failure allows the existing legacy buildings to remain visible.</summary>
        public ClassicSettlementRenderer(Match match, bool useLocal = false, bool compactShadows = true)
        {
            sourceCourts = match.World.ClassicTowns;
            generatedCourts = match.UsesGeneratedSettlementLayout && match.StructuresEnabled;
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            Texture2D texture = Resources.Load<Texture2D>("AocClassicSettlements");
            if (!SystemInfo.supportsInstancing || shader == null || !shader.isSupported || texture == null ||
                texture.width != AtlasWidth || texture.height != AtlasHeight)
                throw new InvalidOperationException("Classic settlement atlas or instancing unavailable.");
            bodyLift = match.NativePlan == null ? .08f : 0f;
            centerSeason=match.Environment.Season;
            enabledSites = new bool[match.SettlementCount];
            nations = new int[match.SettlementCount];
            for (int i = 0; i < match.SettlementCount; i++)
            {
                SettlementState state = match.SettlementAt(i);
                nations[i] = match.TryGetNativeStructureSource(match.SettlementCenterAt(i),out var center)
                    ? (center.Source.ClassName.StartsWith("R",StringComparison.OrdinalIgnoreCase)?1:0)
                    : state.HomeFaction >= 0 ? (match.NationOf(state.HomeFaction) == Civilization.Roman ? 1 : 0) : FoundingNation(state.Id, -1);
            }
            local = useLocal ? LocalClassicArchitecturePack.TryLoad(match.Environment.Season) : null;
            if (local == null && texture.isReadable)
                packagedHitMask = new ClassicBuildingHitMask(texture.width,texture.height,texture.GetPixels32(),texture.filterMode!=FilterMode.Point);
            try
            {
                material = new Material(shader) { name = "Classic settlement atlas",
                    mainTexture = local == null ? texture : local.Texture, enableInstancing = true };
                if (local != null)
                {
                    material.SetFloat("_TeamRemap", 0);
                    material.SetFloat("_IndexedTeam", 1);
                    shadowPack = new LocalClassicShadowPack(shader, compact: compactShadows);
                    shadowAtlas = shadowPack.Architecture(LocalClassicArchitecturePack.Season(match.Environment.Season),local.PixelsPerUnit);
                    if (shadowAtlas != null)
                        foreach (var shadow in shadowAtlas.Data.entries)
                            architectureShadowRadius = Mathf.Max(architectureShadowRadius,
                                LocalClassicArchitecturePack.CropRadius(shadow.left, shadow.top, shadow.width, shadow.height, local.PixelsPerUnit));
                    if (LocalClassicArchitecturePack.HasFortificationPack(match.Environment.Season))
                    {
                        if (LocalClassicArchitecturePack.HasWallLayers(match.Environment.Season))
                            wallBodies = LocalClassicArchitecturePack.TryLoad(match.Environment.Season, fortifications: true, layered: true);
                        if (wallBodies == null)
                            wallBodies = LocalClassicArchitecturePack.TryLoad(match.Environment.Season, fortifications: true);
                    }
                    if (wallBodies != null)
                        wallSilhouettes = LocalClassicArchitecturePack.TryLoad(match.Environment.Season, fortifications: true, silhouettes: true);
                    if (wallBodies != null && wallSilhouettes != null &&
                        Mathf.Approximately(wallBodies.PixelsPerUnit,local.PixelsPerUnit) &&
                        Mathf.Approximately(wallBodies.PixelsPerUnit,wallSilhouettes.PixelsPerUnit))
                    {
                        wallMaterial = new Material(shader) { name = "Classic directional walls", enableInstancing = true, mainTexture = wallBodies.Texture };
                        wallMaterial.SetFloat("_TeamRemap",0); wallMaterial.SetFloat("_IndexedTeam",1);
                        wallShadowMaterial = new Material(shader) { name = "Classic directional wall shadows", enableInstancing = true,
                            mainTexture = wallSilhouettes.Texture, renderQueue = 2440 };
                        wallShadowMaterial.SetFloat("_AtlasShadow",1);
                        wallShadowMaterial.SetFloat("_ZWrite",0);
                        wallShadowMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                        wallShadowMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                    }
                    else { wallBodies?.Dispose(); wallSilhouettes?.Dispose(); }
                    if (LocalClassicArchitecturePack.HasServicePack(match.Environment.Season))
                    {
                        serviceBodies = LocalClassicArchitecturePack.TryLoadServices(match.Environment.Season,false);
                        serviceShadows = LocalClassicArchitecturePack.TryLoadServices(match.Environment.Season,true);
                        if (serviceBodies != null && serviceShadows != null &&
                            Mathf.Approximately(serviceBodies.PixelsPerUnit,local.PixelsPerUnit) &&
                            Mathf.Approximately(serviceShadows.PixelsPerUnit,local.PixelsPerUnit))
                        {
                            serviceMaterial = new Material(shader) { name = "Classic service layers",
                                mainTexture = serviceBodies.Texture, enableInstancing = true };
                            serviceMaterial.SetFloat("_TeamRemap",0); serviceMaterial.SetFloat("_IndexedTeam",1);
                            serviceShadowMaterial = new Material(shader) { name = "Classic service silhouettes",
                                mainTexture = serviceShadows.Texture, enableInstancing = true, renderQueue = 2440 };
                            serviceShadowMaterial.SetFloat("_AtlasShadow",1); serviceShadowMaterial.SetFloat("_ZWrite",0);
                            serviceShadowMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                            serviceShadowMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                        }
                        else { serviceBodies?.Dispose(); serviceShadows?.Dispose(); }
                    }
                    if (match.NativePlan != null)
                    {
                        nativeBodies = LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,false);
                        if (nativeBodies != null)
                        {
                            nativeShadows = LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,true);
                            nativeMaterial = new Material(shader) { name = "Authored map decoration", enableInstancing = true,
                                mainTexture = nativeBodies.Texture };
                            nativeMaterial.SetFloat("_TeamRemap",0); nativeMaterial.SetFloat("_IndexedTeam",1);
                            nativeMaterial.SetFloat("_RememberedShade",1);
                            nativeFish = LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,false,fish:true);
                            nativeFishFrames = nativeFish == null ? null : ResolveFishFrames(nativeFish);
                            if (nativeFishFrames != null)
                            {
                                // Source layer declares 50% opacity. The alpha blend equation is a preview.
                                nativeFishMaterial = new Material(nativeMaterial) { name = "Authored swimming fish", renderQueue = 2990, mainTexture = nativeFish.Texture };
                                nativeFishMaterial.SetFloat("_IndexedTeam",0);
                                nativeFishMaterial.SetFloat("_RememberedShade",0);
                                nativeFishMaterial.SetFloat("_Opacity",.5f);
                                nativeFishMaterial.SetFloat("_ZWrite",0);
                                nativeFishMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                                nativeFishMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                            }
                            if (nativeShadows != null)
                            {
                                nativeShadowMaterial = new Material(shader) { name = "Authored decoration shadows", enableInstancing = true,
                                    mainTexture = nativeShadows.Texture, renderQueue = 2440 };
                                nativeShadowMaterial.SetFloat("_AtlasShadow",1);
                                nativeShadowMaterial.SetFloat("_ZWrite",0);
                                nativeShadowMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                                nativeShadowMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                            }
                            nativeMotion = LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,false,motion:true);
                            if (nativeMotion != null)
                            {
                                nativeMotionMaterial = new Material(nativeMaterial) { name = "Authored animated decorations", mainTexture = nativeMotion.Texture };
                                nativeMotionStarts = new int[nativeBodies.EntryCount]; Array.Fill(nativeMotionStarts,-1);
                                nativeMotionRows = new int[nativeBodies.EntryCount];
                                foreach (var id in new[] { "fountain", "oakstump", "well1", "well2" })
                                {
                                    int body = nativeBodies.Find(id);
                                    if (body >= 0)
                                    {
                                        nativeMotionStarts[body] = nativeMotion.Find(id+"-motion-00");
                                        nativeMotionRows[body] = LocalClassicArchitecturePack.MotionRowCount(id);
                                    }
                                }
                                nativeMotionStatic = new List<NativeDecorPlacement>[match.NativePlan.Assembly.World.ChunkCount];
                            }
                            // Load the additional atlas only if an authored wreck is present.
                            foreach (var obj in match.NativePlan.Assembly.Objects)
                            {
                                string id = obj.Source.ClassName.ToLowerInvariant();
                                if (id != "boat_wreck" && id != "ship_wreck" && id != "ship_wreck2") continue;
                                nativeWreck = LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,false,wreck:true);
                                break;
                            }
                            if (nativeWreck != null)
                            {
                                nativeWreckBodyMaterial = new Material(nativeMaterial) { name = "Authored wreck hulls and sails", mainTexture = nativeWreck.Texture };
                                nativeWreckBodyMaterial.SetFloat("_IndexedTeam",0);
                                nativeWreckReflectionMaterial = new Material(nativeWreckBodyMaterial) { name = "Authored wreck reflections", renderQueue = 2445 };
                                nativeWreckReflectionMaterial.SetFloat("_SourceAlpha",1);
                                nativeWreckReflectionMaterial.SetFloat("_ZWrite",0);
                                nativeWreckReflectionMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                                nativeWreckReflectionMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                                nativeWreckShadowMaterial = new Material(nativeWreckBodyMaterial) { name = "Authored wreck shadows", renderQueue = 2440 };
                                nativeWreckShadowMaterial.SetFloat("_AtlasShadow",1);
                                nativeWreckShadowMaterial.SetFloat("_ZWrite",0);
                                nativeWreckShadowMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                                nativeWreckShadowMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                                nativeWreckStarts = new int[nativeBodies.EntryCount]; Array.Fill(nativeWreckStarts,-1);
                                foreach (string id in new[] { "boat_wreck", "ship_wreck", "ship_wreck2" })
                                {
                                    int body = nativeBodies.Find(id);
                                    if (body >= 0) nativeWreckStarts[body] = nativeWreck.Find(id+"-body-00");
                                }
                                nativeWreckStatic = new List<NativeDecorPlacement>[match.NativePlan.Assembly.World.ChunkCount];
                            }
                            nativeSeason = match.Environment.Season;
                            nativeVillageSlots = new int[match.SettlementCount]; Array.Fill(nativeVillageSlots,-1);
                            nativeTowerSlots = new int[match.StructureCount]; Array.Fill(nativeTowerSlots,-1);
                            if (nativeFishFrames != null) nativeFishStatic = new List<NativeDecorPlacement>[match.NativePlan.Assembly.World.ChunkCount];
                            nativeStatic = BuildNativeDecor(match);
                        }
                    }
                    else if (match.UsesGeneratedSettlementLayout)
                    {
                        // Source courts select exact tower and house variants from the local decoration atlas.
                        nativeBodies=LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,false);
                        if (nativeBodies!=null)
                        {
                            nativeShadows=LocalClassicArchitecturePack.TryLoadNativeDecor(match.Environment.Season,true);
                            nativeMaterial=new Material(shader) { name="Generated settlement side houses",enableInstancing=true,mainTexture=nativeBodies.Texture };
                            nativeMaterial.SetFloat("_TeamRemap",0); nativeMaterial.SetFloat("_IndexedTeam",1);
                            nativeMaterial.SetFloat("_RememberedShade",1);
                            if (nativeShadows!=null)
                            {
                                nativeShadowMaterial=new Material(shader) { name="Generated settlement house shadows",enableInstancing=true,
                                    mainTexture=nativeShadows.Texture,renderQueue=2440 };
                                nativeShadowMaterial.SetFloat("_AtlasShadow",1); nativeShadowMaterial.SetFloat("_ZWrite",0);
                                nativeShadowMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                                nativeShadowMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                            }
                            nativeVillageSlots=new int[match.SettlementCount]; Array.Fill(nativeVillageSlots,-1);
                            nativeTowerSlots=new int[match.StructureCount]; Array.Fill(nativeTowerSlots,-1);
                            if (sourceCourts)
                                for (int id = 0; id < match.StructureCount; id++)
                                {
                                    var tower = match.StructureAt(id);
                                    if (tower.Kind == ClassicStructureKind.Tower && tower.TownSourceClass != null)
                                        nativeTowerSlots[id] = nativeBodies.Find(tower.TownSourceClass);
                                }
                            nativeStatic=BuildGeneratedVillageDecor(match);
                        }
                    }
                }
                material.SetFloat("_RememberedShade", 1);
                card = ClassicFoliageArt.CreateCard();
            }
            catch
            {
                if (material != null) UnityEngine.Object.Destroy(material);
                if (wallMaterial != null) UnityEngine.Object.Destroy(wallMaterial);
                if (wallShadowMaterial != null) UnityEngine.Object.Destroy(wallShadowMaterial);
                wallBodies?.Dispose(); wallSilhouettes?.Dispose();
                if (serviceMaterial != null) UnityEngine.Object.Destroy(serviceMaterial);
                if (serviceShadowMaterial != null) UnityEngine.Object.Destroy(serviceShadowMaterial);
                serviceBodies?.Dispose(); serviceShadows?.Dispose();
                if (nativeMaterial != null) UnityEngine.Object.Destroy(nativeMaterial);
                if (nativeShadowMaterial != null) UnityEngine.Object.Destroy(nativeShadowMaterial);
                if (nativeFishMaterial != null) UnityEngine.Object.Destroy(nativeFishMaterial);
                if (nativeMotionMaterial != null) UnityEngine.Object.Destroy(nativeMotionMaterial);
                if (nativeVegetationMaterial != null) UnityEngine.Object.Destroy(nativeVegetationMaterial);
                if (nativeWreckBodyMaterial != null) UnityEngine.Object.Destroy(nativeWreckBodyMaterial);
                if (nativeWreckReflectionMaterial != null) UnityEngine.Object.Destroy(nativeWreckReflectionMaterial);
                if (nativeWreckShadowMaterial != null) UnityEngine.Object.Destroy(nativeWreckShadowMaterial);
                nativeBodies?.Dispose(); nativeShadows?.Dispose(); nativeFish?.Dispose(); nativeMotion?.Dispose(); nativeWreck?.Dispose(); nativeVegetation?.Dispose();
                shadowPack?.Dispose();
                local?.Dispose();
                throw;
            }
        }

        /// <summary>Use an immutable visual style: neutral sites receive a deterministic provisional variant.</summary>
        public static int FoundingNation(int id, int homeFaction) =>
            homeFaction == 0 || homeFaction == 1 ? homeFaction : id & 1;

        /// <summary>Resolve the padded atlas rectangle using the founding style, never the current owner.</summary>
        public static Vector4 Frame(SettlementKind kind, int nation)
        {
            int column = kind == SettlementKind.GallicOutpost || kind == SettlementKind.RomanOutpost ? 1 : Mathf.Clamp((int)kind, 0, 2);
            int row = kind == SettlementKind.GallicOutpost ? 0 : kind == SettlementKind.RomanOutpost || nation == 1 ? 1 : 0;
            return new Vector4((column * Cell + .5f) / AtlasWidth, (AtlasHeight - (row + 1) * Cell + .5f) / AtlasHeight,
                (Cell - 1f) / AtlasWidth, (Cell - 1f) / AtlasHeight);
        }

        /// <summary>Enable a site only when it has no authored mesh override.</summary>
        public void EnableSite(int index) => enabledSites[index] = true;

        /// <summary>Query whether a site's presentation is handled by the atlas rather than the legacy root.</summary>
        public bool Handles(int index) => index >= 0 && index < enabledSites.Length && enabledSites[index];

        /// <summary>Whether the optional local atlas supplies all four generated village wings.</summary>
        internal bool HasGeneratedVillageWings(int site) =>
            nativeVillageSlots!=null && (uint)site<nativeVillageSlots.Length && nativeVillageSlots[site]>=0;

        /// <summary>Keep the rendered center on its physical building, not the logical entrance.</summary>
        internal static Position CenterVisualPosition(Match match, SettlementState state) =>
            match.UsesGeneratedSettlementLayout && match.StructuresEnabled && state.Kind!=SettlementKind.Shipyard
                ? GeneratedSettlementLayout.CenterBuildingPosition(state.Position) : state.Position;

        /// <summary>Preserve the prototype settlement envelope; the painted card includes foreground and roof height.</summary>
        public static float CardSize(SettlementKind kind) =>
            (kind == SettlementKind.City ? 10f : kind == SettlementKind.Fortress ? 7f : 4f) * 1.72f;

        /// <summary>Anchor to the foreground edge of the footprint so the card does not disappear into flat terrain.</summary>
        public static Vector3 Anchor(Vector3 center, SettlementKind kind, Camera camera)
        {
            Vector3 forward = camera.transform.forward;
            forward.y = 0;
            return center - forward.normalized * (CardSize(kind) * .411f) + Vector3.up * .08f;
        }

        /// <summary>Place tactical labels above the card, retaining strategic label behavior elsewhere.</summary>
        public static Vector3 LabelAnchor(Vector3 center, SettlementKind kind, Camera camera) =>
            Anchor(center, kind, camera) + camera.transform.up * (CardSize(kind) * .80f);

        /// <summary>Use the actual cropped body top when local architecture is active.</summary>
        internal Vector3 SiteLabel(int index, Vector3 center, SettlementKind kind, Camera camera) =>
            nativeVillageSlots != null && nativeVillageSlots[index] >= 0 ?
                nativeBodies.At(nativeVillageSlots[index]).Label(center + Vector3.up * bodyLift,camera,nativeBodies.PixelsPerUnit / VisualScale) :
            local == null ? LabelAnchor(center, kind, camera) :
                local.At(LocalClassicArchitecturePack.SiteIndex(kind, nations[index])).Label(center + Vector3.up * bodyLift, camera, CourtPixels(kind));

        /// <summary>Submit visible known settlements in one bounded batch; remembered ownership is respected.</summary>
        private readonly List<(int structure, int site, Matrix4x4 matrix, ClassicBuildingHitMask mask, Vector4 frame)> buildingPickCards =
            new List<(int, int, Matrix4x4, ClassicBuildingHitMask, Vector4)>();

        private readonly HashSet<int> pickableStructures = new HashSet<int>();
        private readonly HashSet<int> pickableSites = new HashSet<int>();

        /// <summary>Track actual submitted sprite bodies independently from label placement.</summary>
        private void RegisterBuildingCard(int structure,int site,Matrix4x4 matrix,ClassicBuildingHitMask mask,Vector4 frame)
        {
            buildingPickCards.Add((structure,site,matrix,mask,frame));
            if (structure>=0) pickableStructures.Add(structure);
            if (site>=0) pickableSites.Add(site);
        }
        internal bool HasBuildingCard(int structure) => pickableStructures.Contains(structure);
        internal bool HasSiteCard(int site) => pickableSites.Contains(site);

        /// <summary>Project the actual body quad, excluding separate shadows and ground layers.</summary>
        internal static bool HitBuildingCard(Camera camera, Matrix4x4 matrix, Vector2 point, out float depth) =>
            HitBuildingCard(camera,matrix,point,null,default,out depth);

        internal static bool HitBuildingCard(Camera camera, Matrix4x4 matrix, Vector2 point, ClassicBuildingHitMask mask,Vector4 frame,out float depth)
        {
            Vector3 a = camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(-.5f,-.125f,0)));
            Vector3 b = camera.WorldToScreenPoint(matrix.MultiplyPoint3x4(new Vector3(.5f,.875f,0)));
            depth = a.z;
            var rect=Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
            if (depth<=0 || !rect.Contains(point)) return false;
            return mask==null || mask.Contains(frame,new Vector2((point.x-rect.xMin)/rect.width,(point.y-rect.yMin)/rect.height));
        }

        /// <summary>Resolve overlapping submitted building cards by the nearest sprite depth.</summary>
        internal bool TryPickBuilding(Match match, Camera camera, Vector2 point, out int structure, out int site)
        {
            structure = site = -1;
            float best = float.PositiveInfinity;
            foreach (var card in buildingPickCards)
            {
                bool visibleStructure = card.structure >= 0 && match.CanSeeStructure(0,card.structure);
                bool knownSite = card.site >= 0 && match.TryGetKnownSettlement(0,card.site,out _,out _);
                if (!visibleStructure && !knownSite) continue;
                if (!HitBuildingCard(camera,card.matrix,point,card.mask,card.frame,out float depth) || depth >= best) continue;
                best = depth; structure = visibleStructure ? card.structure : -1; site = knownSite ? card.site : -1;
            }
            return structure >= 0 || site >= 0;
        }

        internal ClassicBuildingHitMask OverviewMask(Texture2D atlas) =>
            atlas != null && nativeBodies?.Texture == atlas ? nativeBodies.HitMask :
            atlas != null && local?.Texture == atlas ? local.HitMask : null;

        /// <summary>Reuse the locally imported miniature building art for strategic markers and missing HUD portraits.</summary>
        internal bool TryStrategicSiteArt(int site,SettlementKind kind,out Texture2D texture,out Rect uv,out float aspect)
        {
            texture=null; uv=default; aspect=1f;
            if ((uint)site >= (uint)nations.Length) return false;
            if (kind == SettlementKind.Shipyard) return false;
            if (nativeVillageSlots!=null && nativeVillageSlots[site]>=0)
                return TryAtlasCrop(nativeBodies,nativeVillageSlots[site],out texture,out uv,out aspect);
            return TryAtlasCrop(local,LocalClassicArchitecturePack.SiteIndex(kind,nations[site]),out texture,out uv,out aspect);
        }

        internal bool TryCampArt(out Texture2D texture,out Rect uv,out float aspect) =>
            TryAtlasCrop(local,LocalClassicArchitecturePack.TeutonCampIndex,out texture,out uv,out aspect);

        internal bool TryCaveArt(ClassicCaveFacing facing,out Texture2D texture,out Rect uv,out float aspect) =>
            TryAtlasCrop(local,facing == ClassicCaveFacing.SouthWest ? LocalClassicArchitecturePack.CaveSouthWestIndex :
                LocalClassicArchitecturePack.CaveSouthEastIndex,out texture,out uv,out aspect);

        /// <summary>Test the visible native cave body using its exact alpha mask.</summary>
        internal bool HitCave(Camera camera,ChunkTerrainRenderer chunks,ClassicCaveDefinition cave,Vector2 point)
        {
            if (!UsesLocalMapObjects || chunks == null || !chunks.IsVisible(cave.Position)) return false;
            var entry=local.At(cave.Facing == ClassicCaveFacing.SouthWest ? LocalClassicArchitecturePack.CaveSouthWestIndex :
                LocalClassicArchitecturePack.CaveSouthEastIndex);
            Vector3 center=new Vector3(cave.Position.X/1000f,chunks.GroundHeight(cave.Position),cave.Position.Z/1000f);
            return HitBuildingCard(camera,entry.Matrix(center+Vector3.up*bodyLift,camera,EffectivePixelsPerUnit),
                point,local.HitMask,entry.Frame(local.Width,local.Height),out _);
        }

        private static bool TryAtlasCrop(LocalClassicArchitecturePack pack,int index,out Texture2D texture,out Rect uv,out float aspect)
        {
            texture=null; uv=default; aspect=1f;
            if (pack==null || index<0 || index>=pack.EntryCount) return false;
            var entry=pack.At(index);
            var frame=entry.Frame(pack.Width,pack.Height);
            texture=pack.Texture;
            uv=new Rect(frame.x,frame.y,frame.z,frame.w);
            aspect=entry.width/(float)Mathf.Max(1,entry.height);
            return texture!=null;
        }

        /// <summary>Apply the same alpha-mask test as the native visible camp body.</summary>
        internal bool HitTeutonCamp(Camera camera,ChunkTerrainRenderer chunks,Position position,Vector2 point)
        {
            if (!UsesLocalMapObjects || chunks==null || !chunks.IsVisible(position)) return false;
            var entry=local.At(LocalClassicArchitecturePack.TeutonCampIndex);
            Vector3 center=new Vector3(position.X/1000f,chunks.GroundHeight(position),position.Z/1000f);
            return HitBuildingCard(camera,entry.Matrix(center+Vector3.up*bodyLift,camera,EffectivePixelsPerUnit),
                point,local.HitMask,entry.Frame(local.Width,local.Height),out _);
        }

        private int highlightedStructure = -1, highlightedSite = -1, flashingSite = -1, flashingStructure = -1;

        /// <summary>Negative alpha marks the selected architecture body; positive alpha retains fog-memory shading.</summary>
        private float BuildingTintAlpha(int structure,int site,bool remembered=false) =>
            remembered ? 1f : (flashingSite >= 0 && site == flashingSite || flashingStructure >= 0 && structure == flashingStructure ||
                highlightedStructure >= 0 && structure == highlightedStructure ||
                highlightedStructure < 0 && highlightedSite >= 0 && site == highlightedSite) ? -1f : 0f;

        /// <summary>Encode ownership separately from the remembered/selected alpha state.
        /// The shader uses a restrained color accent on otherwise unmarked opaque building pixels.</summary>
        internal static float EconomicBuildingTint(float state,SettlementState site) =>
            site.Owner>=0 && (site.Kind==SettlementKind.Village || ClassicEconomy.IsOutpost(site.Kind)) ?
                (state<0 ? state-2f : state+2f) : state;

        internal void Render(Match match, Camera camera, ChunkTerrainRenderer chunks, bool strategic, float spriteDepthScale = 1f, bool reducedMotion = false,
            int selectedStructure = -1,int selectedSite = -1,int flashSite = -1,int hoverCave = -1)
        {
            VisibleCount = VisibleDirectionalWallCount = VisibleServiceCount = VisibleGateCount = VisibleOpenGateCount = VisibleNativeDecorCount = VisibleAnimatedFishCount = VisibleAnimatedWreckCount = VisibleAnimatedVegetationCount = 0;
            int count=0, shadowCount=0;
            VisibleCenterLayerCount=0;
            visibleLayeredCenters.Clear();
            buildingPickCards.Clear(); pickableStructures.Clear(); pickableSites.Clear();
            highlightedStructure=selectedStructure; highlightedSite=selectedSite;
            flashingSite = -1; flashingStructure = -1;
            if (strategic && !match.ClassicRules) return;
            // Keep walls and interior services visible behind the HUD's centered silhouettes.
            bool overview = strategic && local != null;
            if (flashSite >= 0 && match.TryGetKnownSettlement(0,flashSite,out _,out bool visible) && visible)
            { flashingSite = flashSite; flashingStructure = match.SettlementCenterAt(flashSite); }
            for (int i = 0; i < match.SettlementCount; i++)
            {
                if (overview || !Handles(i) || nativeVillageSlots != null && nativeVillageSlots[i] >= 0 || !match.TryGetKnownSettlement(0, i, out SettlementState state, out bool current) ||
                    !chunks.IsVisible(state.Position)) continue;
                float size = CardSize(state.Kind) * (generatedCourts && Match.IsTownHall(state.Kind) ? .64f : 1f);
                Position visualPosition=CenterVisualPosition(match,state);
                Vector3 center = new Vector3(visualPosition.X / 1000f, chunks.GroundHeight(visualPosition), visualPosition.Z / 1000f);
                Vector3 anchor = Anchor(center, state.Kind, camera);
                LocalClassicArchitecturePack.Entry entry = local?.At(LocalClassicArchitecturePack.SiteIndex(state.Kind, nations[i]));
                if (entry != null)
                {
                    anchor = center + Vector3.up * bodyLift;
                    size = 2f * Mathf.Max(Mathf.Max(Mathf.Abs(entry.left), Mathf.Abs(entry.left + entry.width)),
                        Mathf.Max(Mathf.Abs(entry.top), Mathf.Abs(entry.top + entry.height))) / CourtPixels(state.Kind);
                }
                int style=LocalClassicArchitecturePack.SiteIndex(state.Kind,nations[i]);
                bool layered = CenterLayerPreview && entry != null && style < 4;
                // Independent layers can extend farther than the composite fallback crop.
                if (layered) size = Mathf.Max(size, 2f * centerLayers.MaximumCropRadius * VisualScale);
                if (shadowAtlas != null && camera.transform.forward.y < -.05f)
                    size = Mathf.Max(size, 2f * architectureShadowRadius * VisualScale + .1f);
                Vector3 viewport = camera.WorldToViewportPoint(anchor);
                float yMargin = size / (2f * camera.orthographicSize);
                float xMargin = yMargin / Mathf.Max(.01f, camera.aspect);
                if (viewport.z <= 0 || viewport.x < -xMargin || viewport.x > 1 + xMargin ||
                    viewport.y < -yMargin || viewport.y > 1 + yMargin) continue;
                VisibleCount++;
                if (layered)
                    visibleLayeredCenters.Add(i);
                else
                {
                    cards[count] = entry == null ? Matrix4x4.TRS(anchor, camera.transform.rotation, Vector3.one * size)
                        : entry.Matrix(anchor, camera, CourtPixels(state.Kind));
                    frames[count] = entry == null ? Frame(state.Kind, nations[i]) : entry.Frame(local.Width, local.Height);
                    RegisterBuildingCard(match.SettlementCenterAt(i),i,cards[count],local?.HitMask ?? packagedHitMask,frames[count]);
                    Color tint = ClassicPlayerColors.At(match,state.Owner);
                    tints[count++] = new Vector4(tint.r,tint.g,tint.b,EconomicBuildingTint(BuildingTintAlpha(match.SettlementCenterAt(i),i,!current && spriteDepthScale < 1f),state));
                }
                if (shadowAtlas != null && camera.transform.forward.y < -.05f)
                {
                    int slot = LocalClassicArchitecturePack.SiteIndex(state.Kind,nations[i]);
                    shadowCards[shadowCount] = LocalClassicShadowPack.GroundMatrix(shadowAtlas.Data.entries[slot],
                        center + Vector3.up*.025f,camera,CourtPixels(state.Kind));
                    shadowFrames[shadowCount++] = shadowAtlas.Frames[slot];
                }
                if (count == Capacity || shadowCount == Capacity)
                {
                    FlushFortifications(camera,spriteDepthScale,count,shadowCount);
                    count=shadowCount=0;
                }
            }
            FlushFortifications(camera,spriteDepthScale,count,shadowCount);
            RenderCenterLayers(match,camera,chunks,spriteDepthScale);
            RenderFortifications(match,camera,chunks,spriteDepthScale);
            if (!overview) RenderMapObjects(match,camera,chunks,spriteDepthScale,hoverCave);
            RenderServices(match,camera,chunks,spriteDepthScale);
            RenderNativeDecor(match,camera,chunks,spriteDepthScale,reducedMotion || strategic,overview);
        }

        /// <summary>Render the already exported independent original fortification cards in bounded batches.</summary>
        /// <summary>Draw the source floor before shadows, and opaque layers at their separate sort origins.
        /// Queue ordering and depth offsets are comparison policies, not a decoded CK compositor.</summary>
        private void RenderCenterLayers(Match match,Camera camera,ChunkTerrainRenderer chunks,float depthScale)
        {
            if (!CenterLayerPreview || visibleLayeredCenters.Count == 0) return;
            for (int pass=0;pass<2;pass++)
            {
                bool floor=pass==0;
                Material draw=floor ? centerFloorMaterial : centerBodyMaterial;
                int count=0;
                foreach (int i in visibleLayeredCenters)
                {
                    if (!match.TryGetKnownSettlement(0,i,out SettlementState state,out bool current)) continue;
                    int style=LocalClassicArchitecturePack.SiteIndex(state.Kind,nations[i]);
                    int start=LocalClassicArchitecturePack.CenterLayerStart(style);
                    int layers=LocalClassicArchitecturePack.CenterLayerCount(style);
                    Position visualPosition=CenterVisualPosition(match,state);
                    Vector3 center=new Vector3(visualPosition.X/1000f,chunks.GroundHeight(visualPosition),visualPosition.Z/1000f);
                    Color tint=ClassicPlayerColors.At(match,state.Owner);
                    for (int j=0;j<layers;j++)
                    {
                        var e=centerLayers.At(start+j);
                        if ((e.layerZ==500)!=floor) continue;
                        cards[count]=e.Matrix(center+Vector3.up*bodyLift,camera,CourtPixels(state.Kind),!floor);
                        frames[count]=e.Frame(centerLayers.Width,centerLayers.Height);
                        if (!floor) RegisterBuildingCard(match.SettlementCenterAt(i),i,cards[count],centerLayers.HitMask,frames[count]);
                        tints[count++]=new Vector4(tint.r,tint.g,tint.b,floor ? (!current && depthScale<1f ? 1f : 0f) : EconomicBuildingTint(BuildingTintAlpha(match.SettlementCenterAt(i),i,!current && depthScale<1f),state));
                        VisibleCenterLayerCount++;
                        if (count==Capacity) { FlushLayerBatch(camera,depthScale,count,0,draw,null); count=0; }
                    }
                }
                FlushLayerBatch(camera,depthScale,count,0,draw,null);
            }
        }

        private void RenderFortifications(Match match, Camera camera, ChunkTerrainRenderer chunks, float depthScale)
        {
            if (local == null || !match.StructuresEnabled) return;
            int count = 0, shadows = 0;
            for (int i = 0; i < match.StructureCount; i++)
            {
                var s = match.StructureAt(i);
                if (!s.Alive || !match.CanSeeStructure(0,i) || !chunks.IsVisible(s.Position)) continue;
                if (nativeTowerSlots != null && i < nativeTowerSlots.Length && nativeTowerSlots[i] >= 0) continue;
                int baseIndex = s.Kind == ClassicStructureKind.Tower ? 6 : s.Kind == ClassicStructureKind.Wall ? 8 : s.Kind == ClassicStructureKind.Gate ? 10 : -1;
                if (baseIndex < 0 || s.Site < 0 || UsesDirectionalWalls &&
                    (s.Kind == ClassicStructureKind.Wall || s.Kind == ClassicStructureKind.Gate && (wallBodies.IsLayered || match.NativePlan != null || s.GeneratedSpan>0))) continue;
                int nation = match.TryGetNativeStructureSource(i,out var source)
                    ? LocalClassicArchitecturePack.NativeFortificationNation(source.Source.ClassName) : -1;
                int slot = baseIndex + (nation >= 0 ? nation : nations[s.Site]);
                Vector3 center = new Vector3(s.Position.X/1000f,chunks.GroundHeight(s.Position),s.Position.Z/1000f);
                var entry = local.At(slot);
                cards[count] = entry.Matrix(center+Vector3.up*bodyLift,camera,sourceCourts ? SourcePixels : EffectivePixelsPerUnit);
                frames[count] = entry.Frame(local.Width,local.Height);
                RegisterBuildingCard(i,-1,cards[count],local.HitMask,frames[count]);
                Color tint = ClassicPlayerColors.At(match,match.StructureOwner(i));
                tints[count++] = new Vector4(tint.r,tint.g,tint.b,EconomicBuildingTint(BuildingTintAlpha(i,-1),match.SettlementAt(s.Site)));
                if (shadowAtlas != null && camera.transform.forward.y < -.05f)
                {
                    shadowCards[shadows] = LocalClassicShadowPack.GroundMatrix(shadowAtlas.Data.entries[slot],center+Vector3.up*.025f,camera,sourceCourts ? SourcePixels : EffectivePixelsPerUnit);
                    shadowFrames[shadows++] = shadowAtlas.Frames[slot];
                }
                if (count == Capacity) { FlushFortifications(camera,depthScale,count,shadows); count = shadows = 0; }
            }
            FlushFortifications(camera,depthScale,count,shadows);
            if (UsesDirectionalWalls) RenderDirectionalWalls(match,camera,chunks,depthScale);
        }

        /// <summary>Choose an undirected short-wall sample from the four source connection axes.
        /// Screen-axis interpretation and the current prototype perimeter are provisional.</summary>
        internal static int ShortWallIndex(int nation, Vector2 projectedAxis)
        {
            if (projectedAxis.sqrMagnitude < .000001f) return nation == 1 ? 16 : 0;
            int axis = ((Mathf.RoundToInt(Mathf.Atan2(projectedAxis.y,projectedAxis.x)*Mathf.Rad2Deg/45f)%4)+4)%4;
            int direction = axis == 0 ? 2 : axis == 1 ? 1 : axis == 2 ? 0 : 3;
            return (nation == 1 ? 16 : 0) + direction;
        }

        /// <summary>Choose a native long-gate direction from the four undirected source connection axes.
        /// The current sample axis and projection are still provisional.</summary>
        internal static int LongGateIndex(int nation, Vector2 projectedAxis)
        {
            Vector2 axis = projectedAxis.normalized;
            int direction = 0;
            float best = -1;
            for (int i = 0; i < 4; i++)
            {
                Vector2 native = i == 0 ? new Vector2(1,2) : i == 1 ? new Vector2(2,1) :
                    i == 2 ? new Vector2(2,-1) : new Vector2(1,-2);
                float score = Mathf.Abs(Vector2.Dot(axis,native.normalized));
                if (score > best) { best = score; direction = i; }
            }
            return (nation == 1 ? 24 : 8) + direction;
        }

        /// <summary>Gallic middle panels remain visible at full lift; Roman bars may be concealed.</summary>
        internal static bool GateLayerVisible(bool open, int layerIndex, bool gallic = false) =>
            gallic || !open || layerIndex != 3;

        /// <summary>Lift the Gallic panel along projected world vertical without changing its size,
        /// rotation or relative sprite depth. Top-down strategic views have no projected vertical lift.</summary>
        internal static Matrix4x4 GallicGatePanelMatrix(Matrix4x4 closed, Vector3 cameraUp, float opening) =>
            Matrix4x4.Translate(cameraUp * (Mathf.Clamp01(opening) * 1.5f * Mathf.Max(0f,cameraUp.y))) * closed;

        /// <summary>Animate the separately exported panel only; legacy fused art cannot expose an independent door.</summary>
        internal static float GatePanelOpening(bool open, int changedTick, int tick)
        {
            if (changedTick <= 0) return open ? 1f : 0f;
            float t = Mathf.Clamp01((tick-changedTick) / (Match.TicksPerSecond * .4f));
            t = t*t*(3f-2f*t);
            return open ? t : 1f-t;
        }

        /// <summary>Render planned wall axes independently while retaining authored class slots.</summary>
        private void RenderDirectionalWalls(Match match, Camera camera, ChunkTerrainRenderer chunks, float depthScale)
        {
            Vector2 axisX = new Vector2(camera.transform.right.x,-camera.transform.up.x);
            Vector2 axisZ = new Vector2(camera.transform.right.z,-camera.transform.up.z);
            int count = 0, shadows = 0;
            for (int i = 0; i < match.StructureCount; i++)
            {
                var s = match.StructureAt(i);
                bool gate = s.Kind == ClassicStructureKind.Gate && (wallBodies.IsLayered || match.NativePlan != null || s.GeneratedSpan>0);
                if ((!gate && s.Kind != ClassicStructureKind.Wall) || !s.Alive || s.Site < 0 ||
                    !match.CanSeeStructure(0,i) || !chunks.IsVisible(s.Position)) continue;
                // Original long-wall classes are native CVXGate subclasses. Native animation timing is not decoded.
                int slot = match.TryGetNativeStructureSource(i,out var source) ? NativeWorldAssembly.NativeWallSlot(source.Source.ClassName)
                    : gate ? LongGateIndex(nations[s.Site],s.GeneratedAlongZ?axisZ:axisX) :
                        ShortWallIndex(nations[s.Site],s.GeneratedAlongZ?axisZ:axisX);
                if (s.TownSourceClass != null) slot = NativeWorldAssembly.NativeWallSlot(s.TownSourceClass);
                if (slot<0) continue;
                Vector3 center = new Vector3(s.Position.X/1000f,chunks.GroundHeight(s.Position),s.Position.Z/1000f);
                Color tint = ClassicPlayerColors.At(match,match.StructureOwner(i));
                if (!gate) VisibleDirectionalWallCount++;
                else { VisibleGateCount++; if (s.GateOpen) VisibleOpenGateCount++; }
                int start = wallBodies.IsLayered ? LocalClassicArchitecturePack.WallLayerStart(slot) : slot;
                int layers = wallBodies.IsLayered ? LocalClassicArchitecturePack.WallLayerCount(slot) : 1;
                // A structure's layers fit in one batch; its union shadow is submitted only once.
                if (count + layers > Capacity || shadows == Capacity)
                { FlushDirectionalWalls(camera,depthScale,count,shadows); count = shadows = 0; }
                for (int layer = 0; layer < layers; layer++)
                {
                    var entry = wallBodies.At(start+layer);
                    bool panel = gate && wallBodies.IsLayered && entry.layerIndex == 3;
                    float opening = panel ? GatePanelOpening(s.GateOpen,s.GateTransitionTick,match.Tick) : 0f;
                    bool gallic = slot < 16;
                    if (panel && !GateLayerVisible(opening >= 1f,entry.layerIndex,gallic)) continue;
                    cards[count] = entry.Matrix(center+Vector3.up*bodyLift,camera,sourceCourts ? SourcePixels : EffectivePixelsPerUnit,wallBodies.IsLayered);
                    if (panel)
                    {
                        if (gallic) cards[count] = GallicGatePanelMatrix(cards[count],camera.transform.up,opening);
                        else cards[count] = Matrix4x4.Translate(Vector3.up*(opening*1.5f))*cards[count];
                    }
                    frames[count] = entry.Frame(wallBodies.Width,wallBodies.Height);
                    RegisterBuildingCard(i,-1,cards[count],wallBodies.HitMask,frames[count]);
                    tints[count++] = new Vector4(tint.r,tint.g,tint.b,EconomicBuildingTint(BuildingTintAlpha(i,-1),match.SettlementAt(s.Site)));
                }
                if (camera.transform.forward.y < -.05f)
                {
                    var se = wallSilhouettes.At(slot);
                    shadowCards[shadows] = se.GroundMatrix(center+Vector3.up*.025f,camera,sourceCourts ? SourcePixels : EffectivePixelsPerUnit);
                    shadowFrames[shadows++] = se.Frame(wallSilhouettes.Width,wallSilhouettes.Height);
                }
                if (count == Capacity) { FlushDirectionalWalls(camera,depthScale,count,shadows); count = shadows = 0; }
            }
            FlushDirectionalWalls(camera,depthScale,count,shadows);
        }

        /// <summary>Submit body and silhouette atlases independently using the existing bounded scratch buffers.</summary>
        private void FlushDirectionalWalls(Camera camera,float depthScale,int count,int shadows) =>
            FlushLayerBatch(camera,depthScale,count,shadows,wallMaterial,wallShadowMaterial);

        /// <summary>Submit layer and shadow batches without allocating per structure.</summary>
        private void FlushLayerBatch(Camera camera,float depthScale,int count,int shadows,Material body,Material silhouette)
        {
            if (shadows > 0)
            {
                block.Clear(); block.SetVectorArray("_Frame",shadowFrames);
                Graphics.DrawMeshInstanced(card,0,silhouette,shadowCards,shadows,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            }
            if (count == 0) return;
            block.Clear(); block.SetVectorArray("_Frame",frames); block.SetVectorArray("_Tint",tints);
            body.SetFloat("_SpriteDepthScale",depthScale);
            Graphics.DrawMeshInstanced(card,0,body,cards,count,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
        }


        /// <summary>Render the five source-backed services at their authoritative simulation positions.
        /// Authored services use their exact source class; generated services use the settlement style.</summary>
        private void RenderServices(Match match, Camera camera, ChunkTerrainRenderer chunks, float depthScale)
        {
            if (!UsesServiceLayers || !match.StructuresEnabled) return;
            int count = 0, shadows = 0;
            for (int i = 0; i < match.StructureCount; i++)
            {
                var s = match.StructureAt(i);
                if (!s.Alive || s.Site < 0 || !match.CanSeeStructure(0,i) || !chunks.IsVisible(s.Position)) continue;
                int slot = match.TryGetNativeStructureSource(i,out var source)
                    ? LocalClassicArchitecturePack.NativeServiceSlot(source.Source.ClassName)
                    : LocalClassicArchitecturePack.ServiceSlot(s.Kind,nations[s.Site]);
                if (s.TownSourceClass != null) slot = LocalClassicArchitecturePack.NativeServiceSlot(s.TownSourceClass);
                if (slot < 0) continue;
                // Shared scale for every layer, shadow and registered picking matrix.
                float servicePixels = sourceCourts ? SourcePixels : generatedCourts ? EffectivePixelsPerUnit / .56f : EffectivePixelsPerUnit;
                int layers = LocalClassicArchitecturePack.ServiceLayerCount(slot);
                if (count + layers > Capacity || shadows == Capacity)
                {
                    FlushLayerBatch(camera,depthScale,count,shadows,serviceMaterial,serviceShadowMaterial);
                    count = shadows = 0;
                }
                Vector3 center = new Vector3(s.Position.X/1000f,chunks.GroundHeight(s.Position),s.Position.Z/1000f);
                Color tint = ClassicPlayerColors.At(match,match.StructureOwner(i));
                int start = LocalClassicArchitecturePack.ServiceLayerStart(slot);
                for (int layer = 0; layer < layers; layer++)
                {
                    var entry = serviceBodies.At(start+layer);
                    cards[count] = entry.Matrix(center+Vector3.up*bodyLift,camera,servicePixels,true);
                    frames[count] = entry.Frame(serviceBodies.Width,serviceBodies.Height);
                    RegisterBuildingCard(i,-1,cards[count],serviceBodies.HitMask,frames[count]);
                    tints[count++] = new Vector4(tint.r,tint.g,tint.b,EconomicBuildingTint(BuildingTintAlpha(i,-1),match.SettlementAt(s.Site)));
                }
                int shadow = LocalClassicArchitecturePack.ServiceShadowSlot(slot);
                if (shadow >= 0 && camera.transform.forward.y < -.05f)
                {
                    var entry = serviceShadows.At(shadow);
                    shadowCards[shadows] = entry.GroundMatrix(center+Vector3.up*.025f,camera,servicePixels);
                    shadowFrames[shadows++] = entry.Frame(serviceShadows.Width,serviceShadows.Height);
                }
                VisibleServiceCount++;
            }
            FlushLayerBatch(camera,depthScale,count,shadows,serviceMaterial,serviceShadowMaterial);
        }

        /// <summary>Resolve static object crops once and group placements by the original chunk.</summary>
        private List<NativeDecorPlacement>[] BuildNativeDecor(Match match)
        {
            var assembly = match.NativePlan.Assembly;
            var lists = new List<NativeDecorPlacement>[assembly.World.ChunkCount];
            var grid = assembly.Source.Grid(NativeGridLayer.Decoration);
            var bodies = new int[256]; var shadows = new int[256];
            for (int type=0; type<256; type++)
            {
                string key = "decor-" + type.ToString("D3",CultureInfo.InvariantCulture);
                bodies[type] = nativeBodies.Find(key); shadows[type] = nativeShadows?.Find(key) ?? -1;
            }
            for (int y=0;y<grid.Rows;y++)
            for (int x=0;x<grid.Columns;x++)
            {
                if (!NativeWorldAssembly.TryDecodeDecoration(grid.Sample(x,y),out int type,out int ox,out int oy)) continue;
                if (bodies[type] < 0) { MissingNativeDecorCount++; continue; }
                Add(assembly.Project(x*grid.Step+ox,y*grid.Step+oy),bodies[type],shadows[type]);
            }
            foreach (var obj in assembly.Objects)
            {
                bool village = obj.Role == NativeObjectRole.Center &&
                    (string.Equals(obj.Source.ClassName,"GVillage",StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(obj.Source.ClassName,"RVillage",StringComparison.OrdinalIgnoreCase));
                bool tower = obj.Role == NativeObjectRole.Tower;
                bool fish = string.Equals(obj.Source.ClassName,"Fish",StringComparison.OrdinalIgnoreCase);
                bool persistentHolder=obj.Role==NativeObjectRole.ItemHolder &&
                    (string.Equals(obj.Source.ClassName,"Witch hut",StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(obj.Source.ClassName,"Chest",StringComparison.OrdinalIgnoreCase));
                bool decoration = obj.Role == NativeObjectRole.House || obj.Role == NativeObjectRole.Decoration ||
                    obj.Role == NativeObjectRole.Landmark || fish || persistentHolder;
                if (!village && !tower && !decoration) continue;
                string key = obj.Source.ClassName.ToLowerInvariant();
                int body = nativeBodies.Find(key);
                if (body < 0) { MissingNativeDecorCount++; continue; }
                if (tower)
                {
                    if (match.TryGetNativeBinding(obj.Source.Id,out var binding) && binding.Kind == NativeBindingKind.Structure)
                        nativeTowerSlots[binding.RuntimeId] = body;
                    continue;
                }
                if (village)
                {
                    if (match.TryGetNativeSettlementCenter(obj.Source.Id,out int site))
                        nativeVillageSlots[site] = body;
                    continue;
                }
                if (obj.Source.HealthPercent == 0) continue;
                // An authored side house can share the same economic selection and owner as its village.
                int houseSite=-1;
                if (obj.Role==NativeObjectRole.House)
                {
                    if (obj.Source.SettlementId.HasValue && match.TryGetNativeSettlement(obj.Source.SettlementId.Value,out int linked) &&
                        match.SettlementAt(linked).Kind==SettlementKind.Village) houseSite=linked;
                    else if (!obj.Source.SettlementId.HasValue)
                    {
                        // Some authored houses have no explicit relationship; use a strictly local, deterministic fallback.
                        long best=8000L*8000;
                        for (int site=0;site<match.SettlementCount;site++)
                        {
                            var villageSite=match.SettlementAt(site);
                            if (villageSite.Kind!=SettlementKind.Village) continue;
                            long d=obj.Position.DistanceSquared(villageSite.Position);
                            if (d>=best) continue;
                            best=d; houseSite=site;
                        }
                    }
                }
                Add(obj.Position,body,nativeShadows?.Find(key) ?? -1,fish,obj.Source.DirectionX ?? 0,obj.Source.DirectionY ?? 0,houseSite);
            }
            return lists;

            void Add(Position position,int body,int shadow,bool visibleOnly=false,int directionX=0,int directionY=0,int site=-1)
            {
                int chunk = assembly.World.ChunkAt(position);
                var target = visibleOnly && nativeFishStatic != null ? nativeFishStatic :
                    nativeWreckStarts != null && nativeWreckStarts[body] >= 0 ? nativeWreckStatic :
                    nativeMotionStarts != null && nativeMotionStarts[body] >= 0 ? nativeMotionStatic : lists;
                if (target[chunk] == null) target[chunk] = new List<NativeDecorPlacement>();
                target[chunk].Add(new NativeDecorPlacement(position,body,shadow,visibleOnly,directionX,directionY,site));
            }
        }

        /// <summary>Construct independently spaced village wings from available local house cards.
        /// The main village and each wing share one settlement selection and one owner.</summary>
        private List<NativeDecorPlacement>[] BuildGeneratedVillageDecor(Match match)
        {
            var lists=new List<NativeDecorPlacement>[match.World.ChunkCount];
            string[] gaul={"ghouse1","ghouse2","ghouse3","ghouse4"};
            string[] roman={"rhouse03","rhouse05","rhouse06","rhouse03"};
            for (int site=0;site<match.SettlementCount;site++)
            {
                var state=match.SettlementAt(site);
                if (state.Kind!=SettlementKind.Village) continue;
                int center=nativeBodies.Find(nations[site]==1?"rvillage":"gvillage");
                if (center<0) continue; // Retain the existing composite village fallback.
                var keys=nations[site]==1?roman:gaul;
                if (sourceCourts)
                {
                    keys = new string[4];
                    for (int wing = 0; wing < keys.Length; wing++)
                        keys[wing] = GeneratedSettlementLayout.VillageHouseClass(site, wing);
                }
                bool complete=true;
                foreach (string key in keys) if (nativeBodies.Find(key)<0) { complete=false; break; }
                if (!complete) continue;
                nativeVillageSlots[site]=center;
                for (int i=0;i<keys.Length;i++)
                {
                    string key=keys[sourceCourts ? i : (i+site)%keys.Length];
                    Position p=GeneratedSettlementLayout.VillageHousePosition(state.Position,i,site,match.World.ClassicTowns);
                    int chunk=match.World.ChunkAt(p);
                    if (chunk<0) continue;
                    if (lists[chunk]==null) lists[chunk]=new List<NativeDecorPlacement>();
                    lists[chunk].Add(new NativeDecorPlacement(p,nativeBodies.Find(key),nativeShadows?.Find(key)??-1,false,0,0,site));
                }
            }
            return lists;
        }

        /// <summary>Render original static decorations and exact source tower/village variants without creating scene objects.</summary>
        private void RenderNativeDecor(Match match,Camera camera,ChunkTerrainRenderer chunks,float depthScale,bool reducedMotion,bool overview)
        {
            if (!UsesNativeDecor) return;
            int count=0, shadows=0;
            for (int chunk=0;chunk<nativeStatic.Length;chunk++)
            {
                if (nativeStatic[chunk] == null || !chunks.IsResidentVisible(chunk)) continue;
                foreach (var item in nativeStatic[chunk])
                {
                    if (overview && item.Site >= 0) continue;
                    FogState fog = match.Fog == null ? FogState.Visible : match.Fog.At(0,item.Position);
                    if (!DecorationVisible(fog,item.VisibleOnly)) continue;
                    if (item.Site>=0 && match.TryGetKnownSettlement(0,item.Site,out var site,out bool current))
                    {
                        Color tint=ClassicPlayerColors.At(match,site.Owner);
                        Add(item.Position,item.Body,item.Shadow,new Vector4(tint.r,tint.g,tint.b,
                            (!current || fog==FogState.Remembered) && depthScale<1f ? 1f : 0f),siteId:item.Site);
                    }
                    else Add(item.Position,item.Body,item.Shadow,new Vector4(1,1,1,fog == FogState.Remembered && depthScale < 1f ? 1f : 0f));
                }
            }
            for (int i=0;i<nativeTowerSlots.Length;i++)
            {
                int slot=nativeTowerSlots[i];
                if (slot < 0 || !match.CanSeeStructure(0,i)) continue;
                var structure=match.StructureAt(i);
                if (!structure.Alive || !chunks.IsVisible(structure.Position)) continue;
                Color tint=ClassicPlayerColors.At(match,match.StructureOwner(i));
                Add(structure.Position,slot,nativeShadows?.Find(nativeBodies.At(slot).id) ?? -1,new Vector4(tint.r,tint.g,tint.b,0),structureId:i);
            }
            for (int i=0;!overview && i<nativeVillageSlots.Length;i++)
            {
                int slot=nativeVillageSlots[i];
                if (slot < 0 || !Handles(i) || !match.TryGetKnownSettlement(0,i,out var state,out bool current) ||
                    !chunks.IsVisible(state.Position)) continue;
                Color tint=ClassicPlayerColors.At(match,state.Owner);
                Add(CenterVisualPosition(match,state),slot,nativeShadows?.Find(nativeBodies.At(slot).id) ?? -1,
                    new Vector4(tint.r,tint.g,tint.b,!current && depthScale < 1f ? 1f : 0f),siteId:i);
            }
            FlushLayerBatch(camera,depthScale,count,shadows,nativeMaterial,nativeShadowMaterial);
            count=shadows=0;
            if (nativeMotionStatic != null)
            {
                for (int chunk=0;chunk<nativeMotionStatic.Length;chunk++)
                {
                    if (nativeMotionStatic[chunk] == null || !chunks.IsResidentVisible(chunk)) continue;
                    foreach (var item in nativeMotionStatic[chunk])
                    {
                        FogState fog = match.Fog == null ? FogState.Visible : match.Fog.At(0,item.Position);
                        if (!DecorationVisible(fog,item.VisibleOnly)) continue;
                        int start = nativeMotionStarts[item.Body];
                        int frame = MotionFrame(start,nativeMotionRows[item.Body],match.Tick,reducedMotion || fog != FogState.Visible);
                        Add(item.Position,frame,item.Shadow,new Vector4(1,1,1,fog == FogState.Remembered && depthScale < 1f ? 1f : 0f),true);
                    }
                }
                FlushLayerBatch(camera,depthScale,count,shadows,nativeMotionMaterial,nativeShadowMaterial);
            }
            if (nativeVegetationStatic != null)
            {
                count=shadows=0;
                bool animate = VegetationPreview && !reducedMotion;
                for (int chunk=0;chunk<nativeVegetationStatic.Length;chunk++)
                {
                    if (nativeVegetationStatic[chunk] == null || !chunks.IsResidentVisible(chunk)) continue;
                    foreach (var item in nativeVegetationStatic[chunk])
                    {
                        FogState fog = match.Fog == null ? FogState.Visible : match.Fog.At(0,item.Position);
                        if (!DecorationVisible(fog,item.VisibleOnly)) continue;
                        int slot = animate ? nativeVegetationStarts[item.Body] +
                            VegetationPreviewRow(match.Tick,item.Position,fog != FogState.Visible) : item.Body;
                        Add(item.Position,slot,item.Shadow,new Vector4(1,1,1,fog == FogState.Remembered && depthScale < 1f ? 1f : 0f),vegetation:animate);
                        if (animate && fog == FogState.Visible) VisibleAnimatedVegetationCount++;
                    }
                }
                FlushLayerBatch(camera,depthScale,count,shadows,animate ? nativeVegetationMaterial : nativeMaterial,nativeShadowMaterial);
            }
            RenderNativeWrecks(match,camera,chunks,depthScale,reducedMotion);
            RenderNativeFish(match,camera,chunks,depthScale,reducedMotion);

            void Add(Position position,int body,int shadow,Vector4 tint,bool motion=false,bool vegetation=false,int structureId=-1,int siteId=-1)
            {
                var pack = vegetation ? nativeVegetation : motion ? nativeMotion : nativeBodies;
                var center=new Vector3(position.X/1000f,chunks.GroundHeight(position),position.Z/1000f);
                float density = sourceCourts && siteId >= 0 ? 1000f / (1.41421356f * GeneratedSettlementLayout.VillageScale * VisualScale) :
                    sourceCourts && structureId >= 0 ? SourcePixels : 0f;
                var entry=pack.At(body);
                cards[count]=entry.Matrix(center+Vector3.up*bodyLift,camera,density > 0 ? density : pack.PixelsPerUnit / VisualScale);
                frames[count]=entry.Frame(pack.Width,pack.Height);
                if (structureId >= 0 || siteId >= 0)
                {
                    RegisterBuildingCard(structureId,siteId,cards[count],pack.HitMask,frames[count]);
                    tint.w=BuildingTintAlpha(structureId,siteId,tint.w>0);
                    if (siteId>=0 && match.TryGetKnownSettlement(0,siteId,out var ownerSite,out _))
                        tint.w=EconomicBuildingTint(tint.w,ownerSite);
                }
                tints[count++]=tint;
                if (shadow >= 0 && nativeShadowMaterial != null && camera.transform.forward.y < -.05f)
                {
                    var se=nativeShadows.At(shadow);
                    shadowCards[shadows]=se.GroundMatrix(center+Vector3.up*.025f,camera,density > 0 ? density : nativeShadows.PixelsPerUnit / VisualScale);
                    shadowFrames[shadows++]=se.Frame(nativeShadows.Width,nativeShadows.Height);
                }
                VisibleNativeDecorCount++;
                if (count == Capacity)
                {
                    FlushLayerBatch(camera,depthScale,count,shadows,vegetation ? nativeVegetationMaterial : motion ? nativeMotionMaterial : nativeMaterial,nativeShadowMaterial);
                    count=shadows=0;
                }
            }
        }

        /// <summary>Retain the same exploration policy for static decorations and optional animation atlases.</summary>
        internal static bool DecorationVisible(FogState fog,bool visibleOnly) =>
            fog == FogState.Visible || fog == FogState.Remembered && !visibleOnly;

        /// <summary>Sample the unverified 3460ms preview with idle boundary rows and stable per-placement phase.</summary>
        internal static int VegetationPreviewRow(int tick,Position position,bool frozen)
        {
            if (frozen) return 0;
            uint phase = unchecked((uint)position.X * 73856093u ^ (uint)position.Z * 19349663u);
            int ms = (int)(((long)Math.Max(0,tick)*1000/Match.TicksPerSecond + phase % 3460u) % 3460);
            if (ms < 340) return 0;
            if (ms < 640) return 1;
            if (ms < 780) return 2;
            if (ms < 1180) return 3;
            if (ms < 1680) return 4;
            if (ms < 1880) return 5;
            if (ms < 2020) return 4;
            if (ms < 2220) return 3;
            if (ms < 2720) return 2;
            if (ms < 3020) return 1;
            return 0;
        }

        /// <summary>Draw synchronized wreck layers with independent opacity and ground shadows.</summary>
        private void RenderNativeWrecks(Match match,Camera camera,ChunkTerrainRenderer chunks,float depthScale,bool reducedMotion)
        {
            if (nativeWreckStatic == null) return;
            for (int layer=2;layer>=0;layer--)
            {
                if (layer == 2 && camera.transform.forward.y >= -.05f) continue;
                Material draw = layer == 2 ? nativeWreckShadowMaterial : layer == 1 ? nativeWreckReflectionMaterial : nativeWreckBodyMaterial;
                int count=0;
                for (int chunk=0;chunk<nativeWreckStatic.Length;chunk++)
                {
                    if (nativeWreckStatic[chunk] == null || !chunks.IsResidentVisible(chunk)) continue;
                    foreach (var item in nativeWreckStatic[chunk])
                    {
                        FogState fog = match.Fog == null ? FogState.Visible : match.Fog.At(0,item.Position);
                        if (!DecorationVisible(fog,item.VisibleOnly)) continue;
                        int slot = MotionFrame(nativeWreckStarts[item.Body]+layer*5,5,match.Tick,reducedMotion || fog != FogState.Visible);
                        var entry = nativeWreck.At(slot);
                        var center = new Vector3(item.Position.X/1000f,chunks.GroundHeight(item.Position),item.Position.Z/1000f);
                        float pixelsPerUnit = nativeWreck.PixelsPerUnit / VisualScale;
                        cards[count] = layer == 2 ? entry.GroundMatrix(center+Vector3.up*.025f,camera,pixelsPerUnit)
                            : entry.Matrix(center+Vector3.up*bodyLift,camera,pixelsPerUnit);
                        frames[count] = entry.Frame(nativeWreck.Width,nativeWreck.Height);
                        tints[count++] = new Vector4(1,1,1,fog == FogState.Remembered && depthScale < 1f ? 1f : 0f);
                        if (layer == 0) { VisibleNativeDecorCount++; VisibleAnimatedWreckCount++; }
                        if (count == Capacity) Flush();
                    }
                }
                Flush();

                void Flush()
                {
                    if (count == 0) return;
                    block.Clear(); block.SetVectorArray("_Frame",frames); block.SetVectorArray("_Tint",tints);
                    draw.SetFloat("_SpriteDepthScale",depthScale);
                    Graphics.DrawMeshInstanced(card,0,draw,cards,count,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
                    count=0;
                }
            }
        }

        /// <summary>Sample the exact 200ms per-row source clock, frozen for remembered or reduced-motion objects.</summary>
        internal static int MotionFrame(int start,int rows,int tick,bool reducedMotion)
        {
            if (start < 0 || (rows != 5 && rows != 7 && rows != 14) || start > int.MaxValue - rows) return -1;
            return start + (reducedMotion ? 0 : (int)((long)Math.Max(0,tick)*1000/Match.TicksPerSecond/200%rows));
        }

        /// <summary>Resolve a complete animation once; old or incomplete packs retain their static fish.</summary>
        private static int[] ResolveFishFrames(LocalClassicArchitecturePack pack)
        {
            var slots = new int[80];
            for (int i=0;i<slots.Length;i++)
            {
                slots[i] = pack.Find("fish-swim-" + i.ToString("D2",CultureInfo.InvariantCulture));
                if (slots[i] < 0) return null;
            }
            return slots;
        }

        /// <summary>Sample the ten 72 ms rows without frame-rate dependence; reduced motion freezes the first row.</summary>
        internal static int FishAnimationIndex(int tick,int direction,bool reducedMotion)
        {
            long ms = (long)Math.Max(0,tick)*1000/Match.TicksPerSecond;
            int row = reducedMotion ? 0 : (int)(ms % 720 / 72);
            return row*8 + (direction & 7);
        }

        /// <summary>Draw visible fish with their authored position, source heading and shared atlas; no movement simulation is invented.</summary>
        private void RenderNativeFish(Match match,Camera camera,ChunkTerrainRenderer chunks,float depthScale,bool reducedMotion)
        {
            if (nativeFishMaterial == null || nativeFishStatic == null) return;
            int count=0;
            for (int chunk=0;chunk<nativeFishStatic.Length;chunk++)
            {
                if (nativeFishStatic[chunk] == null || !chunks.IsResidentVisible(chunk)) continue;
                foreach (var item in nativeFishStatic[chunk])
                {
                    if (match.Fog != null && match.Fog.At(0,item.Position) != FogState.Visible) continue;
                    var facing = new Vector3(item.DirectionX,0,-item.DirectionY);
                    int direction = facing.sqrMagnitude == 0 ? 0 : LocalClassicUnitPack.Direction(
                        Mathf.Atan2(Vector3.Dot(facing,camera.transform.right),Vector3.Dot(facing,camera.transform.up))*Mathf.Rad2Deg,8);
                    var entry = nativeFish.At(nativeFishFrames[FishAnimationIndex(match.Tick,direction,reducedMotion)]);
                    var center = new Vector3(item.Position.X/1000f,chunks.SurfaceHeight(item.Position),item.Position.Z/1000f);
                    cards[count] = entry.Matrix(center,camera,nativeFish.PixelsPerUnit / VisualScale);
                    frames[count] = entry.Frame(nativeFish.Width,nativeFish.Height);
                    tints[count++] = new Vector4(1,1,1,0);
                    VisibleAnimatedFishCount++;
                    VisibleNativeDecorCount++;
                    if (count == Capacity)
                    {
                        FlushLayerBatch(camera,depthScale,count,0,nativeFishMaterial,null);
                        count=0;
                    }
                }
            }
            FlushLayerBatch(camera,depthScale,count,0,nativeFishMaterial,null);
        }

        /// <summary>Render visible original cave entrances and Teuton camps in the same bounded sprite batches.</summary>
        private void RenderMapObjects(Match match, Camera camera, ChunkTerrainRenderer chunks, float depthScale,int hoverCave)
        {
            if (!UsesLocalMapObjects) return;
            int count = 0, shadows = 0;
            for (int i = 0; i < match.TeutonCampCount; i++)
            {
                var camp = match.TeutonCampAt(i);
                if (match.Fog != null && match.Fog.At(0,camp.Position) != FogState.Visible) continue;
                AddMapObject(camp.Position, LocalClassicArchitecturePack.TeutonCampIndex, camera, chunks, depthScale, ref count, ref shadows);
            }
            for (int i = 0; i < match.CaveCount; i++)
            {
                if (!match.CanSeeCave(0,i)) continue;
                var cave = match.CaveAt(i);
                int slot = cave.Facing == ClassicCaveFacing.SouthWest ? LocalClassicArchitecturePack.CaveSouthWestIndex :
                    LocalClassicArchitecturePack.CaveSouthEastIndex;
                AddMapObject(cave.Position, slot, camera, chunks, depthScale, ref count, ref shadows,i == hoverCave);
            }
            FlushFortifications(camera,depthScale,count,shadows);
        }

        /// <summary>Keep object placement anchored at the simulation position and respect chunk residency.</summary>
        private void AddMapObject(Position position, int slot, Camera camera, ChunkTerrainRenderer chunks, float depthScale, ref int count, ref int shadows,bool highlighted = false)
        {
            if (!chunks.IsVisible(position)) return;
            var center = new Vector3(position.X / 1000f, chunks.GroundHeight(position), position.Z / 1000f);
            var entry = local.At(slot);
            cards[count] = entry.Matrix(center + Vector3.up * bodyLift, camera, EffectivePixelsPerUnit);
            frames[count] = entry.Frame(local.Width, local.Height);
            tints[count++] = new Vector4(1,1,1,highlighted ? -1f : 0f);
            if (shadowAtlas != null && slot < shadowAtlas.Data.entries.Length && camera.transform.forward.y < -.05f)
            {
                shadowCards[shadows] = LocalClassicShadowPack.GroundMatrix(shadowAtlas.Data.entries[slot],
                    center+Vector3.up*.025f,camera,EffectivePixelsPerUnit);
                shadowFrames[shadows++] = shadowAtlas.Frames[slot];
            }
            if (count == Capacity)
            {
                FlushFortifications(camera,depthScale,count,shadows);
                count = shadows = 0;
            }
        }

        /// <summary>Submit an occupied batch using the shared architecture material.</summary>
        private void FlushFortifications(Camera camera,float depthScale,int count,int shadows)
        {
            if (shadows > 0)
            {
                block.Clear(); block.SetVectorArray("_Frame",shadowFrames);
                Graphics.DrawMeshInstanced(card,0,shadowAtlas.Material,shadowCards,shadows,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
            }
            if (count == 0) return;
            block.Clear(); block.SetVectorArray("_Frame",frames); block.SetVectorArray("_Tint",tints);
            material.SetFloat("_SpriteDepthScale",depthScale);
            Graphics.DrawMeshInstanced(card,0,material,cards,count,block,ShadowCastingMode.Off,false,0,camera,LightProbeUsage.Off);
        }

        /// <summary>Release match-owned mesh and shared material; the resource texture is borrowed.</summary>
        public void Dispose()
        {
            UnityEngine.Object.Destroy(card);
            UnityEngine.Object.Destroy(material);
            if (centerBodyMaterial != null) UnityEngine.Object.Destroy(centerBodyMaterial);
            if (centerFloorMaterial != null) UnityEngine.Object.Destroy(centerFloorMaterial);
            centerLayers?.Dispose();
            if (wallMaterial != null) UnityEngine.Object.Destroy(wallMaterial);
            if (wallShadowMaterial != null) UnityEngine.Object.Destroy(wallShadowMaterial);
            wallBodies?.Dispose(); wallSilhouettes?.Dispose();
            if (serviceMaterial != null) UnityEngine.Object.Destroy(serviceMaterial);
            if (serviceShadowMaterial != null) UnityEngine.Object.Destroy(serviceShadowMaterial);
            serviceBodies?.Dispose(); serviceShadows?.Dispose();
            if (nativeMaterial != null) UnityEngine.Object.Destroy(nativeMaterial);
            if (nativeShadowMaterial != null) UnityEngine.Object.Destroy(nativeShadowMaterial);
            if (nativeFishMaterial != null) UnityEngine.Object.Destroy(nativeFishMaterial);
            if (nativeMotionMaterial != null) UnityEngine.Object.Destroy(nativeMotionMaterial);
            if (nativeVegetationMaterial != null) UnityEngine.Object.Destroy(nativeVegetationMaterial);
            if (nativeWreckBodyMaterial != null) UnityEngine.Object.Destroy(nativeWreckBodyMaterial);
            if (nativeWreckReflectionMaterial != null) UnityEngine.Object.Destroy(nativeWreckReflectionMaterial);
            if (nativeWreckShadowMaterial != null) UnityEngine.Object.Destroy(nativeWreckShadowMaterial);
            nativeBodies?.Dispose(); nativeShadows?.Dispose(); nativeFish?.Dispose(); nativeMotion?.Dispose(); nativeWreck?.Dispose(); nativeVegetation?.Dispose();
            shadowPack?.Dispose();
            local?.Dispose();
        }
    }
}
