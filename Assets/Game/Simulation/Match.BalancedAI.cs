using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private struct AiGoal
        {
            public int Site;
            public int TeutonCamp;
            public bool IsThreat;
            public int ThreatUnit;
            public long Utility;
            public int RequiredPower;
            public Position Position;
        }

        private struct AiArmyGroup
        {
            public int Hero;
            public List<int> Members;
            public int Power;
            public Position Center;
        }

        private int EvaluateCombatPower(int faction, IReadOnlyList<int> unitIds)
        {
            int power = 0;
            foreach (int id in unitIds)
            {
                if (!TryGetUnit(id, out UnitState u) || !u.OnField) continue;
                if (u.Faction != faction && !CanSeeUnit(faction, u)) continue;
                int basePower = u.ClassId switch
                {
                    ClassicUnitClass.Hero => 45,
                    ClassicUnitClass.GVikingLord => 38,
                    ClassicUnitClass.RPraetorian => 32,
                    ClassicUnitClass.GHorseman => 30,
                    ClassicUnitClass.RScout => 28,
                    ClassicUnitClass.GArcher => 22,
                    ClassicUnitClass.RArcher => 20,
                    _ => ClassicCombat.CanAttack(u.ClassId) ? 16 : 6
                };
                int expBonus = u.Experience > 0 ? u.Experience / 50 : 0;
                power += basePower + expBonus;
            }
            return power;
        }

        private void PlanBalancedAi(int faction)
        {
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            if (IsEliminated(faction)) return;

            var freeUnits = new List<int>();
            var heroes = new List<int>();
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.OnField || u.Faction != faction || !ClassicCombat.CanAttack(u.ClassId) || IsWildlife(u.ClassId)) continue;
                if (HasDelegatedTacticalOrder(u.Id) || captureOrders.ContainsKey(u.Id) || structureAttacks.ContainsKey(u.Id)) continue;
                if (u.ClassId == ClassicUnitClass.Hero) heroes.Add(u.Id);
                else freeUnits.Add(u.Id);
            }

            var groups = new List<AiArmyGroup>();
            foreach (int hero in heroes)
            {
                if (!TryGetUnit(hero, out var h)) continue;
                var members = new List<int> { hero };
                for (int k = freeUnits.Count - 1; k >= 0; k--)
                {
                    int id = freeUnits[k];
                    if (!TryGetUnit(id, out var unit)) continue;
                    if (unit.Position.DistanceSquared(h.Position) < 9000L * 9000L)
                    {
                        members.Add(id);
                        freeUnits.RemoveAt(k);
                    }
                }
                groups.Add(new AiArmyGroup
                {
                    Hero = hero,
                    Members = members,
                    Power = EvaluateCombatPower(faction, members),
                    Center = h.Position
                });
            }
            if (freeUnits.Count >= 5)
            {
                groups.Add(new AiArmyGroup
                {
                    Hero = -1,
                    Members = new List<int>(freeUnits),
                    Power = EvaluateCombatPower(faction, freeUnits),
                    Center = freeUnits.Count > 0 && TryGetUnit(freeUnits[0], out var first) ? first.Position : default
                });
            }

            if (groups.Count == 0) return;

            var goals = new List<AiGoal>();

            // Defense goals
            for (int site = 0; site < settlements.Count; site++)
            {
                if (settlements[site].Owner != faction) continue;
                int threatUnit = -1;
                int threatPower = 0;
                long nearest = long.MaxValue;
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (!u.OnField || !IsHostile(faction, u.Faction) || !CanSeeUnit(faction, u) || !ClassicCombat.CanAttack(u.ClassId)) continue;
                    long d = u.Position.DistanceSquared(settlements[site].Position);
                    if (d > 14000L * 14000L) continue;
                    threatPower += 16;
                    if (d < nearest) { nearest = d; threatUnit = u.Id; }
                }
                if (threatUnit >= 0)
                {
                    goals.Add(new AiGoal
                    {
                        Site = site,
                        IsThreat = true,
                        ThreatUnit = threatUnit,
                        Utility = 1200 + threatPower * 2,
                        RequiredPower = threatPower + 30,
                        Position = settlements[site].Position
                    });
                }
            }

            // Settlement goals (fog-respecting)
            for (int site = 0; site < settlements.Count; site++)
            {
                if (!TryGetKnownSettlement(faction, site, out SettlementState known, out bool current)) continue;
                if (Fog != null && !current) continue;
                if (known.Owner == faction) continue;
                bool hostile = known.Owner >= 0 && IsHostile(faction, known.Owner);
                bool neutral = known.Owner < 0;
                if (!hostile && !neutral) continue;

                bool isTown = IsTownHall(known.Kind);
                bool isVillage = known.Kind == SettlementKind.Village;
                long utility = isTown ? 900 : isVillage ? 350 : 500;
                if (hostile) utility += 500;
                if (neutral) utility += 150;

                long bestDist = long.MaxValue;
                foreach (var g in groups)
                    bestDist = System.Math.Min(bestDist, g.Center.DistanceSquared(known.Position));
                utility -= bestDist / 200000;

                goals.Add(new AiGoal
                {
                    Site = site,
                    Utility = utility,
                    RequiredPower = isTown ? 90 : isVillage ? 35 : 50,
                    Position = known.Position
                });
            }

            // Teuton camps
            for (int c = 0; c < TeutonCampCount; c++)
            {
                var camp = TeutonCampAt(c);
                if (Fog != null && Fog.At(faction, camp.Position) != FogState.Visible) continue;
                if (camp.Owner == faction) continue;
                long utility = 650;
                long bestDist = long.MaxValue;
                foreach (var g in groups)
                    bestDist = System.Math.Min(bestDist, g.Center.DistanceSquared(camp.Position));
                utility -= bestDist / 250000;
                goals.Add(new AiGoal
                {
                    TeutonCamp = c,
                    Utility = utility,
                    RequiredPower = 45,
                    Position = camp.Position
                });
            }

            // Scouting when fog is active and little is known
            if (Fog != null)
            {
                int explored = Fog.ExploredCells(faction);
                if (explored < 40) // low absolute threshold as simple proxy
                {
                    goals.Add(new AiGoal
                    {
                        Utility = 180,
                        RequiredPower = 15,
                        Position = new Position(
                            (faction % 2 == 0 ? 1 : -1) * World.HalfWidth / 3,
                            ((Tick / 25) % 5 - 2) * World.HalfDepth / 4)
                    });
                }
            }

            if (goals.Count == 0) return;

            // Difficulty aggression modifier
            float aggression = profile.MaxAttentionPoints switch
            {
                <= 2 => 0.75f,
                <= 4 => 1.0f,
                <= 9 => 1.15f,
                _ => 1.3f
            };
            for (int i = 0; i < goals.Count; i++)
            {
                var g = goals[i];
                g.Utility = (long)(g.Utility * aggression);
                goals[i] = g;
            }

            goals.Sort((a, b) => b.Utility.CompareTo(a.Utility));

            var assigned = new HashSet<int>();
            int maxParallel = System.Math.Max(1, profile.MaxAttentionPoints / 2);
            int assignedCount = 0;

            foreach (var goal in goals)
            {
                if (assignedCount >= maxParallel) break;

                AiArmyGroup? chosen = null;
                foreach (var grp in groups)
                {
                    int key = grp.Hero >= 0 ? grp.Hero : (grp.Members.Count > 0 ? grp.Members[0] : -1);
                    if (key < 0 || assigned.Contains(key)) continue;
                    if (grp.Power < goal.RequiredPower * 7 / 10) continue;
                    chosen = grp;
                    break;
                }
                if (chosen == null) continue;

                int keyChosen = chosen.Value.Hero >= 0 ? chosen.Value.Hero : chosen.Value.Members[0];
                assigned.Add(keyChosen);
                assignedCount++;

                if (goal.IsThreat && goal.ThreatUnit >= 0)
                {
                    QueueTacticalAttack(faction, chosen.Value.Members, goal.ThreatUnit, hero: chosen.Value.Hero);
                }
                else if (goal.TeutonCamp >= 0)
                {
                    QueueTacticalGround(faction, chosen.Value.Members, TacticalOrderMode.AttackMove, goal.Position, false, chosen.Value.Hero);
                }
                else if (goal.Site >= 0)
                {
                    if (!QueueCapture(faction, chosen.Value.Members, goal.Site))
                        QueueTacticalGround(faction, chosen.Value.Members, TacticalOrderMode.AttackMove, goal.Position, false, chosen.Value.Hero);
                }
                else
                {
                    QueueTacticalGround(faction, chosen.Value.Members, TacticalOrderMode.AttackMove, goal.Position, false, chosen.Value.Hero);
                }
            }
        }
    }
}
