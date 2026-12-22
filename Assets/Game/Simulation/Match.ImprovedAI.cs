using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>
    /// Improved AI planner approximating original Celtic Kings GAIKA system.
    /// Based on CalcGAIKAPriority.vs, AI.INI profiles, EvalRecruit.vs patterns,
    /// and squad grouping behavior extracted from the original engine.
    /// </summary>
    public sealed partial class Match
    {
        private int EvaluateUnitPower(UnitState u)
        {
            if (!u.Alive || !ClassicCombat.CanAttack(u.ClassId)) return 0;
            int basePower = u.ClassId switch
            {
                ClassicUnitClass.Hero => 45,
                ClassicUnitClass.GVikingLord => 40,
                ClassicUnitClass.GHorseman or ClassicUnitClass.RScout => 22,
                ClassicUnitClass.GArcher or ClassicUnitClass.RArcher => 18,
                ClassicUnitClass.GAxeman => 16,
                ClassicUnitClass.GSwordsman or ClassicUnitClass.RHastatus => 14,
                ClassicUnitClass.GSpearman or ClassicUnitClass.RPrinciple => 13,
                ClassicUnitClass.RPraetorian => 28,
                _ => 10
            };
            if (u.Experience >= ClassicProgression.ExperienceB) basePower = basePower * 5 / 4;
            return basePower;
        }

        private int EvaluateGroupPower(List<int> group)
        {
            int power = 0;
            foreach (int id in group)
                if (TryGetUnit(id, out var u)) power += EvaluateUnitPower(u);
            return power;
        }

        /// <summary>
        /// Adapted from original CalcGAIKAPriority.vs
        /// nPriority = 450000 - 2 * (nODist + 2 * nADist) with distance penalties and type multipliers.
        /// </summary>
        private int ChooseImprovedAiObjective(int faction, Position origin, HashSet<int> reserved, int groupPower)
        {
            int best = -1;
            long highest = 0;
            int scale = ClassicUnitCatalog.ReferenceDistance(8, NativePlan != null);

            for (int site = 0; site < settlements.Count; site++)
            {
                if (reserved != null && reserved.Contains(site)) continue;
                if (!TryGetKnownSettlement(faction, site, out var known, out _) ||
                    known.Owner >= 0 && !IsHostile(faction, known.Owner)) continue;

                long armyDist = (long)Math.Sqrt(origin.DistanceSquared(known.Position)) * 8 / scale;
                long ownDist = long.MaxValue;
                long enemyDist = long.MaxValue;

                for (int i = 0; i < settlements.Count; i++)
                {
                    if (!TryGetKnownSettlement(faction, i, out var other, out _) || other.Owner < 0 || !IsTownHall(other.Kind)) continue;
                    long d = (long)Math.Sqrt(other.Position.DistanceSquared(known.Position)) * 8 / scale;
                    if (other.Owner == faction) ownDist = Math.Min(ownDist, d);
                    else if (IsHostile(faction, other.Owner)) enemyDist = Math.Min(enemyDist, d);
                }
                if (ownDist == long.MaxValue) ownDist = armyDist;

                // Original formula
                long score = Math.Max(1L, 450000 - 2 * (ownDist + 2 * armyDist));
                if (ownDist > 8000 && enemyDist > 7000 && armyDist > 6000) score = score * 2 / 3;
                if (ownDist > 11000 && enemyDist > 9000 && armyDist > 8000) score = score * 2 / 3;

                // Type multipliers from original (nMul/nDiv)
                if (IsTownHall(known.Kind)) score = score * 4 / 3;
                else if (known.Kind == SettlementKind.Village) score = score * 5 / 4;
                else if (ClassicEconomy.IsOutpost(known.Kind)) score = score / 2;

                // Power gate – original avoided committing weak forces
                int required = IsTownHall(known.Kind) ? 90 : 45;
                if (groupPower < required) score = score / 4;

                // Early game bias: prefer closer, weaker targets
                if (groupPower < 70 && armyDist > 10000) score = score / 2;

                if (score > highest && (navigation == null || TryCaptureApproach(origin, site, out _)))
                {
                    highest = score;
                    best = site;
                }
            }
            return best;
        }

        private List<List<int>> FormAiArmyGroups(int faction, List<int> army)
        {
            var groups = new List<List<int>>();
            var used = new HashSet<int>();

            // Heroes form cores (original squad behavior)
            foreach (int id in army)
            {
                if (used.Contains(id)) continue;
                if (!TryGetUnit(id, out var u) || u.ClassId != ClassicUnitClass.Hero) continue;

                var group = new List<int> { id };
                used.Add(id);
                Position center = u.Position;

                foreach (int other in army)
                {
                    if (used.Contains(other)) continue;
                    if (!TryGetUnit(other, out var ou)) continue;
                    // ~8 km grouping radius (practical approximation of original squad cohesion)
                    if (center.DistanceSquared(ou.Position) < 7500L * 7500L)
                    {
                        group.Add(other);
                        used.Add(other);
                    }
                }

                int power = EvaluateGroupPower(group);
                if (group.Count >= 4 || power >= 70)
                    groups.Add(group);
            }

            // Remaining units as secondary groups if large enough
            var free = new List<int>();
            foreach (int id in army)
                if (!used.Contains(id)) free.Add(id);

            if (free.Count >= 6 && EvaluateGroupPower(free) >= 50)
                groups.Add(free);

            return groups;
        }

        /// <summary>
        /// Main improved planner. Call from PlanClassicOpponent.
        /// Emphasizes build-up, power thresholds, and original priority formula.
        /// </summary>
        private void PlanImprovedClassicOpponent(int faction, bool strategy, bool recruit)
        {
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            if (IsEliminated(faction)) return;

            // Economy always runs (original EconomyMonitor cadence)
            if (InfrastructureEnabled)
                PlanAiSettlementEconomy(faction);

            var army = new List<int>();
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.OnField || u.Faction != faction || IsWildlife(u.ClassId) || IsWaterUnit(u.ClassId)) continue;
                if (!ClassicCombat.CanAttack(u.ClassId) && u.ClassId != ClassicUnitClass.Hero) continue;
                army.Add(u.Id);
            }

            if (recruit)
            {
                var towns = new List<int>();
                for (int s = 0; s < settlements.Count; s++)
                    if (settlements[s].Owner == faction && IsTownHall(settlements[s].Kind))
                        towns.Add(s);
                if (towns.Count > 0)
                    PlanAiProduction(faction, towns[0], towns, profile, false);
            }

            if (!strategy || army.Count < 3) return;

            var groups = FormAiArmyGroups(faction, army);
            if (groups.Count == 0) return;

            // Attention limit from original AIV_MaxAttentionPoints
            int attention = Math.Max(1, profile.MaxAttentionPoints / 2);
            int assigned = 0;

            foreach (var group in groups)
            {
                if (assigned >= attention) break;
                int power = EvaluateGroupPower(group);
                if (power < 40) continue; // too weak – stay and build

                Position origin = units[unitSlots[group[0]]].Position;
                int goal = ChooseImprovedAiObjective(faction, origin, null, power);

                if (goal >= 0)
                {
                    QueueCapture(faction, group, goal);
                    assigned++;
                }
            }
        }
    }
}
