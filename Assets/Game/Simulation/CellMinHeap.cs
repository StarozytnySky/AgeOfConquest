using System;

namespace Aoc.Simulation
{
    /// <summary>Reusable indexed binary heap. Equal costs are resolved by cell index.</summary>
    internal sealed class CellMinHeap
    {
        private readonly int[] heap, positions;
        private int[] costs;
        private int count;
        public int Count => count;

        /// <summary>Allocate at most one entry per cell.</summary>
        public CellMinHeap(int capacity)
        {
            heap = new int[capacity]; positions = new int[capacity];
        }

        /// <summary>Reset the queue for a new distance field.</summary>
        public void Reset(int[] distances)
        {
            costs = distances; count = 0; Array.Fill(positions, -1);
        }

        /// <summary>Insert a cell or restore its priority after a distance decrease.</summary>
        public void Decrease(int cell)
        {
            int i = positions[cell];
            if (i < 0) { i = count++; heap[i] = cell; positions[cell] = i; }
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!Less(cell, heap[parent])) break;
                Swap(i, parent); i = parent;
            }
        }

        /// <summary>Remove the cheapest cell, preserving deterministic ties.</summary>
        public int Pop()
        {
            int result = heap[0]; positions[result] = -1;
            if (--count == 0) return result;
            heap[0] = heap[count]; positions[heap[0]] = 0;
            int i = 0;
            while (i * 2 + 1 < count)
            {
                int child = i * 2 + 1;
                if (child + 1 < count && Less(heap[child + 1], heap[child])) child++;
                if (!Less(heap[child], heap[i])) break;
                Swap(i, child); i = child;
            }
            return result;
        }

        /// <summary>Compare priorities, breaking ties by stable index.</summary>
        private bool Less(int a, int b) => costs[a] < costs[b] || costs[a] == costs[b] && a < b;

        /// <summary>Exchange two entries and update their inverse indices.</summary>
        private void Swap(int a, int b)
        {
            int t = heap[a]; heap[a] = heap[b]; heap[b] = t;
            positions[heap[a]] = a; positions[heap[b]] = b;
        }
    }
}
