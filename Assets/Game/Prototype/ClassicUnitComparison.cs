using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Inspect original unit clips, all directions and crop origins using the gameplay loader.</summary>
    public sealed class ClassicUnitComparison : MonoBehaviour
    {
        private LocalClassicUnitPack pack;
        private LocalClassicShadowPack shadows;
        private int selectedClass, selectedPose;
        private readonly string[] classes = new[] {
            "GSwordsman", "GArcher", "GAxeman", "GSpearman", "GHorseman", "GWFighter",
            "GVikingLord", "GDruid", "RHastatus", "RArcher", "RGladiator", "RPrinciple",
            "RScout", "RPraetorian", "RLiberatus", "RPriest", "HeroGaul", "HeroRoman",
            "TeutonArcher", "TeutonMetal", "Trader (Mule)", "Arrow1", "Arrow2", "Arrow3", "FireArrow",
            "Heal effect", "Teach effect", "Siege explosion", "Damage1", "Damage2", "Lightning", "Lightning2",
            "Siege fire", "Siege smoke", "Chimney smoke", "Fire0", "Fire1", "Fire2", "Water steps",
            "Death magic", "Death magic2", "Lightning3", "Smoke1", "Smoke2", "Smoke3", "Fog1", "Fog2",
            "Druid ritual", "Priest ritual", "Viking taunt", "Crow idle 2", "Crow takeoff", "Crow landing",
            "Crow to landing", "Crow to takeoff", "Eagle turn L", "Eagle turn R", "Leather bag", "Mist sequence", "Catapult destroy (preview)", "Catapult", "Catapult turn L", "Catapult turn R",
            "GHero02", "GHero03", "GHeroWoman", "NHero01", "NHero02", "RHero08", "RHero09", "RHero10", "RHero11", "Keltill", "Larax"
        };

        /// <summary>Map the final gallery entries to their appended local atlas slots.</summary>
        internal const int MistSequenceChoice = 58;
        internal const int CatapultDestroyChoice = 59, CatapultChoice = 60;
        internal const int CatapultTurnLeftChoice = 61, CatapultTurnRightChoice = 62, HeroVariantChoice = 63;
        internal static int GalleryClassIndex(int choice) => choice >= HeroVariantChoice ?
            LocalClassicUnitPack.HeroVariantStart+choice-HeroVariantChoice :
            choice == CatapultTurnLeftChoice || choice == CatapultTurnRightChoice ? LocalClassicUnitPack.CatapultTurnIndex :
            choice == CatapultChoice ? LocalClassicUnitPack.CatapultIndex :
            choice == CatapultDestroyChoice ? LocalClassicUnitPack.CatapultDestroyIndex :
            choice == MistSequenceChoice ? LocalClassicUnitPack.FogIntroIndex :
            choice < LocalClassicUnitPack.BaseClassCount
            ? choice : choice < 25 ? LocalClassicUnitPack.TeutonArcherIndex + choice - LocalClassicUnitPack.BaseClassCount
            : choice < 47 ? LocalClassicUnitPack.WorldEffectStart + choice - 25 : LocalClassicUnitPack.SpecialClipStart + choice - 47;
        private float startTime;
        private bool paused;
        private int tick;

        /// <summary>Initialize the local-only loader and preview clock.</summary>
        private void Start()
        {
            ReloadPack();
            startTime = Time.unscaledTime;
        }

        /// <summary>Release cached clips when browsing large, mutually exclusive hero sets.</summary>
        private void ReloadPack()
        {
            shadows?.Dispose(); pack?.Dispose();
            shadows = null; pack = null;
            Shader shader = Resources.Load<Shader>("AocClassicSprite");
            if (shader != null && shader.isSupported)
            { pack = new LocalClassicUnitPack(shader); shadows = new LocalClassicShadowPack(shader); }
        }

        /// <summary>Update the preview tick without touching any match state.</summary>
        private void Update()
        {
            if (!paused) tick = Mathf.Max(0, Mathf.FloorToInt((Time.unscaledTime - startTime) * Match.TicksPerSecond));
            if (!ClassicComparisonInput.TryClick(out var point)) return;
            float gridHeight = ((classes.Length+8)/9)*26f, poseY = 38+gridHeight;
            int nextClass = ClassicComparisonInput.GridHit(new Rect(12,34,Mathf.Max(1,Screen.width-24),gridHeight),
                point,classes.Length,9,selectedClass);
            int nextPose = ClassicComparisonInput.GridHit(new Rect(12,poseY,Mathf.Max(1,Screen.width-260),26),
                point,LocalClassicUnitPack.Poses.Length,4,selectedPose);
            if (nextClass != selectedClass || nextPose != selectedPose)
            {
                if (nextClass != selectedClass && (nextClass >= HeroVariantChoice || selectedClass >= HeroVariantChoice)) ReloadPack();
                selectedClass=nextClass; selectedPose=nextPose; Restart();
            }
            else if (new Rect(Screen.width-232,poseY,100,26).Contains(point)) Restart();
            else if (new Rect(Screen.width-124,poseY,112,26).Contains(point))
            {
                paused=!paused;
                if (!paused) startTime=Time.unscaledTime-tick/(float)Match.TicksPerSecond;
            }
        }

        /// <summary>Reset the clock when selecting a different clip or replaying a one-shot animation.</summary>
        private void Restart()
        {
            tick = 0; startTime = Time.unscaledTime;
        }

        /// <summary>Display the same class, frame durations and direction columns as the gameplay renderer.</summary>
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Label(new Rect(12, 8, Screen.width - 24, 22), "CK unit comparison | local source bodies | yellow crosses = XML origins");
            float gridHeight = ((classes.Length+8)/9)*26f;
            float poseY = 38+gridHeight;
            float bodyY = poseY+56;
            GUI.SelectionGrid(new Rect(12,34,Mathf.Max(1,Screen.width-24),gridHeight),selectedClass,classes,9);
            GUI.SelectionGrid(new Rect(12,poseY,Mathf.Max(1,Screen.width-260),26),selectedPose,LocalClassicUnitPack.Poses,4);
            GUI.Button(new Rect(Screen.width-232,poseY,100,26),"Restart");
            GUI.Button(new Rect(Screen.width-124,poseY,112,26),paused ? "Resume" : "Pause");
            int classIndex = GalleryClassIndex(selectedClass);
            int phaseTick = tick;
            bool mistSequence = selectedClass == MistSequenceChoice;
            if (mistSequence)
                classIndex = LocalClassicUnitPack.MistClipIndex(tick,out phaseTick);
            int pose = LocalClassicUnitPack.AvailablePose(classIndex, selectedPose);
            var clip = pack?.Get(classIndex, pose);
            if (clip == null)
            {
                GUI.Label(new Rect(12, poseY+36, Screen.width - 24, 50),
                    "Export local units or fidelity with the corresponding tools/prepare-ck-*.py script. Missing clips are not embedded.");
                return;
            }
            var d = clip.Data;
            if (mistSequence && !LocalClassicUnitPack.ValidMistClip(d))
            {
                GUI.Label(new Rect(12,poseY+32,Screen.width-24,22),"Invalid original Mist phase timeline.");
                return;
            }
            bool turn = classIndex == LocalClassicUnitPack.CatapultTurnIndex;
            if (turn && !LocalClassicUnitPack.ValidCatapultTurnClip(d))
            {
                GUI.Label(new Rect(12,poseY+32,Screen.width-24,22),"Invalid original catapult rotation timeline.");
                return;
            }
            bool watersteps = classIndex == LocalClassicUnitPack.WaterStepsIndex;
            bool oneShot = !mistSequence && (LocalClassicUnitPack.IsWorldEffect(classIndex) || classIndex == LocalClassicUnitPack.CatapultDestroyIndex || turn);
            bool effectExpired = oneShot && !LocalClassicUnitPack.EffectAlive(tick,d.duration);
            var shadow = shadows?.Unit(classIndex,pose,clip);
            int columns = d.directions == 1 ? 1 : LocalClassicUnitPack.IsProjectile(classIndex) ? 8 : 4;
            float cellWidth = Mathf.Max(1, (Screen.width - 24f) / columns);
            int rows = (d.directions + columns - 1) / columns;
            float cellHeight = Mathf.Max(1, (Screen.height - bodyY - 28f) / rows);
            float scale = Mathf.Min(cellWidth / 170f, Mathf.Max(1,cellHeight - 22f) / 170f);
            GUI.Label(new Rect(12, poseY+32, Screen.width - 24, 22),
                $"{d.directions} directions | {d.rows} image rows | {d.duration} ms | " +
                (mistSequence ? (classIndex == LocalClassicUnitPack.FogIntroIndex ? "Mist intro" : "Mist loop") :
                    turn ? (effectExpired ? "Turn finished — Restart to replay" : selectedClass == CatapultTurnRightChoice ? "Reverse source remap" : "Forward source rows") :
                    oneShot ? (effectExpired ? "Effect finished — Restart to replay" : watersteps ? "Watersteps one-shot" : classIndex == LocalClassicUnitPack.CatapultDestroyIndex ? "Physical RLE rows — provisional cadence" : "One-shot effect") : $"action {d.actionTime} ms"));
            for (int direction = 0; direction < d.directions; direction++)
            {
                float heading = direction * 360f / d.directions - 180f;
                int index = turn ? LocalClassicUnitPack.CatapultTurnFrame(d,phaseTick,heading,selectedClass == CatapultTurnRightChoice) :
                    LocalClassicUnitPack.FrameIndex(d,phaseTick,heading,pose < 2 && !LocalClassicUnitPack.IsProjectile(classIndex) && !LocalClassicUnitPack.IsWorldEffect(classIndex) && !LocalClassicUnitPack.IsSpecialClip(classIndex) && classIndex != LocalClassicUnitPack.ItemBagIndex && classIndex != LocalClassicUnitPack.CatapultDestroyIndex);
                var entry = d.entries[index];
                float left = 12 + direction % columns * cellWidth, top = bodyY + direction / columns * cellHeight;
                float ox = left + cellWidth * .5f, oy = top + (cellHeight - 22f) * .75f;
                GUI.Box(new Rect(left,top,cellWidth-2,cellHeight-2),GUIContent.none);
                var rect = new Rect(ox+entry.left*scale,oy+entry.top*scale,entry.width*scale,entry.height*scale);
                if (!effectExpired && shadow != null)
                {
                    var se = shadow.Data.entries[index];
                    Vector4 su = shadow.Frames[index];
                    GUI.DrawTextureWithTexCoords(new Rect(ox+se.left*scale,oy+se.top*scale,se.width*scale,se.height*scale),
                        shadow.Texture,new Rect(su.x,su.y,su.z,su.w),true);
                }
                Vector4 uv = clip.Frames[index];
                if (!effectExpired) GUI.DrawTextureWithTexCoords(rect,clip.Texture,new Rect(uv.x,uv.y,uv.z,uv.w),true);
                Color old = GUI.color;
                GUI.color = Color.yellow;
                GUI.DrawTexture(new Rect(ox-4,oy,9,1),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(ox,oy-4,1,9),Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(left+4,top+cellHeight-24,cellWidth-8,22),
                    $"Direction {direction} | " + (effectExpired ? "finished" : $"row {index/d.directions}"));
            }
            GUI.Label(new Rect(12,Screen.height-24,Screen.width-24,22),
                (shadow != null ? "Original silhouette loaded" : "No local silhouette") + " | raw samples; effect blend and final scale/order pending.");
        }

        /// <summary>Release local atlases on leaving the gallery.</summary>
        private void OnDestroy() { shadows?.Dispose(); pack?.Dispose(); }
    }
}
