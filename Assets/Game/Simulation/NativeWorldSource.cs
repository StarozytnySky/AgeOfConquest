using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace Aoc.Simulation
{
    /// <summary>Exact source coordinates and IDs; owner codes (including 16) are not faction indices.</summary>
    public sealed class NativeSourceObject
    {
        public int Id { get; }
        public string ClassName { get; }
        public int X { get; }
        public int Y { get; }
        public int? Owner { get; }
        public int? SettlementId { get; }
        public int? DirectionX { get; }
        public int? DirectionY { get; }
        public int? HealthPercent { get; }
        public int? DestinationSettlementId { get; }
        public IReadOnlyDictionary<string, string> Attributes { get; }

        internal NativeSourceObject(int id, string className, int x, int y, int? owner, int? settlementId,
            int? directionX, int? directionY, int? healthPercent, int? destinationSettlementId,
            IReadOnlyDictionary<string, string> attributes)
        {
            Id = id; ClassName = className; X = x; Y = y; Owner = owner; SettlementId = settlementId;
            DirectionX = directionX; DirectionY = directionY; HealthPercent = healthPercent;
            DestinationSettlementId = destinationSettlementId; Attributes = attributes;
        }
    }

    /// <summary>Authored settlement economy and primary class, independent of player-slot assignment.</summary>
    public sealed class NativeSourceSettlement
    {
        public int Id { get; }
        public int? Owner { get; }
        public string PrimaryClass { get; }
        public string Name { get; }
        public int? Population { get; }
        public int? Gold { get; }
        public int? Food { get; }
        public int? MaxPopulation { get; }
        public int? MaxGold { get; }
        public int? MaxFood { get; }
        public IReadOnlyDictionary<string, string> Attributes { get; }

        internal NativeSourceSettlement(int id, int? owner, string primaryClass, string name,
            int? population, int? gold, int? food, int? maxPopulation, int? maxGold, int? maxFood,
            IReadOnlyDictionary<string, string> attributes)
        {
            Id = id; Owner = owner; PrimaryClass = primaryClass; Name = name;
            Population = population; Gold = gold; Food = food;
            MaxPopulation = maxPopulation; MaxGold = maxGold; MaxFood = maxFood; Attributes = attributes;
        }
    }

    /// <summary>Validated immutable input in native coordinates, not a playable Match or a procedural terrain.</summary>
    public sealed class NativeWorldSource
    {
        private readonly Dictionary<NativeGridLayer, NativeMapGrid> grids;
        private readonly byte[] objectXml;
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<NativeSourceObject> Objects { get; }
        public IReadOnlyList<NativeSourceSettlement> Settlements { get; }
        public int SettlementCount => Settlements.Count;

        private NativeWorldSource(int width, int height, Dictionary<NativeGridLayer, NativeMapGrid> grids,
            List<NativeSourceObject> objects, List<NativeSourceSettlement> settlements, byte[] objectXml)
        {
            Width = width; Height = height; this.grids = grids;
            Objects = objects.AsReadOnly(); Settlements = settlements.AsReadOnly();
            this.objectXml = (byte[])objectXml.Clone();
        }

        /// <summary>Read each of the six grids and index original object identity, positions and settlement membership.</summary>
        public static NativeWorldSource Load(int width, int height, Func<string, byte[]> read,
            int expectedObjects, int expectedSettlements)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (expectedObjects < 0 || expectedObjects > 100000 || expectedSettlements < 0 || expectedSettlements > 100000)
                throw new ArgumentOutOfRangeException(nameof(expectedObjects));
            var grids = new Dictionary<NativeGridLayer, NativeMapGrid>();
            foreach (NativeGridLayer layer in Enum.GetValues(typeof(NativeGridLayer)))
                grids.Add(layer, NativeMapGrid.Decode(layer, read(NativeMapGrid.FileName(layer)), width, height));

            byte[] xml = read("map.obj.xml");
            if (xml == null || xml.Length == 0 || xml.Length > 16 * 1024 * 1024)
                throw new InvalidDataException("Invalid native object XML size.");
            using var stream = new MemoryStream(xml, false);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = 16 * 1024 * 1024
            });
            var document = XDocument.Load(reader);
            XElement root = document.Root;
            if (root == null || root.Name != "mapobject") throw new InvalidDataException("Invalid native object root.");
            var settlementIds = new HashSet<int>();
            var settlements = new List<NativeSourceSettlement>(expectedSettlements);
            foreach (XElement settlement in root.Elements("settlement"))
            {
                int id = RequiredInt(settlement, "id");
                if (!settlementIds.Add(id) || id < 0 || settlementIds.Count > expectedSettlements)
                    throw new InvalidDataException("Invalid native settlement identity.");
                settlements.Add(new NativeSourceSettlement(id, OptionalInt(settlement, "player"),
                    (string)settlement.Attribute("classoffirstbuilding") ?? "", (string)settlement.Attribute("name") ?? "",
                    OptionalInt(settlement, "population"), OptionalInt(settlement, "gold"), OptionalInt(settlement, "food"),
                    OptionalInt(settlement, "maxpopulation"), OptionalInt(settlement, "maxgold"), OptionalInt(settlement, "maxfood"),
                    CopyAttributes(settlement)));
            }
            if (settlementIds.Count != expectedSettlements) throw new InvalidDataException("Native settlement count mismatch.");

            var objects = new List<NativeSourceObject>(expectedObjects);
            var ids = new HashSet<int>();
            foreach (XElement obj in root.Descendants("scriptobj"))
            {
                int id = RequiredInt(obj, "num"), x = RequiredInt(obj, "x"), y = RequiredInt(obj, "y");
                string cls = (string)obj.Attribute("class");
                if (id < 0 || !ids.Add(id) || string.IsNullOrWhiteSpace(cls) || cls.Length > 512 ||
                    x < 0 || x > width || y < 0 || y > height || objects.Count >= expectedObjects)
                    throw new InvalidDataException("Invalid native object record.");
                int? owner = obj.Attribute("player") == null ? (int?)null : RequiredInt(obj, "player");
                int? settlementId = null;
                foreach (XElement parent in obj.Ancestors("settlement"))
                {
                    if (settlementId.HasValue || parent.Parent != root)
                        throw new InvalidDataException("Unsupported native settlement hierarchy.");
                    settlementId = RequiredInt(parent, "id");
                }
                objects.Add(new NativeSourceObject(id, cls, x, y, owner, settlementId,
                    OptionalInt(obj, "dir.x"), OptionalInt(obj, "dir.y"), OptionalInt(obj, "healthperc"),
                    OptionalInt(obj, "destination_set"), CopyAttributes(obj)));
            }
            if (objects.Count != expectedObjects) throw new InvalidDataException("Native object count mismatch.");
            return new NativeWorldSource(width, height, grids, objects, settlements, xml);
        }

        /// <summary>Return a private copy of the complete original XML, including groups and unindexed attributes.</summary>
        public byte[] CopyObjectXml() => (byte[])objectXml.Clone();

        /// <summary>Get one decoded grid; no generated substitution is permitted.</summary>
        public NativeMapGrid Grid(NativeGridLayer layer) => grids[layer];

        /// <summary>Retain all original attributes, including currently unsupported flags, inventory and script data.</summary>
        private static IReadOnlyDictionary<string, string> CopyAttributes(XElement element)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var attribute in element.Attributes())
                result.Add(attribute.Name.ToString(), attribute.Value);
            return new ReadOnlyDictionary<string, string>(result);
        }

        /// <summary>Read an optional raw integer without assigning a missing value.</summary>
        private static int? OptionalInt(XElement element, string name) =>
            element.Attribute(name) == null ? (int?)null : RequiredInt(element, name);

        /// <summary>Parse a required integer XML attribute without culture-dependent interpretation.</summary>
        private static int RequiredInt(XElement element, string name)
        {
            if (!int.TryParse((string)element.Attribute(name), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Missing or invalid native attribute: " + name);
            return value;
        }
    }
}
