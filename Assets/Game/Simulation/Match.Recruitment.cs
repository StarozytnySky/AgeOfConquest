using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public readonly struct ClassicRecruitmentSpec
    {
        public readonly SettlementService Service;
        public readonly int Gold, Population, Seconds, Count, Limit;
        public readonly string Prerequisite, LevelKey;
        public ClassicRecruitmentSpec(SettlementService service, int gold, int population, int seconds, string key = "", string levelKey = "", int count = 1, int limit = 0)
        { Service = service; Gold = gold; Population = population; Seconds = seconds; Prerequisite = key; LevelKey = levelKey; Count = count; Limit = limit; }
    }
    public static class ClassicRecruitment
    {
        /// <summary>Original COMMANDS.XML recruitment costs and delays; the existing mule remains a provisional immediate service.</summary>
        public static ClassicRecruitmentSpec Spec(ClassicUnitClass id)
        {
            switch (id)
            {
                case ClassicUnitClass.GSwordsman: return new ClassicRecruitmentSpec(SettlementService.Barracks, 60, 1, 6, levelKey: "GSwordsman");
                case ClassicUnitClass.GArcher: return new ClassicRecruitmentSpec(SettlementService.Barracks, 40, 1, 10, levelKey: "GArcher");
                case ClassicUnitClass.GAxeman: return new ClassicRecruitmentSpec(SettlementService.Barracks, 150, 1, 16, "GAxeman", "GAxeman");
                case ClassicUnitClass.GSpearman: return new ClassicRecruitmentSpec(SettlementService.Barracks, 120, 1, 16, "GSpearman", "GSpearman");
                case ClassicUnitClass.GHorseman: return new ClassicRecruitmentSpec(SettlementService.Barracks, 160, 1, 20, "GHorseman", "GHorseman");
                case ClassicUnitClass.GWFighter: return new ClassicRecruitmentSpec(SettlementService.Barracks, 220, 1, 20, "GWFighter", "GWFighter");
                case ClassicUnitClass.GVikingLord: return new ClassicRecruitmentSpec(SettlementService.Arena, 1000, 0, 20, "Fights", "GVikingLord", 1, 4);
                case ClassicUnitClass.GDruid: return new ClassicRecruitmentSpec(SettlementService.Religion, 200, 0, 10, levelKey: "GDruid");
                case ClassicUnitClass.RHastatus: return new ClassicRecruitmentSpec(SettlementService.Barracks, 100, 1, 6, levelKey: "RSwordsman");
                case ClassicUnitClass.RArcher: return new ClassicRecruitmentSpec(SettlementService.Barracks, 80, 1, 10, "RArcher", "RArcher");
                case ClassicUnitClass.RGladiator: return new ClassicRecruitmentSpec(SettlementService.Barracks, 180, 1, 14, "RGladiator", "RGladiator");
                case ClassicUnitClass.RPrinciple: return new ClassicRecruitmentSpec(SettlementService.Barracks, 200, 1, 16, "RSpearman", "RSpearman");
                case ClassicUnitClass.RScout: return new ClassicRecruitmentSpec(SettlementService.Barracks, 120, 1, 20, "RHorseman", "RHorseman");
                case ClassicUnitClass.RPraetorian: return new ClassicRecruitmentSpec(SettlementService.Barracks, 400, 1, 20, "RPretorian", "RPretorian");
                case ClassicUnitClass.RLiberatus: return new ClassicRecruitmentSpec(SettlementService.Arena, 2000, 0, 20, "Gladiator Shows", "RLiberatus", 10, 20);
                case ClassicUnitClass.RPriest: return new ClassicRecruitmentSpec(SettlementService.Religion, 200, 0, 10, levelKey: "RPriest");
                case ClassicUnitClass.Hero: return new ClassicRecruitmentSpec(SettlementService.Arena, 800, 0, 10, levelKey: "Hero");
                case ClassicUnitClass.Peasant: return new ClassicRecruitmentSpec(SettlementService.Tavern, 0, 5, 25, count: 5);
                default: return new ClassicRecruitmentSpec(SettlementService.Tavern, ClassicSupply.RecruitmentGold(id), 1, 0);
            }
        }
    }
    public sealed partial class Match
    {
        public const int RecruitmentQueueLimit = 16;
        // VXCONST.INI TrainMultipleCount is specific to barracks Shift recruitment.
        public const int BarracksMultipleCount = 5;
        private struct RecruitmentJob { public int Owner, Finish, Remaining, Level, Duration, Token; public ClassicUnitClass Class; }
        private Queue<RecruitmentJob>[,] recruitmentJobs;
        private int nextRecruitmentToken = 1;
        private int[] bestLiberatus, nextVikingLevel;
        private void InitializeRecruitment()
        {
            recruitmentJobs = new Queue<RecruitmentJob>[settlements.Count, ClassicResearch.ServiceCount];
            bestLiberatus = new int[PlayerCount]; nextVikingLevel = new int[PlayerCount];
        }
        /// <summary>Peasants are called from villages or town taverns, never ports.</summary>
        private bool OwnsPeasantRecruitment(int faction, int site) => InfrastructureEnabled && ValidPlayer(faction) && !IsEliminated(faction) &&
            (uint)site < (uint)settlements.Count && settlements[site].Owner == faction && settlements[site].Kind != SettlementKind.Shipyard && !ClassicEconomy.IsOutpost(settlements[site].Kind);

        /// <summary>Source village recruitment uses the village building, not a town tavern.</summary>
        private bool RecruitmentServiceOperational(int site,SettlementService service)
        {
            if (NativePlan!=null && service==SettlementService.Tavern &&
                settlements[site].Kind==SettlementKind.Village)
            {
                int center=SettlementCenterAt(site);
                return center>=0 && structures[center].Alive;
            }
            return ServiceOperational(site,service);
        }

        private bool ServiceHasRecruitment(int site, SettlementService service) => recruitmentJobs[site,(int)service]?.Count > 0;
        public int RecruitmentPrice(ClassicUnitClass id) => InfrastructureEnabled ? ClassicRecruitment.Spec(id).Gold : ClassicSupply.RecruitmentGold(id);
        public int RecruitmentPending(int faction, int site, SettlementService service) => InfrastructureEnabled && (OwnsGarrison(faction, site) || service == SettlementService.Tavern && OwnsPeasantRecruitment(faction, site)) && (uint)service < ClassicResearch.ServiceCount ? recruitmentJobs[site,(int)service]?.Count ?? 0 : 0;
        /// <summary>Read the head of an owned service queue without exposing other players' production.</summary>
        public bool TryGetRecruitmentProgress(int faction, int site, SettlementService service, out ClassicUnitClass id, out int remainingTicks, out int remainingUnits) =>
            TryGetRecruitmentJob(faction, site, service, 0, out id, out remainingTicks, out remainingUnits, out _);

        /// <summary>Read an owned queued job in FIFO order without allocating or exposing a mutable queue.
        /// Waiting jobs report their own training duration, not a predicted completion time.</summary>
        public bool TryGetRecruitmentJob(int faction, int site, SettlementService service, int index,
            out ClassicUnitClass id, out int remainingTicks, out int remainingUnits, out bool active)
            => TryGetRecruitmentJob(faction,site,service,index,out id,out remainingTicks,out remainingUnits,out active,out _);

        /// <summary>Read the exact duration of a paid job for presentation, including multi-unit follow-up cycles.</summary>
        public bool TryGetRecruitmentJob(int faction, int site, SettlementService service, int index,
            out ClassicUnitClass id, out int remainingTicks, out int remainingUnits, out bool active, out int duration)
        {
            id = ClassicUnitClass.Legacy; remainingTicks = remainingUnits = duration = 0; active = false;
            if (index < 0 || index >= RecruitmentPending(faction, site, service)) return false;
            int current = 0;
            foreach (RecruitmentJob job in recruitmentJobs[site,(int)service])
            {
                if (current++ != index) continue;
                if (job.Owner != faction) return false;
                id = job.Class;
                remainingUnits = job.Remaining;
                active = index == 0 && researchJobs[site,(int)service].Finish == 0;
                duration = job.Duration > 0 ? job.Duration : RecruitmentDuration(site, ClassicRecruitment.Spec(job.Class));
                remainingTicks = job.Finish == 0 ? duration : Math.Max(0, job.Finish - Tick);
                return true;
            }
            return false;
        }

        /// <summary>Read class-specific queue count and the active job's remaining time.</summary>
        public int RecruitmentClassPending(int faction,int site,ClassicUnitClass id,out bool active,out int remaining,out int duration)
        {
            active=false; remaining=duration=0;
            if (!InfrastructureEnabled || id==ClassicUnitClass.Legacy || id==ClassicUnitClass.Wagon) return 0;
            var spec=ClassicRecruitment.Spec(id);
            if (RecruitmentPending(faction,site,spec.Service)==0) return 0;
            int count=0,index=0;
            foreach (var job in recruitmentJobs[site,(int)spec.Service])
            {
                if (job.Owner==faction && job.Class==id)
                {
                    count+=job.Remaining;
                    if (index==0)
                    {
                        active=researchJobs[site,(int)spec.Service].Finish==0;
                        duration=job.Duration>0?job.Duration:RecruitmentDuration(site,spec);
                        remaining=job.Finish==0?duration:Math.Max(0,job.Finish-Tick);
                    }
                }
                index++;
            }
            return count;
        }

        /// <summary>Cancel the last matching job, preserving FIFO order for all other classes.</summary>
        public bool QueueCancelRecruitment(int faction,int site,ClassicUnitClass id)
        {
            if (Result!=MatchResult.Running || RecruitmentClassPending(faction,site,id,out _,out _,out _)==0) return false;
            orders.Add(new Order { Kind=OrderKind.CancelRecruit,Faction=faction,SettlementId=site,ClassId=id });
            return true;
        }

        /// <summary>Cancel the exact displayed job, not another job of the same class if the queue changes.</summary>
        public bool QueueCancelRecruitmentJob(int faction,int site,SettlementService service,int index)
        {
            if (Result!=MatchResult.Running || index<0 || index>=RecruitmentPending(faction,site,service)) return false;
            int current=0;
            foreach (var job in recruitmentJobs[site,(int)service])
            {
                if (current++!=index) continue;
                if (job.Owner!=faction) return false;
                orders.Add(new Order { Kind=OrderKind.CancelRecruit,Faction=faction,SettlementId=site,ClassId=job.Class,TargetId=job.Token });
                return true;
            }
            return false;
        }

        /// <summary>Refund only the unproduced part of the selected paid job.</summary>
        private void ApplyRecruitmentCancellation(int faction,int site,ClassicUnitClass id,int token=0)
        {
            if (RecruitmentClassPending(faction,site,id,out _,out _,out _)==0) return;
            var spec=ClassicRecruitment.Spec(id);
            var queue=recruitmentJobs[site,(int)spec.Service];
            int index=0,last=-1;
            foreach (var job in queue) { if (job.Owner==faction && job.Class==id && (token==0 || job.Token==token)) last=index; index++; }
            int size=queue.Count;
            for (int i=0;i<size;i++)
            {
                var job=queue.Dequeue();
                if (i!=last) { queue.Enqueue(job); continue; }
                RefundProduction(site,spec.Gold*job.Remaining/spec.Count,0,spec.Population*job.Remaining/spec.Count);
            }
        }

        private int CountClassAndPending(int faction, ClassicUnitClass id)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++) if (units[i].Alive && units[i].Faction == faction && units[i].ClassId == id) count++;
            for (int site = 0; site < settlements.Count; site++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
                if (recruitmentJobs[site,b] != null) foreach (var job in recruitmentJobs[site,b]) if (job.Owner == faction && job.Class == id) count += job.Remaining;
            return count;
        }
        private RecruitmentStatus InfrastructureRecruitmentStatus(int faction, int site, ClassicUnitClass id)
        {
            if (id == ClassicUnitClass.Wagon) return ClassicEconomy.Check(settlements[site].Kind, localEconomies[site], ClassicSupply.RecruitmentGold(id), true);
            if (id == ClassicUnitClass.Peasant ? !OwnsPeasantRecruitment(faction, site) : !OwnsGarrison(faction, site)) return RecruitmentStatus.NoRecruitment;
            var spec = ClassicRecruitment.Spec(id); var e = localEconomies[site];
            if (!RecruitmentServiceOperational(site,spec.Service)) return RecruitmentStatus.ServiceBusy;
            if (!string.IsNullOrEmpty(spec.Prerequisite) && LocalResearch(site, spec.Prerequisite) == 0) return RecruitmentStatus.MissingEquipment;
            if (spec.Service == SettlementService.Tavern && TownActionRemaining(faction, site) > 0  || (recruitmentJobs[site,(int)spec.Service]?.Count ?? 0) >= RecruitmentQueueLimit) return RecruitmentStatus.ServiceBusy;
            if (e.Gold < spec.Gold) return RecruitmentStatus.InsufficientGold;
            if (spec.Population > 0 && e.Population - spec.Population < ClassicEconomy.MinimumPopulation) return RecruitmentStatus.InsufficientPopulation;
            if (spec.Limit > 0 && CountClassAndPending(faction, id) + spec.Count > spec.Limit) return RecruitmentStatus.ClassLimit;
            return RecruitmentStatus.Available;
        }
        /// <summary>Reserve local payment once, then serialize work within the selected service.</summary>
        private void BeginRecruitment(int faction, int site, ClassicUnitClass id)
        {
            if (GetRecruitmentStatus(faction, site, id) != RecruitmentStatus.Available) return;
            var spec = ClassicRecruitment.Spec(id); var e = localEconomies[site];
            e.Gold -= spec.Gold; e.Population -= spec.Population; localEconomies[site] = e;
            var queue = recruitmentJobs[site,(int)spec.Service] ?? (recruitmentJobs[site,(int)spec.Service] = new Queue<RecruitmentJob>());
            int duration=RecruitmentDuration(site,spec);
            queue.Enqueue(new RecruitmentJob { Owner = faction, Class = id, Remaining = spec.Count, Level = -1, Token = nextRecruitmentToken++,
                Duration=queue.Count==0?duration:0, Finish=queue.Count==0?Tick+duration:0 });
        }
        private int RecruitmentDuration(int site, ClassicRecruitmentSpec spec) => Math.Max(1, spec.Seconds * TicksPerSecond * (spec.Service == SettlementService.Barracks ? 100 - LocalResearch(site, "BarrackTrainTimeDecrease") : 100) / 100);
        private void CancelRecruitment(int site)
        {
            for (int b = 0; b < ClassicResearch.ServiceCount; b++) recruitmentJobs[site,b]?.Clear();
        }
        private int RecruitmentLevel(int site, RecruitmentJob job, ClassicRecruitmentSpec spec)
        {
            int level = Math.Max(1, LocalResearch(site, "levels/" + spec.LevelKey));
            if (job.Class == ClassicUnitClass.GVikingLord && LocalResearch(site, "Shrine of Thor") != 0)
            { level = Math.Max(level, nextVikingLevel[job.Owner]); nextVikingLevel[job.Owner] = level + 2; siteResearch[site]["levels/GVikingLord"] = level + 2; }
            if (job.Class == ClassicUnitClass.RLiberatus && LocalResearch(site, "Liberati guild") != 0)
            {
                for (int i = 0; i < units.Count; i++) if (units[i].Alive && units[i].Faction == job.Owner && units[i].ClassId == ClassicUnitClass.RLiberatus)
                    bestLiberatus[job.Owner] = Math.Max(bestLiberatus[job.Owner], ClassicProgression.Level(units[i].Experience));
                level = Math.Max(level + 1, bestLiberatus[job.Owner]); siteResearch[site]["levels/RLiberatus"] = level;
            }
            return level;
        }
        private void ApplyRecruitmentGear(int site, int id)
        {
            if (LocalResearch(site,"items/Bear teeth amulet") != 0) GrantRecruitmentItem(id, ClassicItem.BearTeethAmulet);
            if (LocalResearch(site,"items/Herb amulet of luck") != 0) GrantRecruitmentItem(id, ClassicItem.HerbAmulet);
            if (LocalResearch(site,"items/Belt of might") != 0) GrantRecruitmentItem(id, ClassicItem.BeltOfMight);
        }
        private void GrantRecruitmentItem(int id, ClassicItem kind)
        {
            int slot = FreeItemSlot(id); if (slot < 0) return;
            Bag(id)[slot] = new ItemInstance { Id = nextItemId++, Kind = kind, Remaining = ClassicItems.Get(kind).Uses }; RefreshItemBonuses(id);
        }
        /// <summary>Finish one ready recruit per service per tick; retain paid work if no safe placement exists.</summary>
        /// <summary>Freeze paid in-progress work without changing its duration, token or FIFO position.</summary>
        private void PauseRecruitmentForResearch(int site,int service)
        {
            var queue = recruitmentJobs[site,service];
            if (queue == null || queue.Count == 0) return;
            var job = queue.Peek();
            if (job.Finish > 0) { job.Finish++; ReplaceRecruitmentHead(queue,job); }
        }

        private void ResolveRecruitment()
        {
            for (int site = 0; site < settlements.Count; site++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
            {
                var queue = recruitmentJobs[site,b]; if (queue == null || queue.Count == 0 || researchJobs[site,b].Finish != 0) continue;
                var job = queue.Peek(); if (job.Class == ClassicUnitClass.Peasant ? !OwnsPeasantRecruitment(job.Owner, site) : !OwnsGarrison(job.Owner, site)) { queue.Clear(); continue; }
                // ARENA_HIREHERO waits for space both before and after its progress.
                bool fullHeroHolder = job.Class == ClassicUnitClass.Hero && garrisons[site].Count >= TownHallCapacity;
                if (!RecruitmentServiceOperational(site,(SettlementService)b) || fullHeroHolder)
                { if (job.Finish > 0) { job.Finish++; ReplaceRecruitmentHead(queue,job); } continue; }
                if (job.Finish == 0) { job.Duration=RecruitmentDuration(site,ClassicRecruitment.Spec(job.Class)); job.Finish=Tick+job.Duration; ReplaceRecruitmentHead(queue,job); continue; }
                if (Tick < job.Finish) continue;
                var spec = ClassicRecruitment.Spec(job.Class); var center = settlements[site].Position;
                int offset = nextUnitId % 9;
                Position requested = World.Clamp(new Position(center.X + (job.Owner == 0 ? 1 : -1) * (4000 + offset % 3 * 1000), center.Z + (offset / 3 - 1) * 1400));
                bool held = false;
                var kind = ClassicUnitCatalog.Get(job.Class).Archetype;
                if (TryRecruitmentExit(site,spec.Service,requested,out Position placement))
                {
                    if (!Spawn(job.Owner,kind,placement,job.Class)) continue;
                }
                else
                {
                    // BARRACK_TRAIN.VS uses settlement.AddUnit when GetExitPoint fails.
                    // RTemple and GDruidHouse inherit BaseBarracks and use the same source script.
                    // ARENA_HIREHERO uses a special failed-exit branch. Preserve the paid hero
                    // in the actual holder rather than placing it at an unrelated map origin.
                    if (NativePlan == null || !NativePlan.ExperimentalAccessEnabled ||
                        (spec.Service != SettlementService.Barracks && spec.Service != SettlementService.Religion &&
                         spec.Service != SettlementService.Arena) ||
                        !Spawn(job.Owner,kind,center,job.Class,holderSite:site)) continue;
                    held = true;
                }
                int id = nextUnitId - 1; int slot = unitSlots[id]; var unit = units[slot];
                if (job.Class == ClassicUnitClass.Peasant)
                {
                    // CK randomly selects male/female village models; use stable IDs for deterministic variation.
                    nativeUnitVisualClasses[id] = RecruitedPeasantVisualClass(site, job.Owner, id);
                    int target = TributeTarget(site);
                    bool supplied = CanSettlePeasant(job.Owner, target);
                    if (supplied) QueueGarrisonEntry(job.Owner, new[] { id }, target);
                    job.Remaining--;
                    if (job.Remaining == 0) queue.Dequeue();
                    else { job.Duration=ClassicCombat.AnimationTicks(supplied?250:150); job.Finish=Tick+job.Duration; ReplaceRecruitmentHead(queue,job); }
                    continue;
                }
                if (job.Level < 0) job.Level = RecruitmentLevel(site, job, spec);
                ClassicProgression.Grant(ref unit, ClassicProgression.Threshold(job.Level)); units[slot] = unit;
                if (spec.Service == SettlementService.Barracks) ApplyRecruitmentGear(site, id);
                // The original recruits enter the town hall when safe; normal garrison orders handle approach and ownership.
                bool safe = true;
                for (int i = 0; i < units.Count; i++) { var other = units[i]; if (other.OnField && IsHostile(job.Owner, other.Faction) && other.Position.DistanceSquared(center) <= 16000L * 16000 && CanSeeUnit(job.Owner, other)) { safe = false; break; } }
                if (!held && safe && garrisons[site].Count < TownHallCapacity) QueueGarrisonEntry(job.Owner, new[] { id }, site);
                job.Remaining--; if (job.Remaining == 0) queue.Dequeue(); else { job.Duration=TicksPerSecond; job.Finish=Tick+job.Duration; ReplaceRecruitmentHead(queue,job); }
            }
        }
        /// <summary>Retain the native recruiting building's culture when known, otherwise use the owner's civilization.</summary>
        private string RecruitedPeasantVisualClass(int site, int owner, int id)
        {
            bool gaul = NationOf(owner) == Civilization.Gaul;
            int building = settlements[site].Kind == SettlementKind.Village ? SettlementCenterAt(site) : ServiceStructure(site, SettlementService.Tavern);
            if (TryGetNativeStructureSource(building, out var source))
            {
                string name = source.Source.ClassName;
                if (name.Equals("GVillage", StringComparison.OrdinalIgnoreCase) || name.Equals("Village", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("GTavern", StringComparison.OrdinalIgnoreCase) || name.Equals("Tavern", StringComparison.OrdinalIgnoreCase)) gaul = true;
                else if (name.Equals("RVillage", StringComparison.OrdinalIgnoreCase) || name.Equals("RTavern", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("RTavern2", StringComparison.OrdinalIgnoreCase)) gaul = false;
            }
            return gaul ? ((id & 1) == 0 ? "GVillager" : "GWVillager") : ((id & 1) == 0 ? "RVillager" : "RWVillager");
        }

        private static void ReplaceRecruitmentHead(Queue<RecruitmentJob> queue, RecruitmentJob job)
        {
            queue.Dequeue(); int n = queue.Count; queue.Enqueue(job); for (int i = 0; i < n; i++) queue.Enqueue(queue.Dequeue());
        }
        private void PlanInfrastructure(int faction, int site, ClassicUnitClass wanted)
        {
            if (!InfrastructureEnabled || !OwnsGarrison(faction, site)) return;
            var spec = ClassicRecruitment.Spec(wanted);
            if (!string.IsNullOrEmpty(spec.Prerequisite) && LocalResearch(site, spec.Prerequisite) == 0)
                for (int i = 0; i < ClassicResearch.Count; i++) foreach (var op in ClassicResearch.At(i).Operations)
                    if (op.Kind == ResearchOperationKind.NameSet && op.Key == spec.Prerequisite && QueueResearch(faction, site, i)) return;
            if (localEconomies[site].Gold >= 3500)
                for (int i = 0; i < ClassicResearch.Count; i++) if (ClassicResearch.At(i).Service != spec.Service && QueueResearch(faction, site, i)) break;
        }
    }
}
