using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Reserve a common orthographic depth band for tactical sprite bodies, ahead of the ground.</summary>
    internal static class ClassicSpriteDepth
    {
        // Includes the terrain height envelope, water, elevated ground overlays and a safety margin.
        internal const float GroundCeiling = ProceduralTerrain.MaximumHeight / 1000f + 1f;
        internal const float Clearance = .25f;

        /// <summary>Find a conservative lower bound on the camera depth of any visible ground point.</summary>
        internal static float NearestGround(Camera camera, WorldLayout world)
        {
            Vector3 position = camera.transform.position, forward = camera.transform.forward;
            float fromWorld = Vector3.Dot(-position, forward) -
                Mathf.Abs(forward.x) * (world.HalfWidth / 1000f) -
                Mathf.Abs(forward.z) * (world.HalfDepth / 1000f) -
                Mathf.Abs(forward.y) * GroundCeiling;
            // Every visible orthographic ray starts at the same camera-depth plane.
            // Bound its lowest possible height using both projected viewport axes.
            float lowestRay = position.y - camera.orthographicSize *
                (Mathf.Abs(camera.transform.up.y) + camera.aspect * Mathf.Abs(camera.transform.right.y));
            float fromViewport = (lowestRay - GroundCeiling) / -forward.y;
            return Mathf.Max(fromWorld, fromViewport);
        }

        /// <summary>Return a positive, shared depth slope; leave unsupported projections unchanged.</summary>
        internal static float Scale(Camera camera, WorldLayout world)
        {
            if (camera == null || world == null || !camera.orthographic || camera.transform.forward.y >= -.05f)
                return 1f;
            float range = camera.farClipPlane - camera.nearClipPlane;
            float band = NearestGround(camera, world) - camera.nearClipPlane - Clearance;
            if (!(range > 0f) || !(band > 0f) || float.IsInfinity(band)) return 1f;
            // All clipped-in sprite depths map monotonically into [near, near + band].
            return Mathf.Min(1f, band / range);
        }

        /// <summary>Mirror the shader's orthographic depth remap in camera-distance units for regression tests.</summary>
        internal static float Remap(float depth, float near, float scale) => near + (depth - near) * scale;
    }
}
