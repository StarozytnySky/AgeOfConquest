using System;

namespace Aoc.Prototype
{
    /// <summary>Frame-scoped presentation work budget, shared by repeated refreshes in the same frame.</summary>
    public sealed class ChunkBuildBudget
    {
        private readonly int limit;
        private int frame;
        private bool started;
        public int Used { get; private set; }
        public int Limit => limit;

        /// <summary>Require a positive maximum number of new chunk builds per frame.</summary>
        public ChunkBuildBudget(int limit)
        {
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
            this.limit = limit;
        }

        /// <summary>Start a new budget only when the frame changes.</summary>
        public void Begin(int frame)
        {
            if (started && this.frame == frame) return;
            this.frame = frame; started = true; Used = 0;
        }

        /// <summary>Reserve one build; cache hits do not consume the budget.</summary>
        public bool TryTake()
        {
            if (!started || Used >= limit) return false;
            Used++; return true;
        }
    }
}
