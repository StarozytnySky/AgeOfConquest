using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace Aoc.Simulation
{
    /// <summary>Original player declaration, including unparsed relations, color, AI and bonus attributes.</summary>
    public sealed class NativePlayerDeclaration
    {
        public int Id { get; }
        public string Name { get; }
        public string Race { get; }
        public string Control { get; }
        public int X { get; }
        public int Y { get; }
        public IReadOnlyDictionary<string, string> Attributes { get; }
        public bool HumanCapable => Id < 8 && (Control == "Human" || Control == "Both");
        public bool AiCapable => Id < 8 && Control == "Both";

        internal NativePlayerDeclaration(int id, string name, string race, string control, int x, int y,
            IReadOnlyDictionary<string, string> attributes)
        {
            Id = id; Name = name; Race = race; Control = control; X = x; Y = y; Attributes = attributes;
        }
    }

    /// <summary>Verified scenario declarations; player IDs and native object owner codes remain separate domains.</summary>
    public sealed class NativeScenarioMetadata
    {
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<NativePlayerDeclaration> Players { get; }
        public IReadOnlyDictionary<string, string> GameProperties { get; }
        public IReadOnlyDictionary<string, string> MapProperties { get; }
        public IReadOnlyDictionary<string, string> ExplorationProperties { get; }

        private NativeScenarioMetadata(int width,int height,List<NativePlayerDeclaration> players,
            IReadOnlyDictionary<string, string> game, IReadOnlyDictionary<string, string> map,
            IReadOnlyDictionary<string, string> exploration)
        {
            Width=width; Height=height;
            Players = players.AsReadOnly(); GameProperties = game; MapProperties = map; ExplorationProperties = exploration;
        }

        /// <summary>Read all original scenario and player declarations through the caller's verified payload reader.</summary>
        public static NativeScenarioMetadata Load(int width, int height, Func<string, byte[]> read)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (width<=0 || height<=0) throw new ArgumentOutOfRangeException(nameof(width));
            XElement game = ReadXml(read("game.xml"), "game").Element("properties");
            if (game == null || (string)game.Attribute("adventure") != "0")
                throw new InvalidDataException("Expected a strategic scenario.");
            XElement map = ReadXml(read("map.xml"), "map");
            XElement size = map.Element("size");
            if (size == null || Integer(size, "x") != width || Integer(size, "y") != height)
                throw new InvalidDataException("Native scenario dimensions mismatch.");
            var players = new List<NativePlayerDeclaration>(16);
            for (int id = 0; id < 16; id++)
            {
                XElement player = ReadXml(read("player" + id + ".xml"), "playerdata");
                if (Integer(player, "id") != id) throw new InvalidDataException("Native player identity mismatch.");
                int x = Integer(player, "startx"), y = Integer(player, "starty");
                string control = (string)player.Attribute("control") ?? "";
                // Original unused/Computer slots may retain off-map coordinates. Never clamp these.
                if (id < 8 && (control == "Human" || control == "Both") &&
                    ((uint)x > (uint)width || (uint)y > (uint)height))
                    throw new InvalidDataException("Selectable native player start outside map.");
                players.Add(new NativePlayerDeclaration(id, (string)player.Attribute("name") ?? "",
                    (string)player.Attribute("race") ?? "", control,
                    x, y, Attributes(player)));
            }
            return new NativeScenarioMetadata(width,height,players, Attributes(game), Attributes(map), Attributes(map.Element("expl")));
        }

        /// <summary>Read a bounded XML document without entity resolution.</summary>
        private static XElement ReadXml(byte[] bytes, string rootName)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > 1024 * 1024)
                throw new InvalidDataException("Native scenario XML size invalid.");
            using var stream = new MemoryStream(bytes, false);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1024 * 1024
            });
            XElement root = XDocument.Load(reader).Root;
            if (root == null || root.Name != rootName) throw new InvalidDataException("Invalid scenario XML root.");
            return root;
        }

        /// <summary>Copy native attributes into a read-only dictionary without interpreting their values.</summary>
        private static IReadOnlyDictionary<string, string> Attributes(XElement element)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (element != null)
                foreach (var attribute in element.Attributes())
                    result.Add(attribute.Name.ToString(), attribute.Value);
            return new ReadOnlyDictionary<string, string>(result);
        }

        /// <summary>Read one required invariant integer attribute.</summary>
        private static int Integer(XElement element, string name)
        {
            if (!int.TryParse((string)element.Attribute(name), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Invalid native scenario integer: " + name);
            return value;
        }
    }
}
