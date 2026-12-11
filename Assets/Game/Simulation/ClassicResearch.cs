using System;

namespace Aoc.Simulation
{
    public enum SettlementService { Barracks, Blacksmith, Tavern, Arena, Religion }
    public enum ResearchStatus { Available, Invalid, NotOwned, Completed, Busy, MissingPrerequisite, InsufficientGold, ServiceUnavailable }
    internal enum ResearchOperationKind { NameSet, NamePlr, ReqSet, ReqPlr, SetsSet, SetsPlr }
    internal readonly struct ResearchOperation
    {
        public readonly ResearchOperationKind Kind;
        public readonly string Key;
        public readonly int Value;
        public ResearchOperation(ResearchOperationKind kind, string key, int value) { Kind = kind; Key = key; Value = value; }
    }
    public sealed class ResearchDefinition
    {
        public readonly string Name;
        public readonly SettlementService Service;
        public readonly Civilization Nation;
        public readonly int Gold, Seconds;
        internal readonly ResearchOperation[] Operations;
        internal ResearchDefinition(string name, SettlementService service, Civilization nation, int gold, int seconds, params ResearchOperation[] operations)
        { Name = name; Service = service; Nation = nation; Gold = gold; Seconds = seconds; Operations = operations; }
    }
    // Fixed research definitions and operation tables, read-only after initialization.
    // Keep the engine-free simulation independent of Unity.Scripting.
#pragma warning disable UAL0010, UAL0013
    /// <summary>Supported original research commands, with original costs, durations and scoped prerequisites.</summary>
    public static class ClassicResearch
    {
        private static readonly ResearchDefinition[] Entries =
        {
            new ResearchDefinition("Ritual chamber", SettlementService.Religion, Civilization.Gaul, 1000, 15, new ResearchOperation(ResearchOperationKind.NameSet, "Ritual chamber", 0)),
            new ResearchDefinition("Mass Heal", SettlementService.Religion, Civilization.Gaul, 1500, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Ritual chamber", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Mass Heal", 0)),
            new ResearchDefinition("Altar of Jupiter", SettlementService.Religion, Civilization.Roman, 1000, 15, new ResearchOperation(ResearchOperationKind.NameSet, "Altar of Jupiter", 0)),
            new ResearchDefinition("Wrath of Jupiter", SettlementService.Religion, Civilization.Roman, 2000, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Altar of Jupiter", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Wrath of Jupiter", 0)),
            new ResearchDefinition("Roman Archers", SettlementService.Blacksmith, Civilization.Roman, 800, 30, new ResearchOperation(ResearchOperationKind.NameSet, "RArcher", 0)),
            new ResearchDefinition("Roman Gladiator", SettlementService.Blacksmith, Civilization.Roman, 1800, 30, new ResearchOperation(ResearchOperationKind.NameSet, "RGladiator", 0)),
            new ResearchDefinition("Roman Principle", SettlementService.Blacksmith, Civilization.Roman, 2000, 30, new ResearchOperation(ResearchOperationKind.NameSet, "RSpearman", 0)),
            new ResearchDefinition("Roman Horseman", SettlementService.Blacksmith, Civilization.Roman, 1200, 30, new ResearchOperation(ResearchOperationKind.NameSet, "RHorseman", 0)),
            new ResearchDefinition("Roman Pretorian", SettlementService.Blacksmith, Civilization.Roman, 4000, 30, new ResearchOperation(ResearchOperationKind.NameSet, "RPretorian", 0)),
            new ResearchDefinition("Steel Weapons", SettlementService.Blacksmith, Civilization.Gaul, 800, 30, new ResearchOperation(ResearchOperationKind.NameSet, "Steel Weapons", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/GSwordsman", 4), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/GArcher", 4)),
            new ResearchDefinition("Gaul Axeman", SettlementService.Blacksmith, Civilization.Gaul, 1500, 30, new ResearchOperation(ResearchOperationKind.NameSet, "GAxeman", 0)),
            new ResearchDefinition("Gaul Spearman", SettlementService.Blacksmith, Civilization.Gaul, 1200, 30, new ResearchOperation(ResearchOperationKind.NameSet, "GSpearman", 0)),
            new ResearchDefinition("Gaul Horseman", SettlementService.Blacksmith, Civilization.Gaul, 1600, 30, new ResearchOperation(ResearchOperationKind.NameSet, "GHorseman", 0)),
            new ResearchDefinition("Gaul Woman Warrior", SettlementService.Blacksmith, Civilization.Gaul, 2200, 30, new ResearchOperation(ResearchOperationKind.ReqSet, "Steel Weapons", 0), new ResearchOperation(ResearchOperationKind.NameSet, "GWFighter", 0)),
            new ResearchDefinition("Barrack Level 1", SettlementService.Barracks, Civilization.Common, 500, 20, new ResearchOperation(ResearchOperationKind.NameSet, "Barrack Level 1", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "BarrackTrainTimeDecrease", 50)),
            new ResearchDefinition("Barrack Level 2", SettlementService.Barracks, Civilization.Common, 500, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Barrack Level 1", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Barrack Level 2", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "BarrackTrainTimeDecrease", 75)),
            new ResearchDefinition("GBarrack Level 3", SettlementService.Barracks, Civilization.Gaul, 500, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Barrack Level 2", 0), new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Barrack Level 3", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "BarrackTrainTimeDecrease", 87)),
            new ResearchDefinition("RBarrack Level 3", SettlementService.Barracks, Civilization.Roman, 500, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Barrack Level 2", 0), new ResearchOperation(ResearchOperationKind.ReqSet, "Gladiator Shows", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Barrack Level 3", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "BarrackTrainTimeDecrease", 87)),
            new ResearchDefinition("Free Beer", SettlementService.Tavern, Civilization.Gaul, 1000, 15, new ResearchOperation(ResearchOperationKind.NameSet, "Free Beer", 0)),
            new ResearchDefinition("Free Wine", SettlementService.Tavern, Civilization.Roman, 1000, 15, new ResearchOperation(ResearchOperationKind.NameSet, "Free Wine", 0)),
            new ResearchDefinition("Import horses", SettlementService.Tavern, Civilization.Roman, 1200, 15, new ResearchOperation(ResearchOperationKind.NameSet, "Import horses", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/RHorseman", 10), new ResearchOperation(ResearchOperationKind.ReqSet, "Free Wine", 0)),
            new ResearchDefinition("Buy map", SettlementService.Tavern, Civilization.Roman, 2000, 200, new ResearchOperation(ResearchOperationKind.ReqSet, "Free Wine", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Buy map", 0)),
            new ResearchDefinition("Food Tax", SettlementService.Tavern, Civilization.Gaul, 2000, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Free Beer", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Food Tax", 0)),
            new ResearchDefinition("Nordic trade routes", SettlementService.Tavern, Civilization.Gaul, 2000, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Free Beer", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Nordic trade routes", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "items/Bear teeth amulet", 1)),
            new ResearchDefinition("Herb Amulets of Luck", SettlementService.Tavern, Civilization.Gaul, 400, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Nordic trade routes", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Herb Amulets of Luck", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "items/Herb amulet of luck", 1)),
            new ResearchDefinition("Belts of Might", SettlementService.Tavern, Civilization.Gaul, 400, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Nordic trade routes", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Belts of Might", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "items/Belt of might", 1)),
            new ResearchDefinition("Fights", SettlementService.Arena, Civilization.Gaul, 2000, 25, new ResearchOperation(ResearchOperationKind.NameSet, "Fights", 0)),
            new ResearchDefinition("Gladiator Shows", SettlementService.Arena, Civilization.Roman, 2000, 25, new ResearchOperation(ResearchOperationKind.NameSet, "Gladiator Shows", 0)),
            new ResearchDefinition("Gaul Training 1", SettlementService.Arena, Civilization.Gaul, 1000, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.SetsPlr, "maxtrainlevel", 4), new ResearchOperation(ResearchOperationKind.NamePlr, "Training", 0)),
            new ResearchDefinition("Rome Training 1", SettlementService.Arena, Civilization.Roman, 1000, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Gladiator Shows", 0), new ResearchOperation(ResearchOperationKind.SetsPlr, "maxtrainlevel", 4), new ResearchOperation(ResearchOperationKind.NamePlr, "Training", 0)),
            new ResearchDefinition("Gaul Training 2", SettlementService.Arena, Civilization.Gaul, 1500, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.ReqPlr, "Training", 0), new ResearchOperation(ResearchOperationKind.SetsPlr, "maxtrainlevel", 8), new ResearchOperation(ResearchOperationKind.NamePlr, "Advanced Training", 0)),
            new ResearchDefinition("Rome Training 2", SettlementService.Arena, Civilization.Roman, 1500, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Gladiator Shows", 0), new ResearchOperation(ResearchOperationKind.ReqPlr, "Training", 0), new ResearchOperation(ResearchOperationKind.SetsPlr, "maxtrainlevel", 8), new ResearchOperation(ResearchOperationKind.NamePlr, "Advanced Training", 0)),
            new ResearchDefinition("Gaul Training 3", SettlementService.Arena, Civilization.Gaul, 2000, 15, new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.ReqPlr, "Advanced Training", 0), new ResearchOperation(ResearchOperationKind.SetsPlr, "maxtrainlevel", 12), new ResearchOperation(ResearchOperationKind.NamePlr, "Special training", 0)),
            new ResearchDefinition("Shrine of Thor", SettlementService.Arena, Civilization.Gaul, 2000, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Shrine of Thor", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/GVikingLord", 6)),
            new ResearchDefinition("Liberati guild", SettlementService.Arena, Civilization.Roman, 1600, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Gladiator Shows", 0), new ResearchOperation(ResearchOperationKind.NameSet, "Liberati guild", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/RLiberatus", 3)),
            new ResearchDefinition("Military Academy", SettlementService.Arena, Civilization.Roman, 3000, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Gladiator Shows", 0), new ResearchOperation(ResearchOperationKind.SetsSet, "levels/Hero", 12), new ResearchOperation(ResearchOperationKind.NameSet, "Military Academy", 0)),
            new ResearchDefinition("Ghoul Summoning", SettlementService.Religion, Civilization.Gaul, 1600, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Ritual chamber", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Ghoul Summoning", 0)),
            new ResearchDefinition("Invisibility", SettlementService.Religion, Civilization.Gaul, 500, 10, new ResearchOperation(ResearchOperationKind.ReqSet, "Ritual chamber", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Invisibility", 0)),
            new ResearchDefinition("Cloud of Plague", SettlementService.Religion, Civilization.Roman, 2000, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Altar of Jupiter", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Cloud of Plague", 0)),
            new ResearchDefinition("Beast control", SettlementService.Religion, Civilization.Gaul, 250, 20, new ResearchOperation(ResearchOperationKind.ReqSet, "Ritual chamber", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Beast control", 0)),
            new ResearchDefinition("Battle tactics", SettlementService.Arena, Civilization.Gaul, 2000, 25, new ResearchOperation(ResearchOperationKind.ReqSet, "Fights", 0), new ResearchOperation(ResearchOperationKind.NamePlr, "Battle tactics", 0)),
        };
        public const int ServiceCount = 5;
        public static int Count => Entries.Length;
        public static ResearchDefinition At(int index) => Entries[index];
        public static int Find(string name) { for (int i = 0; i < Entries.Length; i++) if (Entries[i].Name == name) return i; return -1; }
    }
#pragma warning restore UAL0010, UAL0013
}
