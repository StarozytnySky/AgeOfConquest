using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Strategic goal considered by the balanced AI planner.</summary>
        private struct AiGoal
        {
            public int Site;
            public bool IsThreat;
            public bool IsTeuton;
            public long Utility;
            public int RequiredPower;
        }

        /// <summary>Group of units acting together, preferably around a hero.</summary>
        private struct AiArmyGroup
        {
            public int Hero;
            public List<int> Members;
            public int Power;
        }

        /// <summary>Rough combat power estimate (type + level proxy). Visible units only.</summary>
        private int EvaluateCombatPower(int faction, IReadOnlyList<int> unitIds)
        {
            int power = 0;
            foreach (int id in unitIds)
            {
                if (!TryGetUnit(id, out UnitState u) || !u.OnField) continue;
                // Simple but better than raw count: heroes and stronger classes count more.
                int basePower = u.ClassId switch
                {
                    ClassicUnitClass.Hero => 40,
                    ClassicUnitClass.GVikingLord => 35,
                    ClassicUnitClass.RPraetorian => 30,
                    ClassicUnitClass.GCavalry => 28,
                    ClassicUnitClass.RCavalry => 26,
                    _ => ClassicCombat.CanAttack(u.ClassId) ? 15 : 5
                };
                power += basePower + (u.Level > 0 ? u.Level * 2 : 0);
            }
            return power;
        }

        /// <summary>Balanced planner: respects fog, coordinates armies, attacks cities and Teuton camps.</summary>
        private void PlanBalancedAi(int faction)
        {
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            if (IsEliminated(faction)) return;

            // Collect free military units and form groups around heroes.
            var freeUnits = new List<int>();
            var heroes = new List<int>();
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.OnField || u.Faction != faction || !ClassicCombat.CanAttack(u.ClassId) || IsWildlife(u.ClassId)) continue;
                if (HasDelegatedTacticalOrder(u.Id) || captureOrders.ContainsKey(u.Id)) continue;
                if (u.ClassId == ClassicUnitClass.Hero) heroes.Add(u.Id);
                else freeUnits.Add(u.Id);
            }

            var groups = new List<AiArmyGroup>();
            foreach (int hero in heroes)
            {
                var members = new List<int> { hero };
                // Attach nearby free units to this hero (simple proximity grouping).
                for (int k = freeUnits.Count - 1; k >= 0; k--)
                {
                    int id = freeUnits[k];
                    if (!TryGetUnit(id, out var unit) || !TryGetUnit(hero, out var h)) continue;
                    if (unit.Position.DistanceSquared(h.Position) < 8000L * 8000L)
                    {
                        members.Add(id);
                        freeUnits.RemoveAt(k);
                    }
                }
                groups.Add(new AiArmyGroup { Hero = hero, Members = members, Power = EvaluateCombatPower(faction, members) });
            }
            // Remaining free units form loose groups if enough of them.
            if (freeUnits.Count >= 4)
                groups.Add(new AiArmyGroup { Hero = -1, Members = freeUnits, Power = EvaluateCombatPower(faction, freeUnits) });

            if (groups.Count == 0) return;

            // Generate goals from known (fog-respecting) information only.
            var goals = new List<AiGoal>();
            for (int site = 0; site < settlements.Count; site++)
            {
                if (!TryGetKnownSettlement(faction, site, out SettlementState known, out bool current)) continue;
                if (!current && Fog != null) continue; // only fully known when fog is on
                bool hostile = known.Owner >= 0 && IsHostile(faction, known.Owner);
                bool neutral = known.Owner < 0;
                if (!hostile && !neutral) continue;
                bool isCity = IsTownHall(known.Kind);
                long utility = isCity ? 1000 : 400;
                if (neutral) utility += 200;
                if (hostile) utility += 600;
                goals.Add(new AiGoal { Site = site, IsThreat = false, IsTeuton = false, Utility = utility, RequiredPower = isCity ? 80 : 40 });
            }

            // Teuton camps (if visible / known).
            for (int c = 0; c < TeutonCampCount; c++)
            {
                var camp = TeutonCampAt(c);
                if (Fog != null && Fog.At(faction, camp.Position) != FogState.Visible) continue;
                goals.Add(new AiGoal { Site = -1, IsThreat = false, IsTeuton = true, Utility = 700, RequiredPower = 50 });
            }

            if (goals.Count == 0)
            {
                // Scout if nothing known.
                var scoutPos = new Position((faction % 2 == 0 ? 1 : -1) * World.HalfWidth / 3, (Tick % 5 - 2) * World.HalfDepth / 4);
                foreach (var g in groups)
                    if (g.Members.Count > 0) QueueTacticalGround(faction, g.Members, TacticalOrderMode.AttackMove, scoutPos, false, g.Hero);
                return;
            }

            // Assign strongest available groups to highest-utility goals that they can reasonably take.
            goals.Sort((a, b) => b.Utility.CompareTo(a.Utility));
            var used = new HashSet<int>();
            foreach (var goal in goals)
            {
                AiArmyGroup? best = null;
                foreach (var g in groups)
                {
                    if (used.Contains(g.Hero) || g.Power < goal.RequiredPower * 6 / 10) continue;
                    best = g;
                    break;
                }
                if (best == null) continue;
                used.Add(best.Value.Hero);
                if (goal.IsTeuton)
                {
                    // Simple move toward a Teuton camp (first visible one for now).
                    for (int c = 0; c < TeutonCampCount; c++)
                    {
                        var camp = TeutonCampAt(c);
                        if (Fog == null || Fog.At(faction, camp.Position) == FogState.Visible)
                        {
                            QueueTacticalGround(faction, best.Value.Members, TacticalOrderMode.AttackMove, camp.Position, false, best.Value.Hero);
                            break;
                        }
                    }
                }
                else
                {
                    QueueCapture(faction, best.Value.Members, goal.Site);
                }
            }
        }
    }
}
