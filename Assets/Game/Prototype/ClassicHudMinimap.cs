using System;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Small fog-filtered map with a fixed pixel budget and throttled refresh.</summary>
    internal sealed class ClassicHudMinimap : IDisposable
    {
        private const int Size = 96;
        private readonly WorldLayout world;
        private readonly int width, height;
        private readonly Color32[] ground, pixels;
        private readonly Position[] samples;
        // Convex quadrilateral clipped against four edges has at most eight vertices.
        private readonly Vector2[] footprint = new Vector2[8], footprintScratch = new Vector2[8];
        internal float Aspect => (float)world.HalfWidth / world.HalfDepth;
        private float nextRefresh;
        internal Texture2D Texture { get; private set; }

        /// <summary>Cache only terrain colors and coordinates; no enemy information is stored.</summary>
        internal ClassicHudMinimap(WorldLayout world, ProceduralTerrain terrain, NativeWorldAssembly native = null)
        {
            this.world = world;
            width = Mathf.Max(1, Mathf.RoundToInt(Size * Mathf.Min(1f, (float)world.HalfWidth / world.HalfDepth)));
            height = Mathf.Max(1, Mathf.RoundToInt(Size * Mathf.Min(1f, (float)world.HalfDepth / world.HalfWidth)));
            ground = new Color32[width * height];
            pixels = new Color32[ground.Length];
            samples = new Position[ground.Length];
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                int i = z * width + x;
                var pos = new Position((int)((2L*x+1)*world.HalfWidth/width-world.HalfWidth),
                    (int)((2L*z+1)*world.HalfDepth/height-world.HalfDepth));
                samples[i] = pos;
                if (native!=null)
                {
                    var grid=native.Source.Grid(NativeGridLayer.Terrain);
                    int sourceX=(int)((2L*x+1)*grid.Width/(2L*width));
                    int sourceY=grid.Height-1-(int)((2L*z+1)*grid.Height/(2L*height));
                    ground[i]=NativeTerrainColor(grid.SampleAt(sourceX,sourceY));
                    continue;
                }
                TerrainSurface surface = terrain == null ? TerrainSurface.Grass :
                    terrain.SurfaceAt(Math.Min(terrain.Columns-1, world.XCell(pos.X, ProceduralTerrain.Step)),
                        Math.Min(terrain.Rows-1, world.ZCell(pos.Z, ProceduralTerrain.Step)));
                ground[i] = surface == TerrainSurface.Water ? new Color32(44,76,108,255) :
                    surface == TerrainSurface.Rock ? new Color32(116,109,91,255) :
                    surface == TerrainSurface.Highland ? new Color32(115,119,72,255) : new Color32(75,101,48,255);
            }
            Texture = new Texture2D(width,height,TextureFormat.RGBA32,false) {
                name = "Classic HUD minimap", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
        }

        /// <summary>Use the actual authored terrain IDs with an explicitly provisional display palette.</summary>
        internal static Color32 NativeTerrainColor(int id) => id switch
        {
            0 or 1 or 2 => new Color32(145,126,91,255),
            3 => new Color32(75,101,48,255), 4 => new Color32(85,109,55,255), 5 => new Color32(61,88,43,255),
            6 or 8 or 11 => new Color32(116,109,91,255),
            7 or 14 => new Color32(169,147,107,255), 9 => new Color32(196,178,132,255),
            10 or 12 => new Color32(79,135,150,255), 13 => new Color32(44,76,108,255),
            _ => new Color32(40,40,40,255)
        };

        /// <summary>Render visible units and known settlements at most four times per second.</summary>
        internal void Refresh(Match match, float now)
        {
            if (Texture == null || now < nextRefresh) return;
            nextRefresh = now + .25f;
            for (int i = 0; i < pixels.Length; i++)
            {
                var state = match.Fog == null ? FogState.Visible : match.Fog.At(0,samples[i]);
                var c = ground[i];
                pixels[i] = state == FogState.Unexplored ? new Color32(9,10,9,255) :
                    state == FogState.Remembered ? new Color32((byte)(c.r/2),(byte)(c.g/2),(byte)(c.b/2),255) : c;
            }
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (match.CanSeeUnit(0,unit)) Plot(unit.Position, Owner(match,unit.Faction), false);
            }
            for (int i = 0; i < match.SettlementCount; i++)
                if (match.TryGetKnownSettlement(0,i,out SettlementState site,out bool current))
                    Plot(site.Position, current ? Owner(match,site.Owner) : new Color32(130,130,130,255), true);
            // TTENT declares a color minimap marker. Keep it strictly fog-filtered; never expose hidden troops.
            for (int i=0;i<match.TeutonCampCount;i++)
            {
                var camp = match.TeutonCampAt(i);
                if (match.Fog == null || match.Fog.At(0,camp.Position) == FogState.Visible)
                    Plot(camp.Position,Owner(match,camp.Owner),true);
            }
            // The original cave and ruin class declarations specify black minimap markers.
            for (int i=0;i<match.CaveCount;i++)
                if (match.CanSeeCave(0,i)) Plot(match.CaveAt(i).Position,new Color32(0,0,0,255),false);
            for (int i=0;i<match.RuinCount;i++)
                if (match.CanSeeRuin(0,i)) Plot(match.RuinAt(i).Position,new Color32(0,0,0,255),false);
            Texture.SetPixels32(pixels);
            Texture.Apply(false,false);
        }

        /// <summary>Resolve a panel click to a world position using the same north-up orientation as the texture.</summary>
        internal Vector3 WorldPoint(Rect image, Vector2 point)
        {
            Vector2 uv = ClassicBattleLayout.MinimapCoordinates(image, point);
            return new Vector3((uv.x * 2 - 1) * world.HalfWidth / 1000f, 0,
                (uv.y * 2 - 1) * world.HalfDepth / 1000f);
        }

        /// <summary>Project the usable camera viewport onto the ground plane and clip its actual polygon.
        /// Coordinates are normalized top-left panel coordinates; the returned buffer is reused.</summary>
        internal int CameraFootprint(ClassicCameraRig rig, float aspect, Rect viewport, out Vector2[] points)
        {
            points = footprint;
            if (viewport.width <= 0 || viewport.height <= 0 || aspect <= 0) return 0;
            for (int i = 0; i < 4; i++)
            {
                // Perimeter order: bottom-left, bottom-right, top-right, top-left.
                Vector3 p = rig.Focus + rig.Offset(new Vector2(i == 1 || i == 2 ? viewport.xMax : viewport.xMin,
                    i >= 2 ? viewport.yMax : viewport.yMin), aspect, rig.Zoom);
                footprint[i] = new Vector2((p.x * 1000 / world.HalfWidth + 1) * .5f,
                    (1 - p.z * 1000 / world.HalfDepth) * .5f);
            }
            return ClassicBattleLayout.ClipUnitSquare(footprint, footprintScratch, 4);
        }

        /// <summary>Use the same world bounds for all map markers.</summary>
        private void Plot(Position position, Color32 color, bool large)
        {
            int x = Mathf.Clamp((int)(((long)position.X+world.HalfWidth)*width/(2L*world.HalfWidth)),0,width-1);
            int z = Mathf.Clamp((int)(((long)position.Z+world.HalfDepth)*height/(2L*world.HalfDepth)),0,height-1);
            pixels[z*width+x] = color;
            if (large)
            {
                if (x+1 < width) pixels[z*width+x+1] = color;
                if (z+1 < height) pixels[(z+1)*width+x] = color;
                if (x+1 < width && z+1 < height) pixels[(z+1)*width+x+1] = color;
            }
        }

        /// <summary>Use existing prototype ownership colors rather than infer an enemy faction.</summary>
        private static Color32 Owner(Match match,int faction) => ClassicPlayerColors.At(match,faction);

        /// <summary>Dispose the one generated texture.</summary>
        public void Dispose()
        {
            if (Texture != null) UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }
    }
}
