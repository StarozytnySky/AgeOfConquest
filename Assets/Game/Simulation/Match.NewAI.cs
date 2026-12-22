using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Use independent arenas and barracks. Missing technology must never block basic training.</summary>
        private void PlanAiProduction(int faction, int home, List<int> towns, ClassicAiProfile profile, bool needMule)
        {
            if (!AiMayRecruitMilitary(faction, profile)) return;
            var nation = NationOf(faction);
            var infantry = ClassicUnitCatalog.DefaultClass(nation, UnitKind.Infantry);
            int soldiers = 0, archers = 0, heroes = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (!u.Alive || u.Faction != faction || IsWildlife(u.ClassId) || IsWaterUnit(u.ClassId)) continue;
                if (u.ClassId == ClassicUnitClass.Hero) { heroes++; continue; }
                if (!ClassicCombat.CanAttack(u.ClassId)) continue;
                soldiers++;
                if (u.ClassId == ClassicUnitClass.GArcher || u.ClassId == ClassicUnitClass.RArcher) archers++;
            }
            if (!InfrastructureEnabled)
            {
                QueueRecruit(faction, home, heroes == 0 ? ClassicUnitClass.Hero : infantry);
                return;
            }
            if (needMule) QueueRecruit(faction, home, ClassicUnitClass.Wagon);
            int desired = Math.Min(profile.MaxAttentionPoints, 1 + soldiers / 12);
            int remaining = profile.MaxMilitary < 0 ? int.MaxValue : profile.MaxMilitary - soldiers - heroes;
            foreach (int town in towns)
                remaining -= RecruitmentPending(faction, town, SettlementService.Arena) +
                             RecruitmentPending(faction, town, SettlementService.Barracks);
            if (remaining > 0 && CountClassAndPending(faction, ClassicUnitClass.Hero) < desired)
            {
                int arena = FindAiRecruitmentSite(faction, ClassicUnitClass.Hero);
                if (arena >= 0) { QueueRecruit(faction, arena, ClassicUnitClass.Hero); remaining--; }
            }
            foreach (int town in towns)
            {
                if (remaining <= 0) break;
                if (RecruitmentPending(faction, town, SettlementService.Barracks) != 0) continue;
                // Keep a melee core and respect the reference 40 percent archer ceiling.
                var role = soldiers < 2 ? UnitKind.Infantry :
                    (archers + 1) * 5 <= (soldiers + 1) * 2 ? UnitKind.Archer :
                    soldiers % 5 == 0 ? UnitKind.Cavalry : UnitKind.Spearman;
                var wanted = ClassicUnitCatalog.DefaultClass(nation, role);
                if (profile.UpgradeBarracks && soldiers >= 2) PlanInfrastructure(faction, town, wanted);
                if (GetRecruitmentStatus(faction, town, wanted) != RecruitmentStatus.Available) wanted = infantry;
                if (GetRecruitmentStatus(faction, town, wanted) != RecruitmentStatus.Available) continue;
                QueueRecruit(faction, town, wanted);
                remaining--;
                soldiers++;
                if (wanted == ClassicUnitClass.GArcher || wanted == ClassicUnitClass.RArcher) archers++;
            }
        }

        /// <summary>Keep existing detachments intact and fill nearby vacancies in stable roster order.</summary>
        private void AssignAiEscorts(int faction, List<int> army)
        {
            var assigned = new HashSet<int>();
            foreach (int leader in army)
            {
                var hero = units[unitSlots[leader]];
                if (hero.ClassId != ClassicUnitClass.Hero) continue;
                int slots = HeroCapacity(faction, leader) - HeroMemberCount(faction, leader);
                var recruits = new List<int>();
                foreach (int id in army)
                {
                    if (slots <= 0) break;
                    if (PendingHeroCommander(faction,id) == leader) { slots--; continue; }
                    var unit = units[unitSlots[id]];
                    if (assigned.Contains(id) || heroSquads.Commander(id) >= 0 || PendingHeroCommander(faction,id) >= 0 ||
                        !EligibleAttachment(faction,unit) || unit.Position.DistanceSquared(hero.Position) > 16000L * 16000) continue;
                    recruits.Add(id);
                    assigned.Add(id);
                    slots--;
                }
                if (recruits.Count > 0) TryQueueHeroAttachFromSelection(faction, leader, recruits);
            }
        }

        /// <summary>Send nearby attackers against a visible closed gate and preserve their strike timers.</summary>
        private void PlanAiBreach(int faction, List<int> army)
        {
            if (!StructuresEnabled) return;
            int radius = ClassicUnitCatalog.ReferenceDistance(900, NativePlan != null);
            var targets = new List<int>();
            foreach (var gate in structures)
                if (gate.Kind == ClassicStructureKind.Gate && !gate.GateOpen && CanAttackStructure(faction,gate.Id))
                    targets.Add(gate.Id);
            if (targets.Count == 0) return;
            var attacks = new SortedDictionary<int,List<int>>();
            for (int i = army.Count - 1; i >= 0; i--)
            {
                int id = army[i];
                var unit = units[unitSlots[id]];
                if (structureAttacks.TryGetValue(id,out var attack) && targets.Contains(attack.Target))
                {
                    army.RemoveAt(i);
                    continue;
                }
                int target = -1;
                long best = (long)radius * radius + 1;
                foreach (int candidate in targets)
                {
                    long distance = unit.Position.DistanceSquared(structures[candidate].Position);
                    if (distance >= best || !TryAssaultApproach(unit,candidate,out _)) continue;
                    target = candidate;
                    best = distance;
                }
                if (target < 0) continue;
                if (!attacks.TryGetValue(target,out var group)) attacks.Add(target,group = new List<int>());
                group.Add(id);
                army.RemoveAt(i);
            }
            foreach (var pair in attacks) QueueStructureAttack(faction,pair.Value,pair.Key);
        }

        /// <summary>Find the closest accessible exterior cell without planning through closed hostile panels.</summary>
        private bool TryAiPerimeter(int faction, Position origin, Position center, out Position point)
        {
            point = default;
            int size = navigation.CellSizeMillimeters;
            int cx = World.XCell(center.X,size), cz = World.ZCell(center.Z,size);
            int radius = (24000 + size - 1) / size;
            long best = long.MaxValue;
            for (int z = Math.Max(0,cz-radius); z <= Math.Min(navigation.DepthCells-1,cz+radius); z++)
                for (int x = Math.Max(0,cx-radius); x <= Math.Min(navigation.WidthCells-1,cx+radius); x++)
                {
                    if (navigation.IsBlocked(x,z)) continue;
                    Position candidate = navigation.GetCellCenter(x,z);
                    long distance = candidate.DistanceSquared(center);
                    if (distance > 24000L * 24000) continue;
                    long score = distance + candidate.DistanceSquared(origin) / 64;
                    if (score >= best || !HasLandCargoRoute(faction, origin, candidate)) continue;
                    best = score;
                    point = candidate;
                }
            return best < long.MaxValue;
        }

        private void ApproachAiPerimeter(int faction, List<int> army, Position point)
        {
            foreach (int id in army)
            {
                var unit = units[unitSlots[id]];
                if (!unit.Destination.Equals(point) && unit.Position.DistanceSquared(point) > 1000L * 1000)
                    QueueMove(faction,id,point);
            }
        }

        /// <summary>Survey unexplored map landmarks. Only their coordinates are used until discovery.</summary>
        private bool TryAiSurveyPoint(int faction, Position origin, out Position target)
        {
            target = default;
            if (Fog == null) return false;
            long best = long.MaxValue;
            for (int site = 0; site < settlements.Count; site++)
            {
                Position center = settlements[site].Position;
                long distance = origin.DistanceSquared(center);
                if (distance >= best || Fog.At(faction,center) != FogState.Unexplored) continue;
                Position approach = center;
                if (navigation != null && !TryAiPerimeter(faction,origin,center,out approach)) continue;
                target = approach;
                best = distance;
            }
            return best < long.MaxValue;
        }

        /// <summary>Adapt CalcGAIKAPriority to known settlements and the current group's position.</summary>
        private int ChooseAiObjective(int faction, Position origin, HashSet<int> reserved)
        {
            int best = -1;
            long highest = 0;
            int scale = ClassicUnitCatalog.ReferenceDistance(8, NativePlan != null);
            for (int site = 0; site < settlements.Count; site++)
            {
                if (reserved != null && reserved.Contains(site)) continue;
                if (!TryGetKnownSettlement(faction, site, out var known, out _) ||
                    known.Owner >= 0 && !IsHostile(faction, known.Owner)) continue;
                long army = (long)Math.Sqrt(origin.DistanceSquared(known.Position)) * 8 / scale;
                long own = long.MaxValue, enemy = long.MaxValue;
                for (int i = 0; i < settlements.Count; i++)
                {
                    if (!TryGetKnownSettlement(faction, i, out var other, out _) || other.Owner < 0 || !IsTownHall(other.Kind)) continue;
                    long d = (long)Math.Sqrt(other.Position.DistanceSquared(known.Position)) * 8 / scale;
                    if (other.Owner == faction) own = Math.Min(own, d);
                    else if (IsHostile(faction, other.Owner)) enemy = Math.Min(enemy, d);
                }
                if (own == long.MaxValue) own = army;
                long score = Math.Max(1L, 450000 - 2 * (own + 2 * army));
                if (own > 8000 && enemy > 7000 && army > 6000) score = score * 2 / 3;
                if (own > 11000 && enemy > 9000 && army > 8000) score = score * 2 / 3;
                if (IsTownHall(known.Kind)) score = score * 4 / 3;
                else if (known.Kind == SettlementKind.Village) score = score * 5 / 4;
                score = known.Owner < 0 || own < 5000 ? score * 3 / 2 : score * 6 / 5;
                if (score <= highest || navigation != null && !TryCaptureApproach(origin, site, out _)) continue;
                highest = score;
                best = site;
            }
            return best;
        }
    }
}
