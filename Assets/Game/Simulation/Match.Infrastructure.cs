using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private struct ResearchJob { public int Owner, Index, Finish; }
        private Dictionary<string, int>[] siteResearch, playerResearch;
        private ResearchJob[,] researchJobs;
        public bool InfrastructureEnabled { get; private set; }
        private void InitializeInfrastructure(bool enabled, ClassicMatchOptions options)
        {
            InfrastructureEnabled = enabled;
            siteResearch = new Dictionary<string, int>[settlements.Count];
            playerResearch = new Dictionary<string, int>[PlayerCount];
            researchJobs = new ResearchJob[settlements.Count, ClassicResearch.ServiceCount];
            for (int i = 0; i < siteResearch.Length; i++) siteResearch[i] = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < playerResearch.Length; i++)
            {
                playerResearch[i] = new Dictionary<string, int>(StringComparer.Ordinal);
                // The native command requires this flag; only an explicit scenario can currently grant it.
                if (enabled && options != null && options.ScenarioHelpSacrificeAt(i)) playerResearch[i]["Help Sacrifice"] = 1;
            }
            InitializeRecruitment();
        }
        private int LocalResearch(int site, string key) => siteResearch != null && (uint)site < siteResearch.Length && siteResearch[site].TryGetValue(key, out int value) ? value : 0;
        private int GlobalResearch(int faction, string key) => playerResearch != null && ValidPlayer(faction) && playerResearch[faction].TryGetValue(key, out int value) ? value : 0;
        public bool HasResearch(int faction, int site, string key) => OwnsGarrison(faction, site) && LocalResearch(site, key) != 0;
        public bool HasPlayerResearch(int faction, string key) => GlobalResearch(faction, key) != 0;
        public int TrainingLimit(int faction) => InfrastructureEnabled ? GlobalResearch(faction, "maxtrainlevel") : ClassicProgression.TrainingMaximumLevel;
        /// <summary>Validate ownership, scoped prerequisites, duplicate research and the service's independent work slot.</summary>
        public ResearchStatus GetResearchStatus(int faction, int site, int index)
        {
            if (!InfrastructureEnabled || (uint)index >= ClassicResearch.Count) return ResearchStatus.Invalid;
            if (!OwnsGarrison(faction, site)) return ResearchStatus.NotOwned;
            var d = ClassicResearch.At(index);
            if (!ServiceOperational(site,d.Service)) return ResearchStatus.ServiceUnavailable;
            if (d.Nation != Civilization.Common && d.Nation != NationOf(faction)) return ResearchStatus.Invalid;
            foreach (var op in d.Operations)
            {
                if (op.Kind == ResearchOperationKind.NameSet && LocalResearch(site, op.Key) != 0 || op.Kind == ResearchOperationKind.NamePlr && GlobalResearch(faction, op.Key) != 0) return ResearchStatus.Completed;
                if (op.Kind == ResearchOperationKind.ReqSet && LocalResearch(site, op.Key) == 0 || op.Kind == ResearchOperationKind.ReqPlr && GlobalResearch(faction, op.Key) == 0) return ResearchStatus.MissingPrerequisite;
                if (op.Kind == ResearchOperationKind.NamePlr)
                    for (int s = 0; s < settlements.Count; s++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
                    {
                        var job = researchJobs[s,b]; if (job.Finish == 0 || job.Owner != faction) continue;
                        foreach (var pending in ClassicResearch.At(job.Index).Operations)
                            if (pending.Kind == ResearchOperationKind.NamePlr && pending.Key == op.Key) return ResearchStatus.Busy;
                    }
            }
            if (researchJobs[site,(int)d.Service].Finish != 0  || d.Service == SettlementService.Tavern && TownActionRemaining(faction, site) > 0) return ResearchStatus.Busy;
            return localEconomies[site].Gold >= d.Gold ? ResearchStatus.Available : ResearchStatus.InsufficientGold;
        }
        public int ResearchRemaining(int faction, int site, SettlementService service) => InfrastructureEnabled && OwnsGarrison(faction, site) && (uint)service < ClassicResearch.ServiceCount ? Math.Max(0, researchJobs[site,(int)service].Finish - Tick) : 0;
        public bool QueueResearch(int faction, int site, int index)
        {
            if (Result != MatchResult.Running || GetResearchStatus(faction, site, index) != ResearchStatus.Available) return false;
            orders.Add(new Order { Kind = OrderKind.Research, Faction = faction, SettlementId = site, TargetId = index }); return true;
        }
        private void ApplyResearch(Order order)
        {
            int site = order.SettlementId, index = order.TargetId;
            if (GetResearchStatus(order.Faction, site, index) != ResearchStatus.Available) return;
            var d = ClassicResearch.At(index); var e = localEconomies[site]; e.Gold -= d.Gold; localEconomies[site] = e;
            researchJobs[site,(int)d.Service] = new ResearchJob { Owner = order.Faction, Index = index, Finish = Tick + d.Seconds * TicksPerSecond };
        }
        /// <summary>Read progress for one specific owned research command, including paused work.</summary>
        public bool TryGetResearchProgress(int faction, int site, int index, out int remaining, out int duration)
        {
            remaining = duration = 0;
            if (!InfrastructureEnabled || !OwnsGarrison(faction,site) || (uint)index >= ClassicResearch.Count) return false;
            var definition = ClassicResearch.At(index);
            var job = researchJobs[site,(int)definition.Service];
            if (job.Finish == 0 || job.Owner != faction || job.Index != index) return false;
            duration = Math.Max(1,definition.Seconds*TicksPerSecond);
            remaining = Math.Max(0,job.Finish-Tick);
            return true;
        }

        /// <summary>Cancel the exact research job without applying any research effects.</summary>
        public bool QueueCancelResearch(int faction,int site,int index)
        {
            if (Result != MatchResult.Running || !TryGetResearchProgress(faction,site,index,out _,out _)) return false;
            orders.Add(new Order { Kind=OrderKind.CancelResearch,Faction=faction,SettlementId=site,TargetId=index });
            return true;
        }

        /// <summary>Cancel a timed tavern action; instantaneous transactions are not reversible.</summary>
        public bool QueueCancelTownAction(int faction,int site,TownAction action)
        {
            if (Result != MatchResult.Running || !OwnsGarrison(faction,site) ||
                townPlans[site].Finish == 0 || townPlans[site].Owner != faction || townPlans[site].Action != action) return false;
            orders.Add(new Order { Kind=OrderKind.CancelTownAction,Faction=faction,SettlementId=site,TargetId=(int)action });
            return true;
        }

        /// <summary>Read owned ship construction even when it is ready but awaiting placement.</summary>
        public bool TryGetShipProduction(int faction,int yard,out int remaining)
        {
            remaining=0;
            if (!OwnsStructure(faction,yard) || !shipJobs.TryGetValue(yard,out var job) || job.Owner != faction) return false;
            remaining=Math.Max(0,job.Finish-Tick);
            return true;
        }

        /// <summary>Cancel an owned unfinished ship and release its reserved gold.</summary>
        public bool QueueCancelShip(int faction,int yard)
        {
            if (Result != MatchResult.Running || !TryGetShipProduction(faction,yard,out _)) return false;
            orders.Add(new Order { Kind=OrderKind.CancelShip,Faction=faction,TargetId=yard });
            return true;
        }

        /// <summary>Read the current repair interval, including repairs of damaged gates and walls.</summary>
        public bool TryGetRepairProgress(int faction,int id,out int remaining,out int duration)
        {
            remaining=duration=0;
            if (!OwnsStructure(faction,id) || structureRepairTick[id]==0) return false;
            duration=structures[id].Kind==ClassicStructureKind.SettlementCenter ? SettlementRepairTicks : RepairInterval;
            remaining=Math.Max(0,structureRepairTick[id]-Tick);
            return true;
        }

        /// <summary>Stop repair without rolling back health already restored or refunding a consumed service fee.</summary>
        public bool QueueCancelRepair(int faction,int id)
        {
            if (Result != MatchResult.Running || !TryGetRepairProgress(faction,id,out _,out _)) return false;
            orders.Add(new Order { Kind=OrderKind.CancelRepair,Faction=faction,TargetId=id });
            return true;
        }

        /// <summary>Return reserved resources subject to the existing settlement stock limits.</summary>
        private void RefundProduction(int site,int gold,int food,int population)
        {
            var e=localEconomies[site];
            e.Gold+=Math.Min(gold,Math.Max(0,SettlementStockCapacity(site,true)-e.Gold));
            e.Food+=Math.Min(food,Math.Max(0,SettlementStockCapacity(site,false)-e.Food));
            e.Population+=Math.Min(population,Math.Max(0,ClassicEconomy.PopulationLimit-e.Population));
            localEconomies[site]=e;
        }

        /// <summary>Apply cancellations at the deterministic order boundary, rechecking ownership and identity.</summary>
        private void ApplyProductionCancellation(Order order)
        {
            int faction=order.Faction,site=order.SettlementId,id=order.TargetId;
            switch(order.Kind)
            {
                case OrderKind.CancelRecruit:
                    ApplyRecruitmentCancellation(faction,site,order.ClassId,order.TargetId);
                    break;
                case OrderKind.CancelResearch:
                    if (!TryGetResearchProgress(faction,site,id,out _,out _)) break;
                    var definition=ClassicResearch.At(id);
                    researchJobs[site,(int)definition.Service]=default;
                    RefundProduction(site,definition.Gold,0,0);
                    break;
                case OrderKind.CancelTownAction:
                    if (!OwnsGarrison(faction,site) || townPlans[site].Finish==0 ||
                        townPlans[site].Owner!=faction || (int)townPlans[site].Action!=id) break;
                    var action=townPlans[site].Action;
                    townPlans[site]=default;
                    RefundProduction(site,action==TownAction.InvestGold?4000:0,
                        action==TownAction.IncreasePopulation?(NationOf(faction)==Civilization.Gaul?400:800):0,0);
                    break;
                case OrderKind.CancelShip:
                    if (!TryGetShipProduction(faction,id,out _)) break;
                    shipJobs.Remove(id);
                    RefundProduction(structures[id].Site,ShipGold,0,0);
                    break;
                case OrderKind.CancelRepair:
                    if (TryGetRepairProgress(faction,id,out _,out _)) structureRepairTick[id]=0;
                    break;
            }
        }

        /// <summary>Apply completed effects only while the commissioning faction still owns the service.</summary>
        private void ResolveInfrastructure()
        {
            if (!InfrastructureEnabled) return;
            for (int site = 0; site < settlements.Count; site++) for (int b = 0; b < ClassicResearch.ServiceCount; b++)
            {
                var job = researchJobs[site,b]; if (job.Finish == 0) continue;
                PauseRecruitmentForResearch(site,b);
                if (!OwnsGarrison(job.Owner, site)) { researchJobs[site,b] = default; continue; }
                if (!ServiceOperational(site,(SettlementService)b)) { job.Finish++; researchJobs[site,b] = job; continue; }
                if (Tick < job.Finish) continue;
                foreach (var op in ClassicResearch.At(job.Index).Operations)
                {
                    if (op.Kind == ResearchOperationKind.NameSet) siteResearch[site][op.Key] = 1;
                    if (op.Kind == ResearchOperationKind.NamePlr) playerResearch[job.Owner][op.Key] = 1;
                    if (op.Kind == ResearchOperationKind.SetsSet) siteResearch[site][op.Key] = op.Value;
                    if (op.Kind == ResearchOperationKind.SetsPlr) playerResearch[job.Owner][op.Key] = op.Value;
                    if (op.Kind == ResearchOperationKind.NamePlr && op.Key == "Buy map") Fog?.ExploreCircle(job.Owner, settlements[site].Position, 16000 * ClassicUnitCatalog.MillimetersPerReferenceUnit, settlements);
                }
                researchJobs[site,b] = default;
            }
            ResolveRecruitment();
        }
        /// <summary>Research remains attached to a settlement; pending enemy work is cancelled at capture.</summary>
        private void CancelInfrastructureWork(int site)
        {
            if (!InfrastructureEnabled) return;
            for (int b = 0; b < ClassicResearch.ServiceCount; b++) researchJobs[site,b] = default;
            CancelRecruitment(site);
        }
    }
}
