using System;

namespace Aoc.Simulation
{
    /// <summary>Reference nations; only Gaul and Roman are currently playable.</summary>
    public enum Civilization { Common, Gaul, Roman, Teuton }
    public enum DamageType { None, Slash, Pierce, Siege }

    /// <summary>Stable reference class identities, separate from the five visual archetypes.</summary>
    public enum ClassicUnitClass { Legacy = 0, GSwordsman, GArcher, GAxeman, GSpearman, GHorseman, GWFighter, GVikingLord, GDruid, RHastatus, RArcher, RGladiator, RPrinciple, RScout, RPraetorian, RLiberatus, RPriest, TeutonWolf, TeutonMetal, TeutonArcher, Hero, ShipL, ShipS, Wagon, Peasant, Catapult, GGhost, Wolf, Deer, Eagle, Crow }

    /// <summary>Immutable values observed in the original class definitions and manual.
    /// Missing manual costs and optional fields are represented by -1, not invented values.</summary>
    public readonly struct ClassicUnitDefinition
    {
        public readonly ClassicUnitClass Id;
        public readonly Civilization Nation;
        public readonly UnitKind Archetype;
        public readonly string Name, Speciality;
        public readonly DamageType DamageType;
        public readonly int Health, MinAttack, MaxAttack, SlashDefense, PierceDefense, ReferenceSpeed, Sight, Radius, MinRange, Range, Gold, MaxArmy, MaxFood;

        /// <summary>Construct an immutable reference entry, preserving raw units and missing values.</summary>
        public ClassicUnitDefinition(ClassicUnitClass id, Civilization nation, UnitKind archetype, string name, DamageType damageType,
            int health, int minAttack, int maxAttack, int slashDefense, int pierceDefense, int speed, int sight, int radius,
            int minRange, int range, int gold, int maxArmy, int maxFood, string speciality)
        {
            Id = id; Nation = nation; Archetype = archetype; Name = name; DamageType = damageType;
            Health = health; MinAttack = minAttack; MaxAttack = maxAttack; SlashDefense = slashDefense; PierceDefense = pierceDefense;
            ReferenceSpeed = speed; Sight = sight; Radius = radius; MinRange = minRange; Range = range; Gold = gold;
            MaxArmy = maxArmy; MaxFood = maxFood; Speciality = speciality;
        }
    }

