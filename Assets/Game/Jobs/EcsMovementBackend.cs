using System;
using Aoc.Simulation;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace Aoc.Jobs
{
    /// <summary>One persistent ECS scratch slot per dense movement index.</summary>
    internal struct EcsMovementSlot : IComponentData
    {
        public int Index;
    }

    /// <summary>Resolve the movement slice in parallel; slots write unique output indices.</summary>
    [BurstCompile]
    internal partial struct EcsMoveJob : IJobEntity
    {
        [ReadOnly] public NativeArray<MovementInput> Inputs;
        [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Position> Outputs;
        public int Count;

        /// <summary>Update the entity's position and publish the result for the authoritative match.</summary>
        public void Execute(in EcsMovementSlot slot)
        {
            if (slot.Index >= Count) return;
            Outputs[slot.Index] = MovementKernel.Advance(Inputs[slot.Index]);
        }
    }

    /// <summary>Manually ticked system; never registers in the default presentation player loop.</summary>
    [DisableAutoCreation]
    public partial class EcsMovementSystem : SystemBase
    {
        private NativeArray<MovementInput> inputs;
        private NativeArray<Position> outputs;
        private int count;
        public bool Completed { get; private set; }

        /// <summary>Bind the current tick's persistent buffers before the group update.</summary>
        public void Bind(NativeArray<MovementInput> input, NativeArray<Position> output, int length)
        {
            inputs = input;
            outputs = output;
            count = length;
            Completed = false;
        }

        /// <summary>Clear borrowed handles after completing the movement tick.</summary>
        public void Unbind()
        {
            inputs = default;
            outputs = default;
            count = 0;
        }

        /// <summary>Schedule the component query and complete it before Match publishes positions.</summary>
        protected override void OnUpdate()
        {
            if (count == 0) return;
            Dependency = new EcsMoveJob { Inputs = inputs, Outputs = outputs, Count = count }
                .ScheduleParallel(Dependency);
            Dependency.Complete();
            Completed = true;
        }
    }

    /// <summary>Private fixed-tick group for the isolated migration slice.</summary>
    [DisableAutoCreation]
    public partial class EcsMovementGroup : ComponentSystemGroup { }

    /// <summary>Experimental ECS movement adapter. Match still owns the full game state;
    /// persistent entities store only dense input indices and are not tied to visual GameObjects.</summary>
    public sealed class EcsMovementBackend : IMovementBackend
    {
        private readonly World world;
        private readonly EcsMovementSystem system;
        private readonly EcsMovementGroup group;
        private readonly EntityArchetype archetype;
        private NativeArray<MovementInput> inputs;
        private NativeArray<Position> outputs;
        private int capacity;
        private bool disposed;

        /// <summary>Create an isolated world without inserting it into Unity's player loop.</summary>
        public EcsMovementBackend()
        {
            world = new World("AOC movement slice");
            try
            {
                archetype = world.EntityManager.CreateArchetype(typeof(EcsMovementSlot));
                system = world.GetOrCreateSystemManaged<EcsMovementSystem>();
                group = world.GetOrCreateSystemManaged<EcsMovementGroup>();
                group.AddSystemToUpdateList(system);
                group.SortSystems();
            }
            catch
            {
                world.Dispose();
                throw;
            }
        }

        /// <summary>Execute exactly one movement slice, preserving stable input/output order.</summary>
        public void Execute(MovementInput[] input, Position[] output, int count)
        {
            if (disposed) throw new ObjectDisposedException(nameof(EcsMovementBackend));
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (count < 0 || count > input.Length || count > output.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return;

            EnsureCapacity(count);
            NativeArray<MovementInput>.Copy(input, 0, inputs, 0, count);
            system.Bind(inputs, outputs, count);
            try
            {
                group.Update();
                if (!system.Completed)
                    throw new InvalidOperationException("The ECS movement system did not finish its tick. Check the Unity Console.");
                NativeArray<Position>.Copy(outputs, 0, output, 0, count);
            }
            finally
            {
                system.Unbind();
            }
        }

        /// <summary>Grow slot entities and persistent buffers only when the high-water mark increases.</summary>
        private void EnsureCapacity(int count)
        {
            if (capacity >= count) return;
            int next = (int)Math.Max(count, Math.Min(int.MaxValue, Math.Max(128L, (long)capacity * 2)));
            NativeArray<MovementInput> newInputs = default;
            NativeArray<Position> newOutputs = default;
            try
            {
                newInputs = new NativeArray<MovementInput>(next, Allocator.Persistent,
                    NativeArrayOptions.UninitializedMemory);
                newOutputs = new NativeArray<Position>(next, Allocator.Persistent,
                    NativeArrayOptions.UninitializedMemory);
                using (var created = new NativeArray<Entity>(next - capacity, Allocator.Temp))
                {
                    var manager = world.EntityManager;
                    manager.CreateEntity(archetype, created);
                    for (int i = 0; i < created.Length; i++)
                        manager.SetComponentData(created[i], new EcsMovementSlot { Index = capacity + i });
                }
            }
            catch
            {
                if (newInputs.IsCreated) newInputs.Dispose();
                if (newOutputs.IsCreated) newOutputs.Dispose();
                // A failed structural change may have created only some slots; do not reuse this world.
                Dispose();
                throw;
            }

            if (inputs.IsCreated) inputs.Dispose();
            if (outputs.IsCreated) outputs.Dispose();
            inputs = newInputs;
            outputs = newOutputs;
            capacity = next;
        }

        /// <summary>Dispose the private world and its buffers; repeated calls are harmless.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                if (world.IsCreated) world.Dispose();
            }
            finally
            {
                if (inputs.IsCreated) inputs.Dispose();
                if (outputs.IsCreated) outputs.Dispose();
            }
        }
    }
}
