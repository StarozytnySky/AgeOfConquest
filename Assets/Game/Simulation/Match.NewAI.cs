using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>
    /// Age of Conquest AI – full map vision, recruitment, city management, coordinated armies.
    /// </summary>
    public sealed partial class Match
    {
        private struct NewAiGoal
        {
            public int Site;
            public int TeutonCamp;
            public bool IsThreat;
            public int ThreatUnit;
            public long Priority;
            public int MinPower;
            public Position Position;
        }

        private struct NewAiGroup
        {
            public int Hero;
            public List<int> Units;
            public int Power;
            public Position Center;
        }

        private int NewAiPower(IReadOnlyList<int> ids)
        {
            int p = 0;
            foreach (int id in ids)
            {
                if (!TryGetUnit(id, out var u) || !u.OnField) continue;
                p += u.ClassId switch
                {
                    ClassicUnitClass.Hero => 50,
                    ClassicUnitClass.GVikingLord => 40,
                    ClassicUnitClass.RPraetorian => 35,
                    ClassicUnitClass.GHorseman => 32,
                    ClassicUnitClass.RScout => 28,
                    ClassicUnitClass.GArcher => 22,
                    ClassicUnitClass.RArcher => 20,
                    _ => ClassicCombat.CanAttack(u.ClassId) ? 18 : 8
                };
                if (u.Experience > 0) p += u.Experience / 40;
            }
            return p;
        }

        /// <summary>Recruit units and manage settlements even when the army is empty.</summary>
        private void PlanAiRecruitmentAndEconomy(int faction)
        {
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            if (IsEliminated(faction)) return;

            // Economy / city management (supply, population, food)
            PlanAiSettlementEconomy(faction);

            // Count living military
            int military = 0;
            int heroes = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.Alive || u.Faction != faction || IsWildlife(u.ClassId)) continue;
                if (u.ClassId == ClassicUnitClass.Hero) heroes++;
                else if (ClassicCombat.CanAttack(u.ClassId)) military++;
            }

            // Desired army size scales with difficulty
            int desiredMilitary = profile.MaxAttentionPoints switch
            {
                <= 2 => 8,    // Easy
                <= 4 => 16,   // Normal
                <= 9 => 28,   // Hard
                _ => 40       // Expert
            };
            int desiredHeroes = profile.MaxAttentionPoints >= 8 ? 2 : 1;

            // Recruit hero if missing
            if (heroes < desiredHeroes)
            {
                int site = FindAiRecruitmentSite(faction, ClassicUnitClass.Hero);
                if (site >= 0) QueueRecruit(faction, site, ClassicUnitClass.Hero);
            }

            // Recruit basic military
            if (military < desiredMilitary)
            {
                ClassicUnitClass wanted = NationOf(faction) == Civilization.Gaul
                    ? ClassicUnitClass.GSwordsman
                    : ClassicUnitClass.RHastatus;
                int site = FindAiRecruitmentSite(faction, wanted);
                if (site >= 0) QueueRecruit(faction, site, wanted);
            }
        }

        private void PlanNewAi(int faction)
        {
            if (IsEliminated(faction)) return;

            // Always handle recruitment and cities first
            PlanAiRecruitmentAndEconomy(faction);

            var profile = ClassicAiProfile.For(aiDifficulties[faction]);

            // Form groups from existing units
            var free = new List<int>();
            var heroes = new List<int>();
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.OnField || u.Faction != faction || !ClassicCombat.CanAttack(u.ClassId) || IsWildlife(u.ClassId)) continue;
                if (HasDelegatedTacticalOrder(u.Id) || captureOrders.ContainsKey(u.Id)) continue;
                if (u.ClassId == ClassicUnitClass.Hero) heroes.Add(u.Id);
                else free.Add(u.Id);
            }

            var groups = new List<NewAiGroup>();
            foreach (int h in heroes)
            {
                if (!TryGetUnit(h, out var hero)) continue;
                var members = new List<int> { h };
                for (int k = free.Count - 1; k >= 0; k--)
                {
                    if (TryGetUnit(free[k], out var u) && u.Position.DistanceSquared(hero.Position) < 10000L * 10000L)
                    {
                        members.Add(free[k]);
                        free.RemoveAt(k);
                    }
                }
                groups.Add(new NewAiGroup { Hero = h, Units = members, Power = NewAiPower(members), Center = hero.Position });
            }
            if (free.Count >= 4)
                groups.Add(new NewAiGroup { Hero = -1, Units = free, Power = NewAiPower(free), Center = TryGetUnit(free[0], out var f) ? f.Position : default });

            if (groups.Count == 0) return; // nothing to command yet

            // Goals – full map vision
            var goals = new List<NewAiGoal>();

            // Defense
            for (int s = 0; s < settlements.Count; s++)
            {
                if (settlements[s].Owner != faction) continue;
                int threat = -1; int tPower = 0;
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (!u.OnField || !IsHostile(faction, u.Faction) || !ClassicCombat.CanAttack(u.ClassId)) continue;
                    if (u.Position.DistanceSquared(settlements[s].Position) > 16000L * 16000L) continue;
                    tPower += 18;
                    if (threat < 0) threat = u.Id;
                }
                if (threat >= 0)
                    goals.Add(new NewAiGoal { Site = s, IsThreat = true, ThreatUnit = threat, Priority = 1500 + tPower, MinPower = tPower + 20, Position = settlements[s].Position });
            }

            // Settlements
            for (int s = 0; s < settlements.Count; s++)
            {
                var site = settlements[s];
                if (site.Owner == faction) continue;
                bool enemy = site.Owner >= 0 && IsHostile(faction, site.Owner);
                bool neutral = site.Owner < 0;
                if (!enemy && !neutral) continue;
                bool town = IsTownHall(site.Kind);
                long prio = town ? 1000 : (site.Kind == SettlementKind.Village ? 400 : 550);
                if (enemy) prio += 400;
                long dist = long.MaxValue;
                foreach (var g in groups) dist = System.Math.Min(dist, g.Center.DistanceSquared(site.Position));
                prio -= dist / 300000;
                goals.Add(new NewAiGoal { Site = s, Priority = prio, MinPower = town ? 35 : 12, Position = site.Position });
            }

            // Teutons
            for (int c = 0; c < TeutonCampCount; c++)
            {
                var camp = TeutonCampAt(c);
                if (camp.Owner == faction) continue;
                long prio = 700;
                long dist = long.MaxValue;
                foreach (var g in groups) dist = System.Math.Min(dist, g.Center.DistanceSquared(camp.Position));
                prio -= dist / 300000;
                goals.Add(new NewAiGoal { TeutonCamp = c, Priority = prio, MinPower = 20, Position = camp.Position });
            }

            if (goals.Count == 0) return;

            float scale = profile.MaxAttentionPoints switch { <= 2 => 0.8f, <= 4 => 1f, <= 9 => 1.2f, _ => 1.4f };
            for (int i = 0; i < goals.Count; i++)
            {
                var g = goals[i];
                g.Priority = (long)(g.Priority * scale);
                goals[i] = g;
            }
            goals.Sort((a, b) => b.Priority.CompareTo(a.Priority));

            var used = new HashSet<int>();
            int maxGoals = System.Math.Max(1, profile.MaxAttentionPoints / 2);
            int assigned = 0;
            foreach (var goal in goals)
            {
                if (assigned >= maxGoals) break;
                NewAiGroup? best = null;
                foreach (var g in groups)
                {
                    int key = g.Hero >= 0 ? g.Hero : (g.Units.Count > 0 ? g.Units[0] : -1);
                    if (key < 0 || used.Contains(key) || g.Power < goal.MinPower * 3 / 10) continue;
                    best = g;
                    break;
                }
                if (best == null) continue;
                int assignedKey = best.Value.Hero >= 0 ? best.Value.Hero : best.Value.Units[0];
                used.Add(assignedKey);
                assigned++;

                if (goal.IsThreat && goal.ThreatUnit >= 0)
                    QueueTacticalAttack(faction, best.Value.Units, goal.ThreatUnit, hero: best.Value.Hero);
                else if (goal.TeutonCamp >= 0)
                    QueueTacticalGround(faction, best.Value.Units, TacticalOrderMode.AttackMove, goal.Position, false, best.Value.Hero);
                else if (goal.Site >= 0)
                {
                    if (!QueueCapture(faction, best.Value.Units, goal.Site))
                        QueueTacticalGround(faction, best.Value.Units, TacticalOrderMode.AttackMove, goal.Position, false, best.Value.Hero);
                }
            }
        }
    }
}
