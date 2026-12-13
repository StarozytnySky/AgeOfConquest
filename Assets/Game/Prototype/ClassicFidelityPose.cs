using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Bounded presentation-only controls shared by the fidelity lab and local camera profiles.</summary>
    public readonly struct ClassicFidelityPose
    {
        public readonly float Pitch, Yaw, Zoom, SpriteScale;
        public ClassicFidelityPose(float pitch, float yaw, float zoom, float spriteScale = 1f)
        { Pitch = pitch; Yaw = yaw; Zoom = zoom; SpriteScale = spriteScale; }

        /// <summary>Reject invalid preview values without changing the current match.</summary>
        public bool IsValid => Pitch >= 20f && Pitch <= 80f && Yaw >= -180f && Yaw <= 180f &&
            Zoom >= ClassicCameraRig.AuthoredMinimumZoom && Zoom <= ClassicCameraRig.MaximumZoom &&
            SpriteScale >= .625f && SpriteScale <= 1.25f;

        /// <summary>Convert two signed, equal-length perpendicular ground spans into a camera pose.</summary>
        public static bool TryFit(Vector2 x, Vector2 z, float distance, float height,
            out ClassicFidelityPose pose, out float residual)
        {
            pose = default; residual = float.PositiveInfinity;
            if (!(distance > 0) || !(height > 0) || float.IsInfinity(distance) || float.IsInfinity(height)) return false;
            float horizontal = new Vector2(x.x, z.x).magnitude, vertical = new Vector2(x.y, z.y).magnitude;
            if (!(horizontal > 0) || !(vertical > 0) || vertical > horizontal || float.IsInfinity(horizontal)) return false;
            float yaw = Mathf.Atan2(-z.x, x.x), pitch = Mathf.Asin(vertical / horizontal);
            Vector2 expectedX = new Vector2(horizontal * Mathf.Cos(yaw), vertical * Mathf.Sin(yaw));
            Vector2 expectedZ = new Vector2(-horizontal * Mathf.Sin(yaw), vertical * Mathf.Cos(yaw));
            residual = Mathf.Sqrt((x - expectedX).sqrMagnitude + (z - expectedZ).sqrMagnitude) / horizontal;
            pose = new ClassicFidelityPose(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, height * distance / (2 * horizontal));
            return residual <= .025f && pose.IsValid;
        }
    }
}