    // The private reference arrays are initialized once and never mutated or exposed.
    // Keep this engine-free assembly independent of Unity.Scripting; no play-mode reset is needed.
#pragma warning disable UAL0010, UAL0013
    /// <summary>Typed snapshot of docs/ck/UNIT_REFERENCE.csv, with a provisional world-unit conversion.
    /// The stable Wagon ID represents the concrete Trader (Mule) class; the base Wagon row is retained in the CSV.</summary>
    public static class ClassicUnitCatalog
    {
        public const int MillimetersPerReferenceUnit = 25;
        private static readonly ClassicUnitDefinition[] Entries =
        {
            default,
            new ClassicUnitDefinition(ClassicUnitClass.GSwordsman, Civilization.Gaul, UnitKind.Infantry, "Swordsman", DamageType.Slash, 250, 6, 16, 2, 12, 80, 400, 15, 2, 17, 60, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.GArcher, Civilization.Gaul, UnitKind.Archer, "Archer", DamageType.Pierce, 140, 4, 16, 2, 0, 60, 450, 15, 2, 300, 40, -1, 20, "spread damage"),
            new ClassicUnitDefinition(ClassicUnitClass.GAxeman, Civilization.Gaul, UnitKind.Infantry, "Axeman", DamageType.Slash, 220, 8, 40, 26, 4, 60, 400, 15, 2, 17, 150, -1, 20, "attack skill"),
            new ClassicUnitDefinition(ClassicUnitClass.GSpearman, Civilization.Gaul, UnitKind.Spearman, "Spearman", DamageType.Pierce, 240, 14, 28, 6, 26, 80, 400, 15, 2, 17, 120, -1, 20, "defensive stand"),
            new ClassicUnitDefinition(ClassicUnitClass.GHorseman, Civilization.Gaul, UnitKind.Cavalry, "Horseman", DamageType.Slash, 480, 8, 26, 12, 0, 160, 400, 30, 2, 17, 160, -1, 20, "charge"),
            new ClassicUnitDefinition(ClassicUnitClass.GWFighter, Civilization.Gaul, UnitKind.Infantry, "Woman Warrior", DamageType.Slash, 280, 10, 40, 16, 12, 80, 400, 15, 2, 17, 220, -1, 20, "death blow"),
            new ClassicUnitDefinition(ClassicUnitClass.GVikingLord, Civilization.Gaul, UnitKind.Infantry, "Viking Lord", DamageType.Slash, 1000, 20, 120, 6, 16, 80, 400, 15, 2, 17, 1000, -1, 20, "freedom,vampire blow"),
            new ClassicUnitDefinition(ClassicUnitClass.GDruid, Civilization.Gaul, UnitKind.Archer, "Druid", DamageType.None, 120, 1, 1, 2, 2, 50, 400, 15, 2, 200, 200, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.RHastatus, Civilization.Roman, UnitKind.Infantry, "Hastatus", DamageType.Slash, 220, 8, 20, 32, 0, 60, 400, 15, 2, 17, 100, -1, 20, "defensive stand"),
            new ClassicUnitDefinition(ClassicUnitClass.RArcher, Civilization.Roman, UnitKind.Archer, "Archer", DamageType.Pierce, 150, 10, 24, 12, 2, 60, 450, 15, 2, 300, 80, -1, 20, "spread damage"),
            new ClassicUnitDefinition(ClassicUnitClass.RGladiator, Civilization.Roman, UnitKind.Infantry, "Gladiator", DamageType.Pierce, 300, 28, 28, 0, 22, 80, 400, 15, 2, 17, 160, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.RPrinciple, Civilization.Roman, UnitKind.Spearman, "Principle", DamageType.Pierce, 300, 14, 28, 14, 32, 80, 400, 15, 2, 17, 200, -1, 20, "attack skill"),
            new ClassicUnitDefinition(ClassicUnitClass.RScout, Civilization.Roman, UnitKind.Cavalry, "Scout", DamageType.Slash, 360, 6, 18, 0, 10, 200, 400, 30, 2, 17, 120, -1, 20, "charge"),
            new ClassicUnitDefinition(ClassicUnitClass.RPraetorian, Civilization.Roman, UnitKind.Spearman, "Praetorian", DamageType.Pierce, 600, 20, 40, 6, 6, 60, 400, 15, 2, 17, 400, -1, 20, "spike damage"),
            new ClassicUnitDefinition(ClassicUnitClass.RLiberatus, Civilization.Roman, UnitKind.Infantry, "Liberatus", DamageType.Slash, 500, 20, 50, 0, 10, 80, 400, 15, 2, 17, 200, -1, 20, "freedom,trample damage"),
            new ClassicUnitDefinition(ClassicUnitClass.RPriest, Civilization.Roman, UnitKind.Archer, "Priest", DamageType.None, 120, 1, 1, 2, 2, 50, 400, 15, 2, 200, 200, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.TeutonWolf, Civilization.Teuton, UnitKind.Cavalry, "Raider (wolf)", DamageType.Slash, 400, 10, 40, 10, 10, 160, 400, 30, 2, 17, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.TeutonMetal, Civilization.Teuton, UnitKind.Cavalry, "Raider (metal)", DamageType.Slash, 400, 10, 40, 10, 10, 160, 400, 30, 2, 17, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.TeutonArcher, Civilization.Teuton, UnitKind.Cavalry, "Archer", DamageType.Pierce, 400, 4, 16, 5, 5, 160, 450, 30, 2, 400, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Hero, Civilization.Common, UnitKind.Hero, "Hero (base)", DamageType.Slash, 1000, 10, 40, 20, 20, 120, 600, 30, 2, 17, 800, 50, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.ShipL, Civilization.Common, UnitKind.Archer, "Battle ship", DamageType.Pierce, 3000, 50, 100, 10, 15, 240, 600, 130, 5, 500, 1000, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.ShipS, Civilization.Common, UnitKind.Infantry, "Boat", DamageType.None, 400, 0, 0, 0, 5, 100, 400, 90, 2, 17, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Wagon, Civilization.Common, UnitKind.Infantry, "Mule", DamageType.None, 400, 0, 0, 0, 0, 80, 400, 40, 2, 17, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Peasant, Civilization.Common, UnitKind.Infantry, "Peasant (base)", DamageType.None, 100, 0, 0, 0, 0, 60, 150, 15, 2, 17, -1, -1, 20, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Catapult, Civilization.Common, UnitKind.Archer, "Catapult", DamageType.Siege, 1000, 60, 60, 0, 0, 10, 850, 50, 301, 800, -1, -1, -1, ""),
            new ClassicUnitDefinition(ClassicUnitClass.GGhost, Civilization.Common, UnitKind.Infantry, "Ghoul", DamageType.None, 600, 1, 1, 4, 4, 60, 400, 15, 2, 250, -1, -1, 0, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Wolf, Civilization.Common, UnitKind.Cavalry, "Wolf", DamageType.Pierce, 240, 6, 16, 2, 2, 150, 600, 19, 5, 15, -1, -1, 0, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Deer, Civilization.Common, UnitKind.Cavalry, "Deer", DamageType.None, 100, 0, 0, 0, 0, 150, 500, 20, 2, 17, -1, -1, 0, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Eagle, Civilization.Common, UnitKind.Infantry, "Eagle", DamageType.None, 30, 0, 0, 0, 0, 180, 900, 25, 5, 15, -1, -1, 0, ""),
            new ClassicUnitDefinition(ClassicUnitClass.Crow, Civilization.Common, UnitKind.Infantry, "Crow", DamageType.None, 30, 0, 0, 0, 0, 160, 900, 9, 5, 15, -1, -1, 0, ""),
        };
        private static readonly ClassicUnitClass[] Gauls = { ClassicUnitClass.GSwordsman, ClassicUnitClass.GSpearman,
            ClassicUnitClass.GArcher, ClassicUnitClass.GHorseman, ClassicUnitClass.GAxeman, ClassicUnitClass.GWFighter,
            ClassicUnitClass.GVikingLord, ClassicUnitClass.GDruid, ClassicUnitClass.Hero };
        private static readonly ClassicUnitClass[] Romans = { ClassicUnitClass.RHastatus, ClassicUnitClass.RPrinciple,
            ClassicUnitClass.RArcher, ClassicUnitClass.RScout, ClassicUnitClass.RGladiator, ClassicUnitClass.RPraetorian,
            ClassicUnitClass.RLiberatus, ClassicUnitClass.RPriest, ClassicUnitClass.Hero };

