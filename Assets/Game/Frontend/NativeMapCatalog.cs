using System;
using System.Collections.Generic;
using System.IO;
using Aoc.Simulation;
using System.Security.Cryptography;
using UnityEngine;

namespace Aoc.Frontend
{
    /// <summary>Local native-map catalog for browsing only. Never starts a generated substitute.</summary>
    internal static class NativeMapCatalog
    {
        private const int MaxCatalogBytes = 4 * 1024 * 1024;
        private const int MaxPreviewBytes = 1024 * 1024;
        private const int PreviewSize = 320;

        [Serializable]
        internal sealed class Catalog
        {
            public int schema;
            public Map[] maps;
            [NonSerialized] internal string[] warnings;
        }

        [Serializable]
        internal sealed class Map
        {
            public string id, file, name, description, season, previewSha256;
            public int width, height, objectCount, settlementCount, humanSlots, aiSlots;
            public bool playable;
            public Player[] players;
            [NonSerialized] internal AuthoredMapRecipe authored;
            public Payload[] files;
        }

        [Serializable]
        internal sealed class Payload
        {
            public string name, sha256;
            public int bytes;
        }

        [Serializable]
        internal sealed class Player
        {
            public int id, x, y;
            public string name, race, control;
        }

        /// <summary>Match the local-art root used by the prototype without introducing an asset dependency.</summary>
        private static string Root => Path.Combine(Application.isEditor
            ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "LocalClassicArt")
            : Path.Combine(Application.persistentDataPath, "LocalClassicArt"), "maps");

