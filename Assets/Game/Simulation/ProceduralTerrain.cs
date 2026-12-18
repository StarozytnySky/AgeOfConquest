using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum TerrainSurface : byte { Grass, Highland, Rock, Water }

    /// <summary>Immutable, versioned integer height lattice shared by rendering and ground navigation.</summary>
    public sealed class ProceduralTerrain
    {
        public const int GeneratorVersion = 6;
        public const int Step = NavigationGrid.CellSize;
        public const int MaximumHeight = 6000;
        public const int MaximumCellRise = 1400;
        public WorldLayout World { get; }
        public int Seed { get; }
        public MapFamily Family { get; }
        private readonly Position[] settlements = new Position[5];
        public int Columns { get; }
        public int Rows { get; }
        private readonly int[] heights;
        private readonly bool[] blocked;
        private readonly TerrainSurface[] surfaces;
        public WorldHydrology Hydrology { get; }
        public WorldSettlements Settlements { get; }

        public NativeWorldAssembly NativeAssembly { get; }

        /// <summary>Adapt source terrain for the existing presentation APIs without procedural generation.</summary>
        public static ProceduralTerrain FromNative(NativeWorldAssembly assembly,IReadOnlyList<SettlementState> sites) =>
            new ProceduralTerrain(assembly,sites);

        private ProceduralTerrain(NativeWorldAssembly assembly,IReadOnlyList<SettlementState> sites)
        {
            NativeAssembly=assembly??throw new ArgumentNullException(nameof(assembly));
            World=assembly.World; Seed=0; Family=MapFamily.Continent;
            Columns=World.Columns(Step); Rows=World.Rows(Step);
            heights=new int[(Columns+1)*(Rows+1)]; blocked=new bool[Columns*Rows]; surfaces=new TerrainSurface[blocked.Length];
            var water=new WaterKind[blocked.Length];
            for (int z=0;z<=Rows;z++) for (int x=0;x<=Columns;x++)
                heights[z*(Columns+1)+x]=assembly.PreviewHeightAt(new Position(x*Step-World.HalfWidth,z*Step-World.HalfDepth));
            for (int z=0;z<Rows;z++) for (int x=0;x<Columns;x++)
            {
                var point=new Position(x*Step-World.HalfWidth+Step/2,z*Step-World.HalfDepth+Step/2);
                int id=assembly.Sample(NativeGridLayer.Terrain,point),i=z*Columns+x;
                bool wet=id==12||id==13;
                surfaces[i]=wet?TerrainSurface.Water:id==8||id==11?TerrainSurface.Rock:TerrainSurface.Grass;
                blocked[i]=wet||assembly.Sample(NativeGridLayer.Pass,point)!=0;
                if (wet) water[i]=WaterKind.River; // Coarse presentation classification only.
            }
            Hydrology=new WorldHydrology(World,water,blocked);
            var authored=new SettlementSite[sites.Count];
            for (int i=0;i<sites.Count;i++)
                authored[i]=new SettlementSite(i,sites[i].Position,sites[i].Kind,sites[i].HomeFaction,false);
            Settlements=new WorldSettlements(authored);
        }

        /// <summary>Generate a reproducible family-specific height field and a playable settlement distribution.</summary>
        public ProceduralTerrain(WorldLayout world, int seed, MapFamily family = MapFamily.Continent,
            SettlementDensity density = SettlementDensity.Classic, int settlementCount = 0, int players=2, bool plannedStarts=false)
        {
            World = world ?? throw new ArgumentNullException(nameof(world)); Seed = seed;
            if (!Enum.IsDefined(typeof(MapFamily), family)) throw new ArgumentOutOfRangeException(nameof(family));
            Family = family;
            if (plannedStarts) WorldSettlements.SkirmishTargetCount(world,density,settlementCount,players);
            else WorldSettlements.TargetCount(world, density, settlementCount);
            Columns = world.Columns(Step); Rows = world.Rows(Step);
            heights = new int[(Columns + 1) * (Rows + 1)];
            blocked = new bool[Columns * Rows]; surfaces = new TerrainSurface[blocked.Length];
            if (plannedStarts)
            {
                var water = GeneratePlannedTerrain();
                Hydrology = new WorldHydrology(World, water, blocked);
                ShapeWaterBed(Hydrology);
                ClassifyPlannedLand(water);
                if (!WorldSettlements.AllowsIslandStarts(Family)) SealLargestLandRegion();
                Hydrology.CompleteLandMask(blocked);
                Settlements = new WorldSettlements(this, settlements, density, settlementCount, players, true);
                LevelSettlementPads();
                return;
            }
            if (family != MapFamily.Continent && family != MapFamily.Mountainous)
            {
                GenerateCoastalTerrain();
                var sea = new WaterKind[blocked.Length];
                for (int i = 0; i < sea.Length; i++) if (surfaces[i] == TerrainSurface.Water) sea[i] = WaterKind.Sea;
                Hydrology = new WorldHydrology(World, sea, blocked);
                ShapeWaterBed(Hydrology);
                Settlements = new WorldSettlements(this, settlements, density, settlementCount, players, plannedStarts);
                return;
            }
            for (int i = 0; i < settlements.Length; i++) settlements[i] = PrototypeSettlement(world, i);
            for (int z = 0; z <= Rows; z++)
                for (int x = 0; x <= Columns; x++)
                {
                    int px = x * Step - world.HalfWidth, pz = z * Step - world.HalfDepth;
                    int h = Noise(px, pz, 32000, seed) * 4 + Noise(px, pz, 16000, seed ^ 7919) * 2 + Noise(px, pz, 8000, seed ^ 104729);
                    h = h * MaximumHeight / 7000;
                    if (family == MapFamily.Mountainous)
                    {
                        // Broad mountain ridges leave genuine buildable valleys in planned worlds.
                        int ridge = 1000 - Math.Abs(Noise(px, pz, 10000, seed ^ 314159));
                        h = Math.Max(-MaximumHeight, Math.Min(MaximumHeight, h / 2 + ridge * (6) - (1500)));
                    }
                    // Reserve flat, continuous corridors around existing forts, villages and starting units.
                    int d = Math.Min(Math.Max(0, Math.Abs(pz) - 10000), Math.Max(0, Math.Abs(px) - 8000));
                    heights[z * (Columns + 1) + x] = h * Math.Min(12000, d) / 12000;
                }
            var inland = new WaterKind[blocked.Length];
            WorldHydrology.GenerateInland(inland, Columns, Rows, Seed,false);
            // Water is restricted to a corner, away from the original flat settlement corridors.
            for (int i = 0; i < inland.Length; i++)
                if (inland[i] != WaterKind.None) { blocked[i] = true; surfaces[i] = TerrainSurface.Water; }
            Hydrology = new WorldHydrology(World, inland, blocked);
            ShapeWaterBed(Hydrology);
            // Reclassify dry slopes after carving banks. Existing cross corridors stay untouched.
            for (int z = 0; z < Rows; z++)
                for (int x = 0; x < Columns; x++)
                {
                    int i = z * Columns + x;
                    if (inland[i] != WaterKind.None) continue;
                    int a = VertexHeight(x, z), b = VertexHeight(x + 1, z), c = VertexHeight(x, z + 1), d = VertexHeight(x + 1, z + 1);
                    blocked[i] = Math.Max(Math.Max(a, b), Math.Max(c, d)) - Math.Min(Math.Min(a, b), Math.Min(c, d)) > MaximumCellRise;
                    surfaces[i] = blocked[i] ? TerrainSurface.Rock : (a + b + c + d > 6000 ? TerrainSurface.Highland : TerrainSurface.Grass);
                }
            SealDisconnectedCells();
            Hydrology.CompleteLandMask(blocked);
            Settlements = new WorldSettlements(this, settlements, density, settlementCount, players, plannedStarts);
        }

        /// <summary>Build independent geography and relief fields before any sites are placed.</summary>
        private WaterKind[] GeneratePlannedTerrain()
        {
            var water = new WaterKind[blocked.Length];
            bool inland = Family == MapFamily.Continent || Family == MapFamily.Mountainous;
            int topology = WorldMapGeneration.LayerSeed(Seed, 1);
            int relief = WorldMapGeneration.LayerSeed(Seed, 2);
            int detail = WorldMapGeneration.LayerSeed(Seed, 3);
            if (inland)
                WorldHydrology.GenerateInland(water, Columns, Rows, WorldMapGeneration.LayerSeed(Seed, 4), true);
            else
                for (int z=0;z<Rows;z++) for (int x=0;x<Columns;x++)
                    if (!ClassicMapTopology.IsLand(Family,(2*x+1)*1000/Columns-1000,
                        (2*z+1)*1000/Rows-1000,topology,true))
                        water[z*Columns+x]=WaterKind.Sea;
            for (int i=0;i<water.Length;i++)
                if (water[i]!=WaterKind.None) { blocked[i]=true; surfaces[i]=TerrainSurface.Water; }
            for (int z=0;z<=Rows;z++) for (int x=0;x<=Columns;x++)
            {
                int px=x*Step-World.HalfWidth, pz=z*Step-World.HalfDepth;
                int broad=Noise(px,pz,48000,relief), fine=Noise(px,pz,18000,detail);
                int h=inland ? broad*2+fine/2 : (broad+1000)*450/1000+fine/5;
                if (Family==MapFamily.Mountainous)
                    h+= (1000-Math.Abs(Noise(px,pz,56000,detail)))*2-1000;
                heights[z*(Columns+1)+x]=h;
            }
            return water;
        }

        private void ClassifyPlannedLand(WaterKind[] water)
        {
            for (int z=0;z<Rows;z++) for (int x=0;x<Columns;x++)
            {
                int i=z*Columns+x;
                if (water[i]!=WaterKind.None) continue;
                int a=VertexHeight(x,z), b=VertexHeight(x+1,z), c=VertexHeight(x,z+1), d=VertexHeight(x+1,z+1);
                blocked[i]=Math.Max(Math.Max(a,b),Math.Max(c,d))-Math.Min(Math.Min(a,b),Math.Min(c,d))>MaximumCellRise;
                surfaces[i]=blocked[i]?TerrainSurface.Rock:a+b+c+d>6000?TerrainSurface.Highland:TerrainSurface.Grass;
            }
        }

        private void SealLargestLandRegion()
        {
            int[] labels=WorldSettlements.LabelRegions(Columns,Rows,i=>!blocked[i]);
            var counts=new int[blocked.Length+1];
            int largest=0;
            foreach (int label in labels)
                if (label>0 && ++counts[label]>counts[largest]) largest=label;
            if (largest==0) throw new MapGenerationException("No dry settlement component.");
            int origin=Array.IndexOf(labels,largest);
            settlements[0]=new Position(origin%Columns*Step-World.HalfWidth+Step/2,
                origin/Columns*Step-World.HalfDepth+Step/2);
            for (int i=0;i<blocked.Length;i++)
                if (labels[i]!=largest && surfaces[i]!=TerrainSurface.Water)
                { blocked[i]=true; surfaces[i]=TerrainSurface.Rock; }
        }

        /// <summary>Grade the interior of a reserved pad without moving its water or rock boundary.
        /// Roll back any grading operation that would change the dry navigation envelope.</summary>
        private void LevelSettlementPads()
        {
            for (int site=0;site<Settlements.Count;site++)
            {
                SettlementSite s=Settlements.At(site);
                int pad=GeneratedSettlementLayout.PadCells(s.Kind);
                int cx=World.XCell(s.Position.X,Step), cz=World.ZCell(s.Position.Z,Step);
                int width=2*pad+2, target=HeightAt(s.Position);
                var original=new int[width*width];
                for (int z=0;z<width;z++) for (int x=0;x<width;x++)
                {
                    int i=(cz-pad+z)*(Columns+1)+cx-pad+x;
                    original[z*width+x]=heights[i];
                    int edge=Math.Min(Math.Min(x,z),Math.Min(width-1-x,width-1-z));
                    int weight=Math.Min(3,edge);
                    heights[i]+=(target-heights[i])*weight/3;
                }
                bool valid=true;
                for (int z=cz-pad;z<=cz+pad && valid;z++) for (int x=cx-pad;x<=cx+pad;x++)
                {
                    int a=VertexHeight(x,z),b=VertexHeight(x+1,z),c=VertexHeight(x,z+1),d=VertexHeight(x+1,z+1);
                    if (Math.Max(Math.Max(a,b),Math.Max(c,d))-Math.Min(Math.Min(a,b),Math.Min(c,d))>MaximumCellRise)
                    { valid=false; break; }
                }
                if (!valid)
                    for (int z=0;z<width;z++) for (int x=0;x<width;x++)
                        heights[(cz-pad+z)*(Columns+1)+cx-pad+x]=original[z*width+x];
            }
        }

        /// <summary>Carve submerged lattice vertices; shared shore vertices meet the flat water surface.</summary>
        private void ShapeWaterBed(WorldHydrology water)
        {
            for (int z = 0; z <= Rows; z++)
                for (int x = 0; x <= Columns; x++)
                {
                    int wet = 0, dry = 0, depth = WorldHydrology.MaximumDepth;
                    for (int dz = -1; dz <= 0; dz++)
                        for (int dx = -1; dx <= 0; dx++)
                        {
                            int cx = x + dx, cz = z + dz;
                            if (cx < 0 || cx >= Columns || cz < 0 || cz >= Rows) continue;
                            int d = water.DepthAt(cx, cz);
                            if (d == 0) dry++; else { wet++; depth = Math.Min(depth, d); }
                        }
                    if (wet > 0) heights[z * (Columns + 1) + x] = dry > 0 ? WorldHydrology.SurfaceLevel : -depth;
                }
        }

        /// <summary>Sample the visible surface, not the submerged bed, for water picking and future vessels.</summary>
        public int SurfaceHeightAt(Position position)
        {
            if (NativeAssembly != null) return NativeAssembly.PreviewHeightAt(World.Clamp(position));
            int x = World.XCell(position.X, Step), z = World.ZCell(position.Z, Step);
            return Hydrology.KindAt(x, z) != WaterKind.None ? WorldHydrology.SurfaceLevel : HeightAt(position);
        }

        /// <summary>Return the deterministic settlement center; the first two are home forts.</summary>
        public Position SettlementPosition(int index) => Settlements.At(index).Position;

        /// <summary>Preserve the original land prototype settlement coordinates.</summary>
        internal static Position PrototypeSettlement(WorldLayout world, int index)
        {
            switch (index)
            {
                case 0: return new Position(-world.HalfWidth * 35 / 48, 0);
                case 1: return new Position(world.HalfWidth * 35 / 48, 0);
                case 2: return new Position(0, 0);
                case 3: return new Position(0, -world.HalfDepth * 18 / 32);
                case 4: return new Position(0, world.HalfDepth * 18 / 32);
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        /// <summary>Generate land/water cells first, keeping disconnected islands walkable on their own.</summary>
        private void GenerateCoastalTerrain()
        {
            for (int z = 0; z < Rows; z++)
                for (int x = 0; x < Columns; x++)
                {
                    int nx = (2 * x + 1) * 1000 / Columns - 1000;
                    int nz = (2 * z + 1) * 1000 / Rows - 1000;
                    int i = z * Columns + x;
                    blocked[i] = !ClassicMapTopology.IsLand(Family, nx, nz, Seed,false);
                    surfaces[i] = blocked[i] ? TerrainSurface.Water : TerrainSurface.Grass;
                }
            // Low coastal relief preserves land walkability. Shared shore vertices start at sea level;
            // the hydrology pass subsequently lowers fully submerged vertices.
            for (int z = 0; z <= Rows; z++)
                for (int x = 0; x <= Columns; x++)
                {
                    bool shore = false;
                    for (int dz = -1; dz <= 0; dz++)
                        for (int dx = -1; dx <= 0; dx++)
                        {
                            int cx = x + dx, cz = z + dz;
                            if (cx >= 0 && cx < Columns && cz >= 0 && cz < Rows && blocked[cz * Columns + cx]) shore = true;
                        }
                    if (!shore)
                        heights[z * (Columns + 1) + x] = (Noise(x * Step - World.HalfWidth, z * Step - World.HalfDepth, 18000, Seed) + 1000) * 1200 / 2000;
                }
            PlaceCoastalSettlements();
        }

        /// <summary>Choose five clear, separated sites on the largest land component; never bridge sea cells.</summary>
        private void PlaceCoastalSettlements()
        {
            var labels = new int[blocked.Length];
            var queue = new int[blocked.Length];
            int region = 0, largest = 0, largestSize = 0;
            for (int i = 0; i < blocked.Length; i++)
            {
                if (blocked[i] || labels[i] != 0) continue;
                region++;
                int head = 0, tail = 0;
                labels[i] = region; queue[tail++] = i;
                while (head < tail)
                {
                    int cell = queue[head++], x = cell % Columns, z = cell / Columns;
                    if (x > 0) VisitRegion(cell - 1, region, labels, queue, ref tail);
                    if (x + 1 < Columns) VisitRegion(cell + 1, region, labels, queue, ref tail);
                    if (z > 0) VisitRegion(cell - Columns, region, labels, queue, ref tail);
                    if (z + 1 < Rows) VisitRegion(cell + Columns, region, labels, queue, ref tail);
                }
                if (tail > largestSize) { largestSize = tail; largest = region; }
            }
            const int pad = 3;
            var candidates = new System.Collections.Generic.List<Position>();
            for (int z = pad; z < Rows - pad; z++)
                for (int x = pad; x < Columns - pad; x++)
                {
                    if (labels[z * Columns + x] != largest || largest == 0) continue;
                    bool clear = true;
                    for (int dz = -pad; dz <= pad && clear; dz++)
                        for (int dx = -pad; dx <= pad; dx++)
                            if (labels[(z + dz) * Columns + x + dx] != largest) { clear = false; break; }
                    if (clear) candidates.Add(new Position(x * Step - World.HalfWidth + Step / 2, z * Step - World.HalfDepth + Step / 2));
                }
            for (int index = 0; index < settlements.Length; index++)
            {
                long best = long.MinValue;
                Position choice = default;
                foreach (Position candidate in candidates)
                {
                    long score = index == 0 ? -(long)candidate.X * 1000000 - Math.Abs(candidate.Z) : long.MaxValue;
                    for (int j = 0; j < index; j++)
                    {
                        long dx = (long)candidate.X - settlements[j].X, dz = (long)candidate.Z - settlements[j].Z;
                        score = Math.Min(score, dx * dx + dz * dz);
                    }
                    if (score > best) { best = score; choice = candidate; }
                }
                if (best == long.MinValue || (index > 0 && best < 12000L * 12000))
                    throw new MapGenerationException("Map family cannot fit five connected settlement sites.");
                settlements[index] = choice;
                int cx = World.XCell(choice.X, Step), cz = World.ZCell(choice.Z, Step);
                for (int z = cz - pad; z <= cz + pad + 1; z++)
                    for (int x = cx - pad; x <= cx + pad + 1; x++)
                        heights[z * (Columns + 1) + x] = 0;
            }
        }

        /// <summary>Append a previously unlabelled land cell to its four-neighbor region.</summary>
        private void VisitRegion(int i, int region, int[] labels, int[] queue, ref int tail)
        {
            if (blocked[i] || labels[i] != 0) return;
            labels[i] = region; queue[tail++] = i;
        }

        /// <summary>Read a lattice vertex in integer millimeters, including the final map edge.</summary>
        public int VertexHeight(int x, int z)
        {
            if (x < 0 || x > Columns || z < 0 || z > Rows) throw new ArgumentOutOfRangeException();
            return heights[z * (Columns + 1) + x];
        }

        /// <summary>Read the surface classification of a valid navigation cell.</summary>
        public TerrainSurface SurfaceAt(int x, int z)
        {
            if (x < 0 || x >= Columns || z < 0 || z >= Rows) throw new ArgumentOutOfRangeException();
            return surfaces[z * Columns + x];
        }

        /// <summary>Sample exactly the same two triangles used in the presentation mesh (rounded to millimeters).</summary>
        public int HeightAt(Position position)
        {
            if (NativeAssembly != null) return NativeAssembly.PreviewHeightAt(World.Clamp(position));
            Position p = World.Clamp(position);
            int x = Math.Min(Columns - 1, (p.X + World.HalfWidth) / Step);
            int z = Math.Min(Rows - 1, (p.Z + World.HalfDepth) / Step);
            int u = p.X + World.HalfWidth - x * Step, v = p.Z + World.HalfDepth - z * Step;
            int a = VertexHeight(x, z), b = VertexHeight(x + 1, z), c = VertexHeight(x, z + 1), d = VertexHeight(x + 1, z + 1);
            return u + v <= Step ? a + ((b - a) * u + (c - a) * v) / Step
                : d + ((c - d) * (Step - u) + (b - d) * (Step - v)) / Step;
        }

        /// <summary>Build navigation from immutable terrain; dynamic obstacles remain owned by NavigationGrid.</summary>
        public NavigationGrid CreateNavigation() => NativeAssembly != null ? NativeAssembly.CreateFineNavigation() : new NavigationGrid(blocked, World);

        /// <summary>Remove isolated walkable pockets using the same four-neighbor connectivity as routing.</summary>
        private void SealDisconnectedCells()
        {
            var seen = new bool[blocked.Length]; var queue = new int[blocked.Length];
            int head = 0, tail = 0, start = Rows / 2 * Columns + Columns / 2;
            seen[start] = true; queue[tail++] = start;
            while (head < tail)
            {
                int i = queue[head++], x = i % Columns, z = i / Columns;
                if (x > 0) Visit(i - 1, seen, queue, ref tail);
                if (x + 1 < Columns) Visit(i + 1, seen, queue, ref tail);
                if (z > 0) Visit(i - Columns, seen, queue, ref tail);
                if (z + 1 < Rows) Visit(i + Columns, seen, queue, ref tail);
            }
            for (int i = 0; i < blocked.Length; i++)
                if (!seen[i] && surfaces[i] != TerrainSurface.Water) { blocked[i] = true; surfaces[i] = TerrainSurface.Rock; }
        }

        /// <summary>Append a new reachable cell at most once.</summary>
        private void Visit(int i, bool[] seen, int[] queue, ref int tail)
        {
            if (seen[i] || blocked[i]) return;
            seen[i] = true; queue[tail++] = i;
        }

        /// <summary>Sample smooth integer value noise without platform-dependent random or floating-point state.</summary>
        internal static int Noise(int x, int z, int period, int seed)
        {
            int ix = Floor(x, period), iz = Floor(z, period);
            int tx = Smooth((x - ix * period) * 1000 / period), tz = Smooth((z - iz * period) * 1000 / period);
            return Lerp(Lerp(Hash(ix, iz, seed), Hash(ix + 1, iz, seed), tx),
                Lerp(Hash(ix, iz + 1, seed), Hash(ix + 1, iz + 1, seed), tx), tz);
        }

        /// <summary>Floor-divide negative world coordinates consistently.</summary>
        private static int Floor(int value, int divisor) => value / divisor - (value % divisor < 0 ? 1 : 0);
        /// <summary>Apply a fixed-point smoothstep.</summary>
        private static int Smooth(int t) => t * t * (3000 - 2 * t) / 1000000;
        /// <summary>Interpolate integer noise values.</summary>
        private static int Lerp(int a, int b, int t) => a + (b - a) * t / 1000;
        /// <summary>Mix lattice coordinates and seed into a signed deterministic sample.</summary>
        private static int Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)x * 0x9E3779B9u ^ (uint)z * 0x85EBCA6Bu;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
                return (int)(h % 2001u) - 1000;
            }
        }
    }
}
