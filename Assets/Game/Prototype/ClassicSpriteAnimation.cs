using UnityEngine;
using Aoc.Simulation;

namespace Aoc.Prototype
{
    public enum ClassicSpritePose { Idle, Walk, Attack }

    /// <summary>Presentation-only sampled timeline; original reference durations, not simulation balance.</summary>
    public static class ClassicSpriteAnimation
    {
        public const int Directions = 8, PosesPerKind = 8, Cell = 96, AtlasWidth = 2048, AtlasHeight = 4096;
        public const int WalkMilliseconds = 825, AttackMilliseconds = 1065, AttackActionMilliseconds = 639;

        /// <summary>Quantize a screen-space vector to eight directions; zero retains the previous heading.</summary>
        public static int Direction(Vector2 delta, int previous)
        {
            if (delta.sqrMagnitude < .000001f) return previous & 7;
            return Mathf.RoundToInt(Mathf.Atan2(delta.x, delta.y) * 4f / Mathf.PI) & 7;
        }

        /// <summary>Return the atlas pose index from elapsed authoritative ticks; no frame-rate dependence.</summary>
        public static int Pose(ClassicSpritePose state, int ticks)
        {
            long ms = (long)Mathf.Max(0, ticks) * 1000 / Match.TicksPerSecond;
            if (state == ClassicSpritePose.Walk) return 2 + (int)(ms % WalkMilliseconds * 4 / WalkMilliseconds);
            if (state == ClassicSpritePose.Attack) return ms < AttackActionMilliseconds ? 6 : 7;
            return (int)(ms % 1200 / 600);
        }

        /// <summary>Convert top-down authoring coordinates to padded bottom-up texture UVs.</summary>
        public static Vector4 Frame(UnitKind kind, int direction, int pose) => Frame(kind, 0, direction, pose);

        /// <summary>Select the provisional nation by faction; the authoritative civilization model is deferred to CK-13.</summary>
        public static Vector4 Frame(UnitKind kind, int faction, int direction, int pose)
        {
            int row = Mathf.Clamp((int)kind, 0, 4) * PosesPerKind + Mathf.Clamp(pose, 0, PosesPerKind - 1);
            int column = (faction == 1 ? Directions : 0) + (direction & 7);
            return new Vector4((column * Cell + .5f) / AtlasWidth,
                (AtlasHeight - (row+1)*Cell + .5f) / AtlasHeight, (Cell-1f)/AtlasWidth, (Cell-1f)/AtlasHeight);
        }
    }
}
