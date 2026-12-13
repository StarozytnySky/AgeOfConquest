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
        public bool UsesClassicGameplay => match != null && match.ClassicRules && match.Result == MatchResult.Running;

        private Rect InventorySlot(int index)
        {
            ClassicBattleLayout layout = BattleLayout; float scale = layout.Scale;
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
        private bool ShowsOutpost => selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Owner == 0 && ClassicEconomy.IsOutpost(match.SettlementAt(selectedSettlement).Kind);
        private bool ShowsScoutService => ShowsGarrison && match.InfrastructureEnabled && match.NationOf(0) == Civilization.Roman;
        private Rect StrategicServiceRect() => TownActionRect((ShowsGarrison ? TownActionCount : 0) + 2);
        private bool ShowsLoadedMules => selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Owner == 0;
        private Rect LoadedMuleRect(int index) => TownActionRect((ShowsGarrison ? TownActionCount : 0) + index);
        private bool BlocksConquestHud(Vector2 point)
        {
            if (!UsesClassicGameplay) return false;
            if (diplomacyOpen && DiplomacyRect().Contains(point)) return true;
            if (BlocksStonehenge(point)) return true;
            if (BlocksInfrastructureHud(point) || BlocksStructureHud(point)) return true;
            if ((ShowsGarrison || ShowsOutpost) && GarrisonRect().Contains(point)) return true;
            if ((ShowsOutpost || ShowsScoutService) && StrategicServiceRect().Contains(point)) return true;
            if (ShowsGarrison) for (int i = 0; i < TownActionCount; i++) if (TownActionRect(i).Contains(point)) return true;
            if (ShowsLoadedMules) for (int i = 0; i < 2; i++) if (LoadedMuleRect(i).Contains(point)) return true;
            if (SelectedHero() >= 0) for (int i = 0; i < ClassicItems.Slots; i++) if (InventorySlot(i).Contains(point)) return true;
            return false;
        }
        private void ClearItemTarget()
        {
            pendingItemHero = pendingItemSlot = pendingItemId = -1; pendingItemTransfer = false;
        }
        private void ResetConquestControls()
        {
            selectedStonehenge = -1; pendingScoutSite = -1; diplomacyOpen = pendingLearn = pendingCapture = pendingExplore = pendingEnter = researchOpen = pendingWrath = false; researchPage=0; diplomacyPlayer = 1; selectedStructure = -1; pendingCatapult = false; ClearItemTarget();
        }
        private bool HandleConquestHud(Mouse mouse, Keyboard keys, Vector2 screen)
        {
            if (!UsesClassicGameplay || mouse == null) return false;
            Vector2 point = BattleLayout.PanelPoint(screen);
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
            if (HandleStructureHud(mouse,point) || HandleInfrastructureHud(mouse, point)) return true;
            if (BlocksStonehenge(point))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    int ritual = StonehengeRitualAt(point);
                    if (ritual >= 0) match.QueueGlobalRitual(0,(GlobalRitual)ritual,selectedStonehenge);
                    else { selection.Clear(); selectedSettlement = selectedStructure = -1; pendingScoutSite = -1; selectedStonehenge = StonehengeAtPoint(point); pendingLearn = pendingEnter = pendingCapture = pendingExplore = pendingCatapult = pendingWrath = false; pendingRitual = null; pendingTactical = TacticalOrderMode.None; pendingTransport = TransportAction.None; ClearItemTarget(); }
                }
                return mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            if ((ShowsOutpost || ShowsScoutService) && StrategicServiceRect().Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (ShowsScoutService && match.CanScoutArea(0,selectedSettlement)) pendingScoutSite = selectedSettlement;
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
            int hero = SelectedHero(); if (hero < 0) return false;
            for (int i = 0; i < ClassicItems.Slots; i++)
            {
                if (!InventorySlot(i).Contains(point)) continue;
                ItemInstance item = match.InventoryAt(0, hero, i);
                if (!item.Empty && mouse.rightButton.wasPressedThisFrame)
                { ClearItemTarget(); match.QueueItemDrop(0, hero, i); }
                else if (!item.Empty && mouse.leftButton.wasPressedThisFrame)
                {
                    ClearItemTarget(); pendingCapture = pendingExplore = pendingWrath = false;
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
        private Rect RuinRect(RuinState ruin) => GroundItemRect(new GroundItem { Position = ruin.Position });
        private int PickGroundItem(Vector2 screen)
        {
            Vector2 p = BattleLayout.PanelPoint(screen);
            for (int i = 0; i < match.GroundItemCount; i++)
            {
                GroundItem ground = match.GroundItemAt(i);
                if (match.CanSeeItem(0, ground) && GroundItemRect(ground).Contains(p)) return ground.Item.Id;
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
                        int recipient = PickUnit(screen, 0, heroOnly: true, preciseOrder: true);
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
                if (site >= 0) { ExpandOrderSelection(); match.QueueGarrisonEntry(0, orderSelection, site); }
                return true;
            }
            if (pendingCapture)
            {
                pendingCapture = false; int site = PickKnownSettlement(screen);
                if (site >= 0) { ExpandOrderSelection(); match.QueueCapture(0, orderSelection, site); }
                return true;
            }
            if (!contextual || pendingExplore) return false;
            if (!IsStrategicView && selection.Count > 0)
            {
                Vector2 cavePoint = BattleLayout.PanelPoint(screen);
                for (int i = 0; i < match.CaveCount; i++)
                    if (match.CanSeeCave(0, i) && GroundItemRect(new GroundItem { Position = match.CaveAt(i).Position }).Contains(cavePoint))
                    { ExpandOrderSelection(); match.QueueCaveTravel(0, orderSelection, i); return true; }
                if (enemy < 0 && match.HasPlayerResearch(0, "Help Sacrifice"))
                {
                    int caster = PickUnit(screen, 0, preciseOrder: true);
                    if (caster >= 0 && match.QueueHelpSacrifice(0, selection, caster)) return true;
                }
            }
            int hero = SelectedHero();
            if (hero >= 0 && !IsStrategicView)
            {
                Vector2 point = BattleLayout.PanelPoint(screen);
                for (int i = 0; i < match.RuinCount; i++)
                    if (match.CanSeeRuin(0, i) && RuinRect(match.RuinAt(i)).Contains(point)) { match.QueueRuinVisit(0, hero, i); return true; }
                int item = PickGroundItem(screen);
                if (item >= 0) { match.QueueItemPickup(0, hero, item); return true; }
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
                if (site >= 0)
                {
                    bool civilians = true;
                    foreach (int id in selection) if (!match.TryGetUnit(id, out UnitState selected) || selected.ClassId != ClassicUnitClass.Peasant) { civilians = false; break; }
                    if (civilians && match.QueueGarrisonEntry(0, selection, site)) return true;
                }
                if (site >= 0 && match.TryGetKnownSettlement(0, site, out SettlementState target, out _) &&
                    (target.Owner < 0 || match.IsHostile(0, target.Owner)))
                { ExpandOrderSelection(); if (match.QueueCapture(0, orderSelection, site)) return true; }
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

        private void DrawConquestHud()
        {
            if (!UsesClassicGameplay) return;
            float s = BattleLayout.Scale;
            if (!IsStrategicView) for (int i = 0; i < match.CaveCount; i++)
            {
                if (!match.CanSeeCave(0, i)) continue;
                Rect rect = GroundItemRect(new GroundItem { Position = match.CaveAt(i).Position });
                if (rect.width <= 0 || IsOverHud(new Vector2(rect.center.x, Screen.height - rect.center.y))) continue;
                battleHud.Box(rect, "Cave");
            }
            if (!IsStrategicView) for (int i = 0; i < match.RuinCount; i++)
            {
                if (!match.CanSeeRuin(0, i)) continue;
                var ruin = match.RuinAt(i); Rect rect = RuinRect(ruin);
                if (rect.width <= 0 || IsOverHud(new Vector2(rect.center.x, Screen.height - rect.center.y))) continue;
                battleHud.Box(rect, ""); battleHud.Label(rect, $"Ruins Lv {ruin.MinimumLevel}" + (ruin.Occupant >= 0 ? " (busy)" : match.Tick < ruin.ReadyTick ? " (rest)" : ""), 10 * s, true);
            }
            if (!IsStrategicView) for (int i = 0; i < match.GroundItemCount; i++)
            {
                GroundItem item = match.GroundItemAt(i);
                if (!match.CanSeeItem(0, item)) continue;
                Rect rect = GroundItemRect(item);
                if (rect.width <= 0 || IsOverHud(new Vector2(rect.center.x, Screen.height - rect.center.y))) continue;
                battleHud.Box(rect, ""); battleHud.Label(rect, ClassicItems.Get(item.Item.Kind).Name, 10 * s, true);
            }
            int hero = SelectedHero();
            if (hero >= 0) for (int i = 0; i < ClassicItems.Slots; i++)
            {
                Rect rect = InventorySlot(i); ItemInstance item = match.InventoryAt(0, hero, i);
                string title = item.Empty ? $"{i + 1}: —" : ClassicItems.Get(item.Kind).Name;
                battleHud.Box(rect, "", false, pendingItemHero == hero && pendingItemSlot == i);
                Texture2D icon = localHud?.Item(item.Kind);
                float left = icon != null ? 32 * s : 2 * s;
                if (icon != null) battleHud.Icon(new Rect(rect.x+2*s,rect.y+2*s,28*s,34*s),icon);
                battleHud.Label(new Rect(rect.x + left, rect.y, rect.width - left - 2 * s, 20 * s), title, 10 * s, true);
                string detail = item.Empty ? "" : item.Remaining > 0 ? $"{item.Remaining}" : ClassicItems.Get(item.Kind).Active ? "Use" : "Passive";
                battleHud.Label(new Rect(rect.x+left, rect.y + 19 * s, rect.width-left-2*s, 16 * s), detail, 10 * s, true);
            }
            if (ShowsGarrison)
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
            if (ShowsLoadedMules) for (int i = 0; i < 2; i++)
            {
                bool enabled = match.CanCreateCargoMule(0,selectedSettlement,i == 1,Match.LargeCargoLoad);
                DrawFidelityCommand(LoadedMuleRect(i),(enabled ? "" : "× ") + (i == 0 ? "Food mule" : "Gold mule") + " 1000 / Shift 250",i == 0 ? "food-mule" : "gold-mule",enabled:enabled);
            }
            if (ShowsOutpost)
            {
                battleHud.Box(GarrisonRect(), $"Exit garrison: {match.GarrisonCount(0,selectedSettlement)}");
                bool roman = match.SettlementAt(selectedSettlement).Kind == SettlementKind.RomanOutpost;
                bool selling = !roman && match.OutpostSellsFood(0, selectedSettlement);
                DrawFidelityCommand(StrategicServiceRect(), roman ? "Interest: +8 / 2s at 2000 gold" : selling ? "Stop selling food" : "Sell food",
                    roman ? null : selling ? "stop-selling-food" : "sell-food");
            }
            if (ShowsScoutService) DrawFidelityCommand(StrategicServiceRect(), "Scout area (200 gold)","scout-area",pendingScoutSite == selectedSettlement,match.CanScoutArea(0,selectedSettlement));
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
                        bool enabled = supported && !match.GlobalRitualActive && count >= needed;
                        string name = ritual == GlobalRitual.WindOfWisdom ? "Wind of Wisdom" : ritual == GlobalRitual.GoldenRain ? "Golden Rain" :
                            ritual == GlobalRitual.DeathWish ? "Death Wish" : ritual == GlobalRitual.TeutonUprising ? "Teuton Uprising" : ritual.ToString();
                        string label = active ? $"{name}: {(match.GlobalRitualRemaining+19)/20}s" :
                            !supported ? $"{name} — unavailable" : $"{(enabled ? "" : "× ")}{name} ({count}/{needed})";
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
