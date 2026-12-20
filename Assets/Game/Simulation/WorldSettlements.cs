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
        public const int GeneratorVersion = 7;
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
            int target = TargetCount(world,density,requestedCount);
            if (requestedCount != 0)
            {
                if (target < players + 3) throw new ArgumentOutOfRangeException(nameof(requestedCount),"Reserve three neutral sites.");
                return target;
            }
            if (density == SettlementDensity.Classic) return Math.Max(players + 3, target);

            // Count entire settlements. Village wings, ports and town services are additional buildings.
            long area = (long)world.HalfWidth * world.HalfDepth;
            int normal = area >= 100000000000L ? 92 : area >= 40000000000L ? 64 :
                area >= 12000000000L ? 26 : area >= 6000000000L ? 12 : 7;
            int desired = density == SettlementDensity.Sparse ? normal * 9 / 16 :
                density == SettlementDensity.Dense ? normal * 11 / 8 : normal;
            return Math.Min(MaximumCount, Math.Max(players * 2 + 3, desired));
        }
        /// <summary>Budget one food village per five neutral holdings, keeping all required island reservations.</summary>
        internal static int FoodVillageTarget(int neutral, int reserved) => Math.Max(reserved, (neutral + 4) / 5);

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
            public int Rise, Variation, HomeSide, Region;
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
                if (requestedCount==0 && AllowsIslandStarts(terrain.Family))
                    RequestedCount=Math.Max(RequestedCount,Math.Min(MaximumCount,players*2+3));
                sites=PlanSpacedSites(terrain,starts[0],players,RequestedCount,requestedCount == 0 && density != SettlementDensity.Classic);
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

        /// <summary>Prefer open land between sites. Retry the same geography before sacrificing roster capacity.</summary>
        private static SettlementSite[] PlanSpacedSites(ProceduralTerrain terrain,Position origin,int players,int target,bool automatic)
        {
            int margin = terrain.World.HalfWidth >= 192000 ? 10 : terrain.World.HalfWidth >= 144000 ? 4 : 0;
            for (int extra = margin; extra >= 2; extra /= 2)
            {
                try
                {
                    var plan = PlanSkirmishSites(terrain,origin,players,target,extra,automatic);
                    if (plan.Length == target || (automatic && plan.Length >= players + 3)) return plan;
                }
                catch (MapGenerationException) { /* A smaller buffer can recover a constrained island. */ }
            }
            return PlanSkirmishSites(terrain,origin,players,target,0,automatic);
        }

        /// <summary>Plan original skirmish sites in two phases. Every newly admitted land
        /// component acquires an actual reserved food site before additional homes are placed.
        /// Committed pads are never reassigned or moved to force an otherwise infeasible seed.</summary>
        private static SettlementSite[] PlanSkirmishSites(ProceduralTerrain terrain,Position origin,int players,int target,int extra,bool automatic)
        {
            bool split=AllowsIslandStarts(terrain.Family);
            int w=terrain.Columns,h=terrain.Rows,step=ProceduralTerrain.Step;
            int[] regions=LabelRegions(w,h,i=>terrain.SurfaceAt(i%w,i/w)!=TerrainSurface.Water &&
                terrain.SurfaceAt(i%w,i/w)!=TerrainSurface.Rock);
            int originRegion=regions[terrain.World.ZCell(origin.Z,step)*w+terrain.World.XCell(origin.X,step)];
            // The chosen component must actually contain dry cells.
            if (!split && originRegion==0) throw new MapGenerationException("No dry origin for the start planner.");
            bool[] reachable=Array.ConvertAll(regions,r=>r>0 && (split || r==originRegion));
            int[] shoreDistance=split?ShoreDistances(terrain,regions):null;
            // Summed-area table: discard impossible square pads in constant time before
            // computing the more expensive local height envelope.
            int stride=w+1;
            var unavailable=new int[stride*(h+1)];
            for (int z=0;z<h;z++)
            {
                int row=0;
                for (int x=0;x<w;x++)
                {
                    if (!reachable[z*w+x]) row++;
                    unavailable[(z+1)*stride+x+1]=unavailable[z*stride+x+1]+row;
                }
            }
            bool Clear(int x,int z,int pad)
            {
                if (x<pad || z<pad || x+pad>=w || z+pad>=h) return false;
                int a=x-pad,b=z-pad,c=x+pad+1,d=z+pad+1;
                return unavailable[d*stride+c]-unavailable[b*stride+c]-unavailable[d*stride+a]+unavailable[b*stride+a]==0;
            }
            int seed=WorldMapGeneration.LayerSeed(terrain.Seed,7),pad=GeneratedSettlementLayout.VillagePadCells;
            var candidates=new List<Candidate>();
            for (int z=pad+((seed>>1)&1);z<h-pad;z+=2)
                for (int x=pad+(seed&1);x<w-pad;x+=2)
                {
                    if (!Clear(x,z,pad) || !TrySite(terrain,reachable,x,z,out int rise,pad,GeneratedSettlementLayout.VillageMaximumRise)) continue;
                    int townRise=0;
                    bool town=Clear(x,z,GeneratedSettlementLayout.TownPadCells) &&
                        TrySite(terrain,reachable,x,z,out townRise,GeneratedSettlementLayout.TownPadCells,GeneratedSettlementLayout.TownMaximumRise);
                    var p=new Position(x*step-terrain.World.HalfWidth+step/2,z*step-terrain.World.HalfDepth+step/2);
                    candidates.Add(new Candidate { Position=p,Region=regions[z*w+x],VillageAllowed=true,TownAllowed=town,
                        Rise=rise,TownRise=townRise,Nearest=long.MaxValue,HomeSide=-1,
                        NearWater=split && shoreDistance[z*w+x]>=0 && shoreDistance[z*w+x]<=GeneratedSettlementLayout.PortSearchRadius/step,
                        Variation=ProceduralTerrain.Noise(p.X,p.Z,13000,seed) });
                }
            var sites=new List<SettlementSite>(target);
            var reserved=new SortedDictionary<int,Position>();
            var homesPerRegion=new Dictionary<int,int>();
            int[] homeNeutralCount=new int[players];
            int gap=(GeneratedSettlementLayout.TownPadCells+GeneratedSettlementLayout.VillagePadCells+2+extra)*step;
            // Hard exclusion applies to homes, reserved food sites, and later neutral sites.
            void Claim(Position p,SettlementKind kind,bool measure,bool smallOnly = false)
            {
                for (int i=0;i<candidates.Count;i++)
                {
                    Candidate c=candidates[i];
                    c.VillageAllowed &= GeneratedSettlementLayout.Separated(c.Position,SettlementKind.Village,p,kind,smallOnly ? 0 : extra);
                    if (!smallOnly) c.TownAllowed &= GeneratedSettlementLayout.Separated(c.Position,SettlementKind.Fortress,p,kind,Match.IsTownHall(kind) ? 2*extra : extra);
                    if (measure) c.Nearest=Math.Min(c.Nearest,c.Position.DistanceSquared(p));
                    candidates[i]=c;
                }
            }
            void Append(Position p,SettlementKind kind,int owner)
            {
                sites.Add(new SettlementSite(sites.Count,p,kind,owner,
                    NearWater(terrain,p,GeneratedSettlementLayout.WaterSearchCells(kind,true))));
            }
            for (int f=0;f<players;f++)
            {
                // A separated village exists iff at least one of the four extrema falls
                // outside the prospective town pad. Reserve a real candidate after choosing it.
                var extents=new Dictionary<int,(int minX,int maxX,int minZ,int maxZ)>();
                foreach (var c in candidates)
                {
                    if (!c.VillageAllowed || reserved.ContainsKey(c.Region)) continue;
                    if (!extents.TryGetValue(c.Region,out var e)) e=(c.Position.X,c.Position.X,c.Position.Z,c.Position.Z);
                    else e=(Math.Min(e.minX,c.Position.X),Math.Max(e.maxX,c.Position.X),
                        Math.Min(e.minZ,c.Position.Z),Math.Max(e.maxZ,c.Position.Z));
                    extents[c.Region]=e;
                }
                int best=-1; long bestScore=long.MinValue;
                int sx=(seed&1)==0?1:-1,sz=(seed&2)==0?1:-1;
                for (int i=0;i<candidates.Count;i++)
                {
                    var c=candidates[i]; if (!c.TownAllowed) continue;
                    bool newRegion=!reserved.ContainsKey(c.Region);
                    if (newRegion)
                    {
                        if (reserved.Count>=target-players || split && !c.NearWater ||
                            !extents.TryGetValue(c.Region,out var e) ||
                            c.Position.X-e.minX<gap && e.maxX-c.Position.X<gap &&
                            c.Position.Z-e.minZ<gap && e.maxZ-c.Position.Z<gap) continue;
                    }
                    long score=f==0?(long)(sx*c.Position.X+sz*c.Position.Z)*20000L:c.Nearest;
                    score+=c.Variation*30000L-c.TownRise*80000L;
                    // Distribute players among suitable islands, without permitting an
                    // island that cannot be provisioned or a home on an inaccessible pad.
                    if (split && newRegion) score+=1000000000000000L;
                    else if (split && homesPerRegion.TryGetValue(c.Region,out int occupants))
                        score-=occupants*(long)gap*gap;
                    if (score>bestScore) { bestScore=score; best=i; }
                }
                if (best<0) throw new MapGenerationException($"No feasible complete home and food reservation for player {f+1}.");
                Candidate chosen=candidates[best];
                Append(chosen.Position,SettlementKind.Fortress,f);
                Claim(chosen.Position,SettlementKind.Fortress,true);
                homesPerRegion.TryGetValue(chosen.Region,out int count);
                homesPerRegion[chosen.Region]=count+1;
                if (!reserved.ContainsKey(chosen.Region))
                {
                    int food=-1;long foodScore=long.MinValue;
                    for (int i=0;i<candidates.Count;i++)
                    {
                        var c=candidates[i];
                        if (!c.VillageAllowed || c.Region!=chosen.Region) continue;
                        long preferred = gap + extra * step;
                        long score=-Math.Abs(c.Position.DistanceSquared(chosen.Position)-preferred*preferred)-c.Rise*50000L;
                        // Prefer land unsuitable for another complete town.
                        if (!c.TownAllowed) score+=(long)gap*gap/(extra == 0 ? 1 : 8);
                        if (score>foodScore) { foodScore=score;food=i; }
                    }
                    if (food<0) throw new MapGenerationException("Local food reservation was lost.");
                    Position foodPosition=candidates[food].Position;
                    reserved.Add(chosen.Region,foodPosition);
                    Claim(foodPosition,SettlementKind.Village,false);
                }
            }
            foreach (var pair in reserved)
            {
                Append(pair.Value,SettlementKind.Village,-1);
                Claim(pair.Value,SettlementKind.Village,true);
                int nearestHome=NearestHome(pair.Value,pair.Key);
                if (nearestHome>=0) homeNeutralCount[nearestHome]++;
            }
            // Cache nearest reachable home; remaining neutral sites follow the existing
            // commerce/food role inventory, without creating any new gameplay rules.
            for (int i=0;i<candidates.Count;i++)
            {
                Candidate c=candidates[i]; c.HomeSide=NearestHome(c.Position,c.Region);candidates[i]=c;
            }
            // Keep the open town layout. Smaller holdings can occupy the remaining dry gaps.
            // Food reservations already cover every inhabited land component.
            int foodCount = reserved.Count, tradeCount = 0;
            int foodTarget = FoodVillageTarget(target - players, foodCount);
            int primary = automatic ? Math.Min(target, Math.Max(players + 3, (target + 1) / 2)) : target;
            Fill(primary, false);
            if (automatic && sites.Count < target)
            {
                // Recheck the smaller envelopes against every committed site. Only the optional
                // spacing margin changes. Never release a footprint or move an existing town.
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    c.VillageAllowed = c.HomeSide >= 0;
                    foreach (var site in sites)
                    {
                        if (!c.VillageAllowed) break;
                        int margin = Match.IsTownHall(site.Kind) ? Math.Min(extra, 4) : 0;
                        c.VillageAllowed = GeneratedSettlementLayout.Separated(c.Position, SettlementKind.Village,
                            site.Position, site.Kind, margin);
                    }
                    candidates[i] = c;
                }
                Fill(target, true);
            }

            void Fill(int limit, bool smallOnly)
            {
                while (sites.Count < limit)
                {
                    int neutral = sites.Count - players - reserved.Count + 1;
                    SettlementKind kind = NeutralKind(neutral, target - players);
                    bool townSlot = !smallOnly && Match.IsTownHall(kind) && PlanningCapacity(terrain.World) >= 16;
                    // Explicit counts also use the role mix, but retain their exact placement requirement.
                    bool foodDue = neutral > 2 && foodCount < foodTarget &&
                        (sites.Count - players + 1) * foodTarget > foodCount * (target - players);
                    kind = townSlot ? SettlementKind.Fortress : foodDue ? SettlementKind.Village :
                        (tradeCount & 1) == 0 ? SettlementKind.GallicOutpost : SettlementKind.RomanOutpost;
                    int best = -1;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        long scoreBest = long.MinValue;
                        bool town = Match.IsTownHall(kind);
                        long balance = smallOnly ? 12000L * 12000 : (long)gap * gap / 2;
                        for (int i = 0; i < candidates.Count; i++)
                        {
                            var c = candidates[i];
                            if (c.HomeSide < 0 || (town ? !c.TownAllowed : !c.VillageAllowed)) continue;
                            long score = c.Nearest - homeNeutralCount[c.HomeSide] * balance +
                                c.Variation * 20000L - (town ? c.TownRise : c.Rise) * 80000L;
                            if (score > scoreBest) { scoreBest = score; best = i; }
                        }
                        if (best >= 0 || !town) break;
                        kind = (tradeCount & 1) == 0 ? SettlementKind.GallicOutpost : SettlementKind.RomanOutpost;
                    }
                    if (best < 0) break;
                    var chosen = candidates[best];
                    if (kind == SettlementKind.Village) foodCount++;
                    else if (!Match.IsTownHall(kind)) tradeCount++;
                    Append(chosen.Position, kind, -1);
                    homeNeutralCount[chosen.HomeSide]++;
                    Claim(chosen.Position, kind, true, smallOnly);
                }
            }
            return sites.ToArray();

            int NearestHome(Position p,int region)
            {
                int best=-1;long distance=long.MaxValue;
                for (int i=0;i<players;i++)
                {
                    Position home=sites[i].Position;
                    int homeRegion=regions[terrain.World.ZCell(home.Z,step)*w+terrain.World.XCell(home.X,step)];
                    if (homeRegion!=region) continue;
                    long next=p.DistanceSquared(home);
                    if (next<distance) { distance=next;best=i; }
                }
                return best;
            }
        }

        /// <summary>Only explicitly multi-land presets distribute planned starts across disconnected land.</summary>
        internal static bool AllowsIslandStarts(MapFamily family) =>
            family == MapFamily.SmallIslands || family == MapFamily.LargeIslands || family == MapFamily.Mediterranean;

        /// <summary>Multi-source dry distance to launchable shores; never cross another island.</summary>
        private static int[] ShoreDistances(ProceduralTerrain terrain,int[] regions)
        {
            int w=terrain.Columns,h=terrain.Rows; var distances=new int[regions.Length]; Array.Fill(distances,-1);
            var queue=new int[regions.Length]; int head=0,tail=0;
            foreach (Position shore in terrain.Hydrology.ShoreSites())
            {
                int i=terrain.World.ZCell(shore.Z,ProceduralTerrain.Step)*w+terrain.World.XCell(shore.X,ProceduralTerrain.Step);
                if (regions[i]==0 || distances[i]>=0) continue;
                distances[i]=0; queue[tail++]=i;
            }
            while (head<tail)
            {
                int i=queue[head++],x=i%w,z=i/w;
                if (x>0) Visit(i-1); if (x+1<w) Visit(i+1);
                if (z>0) Visit(i-w); if (z+1<h) Visit(i+w);
                void Visit(int cell)
                {
                    if (regions[cell]!=regions[i] || distances[cell]>=0) return;
                    distances[cell]=distances[i]+1; queue[tail++]=cell;
                }
            }
            return distances;
        }

        /// <summary>Stable cardinal component labels; zero indicates an obstacle. Shared by settlement and road planning.</summary>
        internal static int[] LabelRegions(int width, int height, Func<int,bool> passable)
        {
            var labels = new int[width*height]; var queue = new int[labels.Length];
            int region = 0;
            for (int start = 0; start < labels.Length; start++)
            {
                if (labels[start] != 0 || !passable(start)) continue;
                region++; int head = 0, tail = 0;
                Visit(start);
                while (head < tail)
                {
                    int i = queue[head++], x = i % width, z = i / width;
                    if (x > 0) Visit(i - 1); if (x + 1 < width) Visit(i + 1);
                    if (z > 0) Visit(i - width); if (z + 1 < height) Visit(i + width);
                }
                void Visit(int cell)
                {
                    if (labels[cell] != 0 || !passable(cell)) return;
                    labels[cell] = region; queue[tail++] = cell;
                }
            }
            return labels;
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
        private static bool NearWater(ProceduralTerrain t, Position p, int radius = 8)
        {
            int x = t.World.XCell(p.X, ProceduralTerrain.Step), z = t.World.ZCell(p.Z, ProceduralTerrain.Step);
            for (int dz = -radius; dz <= radius; dz++) for (int dx = -radius; dx <= radius; dx++)
                if (dx * dx + dz * dz <= radius * radius && x + dx >= 0 && x + dx < t.Columns && z + dz >= 0 && z + dz < t.Rows &&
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
