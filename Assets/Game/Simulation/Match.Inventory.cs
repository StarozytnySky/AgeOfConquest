using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        // Source GiveDistance=25 and BoarToothUseRadius=400. Preserve the legacy procedural pickup radius.
        private int ItemReach => NativePlan==null ? 2000 : ClassicUnitCatalog.ReferenceDistance(25,true);
        private int BoarToothRadius => ClassicUnitCatalog.ReferenceDistance(400,NativePlan!=null);
        private readonly Dictionary<int, ItemInstance[]> inventories = new Dictionary<int, ItemInstance[]>();
        private readonly List<GroundItem> groundItems = new List<GroundItem>();
        private readonly SortedDictionary<int, int> itemApproaches = new SortedDictionary<int, int>();
        private readonly List<int> finishedItemApproaches = new List<int>();
        private readonly SortedDictionary<int, Order> targetedItemApproaches = new SortedDictionary<int, Order>();
        private readonly List<int> itemTargets = new List<int>();
        private readonly List<(int Tick, int Target)> pendingFingerDeaths = new List<(int, int)>();
        private int nextItemId = 1;

        public int GroundItemCount => groundItems.Count;
        public GroundItem GroundItemAt(int index) => groundItems[index];
        /// <summary>Ordinary land units use the same bounded inventory as heroes; transport and wildlife retain their separate panels.</summary>
        public bool CanUseInventory(int faction, int unitId) => ClassicRules && !benchmark && OwnsLivingUnit(faction, unitId) &&
            ClassicItems.CanCarry(units[unitSlots[unitId]].ClassId);

        /// <summary>Read a slot of a living owned field unit without allocating an empty inventory.</summary>
        public ItemInstance InventoryAt(int faction, int hero, int slot) => (uint)slot < ClassicItems.Slots && CanUseInventory(faction, hero) && inventories.TryGetValue(hero, out var bag) ? bag[slot] : default;
        public bool CanSeeItem(int faction, GroundItem item) => (uint)faction < PlayerCount && (Fog == null || Fog.At(faction, item.Position) == FogState.Visible);

        /// <summary>Scenario-authoring entry point; no player order can manufacture an item.</summary>
        internal int PlaceItem(ClassicItem kind, Position position, bool inNativeChest = false)
        {
            if (kind == ClassicItem.None || !World.Contains(position) || navigation != null && !navigation.IsWalkable(position)) return -1;
            var item = new ItemInstance { Id = nextItemId++, Kind = kind, Remaining = ClassicItems.Get(kind).Uses };
            groundItems.Add(new GroundItem { Item = item, Position = position, InNativeChest = inNativeChest });
            return item.Id;
        }

        /// <summary>Provisional skirmish item placement, independent of the original campaign scripts.</summary>
        private void SeedSkirmishItems(ProceduralTerrain terrain)
        {
            ClassicItem[] types = { ClassicItem.HealingHerbs, ClassicItem.BearTeethAmulet, ClassicItem.EagleFeather, ClassicItem.RyeSpikes, ClassicItem.HealingWater, ClassicItem.BeltOfMight, ClassicItem.BoarTeeth, ClassicItem.HornOfVictory, ClassicItem.HerbAmulet, ClassicItem.PoisonMushroom, ClassicItem.SnakeSkin, ClassicItem.BeltOfSnakes, ClassicItem.FeatherAmulet, ClassicItem.KingsBelt, ClassicItem.BoarTooth, ClassicItem.DruidAsh, ClassicItem.FingerOfDeath, ClassicItem.FurGloves, ClassicItem.ConcentrationStone };
            if (UsesGeneratedSettlementLayout)
            {
                uint random=unchecked((uint)terrain.Seed^0x6E459AF1u);
                for (int i=PlayerCount;i<settlements.Count;i++)
                    if (settlements[i].Owner<0 && settlements[i].Kind!=SettlementKind.Shipyard &&
                        TryGeneratedFeaturePosition(terrain,ref random,1,out Position point))
                        PlaceItem(types[(i-PlayerCount)%types.Length],point);
                return;
            }
            for (int i = 2; i < settlements.Count; i++)
            {
                Position p = World.Clamp(new Position(settlements[i].Position.X + 2800, settlements[i].Position.Z));
                if (navigation == null || navigation.TryFindPlacement(p, 0, out p)) PlaceItem(types[(i - 2) % types.Length], p);
            }
        }

        public bool QueueItemPickup(int faction, int hero, int item)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !CanUseInventory(faction, hero)) return false;
            int index = GroundIndex(item);
            if (index < 0 || !CanSeeItem(faction, groundItems[index]) || FreeItemSlot(hero) < 0 ||
                !TryGetUnit(hero, out UnitState owner) || !CanApproachItem(owner.Position, groundItems[index].Position, ItemReach)) return false;
            orders.Add(new Order { Kind = OrderKind.ItemPickup, Faction = faction, UnitId = hero, TargetId = item }); return true;
        }
        public bool QueueItemDrop(int faction, int hero, int slot) => QueueItemSlot(OrderKind.ItemDrop, faction, hero, slot, -1);
        public bool QueueItemTransfer(int faction, int hero, int slot, int recipient) => QueueItemSlot(OrderKind.ItemTransfer, faction, hero, slot, recipient);
        public bool QueueItemUse(int faction, int hero, int slot, int target = -1) => QueueItemSlot(OrderKind.ItemUse, faction, hero, slot, target);

        private bool QueueItemSlot(OrderKind kind, int faction, int hero, int slot, int target)
        {
            ItemInstance item = InventoryAt(faction, hero, slot);
            if (!ClassicRules || Result != MatchResult.Running || item.Empty) return false;
            var spec = ClassicItems.Get(item.Kind);
            if ((kind == OrderKind.ItemDrop || kind == OrderKind.ItemTransfer) && spec.Cursed ||
                kind == OrderKind.ItemUse && !spec.Active) return false;
            if (kind == OrderKind.ItemTransfer && (target == hero || !CanUseInventory(faction, target) || FreeItemSlot(target) < 0)) return false;
            orders.Add(new Order { Kind = kind, Faction = faction, UnitId = hero, SettlementId = slot, TargetId = target, ExpectedItem = item.Id }); return true;
        }
        private int GroundIndex(int item) { for (int i = 0; i < groundItems.Count; i++) if (groundItems[i].Item.Id == item) return i; return -1; }
        private int FreeItemSlot(int hero)
        {
            if (!inventories.TryGetValue(hero, out var bag)) return 0;
            for (int i = 0; i < bag.Length; i++) if (bag[i].Empty) return i;
            return -1;
        }
        private ItemInstance[] Bag(int hero)
        {
            if (!inventories.TryGetValue(hero, out var bag)) inventories.Add(hero, bag = new ItemInstance[ClassicItems.Slots]);
            return bag;
        }
        private void ApplyItemOrder(Order order)
        {
            if (!CanUseInventory(order.Faction, order.UnitId)) return;
            int hero = order.UnitId;
            if (order.Kind == OrderKind.ItemPickup)
            {
                int index = GroundIndex(order.TargetId);
                if (index < 0 || FreeItemSlot(hero) < 0 || !CanSeeItem(order.Faction, groundItems[index]) ||
                    !TryGetUnit(hero, out UnitState picker) || !CanApproachItem(picker.Position, groundItems[index].Position, ItemReach)) return;
                CancelTactical(hero); SuspendHeroFollow(hero);
                ApplyMoveTo(hero, groundItems[index].Position, 0);
                itemApproaches[hero] = order.TargetId;
                return;
            }
            int slot = order.SettlementId;
            ItemInstance item = InventoryAt(order.Faction, hero, slot);
            if (item.Empty || item.Id != order.ExpectedItem) return;
            var spec = ClassicItems.Get(item.Kind);
            UnitState owner = units[unitSlots[hero]];
            if (order.Kind == OrderKind.ItemDrop || order.Kind == OrderKind.ItemTransfer)
            {
                if (spec.Cursed) return;
                if (order.Kind == OrderKind.ItemTransfer)
                {
                    if (order.TargetId == hero || !CanUseInventory(order.Faction, order.TargetId) || FreeItemSlot(order.TargetId) < 0 ||
                        !TryGetUnit(order.TargetId, out UnitState recipient)) return;
                    if (owner.Position.DistanceSquared(recipient.Position) > (long)ItemReach * ItemReach)
                    { if (CanApproachItem(owner.Position, recipient.Position, ItemReach)) ApproachItemTarget(order, recipient); return; }
                    Bag(order.TargetId)[FreeItemSlot(order.TargetId)] = item;
                    RefreshItemBonuses(order.TargetId);
                }
                else groundItems.Add(new GroundItem { Item = item, Position = owner.Position });
                Bag(hero)[slot] = default; RefreshItemBonuses(hero);
                if (CanSeeUnit(0,owner)) RecordClassicEffectAudio(owner.Position,
                    order.Kind == OrderKind.ItemTransfer ? "itemputinholder" : "itemdrop");
                return;
            }
            if (!spec.Active) return;
            if (item.Kind == ClassicItem.BoarTooth && TryGetUnit(order.TargetId, out UnitState victim) && victim.OnField &&
                IsHostile(owner.Faction, victim.Faction) && CanSeeUnit(owner.Faction, victim) &&
                owner.Position.DistanceSquared(victim.Position) >= (long)BoarToothRadius * BoarToothRadius)
            { if (CanApproachItem(owner.Position, victim.Position, BoarToothRadius - 1)) ApproachItemTarget(order, victim); return; }
            int spent = UseItem(owner, item, order.TargetId);
            if (spent <= 0 || spec.Uses == 0) return;
            item.Remaining = Math.Max(0, item.Remaining - spent);
            Bag(hero)[slot] = item.Remaining == 0 ? default : item;
            RefreshItemBonuses(hero);
        }
        private void ResolveItemApproaches()
        {
            finishedItemApproaches.Clear();
            foreach (var pair in itemApproaches)
            {
                int index = GroundIndex(pair.Value);
                if (!TryGetUnit(pair.Key, out UnitState hero) || !hero.OnField || !CanUseInventory(hero.Faction,pair.Key) ||
                    index < 0 || FreeItemSlot(pair.Key) < 0 || !hero.Destination.Equals(groundItems[index].Position) ||
                    !CanSeeItem(hero.Faction,groundItems[index]))
                { finishedItemApproaches.Add(pair.Key); continue; }
                GroundItem ground = groundItems[index];
                if (hero.Position.DistanceSquared(ground.Position) > (long)ItemReach * ItemReach) continue;
                Bag(pair.Key)[FreeItemSlot(pair.Key)] = ground.Item;
                groundItems.RemoveAt(index); NotifyNativeWitchHutPickup(ground.Item.Id);
                if (CanSeeUnit(0,hero)) RecordClassicEffectAudio(hero.Position,"itemgotfromholder");
                // Stop at the interaction radius instead of continuing through the holder.
                hero.Destination=hero.Position; hero.TacticalDestination=hero.Position; units[unitSlots[hero.Id]]=hero;
                RefreshItemBonuses(pair.Key); finishedItemApproaches.Add(pair.Key);
            }
            foreach (int id in finishedItemApproaches) itemApproaches.Remove(id);
            ResolveTargetedItemApproaches();
        }
        /// <summary>Reject disconnected static land approaches, but permit interactions already within reach.</summary>
        private bool CanApproachItem(Position from, Position to, int reach) =>
            from.DistanceSquared(to) <= (long)reach * reach ||
            navigation == null || navigation.IsWalkable(to) && navigation.AreStaticallyConnected(from, to);

        private void ApproachItemTarget(Order order, UnitState target)
        {
            CancelTactical(order.UnitId); SuspendHeroFollow(order.UnitId);
            ApplyMoveTo(order.UnitId, target.Position, 0);
            targetedItemApproaches[order.UnitId] = order;
        }
        private readonly List<Order> readyItemActions = new List<Order>();
        private void ResolveTargetedItemApproaches()
        {
            finishedItemApproaches.Clear(); readyItemActions.Clear();
            foreach (var pair in targetedItemApproaches)
            {
                Order order = pair.Value;
                if (!TryGetUnit(pair.Key, out UnitState hero) || !CanUseInventory(order.Faction, pair.Key) || InventoryAt(order.Faction, pair.Key, order.SettlementId).Id != order.ExpectedItem ||
                    !TryGetUnit(order.TargetId, out UnitState target) || !target.OnField ||
                    (order.Kind == OrderKind.ItemTransfer ? target.Faction != hero.Faction || !CanUseInventory(hero.Faction, target.Id) || FreeItemSlot(target.Id) < 0 :
                        !IsHostile(hero.Faction, target.Faction) || !CanSeeUnit(hero.Faction, target)))
                { finishedItemApproaches.Add(pair.Key); if (hero.OnField) { hero.Destination = hero.Position; units[unitSlots[hero.Id]] = hero; } continue; }
                long distance = hero.Position.DistanceSquared(target.Position);
                bool reached = order.Kind == OrderKind.ItemTransfer ? distance <= (long)ItemReach * ItemReach : distance < (long)BoarToothRadius * BoarToothRadius;
                if (reached) { finishedItemApproaches.Add(pair.Key); readyItemActions.Add(order); hero.Destination = hero.Position; }
                else if (CanApproachItem(hero.Position, target.Position, order.Kind == OrderKind.ItemTransfer ? ItemReach : BoarToothRadius - 1))
                    hero.Destination = target.Position;
                else { finishedItemApproaches.Add(pair.Key); hero.Destination = hero.Position; }
                units[unitSlots[hero.Id]] = hero;
            }
            foreach (int id in finishedItemApproaches) targetedItemApproaches.Remove(id);
            foreach (Order order in readyItemActions) ApplyItemOrder(order);
        }
        private void RefreshItemBonuses(int hero)
        {
            if (!unitSlots.TryGetValue(hero, out int slot)) return;
            UnitState unit = units[slot]; int old = ClassicProgression.MaximumHealth(unit);
            unit.ItemHealth = unit.ItemAttack = unit.ItemMaxAttack = unit.ItemSlash = unit.ItemPierce = unit.ItemLevel = unit.ItemExperience = 0;
            if (inventories.TryGetValue(hero, out var bag)) foreach (var item in bag)
            {
                var s = ClassicItems.Get(item.Kind);
                unit.ItemHealth += s.Health; unit.ItemAttack += s.Attack; unit.ItemMaxAttack += s.MaxAttack;
                unit.ItemSlash += s.Slash; unit.ItemPierce += s.Pierce; unit.ItemLevel += s.Level; unit.ItemExperience += s.Experience;
            }
            if (unit.Alive) unit.Health = Math.Max(1, Math.Min(ClassicProgression.MaximumHealth(unit), unit.Health + ClassicProgression.MaximumHealth(unit) - old));
            units[slot] = unit;
        }
        private void RetireItems(UnitState unit)
        {
            itemApproaches.Remove(unit.Id); targetedItemApproaches.Remove(unit.Id);
            if (!inventories.TryGetValue(unit.Id, out var bag)) return;
            foreach (ItemInstance item in bag) if (!item.Empty) groundItems.Add(new GroundItem { Item = item, Position = unit.Position });
            inventories.Remove(unit.Id);
        }
        private void HealItemTarget(int id, int amount)
        {
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            UnitState u = units[slot]; if (!u.Alive || amount <= 0) return;
            int before = u.Health;
            u.Health = (int)Math.Min(GetUnitSpec(u).Health, (long)u.Health + amount); units[slot] = u;
            if (u.Health > before) RecordWorldEffect(u,ClassicWorldEffectKind.Heal);
        }
        /// <summary>Apply non-direct damage; hostile provenance is optional and never inferred from self-costs.</summary>
        private void DamageItemTarget(int id, int amount, int sourceFaction = -1, int sourceUnit = -1, bool hostileNeutral = false)
        {
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            UnitState u = units[slot]; if (!u.Alive || amount <= 0) return;
            if (hostileNeutral || ValidPlayer(sourceFaction) && IsHostile(sourceFaction, u.Faction))
                RecordHeroThreat(u, sourceUnit);
            if (u.TrainingPartnerId >= 0)
            {
                int partnerId = u.TrainingPartnerId;
                u.TrainingPartnerId = -1; u.Destination = u.Position;
                if (unitSlots.TryGetValue(partnerId, out int partnerSlot))
                {
                    UnitState partner = units[partnerSlot];
                    if (partner.TrainingPartnerId == id)
                    {
                        partner.TrainingPartnerId = -1; partner.Destination = partner.Position;
                        units[partnerSlot] = partner;
                    }
                }
            }
            int actualDamage=Math.Min(u.Health,amount);
            u.Health = Math.Max(0, u.Health - amount);
            if (!u.Alive) { hasCasualties = true; living[u.Faction]--; chunkPopulation[World.ChunkAt(u.Position) * PlayerCount + u.Faction]--; }
            units[slot] = u;
            if (ClassicRules && !benchmark && sourceUnit>=0 && unitSlots.TryGetValue(sourceUnit,out int attackerSlot) &&
                units[attackerSlot].Alive && IsHostile(units[attackerSlot].Faction,u.Faction))
            {
                int earned=ClassicProgression.CombatExperience(actualDamage) + (!u.Alive ?
                    ClassicProgression.KillExperience(ClassicProgression.Level(u.Experience)) : 0);
                GrantPersonalExperience(attackerSlot,earned * (HasPlayerResearch(units[attackerSlot].Faction,"Battle tactics") ? 2 : 1));
            }
        }
        private void CollectItemTargets(UnitState owner, bool hostile)
        {
            itemTargets.Clear(); int sight = TacticalSight(owner);
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                if (u.OnField && u.Id != owner.Id && IsHostile(owner.Faction, u.Faction) == hostile &&
                    owner.Position.DistanceSquared(u.Position) <= (long)sight * sight && (!hostile || CanSeeUnit(owner.Faction, u))) itemTargets.Add(u.Id);
            }
            itemTargets.Sort();
        }
        /// <summary>Rye spikes feed the owner, then Military, then Peaceful; retain stable ID order within each group.</summary>
        private int CompareFoodRecipients(int left, int right)
        {
            bool a = ClassicItems.IsMilitaryFoodRecipient(units[unitSlots[left]].ClassId);
            bool b = ClassicItems.IsMilitaryFoodRecipient(units[unitSlots[right]].ClassId);
            return a == b ? left.CompareTo(right) : a ? -1 : 1;
        }

        private void RandomizeItemTargets(UnitState owner, ItemInstance item)
        {
            // Stable deterministic random permutation; original random selection semantics, not its proprietary RNG.
            uint state = unchecked((uint)(Tick * 397 ^ owner.Id * 7919 ^ item.Id * 104729)) | 1u;
            for (int i = itemTargets.Count - 1; i > 0; i--)
            {
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                int j = (int)(state % (uint)(i + 1));
                int temp = itemTargets[i]; itemTargets[i] = itemTargets[j]; itemTargets[j] = temp;
            }
        }
        private int UseItem(UnitState owner, ItemInstance item, int targetId)
        {
            int max = GetUnitSpec(owner).Health;
            switch (item.Kind)
            {
                case ClassicItem.HealingHerbs: HealItemTarget(owner.Id, max); return 1;
                case ClassicItem.PoisonMushroom:
                    if (!ClassicProgression.Eligible(owner.ClassId) || owner.Health <= max * 9 / 10 ||
                        ClassicProgression.Level(owner.Experience) >= ClassicProgression.MaximumLevel) return 0;
                    ClassicProgression.Grant(ref owner, ClassicProgression.Threshold(ClassicProgression.Level(owner.Experience) + 1) - owner.Experience);
                    owner.Health = Math.Min(GetUnitSpec(owner).Health, GetUnitSpec(owner).Health / 10 + 5); units[unitSlots[owner.Id]] = owner;
                    RecordWorldEffect(owner,ClassicWorldEffectKind.Damage1); return 1;
                case ClassicItem.HealingWater:
                case ClassicItem.RyeSpikes:
                    CollectItemTargets(owner, false);
                    if (item.Kind == ClassicItem.RyeSpikes)
                        itemTargets.Sort(CompareFoodRecipients);
                    itemTargets.Insert(0, owner.Id);
                    int remaining = item.Remaining;
                    foreach (int id in itemTargets)
                    {
                        UnitState u = units[unitSlots[id]];
                        int give = item.Kind == ClassicItem.HealingWater ? Math.Min(remaining, GetUnitSpec(u).Health - u.Health) : Math.Min(remaining, Math.Min(20, ClassicSupply.FoodCapacity(u.ClassId)) - u.Food);
                        if (give <= 0) continue;
                        if (item.Kind == ClassicItem.HealingWater) HealItemTarget(id, give);
                        else { u.Food += give; units[unitSlots[id]] = u; }
                        remaining -= give; if (remaining == 0) break;
                    }
                    return item.Remaining - remaining;
                case ClassicItem.DruidAsh:
                    CollectItemTargets(owner, false); RandomizeItemTargets(owner, item); int healed = 0;
                    if (owner.Health < max) { HealItemTarget(owner.Id, max); healed++; }
                    foreach (int id in itemTargets) { if (healed >= 8) break; HealItemTarget(id, int.MaxValue); healed++; }
                    return 1;
                case ClassicItem.HornOfVictory:
                    CollectItemTargets(owner, true); RandomizeItemTargets(owner, item);
                    for (int i = 0; i < Math.Min(12, itemTargets.Count); i++)
                    {
                        if (TryGetUnit(itemTargets[i],out UnitState victim)) RecordWorldEffect(victim,ClassicWorldEffectKind.Damage2);
                        DamageItemTarget(itemTargets[i],60,owner.Faction,owner.Id);
                    }
                    return 1;
                case ClassicItem.FingerOfDeath:
                    CollectItemTargets(owner, true); RandomizeItemTargets(owner, item); int count = 0;
                    foreach (int id in itemTargets)
                    {
                        UnitState victim = units[unitSlots[id]];
                        if (victim.ClassId == ClassicUnitClass.Hero) continue;
                        RecordWorldEffect(victim,ClassicWorldEffectKind.Lightning2);
                        pendingFingerDeaths.Add((Tick + 5 * TicksPerSecond,id));
                        if (++count == 3) break;
                    }
                    return 1;
                case ClassicItem.FurGloves:
                    CollectItemTargets(owner, false); RandomizeItemTargets(owner, item);
                    foreach (int id in itemTargets)
                    {
                        UnitState friend = units[unitSlots[id]]; int amount = Math.Min(owner.Health - max / 10, GetUnitSpec(friend).Health - friend.Health);
                        if (amount <= 0) continue; HealItemTarget(id, amount); DamageItemTarget(owner.Id, amount); break;
                    }
                    return 0;
                case ClassicItem.BoarTooth:
                case ClassicItem.ConcentrationStone:
                    if (!TryGetUnit(targetId, out UnitState target) || !target.OnField || target.Id == owner.Id) return 0;
                    bool boar = item.Kind == ClassicItem.BoarTooth;
                    int radius = boar ? BoarToothRadius : TacticalSight(owner) * 3 / 2;
                    if ((boar ? owner.Position.DistanceSquared(target.Position) >= (long)radius * radius : owner.Position.DistanceSquared(target.Position) > (long)radius * radius) || IsHostile(owner.Faction, target.Faction) != boar || boar && !CanSeeUnit(owner.Faction, target)) return 0;
                    int floor = target.ClassId == ClassicUnitClass.Hero ? GetUnitSpec(target).Health / (boar ? 2 : 5) : 0;
                    int transfer = Math.Min(target.Health - floor, boar ? owner.Health - max / 5 : max - owner.Health);
                    if (transfer <= 0) return 0;
                    RecordWorldEffect(target,boar ? ClassicWorldEffectKind.Lightning : ClassicWorldEffectKind.Damage1);
                    DamageItemTarget(target.Id, transfer,owner.Faction,owner.Id);
                    if (boar) DamageItemTarget(owner.Id, transfer); else HealItemTarget(owner.Id, transfer);
                    return 0;
                default: return 0;
            }
        }
        private void ResolveDelayedItems()
        {
            for (int i = 0; i < pendingFingerDeaths.Count;)
            {
                var hit = pendingFingerDeaths[i]; if (hit.Tick > Tick) { i++; continue; }
                DamageItemTarget(hit.Target, 100000); pendingFingerDeaths.RemoveAt(i);
            }
        }
    }
}