        public const int PlayableRosterSize = 9;
        public static int Count => Entries.Length - 1;

        /// <summary>Resolve the current two-player prototype nation assignment.</summary>
        public static Civilization NationForFaction(int faction) => faction == 0 ? Civilization.Gaul :
            faction == 1 ? Civilization.Roman : throw new ArgumentOutOfRangeException(nameof(faction));

        /// <summary>Retrieve a known class, rejecting invalid IDs and the legacy sentinel.</summary>
        public static ClassicUnitDefinition Get(ClassicUnitClass id)
        {
            if ((int)id <= 0 || (int)id >= Entries.Length) throw new ArgumentOutOfRangeException(nameof(id));
            return Entries[(int)id];
        }

        /// <summary>Return one ordered roster entry without exposing mutable arrays.</summary>
        public static ClassicUnitClass RosterAt(Civilization nation, int index)
        {
            if ((uint)index >= PlayableRosterSize) throw new ArgumentOutOfRangeException(nameof(index));
            return nation == Civilization.Gaul ? Gauls[index] : nation == Civilization.Roman ? Romans[index] :
                throw new ArgumentOutOfRangeException(nameof(nation));
        }

        /// <summary>Determine whether a known class can be recruited by this playable nation.</summary>
        public static bool CanRecruit(Civilization nation, ClassicUnitClass id)
        {
            if (nation != Civilization.Gaul && nation != Civilization.Roman) return false;
            if ((int)id <= 0 || (int)id >= Entries.Length) return false;
            return id == ClassicUnitClass.Hero || id == ClassicUnitClass.Wagon || id == ClassicUnitClass.Peasant || Entries[(int)id].Nation == nation;
        }

        /// <summary>Map the old visual archetype to its standard class for a playable nation.</summary>
        public static ClassicUnitClass DefaultClass(Civilization nation, UnitKind kind)
        {
            if ((uint)kind > (uint)UnitKind.Hero) throw new ArgumentOutOfRangeException(nameof(kind));
            return RosterAt(nation, kind == UnitKind.Hero ? 8 : (int)kind);
        }

        /// <summary>Convert source-space distances using the authored 64 units per meter projection or the generated-world scale.</summary>
        public static int ReferenceDistance(int units,bool authored) => authored ? (int)(((long)units*125+4)/8) : units*MillimetersPerReferenceUnit;

        /// <summary>Convert reference speed to integer millimeters per tick; native movement integration remains provisional.</summary>
        public static UnitSpec Spec(ClassicUnitClass id,bool authored=false)
        {
            var d = Get(id);
            int range = ReferenceDistance(d.Range + (d.Range < 100 ? d.Radius + 15 : 0),authored);
            return new UnitSpec(d.Health, (d.MinAttack + d.MaxAttack) / 2, range,
                Math.Max(1, ReferenceDistance(d.ReferenceSpeed,authored) / Match.TicksPerSecond),
                Math.Max(0, d.Gold), 0);
        }

