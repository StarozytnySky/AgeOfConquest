using System;

namespace Aoc.Simulation
{
    /// <summary>Immutable movement input resolved from the beginning-of-phase state.</summary>
    public struct MovementInput
    {
        public Position From, To;
        public int Speed;
    }

    /// <summary>Shared integer-only movement rule for managed and native jobs.</summary>
    public static class MovementKernel
    {
        /// <summary>Advance within a Euclidean integer movement budget, independent of heading.</summary>
        public static Position Advance(MovementInput input)
        {
            if (input.Speed <= 0) return input.From;
            long dx = (long)input.To.X - input.From.X, dz = (long)input.To.Z - input.From.Z;
            long ax = Math.Abs(dx), az = Math.Abs(dz);
            long length = LengthCeiling(dx, dz);
            if (length <= input.Speed) return input.To;
            int x = (int)(dx * input.Speed / length);
            int z = (int)(dz * input.Speed / length);
            if (x == 0 && z == 0)
            {
                // A one-millimeter budget must still make progress on an integer diagonal.
                if (ax >= az) x = dx < 0 ? -1 : 1;
                else z = dz < 0 ? -1 : 1;
            }
            return new Position(input.From.X + x, input.From.Z + z);
        }

        /// <summary>Return a conservative integer Euclidean length for coordinate differences.
        /// Correct the floating-point seed with integer comparisons so managed and Burst agree.
        /// Extremely wide public endpoints are scaled before squaring to avoid overflow.</summary>
        internal static long LengthCeiling(long dx, long dz)
        {
            ulong ax = (ulong)Math.Abs(dx), az = (ulong)Math.Abs(dz);
            if (ax == 0) return (long)az;
            if (az == 0) return (long)ax;
            bool wide = ax > int.MaxValue || az > int.MaxValue;
            if (wide) { ax = (ax + 1) >> 1; az = (az + 1) >> 1; }
            ulong squared = ax * ax + az * az;
            ulong root = (ulong)Math.Sqrt((double)squared);
            while (root * root > squared) root--;
            while ((root + 1) * (root + 1) <= squared) root++;
            if (root * root != squared) root++;
            return (long)(wide ? root * 2 : root);
        }

    }

    /// <summary>Computes positions only; Match retains sole ownership of game state.</summary>
    public interface IMovementBackend : IDisposable
    {
        void Execute(MovementInput[] input, Position[] output, int count);
    }

    public sealed class ManagedMovementBackend : IMovementBackend
    {
        public void Execute(MovementInput[] input, Position[] output, int count)
        {
            for (int i = 0; i < count; i++) output[i] = MovementKernel.Advance(input[i]);
        }

        public void Dispose() { }
    }
}
