using System;
using System.Collections.Generic;
using System.IO;
using Aoc.Prototype;
using UnityEngine;

namespace Aoc.Frontend
{
    /// <summary>Local identity and presentation preferences; not an online account or a saved match.</summary>
    [Serializable]
    public sealed class LocalProfile
    {
        public string id, name;
        public GamePreferences preferences = new GamePreferences();
    }

    [Serializable]
    public sealed class ProfileDocument
    {
        public int schema;
        public string activeId;
        public List<LocalProfile> profiles = new List<LocalProfile>();
    }

    /// <summary>Bounded, versioned JSON store with atomic same-directory replacement and recovery backup.</summary>
    public sealed class LocalProfiles
    {
        public const int Limit = 16;
        private readonly string path;
        private ProfileDocument data;
        private bool writable = true;
        public string Warning { get; private set; }
        public LocalProfile Active => Snapshot(Find(data, data.activeId));
        public IReadOnlyList<LocalProfile> All => data.profiles.ConvertAll(Snapshot).AsReadOnly();

        /// <summary>Expose only a copy of each profile to presentation code.</summary>
        private static LocalProfile Snapshot(LocalProfile p) => new LocalProfile { id = p.id, name = p.name, preferences = p.preferences.Copy() };

        /// <summary>Load the primary file or recover a valid backup without overwriting an unsupported schema.</summary>
        public LocalProfiles(string file)
        {
            path = Path.GetFullPath(file);
            data = Read(path, out bool unsupported);
            if (unsupported) { writable = false; Warning = "Unsupported profile schema. Settings are read-only."; }
            if (data == null && !unsupported)
            {
                data = Read(path + ".bak", out bool backupUnsupported);
                if (backupUnsupported) { writable = false; Warning = "Unsupported profile schema. Settings are read-only."; }
                else if (data != null) Warning = "Profiles recovered from backup.";
                else if (File.Exists(path) || File.Exists(path + ".bak"))
                { writable = false; Warning = "Profile data could not be read. Settings are read-only."; }
            }
            if (data == null)
            {
                data = new ProfileDocument { schema = 1 };
                var profile = NewProfile("Player");
                data.profiles.Add(profile); data.activeId = profile.id;
            }
        }

        /// <summary>Resolve the default per-user file; an explicit environment override supports isolated development tests.</summary>
        public static string DefaultPath()
        {
            string configured = Environment.GetEnvironmentVariable("AOC_SETTINGS_PATH");
            return string.IsNullOrWhiteSpace(configured) ? Path.Combine(Application.persistentDataPath, "profiles.json") : configured;
        }

        /// <summary>Persist the first default identity so its stable ID survives even a session without manual edits.</summary>
        public void EnsurePersisted()
        {
            if (!writable || File.Exists(path) || File.Exists(path + ".bak")) return;
            try { Commit(_ => { }); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            { Warning = "Unable to save settings. " + ex.Message; }
        }

        /// <summary>Save a validated draft without mutating current state on failed writes.</summary>
        public void SavePreferences(GamePreferences preferences) => Commit(copy =>
        {
            var value = preferences.Copy(); value.Normalize(QualitySettings.names.Length);
            Find(copy, copy.activeId).preferences = value;
        });

        /// <summary>Create a new local profile, selecting it only after successful persistence.</summary>
        public void Create(string name) => Commit(copy =>
        {
            if (copy.profiles.Count >= Limit) throw new InvalidOperationException("Profile limit reached.");
            ValidateName(copy, name, null);
            var profile = NewProfile(name.Trim()); copy.profiles.Add(profile); copy.activeId = profile.id;
        });

        /// <summary>Rename the selected identity while preserving its stable ID and preferences.</summary>
        public void Rename(string name) => Commit(copy =>
        {
            ValidateName(copy, name, copy.activeId); Find(copy, copy.activeId).name = name.Trim();
        });

        /// <summary>Select an existing profile by stable ID.</summary>
        public void Select(string id) => Commit(copy => { Find(copy, id); copy.activeId = id; });

        /// <summary>Delete the active profile; never delete the last profile.</summary>
        public void DeleteActive() => Commit(copy =>
        {
            if (copy.profiles.Count <= 1) throw new InvalidOperationException("The last profile cannot be deleted.");
            copy.profiles.Remove(Find(copy, copy.activeId)); copy.activeId = copy.profiles[0].id;
        });

        /// <summary>Validate, write and publish a new snapshot; clean up temporary files after failure.</summary>
        private void Commit(Action<ProfileDocument> change)
        {
            if (!writable) throw new InvalidOperationException(Warning);
            var copy = JsonUtility.FromJson<ProfileDocument>(JsonUtility.ToJson(data));
            change(copy);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(copy, true));
                    stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    // Do not replace a good recovery backup with a corrupt primary.
                    var current = Read(path, out bool unsupported);
                    if (unsupported) throw new InvalidOperationException("Unsupported profile schema. Settings are read-only.");
                    if (current != null) File.Replace(temporary, path, path + ".bak");
                    else File.Replace(temporary, path, null);
                }
                else File.Move(temporary, path);
                data = copy; Warning = null;
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        /// <summary>Read bounded JSON, validate unique identities and normalize settings.</summary>
        private static ProfileDocument Read(string file, out bool unsupported)
        {
            unsupported = false;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 262144) return null;
                var doc = JsonUtility.FromJson<ProfileDocument>(File.ReadAllText(file));
                if (doc == null) return null;
                if (doc.schema < 1) return null;
                if (doc.schema != 1) { unsupported = true; return null; }
                if (doc.profiles == null || doc.profiles.Count == 0 || doc.profiles.Count > Limit) return null;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var profile in doc.profiles)
                {
                    if (profile == null || !Guid.TryParseExact(profile.id, "N", out _) || !ids.Add(profile.id) ||
                        !ValidName(profile.name) || !names.Add(profile.name.Trim())) return null;
                    profile.name = profile.name.Trim();
                    profile.preferences ??= new GamePreferences();
                    profile.preferences.Normalize(QualitySettings.names.Length);
                }
                if (!ids.Contains(doc.activeId)) return null;
                return doc;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is UnityException) { return null; }
        }

        /// <summary>Create a stable identity independent of its display name.</summary>
        private static LocalProfile NewProfile(string name) => new LocalProfile { id = Guid.NewGuid().ToString("N"), name = name };

        /// <summary>Find a profile or reject an unknown selection.</summary>
        private static LocalProfile Find(ProfileDocument doc, string id) => doc.profiles.Find(p => p.id == id) ?? throw new ArgumentException("Unknown profile.");

        /// <summary>Validate user-facing names without ever using them as filesystem paths.</summary>
        private static bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 32 && !Array.Exists(name.ToCharArray(), char.IsControl);

        /// <summary>Reject invalid and case-insensitively duplicate names.</summary>
        private static void ValidateName(ProfileDocument doc, string name, string except)
        {
            if (!ValidName(name)) throw new ArgumentException("Enter a profile name of 1–32 characters.");
            if (doc.profiles.Exists(p => p.id != except && string.Equals(p.name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("A profile with that name already exists.");
        }
    }
}
