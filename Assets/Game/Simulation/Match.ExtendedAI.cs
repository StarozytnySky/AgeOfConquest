using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Small deterministic extension to the existing five-second AI planner. All offensive targets must be visible.</summary>
        private void PlanExtendedOpponent(int faction, int home, List<int> army)
        {
            if (!InfrastructureEnabled || home < 0) return;
            int yard = ShipyardAt(home), battleShip = -1, healer = -1;
            foreach (int id in ShipIds)
            {
                if (!TryGetUnit(id,out UnitState ship) || !ship.OnField || ship.Faction != faction) continue;
                if (ship.ClassId == ClassicUnitClass.ShipL) { battleShip = id; break; }
            }
            if (NavalEnabled && battleShip < 0 && localEconomies[home].Gold >= 3500 && CanBuildShip(faction,yard)) QueueBuildShip(faction,yard);
            if (battleShip >= 0 && TryGetUnit(battleShip,out UnitState vessel))
            {
                int target = -1; long best = long.MaxValue;
                for (int i = 0; i < units.Count; i++)
                {
                    var enemy = units[i];
                    if (!CanSeeUnit(faction,enemy) || !IsHostile(faction,enemy.Faction) || !IsWaterUnit(enemy.ClassId) || WaterRegion(enemy.Position) != WaterRegion(vessel.Position)) continue;
                    long distance = vessel.Position.DistanceSquared(enemy.Position);
                    if (distance < best || distance == best && enemy.Id < target) { best = distance; target = enemy.Id; }
                }
                if (target >= 0 && vessel.TargetId != target) QueueShipAttack(faction,battleShip,target);
            }
            ClassicUnitClass mage = NationOf(faction) == Civilization.Gaul ? ClassicUnitClass.GDruid : ClassicUnitClass.RPriest;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.OnField && unit.Faction == faction && unit.ClassId == mage && !IsChannelingRitual(unit.Id)) { healer = unit.Id; break; }
            }
            if (army.Count >= 12 && healer < 0 && localEconomies[home].Gold >= 2500 && CountClassAndPending(faction,mage) == 0) QueueRecruit(faction,home,mage);
            if (healer >= 0 && TryGetUnit(healer,out UnitState caster))
            {
                int target = FindVisibleRitualThreat(faction,caster.Position);
                if (target >= 0 && TryGetUnit(target,out UnitState threat))
                {
                    var kind = mage == ClassicUnitClass.GDruid ? ClassicRitual.GhoulSummoning : ClassicRitual.CloudOfPlague;
                    // Plague affects both sides. Do not cast into friendly units other than the mage.
                    if (kind == ClassicRitual.GhoulSummoning || FriendlyNearRitual(faction,threat.Position,healer) == 0)
                        QueueRitual(faction,new[] { healer },kind,threat.Position);
                }
                else if (!IsHealing(faction,healer))
                {
                    for (int i = 0; i < units.Count; i++)
                    {
                        var patient = units[i];
                        if (patient.Faction == faction && CanHeal(caster,patient) && patient.Position.DistanceSquared(caster.Position) <= 10000L*10000)
                        { QueueHeal(faction,healer,patient.Id); break; }
                    }
                }
            }
            // Reinforce a visible friendly catapult with a few nearby idle soldiers. Do not steal a hero or its active formation.
            foreach (var structure in structures)
            {
                if (!structure.Alive || structure.Kind != ClassicStructureKind.Catapult || structure.Owner != faction || CatapultCrewCount(structure.Id) >= CatapultCapacity) continue;
                var crew = new List<int>(CatapultCapacity);
                foreach (int id in army)
                {
                    if (!TryGetUnit(id,out UnitState unit) || unit.ClassId == ClassicUnitClass.Hero || heroSquads.Commander(id) >= 0 || unit.TargetId >= 0 || captureOrders.ContainsKey(id) || unit.Position.DistanceSquared(structure.Position) > 4000L*4000) continue;
                    crew.Add(id); if (crew.Count == CatapultCapacity) break;
                }
                if (crew.Count != 0) { QueueCatapultCrew(faction,crew,structure.Id); foreach (int id in crew) army.Remove(id); }
                break;
            }
        }
        /// <summary>Use the current dense store, not a spatial index that may predate retirement.</summary>
        private int FindVisibleRitualThreat(int faction, Position center)
        {
            int target = -1; long best = 10000L * 10000;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!CanSeeUnit(faction,unit) || !IsHostile(faction,unit.Faction) || IsWaterUnit(unit.ClassId)) continue;
                long distance = unit.Position.DistanceSquared(center);
                if (distance < best || distance == best && (target < 0 || unit.Id < target)) { target = unit.Id; best = distance; }
            }
            return target;
        }
        private int FriendlyNearRitual(int faction, Position center, int caster)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.OnField && unit.Id != caster && !IsHostile(faction,unit.Faction) && unit.Position.DistanceSquared(center) <= (long)MistRadius*MistRadius) count++;
            }
            return count;
        }
    }
}
