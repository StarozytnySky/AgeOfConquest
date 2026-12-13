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
        private float nextRefresh;
        internal Texture2D Texture { get; private set; }

        /// <summary>Cache only terrain colors and coordinates; no enemy information is stored.</summary>
        internal ClassicHudMinimap(WorldLayout world, ProceduralTerrain terrain)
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
                if (match.CanSeeUnit(0,unit)) Plot(unit.Position, Owner(unit.Faction), false);
            }
            for (int i = 0; i < match.SettlementCount; i++)
                if (match.TryGetKnownSettlement(0,i,out SettlementState site,out bool current))
                    Plot(site.Position, current ? Owner(site.Owner) : new Color32(130,130,130,255), true);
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

        /// <summary>Map the camera's ground footprint to a clipped, conservative minimap rectangle.</summary>
        internal Rect CameraBounds(Rect image, ClassicCameraRig rig, float aspect, Rect viewport)
        {
            Vector2 min = new Vector2(1, 1), max = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = rig.Focus + rig.Offset(new Vector2((i & 1) == 0 ? viewport.xMin : viewport.xMax,
                    (i & 2) == 0 ? viewport.yMin : viewport.yMax), aspect, rig.Zoom);
                Vector2 uv = new Vector2(Mathf.Clamp01((p.x * 1000 / world.HalfWidth + 1) * .5f),
                    Mathf.Clamp01((p.z * 1000 / world.HalfDepth + 1) * .5f));
                min = Vector2.Min(min, uv); max = Vector2.Max(max, uv);
            }
            Vector2 a = ClassicBattleLayout.MinimapPoint(image, new Vector2(min.x, max.y));
            Vector2 b = ClassicBattleLayout.MinimapPoint(image, new Vector2(max.x, min.y));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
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
        private static Color32 Owner(int faction) => ClassicPlayerColors.At(faction);

        /// <summary>Dispose the one generated texture.</summary>
        public void Dispose()
        {
            if (Texture != null) UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }
    }
}
