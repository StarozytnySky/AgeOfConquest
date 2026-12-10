using System;
using Aoc.Simulation;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace Aoc.Jobs
{
    /// <summary>Parallel movement kernel with persistent buffers; no game state is owned by jobs.</summary>
    public sealed class BurstMovementBackend : IMovementBackend
    {
        private NativeArray<MovementInput> inputs;
        private NativeArray<Position> outputs;
        private bool disposed;

        [BurstCompile]
        private struct MoveJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<MovementInput> Inputs;
            [WriteOnly] public NativeArray<Position> Outputs;

            public void Execute(int index) => Outputs[index] = MovementKernel.Advance(Inputs[index]);
        }

        public void Execute(MovementInput[] input, Position[] output, int count)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BurstMovementBackend));
            if (count < 0 || count > input.Length || count > output.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return;
            EnsureCapacity(count);
            NativeArray<MovementInput>.Copy(input, 0, inputs, 0, count);
            new MoveJob { Inputs = inputs, Outputs = outputs }.Schedule(count, 64).Complete();
            NativeArray<Position>.Copy(outputs, 0, output, 0, count);
        }

        private void EnsureCapacity(int count)
        {
            if (inputs.IsCreated && outputs.IsCreated && inputs.Length >= count && outputs.Length >= count) return;
            ReleaseBuffers();
            int capacity = Math.Max(128, count);
            inputs = new NativeArray<MovementInput>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            try
            {
                outputs = new NativeArray<Position>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            }
            catch
            {
                ReleaseBuffers();
                throw;
            }
        }

        private void ReleaseBuffers()
        {
            if (inputs.IsCreated) inputs.Dispose();
            if (outputs.IsCreated) outputs.Dispose();
            inputs = default;
            outputs = default;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ReleaseBuffers();
        }
    }
}
