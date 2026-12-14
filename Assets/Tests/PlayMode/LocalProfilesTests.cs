using System;
using System.IO;
using Aoc.Frontend;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Exercise real JSON storage using a distinct temporary directory for each case.</summary>
    public sealed class LocalProfilesTests
    {
        private string directory, path;

        /// <summary>Allocate an isolated path, never touching the player's profile document.</summary>
        [SetUp]
        public void Setup()
        {
            directory = Path.Combine(Path.GetTempPath(), "aoc-profile-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory); path = Path.Combine(directory, "profiles.json");
        }

        /// <summary>Remove temporary documents and recovery backups.</summary>
        [TearDown]
        public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }

        /// <summary>Each identity retains its own settings and stable ID across restarts.</summary>
        [Test]
        public void ProfilesRoundTrip()
        {
            var store = new LocalProfiles(path); string first = store.Active.id;
            var draft = store.Active.preferences; draft.language = "pl"; draft.masterVolume = .4f;
            store.SavePreferences(draft);
            store.Create("Second"); string second = store.Active.id;
            Assert.That(store.Active.preferences.language, Is.EqualTo("en"));
            store.Rename("Renamed"); Assert.That(store.Active.id, Is.EqualTo(second));
            store.Select(first);
            var reloaded = new LocalProfiles(path);
            Assert.That(reloaded.Active.id, Is.EqualTo(first));
            Assert.That(reloaded.Active.preferences.language, Is.EqualTo("pl"));
            Assert.That(reloaded.Active.preferences.masterVolume, Is.EqualTo(.4f).Within(.001f));
            reloaded.Select(second); Assert.That(reloaded.Active.name, Is.EqualTo("Renamed"));
            reloaded.DeleteActive(); Assert.That(reloaded.Active.id, Is.EqualTo(first));
        }

        /// <summary>Consolidated graphics are opt-in, persisted per profile, and do not change another identity.</summary>
        [Test]
        public void WorldPreviewPreferenceRoundTrip()
        {
            var store = new LocalProfiles(path); string first = store.Active.id;
            Assert.That(store.Active.preferences.localWorldPreview,Is.False);
            var draft = store.Active.preferences; draft.localWorldPreview = true;
            store.SavePreferences(draft);
            store.Create("Second");
            Assert.That(store.Active.preferences.localWorldPreview,Is.False);
            store.Select(first);
            Assert.That(new LocalProfiles(path).Active.preferences.localWorldPreview,Is.True);
        }

        /// <summary>Menu music, reduced motion and recorded match results are independent per profile.</summary>
        [Test]
        public void CinematicPreferencesAndStatisticsRoundTrip()
        {
            var store = new LocalProfiles(path);
            string first = store.Active.id;
            var draft = store.Active.preferences;
            draft.muteMenuMusic = true;
            draft.menuMusicVolumePercent = 38;
            draft.reduceMenuMotion = true;
            store.SavePreferences(draft);
            store.RecordMatch(first, MatchResult.PlayerVictory, 1200);
            store.RecordMatch(first, MatchResult.PlayerDefeat, 2400);
            store.RecordMatch(first, MatchResult.Draw, 600);
            store.RecordMatch(first, MatchResult.Running, 400);
            store.Create("Second");
            Assert.That(store.Active.statistics.Matches, Is.Zero);
            Assert.That(store.Active.preferences.muteMenuMusic, Is.False);
            store.Select(first);
            var loaded = new LocalProfiles(path).Active;
            Assert.That(loaded.preferences.menuMusicVolumePercent, Is.EqualTo(38));
            Assert.That(loaded.preferences.muteMenuMusic, Is.True);
            Assert.That(loaded.preferences.reduceMenuMotion, Is.True);
            Assert.That(loaded.statistics.Matches, Is.EqualTo(4));
            Assert.That(loaded.statistics.Finished, Is.EqualTo(3));
            Assert.That(loaded.statistics.WinPercent, Is.EqualTo(33));
            Assert.That(loaded.statistics.simulationTicks, Is.EqualTo(4600));
            loaded.statistics.wins = 99;
            Assert.That(store.Active.statistics.wins, Is.EqualTo(1));
        }

        /// <summary>Existing schema-one documents without new fields retain default menu audio and empty statistics.</summary>
        [Test]
        public void LegacyProfileRetainsMenuDefaults()
        {
            string id = Guid.NewGuid().ToString("N");
            File.WriteAllText(path, "{\"schema\":1,\"activeId\":\"" + id +
                "\",\"profiles\":[{\"id\":\"" + id + "\",\"name\":\"Legacy\",\"preferences\":{\"language\":\"en\"}}]}");
            var loaded = new LocalProfiles(path).Active;
            Assert.That(loaded.name, Is.EqualTo("Legacy"));
            Assert.That(loaded.statistics.Matches, Is.Zero);
            Assert.That(loaded.preferences.menuMusicVolumePercent, Is.EqualTo(65));
            Assert.That(loaded.preferences.muteMenuMusic, Is.False);
            Assert.That(loaded.preferences.reduceMenuMotion, Is.False);
        }

        /// <summary>The default identity is stable across a session without edited settings.</summary>
        [Test]
        public void FirstRunPersistsIdentity()
        {
            var store = new LocalProfiles(path); string id = store.Active.id;
            store.EnsurePersisted();
            Assert.That(new LocalProfiles(path).Active.id, Is.EqualTo(id));
        }

        /// <summary>Reject duplicates, empty names, missing IDs and deleting the last identity.</summary>
        [Test]
        public void RejectInvalidOperations()
        {
            var store = new LocalProfiles(path); string id = store.Active.id;
            Assert.Throws<ArgumentException>(() => store.Create(" player "));
            Assert.Throws<ArgumentException>(() => store.Create(""));
            Assert.Throws<ArgumentException>(() => store.Rename(new string('a', 33)));
            Assert.Throws<ArgumentException>(() => store.Select("not-an-id"));
            Assert.Throws<InvalidOperationException>(() => store.DeleteActive());
            Assert.That(store.Active.id, Is.EqualTo(id));
            Assert.That(File.Exists(path), Is.False);
        }

        /// <summary>Recover the previous valid document and keep it when repairing a corrupt primary.</summary>
        [Test]
        public void BackupRecovery()
        {
            var store = new LocalProfiles(path); store.SavePreferences(store.Active.preferences);
            string previous = File.ReadAllText(path);
            store.Create("Second"); Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo(previous));
            File.WriteAllText(path, "not-json");
            var recovered = new LocalProfiles(path);
            Assert.That(recovered.Warning, Is.EqualTo("Profiles recovered from backup."));
            recovered.Rename("Recovered");
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo(previous));
            Assert.That(new LocalProfiles(path).Active.name, Is.EqualTo("Recovered"));
        }

        /// <summary>Never overwrite a newer schema or silently discard unknown profile data.</summary>
        [Test]
        public void UnknownSchemaIsReadOnly()
        {
            const string newer = "{\"schema\":99}";
            File.WriteAllText(path, newer);
            var store = new LocalProfiles(path);
            Assert.Throws<InvalidOperationException>(() => store.SavePreferences(store.Active.preferences));
            Assert.That(File.ReadAllText(path), Is.EqualTo(newer));
        }

        /// <summary>Clamp invalid persisted values to finite, safe supported settings.</summary>
        [Test]
        public void NormalizePreferences()
        {
            var settings = new GamePreferences { language = "xx", width = 17, height = 18, displayMode = 99, quality = 99,
                frameLimit = 900, masterVolume = float.NaN, panSpeed = -1, zoomSpeed = float.PositiveInfinity, panKeys = -1 };
            settings.Normalize(3);
            Assert.That(settings.language, Is.EqualTo("en"));
            Assert.That(settings.width, Is.Zero); Assert.That(settings.height, Is.Zero);
            Assert.That(settings.displayMode, Is.EqualTo(-1)); Assert.That(settings.quality, Is.EqualTo(-1));
            Assert.That(settings.frameLimit, Is.EqualTo(60)); Assert.That(settings.masterVolume, Is.EqualTo(1));
            Assert.That(settings.panSpeed, Is.EqualTo(.25f)); Assert.That(settings.zoomSpeed, Is.EqualTo(1));
            Assert.That(settings.panKeys, Is.Zero);
        }

        /// <summary>Failed disk writes do not publish the edited profile in memory.</summary>
        [Test]
        public void FailedWriteLeavesStateUntouched()
        {
            string fileInsteadOfDirectory = Path.Combine(directory, "blocked"); File.WriteAllText(fileInsteadOfDirectory, "block");
            var store = new LocalProfiles(Path.Combine(fileInsteadOfDirectory, "profiles.json"));
            Assert.Catch<IOException>(() => store.Create("Second"));
            Assert.That(store.All.Count, Is.EqualTo(1)); Assert.That(store.Active.name, Is.EqualTo("Player"));
        }

        /// <summary>Presentation can edit snapshots without mutating the authoritative local document.</summary>
        [Test]
        public void SnapshotsAreIsolated()
        {
            var store = new LocalProfiles(path);
            store.Active.preferences.language = "pl"; store.All[0].name = "Changed";
            Assert.That(store.Active.preferences.language, Is.EqualTo("en")); Assert.That(store.Active.name, Is.EqualTo("Player"));
        }

        /// <summary>Localize known strings while preserving unknown strings and technical error details.</summary>
        [Test]
        public void TranslationFallback()
        {
            Assert.That(LocalText.Get("Settings", true), Is.EqualTo("Ustawienia"));
            Assert.That(LocalText.Get("Settings", false), Is.EqualTo("Settings"));
            Assert.That(LocalText.Get("Unknown diagnostic", true), Is.EqualTo("Unknown diagnostic"));
            Assert.That(LocalText.Get("Unable to load the battlefield. IO", true), Does.EndWith("IO"));
        }
    }
}
