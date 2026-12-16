using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private struct NeutralAttackPlan
        {
            public int Camp, Target, HitTick, StartTick, EndTick;
        }
        // Neutral animals and camp troops have independent ID spaces; keep the pair intact.
        private readonly SortedDictionary<int,NeutralAttackPlan> neutralAttackOrders = new SortedDictionary<int,NeutralAttackPlan>();
        private readonly List<int> neutralAttackUpdates = new List<int>();

        /// <summary>Read a visible neutral target. Camp -1 denotes a wildlife ID, otherwise a stable camp troop ID.</summary>
        public bool TryGetNeutralAttackTarget(int faction,int camp,int target,out Position point,out ClassicUnitClass kind)
        {
            point=default; kind=ClassicUnitClass.Legacy;
            if (!ValidPlayer(faction)) return false;
            if (camp==-1)
            {
                if ((uint)target >= (uint)wildlife.Count || !wildlife[target].Neutral) return false;
                var animal=wildlife[target]; point=animal.Position; kind=animal.ClassId;
            }
            else
            {
                if ((uint)camp >= (uint)teutonCamps.Count) return false;
                var runtime=teutonCamps[camp];
                bool found=false;
                foreach (var troop in runtime.Troops)
                {
                    if (troop.Id!=target || !troop.Alive || !troop.Outside ||
                        !troop.Uprising && runtime.Roster.Owner>=0 && !IsHostile(faction,runtime.Roster.Owner)) continue;
                    point=troop.Position; kind=troop.ClassId; found=true; break;
                }
                if (!found) return false;
            }
            return Fog==null || Fog.At(faction,point)==FogState.Visible;
        }

        /// <summary>Queue an explicit visible wildlife or independent Teuton attack; never alias it to an ordinary unit ID.</summary>
        public bool QueueNeutralAttack(int faction,IReadOnlyList<int> ids,int camp,int target)
        {
            if (!ClassicRules || benchmark || Result!=MatchResult.Running || ids==null ||
                !TryGetNeutralAttackTarget(faction,camp,target,out _,out var kind)) return false;
            var valid=new SortedSet<int>();
            foreach (int id in ids)
                if (OwnsLivingUnit(faction,id) && TryGetUnit(id,out var unit) &&
                    CanAttackNeutral(unit,kind)) valid.Add(id);
            if (valid.Count==0) return false;
            int[] roster=new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind=OrderKind.NeutralAttack,Faction=faction,SettlementId=camp,TargetId=target,Members=roster });
            return true;
        }

        private static bool CanAttackNeutral(UnitState unit,ClassicUnitClass kind) =>
            unit.OnField && ClassicCombat.CanAttack(unit.ClassId) && !IsWaterUnit(unit.ClassId) &&
            (!IsFlyingAnimal(kind) || ClassicUnitCatalog.Get(unit.ClassId).Range>=100);

        private void ApplyNeutralAttack(Order order)
        {
            if (!TryGetNeutralAttackTarget(order.Faction,order.SettlementId,order.TargetId,out var point,out var kind)) return;
            foreach (int id in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction,id) || !TryGetUnit(id,out var unit) || !CanAttackNeutral(unit,kind)) continue;
                CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,point,0);
                neutralAttackOrders[id]=new NeutralAttackPlan { Camp=order.SettlementId,Target=order.TargetId };
            }
        }

        /// <summary>Retain the target only while visible, and approach through the normal route planner.</summary>
        private void UpdateNeutralAttackApproaches()
        {
            if (neutralAttackOrders.Count==0) return;
            neutralAttackUpdates.Clear();
            foreach (var pair in neutralAttackOrders) neutralAttackUpdates.Add(pair.Key);
            foreach (int id in neutralAttackUpdates)
            {
                var plan=neutralAttackOrders[id];
                if (!TryGetUnit(id,out var unit) || !unit.OnField ||
                    !TryGetNeutralAttackTarget(unit.Faction,plan.Camp,plan.Target,out var point,out var kind) || !CanAttackNeutral(unit,kind))
                { StopNeutralAttack(id); continue; }
                int range=GetUnitSpec(unit).Range;
                bool reached=unit.Position.DistanceSquared(point)<=(long)range*range &&
                    HasClassicStrikePath(unit,new UnitState { ClassId=kind,Position=point });
                unit.Destination=reached || plan.HitTick>0 ? unit.Position : point;
                units[unitSlots[id]]=unit;
            }
        }

        /// <summary>Expose only visible neutral attack animation state to the renderer.</summary>
        public bool TryGetNeutralAttackVisual(int observer,int id,out int startTick,out Position target)
        {
            startTick=0; target=default;
            if (!neutralAttackOrders.TryGetValue(id,out var plan) || plan.EndTick<=Tick ||
                !TryGetUnit(id,out var unit) || !CanSeeUnit(observer,unit) ||
                !TryGetNeutralAttackTarget(observer,plan.Camp,plan.Target,out target,out _)) return false;
            startTick=plan.StartTick; return true;
        }

        private void StopNeutralAttack(int id)
        {
            neutralAttackOrders.Remove(id);
            if (!TryGetUnit(id,out var unit) || !unit.OnField) return;
            unit.Destination=unit.TacticalDestination=unit.Position; unit.TacticalMode=TacticalOrderMode.None;
            units[unitSlots[id]]=unit;
            int commander=heroSquads.Commander(id);
            if (commander>=0 && OwnsLivingUnit(unit.Faction,commander)) BeginHeroFollow(commander,id);
            if (unit.ClassId==ClassicUnitClass.Hero && followingHeroes.Contains(id)) dirtyHeroFormations.Add(id);
        }

        /// <summary>Commit one timed neutral strike at a time; damage, audio, projectiles and XP use authoritative combat data.</summary>
        private void ResolveNeutralAttackOrders()
        {
            if (neutralAttackOrders.Count==0) return;
            neutralAttackUpdates.Clear();
            foreach (var pair in neutralAttackOrders) neutralAttackUpdates.Add(pair.Key);
            foreach (int id in neutralAttackUpdates)
            {
                var plan=neutralAttackOrders[id];
                if (!TryGetUnit(id,out var unit) || !unit.OnField ||
                    !TryGetNeutralAttackTarget(unit.Faction,plan.Camp,plan.Target,out var point,out var kind))
                { StopNeutralAttack(id); continue; }
                int range=GetUnitSpec(unit).Range;
                var target=new UnitState { ClassId=kind,Position=point };
                bool reached=unit.Position.DistanceSquared(point)<=(long)range*range && HasClassicStrikePath(unit,target);
                if (plan.HitTick>0)
                {
                    if (Tick<plan.HitTick) continue;
                    plan.HitTick=0;
                    if (reached)
                    {
                        int hit=ClassicCombat.EquippedDamage(unit,target,EffectiveLevel(unit),1,BloodlustActive);
                        int actual=DamageNeutralTarget(plan,hit,out bool killed);
                        if (actual>0)
                        {
                            RecordClassicAttackAudio(unit);
                            if (TryArrowKind(unit.ClassId,out var arrowKind)) RecordArrowVisual(unit.Position,point,arrowKind);
                            RewardNeutralDamage(unitSlots[id],actual,killed,1);
                        }
                        if (killed) { StopNeutralAttack(id); continue; }
                    }
                }
                else if (reached && unit.Cooldown==0)
                {
                    plan.StartTick=Tick;
                    plan.EndTick=Tick+ClassicCombat.PeriodFor(unit.ClassId);
                    plan.HitTick=Tick+ClassicCombat.ActionFor(unit.ClassId);
                    unit.Cooldown=ClassicCombat.PeriodFor(unit.ClassId);
                    units[unitSlots[id]]=unit;
                }
                neutralAttackOrders[id]=plan;
            }
        }

        /// <summary>Apply a bounded strike to the original neutral storage and record death exactly once.</summary>
        private int DamageNeutralTarget(NeutralAttackPlan plan,int damageAmount,out bool killed)
        {
            killed=false;
            if (damageAmount<=0) return 0;
            if (plan.Camp==-1)
            {
                var animal=wildlife[plan.Target]; if (!animal.Neutral) return 0;
                int actual=Math.Min(animal.Health,damageAmount);
                animal.Health-=actual; killed=animal.Health==0;
                if (killed) RecordNeutralAudio(animal.ClassId,animal.Position,death:true);
                wildlife[plan.Target]=animal;
                return actual;
            }
            var runtime=teutonCamps[plan.Camp];
            for (int i=0;i<runtime.Troops.Count;i++)
            {
                var troop=runtime.Troops[i];
                if (troop.Id!=plan.Target || !troop.Alive || !troop.Outside) continue;
                int actual=Math.Min(troop.Health,damageAmount);
                troop.Health-=actual; killed=!troop.Alive;
                if (killed) RecordTeutonCasualty(plan.Camp,troop,troop.Uprising?-1:runtime.Roster.Owner);
                runtime.Troops[i]=troop;
                return actual;
            }
            return 0;
        }

        /// <summary>Grant actual damage experience and one final kill bonus from neutral fights.</summary>
        private void RewardNeutralDamage(int slot,int actual,bool killed,int level)
        {
            if (benchmark || actual<=0 || !units[slot].Alive) return;
            int earned=ClassicProgression.CombatExperience(actual)+(killed?ClassicProgression.KillExperience(level):0);
            GrantPersonalExperience(slot,earned*(HasPlayerResearch(units[slot].Faction,"Battle tactics")?2:1));
        }
    }
}
