using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Aoc.PlayerLauncher.Core;
using NUnit.Framework;

namespace Aoc.PlayerLauncher.Tests;

[TestFixture]
public sealed class LauncherTests
{
    private string root = null!;
    private string game = null!;

    /// <summary>Create an isolated synthetic player; no executable code is run.</summary>
    [SetUp]
    public void Setup()
    {
        root = Path.Combine(Path.GetTempPath(), "aoc launcher " + Guid.NewGuid().ToString("N"));
        game = Path.Combine(root, "Builds", "Windows");
        Directory.CreateDirectory(Path.Combine(game, "AgeOfConquest_Data"));
        byte[] pe = new byte[128];
        pe[0] = 77; pe[1] = 90;
        BinaryPrimitives.WriteInt32LittleEndian(pe.AsSpan(60), 64);
        BinaryPrimitives.WriteUInt32LittleEndian(pe.AsSpan(64), 0x4550);
        BinaryPrimitives.WriteUInt16LittleEndian(pe.AsSpan(68), 0x8664);
        BinaryPrimitives.WriteUInt16LittleEndian(pe.AsSpan(84), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(pe.AsSpan(88), 0x20b);
        File.WriteAllBytes(Path.Combine(game, GameInstallation.ExecutableName), pe);
        File.WriteAllText(Path.Combine(game, "UnityPlayer.dll"), "synthetic library");
        File.WriteAllText(Path.Combine(game, "AgeOfConquest_Data", "globalgamemanagers"), "synthetic data");
    }

    /// <summary>Remove temporary test data.</summary>
    [TearDown]
    public void Cleanup() => Directory.Delete(root, true);

    /// <summary>Construct a manifest matching the fixture's files.</summary>
    private BuildManifest CreateManifest() => new(1, "0.1.5", "win-x64", Directory.GetFiles(game, "*", SearchOption.AllDirectories)
        .Where(p => Path.GetFileName(p) != GameInstallation.ManifestName).Select(p => new ManifestEntry(
            Path.GetRelativePath(game, p).Replace('\\', '/'), new FileInfo(p).Length,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))))).ToArray());

    /// <summary>Save manifest metadata using the same camel case as Unity.</summary>
    private void WriteManifest(BuildManifest manifest) => File.WriteAllText(Path.Combine(game, GameInstallation.ManifestName),
        JsonSerializer.Serialize(manifest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));

    /// <summary>Detect a build relative to Rider's nested output folder.</summary>
    [Test]
    public void DiscoverFindsDevelopmentLayout()
    {
        string start = Path.Combine(root, "Launcher", "bin", "Debug");
        Directory.CreateDirectory(start);
        Assert.That(GameInstallation.Discover(start), Is.EqualTo(game));
    }

    /// <summary>Older builds can be detected, but are never reported as hash verified.</summary>
    [Test]
    public async Task LegacyBuildIsNotVerified()
    {
        var result = await GameInstallation.Open(game).VerifyAsync();
        Assert.That(result.Success, Is.False);
        Assert.That(result.CheckedFiles, Is.Zero);
    }

    /// <summary>Validate the required x64 PE header.</summary>
    [Test]
    public void RejectsWrongArchitecture()
    {
        string path = Path.Combine(game, GameInstallation.ExecutableName);
        byte[] bytes = File.ReadAllBytes(path);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(68), 0x14c);
        File.WriteAllBytes(path, bytes);
        Assert.Throws<InvalidDataException>(() => GameInstallation.Open(game));
    }

    /// <summary>Missing essential Unity files invalidate the installation.</summary>
    [Test]
    public void RejectsIncompletePlayer()
    {
        File.Delete(Path.Combine(game, "UnityPlayer.dll"));
        Assert.Throws<InvalidDataException>(() => GameInstallation.Open(game));
    }

    /// <summary>Record progress synchronously, independent of the test synchronization context.</summary>
    private sealed class RecordedProgress : IProgress<int>
    {
        public List<int> Values { get; } = new();

        /// <summary>Append a reported percentage in delivery order.</summary>
        /// <param name="value">Completed percentage.</param>
        public void Report(int value) => Values.Add(value);
    }

    /// <summary>Verify every manifest entry regardless of whether progress is requested.</summary>
    /// <param name="reportProgress">Whether to supply a progress observer.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ValidManifestVerifies(bool reportProgress)
    {
        WriteManifest(CreateManifest());
        var install = GameInstallation.Open(game);
        Assert.That(install.Version, Is.EqualTo("0.1.5"));
        var progress = reportProgress ? new RecordedProgress() : null;
        var result = await install.VerifyAsync(progress);
        Assert.That(result.Success, Is.True);
        Assert.That(result.CheckedFiles, Is.EqualTo(3));
        Assert.That(result.Problems, Is.Empty);
        if (progress != null)
            Assert.That(progress.Values, Is.EqualTo(new[] { 33, 66, 100 }));
    }

    /// <summary>Preserve the extended Classic release identifier through manifest loading and verification.</summary>
    [Test]
    public async Task ExtendedReleaseVersionVerifies()
    {
        WriteManifest(CreateManifest() with { Version = "0.6.7.16.1" });
        var install = GameInstallation.Open(game);
        Assert.That(install.Version, Is.EqualTo("0.6.7.16.1"));
        Assert.That((await install.VerifyAsync()).Success, Is.True);
    }

    /// <summary>Detect content changes even when the file size stays the same.</summary>
    [Test]
    public async Task ChangedContentFailsVerification()
    {
        WriteManifest(CreateManifest());
        string path = Path.Combine(game, "UnityPlayer.dll");
        File.WriteAllText(path, new string('x', (int)new FileInfo(path).Length));
        var result = await GameInstallation.Open(game).VerifyAsync();
        Assert.That(result.Success, Is.False);
        Assert.That(result.CheckedFiles, Is.EqualTo(3));
        Assert.That(result.Problems, Is.EqualTo(new[] { "Changed: UnityPlayer.dll" }));
    }

    /// <summary>Count a missing file as an attempted check and finish reporting progress.</summary>
    [Test]
    public async Task MissingFileCountsAsChecked()
    {
        string path = Path.Combine(game, "extra.dat");
        File.WriteAllText(path, "optional data");
        WriteManifest(CreateManifest());
        var install = GameInstallation.Open(game);
        File.Delete(path);
        var progress = new RecordedProgress();
        var result = await install.VerifyAsync(progress);
        Assert.That(result.Success, Is.False);
        Assert.That(result.CheckedFiles, Is.EqualTo(4));
        Assert.That(result.Problems, Has.Count.EqualTo(1));
        Assert.That(result.Problems[0], Does.StartWith("extra.dat:"));
        Assert.That(progress.Values, Is.EqualTo(new[] { 25, 50, 75, 100 }));
    }

    /// <summary>Reject absolute and traversal paths before any hashing.</summary>
    [TestCase("../outside.txt")]
    [TestCase("C:/outside.txt")]
    [TestCase("/outside.txt")]
    [TestCase("a\\outside.txt")]
    [TestCase("a/../outside.txt")]
    public void RejectsUnsafePaths(string path)
    {
        var manifest = CreateManifest();
        WriteManifest(manifest with { Files = [.. manifest.Files, new(path, 0, new string('0', 64))] });
        Assert.Throws<InvalidDataException>(() => GameInstallation.Open(game));
    }

    /// <summary>Reject duplicate paths regardless of Windows filename case.</summary>
    [Test]
    public void RejectsDuplicatePaths()
    {
        var manifest = CreateManifest();
        WriteManifest(manifest with { Files = [.. manifest.Files, manifest.Files[0] with { Path = manifest.Files[0].Path.ToUpperInvariant() }] });
        Assert.Throws<InvalidDataException>(() => GameInstallation.Open(game));
    }

    /// <summary>Persist valid settings and normalize unsupported display options.</summary>
    [Test]
    public void SettingsRoundTrip()
    {
        var storage = new LocalStorage(Path.Combine(root, "config"));
        var settings = new LauncherSettings(game, 1920, 1080, "fullscreen");
        storage.Save(settings);
        Assert.That(storage.Load(), Is.EqualTo(settings));
        storage.Save(settings with { Width = 1, DisplayMode = "arbitrary" });
        Assert.That(storage.Load(), Is.EqualTo(new LauncherSettings(game)));
    }

    /// <summary>Use direct process arguments even when paths contain whitespace.</summary>
    [Test]
    public void LaunchArgumentsAreTypedAndSeparate()
    {
        string log = Path.Combine(root, "log with spaces.txt");
        var info = GameProcess.CreateStartInfo(GameInstallation.Open(game), new(game, 1920, 1080, "windowed"), log);
        Assert.That(info.UseShellExecute, Is.False);
        Assert.That(info.WorkingDirectory, Is.EqualTo(game));
        Assert.That(info.ArgumentList, Is.EqualTo(new[] { "-logFile", log, "-screen-width", "1920", "-screen-height", "1080", "-screen-fullscreen", "0" }));
    }

    /// <summary>Default display preferences do not override the game's display mode.</summary>
    [Test]
    public void DefaultArgumentsPreserveGameSettings()
    {
        var info = GameProcess.CreateStartInfo(GameInstallation.Open(game), new(), Path.Combine(root, "log.txt"));
        Assert.That(info.ArgumentList.Count, Is.EqualTo(2));
    }
}