        /// <summary>Resolve explicit authored hero sight overrides from Keltill.SC.XML and Larax.SC.XML.</summary>
        public static int SightReference(ClassicUnitClass id,string sourceClass = null) =>
            id == ClassicUnitClass.Hero &&
            (string.Equals(sourceClass,"Keltill",StringComparison.OrdinalIgnoreCase) ||
             string.Equals(sourceClass,"Larax",StringComparison.OrdinalIgnoreCase)) ? 500 : Get(id).Sight;

        /// <summary>Inherited formation radius for land soldiers eligible for hero armies.
        /// Physical radius and formation radius are separate source properties.</summary>
        public static int FormationRadiusReference(ClassicUnitClass id) => id switch
        {
            ClassicUnitClass.Hero => 45,
            ClassicUnitClass.GHorseman or ClassicUnitClass.RScout or ClassicUnitClass.TeutonWolf or
            ClassicUnitClass.TeutonMetal or ClassicUnitClass.TeutonArcher => 35,
            ClassicUnitClass.GSwordsman or ClassicUnitClass.GArcher or ClassicUnitClass.GAxeman or
            ClassicUnitClass.GSpearman or ClassicUnitClass.GWFighter or ClassicUnitClass.GVikingLord or
            ClassicUnitClass.GDruid or ClassicUnitClass.RHastatus or ClassicUnitClass.RArcher or
            ClassicUnitClass.RGladiator or ClassicUnitClass.RPrinciple or ClassicUnitClass.RPraetorian or
            ClassicUnitClass.RLiberatus or ClassicUnitClass.RPriest or ClassicUnitClass.Peasant => 26,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        /// <summary>Original inherited selection_radius, distinct from collision radius, in reference units.</summary>
        public static int SelectionRadiusReference(ClassicUnitClass id) => id switch
        {
            ClassicUnitClass.GHorseman or ClassicUnitClass.RScout or ClassicUnitClass.TeutonWolf or
            ClassicUnitClass.TeutonMetal or ClassicUnitClass.TeutonArcher or ClassicUnitClass.Hero => 32,
            ClassicUnitClass.ShipL or ClassicUnitClass.Catapult => 90,
            ClassicUnitClass.ShipS => 80,
            ClassicUnitClass.Wagon => 45,
            ClassicUnitClass.Wolf or ClassicUnitClass.Crow => 20,
            _ => Get(id).Radius
        };

        /// <summary>Convert observed sight radius to fog cells, rounding up; legacy sources keep their old radii.</summary>
        public static int SightCells(UnitState unit,bool authored=false,string sourceClass=null) => unit.ClassId == ClassicUnitClass.Legacy ?
            (unit.Kind == UnitKind.Hero ? 8 : unit.Kind == UnitKind.Cavalry ? 7 : 5) :
            (ReferenceDistance(SightReference(unit.ClassId,sourceClass),authored) + WorldFog.CellSize - 1) / WorldFog.CellSize;
    }

#pragma warning restore UAL0010, UAL0013

    /// <summary>Deterministic provisional combat rules, independent of the renderer.
    /// Level/defense interpolation follows manual page 12; rounding is provisional.</summary>
    public static class ClassicCombat
    {
        // GSwordsman reference timing, rounded up to the fixed 20 Hz simulation clock.
        public const int AttackPeriodTicks = 22;
        public const int ActionTicks = 13;

        /// <summary>Round the original animation milliseconds upward to the fixed simulation clock.</summary>
        public static int AnimationTicks(int milliseconds) => Math.Max(1, (milliseconds * Match.TicksPerSecond + 999) / 1000);

        /// <summary>Return the original attack clip duration and action moment. Ships retain the provisional fallback.</summary>
        public static (int Duration, int Action) AttackTiming(ClassicUnitClass id)
        {
            switch (id)
            {
                case ClassicUnitClass.GSwordsman:
                case ClassicUnitClass.GAxeman:
                case ClassicUnitClass.GVikingLord:
                case ClassicUnitClass.RLiberatus: return (1065, 639);
                case ClassicUnitClass.GArcher: return (994, 781);
                case ClassicUnitClass.GSpearman: return (1065, 497);
                case ClassicUnitClass.GHorseman: return (1065, 568);
                case ClassicUnitClass.GWFighter: return (923, 639);
                case ClassicUnitClass.RHastatus: return (994, 426);
                case ClassicUnitClass.RArcher: return (1065, 781);
                case ClassicUnitClass.RGladiator: return (1065, 426);
                case ClassicUnitClass.RPrinciple: return (840, 240);
                case ClassicUnitClass.RScout: return (710, 284);
                case ClassicUnitClass.RPraetorian: return (1095, 584);
                case ClassicUnitClass.Hero: return (892, 375);
                case ClassicUnitClass.TeutonWolf:
                case ClassicUnitClass.TeutonMetal: return (994, 639);
                case ClassicUnitClass.TeutonArcher: return (1065, 568);
                case ClassicUnitClass.Wolf: return (675, 639);
                default: return (1100, 650);
            }
        }

