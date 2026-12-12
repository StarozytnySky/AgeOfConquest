using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Source-backed Teuton tent parameters and an isolated roster lifecycle. Integration with neutral combat is pending.</summary>
    public sealed class ClassicTeutonCamp
    {
        public const int MaximumHealth = 15000, Sight = 900, InitialArmy = 40, CapturedArmy = 20, ActiveArmy = 12;
        public const int SpawnIntervalSeconds = 16, SpawnGroupSize = 2, InsideFood = 10, FeedingIntervalSeconds = 20;
        private readonly SortedDictionary<int, bool> roster = new SortedDictionary<int, bool>();
        private int elapsed = SpawnIntervalSeconds * InitialArmy / 2;
        public int Owner { get; private set; } = -1;
        public int Capacity { get; private set; } = InitialArmy;
        public int Count => roster.Count;
        public int OutsideCount { get; private set; }
        public int InsideCount => Count - OutsideCount;

        /// <summary>Advance the original strict two-unit spawn threshold once per simulated second. The caller creates units and supplies stable identities.</summary>
        public int AdvanceSecond(Func<int> spawn)
        {
            if (spawn == null) throw new ArgumentNullException(nameof(spawn));
            int created = 0;
            while (elapsed > SpawnIntervalSeconds * SpawnGroupSize)
            {
                elapsed -= SpawnIntervalSeconds * SpawnGroupSize;
                for (int i = 0; i < SpawnGroupSize && Count < Capacity; i++)
                {
                    int id = spawn();
                    if (id < 0 || roster.ContainsKey(id)) continue;
                    roster.Add(id,false); created++;
                }
            }
            elapsed++;
            return created;
        }

        /// <summary>Choose the first sheltered unit for an active patrol, respecting the original active-army cap.</summary>
        public int DeployNext()
        {
            if (OutsideCount >= ActiveArmy) return -1;
            int selected = -1;
            foreach (var pair in roster) if (!pair.Value) { selected = pair.Key; break; }
            if (selected < 0) return -1;
            roster[selected] = true; OutsideCount++; return selected;
        }

        /// <summary>Return an existing patrol member to shelter without spawning a duplicate.</summary>
        public bool Return(int id)
        {
            if (!roster.TryGetValue(id,out bool outside) || !outside) return false;
            roster[id] = false; OutsideCount--; return true;
        }

        /// <summary>Retire a dead unit, retaining the camp's respawn clock.</summary>
        public bool Retire(int id)
        {
            if (!roster.TryGetValue(id,out bool outside)) return false;
            roster.Remove(id); if (outside) OutsideCount--; return true;
        }

        /// <summary>Capture only after all camp units are gone and no friendly military is nearby. The caller validates the enemy faction.</summary>
        public bool TryCapture(int enemy, bool friendlyMilitaryNearby)
        {
            if (enemy < 0 || enemy >= Match.MaximumPlayers || enemy == Owner || friendlyMilitaryNearby || Count != 0) return false;
            Owner = enemy; Capacity = CapturedArmy; return true;
        }
    }
}
