using System;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Split local groups larger than four, as in WOLF_LEAD; stable IDs choose the new leader.</summary>
        private void SplitLargeWolfPack(ref WildlifeState wolf)
        {
            if (wolf.PackId < 0) return;
            int radius = 2*ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(wolf.ClassId).Sight,NativePlan!=null);
            int count = 1;
            for (int i = 0; i < wildlife.Count; i++)
            {
                var other = wildlife[i];
                if (i == wolf.Id || !other.Neutral || other.ClassId != ClassicUnitClass.Wolf || other.PackId != wolf.PackId || other.Position.DistanceSquared(wolf.Position) > (long)radius*radius) continue;
                if (i < wolf.Id) return;
                count++;
            }
            if (count <= 4) return;
            // Allocate an ID above all seeded groups and existing split groups.
            int newPack = 0;
            foreach (var animal in wildlife) newPack = Math.Max(newPack,animal.PackId+1);
            int moved = 0;
            for (int i = wolf.Id+1; i < wildlife.Count && moved < count/2; i++)
            {
                var other = wildlife[i];
                if (!other.Neutral || other.ClassId != ClassicUnitClass.Wolf || other.PackId != wolf.PackId || other.Position.DistanceSquared(wolf.Position) > (long)radius*radius) continue;
                other.PackId = newPack; wildlife[i] = other; moved++;
            }
        }

        /// <summary>Choose vulnerable prey when wounded or when prey is close; armed threats take priority.</summary>
        private void SelectWolfPrey(ref WildlifeState wolf)
        {
            int sight = ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(wolf.ClassId).Sight,NativePlan!=null);
            if (TryArmedWildlifeThreat(wolf.Position,sight,out _))
            { if (wolf.HuntAnimal >= 0 || wolf.HuntUnit >= 0) EndWolfHunt(ref wolf); return; }
            int radius = wolf.Health < ClassicUnitCatalog.Get(wolf.ClassId).Health ? sight : sight/4;
            long best = (long)radius*radius;
            int animalId = -1, unitId = -1;
            for (int i = 0; i < wildlife.Count; i++)
            {
                var prey = wildlife[i];
                if (!prey.Neutral || prey.ClassId != ClassicUnitClass.Deer) continue;
                long distance = wolf.Position.DistanceSquared(prey.Position);
                if (distance > best || !WildlifeRoute(wolf,prey.Position)) continue;
                if (distance == best && animalId >= 0) continue;
                animalId = i; best = distance;
            }
            CollectNeutralNeighbors(wolf.Position,radius);
            foreach (int slot in neutralNearby)
            {
                var prey = units[slot];
                if (!NeutralLandTarget(prey) || IsWildlife(prey.ClassId) || IsEliminated(prey.Faction) || ClassicUnitCatalog.Get(prey.ClassId).MaxAttack > 1) continue;
                long distance = wolf.Position.DistanceSquared(prey.Position);
                if (distance > best || distance == best && (animalId >= 0 || unitId >= 0 && prey.Id >= unitId) || !WildlifeRoute(wolf,prey.Position)) continue;
                unitId = prey.Id; animalId = -1; best = distance;
            }
            if (animalId < 0 && unitId < 0 && (wolf.HuntAnimal >= 0 || wolf.HuntUnit >= 0)) EndWolfHunt(ref wolf);
            wolf.HuntAnimal = animalId; wolf.HuntUnit = unitId;
        }

        /// <summary>Track living prey and strike with the existing class damage and attack period; no player faction is assigned to wild wolves.</summary>
        private void AdvanceWolfHunt(ref WildlifeState wolf)
        {
            Position point;
            UnitState target = default;
            if (wolf.HuntAnimal >= 0 && wolf.HuntAnimal < wildlife.Count && wildlife[wolf.HuntAnimal].Neutral)
                point = wildlife[wolf.HuntAnimal].Position;
            else if (wolf.HuntUnit >= 0 && TryGetUnit(wolf.HuntUnit,out target) && NeutralLandTarget(target) && !IsEliminated(target.Faction))
                point = target.Position;
            else { EndWolfHunt(ref wolf); return; }
            int sight = ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(wolf.ClassId).Sight,NativePlan!=null);
            long distance = wolf.Position.DistanceSquared(point);
            if (distance > (long)sight*sight || !WildlifeRoute(wolf,point)) { EndWolfHunt(ref wolf); return; }
            wolf.Health = Math.Max(0,wolf.Health-NeutralRetaliation(wolf.Position,wolf.ClassId,-1,wolf.Health));
            if (!wolf.Neutral)
            {
                RecordNeutralAudio(wolf.ClassId,wolf.Position,death:true);
                EndWolfHunt(ref wolf); return;
            }
            var spec = ClassicUnitCatalog.Spec(wolf.ClassId,NativePlan != null);
            wolf.SpeedPercent = 100;
            if (distance > (long)spec.Range*spec.Range) { wolf.Destination = point; return; }
            wolf.Destination = wolf.Position;
            if (Tick < wolf.NextHuntStrike) return;
            wolf.NextHuntStrike = Tick+ClassicCombat.PeriodFor(wolf.ClassId);
            wolf.Facing = new Position(point.X-wolf.Position.X,point.Z-wolf.Position.Z);
            RecordNeutralAudio(wolf.ClassId,wolf.Position);
            if (wolf.HuntAnimal >= 0)
            {
                var prey = wildlife[wolf.HuntAnimal];
                prey.Health = Math.Max(0,prey.Health-ClassicCombat.LevelDamage(wolf.ClassId,prey.ClassId,1,1));
                wildlife[wolf.HuntAnimal] = prey;
                if (!prey.Neutral) EndWolfHunt(ref wolf);
            }
            else
            {
                DamageItemTarget(target.Id,ClassicCombat.EquippedDamage(new UnitState { ClassId = wolf.ClassId },target,1,EffectiveLevel(target),BloodlustActive),hostileNeutral:true);
                if (!TryGetUnit(target.Id,out target) || !target.Alive) EndWolfHunt(ref wolf);
            }
        }

        /// <summary>Release a lost or illegal prey identity without resetting attack timing.</summary>
        private static void EndWolfHunt(ref WildlifeState wolf)
        { wolf.HuntAnimal = wolf.HuntUnit = -1; wolf.Destination = wolf.Position; }
    }
}