        /// <summary>Get the quantized recovery duration for the current unit class.</summary>
        public static int PeriodFor(ClassicUnitClass id) => AnimationTicks(AttackTiming(id).Duration);

        /// <summary>Get the quantized strike moment for the current unit class.</summary>
        public static int ActionFor(ClassicUnitClass id) => AnimationTicks(AttackTiming(id).Action);

        /// <summary>Return whether this reference class has a supported direct damage type.</summary>
        public static bool CanAttack(ClassicUnitClass id)
        {
            var d = ClassicUnitCatalog.Get(id);
            return d.DamageType == DamageType.Slash || d.DamageType == DamageType.Pierce;
        }

        /// <summary>Compute typed damage from the manual's 20-level interpolation band; floor rounding is provisional.</summary>
        public static int LevelDamage(ClassicUnitClass attacker, ClassicUnitClass defender, int attackerLevel, int defenderLevel)
        {
            var a = ClassicUnitCatalog.Get(attacker); var d = ClassicUnitCatalog.Get(defender);
            if (!CanAttack(attacker)) return 0;
            int defense = a.DamageType == DamageType.Slash ? d.SlashDefense : d.PierceDefense;
            long interpolation = Math.Max(0L, Math.Min(20L, 20L + attackerLevel - defenderLevel - defense));
            return a.MinAttack + (int)((a.MaxAttack - a.MinAttack) * interpolation / 20);
        }

        /// <summary>Return the equipped attack band and typed defense values used by combat before target-level interpolation.</summary>
        public static (int MinAttack,int MaxAttack,int SlashDefense,int PierceDefense) EquippedStats(UnitState unit) =>
            EquippedStats(unit,ClassicUnitCatalog.Get(unit.ClassId));

        /// <summary>Reuse the resolved definition on the combat path.</summary>
        private static (int MinAttack,int MaxAttack,int SlashDefense,int PierceDefense) EquippedStats(UnitState unit, ClassicUnitDefinition definition)
        {
            return (definition.MinAttack+unit.ItemAttack,definition.MaxAttack+unit.ItemAttack+unit.ItemMaxAttack,
                definition.SlashDefense+unit.ItemSlash,definition.PierceDefense+unit.ItemPierce);
        }

        /// <summary>Apply reversible item bonuses to the existing typed interpolation.</summary>
        public static int EquippedDamage(UnitState attacker, UnitState defender, int attackerLevel, int defenderLevel,
            bool maximumDamage = false, HeroFormation? attackFormation = null, HeroFormation? defenseFormation = null)
        {
            var definition = ClassicUnitCatalog.Get(attacker.ClassId);
            if (definition.DamageType != DamageType.Slash && definition.DamageType != DamageType.Pierce) return 0;
            var a = EquippedStats(attacker,definition); var d = EquippedStats(defender);
            int defense = definition.DamageType == DamageType.Slash ? d.SlashDefense : d.PierceDefense;
            // The original descriptions state +100% defense in Block and +50% attack in Line.
            // Applying them to this project's typed defense and resolved attack is provisional.
            // Raw XML-only wing, pierce and range values remain inactive until calibrated.
            if (defenseFormation == HeroFormation.Block) defense *= 2;
            long interpolation = maximumDamage ? 20 : Math.Max(0L, Math.Min(20L, 20L + attackerLevel - defenderLevel - defense));
            int hit = a.MinAttack + (int)((a.MaxAttack - a.MinAttack) * interpolation / 20);
            return attackFormation == HeroFormation.Line ? hit * 150 / 100 : hit;
        }

        /// <summary>Compatibility entry point for equal-level reference damage; IDs and tick no longer randomize a strike.</summary>
        public static int Damage(ClassicUnitClass attacker, ClassicUnitClass defender, int attackerId, int defenderId, int tick) =>
            LevelDamage(attacker, defender, 1, 1);
    }
}
