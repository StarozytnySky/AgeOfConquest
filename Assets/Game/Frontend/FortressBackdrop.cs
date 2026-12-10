using UnityEngine;
using UnityEngine.UIElements;

namespace Aoc.Frontend
{
    /// <summary>Original, lightweight landscape illustration for the development menu.</summary>
    internal sealed class FortressBackdrop : VisualElement
    {
        /// <summary>Register the retained drawing callback once; the mesh is rebuilt only on visual changes.</summary>
        public FortressBackdrop()
        {
            AddToClassList("art");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Draw a stylized fortified settlement and distant hills without external assets.</summary>
        private void Draw(MeshGenerationContext context)
        {
            Rect bounds = contentRect;
            if (bounds.width <= 0 || bounds.height <= 0) return;
            var painter = context.painter2D;
            Polygon(painter, bounds, new Color32(68, 80, 68, 255), 0,.49f, .14f,.22f, .28f,.42f, .48f,.13f, .72f,.45f, .87f,.21f, 1,.4f, 1,1, 0,1);
            Polygon(painter, bounds, new Color32(38, 58, 52, 255), 0,.64f, .19f,.43f, .37f,.59f, .63f,.39f, .83f,.57f, 1,.49f, 1,1, 0,1);
            Polygon(painter, bounds, new Color32(24, 39, 38, 255), 0,.83f, .27f,.73f, .52f,.78f, .79f,.65f, 1,.81f, 1,1, 0,1);
            var stone = new Color32(155, 134, 91, 255);
            var shade = new Color32(87, 83, 61, 255);
            var roof = new Color32(190, 155, 91, 255);
            Polygon(painter, bounds, shade, .20f,.75f, .42f,.52f, .80f,.58f, .60f,.84f);
            Polygon(painter, bounds, stone, .20f,.63f, .60f,.70f, .60f,.84f, .20f,.75f);
            Polygon(painter, bounds, shade, .60f,.70f, .80f,.49f, .80f,.58f, .60f,.84f);
            Polygon(painter, bounds, roof, .20f,.63f, .42f,.43f, .80f,.49f, .60f,.70f);
            Tower(painter, bounds, .20f,.66f, stone, shade, roof);
            Tower(painter, bounds, .41f,.47f, stone, shade, roof);
            Tower(painter, bounds, .59f,.73f, stone, shade, roof);
            Tower(painter, bounds, .77f,.53f, stone, shade, roof);
            Tower(painter, bounds, .46f,.58f, stone, shade, roof);
        }

        /// <summary>Draw three shaded faces of a simple fortified tower.</summary>
        private static void Tower(Painter2D painter, Rect r, float x, float y, Color front, Color side, Color top)
        {
            const float w = .07f, d = .045f, h = .18f;
            Polygon(painter, r, front, x,y-h, x+w,y-h+.025f, x+w,y+.025f, x,y);
            Polygon(painter, r, side, x+w,y-h+.025f, x+w+d,y-h-.015f, x+w+d,y-.015f, x+w,y+.025f);
            Polygon(painter, r, top, x,y-h, x+d,y-h-.04f, x+w+d,y-h-.015f, x+w,y-h+.025f);
        }

        /// <summary>Fill a closed polygon whose coordinates are normalized to the element.</summary>
        private static void Polygon(Painter2D painter, Rect r, Color color, params float[] xy)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(r.x + xy[0] * r.width, r.y + xy[1] * r.height));
            for (int i = 2; i < xy.Length; i += 2)
                painter.LineTo(new Vector2(r.x + xy[i] * r.width, r.y + xy[i + 1] * r.height));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
