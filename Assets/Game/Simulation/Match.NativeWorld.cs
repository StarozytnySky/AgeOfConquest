using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Explicit source ownership policy for a development authored match.</summary>
    public sealed class NativeMatchPlan
    {
        private readonly Dictionary<int,int> owners = new Dictionary<int,int>();
        public NativeWorldAssembly Assembly { get; }
        public ClassicMatchOptions Options { get; }
        private readonly Position[] sourceStarts;
        private readonly int[] sourceColors;
        private Dictionary<int,int[]> experimentalGatePanels;
        private Dictionary<int,Position[]> experimentalAccessPoints;
        private Dictionary<int,Position[]> experimentalWaterPorts;
        private HashSet<int> previewLandmarkIds;
        public bool HasMixedHomePreview { get; private set; }
        /// <summary>Number of explicitly admitted, non-selectable computer participants.</summary>
        public int ComputerOnlyPreviewCount { get; private set; }
        public bool HasUnmappedLandmarkPreview => previewLandmarkIds != null && previewLandmarkIds.Count > 0;

        /// <summary>Local scenario compatibility uses the verified source with modern engine rules.</summary>
        public bool IsLocalCompatibility { get; private set; }
        public WorldSeason Season { get; private set; } = WorldSeason.Spring;
        public int SelectableSourceSlotCount { get; private set; }
        public int DeclaredAiSlotCount { get; private set; }
        public IReadOnlyList<string> CompatibilityNotes { get; private set; } = Array.Empty<string>();
        private int[] compatibilityHomeIds;
        private HashSet<int> compatibilityNeutralOwners;

        internal int CompatibilityHomeId(int faction) => compatibilityHomeIds==null ? -1 : compatibilityHomeIds[faction];
        internal bool IsCompatibilityNeutralOwner(int code) => compatibilityNeutralOwners!=null && compatibilityNeutralOwners.Contains(code);


        /// <summary>Copy preview exceptions without relaxing the general owner mapping.</summary>
        private NativeMatchPlan CopyPreviewPolicy(NativeMatchPlan plan)
        {
            plan.HasMixedHomePreview=HasMixedHomePreview;
            plan.ComputerOnlyPreviewCount=ComputerOnlyPreviewCount;
            plan.previewLandmarkIds=previewLandmarkIds;
            plan.IsLocalCompatibility=IsLocalCompatibility;
            plan.Season=Season;
            plan.SelectableSourceSlotCount=SelectableSourceSlotCount;
            plan.DeclaredAiSlotCount=DeclaredAiSlotCount;
            plan.CompatibilityNotes=CompatibilityNotes;
            plan.compatibilityHomeIds=compatibilityHomeIds;
            plan.compatibilityNeutralOwners=compatibilityNeutralOwners;
            return plan;
        }

        /// <summary>Only explicitly reviewed owner-independent landmarks may bypass faction resolution.</summary>
        internal bool TryResolveObjectOwner(NativePlacedObject obj,out int owner)
        {
            if (TryResolveOwner(obj.Source.Owner,out owner)) return true;
            return obj.Role==NativeObjectRole.Stonehenge && previewLandmarkIds!=null && previewLandmarkIds.Contains(obj.Source.Id);
        }

        /// <summary>Report whether a separate, validated water and port candidate pack was admitted.</summary>
        public bool ExperimentalWaterEnabled => experimentalWaterPorts != null;

        /// <summary>Admit exact land/water endpoint pairs or explicit unavailable entries for all source ports.</summary>
        public NativeMatchPlan WithExperimentalWaterPorts(IReadOnlyDictionary<int,int[]> ports)
        {
            if (ports==null) throw new ArgumentNullException(nameof(ports));
            var codes=new int[Options.PlayerCount];
            foreach (var owner in owners) codes[owner.Value]=owner.Key;
            var plan=new NativeMatchPlan(Assembly,Options,codes,sourceStarts,sourceColors);
            plan.experimentalGatePanels=experimentalGatePanels;
            plan.experimentalAccessPoints=experimentalAccessPoints;
            var validated=new Dictionary<int,Position[]>();
            foreach (var obj in Assembly.Objects)
            {
                if (obj.Role!=NativeObjectRole.Port) continue;
                if (!ports.TryGetValue(obj.Source.Id,out var values) || values==null ||
                    (values.Length!=0 && values.Length!=4))
                    throw new ArgumentException("Missing or malformed port candidate.");
                if (values.Length==0) { validated.Add(obj.Source.Id,Array.Empty<Position>()); continue; }
                for (int i=0;i<4;i+=2)
                {
                    int x=values[i],y=values[i+1];
                    if (x<0 || y<0 || x>=Assembly.Source.Width || y>=Assembly.Source.Height ||
                        Math.Abs((long)x-obj.Source.X)>512 || Math.Abs((long)y-obj.Source.Y)>512)
                        throw new ArgumentException("Port candidate outside source bounds.");
                }
                if (Assembly.IsDiagnosticLandBlocked(values[0],values[1]) ||
                    !Assembly.IsDiagnosticWaterNavigable(values[2],values[3]))
                    throw new ArgumentException("Port requires separate free land and water points.");
                validated.Add(obj.Source.Id,new[]{Assembly.Project(values[0],values[1]),Assembly.Project(values[2],values[3])});
            }
            if (validated.Count!=ports.Count) throw new ArgumentException("Unexpected source port identity.");
            plan.experimentalWaterPorts=validated;
            return CopyPreviewPolicy(plan);
        }

        /// <summary>Read a complete port pair only when admitted.</summary>
        internal bool TryGetExperimentalWaterPort(int sourceId,out Position land,out Position water)
        {
            land=water=default;
            if (experimentalWaterPorts==null || !experimentalWaterPorts.TryGetValue(sourceId,out var pair) ||
                pair.Length!=2) return false;
            land=pair[0]; water=pair[1]; return true;
        }


        /// <summary>Report whether the optional provisional building-point policy was admitted.</summary>
        public bool ExperimentalAccessEnabled => experimentalAccessPoints != null;

        /// <summary>Copy and validate local candidate coordinates without altering the source mask.</summary>
        public NativeMatchPlan WithExperimentalAccessPoints(IReadOnlyDictionary<int,int[]> points)
        {
            if (points == null || points.Count == 0) throw new ArgumentException("Missing access candidates.");
            var codes = new int[Options.PlayerCount];
            foreach (var owner in owners) codes[owner.Value] = owner.Key;
            var plan = new NativeMatchPlan(Assembly,Options,codes,sourceStarts,sourceColors);
            plan.experimentalGatePanels = experimentalGatePanels;
            var validated = new Dictionary<int,Position[]>();
            foreach (var entry in points)
            {
                if (!Assembly.TryGetObject(entry.Key,out var obj) || !IsAccessCandidateClass(obj.Source.ClassName) ||
                    entry.Value == null || entry.Value.Length > 64 || entry.Value.Length % 2 != 0)
                    throw new ArgumentException("Invalid building access candidate.");
                var result = new Position[entry.Value.Length/2];
                var unique = new HashSet<Position>();
                for (int i=0;i<result.Length;i++)
                {
                    int x=entry.Value[i*2], y=entry.Value[i*2+1];
                    if (x<0 || y<0 || x>=Assembly.Source.Width || y>=Assembly.Source.Height ||
                        Math.Abs((long)x-obj.Source.X)>512 || Math.Abs((long)y-obj.Source.Y)>512 ||
                        Assembly.IsDiagnosticLandBlocked(x,y))
                        throw new ArgumentException("Access candidate must be nearby free source land.");
                    var point=Assembly.Project(x,y);
                    if (!unique.Add(point)) throw new ArgumentException("Duplicate access candidate.");
                    result[i]=point;
                }
                validated.Add(entry.Key,result);
            }
            foreach (var obj in Assembly.Objects)
                if (IsAccessCandidateClass(obj.Source.ClassName) && !validated.ContainsKey(obj.Source.Id))
                    throw new ArgumentException("Missing authored building access record.");
            plan.experimentalAccessPoints=validated;
            plan.experimentalWaterPorts=experimentalWaterPorts;
            return CopyPreviewPolicy(plan);
        }

        /// <summary>Match the audited class scope of the seasonal local access exporter.</summary>
        private static bool IsAccessCandidateClass(string cls)
        {
            switch ((cls??"").ToLowerInvariant())
            {
                case "gtownhall": case "rtownhall": case "gvillage": case "rvillage":
                case "goutpost": case "routpost": case "gbarracks": case "rbarracks":
                case "garena1": case "garena2": case "rarena":
                case "gtavern": case "rtavern": case "rtavern2": case "rtemple": case "gdruidhouse":
                    return true;
                default: return false;
            }
        }

        /// <summary>Read immutable plan-owned candidate points; an empty record is explicitly unavailable.</summary>
        internal bool TryGetExperimentalAccessPoints(int sourceId,out Position[] points)
        {
            points=null;
            return experimentalAccessPoints!=null && experimentalAccessPoints.TryGetValue(sourceId,out points);
        }

        /// <summary>True only for a separately admitted geometric gate experiment, not native collision parity.</summary>
        public bool ExperimentalGatePanelsEnabled => experimentalGatePanels != null;

        /// <summary>Return a new plan with complete, bounded source gate candidates; never alter the source map.</summary>
        public NativeMatchPlan WithExperimentalGatePanels(IReadOnlyDictionary<int,int[]> panels)
        {
            if (panels == null) throw new ArgumentNullException(nameof(panels));
            var codes = new int[Options.PlayerCount];
            foreach (var owner in owners) codes[owner.Value] = owner.Key;
            var plan = new NativeMatchPlan(Assembly,Options,codes,sourceStarts,sourceColors);
            var validated = new Dictionary<int,int[]>();
            int columns = Assembly.Source.Width / 16, rows = Assembly.Source.Height / 16;
            foreach (var obj in Assembly.Objects)
            {
                if (obj.Role != NativeObjectRole.Gate) continue;
                if (!panels.TryGetValue(obj.Source.Id,out var cells) || cells == null || cells.Length == 0 || cells.Length > 64)
                    throw new ArgumentException("Missing or oversized experimental gate panel.");
                int cx = (obj.Source.X+7)/16, cy = (obj.Source.Y+7)/16;
                var unique = new SortedSet<int>();
                foreach (int cell in cells)
                {
                    if (cell < 0 || cell >= columns*rows || !unique.Add(cell))
                        throw new ArgumentException("Invalid or duplicate gate panel cell.");
                    int x = cell%columns, y = rows-1-cell/columns;
                    if (Math.Abs(x-cx)>16 || Math.Abs(y-cy)>16 || Assembly.IsDiagnosticLandBlocked(x*16,y*16))
                        throw new ArgumentException("Gate panel must cover only nearby, originally free land.");
                }
                var copy = new int[unique.Count]; unique.CopyTo(copy);
                validated.Add(obj.Source.Id,copy);
            }
            if (validated.Count == 0 || validated.Count != panels.Count)
                throw new ArgumentException("Experimental gate panels must match every source gate exactly.");
            plan.experimentalGatePanels = validated;
            plan.experimentalAccessPoints = experimentalAccessPoints;
            plan.experimentalWaterPorts=experimentalWaterPorts;
            return CopyPreviewPolicy(plan);
        }

        /// <summary>Resolve the validated internal immutable candidate for a source gate.</summary>
        internal bool TryGetExperimentalGatePanel(int sourceId,out int[] cells)
        {
            cells = null;
            return experimentalGatePanels != null && experimentalGatePanels.TryGetValue(sourceId,out cells);
        }

        /// <summary>Return the original selected slot's camera start, when a verified declaration was supplied.</summary>
        public bool TryGetSourceStart(int faction, out Position position)
        {
            position = default;
            if (sourceStarts == null || (uint)faction >= sourceStarts.Length) return false;
            position = sourceStarts[faction];
            return true;
        }

        /// <summary>Construct the explicit two-slot Riverside policy from validated scenario declarations.
        /// Fog remains a development preview override; no other map or script is admitted here.</summary>
        public static NativeMatchPlan CreateRiversidePreview(NativeWorldAssembly assembly, NativeScenarioMetadata scenario)
        {
            if (assembly == null || scenario == null) throw new ArgumentNullException();
            if (assembly.Source.Width != 8192 || assembly.Source.Height != 8192 ||
                scenario.Width!=assembly.Source.Width || scenario.Height!=assembly.Source.Height ||
                !PropertyEquals(scenario.GameProperties, "victory_condition", "1 Elimination") ||
                !PropertyEquals(scenario.GameProperties, "victory_threshold", "0") ||
                !PropertyEquals(scenario.GameProperties, "season", "spring") ||
                !PropertyEquals(scenario.GameProperties, "start_map", "1") ||
                !PropertyEquals(scenario.GameProperties, "start_player", "1") ||
                !PropertyEquals(scenario.GameProperties, "single_only", "0"))
                throw new ArgumentException("Unsupported Riverside scenario declarations.");
            int selectable = 0;
            foreach (var player in scenario.Players) if (player.HumanCapable) selectable++;
            var roman = scenario.Players[0]; var gaul = scenario.Players[1];
            if (selectable != 2 || !roman.AiCapable || !gaul.AiCapable ||
                (uint)roman.X>=assembly.Source.Width || (uint)roman.Y>=assembly.Source.Height ||
                (uint)gaul.X>=assembly.Source.Width || (uint)gaul.Y>=assembly.Source.Height ||
                roman.Race != "Roman" || gaul.Race != "Gaul" ||
                !PropertyEquals(roman.Attributes, "allied", "0") || !PropertyEquals(gaul.Attributes, "allied", "0") ||
                !PropertyEquals(roman.Attributes, "bonus", "-1") || !PropertyEquals(gaul.Attributes, "bonus", "-1") ||
                !PropertyEquals(roman.Attributes, "AI", "") || !PropertyEquals(gaul.Attributes, "AI", ""))
                throw new ArgumentException("Unsupported Riverside player declarations.");
            var options = new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}, ClassicVictoryRule.Elimination);
            return new NativeMatchPlan(assembly, options, new[]{1,2},
                new[]{assembly.Project(roman.X,roman.Y),assembly.Project(gaul.X,gaul.Y)},
                new[]{ReadSourceColor(roman),ReadSourceColor(gaul)});
        }

        /// <summary>Assess whether the declarations fit a limited local scenario preview. Strict elimination remains the default.
        /// This is deliberately not a generic interpreter of native scenario scripts or diplomacy.</summary>
        public static string ReviewLocalEliminationPreview(NativeWorldAssembly assembly, NativeScenarioMetadata scenario,
            out NativeMatchPlan plan, int localSourceSlot = 0, bool experimentalTeams = false, bool experimentalLayout = false, bool experimentalVictory = false, bool experimentalComputers = false)
        {
            plan = null;
            if (assembly == null || scenario == null) return "Missing verified source.";
            if (assembly.Source.Width!=scenario.Width || assembly.Source.Height!=scenario.Height)
                return "Scenario and authored world dimensions do not match.";
            if (!TryPreviewVictory(scenario.GameProperties,experimentalVictory,out var victoryRule,out int victoryLimit) ||
                !PropertyEquals(scenario.GameProperties,"season","spring") ||
                !PropertyEquals(scenario.GameProperties,"start_map","1") ||
                !PropertyEquals(scenario.GameProperties,"single_only","0") ||
                !PropertyEquals(scenario.GameProperties,"user_interface","0"))
                return "Unsupported scenario rule, season, or interface.";
            // Both observed start_player values are retained in the source; preview selects an explicitly admitted local slot.
            if (!PropertyEquals(scenario.GameProperties,"start_player","0") &&
                !PropertyEquals(scenario.GameProperties,"start_player","1"))
                return "Unsupported start-player declaration.";
            var nations = new List<Civilization>();
            var codes = new List<int>();
            var starts = new List<Position>();
            var relationRows = new List<string>();
            var sourceSlots = new List<int>();
            var humanIndices = new List<int>();
            int computerCount=0;
            bool hasComputerCandidate=false;
            if (experimentalComputers)
                foreach (var player in scenario.Players)
                    if (player.Id<8 && player.Control=="Computer" && HasOwnedNativeHall(assembly,player.Id+1))
                    { hasComputerCandidate=true; break; }
            var colors = new List<int>();
            bool mixedHome=false;
            var landmarkIds=new HashSet<int>();
            foreach (var player in scenario.Players)
            {
                bool computer = hasComputerCandidate && player.Id<8 && player.Control=="Computer" &&
                    HasOwnedNativeHall(assembly,player.Id+1);
                if (!player.HumanCapable && !computer) continue;
                if (!computer && (!player.AiCapable || (!hasComputerCandidate && player.Id != nations.Count)))
                    return "Human-only or non-contiguous selectable slots.";
                if (computer) computerCount++;
                else humanIndices.Add(nations.Count);
                sourceSlots.Add(player.Id);
                if (player.Race != "Roman" && player.Race != "Gaul")
                    return "Unsupported player civilization.";
                if ((!PropertyEquals(player.Attributes,"allied","0") &&
                    !(hasComputerCandidate && experimentalTeams && PropertyEquals(player.Attributes,"allied","1"))) ||
                    !PropertyEquals(player.Attributes,"bonus","-1") ||
                    !PropertyEquals(player.Attributes,"AI","") ||
                    !PropertyEquals(player.Attributes,"difficulty","3"))
                    return "Unsupported alliance, bonus, AI script, or difficulty.";
                if (!player.Attributes.TryGetValue("relations",out string row))
                    return "Missing native relations.";
                relationRows.Add(row);
                if (player.X < 0 || player.Y < 0 || player.X >= assembly.Source.Width || player.Y >= assembly.Source.Height)
                    return "Player start outside source bounds.";
                int owner = player.Id+1;
                string homeClass = player.Race == "Roman" ? "RTownhall" : "GTownhall";
                Civilization nation=player.Race=="Roman" ? Civilization.Roman : Civilization.Gaul;
                int halls = 0;
                foreach (var site in assembly.Source.Settlements)
                {
                    if (site.Owner != owner || !IsNativeHall(site.PrimaryClass)) continue;
                    halls++;
                    if (!assembly.AnchorId(site.Id).HasValue) return "Owned home anchor mismatch.";
                    if (!string.Equals(site.PrimaryClass,homeClass,StringComparison.OrdinalIgnoreCase))
                    {
                        if (!experimentalLayout) return "Owned home civilization mismatch.";
                        mixedHome=true;
                        // Computer-only preview must recruit from its actual fortress architecture.
                        // Preserve the raw race in scenario metadata; this is not a native race interpretation.
                        if (computer) nation=string.Equals(site.PrimaryClass,"RTownhall",StringComparison.OrdinalIgnoreCase)
                            ? Civilization.Roman : Civilization.Gaul;
                    }
                }
                if (halls != 1) return "Player does not have exactly one authored home.";
                nations.Add(nation);
                codes.Add(owner);
                colors.Add(ReadSourceColor(player));
                starts.Add(assembly.Project(player.X,player.Y));
            }
            if (humanIndices.Count < 2) return "Fewer than two selectable local players.";
            if (!TryPreviewTeams(relationRows,experimentalTeams,out var teams,sourceSlots))
                return "Non-default native relations require explicit interpretation or experimental team grouping.";
            foreach (var site in assembly.Source.Settlements)
            {
                if (site.Owner.HasValue && site.Owner != 15 && site.Owner != 16 && !codes.Contains(site.Owner.Value))
                {
                    if (!experimentalLayout || !TryPreviewLandmark(assembly,scenario,site,out int landmark))
                        return "Unmapped source settlement owner.";
                    landmarkIds.Add(landmark);
                }
                // A missing economic anchor would fail Match construction. Reject it before enabling Start.
                if (Match.TryNativeSettlementKind(site.PrimaryClass,out _))
                {
                    if (!assembly.AnchorId(site.Id).HasValue) return "Missing or ambiguous economic anchor.";
                    if (!Match.ValidNativeEconomy(site)) return "Invalid native settlement inventory or capacity.";
                }
                else if (site.PrimaryClass.StartsWith("GShipyard",StringComparison.OrdinalIgnoreCase) ||
                    site.PrimaryClass.StartsWith("RShipyard",StringComparison.OrdinalIgnoreCase))
                    return "Unsupported native shipyard class.";
            }
            foreach (var obj in assembly.Objects)
            {
                if (obj.Source.Owner.HasValue && obj.Source.Owner != 15 && obj.Source.Owner != 16 &&
                    !codes.Contains(obj.Source.Owner.Value) && !landmarkIds.Contains(obj.Source.Id)) return "Unmapped source object owner.";
            }
            if ((uint)localSourceSlot >= (uint)humanIndices.Count) return "Selected local slot is unavailable.";
            localSourceSlot=humanIndices[localSourceSlot];
            if (localSourceSlot != 0)
            {
                var nation=nations[localSourceSlot]; nations.RemoveAt(localSourceSlot); nations.Insert(0,nation);
                int code=codes[localSourceSlot]; codes.RemoveAt(localSourceSlot); codes.Insert(0,code);
                int color=colors[localSourceSlot]; colors.RemoveAt(localSourceSlot); colors.Insert(0,color);
                var start=starts[localSourceSlot]; starts.RemoveAt(localSourceSlot); starts.Insert(0,start);
                int team=teams[localSourceSlot]; teams.RemoveAt(localSourceSlot); teams.Insert(0,team);
            }
            plan = new NativeMatchPlan(assembly,new ClassicMatchOptions(nations,victoryRule,teams:teams,victoryLimit:victoryLimit),
                codes,starts.ToArray(),colors.ToArray());
            plan.HasMixedHomePreview=mixedHome;
            plan.ComputerOnlyPreviewCount=computerCount;
            plan.previewLandmarkIds=landmarkIds;
            return null;
        }

        /// <summary>Admit locally installed scenarios under explicit engine compatibility policies.
        /// Source maps and metadata remain immutable; original scripts are not executed.</summary>
        public static string ReviewLocalScenarioCompatibility(NativeWorldAssembly assembly, NativeScenarioMetadata scenario,
            out NativeMatchPlan plan, int localSourceSlot=0)
        {
            plan=null;
            if (assembly==null || scenario==null) return "Missing verified source.";
            if (assembly.Source.Width!=scenario.Width || assembly.Source.Height!=scenario.Height)
                return "Scenario and authored world dimensions do not match.";
            if (!TryPreviewVictory(scenario.GameProperties,true,out var victory,out int limit))
                return "Unsupported scenario victory rule or threshold.";
            if (!scenario.GameProperties.TryGetValue("season",out string rawSeason) ||
                !Enum.TryParse<WorldSeason>(rawSeason,true,out var season) ||
                !Enum.IsDefined(typeof(WorldSeason),season) ||
                !string.Equals(rawSeason,season.ToString(),StringComparison.OrdinalIgnoreCase))
                return "Unsupported scenario season.";

            var notes=new List<string> {
                "Uses the installed map, engine AI and engine victory rules; original scripts, bonus grants and interface modes are not executed."
            };
            var selectable=new List<NativePlayerDeclaration>();
            int aiSlots=0;
            foreach (var player in scenario.Players)
                if (player.HumanCapable) { selectable.Add(player); if (player.AiCapable) aiSlots++; }
            if ((uint)localSourceSlot>=(uint)selectable.Count) return "Selected local slot is unavailable.";
            var participants=new List<NativePlayerDeclaration>(selectable);
            // Reserve every selectable slot before considering additional computer owners.
            foreach (var player in scenario.Players)
                if (participants.Count<Match.MaximumPlayers && player.Id<14 && player.Control=="Computer" &&
                    (HasOwnedNativeHall(assembly,player.Id+1) || (player.Race=="Gaul" || player.Race=="Roman") &&
                        TryCompatibilityArmy(assembly,player.Id+1,out _)))
                    participants.Add(player);
            if (participants.Count<2) return "Fewer than two represented scenario participants.";
            var local=participants[localSourceSlot];
            participants.RemoveAt(localSourceSlot);
            participants.Insert(0,local);
            var nations=new List<Civilization>();
            var codes=new List<int>();
            var starts=new List<Position>();
            var colors=new List<int>();
            var homeIds=new List<int>();
            var difficulties=new List<ClassicAiDifficulty>();
            var sourceSlots=new List<int>();
            var rows=new List<string>();
            int missingHomes=0, multipleHomes=0, mixedHomes=0;

            foreach (var site in assembly.Source.Settlements)
            {
                if (Match.TryNativeSettlementKind(site.PrimaryClass,out _))
                {
                    if (!assembly.AnchorId(site.Id).HasValue) return "Missing or ambiguous economic anchor: "+site.Id;
                    if (!Match.ValidNativeEconomy(site)) return "Invalid native settlement inventory or capacity: "+site.Id;
                }
                else if (site.PrimaryClass.StartsWith("GShipyard",StringComparison.OrdinalIgnoreCase) ||
                    site.PrimaryClass.StartsWith("RShipyard",StringComparison.OrdinalIgnoreCase))
                    return "Unsupported native shipyard class.";
            }

            foreach (var player in participants)
            {
                int code=player.Id+1;
                codes.Add(code); sourceSlots.Add(player.Id); colors.Add(ReadSourceColor(player));
                player.Attributes.TryGetValue("relations",out string row);
                rows.Add(row);
                bool validStart=player.X>=0 && player.Y>=0 && player.X<assembly.Source.Width && player.Y<assembly.Source.Height;
                Position start=validStart ? assembly.Project(player.X,player.Y) : default;
                NativeSourceSettlement home=null;
                Position homePosition=default;
                long best=long.MaxValue;
                int hallCount=0;
                foreach (var site in assembly.Source.Settlements)
                {
                    if (site.Owner!=code || !IsNativeHall(site.PrimaryClass)) continue;
                    if (!assembly.AnchorId(site.Id).HasValue ||
                        !assembly.TryGetObject(assembly.AnchorId(site.Id).Value,out var anchor))
                        return "Owned home anchor mismatch: "+site.Id;
                    hallCount++;
                    long distance=validStart ? start.DistanceSquared(anchor.Position) : 0;
                    if (home==null || distance<best || distance==best && site.Id<home.Id)
                    { home=site; homePosition=anchor.Position; best=distance; }
                }

                Civilization nation;
                if (home!=null)
                {
                    nation=string.Equals(home.PrimaryClass,"RTownhall",StringComparison.OrdinalIgnoreCase)
                        ? Civilization.Roman : Civilization.Gaul;
                    if (!string.Equals(player.Race,nation.ToString(),StringComparison.OrdinalIgnoreCase)) mixedHomes++;
                    if (hallCount>1) multipleHomes++;
                    if (!validStart) start=homePosition;
                }
                else
                {
                    if (!TryCompatibilityArmy(assembly,code,out var armyStart))
                        return "Player "+code+" has neither an authored fortress nor a supported starting army.";
                    if (player.Race=="Roman") nation=Civilization.Roman;
                    else if (player.Race=="Gaul") nation=Civilization.Gaul;
                    else return "Unsupported player civilization without fortress: "+code;
                    if (!validStart) start=armyStart;
                    missingHomes++;
                }
                if (!validStart) notes.Add("Player "+code+": camera uses an authored asset because the declared start is outside the map.");
                homeIds.Add(home?.Id ?? -1); starts.Add(start); nations.Add(nation);
                // Numeric source difficulty is not decoded completely. Retain the engine's normal
                // profile for unknown/default declarations rather than inventing resource bonuses.
                player.Attributes.TryGetValue("difficulty",out var rawDifficulty);
                difficulties.Add(rawDifficulty=="0" ? ClassicAiDifficulty.Easy :
                    rawDifficulty=="2" ? ClassicAiDifficulty.Hard : ClassicAiDifficulty.Normal);
            }

            var neutralOwners=new HashSet<int>();
            bool ReviewOwner(int? code)
            {
                if (!code.HasValue || code==15 || code==16 || codes.Contains(code.Value)) return true;
                if (code.Value<0 || code.Value>=15) return false;
                neutralOwners.Add(code.Value); return true;
            }
            foreach (var site in assembly.Source.Settlements)
                if (!ReviewOwner(site.Owner)) return "Invalid native settlement owner.";
            foreach (var obj in assembly.Objects)
                if (!ReviewOwner(obj.Source.Owner)) return "Invalid native object owner.";

            if (!TryPreviewTeams(rows,true,out var teams,sourceSlots))
            {
                teams=CompatibilityTeams(rows,sourceSlots);
                notes.Add("Unresolved relation flags are not executed; only complete mutual 0x15 groups become allies.");
            }
            if (aiSlots<selectable.Count) notes.Add("Other human-only slots use local engine AI.");
            if (participants.Count>selectable.Count) notes.Add("Additional computer participants with authored military assets: "+(participants.Count-selectable.Count)+".");
            if (neutralOwners.Count>0) notes.Add("Unrepresented owner codes become neutral: "+neutralOwners.Count+". Supported independent guards are retained; unsupported units remain source records.");
            if (multipleHomes>0) notes.Add("Multiple fortresses: the nearest authored fortress to each start is the primary home; all remain in the world.");
            if (mixedHomes>0) notes.Add("Primary fortress architecture determines the recruitment nation when the declared race differs.");
            if (missingHomes>0) notes.Add("Army-only starts remain active while they have military units; the town-hall loss timer begins only after owning a fortress.");
            notes.Add("AI difficulty uses a provisional local profile (0 easy, 2 hard, other normal).");

            plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(nations,victory,teams:teams,
                victoryLimit:limit,difficulties:difficulties),codes,starts.ToArray(),colors.ToArray());
            plan.IsLocalCompatibility=true;
            plan.Season=season;
            plan.SelectableSourceSlotCount=selectable.Count;
            plan.DeclaredAiSlotCount=aiSlots;
            plan.ComputerOnlyPreviewCount=participants.Count-selectable.Count;
            plan.compatibilityHomeIds=homeIds.ToArray();
            plan.compatibilityNeutralOwners=neutralOwners;
            plan.CompatibilityNotes=notes.AsReadOnly();
            return null;
        }

        /// <summary>Recognize a supported authored military start, not a fabricated replacement army.</summary>
        private static bool TryCompatibilityArmy(NativeWorldAssembly assembly,int owner,out Position start)
        {
            foreach (var obj in assembly.Objects)
                if (obj.Role==NativeObjectRole.Unit && obj.Source.Owner==owner && obj.Source.HealthPercent!=0 &&
                    obj.UnitClass.HasValue && ClassicCombat.CanAttack(obj.UnitClass.Value) &&
                    Match.TryNativeUnitExperience(obj.Source,obj.UnitClass.Value,out _))
                { start=obj.Position; return true; }
            start=default; return false;
        }

        /// <summary>Preserve only symmetric, transitive alliance groups; otherwise use distinct teams.</summary>
        private static List<int> CompatibilityTeams(IReadOnlyList<string> rows,IReadOnlyList<int> slots)
        {
            int count=rows.Count;
            var teams=new List<int>();
            var linked=new bool[count,count];
            bool Allied(int i,int j) => rows[i]!=null && rows[i].Length==128 &&
                rows[i].Substring(slots[j]*8,8)=="00000015";
            for (int i=0;i<count;i++)
                for (int j=0;j<count;j++)
                    linked[i,j]=i==j || Allied(i,j) && Allied(j,i);
            bool consistent=true;
            for (int i=0;i<count;i++)
                for (int j=0;j<count;j++)
                    if (linked[i,j])
                        for (int k=0;k<count;k++) if (linked[i,k]!=linked[j,k]) consistent=false;
            for (int i=0;i<count;i++)
            {
                int first=0; while (!linked[i,first]) first++;
                teams.Add(consistent ? first : i);
            }
            if (new HashSet<int>(teams).Count==1)
                for (int i=0;i<count;i++) teams[i]=i;
            return teams;
        }

        /// <summary>Read exact script names and bounded parameters. Non-elimination previews use provisional engine ratings, never native score parity.</summary>
        internal static bool TryPreviewVictory(IReadOnlyDictionary<string,string> properties,bool experimental,
            out ClassicVictoryRule rule,out int limit)
        {
            rule=ClassicVictoryRule.Elimination; limit=0;
            if (!properties.TryGetValue("victory_condition",out var name) ||
                !properties.TryGetValue("victory_threshold",out var raw)) return false;
            if (name=="1 Elimination") return raw=="0" || experimental && raw=="";
            if (!experimental) return false;
            switch (name)
            {
                case "2 Score limit": rule=ClassicVictoryRule.ScoreLimit; break;
                case "3 Time limit (military rating)": rule=ClassicVictoryRule.TimeLimitMilitary; break;
                case "4 Time limit (score)": rule=ClassicVictoryRule.TimeLimitScore; break;
                default: return false;
            }
            if (string.IsNullOrEmpty(raw) || raw.Length>10) return false;
            foreach (char digit in raw) if (digit<'0' || digit>'9') return false;
            return int.TryParse(raw,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out limit) && limit>0 && limit<=1000000;
        }

        /// <summary>Admit a lone, empty Stonehenge container of a non-playable Computer slot as an owner-independent preview only.
        /// The raw owner remains in source metadata; no other units or economic sites inherit this exception.</summary>
        private static bool TryPreviewLandmark(NativeWorldAssembly assembly,NativeScenarioMetadata scenario,
            NativeSourceSettlement site,out int landmark)
        {
            landmark=-1;
            if (!site.Owner.HasValue || site.Owner.Value<9 || site.Owner.Value>14 ||
                scenario.Players[site.Owner.Value-1].Control!="Computer" ||
                site.Population!=0 || site.Gold!=0 || site.Food!=0 ||
                site.MaxPopulation!=0 || site.MaxGold!=0 || site.MaxFood!=0) return false;
            var members=assembly.CopyMembers(site.Id);
            if (members.Length!=1 || !assembly.TryGetObject(members[0],out var obj) ||
                obj.Role!=NativeObjectRole.Stonehenge || obj.Source.Owner!=site.Owner ||
                !string.Equals(site.PrimaryClass,obj.Source.ClassName,StringComparison.OrdinalIgnoreCase) ||
                obj.Source.HealthPercent!=100 || !obj.Source.Attributes.TryGetValue("inventorysize",out var size) || size!="0") return false;
            landmark=obj.Source.Id;
            return true;
        }

        /// <summary>True when the local preview uses the provisional grouping of source relation rows.</summary>
        public bool HasPreviewTeams
        {
            get
            {
                for (int i=0;i<Options.PlayerCount;i++)
                    for (int j=0;j<i;j++) if (Options.TeamAt(i)==Options.TeamAt(j)) return true;
                return false;
            }
        }

        /// <summary>Accept only self-only rows or, when explicitly requested, complete symmetric groups of the observed 0x15 pattern.
        /// This is a preview policy, not a decoding of individual flags or native allied victory.</summary>
        internal static bool TryPreviewTeams(IReadOnlyList<string> rows,bool experimental,out List<int> teams,IReadOnlyList<int> sourceSlots=null)
        {
            teams=new List<int>();
            int count=rows.Count;
            if (count<2 || count>Match.MaximumPlayers) return false;
            if (sourceSlots!=null && sourceSlots.Count!=count) return false;
            var indexes=new int[16]; Array.Fill(indexes,-1);
            for (int i=0;i<count;i++)
            {
                int slot=sourceSlots==null?i:sourceSlots[i];
                if ((uint)slot>=8 || indexes[slot]>=0) return false;
                indexes[slot]=i;
            }
            var linked=new bool[count,count];
            for (int i=0;i<count;i++)
            {
                string row=rows[i];
                if (row==null || row.Length!=128) return false;
                for (int j=0;j<16;j++)
                {
                    string field=row.Substring(j*8,8);
                    int index=indexes[j];
                    if (i==index) { if (field!="00000035") return false; linked[i,index]=true; }
                    else if (experimental && index>=0 && field=="00000015") linked[i,index]=true;
                    else if (field!="00000000") return false;
                }
            }
            for (int i=0;i<count;i++) for (int j=0;j<count;j++)
            {
                if (linked[i,j]!=linked[j,i]) return false;
                if (!linked[i,j]) continue;
                for (int k=0;k<count;k++) if (linked[i,k]!=linked[j,k]) return false;
            }
            for (int i=0;i<count;i++)
            {
                int first=0; while (!linked[i,first]) first++;
                teams.Add(first);
            }
            // A preview with no opposing group cannot exercise elimination.
            return new HashSet<int>(teams).Count>=2;
        }

        /// <summary>Only computer slots with an authored fortress are candidates; unused slots are not participants.</summary>
        private static bool HasOwnedNativeHall(NativeWorldAssembly assembly,int owner)
        {
            foreach (var site in assembly.Source.Settlements)
                if (site.Owner==owner && IsNativeHall(site.PrimaryClass)) return true;
            return false;
        }

        /// <summary>Recognize the two original fortress centers for home validation.</summary>
        private static bool IsNativeHall(string cls) =>
            string.Equals(cls,"RTownhall",StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cls,"GTownhall",StringComparison.OrdinalIgnoreCase);

        /// <summary>Compare an explicitly required raw source property without assigning missing values.</summary>
        private static bool PropertyEquals(IReadOnlyDictionary<string,string> properties,string key,string expected) =>
            properties.TryGetValue(key,out string value) && string.Equals(value,expected,StringComparison.Ordinal);

        /// <summary>Read the packed source color, or retain an explicit missing-color sentinel.</summary>
        private static int ReadSourceColor(NativePlayerDeclaration player) =>
            player.Attributes.TryGetValue("color",out string raw) && int.TryParse(raw,System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,out int color) && color >= 0 && color <= 32767 ? color : -1;

        /// <summary>Return an authored RGB555 color in runtime slot order without inferring a palette from faction identity.</summary>
        public bool TryGetSourceColor(int faction,out int color)
        {
            color=-1;
            if (sourceColors==null || (uint)faction>=sourceColors.Length || sourceColors[faction]<0) return false;
            color=sourceColors[faction]; return true;
        }

        /// <summary>Return the original owner code for a runtime faction.</summary>
        public int SourceOwnerCodeAt(int faction)
        {
            foreach (var owner in owners) if (owner.Value==faction) return owner.Key;
            throw new ArgumentOutOfRangeException(nameof(faction));
        }

        /// <summary>Bind source owner codes in runtime faction order without inferring them from slot IDs.</summary>
        public NativeMatchPlan(NativeWorldAssembly assembly, ClassicMatchOptions options, IReadOnlyList<int> ownerCodes)
            : this(assembly, options, ownerCodes, null) { }

        /// <summary>Store a validated, immutable scenario start list independently of economic home sites.</summary>
        private NativeMatchPlan(NativeWorldAssembly assembly, ClassicMatchOptions options,
            IReadOnlyList<int> ownerCodes, Position[] starts, int[] colors = null)
        {
            Assembly = assembly ?? throw new ArgumentNullException(nameof(assembly));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            if (starts != null && starts.Length != options.PlayerCount)
                throw new ArgumentException("Expected one authored start per player.");
            sourceStarts = starts == null ? null : (Position[])starts.Clone();
            sourceColors = colors == null ? null : (int[])colors.Clone();
            if (sourceColors != null && sourceColors.Length != options.PlayerCount)
                throw new ArgumentException("Expected one authored color per player.");
            if (ownerCodes == null || ownerCodes.Count != options.PlayerCount || !options.EnableInfrastructure ||
                options.GenerateTeutonCamps || options.TeutonCampCount != 0 || options.CaveCount != 0 || options.ScenarioCargoBoats)
                throw new ArgumentException("Authored matches require explicit owners and no generated or duplicate authored objects.");
            for (int i=0;i<ownerCodes.Count;i++)
            {
                int code=ownerCodes[i];
                if (code<0 || code>=15 || owners.ContainsKey(code)) throw new ArgumentException("Invalid source owner code.");
                owners.Add(code,i);
            }
        }

        /// <summary>Resolve explicit owners and known neutral codes; reject unmapped codes.</summary>
        public bool TryResolveOwner(int? code,out int owner)
        {
            if (code.HasValue && owners.TryGetValue(code.Value,out owner)) return true;
            owner=-1;
            return !code.HasValue || code==15 || code==16 || IsCompatibilityNeutralOwner(code.Value);
        }
    }

    /// <summary>Identity domains for source-to-runtime references.</summary>
    public enum NativeBindingKind { Structure, Unit, Wildlife, Cave, Camp, Ruin, Stonehenge, ItemBag, WitchHut, NeutralGuard }

    /// <summary>A stable source identity references one specific runtime subsystem.</summary>
    public readonly struct NativeObjectBinding
    {
        public readonly NativeBindingKind Kind;
        public readonly int RuntimeId;
        internal NativeObjectBinding(NativeBindingKind kind,int runtimeId) { Kind=kind; RuntimeId=runtimeId; }
    }

    /// <summary>Independent authored military guard, outside playable faction and camp rosters.</summary>
    public struct NativeGuardState
    {
        public int SourceId, SourceOwner, Health, Experience, LastStrikeTick, NextStrikeTick, DeathTick;
        internal string SourceClass;
        public ClassicUnitClass ClassId;
        public Position Position, Facing;
        public bool Alive => Health > 0;
    }

    public sealed partial class Match
    {
        private const int NativeGuardLimit = 2048;
        private readonly List<NativeGuardState> nativeGuards = new List<NativeGuardState>();
        public int NativeGuardCount => nativeGuards.Count;

        /// <summary>Read a stable independent guard slot, including dead records.</summary>
        public NativeGuardState NativeGuardAt(int index) => nativeGuards[index];

        /// <summary>Recognize only explicit neutral military owners and empty inventories, without inventing a playable faction.</summary>
        private void InitializeNativeGuard(NativePlacedObject obj)
        {
            if ((!obj.Source.Owner.HasValue || obj.Source.Owner != 15 && obj.Source.Owner != 16 &&
                !NativePlan.IsCompatibilityNeutralOwner(obj.Source.Owner.Value)) || obj.Source.SettlementId.HasValue ||
                !obj.UnitClass.HasValue || obj.Source.HealthPercent == 0 || nativeGuards.Count >= NativeGuardLimit ||
                obj.Source.Attributes.TryGetValue("inventorysize",out string items) && items != "0") return;
            var cls = obj.UnitClass.Value;
            if (!ClassicProgression.Eligible(cls) || !ClassicCombat.CanAttack(cls) || cls == ClassicUnitClass.Hero ||
                !TryNativeUnitExperience(obj.Source,cls,out int experience) ||
                !TryNativeSourcePlacement(obj,navigation,out Position placement)) return;
            int id = nativeGuards.Count;
            nativeGuards.Add(new NativeGuardState {
                SourceId=obj.Source.Id, SourceOwner=obj.Source.Owner.Value, ClassId=cls, Experience=experience,
                SourceClass=obj.Source.ClassName,
                Health=Math.Max(1,NativeHealth(ClassicProgression.MaximumHealth(cls,experience),obj.Source.HealthPercent)),
                Position=placement, Facing=new Position(obj.Source.DirectionX ?? 0,-(obj.Source.DirectionY ?? 0)),
                LastStrikeTick=-1, DeathTick=-1
            });
            BindNative(obj,NativeBindingKind.NeutralGuard,id);
        }

        /// <summary>Provisional stationary defence: ordinary player combat has priority, no new faction, camp or respawn.</summary>
        private void AdvanceNativeGuards()
        {
            for (int i=0;i<nativeGuards.Count;i++)
            {
                var guard=nativeGuards[i];
                if (!guard.Alive) continue;
                int level=ClassicProgression.Level(guard.Experience);
                guard.Health=Math.Max(0,guard.Health-NeutralRetaliation(guard.Position,guard.ClassId,-1,guard.Health,level));
                if (!guard.Alive)
                {
                    guard.DeathTick=Tick;
                    RecordNeutralAudio(guard.ClassId,guard.Position,guard.SourceClass,death:true);
                    nativeGuards[i]=guard; continue;
                }
                if (Tick>=guard.NextStrikeTick)
                {
                    int range=ClassicUnitCatalog.Spec(guard.ClassId,true).Range;
                    int targetId=FindCampEnemy(guard.Position,range,-1,guard.Position,requireDirect:true);
                    if (targetId>=0 && TryGetUnit(targetId,out UnitState target))
                    {
                        var attacker=new UnitState { ClassId=guard.ClassId, Experience=guard.Experience };
                        guard.Facing=new Position(target.Position.X-guard.Position.X,target.Position.Z-guard.Position.Z);
                        guard.LastStrikeTick=Tick; guard.NextStrikeTick=Tick+ClassicCombat.PeriodFor(guard.ClassId);
                        RecordNeutralStrike(guard.ClassId,guard.Position,target,guard.SourceClass);
                        DamageItemTarget(target.Id,ClassicCombat.EquippedDamage(attacker,target,level,EffectiveLevel(target),BloodlustActive),hostileNeutral:true);
                    }
                }
                nativeGuards[i]=guard;
            }
        }

        private readonly Dictionary<int,int> nativeSites = new Dictionary<int,int>();
        private readonly List<int> nativeSiteSources = new List<int>();
        private readonly List<(int Population, int Gold, int Food)> nativeSiteCapacities =
            new List<(int Population, int Gold, int Food)>();

        /// <summary>Natural growth target from the authored settlement; explicit population additions retain their existing policy.</summary>
        public int SettlementPopulationGrowthLimit(int site) =>
            NativePlan == null ? ClassicEconomy.PopulationLimit : nativeSiteCapacities[site].Population;

        /// <summary>Return the original resource capacity for an authored site or the generated class default.</summary>
        public int SettlementStockCapacity(int site, bool gold) =>
            NativePlan == null ? ClassicEconomy.Capacity(settlements[site].Kind) :
            gold ? nativeSiteCapacities[site].Gold : nativeSiteCapacities[site].Food;

        /// <summary>Validate known inventory fields without inventing missing source values.</summary>
        internal static bool ValidNativeEconomy(NativeSourceSettlement source)
        {
            return ValidNativeStock(source.Population,source.MaxPopulation,ClassicEconomy.PopulationLimit) &&
                ValidNativeStock(source.Gold,source.MaxGold,ClassicEconomy.StockLimit) &&
                ValidNativeStock(source.Food,source.MaxFood,ClassicEconomy.StockLimit);
        }

        /// <summary>Reject negative or oversized authored stocks and inconsistent declared initial capacities.</summary>
        private static bool ValidNativeStock(int? stock,int? capacity,int limit) =>
            stock.GetValueOrDefault() >= 0 && stock.GetValueOrDefault() <= limit &&
            (!capacity.HasValue || capacity.Value >= stock.GetValueOrDefault() && capacity.Value <= limit);
        private readonly Dictionary<int,NativeObjectBinding> nativeBindings = new Dictionary<int,NativeObjectBinding>();
        private readonly Dictionary<int,int> nativeStructureSources = new Dictionary<int,int>();
        private readonly Dictionary<int,int[]> nativeItemBags=new Dictionary<int,int[]>();
        // Source Witch hut class: respawn_time=300000, respawn_item=Rye spikes.
        public const int WitchHutRespawnTicks=300*TicksPerSecond;
        // The source huts have blocked footprints; 80 source units reaches their measured free perimeter.
        private static int NativeWitchHutAccessRadius => ClassicUnitCatalog.ReferenceDistance(80,true);
        private struct NativeWitchHut { public Position Center; public int ReadyTick, ItemId; }
        private readonly List<NativeWitchHut> nativeWitchHuts=new List<NativeWitchHut>();
        private readonly Dictionary<int,int> nativeWitchHutItems=new Dictionary<int,int>();
        private readonly Dictionary<int,Position> nativeInitialFacings=new Dictionary<int,Position>();
        private readonly Dictionary<int,string> nativeUnitVisualClasses = new Dictionary<int,string>();

        /// <summary>Retain the original class identity for presentation, independently of simulation archetype.</summary>
        public bool TryGetNativeUnitVisualClass(int id,out string sourceClass) =>
            nativeUnitVisualClasses.TryGetValue(id,out sourceClass);

        /// <summary>Copy stable runtime item IDs associated with one ordinary authored bag.</summary>
        public int[] CopyNativeItemIds(int sourceId) =>
            nativeItemBags.TryGetValue(sourceId,out var ids) ? (int[])ids.Clone() : Array.Empty<int>();

        /// <summary>Read the authored initial facing before simulation movement takes precedence.</summary>
        public bool TryGetNativeInitialFacing(int id,out Position direction)
        {
            direction=default;
            return Tick<=1 && nativeInitialFacings.TryGetValue(id,out direction);
        }

        private readonly Dictionary<int,int[]> nativeGatePanels = new Dictionary<int,int[]>();

        /// <summary>Report whether a runtime structure has an admitted experimental dynamic panel.</summary>
        public bool HasNativeGatePanel(int id) => nativeGatePanels.ContainsKey(id);

        /// <summary>Initialize closed candidates after authored units and wildlife have been placed.</summary>
        private void InitializeNativeGatePanels(NativeMatchPlan plan)
        {
            if (!plan.ExperimentalGatePanelsEnabled) return;
            foreach (var obj in plan.Assembly.Objects)
            {
                if (obj.Role != NativeObjectRole.Gate) continue;
                if (!TryGetNativeBinding(obj.Source.Id,out var binding) || binding.Kind != NativeBindingKind.Structure ||
                    !plan.TryGetExperimentalGatePanel(obj.Source.Id,out var cells))
                    throw new InvalidOperationException("Experimental gate has no runtime binding.");
                int id = binding.RuntimeId;
                nativeGatePanels.Add(id,cells);
                var gate = structures[id]; gate.GateOpen = true; structures[id] = gate;
                if (gate.Alive) TrySetNativeGatePanel(id,false);
            }
        }

        /// <summary>Only mutate the candidate owner; static and other dynamic occupancy always survive.</summary>
        private bool TrySetNativeGatePanel(int id,bool open)
        {
            if (!nativeGatePanels.TryGetValue(id,out var cells)) return false;
            if (!open && !structures[id].Alive) return false;
            if (!open)
            {
                // Check exact occupied cells before committing a closing panel. Never crush or relocate units.
                for (int i=0;i<units.Count;i++)
                {
                    var unit = units[i];
                    if (unit.OnField && !IsWaterUnit(unit.ClassId) && !IsFlyingAnimal(unit.ClassId) &&
                        NativeGateCellOccupied(cells,unit.Position)) return false;
                }
                foreach (var animal in wildlife)
                    if (animal.Neutral && !IsFlyingAnimal(animal.ClassId) &&
                        NativeGateCellOccupied(cells,animal.Position)) return false;
                foreach (var guard in nativeGuards)
                    if (guard.Alive && NativeGateCellOccupied(cells,guard.Position)) return false;
                foreach (var camp in teutonCamps)
                    foreach (var troop in camp.Troops)
                        if (troop.Alive && troop.Outside && NativeGateCellOccupied(cells,troop.Position)) return false;
            }
            navigation.ReplaceDynamicFootprint(id,open ? Array.Empty<int>() : cells);
            var gate = structures[id]; gate.GateOpen = open; structures[id] = gate;
            return true;
        }

        /// <summary>Check a land occupant against the sorted fine-grid candidate.</summary>
        private bool NativeGateCellOccupied(int[] cells,Position position)
        {
            if (!World.Contains(position)) return false;
            int x = World.XCell(position.X,navigation.CellSizeMillimeters);
            int z = World.ZCell(position.Z,navigation.CellSizeMillimeters);
            return Array.BinarySearch(cells,z*navigation.WidthCells+x) >= 0;
        }
        public NativeMatchPlan NativePlan { get; private set; }
        public NavigationGrid NativeNavigation => NativePlan == null ? null : navigation;
        /// <summary>Initial owned-unit inventories that could not be decoded; never count a partial import as complete.</summary>
        public int NativeInitialInventoryFailureCount { get; private set; }
        public int NativeBoundObjectCount => nativeBindings.Count;
        public int NativeUnboundObjectCount => NativePlan == null ? 0 : NativePlan.Assembly.Objects.Count-nativeBindings.Count;

        /// <summary>Summarize unbound source classes in stable order for one-time development diagnostics.
        /// Static renderer-only objects are intentionally included, not silently reported as simulated.</summary>
        public IReadOnlyDictionary<string,int> NativeUnboundClasses()
        {
            var result = new SortedDictionary<string,int>(StringComparer.Ordinal);
            if (NativePlan != null)
                foreach (var obj in NativePlan.Assembly.Objects)
                    if (!nativeBindings.ContainsKey(obj.Source.Id))
                    {
                        string key = obj.Role + "/" + obj.Source.ClassName;
                        result.TryGetValue(key,out int count);
                        result[key] = count+1;
                    }
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(result);
        }

        /// <summary>Static art and collision records are intentionally not simulation entities.</summary>
        internal static bool IsNativeStaticOnly(NativePlacedObject obj) =>
            obj.Role==NativeObjectRole.Decoration &&
                (!IsNativeDecorativeHolder(obj.Source.ClassName) ||
                 !obj.Source.Attributes.TryGetValue("inventorysize",out string raw) || raw=="0") ||
            obj.Role==NativeObjectRole.House ||
            obj.Role==NativeObjectRole.Obstacle || obj.Role==NativeObjectRole.Area || obj.Role==NativeObjectRole.Landmark ||
            obj.Role==NativeObjectRole.Wildlife && string.Equals(obj.Source.ClassName,"Fish",StringComparison.OrdinalIgnoreCase);

        /// <summary>Count intentionally renderer-only or static-mask-only unbound records.</summary>
        public int NativeStaticOnlyCount
        {
            get
            {
                int count=0;
                if (NativePlan!=null) foreach (var obj in NativePlan.Assembly.Objects)
                    if (!nativeBindings.ContainsKey(obj.Source.Id) && IsNativeStaticOnly(obj)) count++;
                return count;
            }
        }

        /// <summary>List genuinely missing simulation bindings, keeping static-art coverage separate.</summary>
        public IReadOnlyDictionary<string,int> NativeMissingClasses()
        {
            var result=new SortedDictionary<string,int>(StringComparer.Ordinal);
            if (NativePlan!=null) foreach (var obj in NativePlan.Assembly.Objects)
                if (!nativeBindings.ContainsKey(obj.Source.Id) && !IsNativeStaticOnly(obj))
                {
                    string key=obj.Role+"/"+obj.Source.ClassName;
                    result.TryGetValue(key,out int count); result[key]=count+1;
                }
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string,int>(result);
        }

        /// <summary>Resolve a source object ID to its runtime subsystem.</summary>
        public bool TryGetNativeBinding(int sourceId,out NativeObjectBinding binding) => nativeBindings.TryGetValue(sourceId,out binding);
        /// <summary>Resolve an economic source settlement to its runtime ID.</summary>
        public bool TryGetNativeSettlement(int sourceId,out int site) => nativeSites.TryGetValue(sourceId,out site);
        /// <summary>Resolve a source building only if it is the actual bound primary center of its settlement.</summary>
        public bool TryGetNativeSettlementCenter(int sourceObjectId,out int site)
        {
            site=-1;
            if (NativePlan==null || !NativePlan.Assembly.TryGetObject(sourceObjectId,out var obj) ||
                !obj.Source.SettlementId.HasValue ||
                NativePlan.Assembly.AnchorId(obj.Source.SettlementId.Value)!=sourceObjectId ||
                !TryGetNativeSettlement(obj.Source.SettlementId.Value,out int candidate) ||
                !TryGetNativeBinding(sourceObjectId,out var binding) || binding.Kind!=NativeBindingKind.Structure ||
                binding.RuntimeId!=SettlementCenterAt(candidate)) return false;
            site=candidate;
            return true;
        }

        /// <summary>Return the original settlement ID for an authored site.</summary>
        public int NativeSettlementSourceId(int site) => nativeSiteSources[site];
        /// <summary>Read the original authored class and position for a runtime structure.</summary>
        public bool TryGetNativeStructureSource(int id,out NativePlacedObject source)
        {
            source=default;
            return NativePlan!=null && nativeStructureSources.TryGetValue(id,out int sourceId) &&
                NativePlan.Assembly.TryGetObject(sourceId,out source);
        }

        /// <summary>Create an authored match without procedural terrain, generated sites or starter armies.</summary>
        public static Match CreateAuthored(NativeMatchPlan plan, bool fogOfWar=false, WorldEnvironment environment=null)
        {
            if (plan==null) throw new ArgumentNullException(nameof(plan));
            FindNativeHomes(plan);
            return new Match(null,0,true,plan.Assembly.CreateFineNavigation(),null,false,plan.Assembly.World,
                initialUnitCapacity:Math.Max(256,plan.Assembly.Objects.Count),fogOfWar:fogOfWar,
                environment:environment ?? (plan.IsLocalCompatibility ? new WorldEnvironment(0,plan.Season) : null),classicRules:true,matchOptions:plan.Options,nativePlan:plan);
        }

        /// <summary>Recognize economic settlements, not generic object containers.</summary>
        internal static bool TryNativeSettlementKind(string cls,out SettlementKind kind)
        {
            switch ((cls??"").ToLowerInvariant())
            {
                case "gtownhall": case "rtownhall": kind=SettlementKind.Fortress; return true;
                case "gvillage": case "rvillage": kind=SettlementKind.Village; return true;
                case "goutpost": kind=SettlementKind.GallicOutpost; return true;
                case "routpost": kind=SettlementKind.RomanOutpost; return true;
                case "gshipyard1": case "gshipyard2": case "gshipyard3": case "gshipyard4":
                case "rshipyard1": case "rshipyard2": case "rshipyard3": case "rshipyard4":
                    kind=SettlementKind.Shipyard; return true;
                default: kind=default; return false;
            }
        }

        /// <summary>Require one unambiguous owned fortress per faction for this provisional start policy.</summary>
        private static NativeSourceSettlement[] FindNativeHomes(NativeMatchPlan plan)
        {
            var homes=new NativeSourceSettlement[plan.Options.PlayerCount];
            foreach (var source in plan.Assembly.Source.Settlements)
            {
                if (!TryNativeSettlementKind(source.PrimaryClass,out var kind)) continue;
                if (!plan.TryResolveOwner(source.Owner,out int owner) || !plan.Assembly.AnchorId(source.Id).HasValue)
                    throw new InvalidOperationException("Unbound owner or center for native site "+source.Id);
                if (!ValidNativeEconomy(source))
                    throw new InvalidOperationException("Invalid authored inventory or capacity for native site "+source.Id);
                if (owner<0 || kind!=SettlementKind.Fortress) continue;
                if (plan.IsLocalCompatibility && source.Id!=plan.CompatibilityHomeId(owner)) continue;
                if (homes[owner]!=null) throw new InvalidOperationException("Multiple authored homes need a source start policy.");
                homes[owner]=source;
            }
            for (int i=0;i<homes.Length;i++)
                if (homes[i]==null && (!plan.IsLocalCompatibility || plan.CompatibilityHomeId(i)>=0))
                    throw new InvalidOperationException("Selected source owner has no town hall.");
            return homes;
        }

        /// <summary>Initialize source sites with homes first and preserve exact inventory values.</summary>
        private void InitializeNativeSettlements(NativeMatchPlan plan)
        {
            var homes=FindNativeHomes(plan);
            for (int i=0;i<homes.Length;i++)
                if (homes[i]!=null) { AddNativeSettlement(plan,homes[i],i); homeSites[i]=settlements.Count-1; }
            foreach (var source in plan.Assembly.Source.Settlements)
                if (!nativeSites.ContainsKey(source.Id) && TryNativeSettlementKind(source.PrimaryClass,out _))
                    AddNativeSettlement(plan,source,-1);
        }

        /// <summary>Allocate an authored economy using its source anchor and stocks.</summary>
        private void AddNativeSettlement(NativeMatchPlan plan,NativeSourceSettlement source,int home)
        {
            if (!TryNativeSettlementKind(source.PrimaryClass,out var kind) || !plan.TryResolveOwner(source.Owner,out int owner) ||
                !plan.Assembly.AnchorId(source.Id).HasValue ||
                !plan.Assembly.TryGetObject(plan.Assembly.AnchorId(source.Id).Value,out var anchor))
                throw new InvalidOperationException("Invalid native settlement.");
            int population=source.Population??0, gold=source.Gold??0, food=source.Food??0;
            if (!ValidNativeEconomy(source)) throw new InvalidOperationException("Invalid authored inventory or capacity.");
            int site=settlements.Count;
            AddSettlement(owner,home,kind,anchor.Position);
            localEconomies[site]=new SettlementEconomy { Population=population,Gold=gold,Food=food };
            nativeSites.Add(source.Id,site); nativeSiteSources.Add(source.Id);
            nativeSiteCapacities.Add((source.MaxPopulation ?? ClassicEconomy.PopulationLimit,
                source.MaxGold ?? ClassicEconomy.Capacity(kind), source.MaxFood ?? ClassicEconomy.Capacity(kind)));
        }

        /// <summary>Bind a represented original object once; unsupported records stay in the source snapshot.</summary>
        private void BindNative(NativePlacedObject obj,NativeBindingKind kind,int id) =>
            nativeBindings.Add(obj.Source.Id,new NativeObjectBinding(kind,id));

        /// <summary>Initialize supported objects from exact authored positions and existing runtime subsystems.</summary>
        private void InitializeNativeEntities(NativeMatchPlan plan)
        {
            serviceStructures=new int[settlements.Count,ClassicResearch.ServiceCount];
            shipyardStructures=new int[settlements.Count]; Array.Fill(shipyardStructures,-1);
            settlementCenters=new int[settlements.Count]; Array.Fill(settlementCenters,-1);
            for (int i=0;i<settlements.Count;i++) for (int j=0;j<ClassicResearch.ServiceCount;j++) serviceStructures[i,j]=-1;
            bool needsWater=plan.ExperimentalWaterEnabled;
            if (plan.IsLocalCompatibility && !needsWater)
                foreach (var obj in plan.Assembly.Objects)
                    if (obj.Role==NativeObjectRole.Unit && obj.UnitClass.HasValue && IsWaterUnit(obj.UnitClass.Value))
                    { needsWater=true; break; }
            if (needsWater)
                waterNavigation=plan.Assembly.CreateFineWaterNavigation(out nativeWaterRegions);
            var sourceCaves=new List<NativePlacedObject>();
            foreach (var obj in plan.Assembly.Objects)
            {
                int site=-1;
                if (obj.Source.SettlementId.HasValue && nativeSites.TryGetValue(obj.Source.SettlementId.Value,out int linked)) site=linked;
                if (!plan.TryResolveObjectOwner(obj,out int owner)) continue;
                // Buildings follow site ownership; an explicitly owned unit retains its own source owner.
                if (site>=0 && (obj.StructureKind.HasValue || !obj.Source.Owner.HasValue)) owner=settlements[site].Owner;
                if (obj.StructureKind.HasValue)
                {
                    var kind=obj.StructureKind.Value;
                    if (kind==ClassicStructureKind.SettlementCenter && site<0) continue;
                    int health=kind==ClassicStructureKind.Tower?TowerHealth:
                        kind==ClassicStructureKind.SettlementCenter && ClassicEconomy.IsOutpost(settlements[site].Kind)?10000:BuildingHealth;
                    int id=AddStructure(kind,site,owner,obj.Position,health);
                    var structure=structures[id]; structure.Health=NativeHealth(health,obj.Source.HealthPercent); structures[id]=structure;
                    BindNative(obj,NativeBindingKind.Structure,id); nativeStructureSources.Add(id,obj.Source.Id);
                    if (site>=0)
                    {
                        if (kind==ClassicStructureKind.SettlementCenter && plan.Assembly.AnchorId(obj.Source.SettlementId.Value)==obj.Source.Id)
                            settlementCenters[site]=id;
                        if (kind==ClassicStructureKind.Shipyard && shipyardStructures[site]<0) shipyardStructures[site]=id;
                        if ((int)kind<ClassicResearch.ServiceCount && serviceStructures[site,(int)kind]<0) serviceStructures[site,(int)kind]=id;
                    }
                    continue;
                }
                switch (obj.Role)
                {
                    case NativeObjectRole.Unit:
                        if (owner<0) { InitializeNativeGuard(obj); break; }
                        if (!obj.UnitClass.HasValue || obj.Source.HealthPercent==0) break;
                        var cls=obj.UnitClass.Value;
                        if (!TryNativeUnitExperience(obj.Source,cls,out int experience)) break;
                        bool waterUnit=IsWaterUnit(cls);
                        Position placement=obj.Position;
                        if (!IsFlyingAnimal(cls) && !TryNativeSourcePlacement(obj,waterUnit ? waterNavigation : navigation,out placement)) break;
                        int unitId=nextUnitId;
                        if (Spawn(owner,ClassicUnitCatalog.Get(cls).Archetype,placement,cls))
                        {
                            int slot=unitSlots[unitId]; var unit=units[slot];
                            unit.Experience=experience;
                            units[slot]=unit;
                            // Apply complete source equipment before evaluating percentage health.
                            // Unsupported inventories do not fabricate replacement items.
                            if (obj.Source.Attributes.TryGetValue("inventorysize",out string inventorySize) && inventorySize!="0")
                            {
                                if (ClassicItems.CanCarry(cls) && TryDecodeNativeInventory(obj.Source,ClassicItems.Slots,out var equipped))
                                {
                                    var bag=Bag(unitId);
                                    for (int i=0;i<equipped.Length;i++)
                                        bag[i]=NewNativeItem(equipped[i]);
                                    RefreshItemBonuses(unitId);
                                }
                                else NativeInitialInventoryFailureCount++;
                            }
                            unit=units[slot];
                            unit.Health=Math.Max(1,NativeHealth(ClassicProgression.MaximumHealth(unit),obj.Source.HealthPercent));
                            units[slot]=unit;
                            BindNative(obj,NativeBindingKind.Unit,unitId);
                            nativeUnitVisualClasses.Add(unitId,obj.Source.ClassName);
                            if (waterUnit) shipPassengers.Add(unitId,new List<int>());
                            if (obj.Source.DirectionX.HasValue && obj.Source.DirectionY.HasValue)
                                nativeInitialFacings.Add(unitId,new Position(obj.Source.DirectionX.Value,-obj.Source.DirectionY.Value));
                        }
                        break;
                    case NativeObjectRole.Wildlife:
                        if (!Enum.TryParse<ClassicUnitClass>(obj.Source.ClassName,true,out var animal) || !IsWildlife(animal) ||
                            obj.Source.HealthPercent==0) break;
                        Position animalPoint=obj.Position;
                        // The projection reverses source Y; an exact grid edge may belong to its blocked neighbour.
                        // Permit only a single-cell correction; do not clear authored collision or relocate distant animals.
                        if (!IsFlyingAnimal(animal) && !navigation.IsWalkable(animalPoint) &&
                            !TryNativeSourcePlacement(obj,navigation,out animalPoint) &&
                            !TryNativePlacement(obj.Position,obj.Position,navigation.CellSizeMillimeters,out animalPoint)) break;
                        int wildlifeId=AddNeutralAnimal(animal,animalPoint);
                        if (wildlifeId>=0)
                        {
                            var state=wildlife[wildlifeId]; state.Health=Math.Max(1,NativeHealth(state.Health,obj.Source.HealthPercent));
                            if (obj.Source.DirectionX.HasValue && obj.Source.DirectionY.HasValue)
                                state.Facing=new Position(obj.Source.DirectionX.Value,-obj.Source.DirectionY.Value);
                            wildlife[wildlifeId]=state; BindNative(obj,NativeBindingKind.Wildlife,wildlifeId);
                        }
                        break;
                    case NativeObjectRole.Camp:
                        if (obj.Source.HealthPercent==0 || owner>=0) break;
                        int camp=teutonCamps.Count; AddTeutonCamp(obj.Position); BindNative(obj,NativeBindingKind.Camp,camp); break;
                    case NativeObjectRole.Ruin:
                        if (obj.Source.HealthPercent==0) break;
                        int ruin=ruins.Count; ruins.Add(new RuinState { Position=obj.Position,MinimumLevel=4,Occupant=-1 });
                        BindNative(obj,NativeBindingKind.Ruin,ruin); break;
                    case NativeObjectRole.Stonehenge:
                        if (obj.Source.HealthPercent!=0)
                        {
                            int landmark=AddStonehenge(obj.Position,string.Equals(obj.Source.ClassName,"Stonehenge2",StringComparison.OrdinalIgnoreCase));
                            BindNative(obj,NativeBindingKind.Stonehenge,landmark);
                        }
                        break;
                    case NativeObjectRole.Cave:
                        if (obj.Source.HealthPercent!=0) sourceCaves.Add(obj);
                        break;
                    case NativeObjectRole.ItemHolder:
                        if (!obj.Source.SettlementId.HasValue)
                        {
                            if (string.Equals(obj.Source.ClassName,"Witch hut",StringComparison.OrdinalIgnoreCase))
                            {
                                if (owner<0) InitializeNativeWitchHut(obj);
                            }
                            else InitializeNativeItemBag(obj);
                        }
                        break;
                    case NativeObjectRole.Decoration:
                        // Several original map props are CVXItemHolder descendants.
                        // Keep their static art classification and bind authored inventory separately.
                        if (!obj.Source.SettlementId.HasValue && IsNativeDecorativeHolder(obj.Source.ClassName))
                            InitializeNativeItemBag(obj);
                        break;
                }
            }
            InitializeNativeCaves(sourceCaves);
            InitializeNativeGatePanels(plan);
            InitializeNativeWaterPorts(plan);
            InitializeNativeShoreDocks();
        }

        /// <summary>Register exact source port candidates only after gate occupancy has been initialized.</summary>
        private void InitializeNativeWaterPorts(NativeMatchPlan plan)
        {
            if (!NavalEnabled || !plan.ExperimentalWaterEnabled) return;
            foreach (var obj in plan.Assembly.Objects)
            {
                if (obj.Role!=NativeObjectRole.Port ||
                    !plan.TryGetExperimentalWaterPort(obj.Source.Id,out var land,out var water) ||
                    !TryGetNativeBinding(obj.Source.Id,out var binding) || binding.Kind!=NativeBindingKind.Structure ||
                    !navigation.IsWalkable(land) || !IsNavigableWater(water)) continue;
                int id=binding.RuntimeId,site=structures[id].Site;
                if (site<0 || shipyardStructures[site]!=id || independentPorts.ContainsKey(site)) continue;
                var dock=new DockPair { Land=land,Water=water };
                independentPorts.Add(site,dock); shipyardDocks.Add(id,dock); docks.Add(dock);
            }
        }

        /// <summary>Register an empty neutral hut using a nearby free land cell, never a cleared pass bit.</summary>
        private void InitializeNativeWitchHut(NativePlacedObject obj)
        {
            if (obj.Source.HealthPercent==0 || !obj.Source.Attributes.TryGetValue("inventorysize",out string size) || size!="0" ||
                !TryNativePlacement(obj.Position,obj.Position,NativeWitchHutAccessRadius,out _)) return;
            int id=nativeWitchHuts.Count;
            nativeWitchHuts.Add(new NativeWitchHut { Center=obj.Position,ReadyTick=WitchHutRespawnTicks,ItemId=-1 });
            BindNative(obj,NativeBindingKind.WitchHut,id);
        }

        /// <summary>Produce one accessible item per hut after the source interval. The first-delay and pickup-reset policy are provisional.</summary>
        private void ResolveNativeWitchHuts()
        {
            for (int i=0;i<nativeWitchHuts.Count;i++)
            {
                var hut=nativeWitchHuts[i];
                if (hut.ItemId>=0 || Tick<hut.ReadyTick) continue;
                if (!TryNativePlacement(hut.Center,hut.Center,NativeWitchHutAccessRadius,out var point))
                { hut.ReadyTick=Tick+TicksPerSecond; nativeWitchHuts[i]=hut; continue; }
                int item=PlaceItem(ClassicItem.RyeSpikes,point);
                if (item<0) { hut.ReadyTick=Tick+TicksPerSecond; nativeWitchHuts[i]=hut; continue; }
                hut.ItemId=item; nativeWitchHuts[i]=hut;
                nativeWitchHutItems.Add(item,i);
            }
        }

        /// <summary>Only collection of this hut's item starts its next interval; dropping the same item elsewhere cannot duplicate it.</summary>
        private void NotifyNativeWitchHutPickup(int item)
        {
            if (!nativeWitchHutItems.TryGetValue(item,out int index)) return;
            nativeWitchHutItems.Remove(item);
            var hut=nativeWitchHuts[index]; hut.ItemId=-1; hut.ReadyTick=Tick+WitchHutRespawnTicks;
            nativeWitchHuts[index]=hut;
        }

        /// <summary>Recognize the original CVXItemHolder classes audited for prefilled map props.</summary>
        private static bool IsNativeDecorativeHolder(string cls)
        {
            switch ((cls??"").ToLowerInvariant())
            {
                case "oakstump": case "sculltree": case "deadtree":
                case "fountain": case "boulder": case "treetrunk": return true;
                default: return false;
            }
        }

        /// <summary>Decode an ordinary inventory atomically; preserve order and duplicate items without inferring unknown entries.</summary>
        private static bool TryDecodeNativeInventory(NativeSourceObject source,int capacity,out ClassicItem[] kinds)
        {
            kinds=Array.Empty<ClassicItem>();
            if (!source.Attributes.TryGetValue("inventorysize",out string raw)) return true;
            if (!int.TryParse(raw,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int count) ||
                count<0 || count>capacity) return false;
            if (count==0) return true;
            var decoded=new ClassicItem[count];
            for (int i=0;i<count;i++)
                if (!source.Attributes.TryGetValue("slot"+i,out string name) ||
                    !ClassicItems.TryFromSourceName(name,out decoded[i])) return false;
            kinds=decoded; return true;
        }

        /// <summary>Create one stable instance using the current source-backed default charges.</summary>
        private ItemInstance NewNativeItem(ClassicItem kind) =>
            new ItemInstance { Id=nextItemId++, Kind=kind, Remaining=ClassicItems.Get(kind).Uses };

        /// <summary>Import complete initial ordinary source-holder inventories using a bounded accessible point.</summary>
        private void InitializeNativeItemBag(NativePlacedObject obj)
        {
            bool chest=string.Equals(obj.Source.ClassName,"Chest",StringComparison.OrdinalIgnoreCase);
            bool decorative=IsNativeDecorativeHolder(obj.Source.ClassName);
            if ((!chest && !decorative && !string.Equals(obj.Source.ClassName,"DefItemHolder",StringComparison.OrdinalIgnoreCase)) ||
                obj.Source.HealthPercent==0 ||
                !TryDecodeNativeInventory(obj.Source,16,out var kinds) || kinds.Length==0) return;
            Position point=obj.Position;
            // Keep the source prop at its exact coordinates; the existing ground-item interface
            // needs one free interaction point. Holder radius + GiveDistance is only a local candidate.
            int reach=chest?450:decorative?ClassicUnitCatalog.ReferenceDistance(
                string.Equals(obj.Source.ClassName,"OakStump",StringComparison.OrdinalIgnoreCase)?95:
                string.Equals(obj.Source.ClassName,"fountain",StringComparison.OrdinalIgnoreCase)?79:
                string.Equals(obj.Source.ClassName,"Boulder",StringComparison.OrdinalIgnoreCase)?60:
                string.Equals(obj.Source.ClassName,"ScullTree",StringComparison.OrdinalIgnoreCase)?53:55,true):0;
            if (!navigation.IsWalkable(point) && (reach==0 || !TryNativePlacement(point,point,reach,out point))) return;
            var ids=new int[kinds.Length];
            for (int i=0;i<ids.Length;i++) ids[i]=PlaceItem(kinds[i],point,inNativeChest:chest||decorative);
            nativeItemBags.Add(obj.Source.Id,ids);
            BindNative(obj,NativeBindingKind.ItemBag,ids[0]);
        }

        /// <summary>Link only unique reciprocal source cave destinations.</summary>
        private void InitializeNativeCaves(List<NativePlacedObject> candidates)
        {
            var bySettlement=new Dictionary<int,List<int>>();
            for (int i=0;i<candidates.Count;i++)
            {
                int? site=candidates[i].Source.SettlementId;
                if (!site.HasValue) continue;
                if (!bySettlement.TryGetValue(site.Value,out var members))
                    bySettlement.Add(site.Value,members=new List<int>());
                members.Add(i);
            }
            var pairs=new Dictionary<int,int>();
            for (int i=0;i<candidates.Count;i++)
            {
                int? destination=candidates[i].Source.DestinationSettlementId;
                if (!destination.HasValue || !bySettlement.TryGetValue(destination.Value,out var members)) continue;
                // More than two candidates cannot produce a unique destination even excluding self.
                if (members.Count==1 && members[0]!=i) pairs.Add(i,members[0]);
                else if (members.Count==2)
                {
                    if (members[0]==i) pairs.Add(i,members[1]);
                    else if (members[1]==i) pairs.Add(i,members[0]);
                }
            }
            var indices=new Dictionary<int,int>();
            for (int i=0;i<candidates.Count;i++)
                if (pairs.TryGetValue(i,out int j) && pairs.TryGetValue(j,out int back) && back==i) indices.Add(i,indices.Count);
            caves=new ClassicCaveDefinition[indices.Count];
            for (int i=0;i<candidates.Count;i++)
            {
                if (!indices.TryGetValue(i,out int index)) continue;
                var obj=candidates[i];
                caves[index]=new ClassicCaveDefinition(obj.Position,indices[pairs[i]],
                    string.Equals(obj.Source.ClassName,"Teleport_1",StringComparison.OrdinalIgnoreCase)?ClassicCaveFacing.SouthWest:ClassicCaveFacing.SouthEast);
                BindNative(obj,NativeBindingKind.Cave,index);
            }
        }

        /// <summary>Preview reconstruction: raw zero means baseline; positive source levels use the existing minimum XP threshold.
        /// The exact native level indexing and fractional XP remain unverified.</summary>
        internal static bool TryNativeUnitExperience(NativeSourceObject source,ClassicUnitClass cls,out int experience)
        {
            experience=0;
            if (!source.Attributes.TryGetValue("Level",out string raw)) return true;
            if (!int.TryParse(raw,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int level) ||
                level<0 || level>ClassicProgression.MaximumLevel) return false;
            if (!ClassicProgression.Eligible(cls)) return level<=1;
            experience=ClassicProgression.Threshold(Math.Max(1,level));
            return true;
        }

        /// <summary>Apply a source health percentage to the current runtime maximum.</summary>
        private static int NativeHealth(int maximum,int? percent) => (int)((long)maximum*Math.Max(0,Math.Min(100,percent??100))/100);

        /// <summary>Choose a currently free declared point nearest the requested location; never clear collision bits.</summary>
        public bool TryNativeBuildingAccess(int structureId,Position requested,out Position result,bool requireStaticConnection=false)
        {
            result=default;
            if (NativePlan==null || (uint)structureId >= (uint)structures.Count || !structures[structureId].Alive ||
                !nativeStructureSources.TryGetValue(structureId,out int sourceId) ||
                !NativePlan.TryGetExperimentalAccessPoints(sourceId,out var points)) return false;
            long best=long.MaxValue;
            foreach (var point in points)
            {
                if (!navigation.IsWalkable(point) || requireStaticConnection && !navigation.AreStaticallyConnected(requested,point)) continue;
                long distance=point.DistanceSquared(requested);
                if (distance<best) { best=distance; result=point; }
            }
            return best!=long.MaxValue;
        }

        /// <summary>Whether a building has nonempty source-derived entry candidates, even when presently blocked.</summary>
        private bool HasNativeAccessCandidates(int structure) =>
            NativePlan != null && nativeStructureSources.TryGetValue(structure,out int sourceId) &&
            NativePlan.TryGetExperimentalAccessPoints(sourceId,out var points) && points.Length > 0;

        /// <summary>Source type-2 points for Gallic producers, converted from the image plane to the
        /// authored 45-degree ground projection. All seasons have the same declarations.</summary>
        private static bool TryGallicRecruitmentOffset(string className,out int dx,out int dy)
        {
            switch ((className??"").ToLowerInvariant())
            {
                case "garena1": dx=-158; dy=160; return true;
                case "garena2": dx=115; dy=209; return true;
                case "gbarracks": dx=98; dy=144; return true;
                default: dx=dy=0; return false;
            }
        }

        /// <summary>Use the declared doorway only, reconciling rounding within its own free source cell.
        /// Never find an exit on the opposite side of the building or clear a collision bit.</summary>
        private bool TryGallicRecruitmentDoor(NativePlacedObject source,int dx,int dy,out Position result)
        {
            result=default;
            var assembly=NativePlan.Assembly;
            int x=source.Source.X+dx, y=source.Source.Y+dy;
            if ((uint)x >= (uint)assembly.Source.Width || (uint)y >= (uint)assembly.Source.Height ||
                assembly.IsDiagnosticLandBlocked(x,y)) return false;
            result=assembly.Project(x,y);
            if (navigation.IsWalkable(result)) return true;
            if (navigation.CellSizeMillimeters!=250) return false;
            int column=x/16, row=navigation.DepthCells-1-y/16;
            if (navigation.IsBlocked(column,row)) return false;
            var cell=navigation.GetCellCenter(column,row);
            int half=navigation.CellSizeMillimeters/2;
            result=new Position(Math.Max(cell.X-half,Math.Min(cell.X+half-1,result.X)),
                Math.Max(cell.Z-half,Math.Min(cell.Z+half-1,result.Z)));
            return navigation.IsWalkable(result);
        }

        /// <summary>Use the actual authored recruitment building rather than an arbitrary offset around its settlement.</summary>
        private bool TryRecruitmentExit(int site,SettlementService service,Position requested,out Position result)
        {
            var center=settlements[site].Position;
            bool village=settlements[site].Kind==SettlementKind.Village;
            if (village && UsesGeneratedSettlementLayout && StructuresEnabled)
                return TryGeneratedCenterEntrance(site,out result);
            if (village && (NativePlan==null || !NativePlan.ExperimentalAccessEnabled))
                return TryLocalRecruitPlacement(center,requested,out result);
            int structure=village ? SettlementCenterAt(site) : ServiceStructure(site,service);
            if ((uint)structure >= (uint)structures.Count)
            {
                result=default;
                return NativePlan==null && TryLocalRecruitPlacement(center,requested,out result);
            }
            var building=structures[structure].Position;
            if (IsGeneratedService(structures[structure]))
                return TryGeneratedServiceEntrance(structure,out result);
            // Do not rely on an old access pack: unprojected type-2 points were blocked
            // in all 106 audited Gallic producer instances.
            if (TryGetNativeStructureSource(structure,out var source) &&
                TryGallicRecruitmentOffset(source.Source.ClassName,out int dx,out int dy))
                return TryGallicRecruitmentDoor(source,dx,dy,out result);
            if (NativePlan!=null && NativePlan.ExperimentalAccessEnabled)
            {
                if (service == SettlementService.Arena &&
                    TryNativeBuildingAccess(SettlementCenterAt(site),building,out Position arenaHallAccess))
                {
                    if (TryNativeBuildingAccess(structure,arenaHallAccess,out result,requireStaticConnection:true)) return true;
                    if (!HasNativeAccessCandidates(structure) &&
                        TryNativePlacement(building,building,8000,out result,arenaHallAccess)) return true;
                    return false;
                }
                if (TryNativeBuildingAccess(structure,requested,out result)) return true;
                // Prefer a physical exit near the recruiting building when the source access
                // inventory is incomplete. Do not invent a passage across disconnected terrain.
                if (service == SettlementService.Barracks || service == SettlementService.Religion)
                {
                    if (!HasNativeAccessCandidates(structure) && TryNativeBuildingAccess(SettlementCenterAt(site),building,out Position hallAccess) &&
                        TryNativePlacement(building,building,8000,out result,hallAccess))
                        return true;
                    // The original BARRACK_TRAIN script falls back to AddUnit only when no exit exists.
                    return false;
                }
                if (service!=SettlementService.Arena) return false;
            }
            // Keep the recruit at its own building, not at an offset around the town hall.
            // A missing arena exit is provisional: use a bounded free cell near the service.
            if (NativePlan!=null)
                return TryNativePlacement(building,building,8000,out result);
            return TryLocalRecruitPlacement(building,building,out result);
        }

        /// <summary>Preserve the exact authored point when walkable. At a projection boundary, reconcile
        /// only with its own source cell, never search across a blocked source cell or change terrain bits.</summary>
        private bool TryNativeSourcePlacement(NativePlacedObject obj, NavigationGrid grid, out Position result)
        {
            result=obj.Position;
            if (grid==null) return false;
            if (grid.IsWalkable(result)) return true;
            if (grid.CellSizeMillimeters!=250 || NativePlan==null) return false;
            var source=NativePlan.Assembly.Source;
            int x=obj.Source.X, y=obj.Source.Y;
            if ((uint)x >= (uint)source.Width || (uint)y >= (uint)source.Height) return false;
            int column=x/16, row=grid.DepthCells-1-y/16;
            if (grid.IsBlocked(column,row)) return false;
            var center=grid.GetCellCenter(column,row);
            int half=grid.CellSizeMillimeters/2;
            result=new Position(Math.Max(center.X-half,Math.Min(center.X+half-1,result.X)),
                Math.Max(center.Z-half,Math.Min(center.Z+half-1,result.Z)));
            return grid.IsWalkable(result);
        }

        /// <summary>Find a nearby free native cell using a bounded search rather than a global scan.</summary>
        private bool TryNativePlacement(Position center,Position requested,int radius,out Position result,Position? reachableFrom=null,int minimumDistance=0)
        {
            result=center;
            int size=navigation.CellSizeMillimeters,cells=(radius+size-1)/size;
            int cx=World.XCell(center.X,size),cz=World.ZCell(center.Z,size);
            long best=long.MaxValue;
            for (int z=Math.Max(0,cz-cells);z<=Math.Min(navigation.DepthCells-1,cz+cells);z++)
            for (int x=Math.Max(0,cx-cells);x<=Math.Min(navigation.WidthCells-1,cx+cells);x++)
            {
                if (navigation.IsBlocked(x,z)) continue;
                var point=navigation.GetCellCenter(x,z);
                long centerDistance=point.DistanceSquared(center);
                if (centerDistance>(long)radius*radius || centerDistance<(long)minimumDistance*minimumDistance) continue;
                long distance=point.DistanceSquared(requested);
                if (distance<best && (!reachableFrom.HasValue || navigation.AreStaticallyConnected(reachableFrom.Value,point)))
                { best=distance; result=point; }
            }
            return best!=long.MaxValue;
        }
    }
}
