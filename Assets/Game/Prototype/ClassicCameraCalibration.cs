using System;
using System.IO;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Optional local orthographic profile derived from measured equal-length ground axes.</summary>
    [Serializable]
    internal sealed class ClassicCameraCalibration
    {
        public int schema;
        public float pitch, yaw, zoom, relativeResidual, referenceHeight, worldDistance, spriteScale;
        // Missing field in legacy schema-1 profiles is zero.
        internal float SpriteScale => spriteScale == 0f ? 1f : spriteScale;

        /// <summary>Reject measurements outside the camera rig's supported range.</summary>
        internal bool IsValid() => schema == 1 && Finite(pitch) && pitch >= 20f && pitch <= 80f &&
            Finite(yaw) && yaw >= -180f && yaw <= 180f && Finite(zoom) &&
            zoom >= ClassicCameraRig.AuthoredMinimumZoom && zoom <= ClassicCameraRig.MaximumZoom &&
            Finite(relativeResidual) && relativeResidual >= 0f && relativeResidual <= .025f &&
            Finite(referenceHeight) && referenceHeight > 0f && Finite(worldDistance) && worldDistance > 0f && SpriteScale >= .625f && SpriteScale <= 1.25f;

        /// <summary>Read a bounded local profile; preserve the inspector defaults on failure.</summary>
        internal static bool TryLoad(out ClassicCameraCalibration profile, bool authored = false)
        {
            profile = null;
            try
            {
                string path = Path.Combine(LocalClassicTerrainPack.LocalRoot, authored ? "camera-authored.json" : "camera.json");
                using var stream = File.OpenRead(path);
                if (stream.Length <= 0 || stream.Length > 8192) throw new InvalidDataException("Invalid camera profile size.");
                using var reader = new StreamReader(stream);
                char[] data = new char[8193];
                int count = reader.ReadBlock(data, 0, data.Length);
                if (count > 8192) throw new InvalidDataException("Camera profile is too large.");
                profile = JsonUtility.FromJson<ClassicCameraCalibration>(new string(data, 0, count));
                if (profile == null || !profile.IsValid() || !authored &&
                    (profile.zoom < ClassicCameraRig.MinimumZoom || profile.SpriteScale < .75f))
                    throw new InvalidDataException("Invalid camera calibration.");
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is System.Security.SecurityException)
            {
                profile = null;
                Debug.LogWarning("Local camera profile unavailable; using default camera. " + ex.Message);
                return false;
            }
        }

        /// <summary>Accept only finite coordinates from an explicit measured profile.</summary>
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
