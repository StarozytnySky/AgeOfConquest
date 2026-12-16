using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum SettlementDensity : byte { Classic, Sparse, Normal, Dense }
    public enum SettlementKind : byte { Village, Fortress, City, Shipyard, GallicOutpost, RomanOutpost }

    /// <summary>Immutable settlement site with stable identity, type and environmental metadata.</summary>
    public readonly struct SettlementSite
    {
        public readonly int Id, HomeFaction;
        public readonly Position Position;
        public readonly SettlementKind Kind;
        public readonly bool NearWater;
        internal SettlementSite(int id, Position position, SettlementKind kind, int homeFaction, bool nearWater)
        {
            Id = id; Position = position; Kind = kind; HomeFaction = homeFaction; NearWater = nearWater;
        }
        public int FootprintRadius => Kind == SettlementKind.City ? 5000 : Kind == SettlementKind.Fortress ? 4000 : 2500;
    }

    /// <summary>Versioned, deterministic distribution of neutral settlements on the playable land component.</summary>
    public sealed class WorldSettlements
    {
        public const int GeneratorVersion = 3;
        public const int MinimumCount = 5, MaximumCount = 96;
        public const int ExtraSeparation = 18000;
        public const int SitePadCells = 3;
        public const int MaximumSiteRise = 1000;
        private readonly SettlementSite[] sites;
        public SettlementDensity Density { get; }
        public int RequestedCount { get; }
        public int Count => sites.Length;
        public int PlayerCount { get; } = 2;
        public bool PlannedStarts { get; }
        /// <summary>Conservative illustrative roster ceiling by world area; actual dry land and complete
        /// footprints must still pass the planner, so a supported size never guarantees a seed.</summary>
        public static int PlanningCapacity(WorldLayout world)
        {
            if (world==null) throw new ArgumentNullException(nameof(world));
            long area=(long)world.HalfWidth*world.HalfDepth;
            long baseArea=(long)WorldLayout.Prototype.HalfWidth*WorldLayout.Prototype.HalfDepth;
            return area>=64*baseArea?32:area>=16*baseArea?16:area>=4*baseArea?8:4;
        }

        /// <summary>Reserve at least three neutral settlements in addition to the complete roster.</summary>
        public static int SkirmishTargetCount(WorldLayout world, SettlementDensity density, int requestedCount, int players)
        {
            if (players<2 || players>Match.RosterCapacity || players>Match.MaximumPlayers && players>PlanningCapacity(world)) throw new ArgumentOutOfRangeException(nameof(players));
            int target=TargetCount(world,density,requestedCount);
            if (requestedCount!=0 && target<players+3) throw new ArgumentOutOfRangeException(nameof(requestedCount),"Reserve three neutral sites.");
            return Math.Max(players+3, requestedCount==0 && density!=SettlementDensity.Classic ? Math.Max(target,Math.Min(MaximumCount,players*2+3)) : target);
        }
        public bool ReachedTarget => Count == RequestedCount;

        /// <summary>Expose authored sites without applying the procedural count or separation rules.</summary>
        internal WorldSettlements(SettlementSite[] authored)
        {
            sites=(SettlementSite[])authored.Clone(); RequestedCount=sites.Length; Density=SettlementDensity.Classic;
        }

        private struct Candidate
        {
            public Position Position;
            public long Nearest;
            public int Rise, Variation, HomeSide;
            public bool NearWater, VillageAllowed, TownAllowed;
            public int TownRise;
        }

        /// <summary>Compute a bounded density target from world area; zero override selects this preset.</summary>
        public static int TargetCount(WorldLayout world, SettlementDensity density, int requestedCount = 0)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!Enum.IsDefined(typeof(SettlementDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
            if (requestedCount != 0 && (requestedCount < MinimumCount || requestedCount > MaximumCount))
                throw new ArgumentOutOfRangeException(nameof(requestedCount));
            if (requestedCount != 0) return requestedCount;
            if (density == SettlementDensity.Classic) return MinimumCount;
            long area = (long)world.HalfWidth * world.HalfDepth;
            const long baseArea = 48000L * 32000;
            return (int)Math.Min(MaximumCount, MinimumCount + (int)density + (area - baseArea) * (int)density / (2 * baseArea));
        }

        /// <summary>Preserve compatible starting sites, then add clear, separated, reachable neutral sites up to the requested target.</summary>
        internal WorldSettlements(ProceduralTerrain terrain, Position[] starts, SettlementDensity density, int requestedCount, int players=2, bool plannedStarts=false)
        {
            PlayerCount=plannedStarts?players:2; PlannedStarts=plannedStarts;
            if (plannedStarts)
            {
                Density=density; RequestedCount=SkirmishTargetCount(terrain.World,density,requestedCount,players);
                sites=PlanSkirmishSites(terrain,starts[0],players,RequestedCount);
                if (sites.Length<players+3 || requestedCount!=0 && sites.Length!=RequestedCount)
                    throw new MapGenerationException($"Only {sites.Length} suitable sites for {players} players and target {RequestedCount}. Complete settlement pads require a larger map or fewer sites.");
                return;
            }
            Density = density; RequestedCount = TargetCount(terrain.World, density, requestedCount);
            var result = new List<SettlementSite>(RequestedCount);
            for (int i = 0; i < starts.Length; i++)
                result.Add(new SettlementSite(i, starts[i], i < 2 ? SettlementKind.Fortress : SettlementKind.Village,
                    i < 2 ? i : -1, NearWater(terrain, starts[i])));
            if (RequestedCount == result.Count) { sites = result.ToArray(); return; }

            int[] neutralNearHome = new int[2];
            for (int i = 2; i < starts.Length; i++)
            {
                int side = HomeSide(starts[i], starts);
                if (side >= 0) neutralNearHome[side]++;
            }
            bool[] reachable = ConnectedLand(terrain, starts[0]);
            var candidates = new List<Candidate>();
            int step = ProceduralTerrain.Step, pad = SitePadCells;
            long minDistance = (long)ExtraSeparation * ExtraSeparation;
            // Fixed lattice phase is seed-dependent; candidates remain in stable row-major order.
            int xPhase = terrain.Seed & 1, zPhase = (terrain.Seed >> 1) & 1;
            for (int z = pad + zPhase; z < terrain.Rows - pad; z += 2)
                for (int x = pad + xPhase; x < terrain.Columns - pad; x += 2)
                {
                    if (!TrySite(terrain, reachable, x, z, out int rise)) continue;
                    var p = new Position(x * step - terrain.World.HalfWidth + step / 2, z * step - terrain.World.HalfDepth + step / 2);
                    long nearest = long.MaxValue;
                    foreach (SettlementSite site in result) nearest = Math.Min(nearest, p.DistanceSquared(site.Position));
                    if (nearest < minDistance) continue;
                    candidates.Add(new Candidate { Position = p, Nearest = nearest, Rise = rise,
                        NearWater = NearWater(terrain, p), HomeSide = HomeSide(p, starts), Variation = ProceduralTerrain.Noise(p.X, p.Z, 16000, terrain.Seed ^ 0x37A5C91) });
                }
            // Incremental nearest-distance updates avoid repeatedly comparing each candidate with every prior site.
            while (result.Count < RequestedCount)
            {
                int next = result.Count - MinimumCount;
                SettlementKind kind = next % 4 == 0 ? SettlementKind.City : next % 4 == 2 ? SettlementKind.Fortress : SettlementKind.Village;
                int best = -1; long bestScore = long.MinValue;
                for (int i = 0; i < candidates.Count; i++)
                {
                    Candidate c = candidates[i];
                    if (c.Nearest < minDistance) continue;
                    long score = c.Nearest - c.Rise * 100000L + c.Variation * 40000L;
                    if (kind == SettlementKind.City && c.NearWater) score += 80000000L;
                    // Mildly favor the less served home; never compromise clearance or separation.
                    if (c.HomeSide >= 0 && neutralNearHome[c.HomeSide] < neutralNearHome[1 - c.HomeSide]) score += minDistance / 2;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) break; // No forced land bridges or overlapping sites to hit an arbitrary count.
                Candidate chosen = candidates[best];
                result.Add(new SettlementSite(result.Count, chosen.Position, kind, -1, chosen.NearWater));
                if (chosen.HomeSide >= 0) neutralNearHome[chosen.HomeSide]++;
                for (int i = 0; i < candidates.Count; i++)
                {
                    Candidate c = candidates[i];
                    c.Nearest = Math.Min(c.Nearest, c.Position.DistanceSquared(chosen.Position));
                    candidates[i] = c;
                }
            }
            sites = result.ToArray();
        }

        /// <summary>Plan the complete modular footprints before roads, objects and vegetation.
        /// A site can be suitable for a village but too small for a fortress.</summary>
        private static SettlementSite[] PlanSkirmishSites(ProceduralTerrain terrain,Position origin,int players,int target)
        {
            var reachable=ConnectedLand(terrain,origin);
            var candidates=new List<Candidate>();
            int step=ProceduralTerrain.Step, pad=GeneratedSettlementLayout.VillagePadCells;
            int xPhase=terrain.Seed&1, zPhase=(terrain.Seed>>1)&1;
            for (int z=pad+zPhase;z<terrain.Rows-pad;z+=2)
                for (int x=pad+xPhase;x<terrain.Columns-pad;x+=2)
                {
                    if (!TrySite(terrain,reachable,x,z,out int rise,pad,GeneratedSettlementLayout.VillageMaximumRise)) continue;
                    bool town=TrySite(terrain,reachable,x,z,out int townRise,GeneratedSettlementLayout.TownPadCells,GeneratedSettlementLayout.TownMaximumRise);
                    var point=new Position(x*step-terrain.World.HalfWidth+step/2,z*step-terrain.World.HalfDepth+step/2);
                    candidates.Add(new Candidate { Position=point,Rise=rise,TownRise=townRise,
                        VillageAllowed=true,TownAllowed=town,Nearest=long.MaxValue,
                        Variation=ProceduralTerrain.Noise(point.X,point.Z,18000,terrain.Seed^0x37A5C91) });
                }
            var result=new List<SettlementSite>(target);
            var nearby=new int[players];
            long separation=(long)ExtraSeparation*ExtraSeparation;
            int direction=(int)((uint)(terrain.Seed*unchecked((int)0x9E3779B9u))%8);
            int[] dx={1,1,0,-1,-1,-1,0,1}, dz={0,1,1,1,0,-1,-1,-1};
            while (result.Count<target)
            {
                int index=result.Count; bool home=index<players;
                int neutral=index-players, neutralTarget=target-players;
                SettlementKind kind=home?SettlementKind.Fortress:NeutralKind(neutral,neutralTarget);
                if (!home && Match.IsTownHall(kind) && PlanningCapacity(terrain.World)<16) kind=SettlementKind.Village;
                int best=-1,bestSide=-1;
                for (int fallback=0;fallback<2;fallback++)
                {
                    bool town=Match.IsTownHall(kind);
                    long bestScore=long.MinValue;
                    for (int i=0;i<candidates.Count;i++)
                    {
                        Candidate c=candidates[i];
                        if (town ? !c.TownAllowed : !c.VillageAllowed) continue;
                        int side=-1;
                        long score;
                        if (index==0)
                            score=(long)c.Position.X*dx[direction]*10000L+(long)c.Position.Z*dz[direction]*10000L;
                        else
                        {
                            score=c.Nearest;
                            if (!home)
                            {
                                long distance=long.MaxValue;
                                for (int f=0;f<players;f++)
                                {
                                    long d=c.Position.DistanceSquared(result[f].Position);
                                    if (d<distance) { distance=d; side=f; }
                                }
                                score-=nearby[side]*separation;
                            }
                        }
                        score+=c.Variation*40000L-(town?c.TownRise:c.Rise)*100000L;
                        if (score>bestScore) { bestScore=score; best=i; bestSide=side; }
                    }
                    if (best>=0 || home || !town) break;
                    // An optional neutral fortress may become a village, never an overlapping fortress.
                    kind=SettlementKind.Village;
                }
                if (best<0) break;
                Candidate chosen=candidates[best];
                result.Add(new SettlementSite(index,chosen.Position,kind,home?index:-1,NearWater(terrain,chosen.Position)));
                if (bestSide>=0 && kind==SettlementKind.Village) nearby[bestSide]++;
                for (int i=0;i<candidates.Count;i++)
                {
                    Candidate c=candidates[i];
                    c.Nearest=Math.Min(c.Nearest,c.Position.DistanceSquared(chosen.Position));
                    c.VillageAllowed &= GeneratedSettlementLayout.Separated(c.Position,SettlementKind.Village,chosen.Position,kind);
                    c.TownAllowed &= GeneratedSettlementLayout.Separated(c.Position,SettlementKind.Fortress,chosen.Position,kind);
                    candidates[i]=c;
                }
            }
            return result.ToArray();
        }

        /// <summary>Give small worlds food and both trade outposts; larger worlds add more villages,
        /// trade routes and optional neutral fortresses without converting placed sites later.</summary>
        private static SettlementKind NeutralKind(int index,int total)
        {
            // Even if capacity truncates an automatic target, retain food and both trade roles.
            if (index==0) return SettlementKind.Village;
            if (index==1) return SettlementKind.GallicOutpost;
            if (index==2) return SettlementKind.RomanOutpost;
            if (index<5 || total<=5) return SettlementKind.Village;
            int slot=(index-5)%8;
            return slot==0?SettlementKind.GallicOutpost:slot==1?SettlementKind.RomanOutpost:
                slot==4?SettlementKind.Fortress:SettlementKind.Village;
        }

        /// <summary>Read a site by its stable zero-based generation identifier.</summary>
        public SettlementSite At(int index) => sites[index];

        /// <summary>Find the nearer home by geometric distance; exact ties remain neutral for placement scoring.</summary>
        private static int HomeSide(Position p, Position[] starts)
        {
            long a = p.DistanceSquared(starts[0]), b = p.DistanceSquared(starts[1]);
            return a == b ? -1 : a < b ? 0 : 1;
        }

        /// <summary>Require a connected 14 m square with gentle relief; never mutate terrain or hydrology.</summary>
        private static bool TrySite(ProceduralTerrain t, bool[] reachable, int x, int z, out int rise, int pad = SitePadCells, int maximumRise = MaximumSiteRise)
        {
            rise = 0;
            if (x<pad || z<pad || x+pad>=t.Columns || z+pad>=t.Rows) return false;
            for (int dz = -pad; dz <= pad; dz++) for (int dx = -pad; dx <= pad; dx++)
                if (!reachable[(z + dz) * t.Columns + x + dx]) return false;
            int low = int.MaxValue, high = int.MinValue;
            for (int dz = -pad; dz <= pad + 1; dz++) for (int dx = -pad; dx <= pad + 1; dx++)
            {
                int h = t.VertexHeight(x + dx, z + dz);
                low = Math.Min(low, h); high = Math.Max(high, h);
            }
            rise = high - low; return rise <= maximumRise;
        }

        /// <summary>Record water proximity as a future logistics/resource hint, not a port or resource grant.</summary>
        private static bool NearWater(ProceduralTerrain t, Position p)
        {
            int x = t.World.XCell(p.X, ProceduralTerrain.Step), z = t.World.ZCell(p.Z, ProceduralTerrain.Step);
            for (int dz = -8; dz <= 8; dz++) for (int dx = -8; dx <= 8; dx++)
                if (dx * dx + dz * dz <= 64 && x + dx >= 0 && x + dx < t.Columns && z + dz >= 0 && z + dz < t.Rows &&
                    t.SurfaceAt(x + dx, z + dz) == TerrainSurface.Water) return true;
            return false;
        }

        /// <summary>Flood the home component using the same four-neighbor connectivity as land navigation.</summary>
        private static bool[] ConnectedLand(ProceduralTerrain t, Position origin)
        {
            int w = t.Columns, h = t.Rows;
            var seen = new bool[w * h]; var queue = new int[seen.Length];
            int head = 0, tail = 0;
            Visit(t.World.ZCell(origin.Z, ProceduralTerrain.Step) * w + t.World.XCell(origin.X, ProceduralTerrain.Step));
            while (head < tail)
            {
                int cell = queue[head++], x = cell % w, z = cell / w;
                if (x > 0) Visit(cell - 1); if (x + 1 < w) Visit(cell + 1);
                if (z > 0) Visit(cell - w); if (z + 1 < h) Visit(cell + w);
            }
            return seen;
            void Visit(int cell)
            {
                if (seen[cell]) return;
                TerrainSurface surface = t.SurfaceAt(cell % w, cell / w);
                if (surface == TerrainSurface.Water || surface == TerrainSurface.Rock) return;
                seen[cell] = true; queue[tail++] = cell;
            }
        }
    }
}
