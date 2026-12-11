using Aoc.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aoc.Prototype
{
    public sealed partial class PrototypeView
    {
        private bool diplomacyOpen, pendingCapture, pendingExplore;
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
            return new Rect(layout.Width - 302 * s, layout.Top.yMax + 46 * s, 296 * s, 88 * s);
        }
        private Rect RelationRect(int index)
        {
            Rect panel = DiplomacyRect(); float s = BattleLayout.Scale;
            return new Rect(panel.x + 4 * s + index * (panel.width - 8 * s) / 3, panel.y + 44 * s, (panel.width - 8 * s) / 3 - 2 * s, 36 * s);
        }
        private bool BlocksConquestHud(Vector2 point)
        {
            if (!UsesClassicGameplay) return false;
            if (diplomacyOpen && DiplomacyRect().Contains(point)) return true;
            if (SelectedHero() >= 0) for (int i = 0; i < ClassicItems.Slots; i++) if (InventorySlot(i).Contains(point)) return true;
            return false;
        }
        private void ClearItemTarget()
        {
            pendingItemHero = pendingItemSlot = pendingItemId = -1; pendingItemTransfer = false;
        }
        private void ResetConquestControls()
        {
            diplomacyOpen = pendingCapture = pendingExplore = false; ClearItemTarget();
        }
        private bool HandleConquestHud(Mouse mouse, Keyboard keys, Vector2 screen)
        {
            if (!UsesClassicGameplay || mouse == null) return false;
            Vector2 point = BattleLayout.PanelPoint(screen);
            if (diplomacyOpen && DiplomacyRect().Contains(point))
            {
                if (mouse.leftButton.wasPressedThisFrame) for (int i = 0; i < 3; i++)
                    if (RelationRect(i).Contains(point)) match.QueueDiplomacy(0, 1, (DiplomaticRelation)i);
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
                    ClearItemTarget(); pendingCapture = pendingExplore = false;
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
            if (pendingCapture)
            {
                pendingCapture = false; int site = PickKnownSettlement(screen);
                if (site >= 0) { ExpandOrderSelection(); match.QueueCapture(0, orderSelection, site); }
                return true;
            }
            if (!contextual || pendingExplore) return false;
            int hero = SelectedHero();
            if (hero >= 0 && !IsStrategicView)
            {
                int item = PickGroundItem(screen);
                if (item >= 0) { match.QueueItemPickup(0, hero, item); return true; }
            }
            if (enemy < 0 && selection.Count > 0)
            {
                int site = PickKnownSettlement(screen);
                if (site >= 0 && match.TryGetKnownSettlement(0, site, out SettlementState target, out _) &&
                    (target.Owner < 0 || match.IsHostile(0, target.Owner)))
                { ExpandOrderSelection(); if (match.QueueCapture(0, orderSelection, site)) return true; }
            }
            return false;
        }
        private void DrawConquestHud()
        {
            if (!UsesClassicGameplay) return;
            float s = BattleLayout.Scale;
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
                battleHud.Label(new Rect(rect.x + 2 * s, rect.y, rect.width - 4 * s, 20 * s), title, 10 * s, true);
                string detail = item.Empty ? "" : item.Remaining > 0 ? $"{item.Remaining}" : ClassicItems.Get(item.Kind).Active ? "Use" : "Passive";
                battleHud.Label(new Rect(rect.x, rect.y + 19 * s, rect.width, 16 * s), detail, 10 * s, true);
            }
            if (diplomacyOpen)
            {
                Rect panel = DiplomacyRect(); battleHud.Box(panel, "");
                battleHud.Label(new Rect(panel.x + 4 * s, panel.y + 3 * s, panel.width - 8 * s, 33 * s), "Diplomacy: Rome (F5)", 14 * s, true);
                for (int i = 0; i < 3; i++)
                {
                    Rect rect = RelationRect(i); battleHud.Box(rect, "", false, match.Relation(0, 1) == (DiplomaticRelation)i);
                    battleHud.Label(rect, ((DiplomaticRelation)i).ToString(), 12 * s, true);
                }
            }
        }
    }
}
