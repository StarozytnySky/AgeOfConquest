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
        private VisualElement worldOverlay;
        private Rect worldOverlayRect;
        private readonly List<(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color)> worldQuads =
            new List<(Vector2,Vector2,Vector2,Vector2,Color32)>();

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
            worldQuads.Clear();
            if (worldOverlay != null) worldOverlay.style.display = DisplayStyle.None;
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

        /// <summary>Fit an atlas crop without distorting its aspect ratio or sampling adjacent entries.</summary>
        public void AtlasIcon(Rect area,Texture2D texture,Rect uv,float aspect)
        {
            if (texture==null || aspect<=0) return;
            float width=Mathf.Min(area.width,area.height*aspect),height=width/aspect;
            DrawImage(new Rect(area.center.x-width*.5f,area.center.y-height*.5f,width,height),texture,uv,true,Color.white);
        }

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
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius =
                box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 0;
            box.style.backgroundColor = outline ? new Color(.3f,.85f,.25f,.08f) : active ? new Color(.32f,.25f,.12f,.97f) : new Color(.075f,.09f,.065f,.94f);
            Color edge = outline ? new Color(.45f,1,.35f,.85f) : new Color(.55f,.49f,.31f,.8f);
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderLeftColor = box.style.borderRightColor = edge;
            box.BringToFront();
            if (!string.IsNullOrEmpty(text)) Label(new Rect(rect.x+5,rect.y+2,Mathf.Max(0,rect.width-10),Mathf.Min(24,rect.height)),text);
        }

        // A shared outline pair per source crop. Owner changes only retint the inner layer.
        private readonly Dictionary<(Texture2D atlas,Rect uv),(Texture2D outer,Texture2D inner)> overviewMasks =
            new Dictionary<(Texture2D,Rect),(Texture2D,Texture2D)>();
        private const int Stamp = 64, Inset = 6;

        /// <summary>Rasterize the atlas alpha at a fixed resolution, with a transparent gutter.</summary>
        internal static int[] OverviewDistances(ClassicBuildingHitMask mask,Rect uv,float aspect)
        {
            var field = new int[Stamp * Stamp];
            Array.Fill(field, 255);
            float width = (Stamp-2*Inset)*Mathf.Min(1f,aspect);
            float height = width/aspect;
            var frame = new Vector4(uv.x,uv.y,uv.width,uv.height);
            for (int y=Inset;y<Stamp-Inset;y++)
                for (int x=Inset;x<Stamp-Inset;x++)
                {
                    float u=(x+.5f-Stamp*.5f)/width+.5f, v=(y+.5f-Stamp*.5f)/height+.5f;
                    if (u>=0 && u<1 && v>=0 && v<1 && mask.Contains(frame,new Vector2(u,v)))
                        field[y*Stamp+x]=0;
                }
            // Two chamfer passes approximate Euclidean distance in thirds of a pixel.
            for (int direction=1;direction>=-1;direction-=2)
                for (int k=Stamp+1;k<field.Length-Stamp-1;k++)
                {
                    int i=direction>0?k:field.Length-1-k;
                    if (i%Stamp==0 || i%Stamp==Stamp-1) continue;
                    int row=i-Stamp*direction;
                    int axial=Math.Min(field[i-direction],field[row])+3;
                    int diagonal=Math.Min(field[row-1],field[row+1])+4;
                    field[i]=Math.Min(field[i],Math.Min(axial,diagonal));
                }
            return field;
        }

        private static Texture2D OverviewLayer(int[] field,int reach)
        {
            var pixels=new Color32[field.Length];
            for (int i=0;i<field.Length;i++)
                pixels[i]=new Color32(255,255,255,(byte)Mathf.Clamp((reach-field[i])*85,0,255));
            var texture=new Texture2D(Stamp,Stamp,TextureFormat.RGBA32,false)
                { name="Overview silhouette",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        /// <summary>Draw the same cropped building with a dark keyline and a team-colored rim.</summary>
        internal void OverviewIcon(Rect rect,Texture2D atlas,Rect uv,float aspect,ClassicBuildingHitMask mask,
            Color owner,bool selected,bool current=true)
        {
            if (atlas==null || aspect<=0) return;
            if (mask==null)
            {
                StrategicMarker(rect,owner,null,selected,true);
                AtlasIcon(rect,atlas,uv,aspect);
                return;
            }
            if (!overviewMasks.TryGetValue((atlas,uv),out var layers))
            {
                int[] distance=OverviewDistances(mask,uv,aspect);
                layers=(OverviewLayer(distance,17),OverviewLayer(distance,10));
                overviewMasks.Add((atlas,uv),layers);
            }
            var full=new Rect(0,0,1,1);
            DrawImage(rect,layers.outer,full,true,selected ? Color.white : new Color(.035f,.028f,.018f));
            DrawImage(rect,layers.inner,full,true,owner);
            float size=rect.width*(Stamp-2*Inset)/Stamp;
            float w=size*Mathf.Min(1f,aspect),h=w/aspect;
            DrawImage(new Rect(rect.center.x-w*.5f,rect.center.y-h*.5f,w,h),atlas,uv,true,
                current ? Color.white : new Color(.65f,.65f,.65f));
        }

        /// <summary>Draw a distinct compact settlement marker without using the tactical hit proxy.</summary>
        public void StrategicMarker(Rect rect, Color color, Texture2D portrait, bool selected, bool transparent = false)
        {
            Box(rect,"");
            var box = boxes[boxIndex-1];
            box.style.backgroundColor = transparent ? Color.clear : new Color(.08f,.1f,.07f,.8f);
            box.style.borderTopColor = box.style.borderBottomColor =
                box.style.borderLeftColor = box.style.borderRightColor = selected ? Color.white : color;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius =
                box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = rect.width*.5f;
            if (portrait != null)
                Icon(new Rect(rect.x+2,rect.y+2,Mathf.Max(1,rect.width-4),Mathf.Max(1,rect.height-4)),portrait);
        }

        /// <summary>Submit a colored world rectangle into one batched, clipped overlay.</summary>
        public void WorldRect(Rect rect,Color color)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            worldQuads.Add((new Vector2(rect.xMin,rect.yMin),new Vector2(rect.xMax,rect.yMin),
                new Vector2(rect.xMax,rect.yMax),new Vector2(rect.xMin,rect.yMax),color));
        }

        /// <summary>Submit a screen-space segment, avoiding a retained UI object for each route or health bar.</summary>
        public void WorldLine(Vector2 a,Vector2 b,float width,Color color)
        {
            Vector2 direction = b-a;
            if (direction.sqrMagnitude < .01f || width <= 0) return;
            Vector2 normal = new Vector2(-direction.y,direction.x).normalized*(width*.5f);
            worldQuads.Add((a-normal,b-normal,b+normal,a+normal,color));
        }

        /// <summary>Render the submitted geometry behind HUD labels and clip it to the playable area.</summary>
        public void FlushWorldOverlay(Rect area)
        {
            if (worldQuads.Count == 0) return;
            if (worldOverlay == null)
            {
                worldOverlay = new VisualElement { pickingMode = PickingMode.Ignore };
                worldOverlay.style.overflow = Overflow.Hidden;
                worldOverlay.generateVisualContent += DrawWorldOverlay;
                root.Add(worldOverlay);
            }
            worldOverlayRect = area;
            Place(worldOverlay,area);
            worldOverlay.SendToBack();
            worldOverlay.MarkDirtyRepaint();
        }

        /// <summary>Split the geometry into 16-bit-safe batches and keep all per-frame storage reusable.</summary>
        private void DrawWorldOverlay(MeshGenerationContext context)
        {
            const int batchSize = 4096;
            for (int first = 0; first < worldQuads.Count; first += batchSize)
            {
                int count = Mathf.Min(batchSize,worldQuads.Count-first);
                var mesh = context.Allocate(count*4,count*6);
                for (int i=0;i<count;i++)
                {
                    var q = worldQuads[first+i];
                    Write(q.a,q.color); Write(q.b,q.color); Write(q.c,q.color); Write(q.d,q.color);
                    ushort v=(ushort)(i*4);
                    mesh.SetNextIndex(v); mesh.SetNextIndex((ushort)(v+1)); mesh.SetNextIndex((ushort)(v+2));
                    mesh.SetNextIndex(v); mesh.SetNextIndex((ushort)(v+2)); mesh.SetNextIndex((ushort)(v+3));
                }
                void Write(Vector2 point,Color32 color)
                {
                    point -= worldOverlayRect.position;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(point.x,point.y,Vertex.nearZ), tint = color });
                }
            }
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

        /// <summary>Draw a brief red attack or yellow attachment target outline.</summary>
        public void TargetPulse(Rect rect,bool hostile,float progress)
        {
            Color c=hostile?new Color(1f,.2f,.15f):new Color(1f,.88f,.25f);
            c.a=(1f-progress)*(.45f+.55f*Mathf.Abs(Mathf.Cos(progress*3f*Mathf.PI)));
            DrawPulse(rect,c,false);
        }

        /// <summary>Display one noninteractive expanding ground-click pulse using two retained elements.</summary>
        public void MovePulse(Rect rect, bool accepted, float alpha)
        {
            Color color = accepted ? new Color(.55f,1f,.32f) : new Color(1f,.3f,.23f);
            color.a=Mathf.Clamp01(alpha);
            DrawPulse(rect,color,true);
        }

        private void DrawPulse(Rect rect,Color color,bool ground)
        {
            if (moveRing == null)
            {
                moveRing = new VisualElement { pickingMode = PickingMode.Ignore };
                moveDot = new VisualElement { pickingMode = PickingMode.Ignore };
                moveRing.style.borderTopWidth = moveRing.style.borderBottomWidth =
                    moveRing.style.borderLeftWidth = moveRing.style.borderRightWidth = 2;
                root.Add(moveRing); root.Add(moveDot);
            }
            Place(moveRing, rect);
            float radius = ground ? rect.width*.5f : 2f;
            moveRing.style.borderTopLeftRadius = moveRing.style.borderTopRightRadius =
                moveRing.style.borderBottomLeftRadius = moveRing.style.borderBottomRightRadius = radius;
            moveRing.style.borderTopColor = moveRing.style.borderBottomColor =
                moveRing.style.borderLeftColor = moveRing.style.borderRightColor = color;
            moveRing.BringToFront();
            if (ground)
            {
                Place(moveDot,new Rect(rect.center.x-2,rect.center.y-2,4,4));
                moveDot.style.backgroundColor=color; moveDot.BringToFront();
            }
            else moveDot.style.display=DisplayStyle.None;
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
            foreach (var pair in overviewMasks.Values)
            {
                UnityEngine.Object.Destroy(pair.outer);
                UnityEngine.Object.Destroy(pair.inner);
            }
            overviewMasks.Clear();
            if (host != null)
            {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
            }
            if (panel != null) UnityEngine.Object.Destroy(panel);
        }
    }
}
