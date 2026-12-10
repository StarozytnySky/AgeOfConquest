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
        /// <summary>Advance by at most the integer Manhattan speed, without stalling on a diagonal.</summary>
        public static Position Advance(MovementInput input)
        {
            if (input.Speed <= 0) return input.From;
            long dx = (long)input.To.X - input.From.X, dz = (long)input.To.Z - input.From.Z;
            long ax = dx < 0 ? -dx : dx, az = dz < 0 ? -dz : dz;
            long length = ax + az;
            if (length <= input.Speed) return input.To;
            int x = (int)(dx * input.Speed / length);
            int z = (int)(dz * input.Speed / length);
            if (x == 0 && z == 0)
            {
                if (ax >= az) x = dx < 0 ? -1 : 1;
                else z = dz < 0 ? -1 : 1;
            }
            return new Position(input.From.X + x, input.From.Z + z);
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
