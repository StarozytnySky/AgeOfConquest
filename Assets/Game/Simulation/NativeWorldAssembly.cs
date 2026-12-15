using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum NativeObjectRole { Unknown, Unit, Center, Service, Wall, Gate, Tower, House, Port, Camp, Cave, Ruin, Stonehenge, Wildlife, Decoration, Obstacle, ItemHolder, Area, Landmark }

    /// <summary>Authored object projected into an explicitly provisional engine coordinate system.</summary>
    public readonly struct NativePlacedObject
    {
        public readonly NativeSourceObject Source;
        public readonly Position Position;
        public readonly NativeObjectRole Role;
        public readonly ClassicUnitClass? UnitClass;
        public readonly ClassicStructureKind? StructureKind;

        internal NativePlacedObject(NativeSourceObject source, Position position, NativeObjectRole role,
            ClassicUnitClass? unitClass, ClassicStructureKind? structureKind)
        {
            Source = source; Position = position; Role = role; UnitClass = unitClass; StructureKind = structureKind;
        }
    }

    /// <summary>Exact native joint, without snapping or inventing a connection when ambiguous.</summary>
    public readonly struct NativeWallJoint
    {
        public readonly int WallId;
        public readonly Position NativePoint;
        public readonly int? TowerId;
        public readonly int ExactCandidates;

        internal NativeWallJoint(int wallId, Position nativePoint, int? towerId, int exactCandidates)
        {
            WallId = wallId; NativePoint = nativePoint; TowerId = towerId; ExactCandidates = exactCandidates;
        }
    }

    /// <summary>Native terrain lattice sample with separate raw and explicitly converted heights.</summary>
    public readonly struct NativeTerrainVertex
    {
        public readonly Position Position;
        public readonly int Height, RawHeight, Light, TerrainId, TransitionId;

        internal NativeTerrainVertex(Position position, int height, int rawHeight, int light, int terrainId, int transitionId)
        {
            Position = position; Height = height; RawHeight = rawHeight; Light = light;
            TerrainId = terrainId; TransitionId = transitionId;
        }
    }

    /// <summary>Independent mesh-ready chunk, preserving source samples and shared boundaries.</summary>
    public sealed class NativeTerrainChunk
    {
        public int Id { get; }
        public int Columns { get; }
        public int Rows { get; }
        public IReadOnlyList<NativeTerrainVertex> Vertices { get; }
        public IReadOnlyList<int> Indices { get; }

        internal NativeTerrainChunk(int id, int columns, int rows, NativeTerrainVertex[] vertices, int[] indices)
        {
            Id = id; Columns = columns; Rows = rows;
            Vertices = Array.AsReadOnly(vertices); Indices = Array.AsReadOnly(indices);
        }
    }

    /// <summary>
    /// Engine-independent assembly of authored terrain, settlements and objects. This is not a playable Match.
    /// The diagnostic conversion (64 source units = 1000 mm, source Y inverted onto Z) is not native calibration.
    /// </summary>
    public sealed class NativeWorldAssembly
    {
        public NativeWorldSource Source { get; }
        public IReadOnlyList<NativePlacedObject> Objects { get; }
        public IReadOnlyList<NativeWallJoint> WallJoints { get; }
        public WorldLayout World { get; }
        public int ExactJointCount { get; }
        public int UnknownObjectCount { get; }
        private readonly Dictionary<int, NativePlacedObject> byId = new Dictionary<int, NativePlacedObject>();
        private readonly Dictionary<int, int[]> members = new Dictionary<int, int[]>();
        private readonly Dictionary<int, int?> anchors = new Dictionary<int, int?>();

        /// <summary>Build a projected, indexed snapshot without adding, removing or moving source records.</summary>
        public NativeWorldAssembly(NativeWorldSource source)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            // Current authored maps are 8192, 16384 or 32768 square; reject unsupported envelopes.
            int halfX = Scale(source.Width / 2), halfZ = Scale(source.Height / 2);
            if (source.Width % 256 != 0 || source.Height % 256 != 0)
                throw new ArgumentException("Native diagnostic world requires aligned dimensions.", nameof(source));
            World = new WorldLayout(halfX, halfZ);
            var objects = new List<NativePlacedObject>(source.Objects.Count);
            var grouped = new Dictionary<int, List<NativePlacedObject>>();
            foreach (var settlement in source.Settlements) grouped.Add(settlement.Id, new List<NativePlacedObject>());
            int unknown = 0;
            foreach (var obj in source.Objects)
            {
                var role = Classify(obj.ClassName, out var unit, out var structure);
                var placed = new NativePlacedObject(obj, Project(obj.X, obj.Y), role, unit, structure);
                objects.Add(placed); byId.Add(obj.Id, placed);
                if (role == NativeObjectRole.Unknown) unknown++;
                if (obj.SettlementId.HasValue) grouped[obj.SettlementId.Value].Add(placed);
            }
            var joints = new List<NativeWallJoint>();
            int exact = 0;
            foreach (var settlement in source.Settlements)
            {
                var group = grouped[settlement.Id];
                var ids = new int[group.Count];
                int? anchor = null;
                int anchorCount = 0;
                var towers = new Dictionary<Position, List<int>>();
                for (int i = 0; i < group.Count; i++)
                {
                    var obj = group[i]; ids[i] = obj.Source.Id;
                    if (string.Equals(obj.Source.ClassName, settlement.PrimaryClass, StringComparison.OrdinalIgnoreCase))
                    { anchor = obj.Source.Id; anchorCount++; }
                    if (obj.Role != NativeObjectRole.Tower) continue;
                    var point = new Position(obj.Source.X, obj.Source.Y);
                    if (!towers.TryGetValue(point, out var at)) towers.Add(point, at = new List<int>());
                    at.Add(obj.Source.Id);
                }
                members.Add(settlement.Id, ids);
                anchors.Add(settlement.Id, anchorCount == 1 ? anchor : null);
                foreach (var obj in group)
                {
                    if (!TryWallOffsets(obj.Source.ClassName, out Position first, out Position second)) continue;
                    AddJoint(obj, first, towers, joints, ref exact);
                    AddJoint(obj, second, towers, joints, ref exact);
                }
            }
            // Standalone fortifications are retained but must not be joined to a different settlement.
            foreach (var obj in objects)
            {
                if (obj.Source.SettlementId.HasValue || !TryWallOffsets(obj.Source.ClassName, out var first, out var second)) continue;
                joints.Add(new NativeWallJoint(obj.Source.Id, new Position(obj.Source.X + first.X, obj.Source.Y + first.Z), null, 0));
                joints.Add(new NativeWallJoint(obj.Source.Id, new Position(obj.Source.X + second.X, obj.Source.Y + second.Z), null, 0));
            }
            Objects = objects.AsReadOnly(); WallJoints = joints.AsReadOnly();
            UnknownObjectCount = unknown; ExactJointCount = exact;
        }

        /// <summary>Scale signed source deltas with symmetric integer rounding.</summary>
        private static int Scale(int value) => (int)(value >= 0 ? ((long)value * 125 + 4) / 8 : -((-(long)value * 125 + 4) / 8));

        /// <summary>Project an inclusive native coordinate into centered diagnostic X/Z space.</summary>
        public Position Project(int x, int y)
        {
            if ((uint)x > (uint)Source.Width || (uint)y > (uint)Source.Height)
                throw new ArgumentOutOfRangeException();
            return new Position(Scale(x - Source.Width / 2), Scale(Source.Height / 2 - y));
        }

        /// <summary>Decode a decoration sample: low byte is the DECORS.INI type, high nibbles are four-unit X/Y offsets.
        /// This mapping was checked against six original Riverside tree positions.</summary>
        public static bool TryDecodeDecoration(int value, out int type, out int offsetX, out int offsetY)
        {
            if ((uint)value > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(value));
            type = value & 255;
            offsetX = ((value >> 8) & 15) * 4;
            offsetY = ((value >> 12) & 15) * 4;
            return type != 0;
        }

        /// <summary>Project a 128-square source fortification mask into world-row-major fine navigation cells.
        /// This measured candidate flips local Y and rounds anchors to the nearest 16-unit cell (ties down).
        /// It is for diagnostics only: static map bits may have other owners and must not be cleared.</summary>
        public int[] ProjectFortificationMaskCandidate(int sourceId, NativeMapGrid footprint)
        {
            if (footprint == null || footprint.Layer != NativeGridLayer.Pass ||
                footprint.Columns != 128 || footprint.Rows != 128 || footprint.Step != 16)
                throw new ArgumentException("Expected a native fortification pass mask.", nameof(footprint));
            if (!TryGetObject(sourceId,out var obj) ||
                (obj.Role != NativeObjectRole.Wall && obj.Role != NativeObjectRole.Gate && obj.Role != NativeObjectRole.Tower))
                throw new ArgumentException("Expected an authored fortification.",nameof(sourceId));
            int columns = Source.Width / 16, rows = Source.Height / 16;
            int centerX = (obj.Source.X + 7) / 16, centerY = (obj.Source.Y + 7) / 16;
            var cells = new List<int>();
            for (int y=0;y<128;y++)
            for (int x=0;x<128;x++)
            {
                if (footprint.Sample(x,y)==0) continue;
                int sx=centerX+x-64, sy=centerY-y+64;
                if ((uint)sx >= columns || (uint)sy >= rows) continue;
                cells.Add((rows-1-sy)*columns+sx);
            }
            return cells.ToArray();
        }

        /// <summary>Look up original stable identity; never use a dense index as a source ID.</summary>
        public bool TryGetObject(int id, out NativePlacedObject value) => byId.TryGetValue(id, out value);

        /// <summary>Return settlement membership in original document order.</summary>
        public int[] CopyMembers(int settlementId) => (int[])members[settlementId].Clone();

        /// <summary>Only resolve a unique authored primary building; do not guess an ambiguous anchor.</summary>
        public int? AnchorId(int settlementId) => anchors[settlementId];

        /// <summary>Retain raw source values at a diagnostic engine-space point (inclusive edge clamps to last sample).</summary>
        public int Sample(NativeGridLayer layer, Position position)
        {
            if (!World.Contains(position)) throw new ArgumentOutOfRangeException(nameof(position));
            int x = (int)(((long)position.X + World.HalfWidth) * Source.Width / (2L * World.HalfWidth));
            int y = (int)(((long)World.HalfDepth - position.Z) * Source.Height / (2L * World.HalfDepth));
            return Source.Grid(layer).SampleAt(Math.Min(Source.Width - 1, x), Math.Min(Source.Height - 1, y));
        }

        /// <summary>Read an exact source-resolution terrain vertex for a future renderer.
        /// The supplied height scale and zero are explicit calibration parameters, not inferred native units.</summary>
        public NativeTerrainVertex TerrainVertex(int column, int row, int heightMillimetersPerSample, int zeroHeight)
        {
            var height = Source.Grid(NativeGridLayer.Height);
            if (column < 0 || column > height.Columns || row < 0 || row > height.Rows ||
                heightMillimetersPerSample <= 0 || heightMillimetersPerSample > 1000 ||
                zeroHeight < 0 || zeroHeight > 255) throw new ArgumentOutOfRangeException();
            int x = column * height.Step, y = row * height.Step;
            int sx = Math.Min(x, Source.Width - 1), sy = Math.Min(y, Source.Height - 1);
            int raw = height.SampleAt(sx, sy);
            return new NativeTerrainVertex(Project(x, y), (raw - zeroHeight) * heightMillimetersPerSample,
                raw, Source.Grid(NativeGridLayer.Light).SampleAt(sx, sy),
                Source.Grid(NativeGridLayer.Terrain).SampleAt(sx, sy),
                Source.Grid(NativeGridLayer.Transition).SampleAt(sx, sy));
        }

        /// <summary>Build a bounded native-resolution chunk with shared edge coordinates and source layer IDs.
        /// No terrain generation, smoothing, water carving, or invented transitions occur.</summary>
        public NativeTerrainChunk BuildTerrainChunk(int chunkId, int heightMillimetersPerSample, int zeroHeight)
        {
            World.GetChunkBounds(chunkId, out Position minimum, out Position maximum);
            var height = Source.Grid(NativeGridLayer.Height);
            int step = Scale(height.Step);
            int startX = (minimum.X + World.HalfWidth) / step;
            int startY = (World.HalfDepth - maximum.Z) / step;
            int columns = (maximum.X - minimum.X) / step, rows = (maximum.Z - minimum.Z) / step;
            if (columns * step != maximum.X - minimum.X || rows * step != maximum.Z - minimum.Z)
                throw new InvalidOperationException("Native chunk alignment mismatch.");
            var vertices = new NativeTerrainVertex[(columns + 1) * (rows + 1)];
            var indices = new int[columns * rows * 6];
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
                vertices[y * (columns + 1) + x] = TerrainVertex(startX + x, startY + y, heightMillimetersPerSample, zeroHeight);
            int offset = 0;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                int a = y * (columns + 1) + x, b = a + 1, c = a + columns + 1, d = c + 1;
                // X grows east, Z decreases south; winding faces upwards in Unity coordinates.
                indices[offset++] = a; indices[offset++] = b; indices[offset++] = c;
                indices[offset++] = b; indices[offset++] = d; indices[offset++] = c;
            }
            return new NativeTerrainChunk(chunkId, columns, rows, vertices, indices);
        }

        /// <summary>Read one native 16-unit land-mask sample, without coarsening or changing the source bits.
        /// Bit polarity and water exclusion are source-supported hypotheses; dynamic gates are not represented.</summary>
        public bool IsDiagnosticLandBlocked(int x, int y)
        {
            var pass = Source.Grid(NativeGridLayer.Pass);
            int raw = pass.SampleAt(x, y);
            int terrain = Source.Grid(NativeGridLayer.Terrain).SampleAt(x, y);
            return raw != 0 || terrain == 12 || terrain == 13;
        }

        /// <summary>Candidate source water semantics: water terrain IDs and an unset pass bit.</summary>
        public bool IsDiagnosticWaterNavigable(int x,int y)
        {
            int terrain=Source.Grid(NativeGridLayer.Terrain).SampleAt(x,y);
            return (terrain==12 || terrain==13) && Source.Grid(NativeGridLayer.Pass).SampleAt(x,y)==0;
        }

        /// <summary>Build a separate fine water grid and cardinal component IDs, without mutating land.</summary>
        public NavigationGrid CreateFineWaterNavigation(out int[] regions)
        {
            var pass=Source.Grid(NativeGridLayer.Pass);
            int width=pass.Columns,height=pass.Rows,size=Scale(pass.Step);
            if (size!=250 || World.Columns(size)!=width || World.Rows(size)!=height)
                throw new InvalidOperationException("Native water navigation alignment mismatch.");
            var blocked=new bool[width*height];
            bool anyWater=false;
            for (int z=0;z<height;z++)
            for (int x=0;x<width;x++)
            {
                bool free=IsDiagnosticWaterNavigable(x*pass.Step,(height-1-z)*pass.Step);
                blocked[z*width+x]=!free; anyWater|=free;
            }
            regions=null;
            if (!anyWater) return null;
            var labels=new int[blocked.Length];
            var queue=new int[blocked.Length];
            int region=0;
            for (int i=0;i<blocked.Length;i++)
            {
                if (blocked[i] || labels[i]!=0) continue;
                region++;
                int head=0,tail=0; queue[tail++]=i; labels[i]=region;
                while (head<tail)
                {
                    int cell=queue[head++],x=cell%width,z=cell/width;
                    if (x>0) Visit(cell-1);
                    if (x+1<width) Visit(cell+1);
                    if (z>0) Visit(cell-width);
                    if (z+1<height) Visit(cell+width);
                }
                void Visit(int cell)
                {
                    if (blocked[cell] || labels[cell]!=0) return;
                    labels[cell]=region; queue[tail++]=cell;
                }
            }
            regions=labels;
            return new NavigationGrid(blocked,World,cellSizeMillimeters:size);
        }

        /// <summary>
        /// Build a conservative diagnostic land mask: block a coarse cell if any underlying pass bit is set
        /// or any source terrain sample is water. This cannot handle gates, clearance or native fine paths.
        /// </summary>
        public NavigationGrid CreateDiagnosticNavigation()
        {
            int columns = World.Columns(NavigationGrid.CellSize), rows = World.Rows(NavigationGrid.CellSize);
            var blocked = new bool[columns * rows];
            var pass = Source.Grid(NativeGridLayer.Pass);
            var terrain = Source.Grid(NativeGridLayer.Terrain);
            int perCell = NavigationGrid.CellSize * 8 / 125;
            if (perCell * 125 != NavigationGrid.CellSize * 8 || perCell % pass.Step != 0 || perCell % terrain.Step != 0 ||
                columns * perCell != Source.Width || rows * perCell != Source.Height)
                throw new InvalidOperationException("Diagnostic navigation cell alignment mismatch.");
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                int sx = x * perCell, sy = (rows - 1 - z) * perCell;
                bool obstacle = false;
                for (int yy = sy; yy < sy + perCell && !obstacle; yy += pass.Step)
                for (int xx = sx; xx < sx + perCell; xx += pass.Step)
                    if (pass.SampleAt(xx, yy) != 0) { obstacle = true; break; }
                for (int yy = sy; yy < sy + perCell && !obstacle; yy += terrain.Step)
                for (int xx = sx; xx < sx + perCell; xx += terrain.Step)
                {
                    int id = terrain.SampleAt(xx, yy);
                    if (id == 12 || id == 13) { obstacle = true; break; }
                }
                blocked[z * columns + x] = obstacle;
            }
            return new NavigationGrid(blocked, World);
        }

        // Explicit measured development calibration; broader map and runtime acceptance is still required.
        // Paired Riverside image: a 12-sample elevation difference shifts the screen origin by approximately 12 pixels.
        // 22 mm at 64 px/m and 45 degrees projects to approximately 0.996 px per sample.
        public const int PreviewHeightScale = 22, PreviewHeightZero = 0;
        public int HeightStep => Scale(Source.Grid(NativeGridLayer.Height).Step);

        /// <summary>Return the source lattice height in south-to-north world grid order.</summary>
        public int PreviewVertexHeight(int x,int z)
        {
            var grid=Source.Grid(NativeGridLayer.Height);
            return (grid.Sample(Math.Min(grid.Columns-1,Math.Max(0,x)),Math.Min(grid.Rows-1,Math.Max(0,grid.Rows-z)))-PreviewHeightZero)*PreviewHeightScale;
        }

        /// <summary>Interpolate the same triangle diagonal as the native chunk mesh.</summary>
        public int PreviewHeightAt(Position position)
        {
            int step=HeightStep, x=position.X+World.HalfWidth,z=position.Z+World.HalfDepth;
            int cx=Math.Min(World.Columns(step)-1,Math.Max(0,x/step)),cz=Math.Min(World.Rows(step)-1,Math.Max(0,z/step));
            int u=Math.Max(0,Math.Min(step,x-cx*step)),v=Math.Max(0,Math.Min(step,z-cz*step));
            int a=PreviewVertexHeight(cx,cz),b=PreviewVertexHeight(cx+1,cz),c=PreviewVertexHeight(cx,cz+1),d=PreviewVertexHeight(cx+1,cz+1);
            return u>=v ? a+(int)(((long)(b-a)*u+(long)(d-b)*v)/step)
                : a+(int)(((long)(c-a)*v+(long)(d-c)*u)/step);
        }

        /// <summary>Candidate infantry rule: unblocked shallow water (source layer 12) is traversable.
        /// Keep the dry-land diagnostic policy for authored building and port admission.</summary>
        public bool IsRuntimeLandBlocked(int x, int y)
        {
            return Source.Grid(NativeGridLayer.Pass).SampleAt(x,y) != 0 ||
                Source.Grid(NativeGridLayer.Terrain).SampleAt(x,y) == 13;
        }

        /// <summary>Build a land-routing mask at the original 16-unit resolution without coarsening source bits.</summary>
        public NavigationGrid CreateFineNavigation()
        {
            var pass = Source.Grid(NativeGridLayer.Pass);
            int size = Scale(pass.Step);
            if (size != 250 || World.Columns(size) != pass.Columns || World.Rows(size) != pass.Rows)
                throw new InvalidOperationException("Native fine navigation alignment mismatch.");
            var blocked = new bool[pass.Columns * pass.Rows];
            for (int z = 0; z < pass.Rows; z++)
            for (int x = 0; x < pass.Columns; x++)
                blocked[z * pass.Columns + x] = IsRuntimeLandBlocked(x * pass.Step, (pass.Rows - 1 - z) * pass.Step);
            return new NavigationGrid(blocked, World, cellSizeMillimeters: size);
        }

        /// <summary>Resolve the exact source wall or gate class in the directional atlas.</summary>
        public static int NativeWallSlot(string className)
        {
            string cls = (className ?? "").ToLowerInvariant();
            if (!TryWallOffsets(cls,out _,out _)) return -1;
            return (cls.StartsWith("gwalls",StringComparison.Ordinal) ? 0 :
                cls.StartsWith("ggate",StringComparison.Ordinal) ? 8 :
                cls.StartsWith("rwalls",StringComparison.Ordinal) ? 16 : 24) + cls[cls.Length-1]-'0';
        }

        /// <summary>Record exact endpoint identity or retain an unresolved/ambiguous joint.</summary>
        private static void AddJoint(NativePlacedObject obj, Position offset, Dictionary<Position, List<int>> towers,
            List<NativeWallJoint> joints, ref int exact)
        {
            var point = new Position(obj.Source.X + offset.X, obj.Source.Y + offset.Z);
            towers.TryGetValue(point, out var candidates);
            int count = candidates?.Count ?? 0;
            int? id = count == 1 ? (int?)candidates[0] : null;
            if (id.HasValue) exact++;
            joints.Add(new NativeWallJoint(obj.Source.Id, point, id, count));
        }

        /// <summary>Classify known source roles without collapsing variants or assigning owners.</summary>
        public static NativeObjectRole Classify(string className, out ClassicUnitClass? unit, out ClassicStructureKind? structure)
        {
            unit = null; structure = null;
            string cls = (className ?? "").ToLowerInvariant();
            if (TryWallOffsets(cls, out _, out _))
            {
                bool gate = cls.StartsWith("ggate", StringComparison.Ordinal) || cls.StartsWith("rwalll", StringComparison.Ordinal);
                structure = gate ? ClassicStructureKind.Gate : ClassicStructureKind.Wall;
                return gate ? NativeObjectRole.Gate : NativeObjectRole.Wall;
            }
            switch (cls)
            {
                case "gtower01": case "gtower02": case "rtower01": case "rtower02":
                    structure = ClassicStructureKind.Tower; return NativeObjectRole.Tower;
                case "gtownhall": case "rtownhall": case "gvillage": case "rvillage": case "goutpost": case "routpost":
                    structure = ClassicStructureKind.SettlementCenter; return NativeObjectRole.Center;
                case "gbarracks": case "rbarracks": structure = ClassicStructureKind.Barracks; return NativeObjectRole.Service;
                case "gblacksmith": case "rblacksmith": structure = ClassicStructureKind.Blacksmith; return NativeObjectRole.Service;
                case "gtavern": case "rtavern": case "rtavern2": structure = ClassicStructureKind.Tavern; return NativeObjectRole.Service;
                case "garena1": case "garena2": case "rarena": structure = ClassicStructureKind.Arena; return NativeObjectRole.Service;
                case "gdruidhouse": case "rtemple": structure = ClassicStructureKind.Religion; return NativeObjectRole.Service;
                case "gshipyard1": case "gshipyard2": case "gshipyard3": case "gshipyard4":
                case "rshipyard1": case "rshipyard2": case "rshipyard3": case "rshipyard4":
                    structure = ClassicStructureKind.Shipyard; return NativeObjectRole.Port;
                case "ghouse1": case "ghouse2": case "ghouse3": case "ghouse4": case "ghouse5": case "ghouse6":
                case "rhouse03": case "rhouse05": case "rhouse06": return NativeObjectRole.House;
                case "ttent": return NativeObjectRole.Camp;
                case "teleport_1": case "teleport_2": return NativeObjectRole.Cave;
                case "ruins1": return NativeObjectRole.Ruin;
                case "stonehenge1": case "stonehenge2": return NativeObjectRole.Stonehenge;
                case "wolf": case "deer": case "crow": case "eagle": case "fish": return NativeObjectRole.Wildlife;
                case "impassable": return NativeObjectRole.Obstacle;
                case "witch hut": case "defitemholder": case "chest": return NativeObjectRole.ItemHolder;
                case "advarea": return NativeObjectRole.Area;
                case "rarch": return NativeObjectRole.Landmark;
                case "swamp": case "swamp1": case "swamp2": case "sanctuary": return NativeObjectRole.Decoration;
                case "trader": unit = ClassicUnitClass.Wagon; return NativeObjectRole.Unit;
                case "ghero01": case "ghero02": case "ghero03": case "gherowoman":
                case "rhero6": case "rhero08": case "rhero09": case "rhero10": case "rhero11":
                case "nhero02": case "keltill": case "larax":
                    unit = ClassicUnitClass.Hero; return NativeObjectRole.Unit;
                case "gvillager": case "gwvillager": case "rvillager": case "rwvillager":
                    unit = ClassicUnitClass.Peasant; return NativeObjectRole.Unit;
                case "wolfunit": unit = ClassicUnitClass.Wolf; return NativeObjectRole.Unit;
                case "crops1": case "crops2": case "cropsfield": case "field3": case "field4":
                case "well1": case "well2": case "boulder": case "deadtree": case "oakstump": case "stonepile":
                case "treetrunk": case "sculltree": case "tent01": case "tent02": case "tent03":
                case "teleportrocks_3": case "teleportrocks_4": case "teleportrocks_5":
                case "cliffdirt": case "cliffs1": case "cliffs2": case "cliffs3": case "cliffs7":
                case "waterrocks01": case "waterrocks02": case "waterrocks03": case "waterrocks04":
                case "boat_wreck": case "ship_wreck": case "ship_wreck2": case "ruin_door01": case "ruin_door02":
                case "dolmen1": case "dolmen2": case "dolmen3": case "dolmen4": case "kolona1": case "kolona2":
                case "fountain": case "statue1": case "tombstone": case "lionthrone":
                case "grobj01": case "grobj02": case "sed2": case "ruins": return NativeObjectRole.Decoration;
            }
            if (Enum.TryParse<ClassicUnitClass>(className, true, out var known) &&
                known != ClassicUnitClass.Legacy && Enum.IsDefined(typeof(ClassicUnitClass), known) &&
                string.Equals(known.ToString(), className, StringComparison.OrdinalIgnoreCase))
            { unit = known; return NativeObjectRole.Unit; }
            return NativeObjectRole.Unknown;
        }

        /// <summary>Read source type-7 connection offsets, including asymmetric original coordinates.</summary>
        public static bool TryWallOffsets(string className, out Position first, out Position second)
        {
            switch ((className ?? "").ToLowerInvariant())
            {
                case "ggate0": first = new Position(110, 220); second = new Position(-110, -220); return true;
                case "ggate1": first = new Position(220, 110); second = new Position(-220, -110); return true;
                case "ggate2": first = new Position(220, -110); second = new Position(-220, 110); return true;
                case "ggate3": first = new Position(110, -220); second = new Position(-110, 220); return true;
                case "ggate4": first = new Position(-110, -220); second = new Position(110, 220); return true;
                case "ggate5": first = new Position(-220, -110); second = new Position(220, 110); return true;
                case "ggate6": first = new Position(-220, 110); second = new Position(220, -110); return true;
                case "ggate7": first = new Position(-110, 220); second = new Position(110, -220); return true;
                case "gwalls0": first = new Position(0, 110); second = new Position(0, -110); return true;
                case "gwalls1": first = new Position(110, 110); second = new Position(-110, -110); return true;
                case "gwalls2": first = new Position(110, -1); second = new Position(-110, -1); return true;
                case "gwalls3": first = new Position(110, -110); second = new Position(-110, 110); return true;
                case "gwalls4": first = new Position(0, -110); second = new Position(0, 110); return true;
                case "gwalls5": first = new Position(-110, -110); second = new Position(110, 110); return true;
                case "gwalls6": first = new Position(-110, 8); second = new Position(110, 8); return true;
                case "gwalls7": first = new Position(-110, 110); second = new Position(110, -110); return true;
                case "rwalll00": first = new Position(110, 220); second = new Position(-110, -220); return true;
                case "rwalll01": first = new Position(220, 110); second = new Position(-220, -110); return true;
                case "rwalll02": first = new Position(220, -110); second = new Position(-220, 110); return true;
                case "rwalll03": first = new Position(110, -220); second = new Position(-110, 220); return true;
                case "rwalll04": first = new Position(-110, -220); second = new Position(110, 220); return true;
                case "rwalll05": first = new Position(-220, -110); second = new Position(220, 110); return true;
                case "rwalll06": first = new Position(-220, 110); second = new Position(220, -110); return true;
                case "rwalll07": first = new Position(-110, 220); second = new Position(110, -220); return true;
                case "rwalls0": first = new Position(0, 108); second = new Position(0, -108); return true;
                case "rwalls1": first = new Position(110, 108); second = new Position(-110, -108); return true;
                case "rwalls2": first = new Position(110, -1); second = new Position(-110, -1); return true;
                case "rwalls3": first = new Position(110, -108); second = new Position(-110, 108); return true;
                case "rwalls4": first = new Position(0, -108); second = new Position(0, 108); return true;
                case "rwalls5": first = new Position(-110, -108); second = new Position(110, 108); return true;
                case "rwalls6": first = new Position(-110, 8); second = new Position(110, 8); return true;
                case "rwalls7": first = new Position(-110, 108); second = new Position(110, -108); return true;
                default: first = second = default; return false;
            }
        }
    }
}
