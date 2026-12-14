using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Networking;

namespace Aoc.Prototype
{
    /// <summary>Local original sounds. No audio files are distributed with the project or used by simulation.</summary>
    internal sealed class LocalClassicAudioPack : IDisposable
    {
        internal const int MaximumPcmBytes = 8 * 1024 * 1024;
        private const int CacheBytes = 32 * 1024 * 1024, MaximumCachedClips = 64;
        [Serializable] internal sealed class Clip { public string id, sha256; public int frames, channels, rate; }
        [Serializable] internal sealed class Variant { public string id; public int weight; }
        [Serializable] internal sealed class Group { public string id; public Variant[] variants; }
        [Serializable] internal sealed class Binding { public string id, command, die, attack; }
        [Serializable] internal sealed class MusicTrack { public string id, sha256; public int bytes; }
        [Serializable] internal sealed class Descriptor { public int schema; public Clip[] clips; public Group[] groups; public Binding[] bindings; public MusicTrack[] music; }
        private sealed class Cached { public AudioClip clip; public int bytes; public long last; }
        private readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
        private readonly Dictionary<string, Group> groups = new Dictionary<string, Group>(StringComparer.Ordinal);
        private readonly Dictionary<string, Binding> bindings = new Dictionary<string, Binding>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Cached> cache = new Dictionary<string, Cached>(StringComparer.Ordinal);
        private readonly HashSet<string> failed = new HashSet<string>(StringComparer.Ordinal);
        private readonly System.Random random = new System.Random();
        private readonly List<Match.UnitCasualtyVisual> deaths = new List<Match.UnitCasualtyVisual>();
        private readonly List<ClassicAttackAudio> attacks = new List<ClassicAttackAudio>(Match.ClassicAttackAudioCapacity);
        private readonly string folder;
        private readonly AudioSource voice, effects, ambient, ui, music;
        private AudioListener ownedListener;
        private bool disposed;
        private readonly MusicTrack[] tracks;
        private readonly HashSet<string> failedMusic = new HashSet<string>(StringComparer.Ordinal);
        private UnityWebRequest musicRequest;
        private AudioClip musicClip;
        private MusicTrack pendingMusic;
        private int musicIndex;
        private float nextMusic;
        private int cachedBytes, lastDeathTick = -1;
        private long sequence;
        private float nextVoice, nextEffect, nextAmbient, nextUi;
        private string ambientGroup;

        /// <summary>Admit only simple content-addressed paths, never arbitrary descriptor-supplied paths.</summary>
        internal static bool IsHex(string value, int length)
        {
            if (value == null || value.Length != length) return false;
            foreach (char c in value) if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return false;
            return true;
        }

