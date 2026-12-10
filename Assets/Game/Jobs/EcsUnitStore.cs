using System;
using System.Collections.Generic;
using Aoc.Simulation;
using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Aoc.Jobs
{
    /// <summary>Complete authoritative state of a single simulation unit, independent of presentation.</summary>
    internal struct AuthoritativeUnit : IComponentData
    {
        public UnitState State;
        public int Slot;
    }

    /// <summary>Use authoritative entity indices directly rather than allocating a second ECS slot world.</summary>
    [BurstCompile]
    internal partial struct AuthoritativeMovementJob : IJobEntity
    {
        [ReadOnly] public NativeArray<MovementInput> Input;
        [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Position> Output;

        /// <summary>Compute one proposed position; Match resolves avoidance before publishing it.</summary>
        public void Execute(in AuthoritativeUnit unit)
        {
            int id = unit.Slot;
            Output[id] = MovementKernel.Advance(Input[id]);
        }
    }

    /// <summary>Explicitly ticked movement system in the same world as the authoritative storage.</summary>
    [DisableAutoCreation]
    public partial class AuthoritativeMovementSystem : SystemBase
    {
        private NativeArray<MovementInput> input;
        private NativeArray<Position> output;
        public bool Completed { get; private set; }

        /// <summary>Compute one snapshot of proposed positions, completing all work before returning.</summary>
        public void RunTick(NativeArray<MovementInput> inputs, NativeArray<Position> outputs)
        {
            input = inputs; output = outputs; Completed = false;
            try { Update(); }
            finally { input = default; output = default; }
            if (!Completed) throw new InvalidOperationException("Authoritative movement system did not complete.");
        }

        /// <summary>Schedule the shared integer kernel over authoritative entities.</summary>
        protected override void OnUpdate()
        {
            Dependency = new AuthoritativeMovementJob { Input = input, Output = output }.ScheduleParallel(Dependency);
            Dependency.Complete();
            Completed = true;
        }
    }

    /// <summary>Owns unit components in a private World. The managed list stores handles only.</summary>
    public sealed class EcsUnitStore : IUnitStore, IMovementBackend
    {
        private readonly World world = new World("AOC authoritative units");
        private readonly List<Entity> entities = new List<Entity>(200);
        private readonly EntityArchetype archetype;
        private bool disposed;
        private int nextId;
        private AuthoritativeMovementSystem movementSystem;
        private NativeArray<MovementInput> inputs;
        private NativeArray<Position> outputs;

        /// <summary>Create an isolated authoritative unit archetype without automatic systems.</summary>
        public EcsUnitStore()
        {
            try { archetype = world.EntityManager.CreateArchetype(typeof(AuthoritativeUnit)); }
            catch { world.Dispose(); throw; }
        }

        public int Count => entities.Count;
        public UnitState this[int index]
        {
            get { CheckAlive(); return world.EntityManager.GetComponentData<AuthoritativeUnit>(entities[index]).State; }
            set
            {
                CheckAlive();
                Entity entity = entities[index];
                var component = world.EntityManager.GetComponentData<AuthoritativeUnit>(entity);
                if (value.Id != component.State.Id) throw new ArgumentException("Cannot change a stable unit ID.");
                component.State = value;
                world.EntityManager.SetComponentData(entity, component);
            }
        }

        /// <summary>Append an authoritative entity and retain its stable simulation handle.</summary>
        public void Add(UnitState state)
        {
            CheckAlive();
            if (state.Id != nextId || nextId == int.MaxValue) throw new ArgumentException("Unit ID must match the next identity.");
            var manager = world.EntityManager;
            Entity entity = manager.CreateEntity(archetype);
            try
            {
                manager.SetComponentData(entity, new AuthoritativeUnit { State = state, Slot = Count });
                entities.Add(entity);
                nextId++;
            }
            catch { manager.DestroyEntity(entity); throw; }
        }

        /// <summary>Destroy a retired authoritative entity and update the moved entity's dense job slot.</summary>
        public void RemoveAtSwap(int index)
        {
            CheckAlive();
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            int last = Count - 1;
            var manager = world.EntityManager;
            manager.DestroyEntity(entities[index]);
            if (index != last)
            {
                Entity moved = entities[last];
                var component = manager.GetComponentData<AuthoritativeUnit>(moved);
                component.Slot = index;
                manager.SetComponentData(moved, component);
                entities[index] = moved;
            }
            entities.RemoveAt(last);
        }

        /// <summary>Run movement against the same authoritative entities, with reusable native buffers.</summary>
        public void Execute(MovementInput[] input, Position[] output, int count)
        {
            CheckAlive();
            if (input == null || output == null) throw new ArgumentNullException(input == null ? nameof(input) : nameof(output));
            if (count != Count || count > input.Length || count > output.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return;
            if (!inputs.IsCreated || inputs.Length < count)
            {
                int capacity = Math.Max(count, inputs.IsCreated ? inputs.Length * 2 : 128);
                var newInput = new NativeArray<MovementInput>(capacity, Allocator.Persistent);
                NativeArray<Position> newOutput;
                try { newOutput = new NativeArray<Position>(capacity, Allocator.Persistent); }
                catch { newInput.Dispose(); throw; }
                if (inputs.IsCreated) inputs.Dispose();
                if (outputs.IsCreated) outputs.Dispose();
                inputs = newInput; outputs = newOutput;
            }
            movementSystem ??= world.GetOrCreateSystemManaged<AuthoritativeMovementSystem>();
            NativeArray<MovementInput>.Copy(input, 0, inputs, 0, count);
            movementSystem.RunTick(inputs, outputs);
            NativeArray<Position>.Copy(outputs, 0, output, 0, count);
        }

        /// <summary>Reject attempts to access a disposed world.</summary>
        private void CheckAlive()
        {
            if (disposed) throw new ObjectDisposedException(nameof(EcsUnitStore));
        }

        /// <summary>Release the private world and its stable handle table.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { world.Dispose(); }
            finally
            {
                if (inputs.IsCreated) inputs.Dispose();
                if (outputs.IsCreated) outputs.Dispose();
                entities.Clear();
            }
        }
    }
}
