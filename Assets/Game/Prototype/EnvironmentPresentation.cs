using System;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Aoc.Prototype
{
    /// <summary>Match-owned environmental lighting and a bounded camera-local precipitation mesh.</summary>
    internal sealed class EnvironmentPresentation : IDisposable
    {
        private const int ParticleCount = 128;
        private readonly Camera camera;
        private readonly Light sun;
        private readonly Scene scene;
        private Color previousAmbient;
        private AmbientMode previousMode;
        private bool ambientCaptured, ambientApplied, disposed;
        private readonly GameObject precipitation;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly Vector3[] vertices = new Vector3[ParticleCount * 4];
        private readonly Color32[] colors = new Color32[ParticleCount * 4];
        private readonly float[] x = new float[ParticleCount], y = new float[ParticleCount], speed = new float[ParticleCount];
        private int lastLight = -1;
        private WorldWeather lastWeather = (WorldWeather)(-1);
        private float lastPhase = -1;
        private float lastAspect = -1;
        private WorldWeather particleWeather = (WorldWeather)(-1);
        public bool PrecipitationVisible => precipitation != null && precipitation.activeSelf;

        /// <summary>Capture scene lighting and construct a single optional weather mesh without per-particle objects.</summary>
        public EnvironmentPresentation(Camera camera, Light sun, int seed)
        {
            this.camera = camera; this.sun = sun; scene = camera.gameObject.scene;
            // RenderSettings belongs to the active scene; additive loading may still have the menu active.
            // Defer capture and modification until our scene is active.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Shader shader = Resources.Load<Shader>("AocWeatherParticles");
            if (shader == null || !shader.isSupported) return;
            try
            {
                precipitation = new GameObject("Environmental precipitation");
                if (precipitation.scene != scene) SceneManager.MoveGameObjectToScene(precipitation,scene);
                precipitation.transform.SetParent(camera.transform, false);
                precipitation.transform.localPosition = Vector3.forward * (camera.nearClipPlane + 1f);
                mesh = new Mesh { name = "Bounded precipitation" }; mesh.MarkDynamic();
                var indices = new int[ParticleCount * 6];
                var random = new System.Random(seed);
                for (int i = 0; i < ParticleCount; i++)
                {
                    x[i] = (float)random.NextDouble(); y[i] = (float)random.NextDouble(); speed[i] = .65f + (float)random.NextDouble() * .7f;
                    int v = i * 4, t = i * 6;
                    indices[t] = v; indices[t+1] = v+1; indices[t+2] = v+2;
                    indices[t+3] = v; indices[t+4] = v+2; indices[t+5] = v+3;
                }
                mesh.vertices = vertices; mesh.triangles = indices;
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(3,3,1));
                precipitation.AddComponent<MeshFilter>().sharedMesh = mesh;
                material = new Material(shader);
                var renderer = precipitation.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                precipitation.SetActive(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>Apply lighting and optional precipitation; returns the brightness used by custom surface shaders.</summary>
        public float Apply(EnvironmentState state, float phase, bool reduced, bool strategic, bool bright)
        {
            if (disposed) throw new ObjectDisposedException(nameof(EnvironmentPresentation));
            int daylight = bright ? Math.Max(750, state.DaylightPermille) : state.DaylightPermille;
            float cloud = state.Weather == WorldWeather.Clear ? 1f : state.Weather == WorldWeather.Overcast ? .88f : .79f;
            float level = daylight / 1000f * cloud;
            bool lightingChanged = lastLight != daylight || lastWeather != state.Weather;
            if (lightingChanged)
            {
                lastLight = daylight; lastWeather = state.Weather;
                sun.intensity = Mathf.Lerp(.40f, 1.25f, level);
                sun.color = Color.Lerp(new Color(.65f,.75f,1f), Color.white, level);
                camera.backgroundColor = Color.Lerp(new Color(.035f,.055f,.09f), new Color(.10f,.14f,.17f), level);
            }
            ApplyAmbient(level, lightingChanged);
            if (precipitation == null) return Mathf.Lerp(.55f,1f,level);
            bool visible = !reduced && !strategic && (state.Weather == WorldWeather.Rain || state.Weather == WorldWeather.Snow);
            if (precipitation.activeSelf != visible) precipitation.SetActive(visible);
            if (!visible) return Mathf.Lerp(.55f,1f,level);
            precipitation.transform.localScale = new Vector3(camera.orthographicSize * camera.aspect, camera.orthographicSize, 1);
            if (phase != lastPhase || camera.aspect != lastAspect || state.Weather != particleWeather)
            {
                lastPhase = phase; lastAspect = camera.aspect; particleWeather = state.Weather;
                bool snow = state.Weather == WorldWeather.Snow;
                float w = (snow ? .006f : .003f) / Mathf.Max(.1f,camera.aspect), h = snow ? .009f : .055f;
                var tint = snow ? new Color32(235,245,255,170) : new Color32(165,200,225,95);
                for (int i = 0; i < ParticleCount; i++)
                {
                    float px = Mathf.Repeat(x[i] + phase * speed[i] * (snow ? .035f : .14f), 1) * 2 - 1;
                    float py = Mathf.Repeat(y[i] - phase * speed[i] * (snow ? .09f : .85f), 1) * 2 - 1;
                    float slant = snow ? 0 : h * .22f / Mathf.Max(.1f,camera.aspect);
                    int v = i*4;
                    vertices[v] = new Vector3(px-w,py,0); vertices[v+1] = new Vector3(px+w,py,0);
                    vertices[v+2] = new Vector3(px+w-slant,py+h,0); vertices[v+3] = new Vector3(px-w-slant,py+h,0);
                    colors[v] = colors[v+1] = colors[v+2] = colors[v+3] = tint;
                }
                mesh.vertices = vertices; mesh.colors32 = colors;
                mesh.bounds = new Bounds(Vector3.zero,new Vector3(3,3,1));
            }
            return Mathf.Lerp(.55f,1f,level);
        }

        /// <summary>Only modify the active match scene; reapply after a scene activation even when time is unchanged.</summary>
        private void ApplyAmbient(float level, bool lightingChanged)
        {
            if (SceneManager.GetActiveScene() != scene)
            {
                ambientApplied = false;
                return;
            }
            if (!ambientCaptured)
            {
                previousAmbient = RenderSettings.ambientLight;
                previousMode = RenderSettings.ambientMode;
                ambientCaptured = true;
            }
            if (!ambientApplied || lightingChanged)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = Color.Lerp(new Color(.30f,.35f,.48f), new Color(.62f,.62f,.62f), level);
                ambientApplied = true;
            }
        }

        /// <summary>Release match-owned resources without modifying an unrelated active scene's lighting.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ambientCaptured && SceneManager.GetActiveScene() == scene)
            {
                RenderSettings.ambientMode = previousMode; RenderSettings.ambientLight = previousAmbient;
            }
            if (precipitation != null)
            {
                precipitation.SetActive(false);
                UnityEngine.Object.Destroy(precipitation);
            }
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
            if (material != null) UnityEngine.Object.Destroy(material);
        }
    }
}
