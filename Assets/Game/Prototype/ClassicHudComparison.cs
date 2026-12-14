using UnityEngine;
using UnityEngine.InputSystem;

namespace Aoc.Prototype
{
    /// <summary>Mouse input for read-only IMGUI galleries; runtime interaction uses the new Input System.</summary>
    internal static class ClassicComparisonInput
    {
        internal static bool TryClick(out Vector2 point)
        {
            point = default;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasReleasedThisFrame) return false;
            var screen = mouse.position.ReadValue();
            point = new Vector2(screen.x,Screen.height-screen.y);
            return true;
        }

        /// <summary>Map the drawn selection grid to its visible row and column, ignoring empty last-row cells.</summary>
        internal static int GridHit(Rect rect, Vector2 point, int count, int columns, int current)
        {
            if (count < 1 || columns < 1 || rect.width <= 0 || rect.height <= 0 || !rect.Contains(point)) return current;
            int rows = (count + columns - 1) / columns;
            int column = Mathf.FloorToInt((point.x-rect.xMin)*columns/rect.width);
            int row = Mathf.FloorToInt((point.y-rect.yMin)*rows/rect.height);
            int index = row*columns+column;
            return column >= 0 && column < columns && row >= 0 && row < rows && index < count ? index : current;
        }
    }

    /// <summary>Inspect both original HUD skins and selected command states without a running match.</summary>
    public sealed class ClassicHudComparison : MonoBehaviour
    {
        private LocalClassicHudPack pack;
        private int nation, command, font;
        private readonly string[] fonts = { "lucida14", "mssans12", "mssans12b", "mssans14", "mssans14b",
            "renfrew14", "renfrew14b", "renfrew16", "renfrew16b", "renfrew18", "renfrew18b" };
        private readonly string[] nations = { "Gaul", "Rome" };
        private readonly string[] commands = { "move","attack","patrol","stand-ground","heal","mass-healing",
            "mist","possess","sacrifice","open-gate","close-gate","capture","repair","load-food","load-gold" };

        /// <summary>Load the same validated local files used by the battle HUD.</summary>
        private void Start() => pack = LocalClassicHudPack.TryLoad();

        /// <summary>Handle gallery controls without relying on runtime IMGUI input events.</summary>
        private void Update()
        {
            if (pack == null || !ClassicComparisonInput.TryClick(out var point)) return;
            var layout = new ClassicBattleLayout(Screen.width,Screen.height,true,nation == 1);
            float s = layout.Scale, w = Mathf.Min(Screen.width-24,540*s), y = layout.Top.yMax+12*s;
            nation = ClassicComparisonInput.GridHit(new Rect(12,y,w,24*s),point,nations.Length,2,nation);
            command = ClassicComparisonInput.GridHit(new Rect(12,y+30*s,w,100*s),point,commands.Length,3,command);
            float fontY = y+310*s;
            if (fontY+70*s < layout.Bottom.yMin && new Rect(12,fontY,w,24*s).Contains(point)) font=(font+1)%fonts.Length;
        }

        /// <summary>Draw a local-only comparison with all three original command states.</summary>
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (pack == null)
            {
                GUI.Label(new Rect(12,12,Screen.width-24,60),
                    "Export LocalClassicArt/hud using tools/prepare-ck-hud.py. No original HUD is embedded.");
                return;
            }
            var layout = new ClassicBattleLayout(Screen.width,Screen.height,true,nation == 1);
            float s = layout.Scale;
            string key = nation == 0 ? "gaul" : "rome";
            Draw(layout.Top,pack.Get(key+"-top"),ScaleMode.StretchToFill);
            Draw(layout.Bottom,pack.Get(key+"-bottom"),ScaleMode.StretchToFill);
            Draw(layout.Portrait,pack.Get(key+"-frame"),ScaleMode.StretchToFill);
            Draw(layout.PortraitImage,pack.Get(nation == 0 ? "portrait-gswordsman" : "portrait-rhastatus"));
            GUI.Label(layout.Info,"Original skin | layout preview (no live simulation)");
            for (int i=0;i<ClassicBattleLayout.CommandCount;i++)
            {
                var slot=layout.CommandRect(i);
                GUI.Box(slot,GUIContent.none);
                if (i==6) Draw(slot,pack.Get(key+"-map-0"));
            }
            float w = Mathf.Min(Screen.width-24,540*s), y = layout.Top.yMax+12*s;
            GUI.SelectionGrid(new Rect(12,y,w,24*s),nation,nations,2);
            GUI.SelectionGrid(new Rect(12,y+30*s,w,100*s),command,commands,3);
            float size = 51*s;
            string[] labels = { "Normal","Highlighted","Disabled" };
            for (int state=0;state<3;state++)
            {
                float x=12+state*(size+55*s);
                GUI.Label(new Rect(x,y+140*s,size+50*s,22*s),labels[state]);
                Draw(new Rect(x,y+162*s,size,size),pack.Command(key,commands[command],state));
            }
            float cursorY = y + 230*s;
            if (cursorY + 68*s < layout.Bottom.yMin)
            {
                GUI.Label(new Rect(12,cursorY,w,22*s), "Standalone source cursors (IDC mapping unverified)");
                Draw(new Rect(12,cursorY+24*s,32*s,32*s),pack.Get("cursor-arow"));
                Draw(new Rect(58*s,cursorY+24*s,32*s,32*s),pack.Get("cursor-sward"));
                Draw(new Rect(112*s,cursorY+24*s,34*s,38*s),pack.Get(key+"-item-frame"));
                Draw(new Rect(154*s,cursorY+24*s,34*s,38*s),pack.Get(key+"-item-glow"));
            }
            float fontY = cursorY+80*s;
            if (fontY+70*s < layout.Bottom.yMin)
            {
                GUI.Button(new Rect(12,fontY,w,24*s),"AAF sample: "+fonts[font]+" (click to cycle)");
                var texture = pack.Get("font-"+fonts[font]);
                var metrics = pack.Font("font-"+fonts[font]);
                if (texture != null && metrics != null)
                {
                    float x=12, scale=1.5f*s;
                    foreach (char c in "Celtic Kings 0123456789")
                    {
                        if (x+metrics.cellWidth*scale > w) break;
                        GUI.DrawTextureWithTexCoords(new Rect(x,fontY+30*s,metrics.cellWidth*scale,metrics.cellHeight*scale),texture,metrics.Uv(c,texture),true);
                        x+=metrics.advances[c]*scale;
                    }
                }
            }
        }

        /// <summary>Draw only an available local texture.</summary>
        private static void Draw(Rect rect, Texture2D texture, ScaleMode mode=ScaleMode.ScaleToFit)
        {
            if (texture != null) GUI.DrawTexture(rect,texture,mode,true);
        }

        /// <summary>Release comparison textures when leaving play mode.</summary>
        private void OnDestroy() => pack?.Dispose();
    }
}