        /// <summary>Load a bounded, validated catalog; an unsupported catalog never enables play.</summary>
        internal static Catalog Load()
        {
            var maps=new List<Map>();
            var warnings=new List<string>();
            var ids=new HashSet<string>(StringComparer.Ordinal);
            // The existing local catalog remains optional and does not control admission of project-owned maps.
            try
            {
                foreach(var map in LoadNative().maps) { maps.Add(map); ids.Add(map.id); }
            }
            catch(Exception ex) { warnings.Add("Local native catalog unavailable: "+ex.Message); }

            var bundled=Resources.LoadAll<TextAsset>("AocCustomMaps");
            Array.Sort(bundled,(a,b)=>string.CompareOrdinal(a.name,b.name));
            foreach(var asset in bundled) AddAuthored(asset.text,asset.name);
            string userFolder=Application.isEditor
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath),"CustomMaps")
                : Path.Combine(Application.persistentDataPath,"CustomMaps");
            try
            {
                if(Directory.Exists(userFolder))
                {
                    var filenames=Directory.GetFiles(userFolder,"*.json",SearchOption.TopDirectoryOnly);
                    Array.Sort(filenames,StringComparer.Ordinal);
                    foreach(var path in filenames)
                    {
                        if(maps.Count>=256) { warnings.Add("Custom map catalog capacity reached."); break; }
                        try { AddAuthored(System.Text.Encoding.UTF8.GetString(ReadBounded(path,64*1024)),Path.GetFileName(path)); }
                        catch(Exception ex) { warnings.Add(Path.GetFileName(path)+": "+ex.Message); }
                    }
                }
            }
            catch(Exception ex) { warnings.Add("Custom map folder unavailable: "+ex.Message); }
            if(maps.Count==0) throw new InvalidDataException("No valid authored map is available. "+string.Join(" | ",warnings));
            return new Catalog { schema=1,maps=maps.ToArray(),warnings=warnings.ToArray() };

            void AddAuthored(string json,string label)
            {
                try
                {
                    if(maps.Count>=256) throw new InvalidDataException("Map catalog capacity reached.");
                    if(json==null || json.Length>64*1024) throw new InvalidDataException("Authored map JSON exceeds size limit.");
                    var recipe=new AuthoredMapRecipe(JsonUtility.FromJson<AuthoredMapDefinition>(json));
                    string id="aoc-"+recipe.Id;
                    if(ids.Contains(id)) throw new InvalidDataException("Duplicate authored map ID: "+recipe.Id);
                    var metadata=recipe.CreateScenario();
                    var players=new Player[16];
                    foreach(var p in metadata.Players)
                        players[p.Id]=new Player { id=p.Id,name=p.Name,race=p.Race,control=p.Control,x=p.X,y=p.Y };
                    maps.Add(new Map { id=id,file="AOC",name=recipe.Name,description=recipe.Description,
                        season=recipe.Season,width=recipe.Size,height=recipe.Size,objectCount=recipe.ObjectCount,
                        settlementCount=recipe.SettlementCount,humanSlots=recipe.PlayerCount,aiSlots=recipe.PlayerCount,
                        players=players,authored=recipe });
                    ids.Add(id);
                }
                catch(Exception ex) { warnings.Add(label+": "+ex.Message); }
            }
        }

        private static Catalog LoadNative()
        {
            string path = Path.Combine(Root, "catalog.json");
            var catalog = JsonUtility.FromJson<Catalog>(System.Text.Encoding.UTF8.GetString(ReadBounded(path, MaxCatalogBytes)));
            if (catalog == null || catalog.schema != 1 || catalog.maps == null ||
                catalog.maps.Length == 0 || catalog.maps.Length > 256)
                throw new InvalidDataException("Unsupported native map catalog.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Map map in catalog.maps)
            {
                if (map == null || !Hex(map.id, 24) || !ids.Add(map.id) || !Hex(map.previewSha256, 64) ||
                    string.IsNullOrWhiteSpace(map.name) || map.name.Length > 512 ||
                    map.description == null || map.description.Length > 16384 ||
                    map.width <= 0 || map.width > 65536 || map.height <= 0 || map.height > 65536 ||
                    map.objectCount < 0 || map.settlementCount < 0 ||
                    map.humanSlots < 0 || map.humanSlots > 8 || map.aiSlots < 0 || map.aiSlots > map.humanSlots ||
                    map.playable || map.players == null || map.players.Length != 16)
                    throw new InvalidDataException("Invalid native map entry.");
                var playerIds = new HashSet<int>();
                int humans = 0, ai = 0;
                foreach (Player player in map.players)
                {
                    if (player == null || player.id < 0 || player.id > 15 || !playerIds.Add(player.id))
                        throw new InvalidDataException("Invalid native player entry.");
                    if (player.id < 8 && (player.control == "Both" || player.control == "Human"))
                    {
                        humans++;
                        if (player.control == "Both") ai++;
                    }
                }
                if (humans != map.humanSlots || ai != map.aiSlots)
                    throw new InvalidDataException("Native player slot counts do not match.");
            }
            return catalog;
        }

        /// <summary>Check a fixed-length lower-case hexadecimal identifier or digest.</summary>
        private static bool Hex(string value, int length)
        {
            if (value == null || value.Length != length) return false;
            foreach (char c in value)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return false;
            return true;
        }

        /// <summary>Read a local file with an explicit size limit.</summary>
        private static byte[] ReadBounded(string path, int maximum)
        {
            using var stream = File.OpenRead(path);
            if (stream.Length <= 0 || stream.Length > maximum)
                throw new InvalidDataException("Local map file exceeds its size budget.");
            var bytes = new byte[(int)stream.Length];
            int offset = 0;
            while (offset < bytes.Length)
            {
                int count = stream.Read(bytes, offset, bytes.Length - offset);
                if (count == 0) throw new EndOfStreamException();
                offset += count;
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Local map file changed during read.");
            return bytes;
        }

        /// <summary>Read an original payload with an exact inventory entry, size and digest.</summary>
        private static byte[] LoadPayload(Map map, string name)
        {
            if (map == null || !Hex(map.id, 24) || map.files == null)
                throw new InvalidDataException("Missing native payload inventory.");
            Payload found = null;
            foreach (Payload entry in map.files)
            {
                if (entry == null || entry.name != name) continue;
                if (found != null) throw new InvalidDataException("Duplicate native payload.");
                found = entry;
            }
            if (found == null || !Hex(found.sha256, 64) || found.bytes <= 0 || found.bytes > 64 * 1024 * 1024)
                throw new InvalidDataException("Invalid native payload entry: " + name);
            byte[] raw = ReadBounded(Path.Combine(Root, map.id, name), found.bytes);
            using var sha = SHA256.Create();
            string digest = BitConverter.ToString(sha.ComputeHash(raw)).Replace("-", "").ToLowerInvariant();
            if (raw.Length != found.bytes || digest != found.sha256)
                throw new InvalidDataException("Native payload checksum or size mismatch: " + name);
            return raw;
        }

        /// <summary>Load all six grids and the native object index from verified local payloads.</summary>
        internal static NativeWorldSource LoadWorldSource(Map map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (map.authored!=null) return map.authored.CreateWorld();
            return NativeWorldSource.Load(map.width, map.height, name => LoadPayload(map, name),
                map.objectCount, map.settlementCount);
        }

        /// <summary>Check all original scenario/player payloads against the displayed catalog before assembling.</summary>
        internal static NativeScenarioMetadata LoadScenario(Map map)
        {
            var scenario = map.authored!=null ? map.authored.CreateScenario() : NativeScenarioMetadata.Load(map.width, map.height, name => LoadPayload(map, name));
            foreach (var declared in map.players)
            {
                var verified = scenario.Players[declared.id];
                if (verified.Name != declared.name || verified.Race != declared.race || verified.Control != declared.control ||
                    verified.X != declared.x || verified.Y != declared.y)
                    throw new InvalidDataException("Native player metadata does not match the catalog.");
            }
            if (!scenario.GameProperties.TryGetValue("season", out string season) || season != map.season)
                throw new InvalidDataException("Native season does not match the catalog.");
            return scenario;
        }

        /// <summary>Admit only the explicit two-player Riverside policy to the development preview.</summary>
        internal static NativeMatchPlan RiversideDevelopmentPlan(Map map,NativeWorldAssembly assembly,NativeScenarioMetadata scenario)
        {
            if (!string.Equals(map.file,"Riverside.bfhp",StringComparison.OrdinalIgnoreCase) ||
                map.width!=8192 || map.height!=8192 || map.humanSlots!=2 || map.aiSlots!=2 || map.season!="spring" ||
                scenario.Players[0].Race!="Roman" || scenario.Players[1].Race!="Gaul" ||
                !scenario.Players[0].AiCapable || !scenario.Players[1].AiCapable ||
                !scenario.GameProperties.TryGetValue("victory_condition",out string victory) || victory!="1 Elimination") return null;
            try { return NativeMatchPlan.CreateRiversidePreview(assembly,scenario); }
            catch (ArgumentException) { return null; }
        }

        /// <summary>Admit a separately labeled preview only after the common source review succeeds.</summary>
        internal static NativeMatchPlan ReviewedDevelopmentPlan(Map map,NativeWorldAssembly assembly,NativeMatchPlan reviewed)
        {
            if (map == null || reviewed == null || reviewed.Assembly != assembly ||
                map.width != assembly.Source.Width || map.height != assembly.Source.Height ||
                map.humanSlots != reviewed.Options.PlayerCount-reviewed.ComputerOnlyPreviewCount ||
                map.aiSlots != reviewed.Options.PlayerCount-reviewed.ComputerOnlyPreviewCount-reviewed.HumanOnlyPreviewCount ||
                !NativeMatchPlan.TryReadSeason(map.season,out var season) || season!=reviewed.Season) return null;
            return map.authored!=null ? map.authored.PreparePlan(reviewed) : reviewed;
        }

        [Serializable]
        private sealed class AccessCandidatePack
        {
            public int schema;
            public AccessCandidateMap[] maps;
        }

        [Serializable]
        private sealed class AccessCandidateMap
        {
            public string mapId, season, passSha256, terrainSha256, objectSha256;
            public int width, height;
            public AccessCandidateEntry[] entries;
        }

        [Serializable]
        private sealed class AccessCandidateEntry
        {
            public int sourceId;
            public string className;
            public int[] points;
        }

        /// <summary>Load the optional provisional access experiment only for a matching verified map.</summary>
        internal static NativeMatchPlan LoadExperimentalAccessPlan(Map map,NativeMatchPlan baseline) =>
            LoadExperimentalPointPlan(map,baseline,false);

        /// <summary>Load the separately opt-in water and port candidate pack with matching source hashes.</summary>
        internal static NativeMatchPlan LoadExperimentalWaterPlan(Map map,NativeMatchPlan baseline) =>
            LoadExperimentalPointPlan(map,baseline,true);

        /// <summary>Verify the same source identity and digest contract for both coordinate packs.</summary>
        private static NativeMatchPlan LoadExperimentalPointPlan(Map map,NativeMatchPlan baseline,bool water)
        {
            string path=Path.Combine(Path.GetDirectoryName(Root),water?"native-water-candidates.json":"native-access-candidates.json");
            if (!File.Exists(path)) return null;
            var pack=JsonUtility.FromJson<AccessCandidatePack>(System.Text.Encoding.UTF8.GetString(ReadBounded(path,4*1024*1024)));
            if (pack==null || pack.schema!=1 || pack.maps==null || pack.maps.Length>256)
                throw new InvalidDataException("Invalid access candidate pack.");
            AccessCandidateMap selected=null;
            foreach (var entry in pack.maps)
            {
                if (entry==null || entry.mapId!=map.id) continue;
                if (selected!=null) throw new InvalidDataException("Duplicate access candidate map.");
                selected=entry;
            }
            if (selected==null || selected.width!=map.width || selected.height!=map.height || selected.season!=map.season ||
                selected.entries==null || selected.entries.Length>10000)
                throw new InvalidDataException("Access candidate map identity does not match.");
            bool pass=false, terrain=false, objects=false;
            foreach (var payload in map.files)
            {
                if (payload==null) continue;
                if (payload.name=="Terrain.pass.grid") pass=Hex(selected.passSha256,64) && payload.sha256==selected.passSha256;
                if (payload.name=="Terrain.terrain.grid") terrain=Hex(selected.terrainSha256,64) && payload.sha256==selected.terrainSha256;
                if (payload.name=="map.obj.xml") objects=Hex(selected.objectSha256,64) && payload.sha256==selected.objectSha256;
            }
            if (!pass || !terrain || !objects) throw new InvalidDataException("Access candidate source digests do not match.");
            var points=new Dictionary<int,int[]>();
            foreach (var entry in selected.entries)
            {
                if (entry==null || points.ContainsKey(entry.sourceId) ||
                    !baseline.Assembly.TryGetObject(entry.sourceId,out var obj) ||
                    !string.Equals(entry.className,obj.Source.ClassName,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Access candidate does not match an authored object.");
                points.Add(entry.sourceId,entry.points);
            }
            return water ? baseline.WithExperimentalWaterPorts(points) : baseline.WithExperimentalAccessPoints(points);
        }

        [Serializable]
        private sealed class GateCandidatePack
        {
            public int schema;
            public GateCandidateMap[] maps;
        }

        [Serializable]
        private sealed class GateCandidateMap
        {
            public string mapId, passSha256, objectSha256;
            public int width, height;
            public GateCandidatePanel[] panels;
        }

        [Serializable]
        private sealed class GateCandidatePanel
        {
            public int sourceId;
            public string className;
            public int[] cells;
        }

        /// <summary>Load an optional local experiment matching the source map identity and every gate.</summary>
        internal static NativeMatchPlan LoadExperimentalGatePlan(Map map,NativeMatchPlan baseline)
        {
            string path=Path.Combine(Path.GetDirectoryName(Root),"native-gate-candidates.json");
            if (!File.Exists(path)) return null;
            var pack=JsonUtility.FromJson<GateCandidatePack>(System.Text.Encoding.UTF8.GetString(ReadBounded(path,1024*1024)));
            if (pack==null || pack.schema!=1 || pack.maps==null || pack.maps.Length>256)
                throw new InvalidDataException("Invalid gate candidate pack.");
            GateCandidateMap selected=null;
            foreach (var entry in pack.maps)
            {
                if (entry==null || entry.mapId!=map.id) continue;
                if (selected!=null) throw new InvalidDataException("Duplicate gate candidate map.");
                selected=entry;
            }
            if (selected==null || selected.width!=map.width || selected.height!=map.height ||
                selected.panels==null || selected.panels.Length>10000)
                throw new InvalidDataException("Gate candidate map identity or dimensions do not match.");
            bool passMatches=false, objectsMatch=false;
            foreach (var payload in map.files)
            {
                if (payload==null) continue;
                if (payload.name=="Terrain.pass.grid") passMatches=Hex(selected.passSha256,64) && payload.sha256==selected.passSha256;
                if (payload.name=="map.obj.xml") objectsMatch=Hex(selected.objectSha256,64) && payload.sha256==selected.objectSha256;
            }
            if (!passMatches || !objectsMatch) throw new InvalidDataException("Gate candidate source payload digests do not match.");
            var panels=new Dictionary<int,int[]>();
            foreach (var entry in selected.panels)
            {
                if (entry==null || panels.ContainsKey(entry.sourceId) ||
                    !baseline.Assembly.TryGetObject(entry.sourceId,out var obj) ||
                    obj.Role!=NativeObjectRole.Gate ||
                    !string.Equals(entry.className,obj.Source.ClassName,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Gate candidate does not match an authored gate.");
                panels.Add(entry.sourceId,entry.cells);
            }
            return baseline.WithExperimentalGatePanels(panels);
        }

        [Serializable]
        private sealed class FootprintPack
        {
            public int schema;
            public FootprintEntry[] entries;
        }

        [Serializable]
        private sealed class FootprintEntry
        {
            public string className, sha256, data;
        }

        /// <summary>Load the optional locally exported masks and compare projected bits to the original map.
        /// Green means overlap, orange means absent; this diagnostic never modifies navigation.</summary>
        internal static Texture2D LoadFortificationPreview(NativeWorldAssembly assembly,out string summary)
        {
            string path=Path.Combine(Path.GetDirectoryName(Root),"native-footprints.json");
            var pack=JsonUtility.FromJson<FootprintPack>(System.Text.Encoding.UTF8.GetString(ReadBounded(path,512*1024)));
            if (pack==null || pack.schema!=1 || pack.entries==null || pack.entries.Length!=36)
                throw new InvalidDataException("Invalid local fortification mask pack.");
            var masks=new Dictionary<string,NativeMapGrid>(StringComparer.OrdinalIgnoreCase);
            using var sha=SHA256.Create();
            foreach (var entry in pack.entries)
            {
                if (entry==null || string.IsNullOrWhiteSpace(entry.className) || entry.className.Length>64 ||
                    !Hex(entry.sha256,64) || entry.data==null || entry.data.Length>4096 ||
                    masks.ContainsKey(entry.className))
                    throw new InvalidDataException("Invalid fortification mask entry.");
                byte[] raw=Convert.FromBase64String(entry.data);
                string digest=BitConverter.ToString(sha.ComputeHash(raw)).Replace("-","").ToLowerInvariant();
                if (digest!=entry.sha256) throw new InvalidDataException("Fortification mask checksum mismatch.");
                masks.Add(entry.className,NativeMapGrid.Decode(NativeGridLayer.Pass,raw,2048,2048));
            }
            int width=Math.Max(1,PreviewSize*assembly.Source.Width/Math.Max(assembly.Source.Width,assembly.Source.Height));
            int height=Math.Max(1,PreviewSize*assembly.Source.Height/Math.Max(assembly.Source.Width,assembly.Source.Height));
            var pixels=new Color32[width*height];
            var pass=assembly.Source.Grid(NativeGridLayer.Pass);
            int columns=pass.Columns, rows=pass.Rows;
            for (int y=0;y<height;y++)
            for (int x=0;x<width;x++)
                pixels[y*width+x]=pass.Sample(x*columns/width,rows-1-y*rows/height)!=0
                    ? new Color32(90,83,82,255) : new Color32(32,42,45,255);
            var markers=new byte[pixels.Length];
            int objects=0, matched=0, compared=0, missingClasses=0;
            foreach (var obj in assembly.Objects)
            {
                if (obj.Role!=NativeObjectRole.Wall && obj.Role!=NativeObjectRole.Gate && obj.Role!=NativeObjectRole.Tower) continue;
                if (!masks.TryGetValue(obj.Source.ClassName,out var mask)) { missingClasses++; continue; }
                objects++;
                foreach (int cell in assembly.ProjectFortificationMaskCandidate(obj.Source.Id,mask))
                {
                    int x=cell%columns,z=cell/columns;
                    bool overlap=pass.Sample(x,rows-1-z)!=0;
                    compared++; if (overlap) matched++;
                    int pixel=(z*height/rows)*width+x*width/columns;
                    byte marker=(byte)(overlap?1:2);
                    if (marker>markers[pixel]) markers[pixel]=marker;
                }
            }
            for (int i=0;i<pixels.Length;i++)
                if (markers[i]!=0) pixels[i]=markers[i]==1 ? new Color32(77,202,135,255) : new Color32(247,153,75,255);
            summary=$"Fortification candidates: {objects} objects; {matched}/{compared} mask samples overlap; {missingClasses} objects without a mask. Not collision ownership.";
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                texture.name="Native fortification mask candidate";
                texture.filterMode=FilterMode.Point; texture.wrapMode=TextureWrapMode.Clamp;
                texture.SetPixels32(pixels); texture.Apply(false,true);
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }
        }

        /// <summary>Draw actual authored positions and wall connections over diagnostic source terrain.</summary>
        internal static Texture2D LoadAssemblyPreview(NativeWorldAssembly assembly, NavigationGrid navigation = null, bool fineLand = false)
        {
            int width = Math.Max(1, PreviewSize * assembly.Source.Width / Math.Max(assembly.Source.Width, assembly.Source.Height));
            int height = Math.Max(1, PreviewSize * assembly.Source.Height / Math.Max(assembly.Source.Width, assembly.Source.Height));
            var pixels = new Color32[width * height];
            var terrain = assembly.Source.Grid(NativeGridLayer.Terrain);
            var light = assembly.Source.Grid(NativeGridLayer.Light);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int sx = x * assembly.Source.Width / width, sy = y * assembly.Source.Height / height;
                var color = TerrainColor(terrain.SampleAt(sx, sy));
                if (navigation != null || fineLand)
                {
                    bool blocked;
                    if (fineLand) blocked = assembly.IsRuntimeLandBlocked(sx, sy);
                    else
                    {
                        int cellX = sx * navigation.WidthCells / assembly.Source.Width;
                        int cellZ = navigation.DepthCells - 1 - sy * navigation.DepthCells / assembly.Source.Height;
                        blocked = navigation.IsBlocked(cellX, cellZ);
                    }
                    color = blocked ? new Color32(100, 54, 45, 255) : new Color32(66, 116, 77, 255);
                }
                else
                {
                    // Visual contrast only; the engine's original light response is still unknown.
                    int factor = 144 + light.SampleAt(sx, sy) / 2;
                    color = new Color32((byte)(color.r * factor / 272), (byte)(color.g * factor / 272),
                        (byte)(color.b * factor / 272), 255);
                }
                pixels[(height - 1 - y) * width + x] = color;
            }

            // Preserve source-space geometry, including the unresolved ends. Never snap to a nearby tower.
            foreach (var obj in assembly.Objects)
            {
                var source = obj.Source;
                if (NativeWorldAssembly.TryWallOffsets(source.ClassName, out Position a, out Position b))
                {
                    DrawLine(source.X + a.X, source.Y + a.Z, source.X + b.X, source.Y + b.Z,
                        obj.Role == NativeObjectRole.Gate ? new Color32(245, 180, 77, 255) : new Color32(213, 203, 180, 255));
                    continue;
                }
                Color32 marker;
                int radius = 0;
                switch (obj.Role)
                {
                    case NativeObjectRole.Center: marker = new Color32(255, 236, 150, 255); radius = 2; break;
                    case NativeObjectRole.Tower: marker = new Color32(229, 222, 207, 255); radius = 1; break;
                    case NativeObjectRole.Service: case NativeObjectRole.House: case NativeObjectRole.Port:
                        marker = new Color32(205, 164, 112, 255); break;
                    case NativeObjectRole.Camp: case NativeObjectRole.Cave: case NativeObjectRole.Ruin: case NativeObjectRole.Stonehenge:
                    case NativeObjectRole.ItemHolder: case NativeObjectRole.Landmark:
                        marker = new Color32(179, 150, 220, 255); radius = 1; break;
                    case NativeObjectRole.Unit: marker = new Color32(105, 207, 235, 255); break;
                    case NativeObjectRole.Unknown: marker = new Color32(245, 92, 178, 255); break;
                    default: continue; // Other roles remain in the assembly, not necessarily visible at map overview scale.
                }
                int px = PixelX(source.X), py = PixelY(source.Y);
                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++) Put(px + dx, py + dy, marker);
            }
            foreach (var joint in assembly.WallJoints)
                if (!joint.TowerId.HasValue)
                    Put(PixelX(joint.NativePoint.X), PixelY(joint.NativePoint.Z), new Color32(255, 83, 91, 255));

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.name = fineLand ? "Native source land mask" : navigation == null ? "Native authored topology" : "Native coarse navigation";
                texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels32(pixels); texture.Apply(false, true);
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }

            int PixelX(int x) => (int)((long)x * (width - 1) / assembly.Source.Width);
            int PixelY(int y) => height - 1 - (int)((long)y * (height - 1) / assembly.Source.Height);
            void Put(int x, int y, Color32 color)
            {
                if ((uint)x < (uint)width && (uint)y < (uint)height) pixels[y * width + x] = color;
            }
            void DrawLine(int x0, int y0, int x1, int y1, Color32 color)
            {
                int x = PixelX(x0), y = PixelY(y0), endX = PixelX(x1), endY = PixelY(y1);
                int dx = Math.Abs(endX - x), sx = x < endX ? 1 : -1;
                int dy = -Math.Abs(endY - y), sy = y < endY ? 1 : -1, err = dx + dy;
                while (true)
                {
                    Put(x, y, color);
                    if (x == endX && y == endY) break;
                    int e = 2 * err;
                    if (e >= dy) { err += dy; x += sx; }
                    if (e <= dx) { err += dx; y += sy; }
                }
            }
        }

        // Representative RGB averages from the original spring terrain VQ textures (not the native minimap algorithm).
        /// <summary>Return a diagnostic terrain color for each original layer ID.</summary>
        private static Color32 TerrainColor(int id)
        {
            return id switch
            {
                0 => new Color32(126,105,64,255),
                1 => new Color32(125,105,65,255),
                2 => new Color32(126,105,64,255),
                3 => new Color32(94,96,48,255),
                4 => new Color32(85,80,42,255),
                5 => new Color32(74,87,27,255),
                6 => new Color32(102,98,73,255),
                7 => new Color32(133,122,79,255),
                8 => new Color32(123,115,86,255),
                9 => new Color32(142,121,72,255),
                10 => new Color32(173,197,205,255),
                11 => new Color32(127,119,84,255),
                12 => new Color32(83,121,97,255),
                13 => new Color32(15,87,78,255),
                14 => new Color32(133,129,94,255),
                _ => new Color32(255,22,255,255)
            };
        }

        /// <summary>Build a bounded source XY preview of one grid; bit polarity and height scale remain unassigned.</summary>
        internal static Texture2D LoadGridPreview(NativeWorldSource source, Map map, NativeGridLayer layer)
        {
            NativeMapGrid grid = source.Grid(layer);
            int width = Math.Max(1, PreviewSize * grid.Width / Math.Max(grid.Width, grid.Height));
            int height = Math.Max(1, PreviewSize * grid.Height / Math.Max(grid.Width, grid.Height));
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int value = grid.Sample(x * grid.Columns / width, y * grid.Rows / height);
                    Color32 color;
                    if (layer == NativeGridLayer.Terrain) color = TerrainColor(value);
                    else if (layer == NativeGridLayer.Pass)
                        color = value == 0 ? new Color32(32,32,32,255) : new Color32(232,232,232,255);
                    else if (layer == NativeGridLayer.Decoration)
                        color = value == 0 ? new Color32(32,32,32,255) : new Color32(190,154,85,255);
                    else
                    {
                        byte shade = (byte)(layer == NativeGridLayer.Transition ? value * 17 : value);
                        color = new Color32(shade,shade,shade,255);
                    }
                    // PNG position diagrams use source Y increasing downwards; Unity pixels increase upwards.
                    pixels[(height - 1 - y) * width + x] = color;
                }
            if (layer == NativeGridLayer.Terrain)
                foreach (Player player in map.players)
                {
                    if (player.id >= 8 || (player.control != "Human" && player.control != "Both") ||
                        player.x < 0 || player.x > grid.Width || player.y < 0 || player.y > grid.Height) continue;
                    int px = Math.Min(width - 1, player.x * width / grid.Width);
                    int py = height - 1 - Math.Min(height - 1, player.y * height / grid.Height);
                    for (int delta = -4; delta <= 4; delta++)
                    {
                        if (px + delta >= 0 && px + delta < width)
                            pixels[py * width + px + delta] = new Color32(255,215,105,255);
                        if (py + delta >= 0 && py + delta < height)
                            pixels[(py + delta) * width + px] = new Color32(255,215,105,255);
                    }
                }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.name = "Native grid: " + layer;
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        /// <summary>Load the schematic position preview only after verifying its checksum and PNG dimensions.</summary>
        internal static Texture2D LoadPreview(Map map)
        {
            if (map == null || !Hex(map.id, 24) || !Hex(map.previewSha256, 64))
                throw new InvalidDataException("Invalid map preview ID.");
            byte[] bytes = ReadBounded(Path.Combine(Root, map.id, "preview.png"), MaxPreviewBytes);
            using var sha = SHA256.Create();
            string digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            if (digest != map.previewSha256 || bytes.Length < 24 ||
                bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                bytes[4] != 13 || bytes[5] != 10 || bytes[6] != 26 || bytes[7] != 10 ||
                bytes[12] != 73 || bytes[13] != 72 || bytes[14] != 68 || bytes[15] != 82 ||
                ReadBigEndian(bytes, 16) != PreviewSize || ReadBigEndian(bytes, 20) != PreviewSize)
                throw new InvalidDataException("Native map preview checksum or dimensions are invalid.");
            var texture = new Texture2D(PreviewSize, PreviewSize, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(bytes, true) || texture.width != PreviewSize || texture.height != PreviewSize)
                    throw new InvalidDataException("Unable to decode native map preview.");
                texture.name = "Native map position preview";
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        /// <summary>Read a PNG network-order header value.</summary>
        private static uint ReadBigEndian(byte[] data, int index) =>
            ((uint)data[index] << 24) | ((uint)data[index + 1] << 16) |
            ((uint)data[index + 2] << 8) | data[index + 3];
    }
}
