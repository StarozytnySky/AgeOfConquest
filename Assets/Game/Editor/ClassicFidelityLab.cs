using System;
using System.IO;
using Aoc.Prototype;
using Aoc.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Local developer workspace for measurable, explicitly unverified CK comparisons.</summary>
    internal sealed class ClassicFidelityLab : EditorWindow
    {
        private sealed class Sample
        {
            internal Texture2D Texture;
            internal string Path;
            internal readonly Vector2[] Points = new Vector2[5];
            internal Vector2 ObjectSize => new Vector2(Mathf.Abs(Points[4].x-Points[3].x),Mathf.Abs(Points[4].y-Points[3].y));
            internal int Count;
            internal Vector2 X => ToUp(Points[1] - Points[0]);
            internal Vector2 Z => ToUp(Points[2] - Points[0]);
            private static Vector2 ToUp(Vector2 p) => new Vector2(p.x, -p.y);
            internal void Release()
            {
                if (Texture != null) UnityEngine.Object.DestroyImmediate(Texture);
                Texture = null; Path = null; Count = 0;
            }
        }

        [Serializable]
        private sealed class Profile
        {
            public int schema = 1;
            public float pitch, yaw, zoom, relativeResidual, referenceHeight, worldDistance, spriteScale = 1f;
        }

        [Serializable]
        private sealed class Measurements
        {
            public int schema = 1, width, height;
            public string image, source, reference, cameraMode, nativeMapId, season;
            public float groundAxisWorldDistance;
            public bool hasGroundAxisWorldDistance;
            public Vector2 axisX, axisZ, objectSizePixels;
            public string objectLabel;
            public bool hasObjectMeasurement;
            public float topBarPixels, bottomBarPixels;
        }

        private readonly Sample reference = new Sample(), candidate = new Sample();
        private Vector2 scroll;
        private float pitch = 45, yaw = 45, zoom = 18, spriteScale = 1, opacity = .5f, distance;
        private float refTop, refBottom, candidateTop, candidateBottom;
        private bool overlay, localArt = true, fog, freezeAtStart = true, authoredProfile, strategicReference;
        private string referenceMapId = "";
        private WorldSeason season = WorldSeason.Spring, referenceSeason = WorldSeason.Spring;
        private string status, objectLabel = "Same object / pose";
        private PrototypeView baselineView;
        private ClassicFidelityPose baseline;

        /// <summary>Open a non-modal editor tool without modifying scenes or imported art.</summary>
        [MenuItem("Age of Conquest/Classic Fidelity Lab")]
        private static void Open() => GetWindow<ClassicFidelityLab>("Classic Fidelity Lab");

        /// <summary>Release external screenshot textures; never add them to the Unity asset database.</summary>
        private void OnDisable() { reference.Release(); candidate.Release(); }

        /// <summary>Refresh developer measurements at editor repaint cadence, not a game-frame hook.</summary>
        private void OnInspectorUpdate() { if (EditorApplication.isPlaying) Repaint(); }

        /// <summary>Present fixture controls, actual live pose, local comparisons and measured export.</summary>
        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("CK-12.10 | Classic Fidelity Lab", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Use original Celtic Kings: Rage of War screenshots only. The fixture is a deterministic Age of Conquest map, not the original scenario. No automatic parity claim.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                season = (WorldSeason)EditorGUILayout.EnumPopup("Fixture season", season);
                localArt = EditorGUILayout.Toggle("Local original packs", localArt);
                fog = EditorGUILayout.Toggle("Fog of war", fog);
                freezeAtStart = EditorGUILayout.Toggle("Freeze at initial tick",freezeAtStart);
                if (GUILayout.Button("Open reference fixture (seed 1729)")) OpenFixture();
                using (new EditorGUILayout.HorizontalScope())
                {
                    GalleryButton("Terrain", "Classic Terrain Comparison");
                    GalleryButton("Architecture", "Classic Architecture Comparison");
                    GalleryButton("Units", "Classic Unit Comparison");
                    GalleryButton("HUD", "Classic HUD Comparison");
                }
            }
            EditorGUILayout.Space();
            DrawLive();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Screenshot comparison", EditorStyles.boldLabel);
            DrawSample("Original reference", reference, ref refTop, ref refBottom);
            DrawSample("Age of Conquest capture", candidate, ref candidateTop, ref candidateBottom);
            using (new EditorGUI.DisabledScope(reference.Texture == null || candidate.Texture == null ||
                reference.Texture.width != candidate.Texture.width || reference.Texture.height != candidate.Texture.height))
                overlay = EditorGUILayout.Toggle("Overlay (same resolution)", overlay);
            if (overlay && reference.Texture != null && candidate.Texture != null &&
                reference.Texture.width == candidate.Texture.width && reference.Texture.height == candidate.Texture.height)
            {
                opacity = EditorGUILayout.Slider("Candidate opacity", opacity, 0, 1);
                Rect rect = ImageRect(reference.Texture);
                GUI.DrawTexture(rect, reference.Texture, ScaleMode.StretchToFill, false);
                Color previous = GUI.color;
                GUI.color = new Color(1,1,1,opacity);
                GUI.DrawTexture(rect, candidate.Texture, ScaleMode.StretchToFill, true);
                GUI.color = previous;
            }
            DrawComparisonMetrics();
            DrawFit();
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>Open an existing comparison scene via its guarded editor command.</summary>
        private static void GalleryButton(string label, string menu)
        {
            if (GUILayout.Button(label)) EditorApplication.ExecuteMenuItem("Age of Conquest/" + menu);
        }

        /// <summary>Prepare an unsaved reproducible fixture through the actual prototype renderer.</summary>
        private void OpenFixture()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RenderPipelineSetup.Ensure();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = new GameObject("Classic fidelity fixture").AddComponent<PrototypeView>();
            view.Configure(Shader.Find("Universal Render Pipeline/Lit"));
            view.ConfigureFidelityFixture(localArt, season, fog, freezeAtStart);
            Selection.activeGameObject = view.gameObject;
            status = "Press Play. Fixture uses normal simulation and renderers; use F8 or Capture below.";
        }

        /// <summary>Expose only explicit tactical preview actions and actual renderer counters.</summary>
        private void DrawLive()
        {
            EditorGUILayout.LabelField("Live tactical preview (Play Mode)", EditorStyles.boldLabel);
            var view = EditorApplication.isPlaying ? UnityEngine.Object.FindAnyObjectByType<PrototypeView>() : null;
            bool ready = view != null && view.IsReady && !view.IsStrategicView;
            pitch = EditorGUILayout.Slider("Pitch", pitch, 20, 80);
            yaw = EditorGUILayout.Slider("Yaw", yaw, -180, 180);
            bool authored = view != null ? view.IsAuthoredWorld : authoredProfile;
            zoom = EditorGUILayout.Slider("Zoom", zoom, authored ? ClassicCameraRig.AuthoredMinimumZoom : ClassicCameraRig.MinimumZoom, ClassicCameraRig.MaximumZoom);
            spriteScale = EditorGUILayout.Slider("Local unit/building scale", spriteScale, authored ? .625f : .75f, 1.25f);
            using (new EditorGUI.DisabledScope(!ready))
            {
                if (GUILayout.Button("Read current camera / scale"))
                {
                    var pose = view.FidelityPose;
                    pitch = pose.Pitch; yaw = pose.Yaw; zoom = pose.Zoom; spriteScale = pose.SpriteScale;
                }
                if (GUILayout.Button("Apply preview (not saved)"))
                {
                    if (baselineView != view) { baselineView = view; baseline = view.FidelityPose; }
                    status = view.TryPreviewFidelity(new ClassicFidelityPose(pitch,yaw,zoom,spriteScale)) ? "Preview applied." : "Preview rejected.";
                }
                using (new EditorGUI.DisabledScope(baselineView == null || baselineView != view))
                    if (GUILayout.Button("Restore pre-preview camera / scale"))
                    {
                        if (view.TryPreviewFidelity(baseline)) { baselineView = null; status = "Preview restored."; }
                    }
                if (GUILayout.Button("Capture PNG + JSON")) { view.RequestFidelityCapture(); status="Capture requested; check the logged PNG/JSON path."; }
            }
            if (GUILayout.Button("Open capture folder"))
            {
                string folder = Path.Combine(Application.persistentDataPath,"VisualCaptures");
                Directory.CreateDirectory(folder); EditorUtility.RevealInFinder(folder);
            }
            if (!ready) return;
            if (view.IsFidelityFixture && GUILayout.Button(view.IsPaused ? "Resume fixture simulation" : "Freeze fixture simulation"))
                view.SetPaused(!view.IsPaused);
            EditorGUILayout.LabelField("Requested / effective seed",$"{view.RequestedMapSeed} / {view.EffectiveMapSeed}");
            EditorGUILayout.LabelField("Simulation tick",view.SimulationTick.ToString());
            var data = view.FidelitySnapshot();
            EditorGUILayout.LabelField("Submitted local / sprite units", $"{data.localUnits} / {data.spriteUnits}");
            EditorGUILayout.LabelField("Local unit shadows (incl. corpses)", data.localUnitShadows.ToString());
            EditorGUILayout.LabelField("Architecture / shadows / HUD", $"{data.localArchitecture} / {data.localArchitectureShadows} / {data.localHud}");
            EditorGUILayout.LabelField("Vegetation art", data.vegetationArt);
            EditorGUILayout.LabelField("Sprite / vegetation batches", $"{data.spriteBatches} / {data.vegetationBatches}");
            EditorGUILayout.LabelField("Resident visible terrain chunks", data.terrainChunks.ToString());
            EditorGUILayout.LabelField("Unit / shadow atlas MiB (nominal)", $"{data.unitAtlasBytes/1048576.0:F2} / {data.shadowAtlasBytes/1048576.0:F2}");
            EditorGUILayout.LabelField("Atlas pending / failed / R8", $"{data.pendingAtlases} / {data.failedAtlases} / {data.compactShadowAtlases}");
            EditorGUILayout.LabelField("Sprite CPU / upload ms", $"{data.spriteCpuMilliseconds:F3} / {data.atlasUploadMilliseconds:F3}");
            EditorGUILayout.LabelField("Last frame (ms; not benchmark)", data.frameMilliseconds.ToString("F2"));
            EditorGUILayout.LabelField("Instantaneous FPS (not benchmark)",data.frameMilliseconds > 0 ? (1000f/data.frameMilliseconds).ToString("F1") : "n/a");
            EditorGUILayout.LabelField("Unity allocated / reserved MiB (not VRAM)", $"{data.allocatedBytes/1048576d:F1} / {data.reservedBytes/1048576d:F1}");
        }

        /// <summary>Read a bounded PNG from disk; failed loads preserve the prior sample.</summary>
        private bool Load(Sample sample, string path)
        {
            Texture2D next = null;
            try
            {
                var info = new FileInfo(path);
                if (info.Length < 33 || info.Length > 64L * 1024 * 1024) throw new IOException("PNG size out of bounds.");
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 33 || bytes.Length > 64L * 1024 * 1024 || bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                    bytes[12] != 73 || bytes[13] != 72 || bytes[14] != 68 || bytes[15] != 82)
                    throw new IOException("Use a PNG screenshot.");
                int width = BigEndian(bytes,16), height = BigEndian(bytes,20);
                if (width <= 0 || height <= 0 || width > 8192 || height > 8192 || (long)width*height > 16777216)
                    throw new IOException("Screenshot dimensions out of bounds.");
                next = new Texture2D(2,2,TextureFormat.RGBA32,false);
                if (!ImageConversion.LoadImage(next,bytes,true) || next.width != width || next.height != height) throw new IOException("PNG decoding failed.");
                next.hideFlags = HideFlags.HideAndDontSave;
                sample.Release(); sample.Texture = next; sample.Path = path; next = null;
                status = "Loaded " + System.IO.Path.GetFileName(path);
                return true;
            }
            catch (Exception ex) { status = "Screenshot load failed: " + ex.Message; return false; }
            finally { if (next != null) DestroyImmediate(next); }
        }

        private static int BigEndian(byte[] b, int i) => (b[i]<<24)|(b[i+1]<<16)|(b[i+2]<<8)|b[i+3];

        /// <summary>Reserve an image rectangle at native aspect ratio, bounded by the scroll area.</summary>
        private Rect ImageRect(Texture2D texture)
        {
            float w = Mathf.Max(1,position.width-48), h = Mathf.Min(440,w*texture.height/texture.width);
            Rect available = GUILayoutUtility.GetRect(w,Mathf.Max(1,h));
            w = Mathf.Min(available.width,available.height*texture.width/texture.height);
            return new Rect(available.x+(available.width-w)*.5f,available.y,w,available.height);
        }

        /// <summary>Collect signed basis endpoints in original image pixels, not scaled UI coordinates.</summary>
        private void DrawSample(string label, Sample sample, ref float top, ref float bottom)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                if (GUILayout.Button("Load PNG",GUILayout.Width(90)))
                {
                    string path = EditorUtility.OpenFilePanel(label,"","png");
                    if (!string.IsNullOrEmpty(path) && Load(sample,path)) top = bottom = 0;
                }
                if (GUILayout.Button("Clear points",GUILayout.Width(90))) sample.Count = 0;
            }
            if (sample.Texture == null) return;
            EditorGUILayout.LabelField(System.IO.Path.GetFileName(sample.Path),$"{sample.Texture.width} × {sample.Texture.height}");
            top = EditorGUILayout.FloatField("Top HUD pixels",top);
            bottom = EditorGUILayout.FloatField("Bottom HUD pixels",bottom);
            EditorGUILayout.LabelField(sample.Count == 5 ? "Basis and object bounds complete" : "Click: " + new[]{"origin","+X endpoint","+Z endpoint","optional object top-left","optional object bottom-right"}[sample.Count]);
            Rect rect = ImageRect(sample.Texture);
            GUI.DrawTexture(rect,sample.Texture,ScaleMode.StretchToFill,false);
            Event e = Event.current;
            if (sample.Count < 5 && e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                sample.Points[sample.Count++] = new Vector2((e.mousePosition.x-rect.x)/rect.width*sample.Texture.width,
                    (e.mousePosition.y-rect.y)/rect.height*sample.Texture.height);
                e.Use(); Repaint();
            }
            Handles.BeginGUI();
            Color old = Handles.color;
            for (int i=0;i<Mathf.Min(sample.Count,3);i++)
            {
                Vector2 p = new Vector2(rect.x+sample.Points[i].x/sample.Texture.width*rect.width,
                    rect.y+sample.Points[i].y/sample.Texture.height*rect.height);
                Handles.color = i == 2 ? Color.cyan : Color.yellow;
                Handles.DrawLine(p-Vector2.one*4,p+Vector2.one*4);
                Handles.DrawLine(p+new Vector2(-4,4),p+new Vector2(4,-4));
                if (i>0) Handles.DrawLine(new Vector2(rect.x+sample.Points[0].x/sample.Texture.width*rect.width,
                    rect.y+sample.Points[0].y/sample.Texture.height*rect.height),p);
            }
            if (sample.Count >= 4)
            {
                Vector2 a = new Vector2(rect.x+sample.Points[3].x/sample.Texture.width*rect.width,
                    rect.y+sample.Points[3].y/sample.Texture.height*rect.height);
                Handles.color = Color.green;
                Handles.DrawLine(a-Vector2.one*4,a+Vector2.one*4);
                if (sample.Count == 5)
                {
                    Vector2 b = new Vector2(rect.x+sample.Points[4].x/sample.Texture.width*rect.width,
                        rect.y+sample.Points[4].y/sample.Texture.height*rect.height);
                    Vector2 c = new Vector2(a.x,b.y), d = new Vector2(b.x,a.y);
                    Handles.DrawLine(a,c); Handles.DrawLine(c,b); Handles.DrawLine(b,d); Handles.DrawLine(d,a);
                }
            }
            Handles.color = old; Handles.EndGUI();
            if (sample.Count == 5) EditorGUILayout.LabelField("Object size (px)",sample.ObjectSize.ToString("F1"));
            if (sample.Count >= 3) EditorGUILayout.LabelField("Axis spans (Y up)",$"X {sample.X:F1} | Z {sample.Z:F1}");
        }

        /// <summary>Compare screen-normalized dimensions and the angle between the selected basis vectors.</summary>
        private void DrawComparisonMetrics()
        {
            if (reference.Texture == null || candidate.Texture == null) return;
            EditorGUILayout.LabelField("Measured differences",EditorStyles.boldLabel);
            objectLabel = EditorGUILayout.TextField("Matching object",objectLabel);
            if (ValidSample(reference,refTop,refBottom) && ValidSample(candidate,candidateTop,candidateBottom))
            {
                EditorGUILayout.LabelField("Ground basis angle (reference / candidate)",$"{Vector2.Angle(reference.X,reference.Z):F2}° / {Vector2.Angle(candidate.X,candidate.Z):F2}°");
                EditorGUILayout.LabelField("Top HUD / viewport",$"{refTop/reference.Texture.height:P2} / {candidateTop/candidate.Texture.height:P2}");
                EditorGUILayout.LabelField("Bottom HUD / viewport",$"{refBottom/reference.Texture.height:P2} / {candidateBottom/candidate.Texture.height:P2}");
            }
            if (reference.Count == 5 && candidate.Count == 5 && reference.ObjectSize.y > 0 && candidate.ObjectSize.y > 0)
            {
                float a=reference.ObjectSize.y/reference.Texture.height, b=candidate.ObjectSize.y/candidate.Texture.height;
                EditorGUILayout.LabelField("Object height / viewport",$"{a:P2} / {b:P2}");
                EditorGUILayout.LabelField("Candidate/reference height ratio",$"{b/a:F3} (requires comparable view and pose)");
            }
        }

        /// <summary>Fit only a manually established equal world span and save an explicit local profile.</summary>
        private void DrawFit()
        {
            EditorGUILayout.LabelField("Measured camera profile",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Click the origin and positive endpoints of two equal perpendicular ground edges. Do not use arbitrary building edges. Enter their independently established world distance; an unknown distance means no calibrated zoom.",MessageType.Info);
            authoredProfile = EditorGUILayout.Toggle("Authored map profile", authoredProfile);
            strategicReference = EditorGUILayout.Toggle("Strategic reference capture", strategicReference);
            referenceMapId = EditorGUILayout.TextField("Reference map ID (optional)", referenceMapId);
            referenceSeason = (WorldSeason)EditorGUILayout.EnumPopup("Reference season", referenceSeason);
            distance = EditorGUILayout.FloatField("Equal edge world distance",distance);
            EditorGUILayout.HelpBox("Use the original map catalog ID for authored map evidence. For runtime candidate evidence, use F8; manually measured candidate images are not version-certified.", MessageType.Info);
            if (reference.Texture != null && reference.Count >= 3 && ClassicFidelityPose.TryFit(reference.X, reference.Z, distance, reference.Texture.height, out var fit, out float error) &&
                !strategicReference && (authoredProfile || fit.Zoom >= ClassicCameraRig.MinimumZoom && spriteScale >= .75f))
            {
                EditorGUILayout.LabelField("Fit",$"{fit.Pitch:F2}° / {fit.Yaw:F2}° / {fit.Zoom:F2} | residual {error:P2}");
                if (GUILayout.Button("Use measured camera in preview sliders")) { pitch=fit.Pitch; yaw=fit.Yaw; zoom=fit.Zoom; }
                if (GUILayout.Button(authoredProfile ? "Save measured camera-authored.json (local)" : "Save measured camera.json (local)"))
                {
                    string folder = Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),"LocalClassicArt");
                    string path = Path.Combine(folder,authoredProfile ? "camera-authored.json" : "camera.json");
                    if (!File.Exists(path) || EditorUtility.DisplayDialog("Replace local profile?",path,"Replace","Cancel"))
                    {
                        var profile = new Profile { pitch=fit.Pitch,yaw=fit.Yaw,zoom=fit.Zoom,relativeResidual=error,
                            referenceHeight=reference.Texture.height,worldDistance=distance,spriteScale=spriteScale };
                        try { Directory.CreateDirectory(folder); File.WriteAllText(path,JsonUtility.ToJson(profile,true)); status="Saved local profile. Enable Local measured camera profile for the next match."; }
                        catch (Exception ex) { status=ex.Message; }
                    }
                }
            }
            else EditorGUILayout.LabelField("No valid measured fit (limits and residual 2.5%).");
            using (new EditorGUI.DisabledScope(!ValidSample(reference,refTop,refBottom)))
                if (GUILayout.Button("Export reference measurements JSON")) Export(reference,"original",refTop,refBottom);
            using (new EditorGUI.DisabledScope(!ValidSample(candidate,candidateTop,candidateBottom)))
                if (GUILayout.Button("Export candidate measurements JSON")) Export(candidate,"candidate",candidateTop,candidateBottom);
        }

        private static bool ValidSample(Sample s,float top,float bottom) => s.Texture != null && s.Count >= 3 &&
            s.X.sqrMagnitude>0 && s.Z.sqrMagnitude>0 && top>=0 && bottom>=0 && top+bottom<=s.Texture.height;

        /// <summary>Export the same vector and HUD format consumed by the existing comparison CLI.</summary>
        private void Export(Sample sample,string source,float top,float bottom)
        {
            string path=EditorUtility.SaveFilePanel("Save measured capture","",source+"-measurements","json");
            if (string.IsNullOrEmpty(path)) return;
            var data=new Measurements { width=sample.Texture.width,height=sample.Texture.height,image=System.IO.Path.GetFileName(sample.Path),
                source=source, reference=source=="original" ? "Celtic Kings: Rage of War" : "",
                cameraMode=strategicReference ? "strategic" : "tactical", nativeMapId=referenceMapId.Trim(),
                season=referenceSeason.ToString(),
                groundAxisWorldDistance=distance > 0 && !float.IsInfinity(distance) ? distance : 0f,
                hasGroundAxisWorldDistance=distance > 0 && !float.IsInfinity(distance),
                axisX=sample.X,axisZ=sample.Z,topBarPixels=top,bottomBarPixels=bottom,
                objectLabel=objectLabel,hasObjectMeasurement=sample.Count==5 && sample.ObjectSize.x>0 && sample.ObjectSize.y>0,
                objectSizePixels=sample.Count==5 ? sample.ObjectSize : Vector2.zero };
            try { File.WriteAllText(path,JsonUtility.ToJson(data,true)); status="Saved measurements: "+path; }
            catch (Exception ex) { status=ex.Message; }
        }
    }
}
