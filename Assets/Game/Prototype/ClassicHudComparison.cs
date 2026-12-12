using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Inspect both original HUD skins and selected command states without a running match.</summary>
    public sealed class ClassicHudComparison : MonoBehaviour
    {
        private LocalClassicHudPack pack;
        private int nation, command;
        private readonly string[] nations = { "Gaul", "Rome" };
        private readonly string[] commands = { "move","attack","patrol","stand-ground","heal","mass-healing",
            "mist","possess","sacrifice","open-gate","close-gate","capture","repair","load-food","load-gold" };

        /// <summary>Load the same validated local files used by the battle HUD.</summary>
        private void Start() => pack = LocalClassicHudPack.TryLoad();

        /// <summary>Draw a local-only comparison with all three original command states.</summary>
        private void OnGUI()
        {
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
            nation = GUI.SelectionGrid(new Rect(12,y,w,24*s),nation,nations,2);
            command = GUI.SelectionGrid(new Rect(12,y+30*s,w,100*s),command,commands,3);
            float size = 51*s;
            string[] labels = { "Normal","Highlighted","Disabled" };
            for (int state=0;state<3;state++)
            {
                float x=12+state*(size+55*s);
                GUI.Label(new Rect(x,y+140*s,size+50*s,22*s),labels[state]);
                Draw(new Rect(x,y+162*s,size,size),pack.Command(key,commands[command],state));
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
