using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private bool diplomacyOpen, pendingCapture, pendingExplore;
        private int diplomacyPlayer = 1;
        private bool pendingEnter;
        private int pendingScoutSite = -1;
        private int selectedStonehenge = -1;
        private bool stonehengeSelected => selectedStonehenge >= 0;
        private Rect StonehengeMarker(int site) => GroundItemRect(new GroundItem { Position = match.StonehengeAt(site) });
        private bool ShowsStonehenge => !IsStrategicView && match.CanSeeStonehenge(0,selectedStonehenge);

        /// <summary>Resolve the visible landmark under the pointer in stable source order.</summary>
        private int StonehengeAtPoint(Vector2 point)
        {
            if (IsStrategicView) return -1;
            for (int site=0;site<match.StonehengeCount;site++)
                if (match.CanSeeStonehenge(0,site) && StonehengeMarker(site).Contains(point)) return site;
            return -1;
        }
        private Rect StonehengeRitualRect(int index)
        {
            Rect rect = GarrisonRect();
            rect.y += index * (rect.height + 2 * BattleLayout.Scale);
            rect.width = 230 * BattleLayout.Scale;
            return rect;
        }
        private int StonehengeRitualAt(Vector2 point)
        {
            if (!ShowsStonehenge) return -1;
            for (int i = 0; i < 6; i++) if (StonehengeRitualRect(i).Contains(point)) return i;
            return -1;
        }
        private bool BlocksStonehenge(Vector2 point) => StonehengeRitualAt(point) >= 0 || StonehengeAtPoint(point) >= 0;
        private int pendingItemHero = -1, pendingItemSlot = -1, pendingItemId = -1;
        private bool pendingItemTransfer;
        private int groundPickerHero = -1, groundPickerPage;
        private Position groundPickerPosition;
        private const int GroundPickerPageSize = 8;
        private readonly List<GroundItem> groundPickerItems = new List<GroundItem>();
        private readonly Dictionary<Position,int> groundLabelCounts = new Dictionary<Position,int>();
        private readonly HashSet<Position> drawnGroundLabels = new HashSet<Position>();
        public bool UsesClassicGameplay => match != null && match.ClassicRules && match.Result == MatchResult.Running;

        /// <summary>Expose a single ordinary unit's inventory, or the existing commander inventory for a hero selection.</summary>
        private int SelectedInventoryUnit()
        {
            if (!UsesClassicGameplay || selectedSettlement >= 0 || HasStructureSelection) return -1;
            int hero = SelectedHero();
            if (hero >= 0) return hero;
            return selection.Count == 1 && match.CanUseInventory(0, selection[0]) ? selection[0] : -1;
        }

        private Rect InventorySlot(int index)
        {
            ClassicBattleLayout layout = BattleLayout; float scale = layout.Scale;
            if (layout.OriginalSkin) return layout.NativeInventorySlot(index);
            float width = Mathf.Min(148 * scale, (layout.Width - 12 * scale) / ClassicItems.Slots);
            return new Rect(6 * scale + index * width, layout.Top.yMax + 3 * scale, width - 2 * scale, 38 * scale);
        }
        private Rect DiplomacyRect()
        {
            ClassicBattleLayout layout = BattleLayout; float s = layout.Scale;
            return new Rect(layout.Width - 302 * s, layout.Top.yMax + 46 * s, 296 * s, 172 * s);
        }
        private Rect RelationRect(int index)
        {
            Rect panel = DiplomacyRect(); float s = BattleLayout.Scale;
            return new Rect(panel.x + 4 * s + index * (panel.width - 8 * s) / 3, panel.y + 44 * s, (panel.width - 8 * s) / 3 - 2 * s, 36 * s);
        }
        private Rect PolicyRect(int index)
        {
            Rect panel = DiplomacyRect(); float s = BattleLayout.Scale;
            return new Rect(panel.x + 4*s + index*(panel.width-8*s)/3, panel.y+102*s,(panel.width-8*s)/3-2*s,32*s);
        }
        private Rect DiplomacyCycleRect() { Rect panel = DiplomacyRect(); return new Rect(panel.x, panel.y, panel.width, 40 * BattleLayout.Scale); }
        private Rect GarrisonRect() { ClassicBattleLayout layout = BattleLayout; return new Rect(6 * layout.Scale, layout.Top.yMax + 46 * layout.Scale, 190 * layout.Scale, 36 * layout.Scale); }
        private Rect TownActionRect(int index) { Rect r = GarrisonRect(); r.y += (index + 1) * (r.height + 2 * BattleLayout.Scale); return r; }
        private int TownActionCount => match.InfrastructureEnabled ? 3 : (match.NationOf(0) == Civilization.Roman ? 3 : 1);
        private TownAction TownActionAt(int index) => match.NationOf(0) == Civilization.Gaul && index > 0 ? (index == 1 ? TownAction.TakeLoan : TownAction.RepayLoan) : (index == 3 ? TownAction.RepayLoan : (TownAction)index);
        private bool ShowsGarrison => selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Owner == 0 && Match.IsTownHall(match.SettlementAt(selectedSettlement).Kind);
        private int holderPageSite = -1, holderPage;
        private int holderFocusHero = -1, holderCardTick = -1, holderSelectionSite = -1;
        private int holderExitTick = -1, holderEntryFlashSite = -1;
        private float holderEntryFlashStarted = -100f;
        private Position holderExitDestination;
        private readonly List<Match.GarrisonCard> holderCards = new List<Match.GarrisonCard>();
        private readonly List<int> holderSelection = new List<int>();
        private ClassicUnitClass holderSelectedClass;
        private int holderSelectedRepresentative = -1;

        /// <summary>Clear local holder selection without changing simulation orders.</summary>
        private void ClearHolderSelection()
        {
            holderSelection.Clear(); holderSelectionSite = holderFocusHero = holderSelectedRepresentative = -1;
            holderExitTick = -1; holderCardTick = -1; holderPage = 0;
        }

        /// <summary>Use the same cached card list for presentation, pagination and pointer input.</summary>
        private void RefreshHolderCards(int site)
        {
            if (holderSelectionSite >= 0 && holderSelectionSite != site) ClearHolderSelection();
            if (holderPageSite != site)
            {
                holderPageSite = site; holderPage = 0; holderCardTick = -1;
            }
            if (holderFocusHero >= 0 &&
                (!match.TryGetUnit(holderFocusHero,out UnitState hero) || !hero.Alive ||
                 hero.Faction != 0 || hero.HolderSite != site + 1))
                ClearHolderSelection();
            if (holderCardTick == match.Tick) return;
            match.CopyGarrisonCards(0,site,holderFocusHero,holderCards);
            if (holderFocusHero >= 0 && holderCards.Count == 0)
            {
                ClearHolderSelection();
                match.CopyGarrisonCards(0,site,-1,holderCards);
            }
            holderCardTick = match.Tick;
        }

        private bool HolderCardSelected(Match.GarrisonCard card) =>
            holderSelectionSite == selectedSettlement && (holderFocusHero >= 0 ||
            holderSelectedRepresentative >= 0 && !card.IsHero && card.ClassId == holderSelectedClass);

        /// <summary>Confirm exit only after a world click, never on a portrait click.</summary>
        private bool HandleSelectedHolderExit(Vector2 screen)
        {
            if (HasStructureSelection || !(ShowsGarrison || ShowsOutpost)) return false;
            if (holderExitTick >= 0) return true;
            if (holderSelectionSite != selectedSettlement || holderSelection.Count == 0)
            {
                // A plain terrain order from an open town hall releases the entire holder.
                // Building-to-building supply links and other contextual commands retain priority.
                if (!ShowsGarrison || IsStrategicView || selection.Count != 0 ||
                    HasPendingHudTarget ||
                    PickStructure(screen) >= 0 || PickKnownSettlement(screen) >= 0 ||
                    !TryGroundOrderPoint(screen,out Position allDestination)) return false;
                ClearHolderSelection();
                for (int i=0;i<match.GarrisonCount(0,selectedSettlement);i++)
                    if (match.TryGetGarrisonOccupant(0,selectedSettlement,i,out UnitState occupant))
                        holderSelection.Add(occupant.Id);
                if (holderSelection.Count == 0) return false;
                holderSelectionSite = selectedSettlement;
                if (match.QueueGarrisonSelectionExit(0,selectedSettlement,holderSelection,allDestination))
                { holderExitTick = match.Tick; holderExitDestination = allDestination; }
                else { ClearHolderSelection(); RecordOrderFeedback(allDestination,false,false); }
                return true;
            }
            if (holderFocusHero >= 0)
            {
                RefreshHolderCards(selectedSettlement);
                if (holderFocusHero < 0 || holderCards.Count == 0) return true;
                match.CopyGarrisonCardSelection(0,selectedSettlement,
                    holderCards[0],holderSelection);
                if (holderSelection.Count == 0) { ClearHolderSelection(); return true; }
            }
            holderSelection.RemoveAll(id => !match.TryGetUnit(id,out UnitState occupant) ||
                !occupant.Alive || occupant.Faction != 0 || occupant.HolderSite != selectedSettlement + 1);
            if (holderSelection.Count == 0) { ClearHolderSelection(); return true; }
            int targetSite=PickKnownSettlement(screen);
            if (targetSite>=0 && targetSite!=selectedSettlement &&
                match.TryGetKnownSettlement(0,targetSite,out var site,out bool visible) && visible && site.Owner==0 &&
                (Match.IsTownHall(site.Kind) || ClassicEconomy.IsOutpost(site.Kind)))
            {
                if (match.QueueGarrisonTransfer(0,selectedSettlement,targetSite,holderSelection))
                { ClearHolderSelection(); RecordGarrisonEntryFeedback(targetSite); }
                else RecordOrderFeedback(site.Position,false,false);
                return true;
            }
            if (TryGroundOrderPoint(screen,out Position destination))
            {
                bool accepted = match.QueueGarrisonSelectionExit(0,selectedSettlement,holderSelection,destination);
                if (accepted) { holderExitTick = match.Tick; holderExitDestination = destination; }
                else RecordOrderFeedback(destination,false,false);
            }
            return true;
        }

        /// <summary>Switch to field selection only after the queued group has actually left the holder.</summary>
        private void ResolveHolderExitSelection()
        {
            if (holderSelectionSite >= 0 && (selectedSettlement != holderSelectionSite ||
                HasStructureSelection || !(ShowsGarrison || ShowsOutpost)))
            { ClearHolderSelection(); return; }
            if (holderExitTick < 0 || match.Tick <= holderExitTick) return;
            holderExitTick = -1;
            selection.Clear(); selectedIds.Clear();
            foreach (int id in holderSelection)
                if (match.TryGetUnit(id,out UnitState unit) && match.CanControlUnit(0,unit) && selectedIds.Add(id))
                    selection.Add(id);
            if (selection.Count == 0)
            {
                RecordOrderFeedback(holderExitDestination,false,false);
                return;
            }
            RecordOrderFeedback(holderExitDestination,true);
            selectedSettlement = selectedStructure = -1;
            ClearHolderSelection();
            match.ExpandHeroSelection(0,selection,selectedIds);
            tacticalPage = SelectedHero() < 0; strategicDirty = true;
        }

        /// <summary>Reuse the native building-selection tint for a short acknowledgement pulse.</summary>
        private void RecordGarrisonEntryFeedback(int site)
        {
            holderEntryFlashSite = site; holderEntryFlashStarted = Time.unscaledTime;
            if (classicSettlements == null || !classicSettlements.Handles(site) || IsStrategicView)
                RecordOrderFeedback(match.SettlementAt(site).Position,true);
            else localAudio?.Acknowledge(match,selection);
        }

        private int FlashingHolderSite
        {
            get
            {
                float elapsed = Time.unscaledTime - holderEntryFlashStarted;
                return elapsed >= 0f && elapsed < .9f && ((int)(elapsed * 8f) & 1) == 0
                    ? holderEntryFlashSite : -1;
            }
        }

        /// <summary>Resolve the currently displayed, owned recruitment queue, including the village tavern.</summary>
        private bool TryNativeRecruitQueue(out int site, out SettlementService service)
        {
            site = selectedSettlement; service = SettlementService.Tavern;
            if (!BattleLayout.OriginalSkin || !match.InfrastructureEnabled || selection.Count != 0) return false;
            if (HasStructureSelection)
            {
                var structure = match.StructureAt(selectedStructure);
                if ((int)structure.Kind >= ClassicResearch.ServiceCount || match.StructureOwner(selectedStructure) != 0) return false;
                site = structure.Site; service = (SettlementService)structure.Kind;
            }
            else if (!match.TryGetKnownSettlement(0,site,out var village,out _) || village.Kind != SettlementKind.Village) return false;
            return match.TryGetKnownSettlement(0,site,out var owned,out bool current) && current && owned.Owner == 0;
        }

        /// <summary>Cancel the exact displayed job; a queue is never paged.</summary>
        private bool HandleNativeRecruitHud(Mouse mouse,Vector2 point)
        {
            if (!TryNativeRecruitQueue(out int site,out SettlementService service)) return false;
            bool left = mouse.leftButton.wasPressedThisFrame, right = mouse.rightButton.wasPressedThisFrame;
            if (!left && !right) return false;
            int index = BattleLayout.HitNativeRecruitment(point,match.RecruitmentPending(0,site,service));
            if (index < 0) return false;
            if (left) match.QueueCancelRecruitmentJob(0,site,service,index);
            return true;
        }
        /// <summary>Read the current owned holder page; reset when its selected site changes.</summary>
        private int NativeHolderPage(ClassicBattleLayout layout,int count)
        {
            if (holderPageSite != selectedSettlement) { holderPageSite = selectedSettlement; holderPage = 0; }
            holderPage = ClassicBattleLayout.HolderPage(count,layout.NativeHolderSlots,holderPage);
            return holderPage;
        }

        /// <summary>Select a stack or an entire hero army. The main portrait returns to the holder list.</summary>
        private bool HandleNativeHolderHud(Mouse mouse,Vector2 point)
        {
            var layout = BattleLayout;
            if (!layout.OriginalSkin || HasStructureSelection || !(ShowsGarrison || ShowsOutpost) ||
                !match.TryGetKnownSettlement(0,selectedSettlement,out _,out bool current) || !current) return false;
            bool left = mouse.leftButton.wasPressedThisFrame, right = mouse.rightButton.wasPressedThisFrame;
            if (!left && !right) return false;
            RefreshHolderCards(selectedSettlement);
            if (holderSelectionSite == selectedSettlement && layout.Portrait.Contains(point))
            {
                if (left) ClearHolderSelection();
                return true;
            }
            int count = holderCards.Count;
            int size = ClassicBattleLayout.HolderPageSize(count,layout.NativeHolderSlots);
            if (size == 0 || count == 0) return false;
            int page = NativeHolderPage(layout,count);
            for (int i=0;i<layout.NativeHolderSlots;i++)
            {
                if (!layout.NativeInventorySlot(i).Contains(point)) continue;
                if (i == size && count > size)
                {
                    int pages = (count+size-1)/size;
                    holderPage = (page + (left ? 1 : pages-1)) % pages;
                    return true;
                }
                int index = page*size+i;
                if (i >= size || index >= count) return false;
                var card = holderCards[index];
                if (right && card.IsHero && holderExitTick<0 && holderFocusHero<0 &&
                    holderSelectionSite==selectedSettlement && holderSelection.Count>0)
                {
                    if (match.QueueGarrisonHeroAttach(0,selectedSettlement,card.Representative,holderSelection)) ClearHolderSelection();
                    return true;
                }
                if (left && holderExitTick < 0)
                {
                    if (holderFocusHero >= 0)
                    {
                        if (card.IsHero) ClearHolderSelection();
                        return true;
                    }
                    if (HolderCardSelected(card))
                    { ClearHolderSelection(); holderPage = page; return true; }
                    ClearHolderSelection(); TryCancelHudTarget();
                    if (!card.IsHero) holderPage = page;
                    match.CopyGarrisonCardSelection(0,selectedSettlement,card,holderSelection);
                    if (holderSelection.Count > 0)
                    {
                        holderSelectionSite = selectedSettlement;
                        holderSelectedRepresentative = card.Representative;
                        holderSelectedClass = card.ClassId;
                        if (card.IsHero) holderFocusHero = card.Representative;
                    }
                }
                return true;
            }
            return false;
        }
        private bool ShowsOutpost => selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Owner == 0 && ClassicEconomy.IsOutpost(match.SettlementAt(selectedSettlement).Kind);
        private bool ShowsScoutService => ShowsGarrison && match.InfrastructureEnabled && match.NationOf(0) == Civilization.Roman;
        private Rect StrategicServiceRect() => TownActionRect((ShowsGarrison ? TownActionCount : 0) + 2);
        private bool ShowsLoadedMules => selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Owner == 0;
        private Rect LoadedMuleRect(int index) => TownActionRect((ShowsGarrison ? TownActionCount : 0) + index);
        private bool BlocksConquestHud(Vector2 point)
        {
            if (!UsesClassicGameplay) return false;
            if (groundPickerHero >= 0 && !IsStrategicView && GroundPickerRect().Contains(point)) return true;
            if (diplomacyOpen && DiplomacyRect().Contains(point)) return true;
            if (BlocksStonehenge(point)) return true;
            if (BlocksInfrastructureHud(point) || BlocksStructureHud(point)) return true;
            if (BuildingCommandContext) return false;
            if ((ShowsGarrison || ShowsOutpost) && GarrisonRect().Contains(point)) return true;
            if ((ShowsOutpost || ShowsScoutService) && StrategicServiceRect().Contains(point)) return true;
            if (ShowsGarrison) for (int i = 0; i < TownActionCount; i++) if (TownActionRect(i).Contains(point)) return true;
            if (ShowsLoadedMules) for (int i = 0; i < 2; i++) if (LoadedMuleRect(i).Contains(point)) return true;
            if (SelectedInventoryUnit() >= 0)
            {
                if (BattleLayout.OriginalSkin && ShowsNativeStatus && NativeStatusRect(BattleLayout).Contains(point)) return true;
                if (!NativeFieldRoster) for (int i = 0; i < ClassicItems.Slots; i++) if (InventorySlot(i).Contains(point)) return true;
            }
            return false;
        }
        private void ClearItemTarget()
        {
            pendingItemHero = pendingItemSlot = pendingItemId = -1; pendingItemTransfer = false;
        }
        private void ResetConquestControls()
        {
            CloseGroundPicker();
            ClearHolderSelection(); holderPageSite = -1; holderEntryFlashSite = -1; holderEntryFlashStarted = -100f;
            selectedStonehenge = selectedTeutonCamp = -1; pendingScoutSite = -1; diplomacyOpen = pendingLearn = pendingCapture = pendingExplore = pendingEnter = researchOpen = pendingWrath = false; researchPage=0; diplomacyPlayer = 1; selectedStructure = -1; pendingCatapult = false; ClearItemTarget();
        }
        private bool HandleConquestHud(Mouse mouse, Keyboard keys, Vector2 screen)
        {
            if (!UsesClassicGameplay || mouse == null) return false;
            Vector2 point = BattleLayout.PanelPoint(screen);
            if (HandleGroundPicker(mouse,point) || HandleFieldRosterInput(mouse,keys,point)) return true;
            if (diplomacyOpen && DiplomacyRect().Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (DiplomacyCycleRect().Contains(point)) diplomacyPlayer = diplomacyPlayer % (match.PlayerCount - 1) + 1;
                    else for (int i = 0; i < 3; i++)
                    {
                        if (RelationRect(i).Contains(point)) match.QueueDiplomacy(0,diplomacyPlayer,(DiplomaticRelation)i);
                        if (PolicyRect(i).Contains(point)) match.QueueDiplomaticPolicy(0,diplomacyPlayer,match.Policy(0,diplomacyPlayer) ^ (DiplomaticPolicy)(1 << i));
                    }
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (HandleNativeRecruitHud(mouse,point) || HandleNativeHolderHud(mouse,point) || HandleTeutonCampHud(mouse,point) || HandleStructureHud(mouse,point) || HandleInfrastructureHud(mouse, point)) return true;
            if (BlocksStonehenge(point))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    int ritual = StonehengeRitualAt(point);
                    if (ritual >= 0) match.QueueGlobalRitual(0,(GlobalRitual)ritual,selectedStonehenge);
                    else { selection.Clear(); selectedIds.Clear(); selectedSettlement = selectedStructure = -1; selectedStonehenge = StonehengeAtPoint(point); TryCancelHudTarget(); formationMenuHero = -1; }
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (BuildingCommandContext) return false;
            if ((ShowsOutpost || ShowsScoutService) && StrategicServiceRect().Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (ShowsScoutService && match.CanScoutArea(0,selectedSettlement)) { TryCancelHudTarget(); pendingScoutSite = selectedSettlement; }
                    else if (ShowsOutpost) match.QueueOutpostSales(0,selectedSettlement,!match.OutpostSellsFood(0,selectedSettlement));
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if ((ShowsGarrison || ShowsOutpost) && GarrisonRect().Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame) match.QueueGarrisonExit(0, selectedSettlement);
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (ShowsGarrison) for (int i = 0; i < TownActionCount; i++)
            {
                if (!TownActionRect(i).Contains(point)) continue;
                if (mouse.leftButton.wasPressedThisFrame) match.QueueTownAction(0, selectedSettlement, TownActionAt(i));
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if (ShowsLoadedMules) for (int i = 0; i < 2; i++)
            {
                if (!LoadedMuleRect(i).Contains(point)) continue;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    bool small = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                    match.QueueCreateCargoMule(0,selectedSettlement,i == 1,small ? Match.SmallCargoLoad : Match.LargeCargoLoad);
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            int hero = SelectedInventoryUnit();
            if (BattleLayout.OriginalSkin && hero >= 0 && selection.Count>1 &&
                BattleLayout.Portrait.Contains(point) && mouse.leftButton.wasPressedThisFrame)
            { fieldInventoryOpen=!fieldInventoryOpen; ClearItemTarget(); return true; }
            if (hero < 0 || NativeFieldRoster) return false;
            if (BattleLayout.OriginalSkin && ShowsNativeStatus && NativeStatusRect(BattleLayout).Contains(point))
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            for (int i = 0; i < ClassicItems.Slots; i++)
            {
                if (!InventorySlot(i).Contains(point)) continue;
                ItemInstance item = match.InventoryAt(0, hero, i);
                if (!item.Empty && mouse.rightButton.wasPressedThisFrame)
                { ClearItemTarget(); match.QueueItemDrop(0, hero, i); }
                else if (!item.Empty && mouse.leftButton.wasPressedThisFrame)
                {
                    TryCancelHudTarget();
                    bool transfer = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                    ClassicItemSpec spec = ClassicItems.Get(item.Kind);
                    if (transfer || spec.Targeted)
                    { pendingItemHero = hero; pendingItemSlot = i; pendingItemId = item.Id; pendingItemTransfer = transfer; }
                    else if (spec.Active) match.QueueItemUse(0, hero, i);
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            return false;
        }
        private Rect GroundItemRect(GroundItem ground)
        {
            Vector3 p = view.WorldToScreenPoint(ToWorld(ground.Position) + Vector3.up * .25f);
            if (p.z <= 0 || !view.pixelRect.Contains(new Vector2(p.x, p.y))) return default;
            float s = BattleLayout.Scale;
            return new Rect(p.x - 55 * s, Screen.height - p.y - 14 * s, 110 * s, 23 * s);
        }
        private int selectedRuin = -1;
        private bool ShowsRuin => match != null && selection.Count == 0 && selectedSettlement < 0 &&
            !HasStructureSelection && !ShowsTeutonCamp && !ShowsStonehenge && match.CanSeeRuin(0,selectedRuin);

        private Rect RuinRect(RuinState ruin) => GroundItemRect(new GroundItem { Position = ruin.Position });

        /// <summary>Use the actual rendered ruin body; retain a compact fallback for missing local art.</summary>
        private int PickRuin(Vector2 screen)
        {
            for (int i=0;i<match.RuinCount;i++)
            {
                if (!match.CanSeeRuin(0,i)) continue;
                if (spriteRenderer?.HasRuinCard(i)==true)
                {
                    if (spriteRenderer.HitRuin(i,view,screen)) return i;
                }
                else if (RuinRect(match.RuinAt(i)).Contains(BattleLayout.PanelPoint(screen))) return i;
            }
            return -1;
        }

        /// <summary>Display the visible ruin level and readiness in its own information panel.</summary>
        private bool DrawNativeRuinPanel(ClassicBattleLayout layout)
        {
            if (!ShowsRuin) return false;
            var ruin=match.RuinAt(selectedRuin);
            float scale=layout.Scale;
            DrawNativeValue(layout.SelectionValueRow(0,true),"level",ruin.MinimumLevel.ToString());
            battleHud.Label(layout.SelectionValueRow(1,true),ruin.Occupant>=0?L("Busy"):match.Tick<ruin.ReadyTick?L("Resting"):L("Ready"),12*scale);
            if (match.TryGetRuinReward(0,selectedRuin,out ClassicItem reward))
            {
                Rect slot=layout.NativeInventorySlot(0);
                battleHud.Icon(slot,localHud.Get(hudNation+"-item-frame"));
                var icon=localHud.Item(reward);
                if (icon!=null) battleHud.Icon(slot,icon);
                else battleHud.Label(slot,ClassicItems.Get(reward).Name,10*scale,true,true);
            }
            return true;
        }
        /// <summary>Read live visible items, never retain an item that was picked up or hidden.</summary>
        private bool RefreshGroundPicker()
        {
            if (groundPickerHero < 0) return false;
            if (IsStrategicView || SelectedInventoryUnit() != groundPickerHero || !UsesClassicGameplay)
            { CloseGroundPicker(); return false; }
            CollectGroundItems(groundPickerPosition);
            if (groundPickerItems.Count == 0) { CloseGroundPicker(); return false; }
            groundPickerPage = Mathf.Clamp(groundPickerPage,0,(groundPickerItems.Count-1)/GroundPickerPageSize);
            return true;
        }

        /// <summary>Reuse the stable ground-list order for the selected visible container position.</summary>
        private void CollectGroundItems(Position position)
        {
            groundPickerItems.Clear();
            for (int i=0;i<match.GroundItemCount;i++)
            {
                var item=match.GroundItemAt(i);
                if (item.Position.Equals(position) && match.CanSeeItem(0,item)) groundPickerItems.Add(item);
            }
        }

        /// <summary>Close the local picker without scheduling a simulation order.</summary>
        private void CloseGroundPicker() { groundPickerHero=-1; groundPickerPage=0; groundPickerItems.Clear(); }

        /// <summary>Center a bounded picker below the HUD independently of camera movement.</summary>
        private Rect GroundPickerRect()
        {
            var layout=BattleLayout; float s=layout.Scale;
            float w=260*s, h=262*s;
            return new Rect((layout.Width-w)*.5f,layout.Top.yMax+48*s,w,h);
        }

        /// <summary>Use the exact same row rectangles for input and rendering.</summary>
        private Rect GroundPickerRow(int row)
        {
            Rect panel=GroundPickerRect(); float s=BattleLayout.Scale;
            return new Rect(panel.x+4*s,panel.y+(26+26*row)*s,panel.width-8*s,24*s);
        }

        /// <summary>Choose previous, next or close without allowing clicks through the picker.</summary>
        private Rect GroundPickerControl(int index)
        {
            Rect panel=GroundPickerRect(); float s=BattleLayout.Scale;
            float w=(panel.width-8*s)/3;
            return new Rect(panel.x+4*s+index*w,panel.y+236*s,w-2*s,22*s);
        }

        /// <summary>Revalidate the selected hero and item at the time of input.</summary>
        private bool HandleGroundPicker(Mouse mouse,Vector2 point)
        {
            if (!RefreshGroundPicker()) return false;
            bool click=mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            if (!GroundPickerRect().Contains(point)) { if (click) CloseGroundPicker(); return false; }
            if (mouse.rightButton.wasPressedThisFrame) CloseGroundPicker();
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                for (int row=0;row<GroundPickerPageSize;row++)
                {
                    int slot=groundPickerPage*GroundPickerPageSize+row;
                    if (slot>=groundPickerItems.Count || !GroundPickerRow(row).Contains(point)) continue;
                    if (match.QueueItemPickup(0,groundPickerHero,groundPickerItems[slot].Item.Id)) CloseGroundPicker();
                    return true;
                }
                if (GroundPickerControl(0).Contains(point)) groundPickerPage=Mathf.Max(0,groundPickerPage-1);
                else if (GroundPickerControl(1).Contains(point)) groundPickerPage=Mathf.Min((groundPickerItems.Count-1)/GroundPickerPageSize,groundPickerPage+1);
                else if (GroundPickerControl(2).Contains(point)) CloseGroundPicker();
            }
            return click;
        }

        /// <summary>Display selectable original item icons for each visible item at this position.</summary>
        private void DrawGroundPicker()
        {
            if (!RefreshGroundPicker()) return;
            Rect panel=GroundPickerRect(); float s=BattleLayout.Scale;
            battleHud.Box(panel, "");
            battleHud.Label(new Rect(panel.x+4*s,panel.y,panel.width-8*s,24*s),$"Items ({groundPickerItems.Count}) — {groundPickerPage+1}/{(groundPickerItems.Count-1)/GroundPickerPageSize+1}",12*s,true);
            for (int row=0;row<GroundPickerPageSize;row++)
            {
                int slot=groundPickerPage*GroundPickerPageSize+row;
                if (slot>=groundPickerItems.Count) break;
                var item=groundPickerItems[slot].Item; Rect rect=GroundPickerRow(row);
                battleHud.Box(rect, "");
                var icon=localHud?.Item(item.Kind);
                if (icon != null) battleHud.Icon(new Rect(rect.x+2*s,rect.y+2*s,20*s,20*s),icon);
                battleHud.Label(new Rect(rect.x+25*s,rect.y,rect.width-27*s,rect.height),ClassicItems.Get(item.Kind).Name,11*s);
            }
            battleHud.Box(GroundPickerControl(0),"< Prev"); battleHud.Box(GroundPickerControl(1),"Next >"); battleHud.Box(GroundPickerControl(2),"Close");
        }

        private int PickGroundItem(Vector2 screen)
        {
            Vector2 p = BattleLayout.PanelPoint(screen);
            for (int i = 0; i < match.GroundItemCount; i++)
            {
                GroundItem ground = match.GroundItemAt(i);
                if (!match.CanSeeItem(0,ground) || !GroundItemRect(ground).Contains(p)) continue;
                CollectGroundItems(ground.Position);
                if (groundPickerItems.Count > 1)
                {
                    groundPickerPosition=ground.Position; groundPickerHero=SelectedInventoryUnit(); groundPickerPage=0;
                    return -2;
                }
                return ground.Item.Id;
            }
            return -1;
        }
        private bool HandleConquestOrder(Vector2 screen, bool contextual, int enemy)
        {
            if (!UsesClassicGameplay) return false;
            if (HandleWrathTarget(enemy)) return true;
            if (pendingItemHero >= 0)
            {
                if (match.InventoryAt(0, pendingItemHero, pendingItemSlot).Id == pendingItemId)
                {
                    if (pendingItemTransfer)
                    {
                        int recipient = PickUnit(screen, 0, preciseOrder: true);
                        if (recipient >= 0) match.QueueItemTransfer(0, pendingItemHero, pendingItemSlot, recipient);
                    }
                    else
                    {
                        var item = match.InventoryAt(0, pendingItemHero, pendingItemSlot);
                        int target = item.Kind == ClassicItem.BoarTooth ? enemy : PickUnit(screen, 0, preciseOrder: true);
                        if (target >= 0) match.QueueItemUse(0, pendingItemHero, pendingItemSlot, target);
                    }
                }
                ClearItemTarget(); return true;
            }
            if (pendingEnter)
            {
                pendingEnter = false; int site = PickKnownSettlement(screen);
                if (site >= 0) { ExpandOrderSelection(); if (match.QueueGarrisonEntry(0, orderSelection, site)) RecordGarrisonEntryFeedback(site); }
                return true;
            }
            if (pendingCapture)
            {
                pendingCapture = false; int site = PickKnownSettlement(screen);
                if (site >= 0) { ExpandOrderSelection(); if (match.QueueCapture(0, orderSelection, site)) RecordGarrisonEntryFeedback(site); }
                return true;
            }
            if (!contextual || pendingExplore) return false;
            if (!IsStrategicView && selection.Count > 0)
            {
                int cave = PickTacticalCave(screen);
                if (cave >= 0)
                { ExpandOrderSelection(); match.QueueCaveTravel(0, orderSelection, cave); return true; }
                if (enemy < 0 && match.HasPlayerResearch(0, "Help Sacrifice"))
                {
                    int caster = PickUnit(screen, 0, preciseOrder: true);
                    if (caster >= 0 && match.QueueHelpSacrifice(0, selection, caster)) return true;
                }
            }
            int hero = SelectedHero();
            if (hero >= 0 && !IsStrategicView)
            {
                int ruin=PickRuin(screen);
                if (ruin>=0) { match.QueueRuinVisit(0,hero,ruin); return true; }
            }
            int carrier = SelectedInventoryUnit();
            if (carrier >= 0 && !IsStrategicView)
            {
                int item = PickGroundItem(screen);
                if (item == -2) return true;
                if (item >= 0) { match.QueueItemPickup(0, carrier, item); return true; }
            }
            if (enemy < 0 && selection.Count > 0)
            {
                if (!IsStrategicView)
                {
                    int patient = PickUnit(screen, 0, preciseOrder: true);
                    if (patient >= 0 && PickUnit(screen, 0, heroOnly: true, preciseOrder: true) < 0)
                    {
                        bool issued = false;
                        foreach (int id in selection) issued |= match.QueueHeal(0, id, patient);
                        if (issued) return true;
                    }
                }
                int site = PickKnownSettlement(screen);
                int building = PickStructure(screen);
                // Do not turn a click on an adjacent gate/tower into a central-building order.
                int holderSite = site;
                if (building >= 0)
                {
                    var structure = match.StructureAt(building);
                    holderSite = structure.Kind == ClassicStructureKind.SettlementCenter || structure.Kind == ClassicStructureKind.Shipyard
                        ? structure.Site : -1;
                }
                if (holderSite >= 0 && match.TryGetKnownSettlement(0,holderSite,out var holder,out bool current) &&
                    current && holder.Owner >= 0 && !match.IsHostile(0,holder.Owner))
                {
                    bool carriers = true;
                    foreach (int id in selection)
                        if (!match.TryGetUnit(id,out var selected) ||
                            (selected.ClassId != ClassicUnitClass.Wagon && selected.ClassId != ClassicUnitClass.ShipS))
                        { carriers = false; break; }
                    if (carriers)
                    {
                        bool issued = false;
                        foreach (int id in selection) issued |= match.QueueTransport(0,id,holderSite,TransportAction.UnloadCargo);
                        if (issued) return true;
                    }
                    else
                    {
                        ExpandOrderSelection();
                        if (match.QueueGarrisonEntry(0,orderSelection,holderSite)) { RecordGarrisonEntryFeedback(holderSite); return true; }
                    }
                }
                if (site >= 0 && match.TryGetKnownSettlement(0, site, out SettlementState target, out _) &&
                    (target.Owner < 0 || match.IsHostile(0, target.Owner)))
                { ExpandOrderSelection(); if (match.QueueCapture(0, orderSelection, site)) RecordGarrisonEntryFeedback(site); return true; }
            }
            return false;
        }
        /// <summary>Decorate existing clickable command rectangles with local native icons, preserving hit testing.</summary>
        private void DrawFidelityCommand(Rect rect, string title, string key, bool active = false, bool enabled = true)
        {
            var mouse = Mouse.current;
            bool hover = mouse != null && rect.Contains(BattleLayout.PanelPoint(mouse.position.ReadValue()));
            var icon = string.IsNullOrEmpty(key) ? null : localHud?.Command(LocalClassicHudPack.Nation(match.NationOf(0)),key,enabled ? (active || hover ? 1 : 0) : 2);
            if (icon == null) { battleHud.Box(rect,title,false,active); return; }
            battleHud.Box(rect,"",false,active);
            float size = rect.height-4*BattleLayout.Scale;
            battleHud.Icon(new Rect(rect.x+2*BattleLayout.Scale,rect.y+2*BattleLayout.Scale,size,size),icon);
            battleHud.Label(new Rect(rect.x+size+4*BattleLayout.Scale,rect.y,rect.width-size-6*BattleLayout.Scale,rect.height),
                title,11*BattleLayout.Scale,true);
        }

        /// <summary>Use native cave pixels when present, with a small fallback only for missing artwork.</summary>
        private int PickTacticalCave(Vector2 screen)
        {
            if (IsStrategicView || IsOverHud(screen)) return -1;
            for (int i=0;i<match.CaveCount;i++)
            {
                if (!match.CanSeeCave(0,i)) continue;
                var cave=match.CaveAt(i);
                bool hit=classicSettlements?.UsesLocalMapObjects == true
                    ? classicSettlements.HitCave(view,chunkRenderer,cave,screen)
                    : GroundItemRect(new GroundItem { Position=cave.Position }).Contains(BattleLayout.PanelPoint(screen));
                if (hit) return i;
            }
            return -1;
        }

        private int HoveredTacticalCave() => Mouse.current == null || match == null || dragging
            ? -1 : PickTacticalCave(Mouse.current.position.ReadValue());

        private void DrawConquestHud()
        {
            if (!UsesClassicGameplay) return;
            float s = BattleLayout.Scale;
            // Native cave art needs no permanent text label. Missing art retains a compact visual marker.
            if (!IsStrategicView && classicSettlements?.UsesLocalMapObjects != true)
                for (int i=0;i<match.CaveCount;i++)
                {
                    if (!match.CanSeeCave(0,i)) continue;
                    Rect rect=GroundItemRect(new GroundItem { Position=match.CaveAt(i).Position });
                    if (rect.width<=0 || IsOverHud(new Vector2(rect.center.x,Screen.height-rect.center.y))) continue;
                    battleHud.StrategicMarker(new Rect(rect.center.x-5*s,rect.center.y-5*s,10*s,10*s),Color.gray,null,HoveredTacticalCave()==i);
                }
            if (!IsStrategicView) for (int i = 0; i < match.RuinCount; i++)
            {
                if (!match.CanSeeRuin(0, i)) continue;
                var ruin = match.RuinAt(i); Rect rect = RuinRect(ruin);
                if (rect.width <= 0 || IsOverHud(new Vector2(rect.center.x, Screen.height - rect.center.y))) continue;
                if (renderDiagnostics)
                {
                    battleHud.Box(rect, ""); battleHud.Label(rect, $"Ruins Lv {ruin.MinimumLevel}",10*s,true);
                }
                else if (spriteRenderer?.HasRuinCard(i)!=true)
                    battleHud.StrategicMarker(new Rect(rect.center.x-5*s,rect.center.y-5*s,10*s,10*s),Color.gray,null,selectedRuin==i);
            }
            groundLabelCounts.Clear(); drawnGroundLabels.Clear();
            if (!IsStrategicView)
            {
                for (int i=0;i<match.GroundItemCount;i++)
                {
                    GroundItem item=match.GroundItemAt(i);
                    if (!match.CanSeeItem(0,item)) continue;
                    groundLabelCounts.TryGetValue(item.Position,out int count); groundLabelCounts[item.Position]=count+1;
                }
                for (int i=0;i<match.GroundItemCount;i++)
                {
                    GroundItem item=match.GroundItemAt(i);
                    if (!match.CanSeeItem(0,item) || !drawnGroundLabels.Add(item.Position)) continue;
                    Rect rect=GroundItemRect(item);
                    if (rect.width<=0 || IsOverHud(new Vector2(rect.center.x,Screen.height-rect.center.y))) continue;
                    int count=groundLabelCounts[item.Position];
                    battleHud.Box(rect,""); battleHud.Label(rect,count==1 ? ClassicItems.Get(item.Item.Kind).Name : $"{count} items",10*s,true);
                }
            }
            if (NativeFieldRoster) DrawNativeFieldRoster(BattleLayout);
            int hero = NativeFieldRoster ? -1 : SelectedInventoryUnit();
            if (hero >= 0) for (int i = 0; i < ClassicItems.Slots; i++)
            {
                Rect rect = InventorySlot(i); ItemInstance item = match.InventoryAt(0, hero, i);
                string title = item.Empty ? $"{i + 1}: —" : ClassicItems.Get(item.Kind).Name;
                battleHud.Box(rect, "", false, pendingItemHero == hero && pendingItemSlot == i);
                Texture2D icon = item.Empty ? null : localHud?.Item(item.Kind);
                bool targeted = pendingItemHero == hero && pendingItemSlot == i;
                Texture2D frame = localHud?.Get(hudNation + (targeted ? "-item-glow" : "-item-frame"));
                if (BattleLayout.OriginalSkin)
                {
                    if (frame != null) battleHud.Icon(rect, frame, true);
                    if (icon != null && !item.Empty)
                        battleHud.Icon(new Rect(rect.x+12*s,rect.y+5*s,46*s,46*s),icon);
                    string caption = item.Empty ? $"{i + 1}: —" : item.Remaining > 0 ? item.Remaining.ToString() :
                        ClassicItems.Get(item.Kind).Active ? "Use" : "Passive";
                    battleHud.Label(new Rect(rect.x+2*s,rect.y+53*s,rect.width-4*s,21*s),
                        icon == null && !item.Empty ? title : caption,10*s,true);
                    continue;
                }
                float left = icon != null || frame != null ? 34 * s : 2 * s;
                if (frame != null) battleHud.Icon(new Rect(rect.x+2*s,rect.y+1*s,30*s,36*s),frame);
                if (icon != null) battleHud.Icon(new Rect(rect.x+5*s,rect.y+5*s,24*s,28*s),icon);
                battleHud.Label(new Rect(rect.x + left, rect.y, rect.width - left - 2 * s, 20 * s), title, 10 * s, true);
                string detail = item.Empty ? "" : item.Remaining > 0 ? $"{item.Remaining}" : ClassicItems.Get(item.Kind).Active ? "Use" : "Passive";
                battleHud.Label(new Rect(rect.x+left, rect.y + 19 * s, rect.width-left-2*s, 16 * s), detail, 10 * s, true);
            }
            if (!BuildingCommandContext && ShowsGarrison)
            {
                Rect garrison = GarrisonRect(); battleHud.Box(garrison, $"Exit garrison: {match.GarrisonCount(0, selectedSettlement)}");
                for (int i = 0; i < TownActionCount; i++)
                {
                    TownAction action = TownActionAt(i);
                    string label = action == TownAction.IncreasePopulation ? $"Population +10 ({(match.NationOf(0) == Civilization.Gaul ? 400 : 800)} food)" : action == TownAction.BuyFood ? "Buy food (500 gold)" : action == TownAction.InvestGold ? "Invest (4000 gold)" : action == TownAction.TakeLoan ? "Borrow 4000 gold" : $"Repay ({match.LoanOutstanding(0, selectedSettlement)} gold)";
                    if (!match.CanTownAction(0,selectedSettlement,action)) label = "× " + label;
                    int remaining = match.TownActionRemaining(0, selectedSettlement, action);
                    if (remaining > 0) label += $" | {(remaining + Match.TicksPerSecond - 1) / Match.TicksPerSecond}s";
                    string key = action == TownAction.IncreasePopulation ? "add-population" :
                        action == TownAction.BuyFood ? "buy-food" : action == TownAction.InvestGold ? "invest" :
                        action == TownAction.TakeLoan ? "take-loan" : "repay-loan";
                    DrawFidelityCommand(TownActionRect(i), label, key,
                        enabled:match.CanTownAction(0,selectedSettlement,action));
                }
            }
            if (!BuildingCommandContext && ShowsLoadedMules) for (int i = 0; i < 2; i++)
            {
                bool enabled = match.CanCreateCargoMule(0,selectedSettlement,i == 1,Match.LargeCargoLoad);
                DrawFidelityCommand(LoadedMuleRect(i),(enabled ? "" : "× ") + (i == 0 ? "Food mule" : "Gold mule") + " 1000 / Shift 250",i == 0 ? "food-mule" : "gold-mule",enabled:enabled);
            }
            if (!BuildingCommandContext && ShowsOutpost)
            {
                battleHud.Box(GarrisonRect(), $"Exit garrison: {match.GarrisonCount(0,selectedSettlement)}");
                bool roman = match.SettlementAt(selectedSettlement).Kind == SettlementKind.RomanOutpost;
                bool selling = !roman && match.OutpostSellsFood(0, selectedSettlement);
                DrawFidelityCommand(StrategicServiceRect(), roman ? "Interest: +8 / 2s at 2000 gold" : selling ? "Stop selling food" : "Sell food",
                    roman ? null : selling ? "stop-selling-food" : "sell-food");
            }
            if (!BuildingCommandContext && ShowsScoutService) DrawFidelityCommand(StrategicServiceRect(), "Scout area (200 gold)","scout-area",pendingScoutSite == selectedSettlement,match.CanScoutArea(0,selectedSettlement));
            if (!IsStrategicView)
            {
                for (int site=0;site<match.StonehengeCount;site++)
                {
                    if (!match.CanSeeStonehenge(0,site)) continue;
                    Rect marker = StonehengeMarker(site);
                    if (marker.width > 0) battleHud.Box(marker,"Stonehenge",false,selectedStonehenge==site);
                }
                if (ShowsStonehenge)
                {
                    int count = match.StonehengeMageCount(0,selectedStonehenge);
                    for (int i = 0; i < 6; i++)
                    {
                        GlobalRitual ritual = (GlobalRitual)i;
                        int needed = ClassicGlobalRituals.RequiredMages(ritual);
                        bool supported = ClassicGlobalRituals.IsImplemented(ritual);
                        bool active = match.ActiveGlobalRitual == ritual && match.ActiveGlobalRitualSite == selectedStonehenge;
                        bool enabled = match.CanStartGlobalRitual(0,ritual,selectedStonehenge);
                        string name = ritual == GlobalRitual.WindOfWisdom ? "Wind of Wisdom" : ritual == GlobalRitual.GoldenRain ? "Golden Rain" :
                            ritual == GlobalRitual.DeathWish ? "Death Wish" : ritual == GlobalRitual.TeutonUprising ? "Teuton Uprising (preview)" :
                            ritual == GlobalRitual.Starvation ? "Starvation (preview)" : ritual.ToString();
                        string label = active ? $"{name}: {(match.GlobalRitualRemaining+19)/20}s" :
                            !supported ? $"{name} — unavailable" :
                            ritual == GlobalRitual.TeutonUprising && match.TeutonCampCount == 0 ? $"{name} — no Teuton tents" :
                            $"{(enabled ? "" : "× ")}{name} ({count}/{needed})";
                        string key = ritual == GlobalRitual.WindOfWisdom ? "wind-of-wisdom" :
                            ritual == GlobalRitual.Starvation ? "starvation" :
                            ritual == GlobalRitual.GoldenRain ? "golden-rain" :
                            ritual == GlobalRitual.DeathWish ? "death-wish" :
                            ritual == GlobalRitual.Bloodlust ? "bloodlust" : "teuton-uprising";
                        DrawFidelityCommand(StonehengeRitualRect(i),label,key,active,enabled);
                    }
                }
            }
            DrawInfrastructureHud();
            DrawStructureHud();
            DrawWildlifeAndSiegeHud();
            if (diplomacyOpen)
            {
                Rect panel = DiplomacyRect(); battleHud.Box(panel, "");
                battleHud.Label(new Rect(panel.x + 4 * s, panel.y + 3 * s, panel.width - 8 * s, 33 * s), $"Diplomacy: P{diplomacyPlayer + 1} {match.NationOf(diplomacyPlayer)} (click to cycle)", 14 * s, true);
                for (int i = 0; i < 3; i++)
                {
                    Rect rect = RelationRect(i); battleHud.Box(rect, "", false, match.Relation(0, diplomacyPlayer) == (DiplomaticRelation)i);
                    battleHud.Label(rect, ((DiplomaticRelation)i).ToString(), 12 * s, true);
                    var permission = (DiplomaticPolicy)(1 << i);
                    Rect policyRect = PolicyRect(i);
                    battleHud.Box(policyRect,permission.ToString(),false,(match.Policy(0,diplomacyPlayer) & permission) != 0);
                }
                battleHud.Label(new Rect(panel.x+4*s,panel.y+82*s,panel.width-8*s,18*s),$"Relation: {match.Relation(0,diplomacyPlayer)}",11*s,true);
                battleHud.Label(new Rect(panel.x+4*s,panel.y+137*s,panel.width-8*s,30*s),$"Their grants: {match.Policy(diplomacyPlayer,0)}",11*s,true);
            }
        }
    }
}
