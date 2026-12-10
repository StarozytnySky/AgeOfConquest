using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Exclusive authoritative unit storage with dense slots and stable simulation IDs.</summary>
    public interface IUnitStore : IDisposable
    {
        int Count { get; }
        UnitState this[int index] { get; set; }
        void Add(UnitState state);
        /// <summary>Remove a dense slot and move the last slot into it, without reusing identities.</summary>
        void RemoveAtSwap(int index);
    }

    /// <summary>Engine-independent reference storage for headless tests and fallback.</summary>
    public sealed class ManagedUnitStore : IUnitStore
    {
        private readonly List<UnitState> states = new List<UnitState>(200);
        private int nextId;
        public int Count => states.Count;
        public UnitState this[int index]
        {
            get => states[index];
            set
            {
                if (value.Id != states[index].Id) throw new ArgumentException("Cannot change a stable unit ID.");
                states[index] = value;
            }
        }

        /// <summary>Append a unit with the next never-reused identity.</summary>
        public void Add(UnitState state)
        {
            if (state.Id != nextId || nextId == int.MaxValue) throw new ArgumentException("Unit ID must match the next identity.");
            states.Add(state);
            nextId++;
        }

        /// <summary>Retire one slot by moving the last state into it, without changing either identity.</summary>
        public void RemoveAtSwap(int index)
        {
            if ((uint)index >= (uint)states.Count) throw new ArgumentOutOfRangeException(nameof(index));
            int last = states.Count - 1;
            if (index != last) states[index] = states[last];
            states.RemoveAt(last);
        }

        /// <summary>Release stored states when the owning match ends.</summary>
        public void Dispose() => states.Clear();
    }
}
