using System;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Small fog-filtered map with a fixed pixel budget and throttled refresh.</summary>
    internal sealed class ClassicHudMinimap : IDisposable
    {
        private const int GeneratedSize = 96, NativeSize = 256;
        private readonly WorldLayout world;
        private readonly int width, height;
        private readonly Color32[] ground, pixels;
        private readonly Position[] samples;
        // Convex quadrilateral clipped against four edges has at most eight vertices.
        private readonly Vector2[] footprint = new Vector2[8], footprintScratch = new Vector2[8];
        internal float Aspect => (float)world.HalfWidth / world.HalfDepth;
        private float nextRefresh;
        private int lastTick = -1, lastFogRevision = -1;
        internal Texture2D Texture { get; private set; }

        /// <summary>Cache only terrain colors and coordinates; no enemy information is stored.</summary>
        internal ClassicHudMinimap(WorldLayout world, ProceduralTerrain terrain, NativeWorldAssembly native = null, WorldSeason season = WorldSeason.Spring)
        {
            this.world = world;
            int size = native == null ? GeneratedSize : NativeSize;
            var grid = native?.Source.Grid(NativeGridLayer.Terrain);
            width = Mathf.Max(1, Mathf.RoundToInt(size * Mathf.Min(1f, (float)world.HalfWidth / world.HalfDepth)));
            height = Mathf.Max(1, Mathf.RoundToInt(size * Mathf.Min(1f, (float)world.HalfDepth / world.HalfWidth)));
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
                if (grid != null)
                {
                    int sourceX=(int)((2L*x+1)*grid.Width/(2L*width));
                    int sourceY=grid.Height-1-(int)((2L*z+1)*grid.Height/(2L*height));
                    ground[i]=NativeTerrainColor(grid.SampleAt(sourceX,sourceY), season);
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

        /// <summary>Approximate the source minimap palette from the arithmetic mean of each decoded
        /// seasonal terrain VQ. The separate compressed minimap BMP pack is not decoded.
        /// Invalid terrain is deliberately rendered neutral rather than bright magenta.</summary>
        internal static Color32 NativeTerrainColor(int id, WorldSeason season = WorldSeason.Spring)
        {
            uint rgb = season switch
            {
                WorldSeason.Winter => id switch
                {
                    0 => 0x948D79u,
                    1 => 0x71684Du,
                    2 => 0x948D79u,
                    3 => 0x786F55u,
                    4 => 0x9B9883u,
                    5 => 0x8D8974u,
                    6 => 0x7C7967u,
                    7 => 0x888269u,
                    8 => 0x756D58u,
                    9 => 0x6F5F3Du,
                    10 => 0xADC5CDu,
                    11 => 0x766F5Bu,
                    12 => 0x527860u,
                    13 => 0x0E564Du,
                    14 => 0xA09B92u,
                    _ => 0x282828u
                },
                WorldSeason.Autumn => id switch
                {
                    0 => 0x7E6940u,
                    1 => 0x7D6941u,
                    2 => 0x7E6940u,
                    3 => 0x6C5E25u,
                    4 => 0x574F26u,
                    5 => 0x665F23u,
                    6 => 0x666249u,
                    7 => 0x857A4Fu,
                    8 => 0x7B7356u,
                    9 => 0x8E7948u,
                    10 => 0xADC5CDu,
                    11 => 0x7F7754u,
                    12 => 0x527860u,
                    13 => 0x0E564Du,
                    14 => 0x867E63u,
                    _ => 0x282828u
                },
                _ => id switch
                {
                    0 => 0x7E6940u,
                    1 => 0x7D6941u,
                    2 => 0x7E6940u,
                    3 => 0x5E6030u,
                    4 => 0x55502Au,
                    5 => 0x4A571Bu,
                    6 => 0x666249u,
                    7 => 0x857A4Fu,
                    8 => 0x7B7356u,
                    9 => 0x8E7948u,
                    10 => 0xADC5CDu,
                    11 => 0x7F7754u,
                    12 => 0x527860u,
                    13 => 0x0E564Du,
                    14 => 0x85815Eu,
                    _ => 0x282828u
                },
            };
            return new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        }

        /// <summary>Render visible units and known settlements at most four times per second.</summary>
        internal void Refresh(Match match, float now)
        {
            int fogRevision = match.Fog?.Revision(0) ?? -1;
            if (Texture == null || now < nextRefresh ||
                match.Tick == lastTick && fogRevision == lastFogRevision) return;
            lastTick = match.Tick;
            lastFogRevision = fogRevision;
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
            for (int i=0;i<match.NativeGuardCount;i++)
            {
                var guard=match.NativeGuardAt(i);
                if (guard.Alive && (match.Fog==null || match.Fog.At(0,guard.Position)==FogState.Visible))
                    Plot(guard.Position,Owner(match,-1),false);
            }
            // Deployed troops can be visible even when their camp is outside the player's sight.
            for (int i=0;i<match.TeutonCampCount;i++)
            {
                var camp = match.TeutonCampAt(i);
                for (int j=0;j<match.TeutonTroopCount(i);j++)
                {
                    var troop = match.TeutonTroopAt(i,j);
                    if (!troop.Alive || !troop.Outside) continue;
                    var state = match.Fog == null ? FogState.Visible : match.Fog.At(0,troop.Position);
                    if (TryTeutonMarker(troop, camp.Owner, state, out int owner))
                        Plot(troop.Position,Owner(match,owner),false);
                }
            }
            // Larger landmark markers take precedence over moving troops at the same pixel.
            for (int i = 0; i < match.SettlementCount; i++)
                if (match.TryGetKnownSettlement(0,i,out SettlementState site,out bool current))
                    Plot(site.Position, current ? Owner(match,site.Owner) : new Color32(130,130,130,255), true);
            // TTENT declares a color minimap marker. Keep it strictly fog-filtered.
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

        /// <summary>Match tactical Teuton presentation: only living deployed visible troops,
        /// and neutral ownership for uprising troops regardless of their camp owner.</summary>
        internal static bool TryTeutonMarker(TeutonTroopState troop, int campOwner, FogState state, out int owner)
        {
            owner = -1;
            if (!troop.Alive || !troop.Outside || state != FogState.Visible) return false;
            owner = troop.Uprising ? -1 : campOwner;
            return true;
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
