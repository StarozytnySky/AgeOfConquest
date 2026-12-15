using System;

namespace Aoc.Simulation
{
    // Stable identifiers in original ITEMS.XML order. Quest gems are not distributed in skirmish.
    public enum ClassicItem { None, BearTeethAmulet, HerbAmulet, BeltOfMight, RyeSpikes, SnakeSkin, BeltOfSnakes, EagleFeather, FeatherAmulet, KingsBelt, PoisonMushroom, HealingHerbs, HealingWater, BoarTooth, BoarTeeth, HornOfVictory, DruidAsh, FingerOfDeath, FurGloves, ConcentrationStone, Bloodstone, FadedGem, GlowingGem, GemOfPower }

    public readonly struct ClassicItemSpec
    {
        public readonly string Name;
        public readonly int Uses, Health, Attack, MaxAttack, Slash, Pierce, Level, Experience;
        public readonly bool Active, Targeted, Cursed;
        public ClassicItemSpec(string name, int uses = 0, int health = 0, int attack = 0, int maxAttack = 0, int slash = 0, int pierce = 0, int level = 0, int experience = 0, bool active = false, bool targeted = false, bool cursed = false)
        { Name = name; Uses = uses; Health = health; Attack = attack; MaxAttack = maxAttack; Slash = slash; Pierce = pierce; Level = level; Experience = experience; Active = active; Targeted = targeted; Cursed = cursed; }
    }

    // Fixed reference definitions, never mutated or reset between matches.
    // Keep the engine-free simulation independent of Unity.Scripting.
#pragma warning disable UAL0010, UAL0013
    public static class ClassicItems
    {
        public const int Slots = 4;

        /// <summary>Supported humanoid Unit descendants. The transport, naval and wildlife interfaces remain separate.</summary>
        public static bool CanCarry(ClassicUnitClass id) => ClassicProgression.Eligible(id) || id == ClassicUnitClass.Peasant;

        /// <summary>Military inherits Melee or Ranged; the two mage classes inherit Peaceful in CK.</summary>
        public static bool IsMilitaryFoodRecipient(ClassicUnitClass id) => ClassicProgression.Eligible(id) &&
            id != ClassicUnitClass.GDruid && id != ClassicUnitClass.RPriest;
        private static readonly ClassicItemSpec[] Specs = {
            new ClassicItemSpec("Empty"),
            new ClassicItemSpec("Bear teeth amulet", maxAttack: 4),
            new ClassicItemSpec("Herb amulet of luck", pierce: 4),
            new ClassicItemSpec("Belt of might", slash: 4),
            new ClassicItemSpec("Rye spikes", uses: 200, active: true),
            new ClassicItemSpec("Snake skin", attack: 10),
            new ClassicItemSpec("Belt of snakes", attack: 30),
            new ClassicItemSpec("Eagle feather", health: 200),
            new ClassicItemSpec("Feather amulet", health: 400),
            new ClassicItemSpec("King's belt", health: 600, slash: 10, pierce: 10),
            new ClassicItemSpec("Poison mushroom", uses: 1, active: true),
            new ClassicItemSpec("Healing herbs", uses: 1, active: true),
            new ClassicItemSpec("Healing water", uses: 1000, active: true),
            new ClassicItemSpec("Boar tooth", experience: 16, active: true, targeted: true),
            new ClassicItemSpec("Boar teeth", level: 5),
            new ClassicItemSpec("Horn of victory", uses: 10, active: true),
            new ClassicItemSpec("Ash of druid heart", uses: 10, active: true),
            new ClassicItemSpec("Finger of death", uses: 6, active: true),
            new ClassicItemSpec("Fur gloves of health", health: 1200, active: true),
            new ClassicItemSpec("Concentration stone", maxAttack: 60, active: true, targeted: true),
            new ClassicItemSpec("Bloodstone"),
            new ClassicItemSpec("Faded gem", cursed: true),
            new ClassicItemSpec("Glowing gem", cursed: true),
            new ClassicItemSpec("Gem of power", cursed: true)
        };
        /// <summary>Resolve an exact original ordinary item name without substituting quest items.</summary>
        public static bool TryFromSourceName(string name,out ClassicItem kind)
        {
            for (int i=1;i<(int)ClassicItem.Bloodstone;i++)
                if (string.Equals(name,Specs[i].Name,StringComparison.OrdinalIgnoreCase))
                { kind=(ClassicItem)i; return true; }
            kind=ClassicItem.None; return false;
        }

        public static ClassicItemSpec Get(ClassicItem item) => (uint)item < (uint)Specs.Length ? Specs[(int)item] : throw new ArgumentOutOfRangeException(nameof(item));
    }

#pragma warning restore UAL0010, UAL0013

    public struct ItemInstance
    {
        public int Id, Remaining;
        public ClassicItem Kind;
        public bool Empty => Kind == ClassicItem.None;
    }

    public struct GroundItem
    {
        public ItemInstance Item;
        public Position Position;
        // Presentation provenance only: a source chest or decorative holder has its own persistent body.
        public bool InNativeChest;
    }
}
