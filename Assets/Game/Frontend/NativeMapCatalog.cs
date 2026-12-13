using System;
using System.Collections.Generic;
using System.IO;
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
        }

        [Serializable]
        internal sealed class Map
        {
            public string id, file, name, description, season, previewSha256;
            public int width, height, objectCount, settlementCount, humanSlots, aiSlots;
            public bool playable;
            public Player[] players;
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
