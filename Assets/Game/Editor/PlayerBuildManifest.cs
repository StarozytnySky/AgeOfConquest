using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Writes the local player launcher's versioned manifest after a successful Windows build.</summary>
    internal static class PlayerBuildManifest
    {
        public const string FileName = "aoc-build.json";

        [Serializable]
        private sealed class Entry
        {
            public string path;
            public long size;
            public string sha256;
        }

        [Serializable]
        private sealed class Manifest
        {
            public int schemaVersion = 1;
            public string version;
            public string platform = "win-x64";
            public Entry[] files;
        }

        /// <summary>Read the canonical repository version for both the player and its manifest.</summary>
        public static string ReadVersion()
        {
            string version = File.ReadAllText("VERSION").Trim();
            if (!Version.TryParse(version, out _)) throw new InvalidDataException("Invalid VERSION file.");
            return version;
        }

        /// <summary>Hash each regular output file, including the executable and native libraries.</summary>
        public static void Write(string directory, string version)
        {
            string root = Path.GetFullPath(directory);
            string target = Path.Combine(root, FileName);
            string temporary = target + ".tmp";
            var manifest = new Manifest
            {
                version = version,
                files = Directory.EnumerateFiles(root, "*", new EnumerationOptions
                    { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint })
                    .Where(path => path != target && path != temporary && !IsDebugOutput(root, path))
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => CreateEntry(root, path)).ToArray()
            };
            File.WriteAllText(temporary, JsonUtility.ToJson(manifest, true));
            if (File.Exists(target)) File.Delete(target);
            File.Move(temporary, target);
        }

        /// <summary>Exclude Unity's explicitly non-distributable debug and backup output directories.</summary>
        private static bool IsDebugOutput(string root, string path)
        {
            string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            string topLevel = relative.Split('/')[0];
            return topLevel.EndsWith("_BurstDebugInformation_DoNotShip", StringComparison.OrdinalIgnoreCase) ||
                   topLevel.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Compute a portable relative path, byte length and SHA-256 digest.</summary>
        private static Entry CreateEntry(string root, string path)
        {
            using var stream = File.OpenRead(path);
            using var hash = SHA256.Create();
            return new Entry { path = Path.GetRelativePath(root, path).Replace('\\', '/'), size = stream.Length,
                sha256 = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant() };
        }
    }
}
