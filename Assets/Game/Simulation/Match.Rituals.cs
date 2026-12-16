using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum ClassicRitual { GhoulSummoning, Invisibility, CloudOfPlague, BeastControl }

    public sealed partial class Match
    {
        public const int GhostToll = 5, GhostDamage = 10, HideToll = 5, MistToll = 20, MistDamage = 35;
        public const int MistAnimationMs = 1500;
        private int RitualApproach => ClassicUnitCatalog.ReferenceDistance(350,NativePlan!=null);
        private int HideRadius => ClassicUnitCatalog.ReferenceDistance(400,NativePlan!=null);
        private int HideReleaseRadius => ClassicUnitCatalog.ReferenceDistance(2000,NativePlan!=null);
        // Native MistAction uses an engine method; retain the provisional 550 source-unit area.
        private int MistRadius => ClassicUnitCatalog.ReferenceDistance(550,NativePlan!=null);

        /// <summary>Source Mist consumes health for GetAnimTime(2); other rituals retain their current one-second cadence.</summary>
        internal static int RitualPulseInterval(ClassicRitual kind) => kind == ClassicRitual.CloudOfPlague
            ? MistAnimationMs * TicksPerSecond / 1000 : TicksPerSecond;

        /// <summary>Include the one-shot Mist introduction before the first repeating phase completes.</summary>
        internal static int RitualFirstPulseDelay(ClassicRitual kind) => RitualPulseInterval(kind) *
            (kind == ClassicRitual.CloudOfPlague ? 2 : 1);

        private sealed class RitualPlan
        {
            public int Owner, Ghost = -1, NextPulse, VisualStartTick;
            public ClassicRitual Kind;
            public Position Center;
            public bool Active;
            public readonly List<int> Casters = new List<int>();
            public readonly List<int> Hidden = new List<int>();
            public readonly List<int> Beasts = new List<int>();
        }
        private readonly List<RitualPlan> rituals = new List<RitualPlan>();
        private readonly Dictionary<int, RitualPlan> hiddenOwners = new Dictionary<int, RitualPlan>();
        private readonly Dictionary<int, RitualPlan> ritualCasters = new Dictionary<int, RitualPlan>();
        public int ActiveRitualCount => rituals.Count;
        public bool IsChannelingRitual(int id) => ritualCasters.ContainsKey(id) || globalCasters.Contains(id);

        /// <summary>Expose only visible, arrived ritual contributors. Animation timing is presentation-only.</summary>
        public bool TryGetRitualVisualAction(int observer,int id,out int elapsedTicks,out Position target)
        {
            elapsedTicks = 0; target = default;
            if (!TryGetUnit(id,out UnitState mage) || !IsHealer(mage) || !CanSeeUnit(observer,mage)) return false;
            if (ritualCasters.TryGetValue(id,out var plan) && plan.Active && mage.Destination.Equals(plan.Center) &&
                mage.Position.DistanceSquared(plan.Center) <= (long)RitualApproach*RitualApproach)
            {
                elapsedTicks = Math.Max(0,Tick-plan.VisualStartTick); target = plan.Center;
            }
            else if (GlobalRitualActive && globalCasters.Contains(id) && CanSeeStonehenge(observer,globalRitualSite))
            {
                elapsedTicks = Math.Max(0,Tick-(globalRitualEnd-ClassicGlobalRituals.DurationSeconds(globalRitualKind)*TicksPerSecond));
                target = StonehengeAt(globalRitualSite);
            }
            else return false;
            if (Fog != null && Fog.At(observer,target) != FogState.Visible) target = mage.Position;
            return true;
        }

        /// <summary>Expose a single active Mist center per ritual, only while the observer can see the location.
        /// This read-only projection neither records visual events nor changes deterministic gameplay.</summary>
        public bool TryGetMistVisual(int observer, int ritualIndex, out Position center, out int elapsedTicks)
        {
            center = default; elapsedTicks = 0;
            if ((uint)observer >= (uint)PlayerCount || (uint)ritualIndex >= (uint)rituals.Count) return false;
            RitualPlan plan = rituals[ritualIndex];
            if (!plan.Active || plan.Kind != ClassicRitual.CloudOfPlague || plan.Casters.Count == 0 ||
                (Fog != null && Fog.At(observer,plan.Center) != FogState.Visible)) return false;
            // A helper still walking to the center cannot sustain a visible cloud by itself.
            bool arrived = false;
            foreach (int id in plan.Casters)
                if (TryGetUnit(id,out UnitState caster) && caster.OnField && caster.Destination.Equals(plan.Center) &&
                    caster.Position.DistanceSquared(plan.Center) <= (long)RitualApproach*RitualApproach)
                { arrived = true; break; }
            if (!arrived) return false;
            center = plan.Center;
            elapsedTicks = Math.Max(0,Tick-plan.VisualStartTick);
            return true;
        }

        public bool CanCastRitual(int faction, int id, ClassicRitual kind)
        {
            if (!InfrastructureEnabled || !OwnsLivingUnit(faction,id) || (uint)kind > (uint)ClassicRitual.BeastControl) return false;
            var unit = units[unitSlots[id]];
            string research = kind == ClassicRitual.GhoulSummoning ? "Ghoul Summoning" : kind == ClassicRitual.Invisibility ? "Invisibility" : kind == ClassicRitual.BeastControl ? "Beast control" : "Cloud of Plague";
            return unit.ClassId == (kind == ClassicRitual.CloudOfPlague ? ClassicUnitClass.RPriest : ClassicUnitClass.GDruid) &&
                unit.Health > GetUnitSpec(unit).Health / 10 && HasPlayerResearch(faction,research);
        }

        /// <summary>Queue one shared ritual, using selected eligible mages as contributors.</summary>
        public bool QueueRitual(int faction, IReadOnlyList<int> ids, ClassicRitual kind, Position center)
        {
            if (Result != MatchResult.Running || ids == null || !World.Contains(center) || navigation != null && !navigation.IsWalkable(center)) return false;
            var unique = new SortedSet<int>();
            foreach (int id in ids)
                if (CanCastRitual(faction,id,kind) && CanReachRitualCenter(id,center)) unique.Add(id);
            if (unique.Count == 0) return false;
            var members = new int[unique.Count]; unique.CopyTo(members);
            orders.Add(new Order { Kind = OrderKind.Ritual, Faction = faction, Members = members, TargetId = (int)kind, Destination = center });
            return true;
        }
        /// <summary>Validate Help Sacrifice against an existing or preparing visible ritual.
        /// The current shared-health implementation supports contributors from the same owner only.</summary>
        public bool CanHelpSacrifice(int faction, int id, int target)
        {
            return InfrastructureEnabled && Result == MatchResult.Running && id != target &&
                HasPlayerResearch(faction, "Help Sacrifice") && OwnsLivingUnit(faction, id) &&
                TryGetUnit(id, out UnitState helper) && IsHealer(helper) && helper.Health > 1 && !IsChannelingRitual(id) &&
                TryGetUnit(target, out UnitState caster) && IsHealer(caster) && caster.Faction == faction && CanSeeUnit(faction, caster) &&
                ritualCasters.TryGetValue(target, out RitualPlan plan) && plan.Owner == faction &&
                (NativePlan == null || navigation == null || navigation.AreStaticallyConnected(helper.Position,plan.Center));
        }

        /// <summary>Queue stable contributors to an existing ritual; repeat validation at the authoritative tick boundary.</summary>
        public bool QueueHelpSacrifice(int faction, IReadOnlyList<int> ids, int target)
        {
            if (ids == null) return false;
            var unique = new SortedSet<int>();
            foreach (int id in ids) if (CanHelpSacrifice(faction, id, target)) unique.Add(id);
            if (unique.Count == 0) return false;
            var members = new int[unique.Count]; unique.CopyTo(members);
            orders.Add(new Order { Kind = OrderKind.HelpSacrifice, Faction = faction, TargetId = target, Members = members });
            return true;
        }

        /// <summary>Join the existing plan instead of creating a second ghost, mist, or invisibility effect.</summary>
        private void ApplyHelpSacrifice(Order order)
        {
            foreach (int id in order.Members)
            {
                if (!CanHelpSacrifice(order.Faction, id, order.TargetId)) continue;
                RitualPlan plan = ritualCasters[order.TargetId];
                AddRitualCaster(plan, id);
            }
        }

        /// <summary>Move a contributor to the shared ritual center and register it once under its stable ID.</summary>
        private void AddRitualCaster(RitualPlan plan, int id)
        {
            CancelTactical(id); SuspendHeroFollow(id);
            if (hiddenOwners.TryGetValue(id, out RitualPlan previous)) RevealRitualUnit(id, previous);
            ApplyMoveTo(id, plan.Center, 0);
            var unit = units[unitSlots[id]];
            unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = plan.Center; units[unitSlots[id]] = unit;
            int index = plan.Casters.BinarySearch(id);
            if (index < 0) plan.Casters.Insert(~index, id);
            ritualCasters[id] = plan;
        }

        /// <summary>Hide an arriving contributor to an active invisibility ritual; removal always reveals it.</summary>
        private void HideRitualCaster(RitualPlan plan, UnitState unit)
        {
            if (hiddenOwners.TryGetValue(unit.Id, out RitualPlan previous))
            {
                if (previous == plan) return;
                RevealRitualUnit(unit.Id, previous);
            }
            unit.RitualHidden = true; units[unitSlots[unit.Id]] = unit;
            if (!plan.Hidden.Contains(unit.Id)) plan.Hidden.Add(unit.Id);
            hiddenOwners[unit.Id] = plan;
        }

        /// <summary>Reject disconnected authored-map casters before replacing their current commands.</summary>
        private bool CanReachRitualCenter(int id,Position center) =>
            NativePlan == null || navigation == null ||
            TryGetUnit(id,out UnitState caster) && navigation.AreStaticallyConnected(caster.Position,center);

        private void ApplyRitual(Order order)
        {
            var kind = (ClassicRitual)order.TargetId;
            if (navigation != null && !navigation.IsWalkable(order.Destination)) return;
            var plan = new RitualPlan { Owner = order.Faction, Kind = kind, Center = order.Destination };
            foreach (int id in order.Members)
            {
                if (!CanCastRitual(order.Faction,id,kind) || !CanReachRitualCenter(id,order.Destination)) continue;
                AddRitualCaster(plan, id);
            }
            if (plan.Casters.Count != 0) rituals.Add(plan);
        }
        private void CancelRitual(int id)
        {
            CancelGlobalRitual(id);
            if (!ritualCasters.TryGetValue(id,out var plan)) return;
            ritualCasters.Remove(id); plan.Casters.Remove(id);
            RevealRitualUnit(id,plan);
        }
        private void RevealRitualUnit(int id, RitualPlan plan)
        {
            if (!hiddenOwners.TryGetValue(id,out var owner) || owner != plan) return;
            hiddenOwners.Remove(id);
            if (!unitSlots.TryGetValue(id,out int slot)) return;
            var unit = units[slot]; unit.RitualHidden = false; units[slot] = unit;
        }
        private void FinishRitual(RitualPlan plan)
        {
            foreach (int id in plan.Hidden) RevealRitualUnit(id,plan);
            foreach (int id in plan.Casters)
            {
                ritualCasters.Remove(id);
                if (!TryGetUnit(id,out UnitState unit) || !unit.OnField) continue;
                unit.Destination = unit.Position; unit.TacticalMode = TacticalOrderMode.None;
                units[unitSlots[id]] = unit;
            }
            if (plan.Ghost >= 0) DamageItemTarget(plan.Ghost,int.MaxValue);
            if (plan.Kind == ClassicRitual.BeastControl) ReleaseBeasts(plan);
        }
        private bool StartRitual(RitualPlan plan)
        {
            if (plan.Kind == ClassicRitual.BeastControl && !StartBeastControl(plan)) return false;
            if (plan.Kind == ClassicRitual.GhoulSummoning)
            {
                if (!Spawn(plan.Owner,UnitKind.Infantry,plan.Center,ClassicUnitClass.GGhost)) return false;
                plan.Ghost = nextUnitId - 1;
            }
            if (plan.Kind == ClassicRitual.Invisibility)
            {
                // The original selects a snapshot of friendly units and includes a selected hero's army.
                var targets = new SortedSet<int>();
                for (int i = 0; i < units.Count; i++)
                {
                    var unit = units[i];
                    if (!unit.OnField || unit.RitualHidden || IsWaterUnit(unit.ClassId) || IsWildlife(unit.ClassId) || Relation(plan.Owner,unit.Faction) != DiplomaticRelation.Ally || unit.Position.DistanceSquared(plan.Center) > (long)HideRadius*HideRadius) continue;
                    targets.Add(unit.Id);
                    if (unit.ClassId == ClassicUnitClass.Hero)
                    {
                        var squad = heroSquads.Find(unit.Id);
                        if (squad != null) foreach (int member in squad.Members) targets.Add(member);
                    }
                }
                foreach (int id in targets)
                {
                    if (!TryGetUnit(id,out UnitState u) || !u.OnField || u.RitualHidden || IsWildlife(u.ClassId) || IsWaterUnit(u.ClassId) ||
                        Relation(plan.Owner,u.Faction) != DiplomaticRelation.Ally || globalCasters.Contains(id) ||
                        ritualCasters.TryGetValue(id,out var otherRitual) && otherRitual != plan) continue;
                    // An approaching contributor is hidden only on arrival, not while travelling.
                    if (ritualCasters.ContainsKey(id) &&
                        u.Position.DistanceSquared(plan.Center) > (long)RitualApproach*RitualApproach) continue;
                    // Contributors continue channeling; other affected units become idle.
                    if (!ritualCasters.ContainsKey(id))
                    {
                        CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,u.Position,0); u = units[unitSlots[id]]; u.TacticalMode = TacticalOrderMode.None;
                    }
                    u.RitualHidden = true; units[unitSlots[id]] = u; plan.Hidden.Add(id); hiddenOwners[id] = plan;
                }
            }
            plan.Active = true; plan.VisualStartTick = Tick;
            // Treat the initial one-shot as completing before the first loop's consumption.
            // PlayAnim blocking behavior is not available in the original executable.
            plan.NextPulse = Tick + RitualFirstPulseDelay(plan.Kind);
            return true;
        }
        /// <summary>Drain a shared health budget on the ritual cadence; exact native sacrifice distribution remains provisional.</summary>
        private bool PayRitual(RitualPlan plan, int toll)
        {
            int available = 0;
            foreach (int id in plan.Casters)
                if (TryGetUnit(id,out UnitState u) && u.OnField && u.Position.DistanceSquared(plan.Center) <= (long)RitualApproach*RitualApproach)
                    available += Math.Max(0,u.Health - (plan.Kind == ClassicRitual.CloudOfPlague ? 0 : 1));
            if (available < toll) return false;
            foreach (int id in plan.Casters)
            {
                if (!TryGetUnit(id,out UnitState u) || !u.OnField || u.Position.DistanceSquared(plan.Center) > (long)RitualApproach*RitualApproach) continue;
                int spend = Math.Min(toll,Math.Max(0,u.Health - (plan.Kind == ClassicRitual.CloudOfPlague ? 0 : 1)));
                DamageItemTarget(id,spend); toll -= spend;
                if (toll == 0) return true;
            }
            return false;
        }
        /// <summary>Source Hide keeps out-of-range squad members hidden while their commander remains hidden in this ritual.</summary>
        private bool RetainHiddenByCommander(RitualPlan plan,UnitState member)
        {
            int commander = heroSquads.Commander(member.Id);
            return commander >= 0 && TryGetUnit(commander,out UnitState hero) && hero.OnField && hero.ClassId == ClassicUnitClass.Hero &&
                hero.RitualHidden && hiddenOwners.TryGetValue(commander,out RitualPlan owner) && owner == plan &&
                Relation(plan.Owner,hero.Faction) == DiplomaticRelation.Ally &&
                hero.Position.DistanceSquared(plan.Center) <= (long)HideReleaseRadius*HideReleaseRadius;
        }

        private void ResolveRituals()
        {
            for (int index = rituals.Count-1; index >= 0; index--)
            {
                var plan = rituals[index]; bool arrived = false;
                for (int i = plan.Casters.Count-1; i >= 0; i--)
                {
                    int id = plan.Casters[i];
                    if (!TryGetUnit(id,out UnitState u) || !OwnsLivingUnit(plan.Owner,id) || !u.Destination.Equals(plan.Center))
                    { ritualCasters.Remove(id); plan.Casters.RemoveAt(i); RevealRitualUnit(id,plan); continue; }
                    if (u.Position.DistanceSquared(plan.Center) <= (long)RitualApproach*RitualApproach)
                    {
                        arrived = true;
                        if (plan.Active && plan.Kind == ClassicRitual.Invisibility) HideRitualCaster(plan, u);
                    }
                }
                if (plan.Casters.Count == 0 || IsEliminated(plan.Owner) || plan.Ghost >= 0 && (!TryGetUnit(plan.Ghost,out UnitState summoned) || !summoned.Alive))
                { FinishRitual(plan); rituals.RemoveAt(index); continue; }
                if (!plan.Active)
                {
                    if (!arrived) continue;
                    if (!StartRitual(plan)) { FinishRitual(plan); rituals.RemoveAt(index); }
                    continue;
                }
                if (Tick < plan.NextPulse) continue;
                plan.NextPulse += RitualPulseInterval(plan.Kind);
                int toll = plan.Kind == ClassicRitual.GhoulSummoning ? GhostToll : plan.Kind == ClassicRitual.Invisibility ? HideToll : plan.Kind == ClassicRitual.BeastControl ? BeastControlToll : MistToll;
                if (plan.Kind == ClassicRitual.BeastControl)
                {
                    bool any = false;
                    foreach (int id in plan.Beasts)
                        if (wildlife[id].ControlledUnit >= 0 && TryGetUnit(wildlife[id].ControlledUnit,out UnitState beast) && beast.Alive) { any = true; break; }
                    if (!any || !PayRitual(plan,toll)) { FinishRitual(plan); rituals.RemoveAt(index); }
                    continue;
                }
                if (!PayRitual(plan,toll)) { FinishRitual(plan); rituals.RemoveAt(index); continue; }
                if (plan.Kind == ClassicRitual.Invisibility)
                {
                    for (int i = plan.Hidden.Count-1; i >= 0; i--)
                    {
                        int id = plan.Hidden[i];
                        if (!TryGetUnit(id,out UnitState u) || !u.OnField || !u.RitualHidden || !hiddenOwners.TryGetValue(id,out var hiddenOwner) || hiddenOwner != plan || Relation(plan.Owner,u.Faction) != DiplomaticRelation.Ally ||
                            (u.Position.DistanceSquared(plan.Center) > (long)HideReleaseRadius*HideReleaseRadius && !RetainHiddenByCommander(plan,u)))
                        { RevealRitualUnit(id,plan); plan.Hidden.RemoveAt(i); }
                    }
                    continue;
                }
                Position center = plan.Center; int radius = MistRadius, damage = MistDamage;
                if (plan.Kind == ClassicRitual.GhoulSummoning)
                {
                    if (!TryGetUnit(plan.Ghost,out UnitState ghost) || !ghost.OnField) continue;
                    center = ghost.Position; radius = ClassicUnitCatalog.ReferenceDistance(250,NativePlan!=null); damage = GhostDamage;
                }
                // Native damage target selection is not exposed; retain the existing target filter.
                for (int i = 0; i < units.Count; i++)
                {
                    var target = units[i];
                    if (!target.OnField || target.ClassId == ClassicUnitClass.GGhost || IsWaterUnit(target.ClassId) || ritualCasters.ContainsKey(target.Id) || target.Position.DistanceSquared(center) > (long)radius*radius) continue;
                    if (plan.Kind == ClassicRitual.GhoulSummoning && (IsWildlife(target.ClassId) || !IsHostile(plan.Owner,target.Faction))) continue;
                    DamageItemTarget(target.Id,damage,plan.Owner);
                }
            }
        }
    }
}
