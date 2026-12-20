using Aoc.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private int selectedStructure = -1;
        private bool pendingCatapult;
        private Mesh shipHull;

        private Rect StructureRect(ClassicStructureState structure)
        {
            Vector3 point = view.WorldToScreenPoint(ToWorld(structure.Position) + Vector3.up * .5f);
            if (point.z <= 0 || !view.pixelRect.Contains(new Vector2(point.x,point.y))) return default;
            float scale = BattleLayout.Scale;
            return new Rect(point.x-64*scale,Screen.height-point.y-15*scale,128*scale,28*scale);
        }
        private Rect StructurePanelRect(int row)
        {
            float s = BattleLayout.Scale;
            return new Rect(Screen.width-254*s,BattleLayout.Top.yMax+(6+row*34)*s,248*s,32*s);
        }
        private bool HasStructureSelection => match != null && selectedStructure >= 0 && selectedStructure < match.StructureCount && selection.Count == 0 && match.CanSeeStructure(0,selectedStructure);
        private bool OwnStructureSelection => HasStructureSelection && match.StructureOwner(selectedStructure) == 0;
        private bool HasGateSelection => HasStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Gate;
        private bool HasMilitaryStructureSelection => HasStructureSelection && SuppressesSettlementCommands(match.StructureAt(selectedStructure).Kind);

        /// <summary>Fortifications, artillery and ports use their own actions rather than settlement recruitment.</summary>
        internal static bool SuppressesSettlementCommands(ClassicStructureKind kind) =>
            kind == ClassicStructureKind.Gate || kind == ClassicStructureKind.Wall ||
            kind == ClassicStructureKind.Tower || kind == ClassicStructureKind.Catapult ||
            kind == ClassicStructureKind.Shipyard;

        /// <summary>Route original O/C/R gate hotkeys without leaking into settlement commands.</summary>
        private void HandleGateHotkeys(Keyboard keys)
        {
            if (!OwnStructureSelection || !HasGateSelection) return;
            if (match.StructureAt(selectedStructure).Alive)
            {
                if (keys.oKey.wasPressedThisFrame) match.QueueGateMode(0,selectedStructure,ClassicGateMode.TemporaryOpen);
                if (keys.cKey.wasPressedThisFrame) match.QueueGateMode(0,selectedStructure,ClassicGateMode.TemporaryClosed);
            }
            if (keys.rKey.wasPressedThisFrame) match.QueueStructureRepair(0,selectedStructure);
        }

        private bool BuildingCommandContext => match != null && match.ClassicRules && selection.Count == 0 &&
            (HasStructureSelection || selectedSettlement >= 0);
        private enum BuildingAction { Recruit, Research, Town, Mule, Exit, Scout, Sales, Gate, Repair, Ship, Boat, Disband, Stop, StopSupply, CancelTarget }
        private readonly System.Collections.Generic.List<(BuildingAction action,int value,string title,string key,bool enabled,int pending,bool active,int remaining,int duration)> buildingCommands =
            new System.Collections.Generic.List<(BuildingAction,int,string,string,bool,int,bool,int,int)>(16);

        /// <summary>Only the selected service owns its research and recruitment commands.</summary>
        internal static bool ServiceOwnsRecruitment(SettlementService service, ClassicUnitClass id) =>
            id != ClassicUnitClass.Wagon && ClassicRecruitment.Spec(id).Service == service;

        /// <summary>Build a stable, contextual action list without allowing a switch to an unrelated service.</summary>
        private void RefreshBuildingCommands()
        {
            buildingCommands.Clear();
            if (!BuildingCommandContext || match.Result != MatchResult.Running) return;
            if (HasPendingHudTarget)
            {
                buildingCommands.Add((BuildingAction.CancelTarget, 0, L("Cancel command"), "cancel", true, 0, false, 0, 0));
                return;
            }
            int site = selectedSettlement;
            var keys = Keyboard.current;
            int cargo = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed) ? Match.SmallCargoLoad : Match.LargeCargoLoad;
            ClassicStructureState structure = default;
            if (HasStructureSelection)
            {
                if (!OwnStructureSelection) return;
                structure = match.StructureAt(selectedStructure);
                site = structure.Site;
                if (structure.Alive && (int)structure.Kind < ClassicResearch.ServiceCount)
                {
                    if (match.InfrastructureEnabled) AddService((SettlementService)structure.Kind,site);
                    else AddServiceRecruitment((SettlementService)structure.Kind,site);
                    if (structure.Kind == ClassicStructureKind.Tavern)
                    {
                        for (int i=0;i<TownActionCount;i++)
                        {
                            var action = TownActionAt(i);
                            string key = action == TownAction.IncreasePopulation ? "add-population" : action == TownAction.BuyFood ? "buy-food" :
                                action == TownAction.InvestGold ? "invest" : action == TownAction.TakeLoan ? "take-loan" : "repay-loan";
                            Add(BuildingAction.Town,(int)action,action.ToString(),key,match.CanTownAction(0,site,action));
                        }
                        if (match.InfrastructureEnabled && match.NationOf(0) == Civilization.Roman)
                            Add(BuildingAction.Scout,0,"Scout area (200 gold)","scout-area",match.CanScoutArea(0,site));
                    }
                }
                else if (structure.Alive && structure.Kind == ClassicStructureKind.Gate)
                {
                    Add(BuildingAction.Gate,(int)ClassicGateMode.TemporaryOpen,"Open gate (10s)","open-gate",match.CanSetGateMode(0,structure.Id));
                    Add(BuildingAction.Gate,(int)ClassicGateMode.TemporaryClosed,"Close gate (10s)","close-gate",match.CanSetGateMode(0,structure.Id));
                    // Keep the non-native permanent policies available only in the developer HUD.
                    if (renderDiagnostics)
                    {
                        Add(BuildingAction.Gate,(int)ClassicGateMode.Automatic,"Automatic gate",null,match.CanSetGateMode(0,structure.Id));
                        Add(BuildingAction.Gate,(int)ClassicGateMode.Open,"Keep gate open","open-gate",match.CanSetGateMode(0,structure.Id));
                        Add(BuildingAction.Gate,(int)ClassicGateMode.Closed,"Keep gate closed","close-gate",match.CanSetGateMode(0,structure.Id));
                    }
                }
                else if (structure.Alive && structure.Kind == ClassicStructureKind.Shipyard)
                {
                    Add(BuildingAction.Ship,0,"Build ship (1000 gold)","build-ship",match.CanBuildShip(0,structure.Id));
                    Add(BuildingAction.Boat,0,"Food boat (Shift: 250)","food-boat",match.CanCreateCargoBoat(0,structure.Id,false,cargo));
                    Add(BuildingAction.Boat,1,"Gold boat (Shift: 250)","gold-boat",match.CanCreateCargoBoat(0,structure.Id,true,cargo));
                }
                else if (structure.Alive && structure.Kind == ClassicStructureKind.Catapult)
                {
                    Add(BuildingAction.Disband,0,"Disband catapult","desert-catapult",true);
                    Add(BuildingAction.Stop,0,"Stop fire",null,true);
                }
                if (structure.Kind != ClassicStructureKind.Catapult && structure.Health < structure.MaximumHealth)
                    Add(BuildingAction.Repair,0,"Repair","repair",match.CanRepairStructure(0,structure.Id));
                return;
            }
            if (!match.TryGetKnownSettlement(0,site,out var owned,out bool current) || !current || owned.Owner != 0) return;
            if (owned.Kind == SettlementKind.Village)
            {
                AddServiceRecruitment(SettlementService.Tavern,site);
                Add(BuildingAction.Mule,0,"Food mule (Shift: 250)","food-mule",match.CanCreateCargoMule(0,site,false,cargo));
                Add(BuildingAction.Mule,1,"Gold mule (Shift: 250)","gold-mule",match.CanCreateCargoMule(0,site,true,cargo));
            }
            else if (Match.IsTownHall(owned.Kind) || ClassicEconomy.IsOutpost(owned.Kind))
            {
                Add(BuildingAction.Mule,0,"Food mule (Shift: 250)","food-mule",match.CanCreateCargoMule(0,site,false,Match.LargeCargoLoad));
                Add(BuildingAction.Mule,1,"Gold mule (Shift: 250)","gold-mule",match.CanCreateCargoMule(0,site,true,Match.LargeCargoLoad));

            }
            if ((Match.IsTownHall(owned.Kind) || ClassicEconomy.IsOutpost(owned.Kind)) && match.GarrisonCount(0,site)>0)
                Add(BuildingAction.Exit,0,"Exit garrison",null,true);
            if ((owned.Kind==SettlementKind.Village || ClassicEconomy.IsOutpost(owned.Kind)) && match.TributeTarget(site)>=0)
                Add(BuildingAction.StopSupply,0,L("Stop supply"),"stop-tribute",true);
            if (owned.Kind == SettlementKind.GallicOutpost)
                Add(BuildingAction.Sales,0,match.OutpostSellsFood(0,site)?"Stop selling food":"Sell food",
                    match.OutpostSellsFood(0,site)?"stop-selling-food":"sell-food",true);
            int center = match.SettlementCenterAt(site);
            if ((uint)center < (uint)match.StructureCount && match.StructureAt(center).Health < match.StructureAt(center).MaximumHealth)
                Add(BuildingAction.Repair,0,"Repair","repair",match.CanRepairSettlement(0,site));

            void Add(BuildingAction action,int value,string title,string key,bool enabled)
            {
                int pending=0,remaining=0,duration=0;
                bool active=false;
                switch(action)
                {
                    case BuildingAction.Recruit:
                        pending=match.RecruitmentClassPending(0,site,(ClassicUnitClass)value,out active,out remaining,out duration);
                        break;
                    case BuildingAction.Research:
                        active=match.TryGetResearchProgress(0,site,value,out remaining,out duration);
                        pending=active?1:0;
                        break;
                    case BuildingAction.Town:
                        remaining=match.TownActionRemaining(0,site,(TownAction)value);
                        active=remaining>0;
                        pending=active?1:0;
                        duration=((TownAction)value==TownAction.IncreasePopulation?10:300)*Match.TicksPerSecond;
                        break;
                    case BuildingAction.Ship:
                        active=match.TryGetShipProduction(0,selectedStructure,out remaining);
                        pending=active?1:0;
                        duration=Match.ShipBuildSeconds*Match.TicksPerSecond;
                        break;
                    case BuildingAction.Repair:
                        active=match.TryGetRepairProgress(0,HasStructureSelection?selectedStructure:match.SettlementCenterAt(site),out remaining,out duration);
                        pending=active?1:0;
                        break;
                }
                if (pending>0)
                {
                    string progress=active?(remaining==0?"Ready":$"{(remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s"):"Queued";
                    title=title.Split('|')[0]+$"| {progress} ({pending})"+(action==BuildingAction.Recruit && BattleLayout.OriginalSkin ? " | Click to recruit | Cancel in queue above" : " | Click to cancel")+(action==BuildingAction.Recruit?" | Shift: recruit multiple":"");
                }
                buildingCommands.Add((action,value,title,key,enabled||pending>0 && (action!=BuildingAction.Recruit || !BattleLayout.OriginalSkin),pending,active,remaining,duration));
            }
            void AddServiceRecruitment(SettlementService service,int target)
            {
                if (service == SettlementService.Arena) AddRecruit(ClassicUnitClass.Hero,target);
                for (int i=(int)ClassicUnitClass.GSwordsman;i<=(int)ClassicUnitClass.RPriest;i++)
                {
                    var id=(ClassicUnitClass)i;
                    if (!ClassicUnitCatalog.CanRecruit(match.NationOf(0),id) || !ServiceOwnsRecruitment(service,id)) continue;
                    AddRecruit(id,target);
                }
                if (service == SettlementService.Tavern) AddRecruit(ClassicUnitClass.Peasant,target);
            }
            void AddRecruit(ClassicUnitClass id,int target)
            {
                var status = match.GetRecruitmentStatus(0,target,id);
                Add(BuildingAction.Recruit,(int)id,L(ClassicUnitCatalog.Get(id).Name) + $" ({match.RecruitmentPrice(id)} gold) | {status}",
                    LocalClassicHudPack.ClassKey(id,match.NationOf(0)),status == RecruitmentStatus.Available);
            }
            void AddService(SettlementService service,int target)
            {
                if (service != SettlementService.Barracks) AddServiceRecruitment(service,target);
                bool barracksUpgradeShown=false;
                for (int i=0;i<ClassicResearch.Count;i++)
                {
                    var d=ClassicResearch.At(i);
                    if (d.Service != service || d.Nation != Civilization.Common && d.Nation != match.NationOf(0)) continue;
                    var status=match.GetResearchStatus(0,target,i);
                    if (service == SettlementService.Barracks)
                    {
                        if (barracksUpgradeShown || status == ResearchStatus.Completed) continue;
                        barracksUpgradeShown=true;
                    }
                    Add(BuildingAction.Research,i,$"{d.Name} ({d.Gold} gold, {d.Seconds}s) | {status}", "research-"+i,status==ResearchStatus.Available);
                }
                if (service == SettlementService.Barracks) AddServiceRecruitment(service,target);
            }
        }

        /// <summary>Resolve clicks from the same centered rectangles used for drawing.</summary>
        private (BuildingAction action,int value,bool pending) pressedBuildingAction;
        private bool PressedBuildingActionMatches(int index) => !BuildingCommandContext ||
            (uint)index < (uint)buildingCommands.Count && pressedBuildingAction.action==buildingCommands[index].action &&
            pressedBuildingAction.value==buildingCommands[index].value &&
            (buildingCommands[index].action==BuildingAction.Recruit && BattleLayout.OriginalSkin ||
             pressedBuildingAction.pending==(buildingCommands[index].pending>0));

        private int HitBuildingCommand(Vector2 point)
        {
            RefreshBuildingCommands();
            for(int i=0;i<buildingCommands.Count;i++)
                if (BattleLayout.BuildingCommandRect(i,buildingCommands.Count).Contains(point)) return i;
            return -1;
        }

        /// <summary>Display only the selected building's actions; full names and costs are in tooltips.</summary>
        private void DrawBuildingCommands(ClassicBattleLayout layout,Vector2 pointer,out int hovered,out string title)
        {
            RefreshBuildingCommands();
            hovered=-1; title=null;
            for (int i=0;i<buildingCommands.Count;i++)
            {
                var action=buildingCommands[i];
                Rect rect=layout.BuildingCommandRect(i,buildingCommands.Count);
                bool hover=rect.Contains(pointer);
                if (hover) { hovered=i; title=action.title + " | " + ContextHotkeyLabel(i); }
                int state=action.enabled?(hover||armedCommand==i?1:0):2;
                var icon=action.key==null?null:
                    localHud?.Command(hudNation,"building-"+action.key,state) ?? localHud?.Command(hudNation,action.key,state);
                if (icon != null) battleHud.Icon(rect,icon);
                else
                {
                    battleHud.Box(rect,"",false,action.enabled && hover);
                    string name=action.title.Split('|')[0];
                    if (action.action == BuildingAction.Recruit)
                    {
                        var portrait=localHud?.Get("portrait-"+action.key);
                        if (portrait != null)
                        {
                            float side=rect.width*.76f;
                            battleHud.Icon(new Rect(rect.center.x-side*.5f,rect.center.y-side*.5f,side,side),portrait);
                            if (!action.enabled) battleHud.Label(rect,"×",18*layout.Scale,true);
                            DrawProduction();
                            continue;
                        }
                    }
                    int suffix=name.IndexOf(" (",System.StringComparison.Ordinal);
                    if (suffix>=0) name=name.Substring(0,suffix);
                    battleHud.Label(rect,(action.enabled?"":"× ")+name,9*layout.Scale,true,true);
                }
                DrawProduction();

                void DrawProduction()
                {
                    if (action.pending==0 || action.action==BuildingAction.Recruit && layout.OriginalSkin) return;
                    float height=Mathf.Max(11*layout.Scale,rect.height*.25f);
                    Rect footer=new Rect(rect.x,rect.yMax-height,rect.width,height);
                    battleHud.Box(footer,"");
                    string status=action.active
                        ? (action.remaining==0?"Ready":$"{(action.remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s")
                        : "Q";
                    battleHud.Label(footer,action.pending>1?$"{status} ×{action.pending}":status,Mathf.Max(7,9*layout.Scale),true);
                    if (action.active)
                        battleHud.HealthBar(new Rect(rect.x+1,footer.y-3*layout.Scale,Mathf.Max(1,rect.width-2),3*layout.Scale),
                            1f-action.remaining/(float)Mathf.Max(1,action.duration));
                }
            }
        }

        /// <summary>Dispatch the current building command, retaining simulation-side ownership and prerequisites.</summary>
        private void ExecuteBuildingCommand(int index,bool keyboardShortcut=false)
        {
            RefreshBuildingCommands();
            if ((uint)index >= (uint)buildingCommands.Count || !buildingCommands[index].enabled) return;
            var entry=buildingCommands[index];
            if (entry.action == BuildingAction.CancelTarget) { TryCancelHudTarget(); return; }
            int site=HasStructureSelection?match.StructureAt(selectedStructure).Site:selectedSettlement;
            var keys=Keyboard.current;
            bool shift=!keyboardShortcut && keys!=null && (keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed);
            int cargo=shift?Match.SmallCargoLoad:Match.LargeCargoLoad;
            if (entry.pending>0 && !(entry.action==BuildingAction.Recruit && (shift || BattleLayout.OriginalSkin)))
            {
                switch(entry.action)
                {
                    case BuildingAction.Recruit: match.QueueCancelRecruitment(0,site,(ClassicUnitClass)entry.value); return;
                    case BuildingAction.Research: match.QueueCancelResearch(0,site,entry.value); return;
                    case BuildingAction.Town: match.QueueCancelTownAction(0,site,(TownAction)entry.value); return;
                    case BuildingAction.Ship: match.QueueCancelShip(0,selectedStructure); return;
                    case BuildingAction.Repair: match.QueueCancelRepair(0,HasStructureSelection?selectedStructure:match.SettlementCenterAt(site)); return;
                }
            }
            switch(entry.action)
            {
                case BuildingAction.Recruit: match.QueueRecruit(0,site,(ClassicUnitClass)entry.value,shift); break;
                case BuildingAction.Research: match.QueueResearch(0,site,entry.value); break;
                case BuildingAction.Town: match.QueueTownAction(0,site,(TownAction)entry.value); break;
                case BuildingAction.Mule: match.QueueCreateCargoMule(0,site,entry.value==1,cargo); break;
                case BuildingAction.Exit: match.QueueGarrisonExit(0,site); break;
                case BuildingAction.Scout: TryCancelHudTarget(); pendingScoutSite=site; break;
                case BuildingAction.Sales: match.QueueOutpostSales(0,site,!match.OutpostSellsFood(0,site)); break;
                case BuildingAction.Gate: match.QueueGateMode(0,selectedStructure,(ClassicGateMode)entry.value); break;
                case BuildingAction.Repair:
                    if (HasStructureSelection) match.QueueStructureRepair(0,selectedStructure);
                    else match.QueueSettlementRepair(0,site);
                    break;
                case BuildingAction.Ship: match.QueueBuildShip(0,selectedStructure); break;
                case BuildingAction.Boat: match.QueueCreateCargoBoat(0,selectedStructure,entry.value==1,cargo); break;
                case BuildingAction.Disband: match.QueueCatapultDisband(0,selectedStructure); break;
                case BuildingAction.Stop: match.QueueCatapultStop(0,selectedStructure); break;
                case BuildingAction.StopSupply: match.QueueTribute(0,site,-1); break;
            }
        }

        private int PickStructure(Vector2 screen)
        {
            if (!match.StructuresEnabled || IsStrategicView) return -1;
            int artillery = spriteRenderer?.PickCatapult(match,view,screen) ?? -1;
            if (artillery >= 0) return artillery;
            if (classicSettlements != null && classicSettlements.TryPickBuilding(match,view,screen,out int body,out _))
                return body;
            // On generated maps without service sprites, pick the real ground claim rather
            // than a broad name-label rectangle. Sprite alpha selection retains priority.
            if (match.UsesGeneratedSettlementLayout && TryGroundOrderPoint(screen,out Position ground))
                for (int i=0;i<match.StructureCount;i++)
                    if (match.CanSeeStructure(0,i) && classicSettlements?.HasBuildingCard(i)!=true &&
                        match.ContainsGeneratedCivicFootprint(i,ground)) return i;
            Vector2 point = BattleLayout.PanelPoint(screen); int result = -1; float best = float.PositiveInfinity;
            for (int i = 0; i < match.StructureCount; i++)
            {
                if (!match.CanSeeStructure(0,i) || classicSettlements?.HasBuildingCard(i) == true || spriteRenderer?.HasCatapultCard(i) == true) continue;
                var candidate=match.StructureAt(i);
                if (candidate.Kind == ClassicStructureKind.Catapult && !candidate.Alive) continue;
                if (match.UsesGeneratedSettlementLayout &&
                    (candidate.Kind==ClassicStructureKind.SettlementCenter || (uint)candidate.Kind<ClassicResearch.ServiceCount)) continue;
                Rect rect = StructureRect(match.StructureAt(i));
                if (rect.width <= 0 || !rect.Contains(point)) continue;
                float distance = (rect.center-point).sqrMagnitude;
                if (distance < best) { result = i; best = distance; }
            }
            return result;
        }
        private bool SelectStructureAt(Vector2 screen)
        {
            int id = PickStructure(screen);
            if (id < 0)
            {
                if (classicSettlements != null && classicSettlements.TryPickBuilding(match,view,screen,out _,out int site) && site >= 0)
                { selectedSettlement = site; return true; }
                return false;
            }
            return SelectVisibleStructure(id);
        }

        private bool SelectVisibleStructure(int id)
        {
            selectedStructure = id;
            var structure = match.StructureAt(id);
            if (structure.Kind == ClassicStructureKind.SettlementCenter ||
                structure.Site>=0 && match.SettlementAt(structure.Site).Kind==SettlementKind.Village)
            { selectedSettlement = structure.Site; selectedStructure = -1; return true; }
            if (structure.Kind == ClassicStructureKind.Shipyard) selectedSettlement = structure.Site;
            if ((int)structure.Kind < ClassicResearch.ServiceCount && match.StructureOwner(id) == 0)
            {
                selectedSettlement = structure.Site; researchService = (SettlementService)structure.Kind; researchOpen = false; researchPage = 0;
            }
            return true;
        }
        /// <summary>Keep structure actions from falling through to world selection or movement.</summary>
        private bool BlocksStructureHud(Vector2 point)
        {
            if (BuildingCommandContext || !HasStructureSelection) return false;
            if (StructurePanelRect(0).Contains(point)) return true;
            if (!OwnStructureSelection) return false;
            var structure = match.StructureAt(selectedStructure);
            if (structure.Kind == ClassicStructureKind.Gate && structure.Alive) return GateActionRow(point) >= 1;
            return StructurePanelRect(1).Contains(point) ||
                structure.Kind == ClassicStructureKind.Catapult && structure.Alive && StructurePanelRect(2).Contains(point) ||
                structure.Kind == ClassicStructureKind.Shipyard && structure.Alive &&
                    (StructurePanelRect(2).Contains(point) || StructurePanelRect(3).Contains(point) || StructurePanelRect(4).Contains(point));
        }
        private bool HandleStructureHud(Mouse mouse,Vector2 point)
        {
            if (!BlocksStructureHud(point)) return false;
            if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Gate &&
                match.StructureAt(selectedStructure).Alive)
            {
                int row = GateActionRow(point);
                if (row >= 1)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        if (row == 6) match.QueueStructureRepair(0,selectedStructure);
                        else if (match.CanSetGateMode(0,selectedStructure)) match.QueueGateMode(0,selectedStructure,GatePanelMode(row));
                    }
                    return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
                }
            }
            if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Shipyard &&
                match.StructureAt(selectedStructure).Alive && StructurePanelRect(4).Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame) match.QueueStructureRepair(0,selectedStructure);
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Shipyard &&
                match.StructureAt(selectedStructure).Alive &&
                (StructurePanelRect(2).Contains(point) || StructurePanelRect(3).Contains(point)))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    bool small = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
                    match.QueueCreateCargoBoat(0,selectedStructure,StructurePanelRect(3).Contains(point),small ? Match.SmallCargoLoad : Match.LargeCargoLoad);
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Catapult && StructurePanelRect(2).Contains(point))
            { if (mouse.leftButton.wasPressedThisFrame) match.QueueCatapultStop(0,selectedStructure); return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame; }
            if (OwnStructureSelection && StructurePanelRect(1).Contains(point))
            {
                var s = match.StructureAt(selectedStructure);
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (s.Kind == ClassicStructureKind.Shipyard && s.Alive) match.QueueBuildShip(0,s.Id);
                    else if (s.Kind == ClassicStructureKind.Catapult && s.Alive) match.QueueCatapultDisband(0,s.Id);
                    else match.QueueStructureRepair(0,s.Id);
                }
                else if (mouse.rightButton.wasPressedThisFrame && s.Site >= 0) match.QueueStructureRepair(0,s.Id);
            }
            return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
        }
        /// <summary>Map the visible gate action rows to explicit existing gate policies.</summary>
        internal static ClassicGateMode GatePanelMode(int row) =>
            row == 1 ? ClassicGateMode.Automatic : row == 2 ? ClassicGateMode.Open :
            row == 3 ? ClassicGateMode.Closed : row == 4 ? ClassicGateMode.TemporaryOpen :
            row == 5 ? ClassicGateMode.TemporaryClosed : throw new System.ArgumentOutOfRangeException(nameof(row));

        /// <summary>Use identical visible action rows for pointer blocking and dispatch.</summary>
        private int GateActionRow(Vector2 point)
        {
            for (int row = 1; row <= 6; row++)
                if (StructurePanelRect(row).Contains(point)) return row;
            return -1;
        }

        private bool TryGroundOrderPoint(Vector2 screen,out Position position)
        {
            Ray ray = view.ScreenPointToRay(screen);
            if (Terrain != null && !(IsStrategicView && match.ClassicRules)) return TerrainProjection.TryPick(Terrain,ray,out position);
            position = default;
            if (!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)) return false;
            Vector3 world = ray.GetPoint(distance);
            position = new Position(Mathf.RoundToInt(world.x*1000),Mathf.RoundToInt(world.z*1000));
            return match.World.Clamp(position).Equals(position);
        }
        private bool HandleStructureOrder(Vector2 screen,bool contextual)
        {
            if (!match.StructuresEnabled) return false;
            if (pendingCatapult)
            {
                pendingCatapult = false;
                if (TryGroundOrderPoint(screen,out Position destination))
                {
                    ExpandOrderSelection(); moveFeedbackAccepted = match.QueueBuildCatapult(0,orderSelection,destination);
                    moveFeedbackUnit=-1; moveFeedbackPosition = destination; moveFeedbackStarted = Time.unscaledTime;
                }
                return true;
            }
            if (!contextual || pendingExplore || pendingCapture || pendingEnter || pendingWrath || pendingItemHero >= 0) return false;
            int target = PickStructure(screen);
            if (target >= 0 && selection.Count > 0 && match.StructureOwner(target) == 0 && match.StructureAt(target).Kind == ClassicStructureKind.Catapult)
            { ExpandOrderSelection(); if (match.QueueCatapultCrew(0,orderSelection,target)) return true; }
            if (target >= 0 && selection.Count > 0 && match.StructureAt(target).Kind == ClassicStructureKind.Shipyard &&
                (match.StructureOwner(target) < 0 || match.IsHostile(0,match.StructureOwner(target))))
            { ExpandOrderSelection(); int site=match.StructureAt(target).Site; if (match.QueueCapture(0,orderSelection,site)) { RecordGarrisonEntryFeedback(site); return true; } }
            if (target >= 0 && selection.Count > 0 &&
                (match.StructureAt(target).Kind == ClassicStructureKind.SettlementCenter ||
                 match.StructureAt(target).Site >= 0 && ClassicEconomy.IsOutpost(match.SettlementAt(match.StructureAt(target).Site).Kind)))
            {
                var center = match.StructureAt(target);
                bool hostile = match.IsHostile(0,match.StructureOwner(target));
                bool neutral = match.StructureOwner(target) < 0;
                if (hostile || neutral)
                {
                    ExpandOrderSelection();
                    bool attack = Keyboard.current != null && (Keyboard.current.leftAltKey.isPressed || Keyboard.current.rightAltKey.isPressed);
                    if (attack && match.QueueStructureAttack(0,orderSelection,target)) return true;
                    bool accepted = match.QueueCapture(0,orderSelection,center.Site);
                    if (accepted) RecordGarrisonEntryFeedback(center.Site); else RecordOrderFeedback(center.Position,false);
                    // A rejected capture must not silently turn into a destructive attack.
                    return true;
                }
            }
            if (target >= 0 && match.IsHostile(0,match.StructureOwner(target)) && match.StructureAt(target).Alive)
            {
                if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Catapult)
                { match.QueueCatapultAttack(0,selectedStructure,target); return true; }
                if (selection.Count > 0) { ExpandOrderSelection(); if (match.QueueStructureAttack(0,orderSelection,target)) return true; }
            }
            if (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Catapult)
            {
                int enemy = PickUnit(screen,-1,preciseOrder:true);
                if (enemy >= 0) { match.QueueCatapultUnit(0,selectedStructure,enemy); return true; }
                if (TryGroundOrderPoint(screen,out Position impact))
                { moveFeedbackAccepted = match.QueueCatapultGround(0,selectedStructure,impact); moveFeedbackUnit=-1; moveFeedbackPosition = impact; moveFeedbackStarted = Time.unscaledTime; }
                return true;
            }
            if (!IsStrategicView && selection.Count > 0 && match.NavalEnabled)
            {
                int ship = PickBoardableVessel(screen);
                if (ship >= 0 && match.TryGetUnit(ship,out UnitState vessel) && vessel.ClassId == ClassicUnitClass.ShipL)
                { ExpandOrderSelection(); if (match.QueueBoardShip(0,orderSelection,ship)) return true; }
            }
            return false;
        }
        /// <summary>Find a visible non-hostile boarding target, using the same click radius as unit orders.</summary>
        private int PickBoardableVessel(Vector2 point)
        {
            float radius = Mathf.Clamp(view.pixelHeight / (2f * view.orthographicSize) * .65f, 6f, 18f);
            float best = radius * radius; int result = -1;
            foreach (int id in match.ShipIds)
            {
                if (!match.CanBoardVessel(0,id) || !match.TryGetUnit(id,out UnitState ship)) continue;
                Vector3 projected = view.WorldToScreenPoint(ToWorld(ship.Position) + Vector3.up);
                if (projected.z <= 0) continue;
                float distance = (new Vector2(projected.x,projected.y) - point).sqrMagnitude;
                if (distance < best) { best = distance; result = id; }
            }
            return result;
        }
        /// <summary>Keep labels contextual in tactical play; show every visible label only in diagnostics.</summary>
        internal static bool ShouldDrawStructureLabel(bool diagnostics, bool selected, bool hovered) =>
            diagnostics || selected || hovered;

        private void DrawStructureHud()
        {
            if (!match.StructuresEnabled) return;
            float scale = BattleLayout.Scale;
            int hovered = -1;
            var mouse = Mouse.current;
            if (!IsStrategicView && !renderDiagnostics && !dragging && mouse != null)
            {
                Vector2 pointer = mouse.position.ReadValue();
                if (view.pixelRect.Contains(pointer) && !IsOverHud(pointer)) hovered = PickStructure(pointer);
            }
            if (!IsStrategicView) for (int i = 0; i < match.StructureCount; i++)
            {
                if (!renderDiagnostics && classicSettlements?.HasBuildingCard(i) == true) continue;
                if (!ShouldDrawStructureLabel(renderDiagnostics, HasStructureSelection && selectedStructure == i, hovered == i) ||
                    !match.CanSeeStructure(0,i)) continue;
                var s = match.StructureAt(i); var rect = StructureRect(s);
                if (rect.width <= 0 || IsOverHud(new Vector2(rect.center.x,Screen.height-rect.center.y))) continue;
                string label = (s.Kind == ClassicStructureKind.SettlementCenter ? "Center" : s.Kind.ToString()) + (s.Alive ? s.Kind == ClassicStructureKind.Gate && s.GateOpen ? " (open)" : " " + s.Health : " (ruined)");
                battleHud.Box(rect,"",false,selectedStructure == i && HasStructureSelection);
                battleHud.Label(rect,label,10*scale,true);
            }
            if (HasStructureSelection && !BuildingCommandContext)
            {
                var s = match.StructureAt(selectedStructure);
                string detail = $"{s.Kind} | {s.Health}/{s.MaximumHealth}";
                if (s.Kind == ClassicStructureKind.Shipyard && OwnStructureSelection)
                {
                    var stock = match.SettlementEconomyAt(s.Site);
                    int tribute = match.TributeTarget(s.Site);
                    detail = $"Port: {stock.Gold} gold / {stock.Food} food | {s.Health} HP" + (tribute >= 0 ? $" | Supply #{tribute + 1}" : "");
                }
                battleHud.Box(StructurePanelRect(0),detail);
                if (OwnStructureSelection && s.Kind == ClassicStructureKind.Gate && s.Alive)
                {
                    int remaining = match.GateOverrideRemaining(s.Id);
                    string suffix = remaining > 0 ? $" ({(remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s)" : "";
                    bool gateEnabled = match.CanSetGateMode(0,s.Id);
                    battleHud.Box(StructurePanelRect(1),gateEnabled ? (match.HasNativeGatePanel(s.Id) ? "Automatic*" : "Automatic") : "Gate collision not verified",
                        false,gateEnabled && s.GateMode == ClassicGateMode.Automatic);
                    DrawFidelityCommand(StructurePanelRect(2),"Keep open","open-gate",gateEnabled && s.GateMode == ClassicGateMode.Open,gateEnabled);
                    DrawFidelityCommand(StructurePanelRect(3),"Keep closed","close-gate",gateEnabled && s.GateMode == ClassicGateMode.Closed,gateEnabled);
                    DrawFidelityCommand(StructurePanelRect(4),"Open 10s" + (s.GateMode == ClassicGateMode.TemporaryOpen ? suffix : ""),"open-gate",gateEnabled && s.GateMode == ClassicGateMode.TemporaryOpen,gateEnabled);
                    DrawFidelityCommand(StructurePanelRect(5),"Close 10s" + (s.GateMode == ClassicGateMode.TemporaryClosed ? suffix : ""),"close-gate",gateEnabled && s.GateMode == ClassicGateMode.TemporaryClosed,gateEnabled);
                    DrawFidelityCommand(StructurePanelRect(6),"Repair (500 gold)","repair",false,match.CanRepairStructure(0,s.Id));
                }
                else if (OwnStructureSelection)
                {
                    string text = s.Kind == ClassicStructureKind.Tower ? "Repair (250 gold)" : "Repair (500 gold)";
                    if (s.Kind == ClassicStructureKind.Shipyard && s.Alive) text = match.ShipBuildRemaining(s.Id) > 0 ? $"Building: {(match.ShipBuildRemaining(s.Id)+19)/20}s" : "Build ship (1000 gold)";
                    if (s.Kind == ClassicStructureKind.Catapult && s.Alive) text = $"Crew {match.CatapultCrewCount(s.Id)}/10 | Disband";
                    string key = s.Kind == ClassicStructureKind.Shipyard && s.Alive ? "build-ship" :
                        s.Kind == ClassicStructureKind.Catapult && s.Alive ? null : "repair";
                    if (key == null) battleHud.Box(StructurePanelRect(1),text);
                    else DrawFidelityCommand(StructurePanelRect(1),text,key,enabled:
                        s.Kind == ClassicStructureKind.Shipyard && s.Alive ?
                        match.CanBuildShip(0,s.Id) : match.CanRepairStructure(0,s.Id));
                    if (s.Kind == ClassicStructureKind.Catapult && s.Alive) battleHud.Box(StructurePanelRect(2),"Stop fire");
                    if (s.Kind == ClassicStructureKind.Shipyard && s.Alive)
                    {
                        DrawFidelityCommand(StructurePanelRect(2),"Food boat 1000 (Shift: 250)","food-boat",enabled:match.CanCreateCargoBoat(0,s.Id,false,Match.LargeCargoLoad));
                        DrawFidelityCommand(StructurePanelRect(3),"Gold boat 1000 (Shift: 250)","gold-boat",enabled:match.CanCreateCargoBoat(0,s.Id,true,Match.LargeCargoLoad));
                        DrawFidelityCommand(StructurePanelRect(4),"Repair (500 gold)","repair",enabled:match.CanRepairStructure(0,s.Id));
                    }
                }
            }
            if (pendingCatapult) battleHud.Box(StructurePanelRect(0),"Catapult: right-click dry ground");
            if (!IsStrategicView) foreach (int id in match.ShipIds)
            {
                if (!match.TryGetUnit(id,out UnitState ship) || !match.CanSeeUnit(0,ship)) continue;
                Vector3 p = view.WorldToScreenPoint(ToWorld(ship.Position)+Vector3.up*1.6f);
                if (p.z <= 0 || !view.pixelRect.Contains(new Vector2(p.x,p.y)) || IsOverHud(new Vector2(p.x,p.y))) continue;
                string label = ship.ClassId == ClassicUnitClass.ShipS ? (ship.Faction == 0 ? $"Boat {ship.CargoFood} food / {ship.CargoGold} gold" : "Boat") : ship.Faction == 0 ? $"Ship {match.ShipPassengerCount(id)}/60" : "Ship";
                battleHud.Label(new Rect(p.x-60*scale,Screen.height-p.y-24*scale,120*scale,20*scale),label,12*scale,true);
            }
        }
        /// <summary>Independent provisional ship hull, never reuse the infantry sprite on the water.</summary>
        private void DrawNavalVisuals()
        {
            if (IsStrategicView || !match.NavalEnabled) return;
            foreach (int id in match.ShipIds)
            {
                if (spriteRenderer != null && spriteRenderer.HasShipBody(id)) continue;
                if (!match.TryGetUnit(id,out UnitState u) || !match.CanSeeUnit(0,u) || !chunkRenderer.IsVisible(u.Position)) continue;
                if (shipHull == null)
                {
                    shipHull = new Mesh { name = "Provisional ship hull" };
                    shipHull.vertices = new[] { new Vector3(0,.35f,2.4f),new Vector3(-.85f,.35f,1.1f),new Vector3(-.85f,.35f,-1.5f),new Vector3(0,.35f,-2.1f),new Vector3(.85f,.35f,-1.5f),new Vector3(.85f,.35f,1.1f), new Vector3(0,-.15f,0),new Vector3(0,.35f,0),new Vector3(0,2.6f,0),new Vector3(-.9f,.7f,0),new Vector3(.9f,.7f,0) };
                    shipHull.triangles = new[] { 0,7,1,1,7,2,2,7,3,3,7,4,4,7,5,5,7,0,0,1,6,1,2,6,2,3,6,3,4,6,4,5,6,5,0,6,8,9,10,8,10,9 };
                    shipHull.RecalculateNormals(); shipHull.RecalculateBounds();
                }
                Vector3 direction = new Vector3(u.Destination.X-u.Position.X,0,u.Destination.Z-u.Position.Z);
                Quaternion rotation = direction.sqrMagnitude > 1f ? Quaternion.LookRotation(direction) : Quaternion.identity;
                Graphics.DrawMesh(shipHull,Matrix4x4.TRS(ToWorld(u.Position)+Vector3.up*.12f,rotation,u.ClassId == ClassicUnitClass.ShipS ? Vector3.one*.5f : Vector3.one),selectedIds.Contains(id)?selected:OwnerMaterial(u.Faction),0,view);
            }
        }
    }
}
