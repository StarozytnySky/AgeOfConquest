using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum GlobalRitual { WindOfWisdom, Starvation, GoldenRain, DeathWish, Bloodlust, TeutonUprising }

    /// <summary>Source-backed mage requirements and durations; partial effects use the original manual and scripts.</summary>
    public static class ClassicGlobalRituals
    {
        public const int WindManualLevelCap = 40, GoldenRainGold = 20, DeathWishDamage = 40;
        public const int PulseSeconds = 2;
        public const int TeutonDisasterCount = 20;
        // The script confirms cadence, not quantity. Use a provisional drain of 20 until native behavior is measured.
        public const int ProvisionalStarvationFood = 20;

        /// <summary>Expose executable ritual candidates; Starvation and Teuton Uprising remain provisional.</summary>
        public static bool IsImplemented(GlobalRitual ritual) => ritual == GlobalRitual.WindOfWisdom || ritual == GlobalRitual.GoldenRain ||
            ritual == GlobalRitual.DeathWish || ritual == GlobalRitual.Bloodlust || ritual == GlobalRitual.Starvation ||
            ritual == GlobalRitual.TeutonUprising;

        /// <summary>Apply personal level gains per sacrificed mage, capped at the manual's level 40. Native limit semantics remain open.</summary>
        public static void ApplyWindOfWisdom(ref UnitState unit, int sacrifices)
        {
            if (!unit.Alive || !ClassicProgression.Eligible(unit.ClassId) || sacrifices <= 0) return;
            int level = ClassicProgression.Level(unit.Experience);
            if (level >= WindManualLevelCap) return;
            int target = level + Math.Min(sacrifices, WindManualLevelCap - level);
            int increase = ClassicProgression.Threshold(target) - ClassicProgression.Threshold(level);
            ClassicProgression.Grant(ref unit, increase, WindManualLevelCap);
        }

        /// <summary>Increase only the gold store of a stronghold, clamping to the existing storage capacity.</summary>
        public static SettlementEconomy ApplyGoldenRain(SettlementEconomy stock, SettlementKind kind, int goldCapacity = -1)
        {
            if (kind == SettlementKind.Fortress || kind == SettlementKind.City)
                stock.Gold = (int)Math.Max(stock.Gold, Math.Min(goldCapacity < 0 ? ClassicEconomy.Capacity(kind) : goldCapacity, (long)stock.Gold + GoldenRainGold));
            return stock;
        }

        /// <summary>Drain local food only, clamping at zero. The manual names settlement stocks and mule cargo.</summary>
        public static int StarvationFood(int food) => food <= ProvisionalStarvationFood ? 0 : food-ProvisionalStarvationFood;

        /// <summary>Reduce a settlement's food without affecting gold or population.</summary>
        public static SettlementEconomy ApplyStarvation(SettlementEconomy stock)
        {
            stock.Food = StarvationFood(stock.Food);
            return stock;
        }

        /// <summary>Reduce only living mule cargo; personal food, gold and ship cargo are unaffected.</summary>
        public static void ApplyStarvation(ref UnitState unit)
        {
            if (unit.Alive && unit.ClassId == ClassicUnitClass.Wagon)
                unit.CargoFood = StarvationFood(unit.CargoFood);
        }

        public static int RequiredMages(GlobalRitual ritual) => ritual switch
        {
            GlobalRitual.WindOfWisdom => 1, GlobalRitual.Starvation => 3, GlobalRitual.GoldenRain => 5,
            GlobalRitual.DeathWish => 6, GlobalRitual.Bloodlust => 8, GlobalRitual.TeutonUprising => 10,
            _ => throw new ArgumentOutOfRangeException(nameof(ritual))
        };
        public static int DurationSeconds(GlobalRitual ritual) => ritual switch
        {
            GlobalRitual.WindOfWisdom => 0, GlobalRitual.Starvation => 300, GlobalRitual.GoldenRain => 120,
            GlobalRitual.DeathWish => 60, GlobalRitual.Bloodlust => 360, GlobalRitual.TeutonUprising => 300,
            _ => throw new ArgumentOutOfRangeException(nameof(ritual))
        };
    }

    public sealed partial class Match
    {
        private const int StonehengeSight = 900 * ReferenceScale;
        private readonly List<int> globalCasters = new List<int>(10);
        private int globalRitualEnd, globalRitualOwner = -1, globalRitualNextPulse;
        private GlobalRitual globalRitualKind;
        private readonly List<Position> stonehengeSites = new List<Position>();
        private readonly List<bool> stonehengeSecondVariants = new List<bool>();
        private int globalRitualSite = -1;
        public int StonehengeCount => stonehengeSites.Count;
        public bool HasStonehenge => StonehengeCount != 0;
        public Position StonehengePosition => HasStonehenge ? stonehengeSites[0] : default;
        public int ActiveGlobalRitualSite => GlobalRitualActive ? globalRitualSite : -1;

        /// <summary>Read the position of one independent authored landmark.</summary>
        public Position StonehengeAt(int site) => stonehengeSites[site];

        /// <summary>Preserve the second original graphical variant rather than collapsing both classes.</summary>
        public bool StonehengeSecondVariantAt(int site) => stonehengeSecondVariants[site];

        /// <summary>Register a stable landmark identity, including its original visual variant.</summary>
        private int AddStonehenge(Position position, bool secondVariant = false)
        {
            int site = stonehengeSites.Count;
            stonehengeSites.Add(position); stonehengeSecondVariants.Add(secondVariant);
            return site;
        }
        public bool GlobalRitualActive => globalRitualEnd > Tick && globalCasters.Count > 0;
        public GlobalRitual? ActiveGlobalRitual => GlobalRitualActive ? globalRitualKind : (GlobalRitual?)null;
        public int GlobalRitualRemaining => GlobalRitualActive ? globalRitualEnd - Tick : 0;
        public bool BloodlustActive => GlobalRitualActive && globalRitualKind == GlobalRitual.Bloodlust;
        public int BloodlustRemaining => BloodlustActive ? GlobalRitualRemaining : 0;

        /// <summary>Choose a reachable, unoccupied point near a neutral site; native map placement remains open.</summary>
        private void SeedStonehenge(ProceduralTerrain terrain)
        {
            if (!InfrastructureEnabled) return;
            if (UsesGeneratedSettlementLayout)
            {
                uint random=unchecked((uint)terrain.Seed^0xBC817F21u);
                if (TryGeneratedFeaturePosition(terrain,ref random,2,out Position point)) AddStonehenge(point);
                return;
            }
            foreach (var site in settlements)
            {
                if (site.Owner >= 0) continue;
                Position desired = World.Clamp(new Position(site.Position.X + 6000,site.Position.Z + 4000));
                if (!TryLocalRecruitPlacement(site.Position,desired,out Position location)) continue;
                bool clear = true;
                foreach (var other in settlements) if (other.Position.DistanceSquared(location) < 4000L*4000) { clear = false; break; }
                foreach (var ruin in ruins) if (ruin.Position.DistanceSquared(location) < 3000L*3000) { clear = false; break; }
                if (!clear) continue;
                AddStonehenge(location); break;
            }
        }

        /// <summary>Compatibility query for the first landmark.</summary>
        public bool CanSeeStonehenge(int faction) => CanSeeStonehenge(faction,0);

        /// <summary>Visibility belongs to the selected source landmark.</summary>
        public bool CanSeeStonehenge(int faction,int site) => ValidPlayer(faction) && (uint)site < StonehengeCount &&
            (Fog == null || Fog.At(faction,stonehengeSites[site]) == FogState.Visible);

        /// <summary>Count living, controllable mages in the original Stonehenge sight radius.</summary>
        public int StonehengeMageCount(int faction) => StonehengeMageCount(faction,0);

        /// <summary>Count only eligible mages in the selected landmark's own sight area.</summary>
        public int StonehengeMageCount(int faction,int site)
        {
            if ((uint)site >= StonehengeCount || !ValidPlayer(faction) || IsEliminated(faction)) return 0;
            int count = 0;
            for (int i = 0; i < units.Count; i++) if (EligibleGlobalMage(faction,units[i],site)) count++;
            return count;
        }

        /// <summary>Apply the original 900-unit sight radius in the correct world projection.</summary>
        private bool EligibleGlobalMage(int faction,UnitState mage,int site)
        {
            int sight = NativePlan == null ? StonehengeSight : (900 * 125 + 4) / 8;
            return CanControlUnit(faction,mage) && IsHealer(mage) && !IsChannelingRitual(mage.Id) &&
                mage.Position.DistanceSquared(stonehengeSites[site]) <= (long)sight*sight;
        }

        /// <summary>Queue an implemented ritual with enough visible controllable mages; revalidate at the tick boundary.</summary>
        public bool QueueGlobalRitual(int faction, GlobalRitual ritual) => QueueGlobalRitual(faction,ritual,0);

        /// <summary>Queue a ritual at an explicitly selected landmark; concurrent global effects remain disabled.</summary>
        public bool QueueGlobalRitual(int faction, GlobalRitual ritual,int site)
        {
            if (!CanStartGlobalRitual(faction,ritual,site)) return false;
            orders.Add(new Order { Kind = OrderKind.GlobalRitual, Faction = faction, GlobalRitual = ritual, TargetId = site }); return true;
        }

        /// <summary>Share the source no-tents prerequisite and mage checks between HUD and order admission.</summary>
        public bool CanStartGlobalRitual(int faction, GlobalRitual ritual, int site) =>
            ClassicGlobalRituals.IsImplemented(ritual) && Result == MatchResult.Running &&
            CanSeeStonehenge(faction,site) && globalCasters.Count == 0 &&
            (ritual != GlobalRitual.TeutonUprising || TeutonCampCount != 0) &&
            StonehengeMageCount(faction,site) >= ClassicGlobalRituals.RequiredMages(ritual);

        /// <summary>Preserve the existing Bloodlust entry point.</summary>
        public bool QueueBloodlust(int faction) => QueueGlobalRitual(faction, GlobalRitual.Bloodlust);

        /// <summary>Use stable mage IDs; Wind sacrifices every eligible mage immediately, timed rituals use their required count.</summary>
        private void ApplyGlobalRitual(Order order)
        {
            GlobalRitual ritual = order.GlobalRitual;
            int site = order.TargetId;
            if (!CanStartGlobalRitual(order.Faction,ritual,site)) return;
            int required = ClassicGlobalRituals.RequiredMages(ritual);
            var candidates = new List<int>();
            for (int i = 0; i < units.Count; i++) if (EligibleGlobalMage(order.Faction,units[i],site)) candidates.Add(units[i].Id);
            if (candidates.Count < required) return;
            candidates.Sort();
            if (ritual == GlobalRitual.WindOfWisdom)
            {
                // The native script passes every eligible mage count and sacrifices the complete list.
                foreach (int id in candidates) { CancelTactical(id); DamageItemTarget(id,int.MaxValue); }
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState unit = units[i];
                    ClassicGlobalRituals.ApplyWindOfWisdom(ref unit,candidates.Count);
                    units[i] = unit;
                }
                return;
            }
            for (int i = 0; i < required; i++)
            {
                int id = candidates[i]; CancelTactical(id); SuspendHeroFollow(id);
                var mage = units[unitSlots[id]]; ApplyMoveTo(id,mage.Position,0);
                mage = units[unitSlots[id]]; mage.TacticalMode = TacticalOrderMode.StandGround; mage.TacticalDestination = mage.Position; units[unitSlots[id]] = mage;
                globalCasters.Add(id);
            }
            globalRitualKind = ritual;
            globalRitualOwner = order.Faction; globalRitualSite = site;
            globalRitualEnd = Tick + ClassicGlobalRituals.DurationSeconds(ritual) * TicksPerSecond;
            globalRitualNextPulse = Tick; // Original wait script starts with a zero countdown.
        }

        /// <summary>Replacement orders release a contributor; an empty ritual cannot continue.</summary>
        private void CancelGlobalRitual(int id) => globalCasters.Remove(id);

        /// <summary>Remove dead or no-longer-controllable contributors without modifying the unit store.</summary>
        private void PruneGlobalCasters()
        {
            for (int i = globalCasters.Count - 1; i >= 0; i--)
                if (!TryGetUnit(globalCasters[i],out UnitState mage) || !CanControlUnit(globalRitualOwner,mage)) globalCasters.RemoveAt(i);
        }

        /// <summary>Reset the active ritual after cancellation or expiration.</summary>
        private void ResetGlobalRitual()
        {
            globalCasters.Clear(); globalRitualEnd = 0; globalRitualOwner = -1; globalRitualNextPulse = 0; globalRitualSite = -1;
        }

        /// <summary>Apply periodic manual-backed effects to all eligible targets, including both factions.</summary>
        private void PulseGlobalRitual()
        {
            if (globalRitualKind == GlobalRitual.GoldenRain)
            {
                for (int i = 0; i < settlements.Count; i++)
                    localEconomies[i] = ClassicGlobalRituals.ApplyGoldenRain(localEconomies[i],settlements[i].Kind,SettlementStockCapacity(i,true));
            }
            else if (globalRitualKind == GlobalRitual.Starvation)
            {
                for (int i = 0; i < settlements.Count; i++)
                    localEconomies[i] = ClassicGlobalRituals.ApplyStarvation(localEconomies[i]);
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState unit = units[i];
                    if (!unit.Alive || unit.ClassId != ClassicUnitClass.Wagon) continue;
                    ClassicGlobalRituals.ApplyStarvation(ref unit);
                    units[i] = unit;
                }
            }
            else if (globalRitualKind == GlobalRitual.DeathWish)
            {
                // Casualties are retired later in the authoritative tick, so dense slots stay stable.
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState unit = units[i];
                    if (unit.Alive && IsHealer(unit)) DamageItemTarget(unit.Id,ClassicGlobalRituals.DeathWishDamage);
                }
            }
        }

        /// <summary>Resolve timed pulses, early cancellation, and deadline sacrifice on fixed simulation ticks.</summary>
        private void ResolveGlobalRitual()
        {
            if (globalCasters.Count == 0) { ResetGlobalRitual(); return; }
            PruneGlobalCasters();
            if (globalCasters.Count == 0) { ResetGlobalRitual(); return; }
            if (Tick >= globalRitualEnd)
            {
                // The source wait script invokes TeutonDisaster only on completion, before sacrificing surviving mages.
                if (globalRitualKind == GlobalRitual.TeutonUprising) LaunchTeutonUprising();
                int[] sacrificed = globalCasters.ToArray(); ResetGlobalRitual();
                foreach (int id in sacrificed) DamageItemTarget(id,int.MaxValue);
                return;
            }
            if ((globalRitualKind == GlobalRitual.GoldenRain || globalRitualKind == GlobalRitual.DeathWish || globalRitualKind == GlobalRitual.Starvation) && Tick >= globalRitualNextPulse)
            {
                PulseGlobalRitual();
                globalRitualNextPulse = Tick + ClassicGlobalRituals.PulseSeconds * TicksPerSecond;
                PruneGlobalCasters();
                if (globalCasters.Count == 0) ResetGlobalRitual();
            }
        }
    }
}