        /// <summary>Validate all tables before attaching any Unity audio components.</summary>
        internal static bool Valid(Descriptor d)
        {
            if (d == null || d.schema != 1 || d.clips == null || d.groups == null || d.bindings == null ||
                d.clips.Length == 0 || d.clips.Length > 512 || d.groups.Length > 256 || d.bindings.Length > 512) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in d.clips)
                if (c == null || !IsHex(c.id,32) || !IsHex(c.sha256,64) || !c.sha256.StartsWith(c.id,StringComparison.Ordinal) ||
                    !ids.Add(c.id) || c.frames <= 0 || (c.channels != 1 && c.channels != 2) ||
                    (c.rate != 22050 && c.rate != 44100) || (long)c.frames*c.channels*2 > MaximumPcmBytes) return false;
            var groupIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var g in d.groups)
            {
                if (g == null || string.IsNullOrEmpty(g.id) || g.id.Length > 200 || !groupIds.Add(g.id) ||
                    g.variants == null || g.variants.Length == 0 || g.variants.Length > 128) return false;
                foreach (var v in g.variants) if (v == null || v.id == null || !ids.Contains(v.id) || v.weight < 1 || v.weight > 10000) return false;
            }
            var classIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in d.bindings)
                if (b == null || string.IsNullOrEmpty(b.id) || b.id.Length > 100 || !classIds.Add(b.id) ||
                    !Known(b.command,groupIds) || !Known(b.die,groupIds) || !Known(b.attack,groupIds)) return false;
            var trackIds = new HashSet<string>(StringComparer.Ordinal);
            if (d.music != null)
            {
                if (d.music.Length > 16) return false;
                foreach (var track in d.music)
                    if (track == null || !IsHex(track.id,32) || !IsHex(track.sha256,64) ||
                        !track.sha256.StartsWith(track.id,StringComparison.Ordinal) || !trackIds.Add(track.id) ||
                        track.bytes <= 0 || track.bytes > 16*1024*1024) return false;
            }
            return true;
        }

        private static bool Known(string id, HashSet<string> groups) => string.IsNullOrEmpty(id) || groups.Contains(id);

        /// <summary>Decode original signed little-endian PCM without resampling or normalizing the source.</summary>
        internal static float[] Decode(byte[] pcm, int frames, int channels)
        {
            if (pcm == null || frames <= 0 || (channels != 1 && channels != 2) ||
                pcm.Length > MaximumPcmBytes || (long)frames*channels*2 != pcm.Length) throw new InvalidDataException("Invalid audio sample count.");
            var samples = new float[pcm.Length/2];
            for (int i=0;i<samples.Length;i++) samples[i] = unchecked((short)(pcm[i*2] | pcm[i*2+1]<<8))/32768f;
            return samples;
        }

        /// <summary>Choose a declared weighted variant using presentation-only randomness.</summary>
        internal static string Choose(Variant[] variants, int draw)
        {
            foreach (var variant in variants)
            {
                if (draw < variant.weight) return variant.id;
                draw -= variant.weight;
            }
            return null;
        }

        private LocalClassicAudioPack(string folder, Descriptor d, GameObject host)
        {
            this.folder = folder;
            foreach (var c in d.clips) clips.Add(c.id,c);
            foreach (var g in d.groups) groups.Add(g.id,g);
            foreach (var b in d.bindings) bindings.Add(b.id,b);
            voice = CreateSource(host,.8f);
            effects = CreateSource(host,.55f);
            ambient = CreateSource(host,.18f);
            ui = CreateSource(host,.55f);
            music = CreateSource(host,.25f);
            tracks = d.music ?? Array.Empty<MusicTrack>();
            musicIndex = tracks.Length == 0 ? 0 : random.Next(tracks.Length);
        }

        private static AudioSource CreateSource(GameObject host, float volume)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0f; source.volume = volume;
            return source;
        }

        /// <summary>Missing or malformed optional packs leave the existing silent game fully usable.</summary>
        internal static LocalClassicAudioPack TryLoad(GameObject host)
        {
            return TryLoadFrom(Path.Combine(LocalClassicTerrainPack.LocalRoot,"audio"),host);
        }

        /// <summary>Load from an explicit audio directory without touching the installed local pack.</summary>
        internal static LocalClassicAudioPack TryLoadFrom(string folder, GameObject host)
        {
            if (host == null || !File.Exists(Path.Combine(folder,"audio.json"))) return null;
            try
            {
                var d = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(Path.Combine(folder,"audio.json"),512*1024)));
                if (!Valid(d)) throw new InvalidDataException("Invalid local audio descriptor.");
                var result = new LocalClassicAudioPack(folder,d,host);
                if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null) result.ownedListener = host.AddComponent<AudioListener>();
                return result;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException || ex is UnityException)
            {
                Debug.LogWarning("Classic audio unavailable: " + ex.Message);
                return null;
            }
        }

        /// <summary>Use the actual authored class; generated heroes and villagers use their current visual variants.</summary>
        internal static string ClassKey(Match match, UnitState unit, string sourceClass)
        {
            if (!string.IsNullOrEmpty(sourceClass)) return sourceClass;
            if (unit.ClassId == ClassicUnitClass.Hero) return match.NationOf(unit.Faction) == Civilization.Roman ? "rhero6" : "ghero01";
            if (unit.ClassId == ClassicUnitClass.Peasant) return LocalClassicHudPack.CivilianKey(match.NationOf(unit.Faction),unit.Id);
            return unit.ClassId.ToString();
        }

        private AudioClip Load(string id)
        {
            if (cache.TryGetValue(id,out var hit)) { hit.last = ++sequence; return hit.clip; }
            if (failed.Contains(id) || !clips.TryGetValue(id,out var c)) return null;
            AudioClip created = null;
            try
            {
                byte[] bytes = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder,id+".pcm"),MaximumPcmBytes);
                using (var sha = SHA256.Create())
                {
                    string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                    if (actual != c.sha256) throw new InvalidDataException("Local PCM hash mismatch.");
                }
                float[] samples = Decode(bytes,c.frames,c.channels);
                int cost = samples.Length*4;
                while (cache.Count >= MaximumCachedClips || cachedBytes+cost > CacheBytes)
                {
                    string oldest = null; long age = long.MaxValue;
                    foreach (var item in cache)
                        if (item.Value.last < age && item.Value.clip != voice.clip && item.Value.clip != effects.clip &&
                            item.Value.clip != ambient.clip && item.Value.clip != ui.clip)
                        { oldest = item.Key; age = item.Value.last; }
                    if (oldest == null) return null;
                    var victim = cache[oldest]; cache.Remove(oldest); cachedBytes -= victim.bytes;
                    UnityEngine.Object.Destroy(victim.clip);
                }
                created = AudioClip.Create(id,c.frames,c.channels,c.rate,false);
                if (created == null || !created.SetData(samples,0)) throw new InvalidDataException("Could not load local PCM.");
                cache.Add(id,new Cached { clip=created, bytes=cost, last=++sequence }); cachedBytes += cost;
                return created;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException || ex is UnityException)
            {
                if (created != null) UnityEngine.Object.Destroy(created);
                failed.Add(id);
                Debug.LogWarning("Classic audio clip skipped: " + ex.Message);
                return null;
            }
        }

        /// <summary>Detach a finished one-shot without interrupting any active channel.</summary>
        private static void ReleaseIdleClip(AudioSource source)
        {
            if (source != null && !source.isPlaying) source.clip = null;
        }

        private bool Play(string groupId, AudioSource source, bool preserveProbabilityGap = false)
        {
            if (disposed || source == null || string.IsNullOrEmpty(groupId) || !groups.TryGetValue(groupId,out var g) || source.isPlaying ||
                AudioListener.volume <= 0f) return false;
            int total = 0;
            foreach (var variant in g.variants) total += variant.weight;
            string id = Choose(g.variants,random.Next(preserveProbabilityGap ? Math.Max(100,total) : total));
            if (id == null) return false;
            // Completed sources must not pin old clips in the bounded LRU cache.
            ReleaseIdleClip(voice); ReleaseIdleClip(effects); ReleaseIdleClip(ambient); ReleaseIdleClip(ui);
            var clip = Load(id);
            if (clip == null) return false;
            source.clip = clip; source.Play();
            return true;
        }

        /// <summary>Map the camera's terrain to the original seasonal ambient families.
        /// Forest and plains share identical WAV lists in this source release.</summary>
        internal static string AmbientGroup(WorldSeason season, bool water)
        {
            string suffix = season == WorldSeason.Winter ? "winter" : season == WorldSeason.Autumn ? "autumn" : "spring";
            return (water ? "ambientsea" : "ambientplains") + suffix;
        }

        /// <summary>Refresh the ambient channel at bounded intervals; no hidden entity information is used.</summary>
        internal void ObserveAmbient(Match match, Vector3 focus, bool strategic)
        {
            if (disposed) return;
            if (strategic || match.Result != MatchResult.Running || AudioListener.volume <= 0f)
            {
                if (ambient.isPlaying) ambient.Stop();
                ambient.clip = null; ambientGroup = null; return;
            }
            if (Time.unscaledTime < nextAmbient) return;
            var point = new Position(Mathf.RoundToInt(focus.x*1000),Mathf.RoundToInt(focus.z*1000));
            if (!match.World.Contains(point) || match.Fog != null && match.Fog.At(0,point) == FogState.Unexplored)
            {
                ambient.Stop(); ambient.clip = null; ambientGroup = null;
                nextAmbient = Time.unscaledTime+1f; return;
            }
            string group = AmbientGroup(match.Environment.Season,match.IsNavigableWater(point));
            if (ambientGroup != group)
            {
                ambient.Stop(); ambient.clip = null; ambientGroup = group;
            }
            if (!ambient.isPlaying)
            {
                ambient.clip = null;
                // The original groups total 70 or 80 percent; reserve the missing probability as silence.
                nextAmbient = Time.unscaledTime+(Play(group,ambient,true) ? 1f : 3f);
            }
            else nextAmbient = Time.unscaledTime+1f;
        }

        /// <summary>Play one native UI click for a consumed HUD interaction, independently of combat voices.</summary>
        internal void Click()
        {
            if (Time.unscaledTime < nextUi) return;
            if (Play(@"assets\sounds\ui\click.wav",ui)) nextUi = Time.unscaledTime+.08f;
        }

        /// <summary>One acknowledgement per admitted local selection order, never one sound per soldier.</summary>
        internal void Acknowledge(Match match, IReadOnlyList<int> selection)
        {
            if (disposed || Time.unscaledTime < nextVoice || voice.isPlaying || AudioListener.volume <= 0f) return;
            for (int i=0;i<Math.Min(selection.Count,64);i++)
            {
                if (!match.TryGetUnit(selection[i],out var unit) || !match.CanControlUnit(0,unit) || !match.CanSeeUnit(0,unit)) continue;
                match.TryGetNativeUnitVisualClass(unit.Id,out string sourceClass);
                if (bindings.TryGetValue(ClassKey(match,unit,sourceClass),out var binding) && Play(binding.command,voice))
                { nextVoice = Time.unscaledTime+.25f; break; }
            }
        }

        /// <summary>Start one verified local Ogg track at a time; playback is independent of simulation and the PCM cache.</summary>
        internal void ObserveMusic(bool running)
        {
            if (disposed) return;
            if (!running || AudioListener.volume <= 0f)
            {
                StopMusic();
                return;
            }
            if (tracks.Length == 0 || failedMusic.Count == tracks.Length) return;
            if (musicRequest != null)
            {
                if (!musicRequest.isDone) return;
                try
                {
                    if (musicRequest.result != UnityWebRequest.Result.Success)
                        throw new InvalidDataException("Local music decoder rejected the track.");
                    musicClip = DownloadHandlerAudioClip.GetContent(musicRequest);
                    if (musicClip == null || musicClip.samples <= 0)
                        throw new InvalidDataException("Empty local music track.");
                    music.clip = musicClip; music.Play();
                }
                catch (Exception ex) when (ex is InvalidDataException || ex is ArgumentException || ex is InvalidOperationException || ex is UnityException)
                {
                    failedMusic.Add(pendingMusic.id);
                    ReleaseMusicClip();
                    Debug.LogWarning("Classic music skipped: " + ex.Message);
                }
                finally
                {
                    musicRequest.Dispose(); musicRequest = null; pendingMusic = null;
                    nextMusic = Time.unscaledTime+1f;
                }
                return;
            }
            if (music.isPlaying || Time.unscaledTime < nextMusic) return;
            ReleaseMusicClip();
            MusicTrack track = tracks[musicIndex];
            musicIndex = (musicIndex+1)%tracks.Length;
            nextMusic = Time.unscaledTime+1f;
            if (failedMusic.Contains(track.id)) return;
            try
            {
                string path = Path.Combine(folder,"music-"+track.id+".ogg");
                using (var stream = File.OpenRead(path))
                {
                    if (stream.Length != track.bytes) throw new InvalidDataException("Local music size mismatch.");
                    using var sha = SHA256.Create();
                    string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                    if (actual != track.sha256) throw new InvalidDataException("Local music hash mismatch.");
                }
                pendingMusic = track;
                musicRequest = UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(path)).AbsoluteUri,AudioType.OGGVORBIS);
                ((DownloadHandlerAudioClip)musicRequest.downloadHandler).streamAudio = true;
                musicRequest.SendWebRequest();
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is UnityException)
            {
                failedMusic.Add(track.id);
                StopMusic();
                Debug.LogWarning("Classic music skipped: " + ex.Message);
            }
        }

        /// <summary>Detach and retire the single streamed track before replacing it.</summary>
        private void ReleaseMusicClip()
        {
            if (music != null) { music.Stop(); music.clip = null; }
            if (musicClip != null) UnityEngine.Object.Destroy(musicClip);
            musicClip = null;
        }

        /// <summary>Cancel local decoding and release music on pause, mute or match reset.</summary>
        private void StopMusic()
        {
            if (musicRequest != null)
            {
                musicRequest.Abort(); musicRequest.Dispose(); musicRequest = null;
            }
            pendingMusic = null;
            ReleaseMusicClip();
        }

        /// <summary>Use observed field deaths and committed attacks once, only inside the tactical viewport.</summary>
        internal void ObserveCombat(Match match, Camera camera, bool strategic, Func<Position,Vector3> world)
        {
            if (disposed || match.Tick <= lastDeathTick) return;
            int previous = lastDeathTick; lastDeathTick = match.Tick;
            match.DrainClassicAttackAudio(attacks);
            if (strategic || effects.isPlaying || Time.unscaledTime < nextEffect || AudioListener.volume <= 0f)
            { attacks.Clear(); return; }
            match.CopyUnitCasualtyVisuals(previous,deaths);
            bool played = false;
            foreach (var death in deaths)
            {
                if (!InViewport(camera,world(death.Unit.Position))) continue;
                if (bindings.TryGetValue(ClassKey(match,death.Unit,death.SourceClass),out var binding) && Play(binding.die,effects))
                { played = true; break; }
            }
            if (!played)
                foreach (var attack in attacks)
                {
                    if (attack.Tick <= previous || !InViewport(camera,world(attack.Unit.Position))) continue;
                    if (!string.IsNullOrEmpty(attack.Group))
                    {
                        if (Play(attack.Group,effects)) { played = true; break; }
                    }
                    else if (bindings.TryGetValue(ClassKey(match,attack.Unit,attack.SourceClass),out var binding) && Play(attack.Death ? binding.die : binding.attack,effects))
                    { played = true; break; }
                }
            if (played) nextEffect = Time.unscaledTime+.2f;
            deaths.Clear(); attacks.Clear();
        }

        private static bool InViewport(Camera camera, Vector3 world)
        {
            Vector3 p = camera.WorldToViewportPoint(world);
            return p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;
        }

        /// <summary>Do not carry active clips or stale events across pause/reset.</summary>
        internal void Reset(int tick)
        {
            if (disposed) return;
            if (voice != null) { voice.Stop(); voice.clip = null; }
            if (effects != null) { effects.Stop(); effects.clip = null; }
            if (ambient != null) { ambient.Stop(); ambient.clip = null; }
            if (ui != null) { ui.Stop(); ui.clip = null; }
            ambientGroup = null;
            StopMusic(); nextMusic = 0;
            nextVoice = nextEffect = nextAmbient = nextUi = 0; lastDeathTick = tick; deaths.Clear(); attacks.Clear();
        }

        public void Dispose()
        {
            if (disposed) return;
            Reset(-1);
            disposed = true;
            foreach (var entry in cache.Values) UnityEngine.Object.Destroy(entry.clip);
            cache.Clear(); cachedBytes = 0;
            UnityEngine.Object.Destroy(voice); UnityEngine.Object.Destroy(effects);
            UnityEngine.Object.Destroy(ambient); UnityEngine.Object.Destroy(ui); UnityEngine.Object.Destroy(music);
            if (ownedListener != null)
            {
                ownedListener.enabled = false;
                UnityEngine.Object.Destroy(ownedListener);
                ownedListener = null;
            }
        }
    }
}
