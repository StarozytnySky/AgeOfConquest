using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace Aoc.PlayerLauncher.Core;

/// <summary>Versioned local build metadata; hashes detect corruption, not authenticity.</summary>
public sealed record BuildManifest(int SchemaVersion, string Version, string Platform, ManifestEntry[] Files);
public sealed record ManifestEntry(string Path, long Size, string Sha256);
public sealed record VerificationResult(bool Success, int CheckedFiles, IReadOnlyList<string> Problems);

/// <summary>Locates and validates an existing Unity Windows x64 player without starting it.</summary>
public sealed class GameInstallation
{
    public const string ExecutableName = "AgeOfConquest.exe";
    public const string ManifestName = "aoc-build.json";
    public string Root { get; }
    public string Executable => Path.Combine(Root, ExecutableName);
    public BuildManifest? Manifest { get; }
    public string Version => Manifest?.Version ?? "Unknown (legacy build)";

    private GameInstallation(string root, BuildManifest? manifest) { Root = root; Manifest = manifest; }

    /// <summary>Check the player layout, architecture and optional manifest metadata.</summary>
    public static GameInstallation Open(string directory)
    {
        string root = Path.GetFullPath(directory);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Game directory does not exist.");
        string executable = Path.Combine(root, ExecutableName);
        if (!File.Exists(executable) || !File.Exists(Path.Combine(root, "UnityPlayer.dll")) ||
            !File.Exists(Path.Combine(root, "AgeOfConquest_Data", "globalgamemanagers")))
            throw new InvalidDataException("Incomplete Unity player. Build or select the Windows game directory.");
        if (!IsWindowsX64(executable)) throw new InvalidDataException("Game executable is not a Windows x64 PE file.");
        string path = Path.Combine(root, ManifestName);
        BuildManifest? manifest = null;
        if (File.Exists(path))
        {
            if (new FileInfo(path).Length > 16 * 1024 * 1024) throw new InvalidDataException("Build manifest is too large.");
            manifest = JsonSerializer.Deserialize<BuildManifest>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            ValidateManifest(root, manifest);
        }
        return new(root, manifest);
    }

    /// <summary>Look in the launcher directory and nearby development/release layouts, without a disk-wide scan.</summary>
    public static string? Discover(string start)
    {
        for (DirectoryInfo? current = new(Path.GetFullPath(start)); current != null; current = current.Parent)
        {
            foreach (string candidate in new[] { current.FullName, Path.Combine(current.FullName, "Game"),
                Path.Combine(current.FullName, "Builds", "Windows") })
                if (File.Exists(Path.Combine(candidate, ExecutableName))) return candidate;
        }
        return null;
    }

    /// <summary>Read only the PE header fields needed to identify an AMD64 PE32+ executable.</summary>
    public static bool IsWindowsX64(string path)
    {
        using var stream = File.OpenRead(path);
        Span<byte> dos = stackalloc byte[64];
        if (stream.Length < dos.Length) return false;
        stream.ReadExactly(dos);
        if (dos[0] != (byte)'M' || dos[1] != (byte)'Z') return false;
        int offset = BinaryPrimitives.ReadInt32LittleEndian(dos[60..]);
        if (offset < 64 || offset > stream.Length - 26) return false;
        stream.Position = offset;
        Span<byte> pe = stackalloc byte[26];
        stream.ReadExactly(pe);
        return BinaryPrimitives.ReadUInt32LittleEndian(pe) == 0x4550 &&
               BinaryPrimitives.ReadUInt16LittleEndian(pe[4..]) == 0x8664 &&
               BinaryPrimitives.ReadUInt16LittleEndian(pe[20..]) >= 2 &&
               BinaryPrimitives.ReadUInt16LittleEndian(pe[24..]) == 0x20b;
    }

    /// <summary>Reject absolute, traversal, ambiguous and reparse-point paths from build metadata.</summary>
    internal static string ResolveFile(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || relative.Contains('\\') || relative.Contains(':') ||
            relative.Any(char.IsControl) || relative.Split('/').Any(p => p is "" or "." or ".." ||
                p.EndsWith('.') || p.EndsWith(' ') || IsReservedWindowsName(p) || p.IndexOfAny(['<','>','"','|','?','*']) >= 0))
            throw new InvalidDataException("Unsafe manifest path: " + relative);
        string current = root;
        foreach (string part in relative.Split('/'))
        {
            current = Path.Combine(current, part);
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Manifest paths may not traverse links: " + relative);
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return current;
    }

    /// <summary>Reject Win32 device names even when they have an extension.</summary>
    private static bool IsReservedWindowsName(string component)
    {
        string name = component.Split('.')[0].TrimEnd().ToUpperInvariant();
        return name is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            (name.Length == 4 && (name.StartsWith("COM", StringComparison.Ordinal) || name.StartsWith("LPT", StringComparison.Ordinal)) &&
             "123456789¹²³".Contains(name[3]));
    }

    /// <summary>Validate the schema and required files before accepting a manifest.</summary>
    private static void ValidateManifest(string root, BuildManifest? manifest)
    {
        if (manifest is null || manifest.SchemaVersion != 1 || manifest.Platform != "win-x64" ||
            string.IsNullOrWhiteSpace(manifest.Version) || manifest.Version.Length > 64 ||
            manifest.Files is null || manifest.Files.Length is 0 or > 100000)
            throw new InvalidDataException("Unsupported or invalid build manifest.");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in manifest.Files)
        {
            if (entry is null || entry.Size < 0 || entry.Sha256?.Length != 64 ||
                !entry.Sha256.All(Uri.IsHexDigit)) throw new InvalidDataException("Invalid manifest entry.");
            ResolveFile(root, entry.Path);
            if (!paths.Add(entry.Path) || entry.Path.Equals(ManifestName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Duplicate or self-referencing manifest entry.");
        }
        if (!paths.Contains(ExecutableName) || !paths.Contains("UnityPlayer.dll") ||
            !paths.Contains("AgeOfConquest_Data/globalgamemanagers"))
            throw new InvalidDataException("Manifest does not describe the required player files.");
    }

    /// <summary>Check every listed file asynchronously, reporting missing or changed content.</summary>
    public async Task<VerificationResult> VerifyAsync(IProgress<int>? progress = null, CancellationToken token = default)
    {
        if (Manifest is null) return new(false, 0, ["No build manifest. Rebuild the player to enable SHA-256 verification."]);
        var problems = new List<string>();
        int count = 0;
        foreach (var entry in Manifest.Files)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                string path = ResolveFile(Root, entry.Path);
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                if (stream.Length != entry.Size || !Convert.ToHexString(await SHA256.HashDataAsync(stream, token)
                        .ConfigureAwait(false)).Equals(entry.Sha256, StringComparison.OrdinalIgnoreCase))
                    problems.Add("Changed: " + entry.Path);
            }
            catch (InvalidDataException ex) { problems.Add(entry.Path + ": " + ex.Message); }
            catch (IOException ex) { problems.Add(entry.Path + ": " + ex.Message); }
            catch (UnauthorizedAccessException ex) { problems.Add(entry.Path + ": " + ex.Message); }
            count++;
            progress?.Report(count * 100 / Manifest.Files.Length);
        }
        return new(problems.Count == 0, count, problems);
    }
}
