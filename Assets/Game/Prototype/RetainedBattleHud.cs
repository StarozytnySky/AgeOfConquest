using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aoc.Prototype
{
    /// <summary>Retained screen-pixel HUD, independent of the legacy IMGUI text renderer.</summary>
    internal sealed class RetainedBattleHud : IDisposable
    {
        private readonly GameObject host;
        private readonly PanelSettings panel;
        private readonly VisualElement root;
        private readonly List<Label> labels = new List<Label>();
        private readonly List<VisualElement> boxes = new List<VisualElement>();
        private readonly List<Image> icons = new List<Image>();
        private int labelIndex, boxIndex, iconIndex;
        private VisualElement moveRing, moveDot, minimapFootprint;
        private readonly Vector2[] minimapPoints = new Vector2[8];
        private int minimapPointCount;
        private Rect minimapFootprintRect;

        /// <summary>Create a dedicated runtime panel below the frontend pause/menu panel.</summary>
        public RetainedBattleHud(Transform parent)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            try
            {
                panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("AocBattleTheme");
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = 1;
                panel.sortingOrder = 50;
                host = new GameObject("Battle HUD (UI Toolkit)");
                host.SetActive(false); host.transform.SetParent(parent,false);
                var document = host.AddComponent<UIDocument>();
                document.panelSettings = panel;
                host.SetActive(true);
                root = document.rootVisualElement;
                root.pickingMode = PickingMode.Ignore;
            }
            catch
            {
                if (host != null) UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(panel);
                throw;
            }
        }

        /// <summary>Start a new retained refresh without recreating controls.</summary>
        public void Begin(bool visible)
        {
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            labelIndex = boxIndex = iconIndex = 0;
            if (moveRing != null) moveRing.style.display = DisplayStyle.None;
            if (moveDot != null) moveDot.style.display = DisplayStyle.None;
            if (minimapFootprint != null) minimapFootprint.style.display = DisplayStyle.None;
        }

        /// <summary>Set a top-left screen rectangle in the panel's constant pixel coordinate space.</summary>
        private static void Place(VisualElement e, Rect rect)
        {
            e.style.position = Position.Absolute;
            e.style.left = rect.x; e.style.top = rect.y;
            e.style.width = Mathf.Max(0,rect.width); e.style.height = Mathf.Max(0,rect.height);
            e.style.display = DisplayStyle.Flex;
        }

        /// <summary>Reuse a label with stable, bounded glyph size and no event interception.</summary>
        public void Label(Rect rect, string text, float fontSize = 13, bool centered = false, bool wrap = false)
        {
            if (labelIndex == labels.Count)
            {
                var item = new Label { pickingMode = PickingMode.Ignore };
                item.style.fontSize = 13;
                item.style.color = new Color(.96f,.94f,.87f);
                item.style.unityTextAlign = TextAnchor.MiddleLeft;
                item.style.whiteSpace = WhiteSpace.NoWrap;
                item.style.overflow = Overflow.Hidden;
                item.style.paddingLeft = 2; item.style.paddingRight = 2;
                labels.Add(item); root.Add(item);
            }
            Label label = labels[labelIndex++];
            Place(label,rect);
            label.style.fontSize = fontSize;
            label.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            label.style.unityTextAlign = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            if (label.text != text) label.text = text;
            label.BringToFront();
        }

        /// <summary>Display a shared original command icon without creating a scene object.</summary>
        public void Icon(Rect rect, Texture2D texture, bool stretch = false) =>
            DrawImage(rect,texture,new Rect(0,0,1,1),stretch,Color.white);

        /// <summary>Preserve the source pixel width on ordinary displays; extend by stretching only beyond
        /// the authored strip width. The geometry is shared with the existing HUD hit targets.</summary>
        public void NativeStrip(Rect rect, Texture2D texture, float scale)
        {
            if (texture == null) return;
            DrawImage(rect,texture,NativeStripUv(rect.width,texture.width,scale),true,Color.white);
        }

        /// <summary>Keep the left-aligned authored strip instead of compressing 1600 pixels into 1024.</summary>
        internal static Rect NativeStripUv(float width, int sourceWidth, float scale) =>
            new Rect(0,0,Mathf.Clamp01(width/Mathf.Max(.001f,sourceWidth*scale)),1);

        /// <summary>Draw a source font title only if the entire ASCII text fits; otherwise retain Unicode fallback.</summary>
        internal bool BitmapLabel(Rect rect, string text, float fontSize, Texture2D texture, LocalClassicHudPack.FontMetrics metrics)
        {
            if (texture == null || metrics == null || !metrics.TryMeasure(text,out int width)) return false;
            float scale = Mathf.Min(fontSize,rect.height)/metrics.cellHeight;
            if (scale <= 0 || width*scale > rect.width-4) return false;
            float x = rect.x+2, y = rect.center.y-metrics.cellHeight*scale/2;
            Color tint = new Color(.96f,.94f,.87f);
            foreach (char c in text)
            {
                if (c != ' ') DrawImage(new Rect(x,y,metrics.cellWidth*scale,metrics.cellHeight*scale),
                    texture,metrics.Uv(c,texture),true,tint);
                x += metrics.advances[c]*scale;
            }
            return true;
        }

        /// <summary>Reuse an image with explicit UVs and tint; normal icons reset both after glyph use.</summary>
        private void DrawImage(Rect rect, Texture2D texture, Rect uv, bool stretch, Color tint)
        {
            if (texture == null) return;
            if (iconIndex == icons.Count)
            {
                var item = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
                icons.Add(item); root.Add(item);
            }
            var icon = icons[iconIndex++];
            Place(icon, rect);
            if (icon.image != texture) icon.image = texture;
            icon.uv = uv; icon.tintColor = tint;
            icon.scaleMode = stretch ? ScaleMode.StretchToFill : ScaleMode.ScaleToFit;
            icon.BringToFront();
        }

        /// <summary>Draw a dark panel or an outline for drag selection; labels remain above panels.</summary>
        public void Box(Rect rect, string text, bool outline = false, bool active = false)
        {
            if (boxIndex == boxes.Count)
            {
                var item = new VisualElement { pickingMode = PickingMode.Ignore };
                item.style.borderTopWidth = item.style.borderBottomWidth = item.style.borderLeftWidth = item.style.borderRightWidth = 1;
                boxes.Add(item); root.Add(item);
            }
            var box = boxes[boxIndex++];
            Place(box,rect);
            box.style.backgroundColor = outline ? new Color(.3f,.85f,.25f,.08f) : active ? new Color(.32f,.25f,.12f,.97f) : new Color(.075f,.09f,.065f,.94f);
            Color edge = outline ? new Color(.45f,1,.35f,.85f) : new Color(.55f,.49f,.31f,.8f);
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderLeftColor = box.style.borderRightColor = edge;
            box.BringToFront();
            if (!string.IsNullOrEmpty(text)) Label(new Rect(rect.x+5,rect.y+2,Mathf.Max(0,rect.width-10),Mathf.Min(24,rect.height)),text);
        }

        /// <summary>Draw the true clipped camera polygon over the minimap without intercepting input.</summary>
        public void MinimapFootprint(Rect image, Vector2[] points, int count)
        {
            if (count < 3 || count > minimapPoints.Length) return;
            if (minimapFootprint == null)
            {
                minimapFootprint = new VisualElement { pickingMode = PickingMode.Ignore };
                minimapFootprint.style.overflow = Overflow.Hidden;
                minimapFootprint.generateVisualContent += DrawMinimapFootprint;
                root.Add(minimapFootprint);
            }
            bool changed = count != minimapPointCount || minimapFootprintRect != image;
            minimapFootprintRect = image;
            for (int i = 0; i < count; i++)
            {
                changed |= minimapPoints[i].x != points[i].x || minimapPoints[i].y != points[i].y;
                minimapPoints[i] = points[i];
            }
            minimapPointCount = count;
            Place(minimapFootprint, image);
            if (changed) minimapFootprint.MarkDirtyRepaint();
            minimapFootprint.BringToFront();
        }

        /// <summary>Rebuild the retained minimap overlay from normalized coordinates when its geometry changes.</summary>
        private void DrawMinimapFootprint(MeshGenerationContext context)
        {
            Rect bounds = minimapFootprint.contentRect;
            if (minimapPointCount < 3 || bounds.width <= 0 || bounds.height <= 0) return;
            var painter = context.painter2D;
            painter.lineWidth = 1f;
            painter.strokeColor = new Color(.45f, 1f, .35f, .85f);
            painter.fillColor = new Color(.3f, .85f, .25f, .08f);
            painter.BeginPath();
            for (int i = 0; i < minimapPointCount; i++)
            {
                Vector2 p = new Vector2(bounds.x + minimapPoints[i].x * bounds.width,
                    bounds.y + minimapPoints[i].y * bounds.height);
                if (i == 0) painter.MoveTo(p); else painter.LineTo(p);
            }
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }

        /// <summary>Display one noninteractive expanding ground-click pulse using two retained elements.</summary>
        public void MovePulse(Rect rect, bool accepted, float alpha)
        {
            if (moveRing == null)
            {
                moveRing = new VisualElement { pickingMode = PickingMode.Ignore };
                moveDot = new VisualElement { pickingMode = PickingMode.Ignore };
                moveRing.style.borderTopWidth = moveRing.style.borderBottomWidth =
                    moveRing.style.borderLeftWidth = moveRing.style.borderRightWidth = 2;
                root.Add(moveRing); root.Add(moveDot);
            }
            Color color = accepted ? new Color(.55f, 1f, .32f) : new Color(1f, .3f, .23f);
            color.a = Mathf.Clamp01(alpha);
            Place(moveRing, rect);
            float radius = rect.width * .5f;
            moveRing.style.borderTopLeftRadius = moveRing.style.borderTopRightRadius =
                moveRing.style.borderBottomLeftRadius = moveRing.style.borderBottomRightRadius = radius;
            moveRing.style.borderTopColor = moveRing.style.borderBottomColor =
                moveRing.style.borderLeftColor = moveRing.style.borderRightColor = color;
            Place(moveDot, new Rect(rect.center.x - 2, rect.center.y - 2, 4, 4));
            moveDot.style.backgroundColor = color;
            moveRing.BringToFront(); moveDot.BringToFront();
        }

        /// <summary>Draw a clamped, noninteractive health indicator with pooled rectangles.</summary>
        public void HealthBar(Rect rect, float fraction)
        {
            Box(rect, "");
            float width = Mathf.Max(0, rect.width - 2);
            if (fraction <= 0 || width <= 0) return;
            Box(new Rect(rect.x + 1, rect.y + 1, width * Mathf.Clamp01(fraction), Mathf.Max(0, rect.height - 2)), "", false, true);
            boxes[boxIndex-1].style.backgroundColor = new Color(.22f,.64f,.18f,1);
        }

        /// <summary>Hide surplus pooled elements when fog or visibility removes labels.</summary>
        public void End()
        {
            for (int i=labelIndex;i<labels.Count;i++) labels[i].style.display=DisplayStyle.None;
            for (int i=boxIndex;i<boxes.Count;i++) boxes[i].style.display=DisplayStyle.None;
            for (int i=iconIndex;i<icons.Count;i++) icons[i].style.display=DisplayStyle.None;
        }

        /// <summary>Destroy only the runtime HUD resources.</summary>
        public void Dispose()
        {
            if (host != null)
            {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
            }
            if (panel != null) UnityEngine.Object.Destroy(panel);
        }
    }
}
