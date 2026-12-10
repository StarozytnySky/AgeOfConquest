using System;
using System.IO;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Measured projection data; not a claim of parity with the original engine.</summary>
    public static class ClassicVisualCapture
    {
        [Serializable]
        private sealed class Report
        {
            public string version, mapFingerprint, cameraMode, terrainArt;
            public int width, height, requestedSeed, effectiveSeed, tick;
            public float pitch, yaw, orthographicSize, pixelsPerWorldUnit, axisXLength, axisZLength;
            public float topBarPixels, bottomBarPixels, infantryCardPixels, fortressCardPixels;
            public Vector2 axisX, axisZ;
            public Vector3 focus;
        }

        /// <summary>Measure the screen displacement of two equal one-unit ground edges.</summary>
        public static Vector2 ProjectAxis(Camera camera, Vector3 origin, Vector3 axis)
        {
            Vector3 delta = camera.WorldToScreenPoint(origin + axis) - camera.WorldToScreenPoint(origin);
            return new Vector2(delta.x, delta.y);
        }

        /// <summary>Write a local JSON report and request an end-of-frame screenshot in the same resolution.</summary>
        public static string Capture(Camera camera, ClassicCameraRig rig, ClassicBattleLayout layout,
            int requested, int effective, int tick, string fingerprint, string terrainArt = "unspecified")
        {
            string folder = Path.Combine(Application.persistentDataPath, "VisualCaptures");
            Directory.CreateDirectory(folder);
            string stem = Path.Combine(folder, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 8));
            Vector2 x = ProjectAxis(camera, rig.Focus, Vector3.right);
            Vector2 z = ProjectAxis(camera, rig.Focus, Vector3.forward);
            float pixels = camera.pixelHeight / (2f * camera.orthographicSize);
            var report = new Report
            {
                version = Application.version,
                width = Screen.width, height = Screen.height, requestedSeed = requested, effectiveSeed = effective,
                tick = tick, mapFingerprint = fingerprint, terrainArt = terrainArt, cameraMode = rig.IsStrategic ? "strategic" : "tactical",
                pitch = Mathf.DeltaAngle(0, camera.transform.eulerAngles.x), yaw = Mathf.DeltaAngle(0, camera.transform.eulerAngles.y),
                orthographicSize = camera.orthographicSize, focus = rig.Focus, pixelsPerWorldUnit = pixels,
                axisX = x, axisZ = z, axisXLength = x.magnitude, axisZLength = z.magnitude,
                topBarPixels = layout.Top.height, bottomBarPixels = layout.Bottom.height,
                infantryCardPixels = 2.15f * pixels,
                fortressCardPixels = ClassicSettlementRenderer.CardSize(Aoc.Simulation.SettlementKind.Fortress) * pixels
            };
            File.WriteAllText(stem + ".json", JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(stem + ".png");
            return stem;
        }
    }
}
