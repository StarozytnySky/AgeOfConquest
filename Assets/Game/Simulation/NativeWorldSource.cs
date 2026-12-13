using System;
using System.Collections.Generic;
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

        internal NativeSourceObject(int id, string className, int x, int y, int? owner, int? settlementId)
        {
            Id = id; ClassName = className; X = x; Y = y; Owner = owner; SettlementId = settlementId;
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
        public int SettlementCount { get; }

        private NativeWorldSource(int width, int height, Dictionary<NativeGridLayer, NativeMapGrid> grids,
            List<NativeSourceObject> objects, int settlementCount, byte[] objectXml)
        {
            Width = width; Height = height; this.grids = grids;
            Objects = objects.AsReadOnly(); SettlementCount = settlementCount;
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
            foreach (XElement settlement in root.Elements("settlement"))
            {
                int id = RequiredInt(settlement, "id");
                if (!settlementIds.Add(id) || id < 0 || settlementIds.Count > expectedSettlements)
                    throw new InvalidDataException("Invalid native settlement identity.");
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
                objects.Add(new NativeSourceObject(id, cls, x, y, owner, settlementId));
            }
            if (objects.Count != expectedObjects) throw new InvalidDataException("Native object count mismatch.");
            return new NativeWorldSource(width, height, grids, objects, settlementIds.Count, xml);
        }

        /// <summary>Return a private copy of the complete original XML, including groups and unindexed attributes.</summary>
        public byte[] CopyObjectXml() => (byte[])objectXml.Clone();

        /// <summary>Get one decoded grid; no generated substitution is permitted.</summary>
        public NativeMapGrid Grid(NativeGridLayer layer) => grids[layer];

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
