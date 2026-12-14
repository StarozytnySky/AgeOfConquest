using System;
using System.IO;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Measured projection data; not a claim of parity with the original engine.</summary>
    public static class ClassicVisualCapture
    {
        [Serializable]
        public sealed class Presentation
        {
            public string season, weather, currentWeather, vegetationArt, graphicsDevice;
            public bool dayNightCycle, reducedEnvironmentEffects, brightEnvironment, precipitationVisible;
            public int minuteOfDay, daylightPermille, windPermille;
            public bool fog, localHud, localArchitecture, localArchitectureShadows, localAnimatedWater, localMapObjects, localDirectionalWalls, localServiceLayers, localNativeDecor, nativeLightPreview, nativeShorePreview, nativeLightMap, nativeSeamPreview, localNativeWrecks;
            public int localUnits, spriteUnits, localUnitShadows, corpseSprites, spriteBatches, settlementSprites,
                activeUnits, vegetationInstances, vegetationBatches, terrainChunks, arrowSprites, directionalWallSprites, serviceSprites, gateSprites, openGateSprites, nativeDecorSprites, missingNativeDecor, animatedFishSprites, animatedWreckSprites;
            public int worldEffectSprites, worldEffectEvents, mistSprites;
            public bool combatEffectPreview, environmentMotionPreview, fogEdgePreview, localNativeVegetation, centerLayerPreview;
            public int damagePreviewSprites, siegePreviewSprites, animatedVegetationSprites, waterStepSprites, centerLayerSprites;
            public long droppedWorldEffects, droppedUnitCasualties, centerLayerBytes;
            public float spriteScale, frameMilliseconds;
            public int unitAtlases, shadowAtlases, compactShadowAtlases, pendingAtlases, failedAtlases;
            public long unitAtlasBytes, shadowAtlasBytes, directionalWallBytes, droppedArrowVisuals, serviceAtlasBytes, nativeDecorAtlasBytes;
            public double atlasUploadMilliseconds, spriteCpuMilliseconds;
            public long allocatedBytes, reservedBytes;
        }

        [Serializable]
        private struct CaptureRect
        {
            public float x, y, width, height;

            internal CaptureRect(Rect rect)
            {
                x = rect.x; y = rect.y; width = rect.width; height = rect.height;
            }
        }

        [Serializable]
        private sealed class Report
        {
            public int schema = 4, nativePlayerOwnerCode = -1;
            public string mapKind, nativeMapId, nativeVictoryRule;
            public int nativeVictoryLimit, computerOnlyPreviewCount;
            public bool experimentalGatePanels, experimentalBuildingAccess, experimentalWaterPorts, experimentalTeamGrouping, experimentalMixedHomes, experimentalUnmappedLandmark;
            public string version, mapFingerprint, cameraMode, terrainArt, cardMeasurement = "nominal fallback geometry; not opaque sprite bounds";
            public Presentation presentation;
            public int width, height, cameraPixelWidth, cameraPixelHeight, requestedSeed, effectiveSeed, tick;
            public bool originalHudSkin;
            public float pitch, yaw, orthographicSize, pixelsPerWorldUnit, axisXLength, axisZLength;
            public float topBarPixels, bottomBarPixels, infantryCardPixels, fortressCardPixels;
            public float groundAxisWorldDistance = 1f;
            public CaptureRect portraitFrame, portraitImage, infoRect, minimapRect;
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
            int requested, int effective, int tick, string fingerprint, string terrainArt = "unspecified", Presentation presentation = null,
            bool authored = false, string nativeMapId = null, bool experimentalGatePanels = false,
            bool experimentalBuildingAccess = false, bool experimentalWaterPorts = false, int nativePlayerOwnerCode = -1, bool experimentalTeamGrouping = false,
            bool experimentalMixedHomes = false, bool experimentalUnmappedLandmark = false,
            string nativeVictoryRule = null, int nativeVictoryLimit = 0, int computerOnlyPreviewCount = 0)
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
                version = Application.version, presentation = presentation,
                mapKind = authored ? "authored" : "generated", nativeMapId = authored ? nativeMapId : null,
                nativePlayerOwnerCode = authored ? nativePlayerOwnerCode : -1,
                experimentalGatePanels = authored && experimentalGatePanels,
                experimentalBuildingAccess = authored && experimentalBuildingAccess,
                experimentalWaterPorts = authored && experimentalWaterPorts,
                experimentalTeamGrouping = authored && experimentalTeamGrouping,
                nativeVictoryRule = authored ? nativeVictoryRule : null, nativeVictoryLimit = authored ? nativeVictoryLimit : 0,
                computerOnlyPreviewCount = authored ? computerOnlyPreviewCount : 0,
                experimentalMixedHomes = authored && experimentalMixedHomes,
                experimentalUnmappedLandmark = authored && experimentalUnmappedLandmark,
                width = Screen.width, height = Screen.height, cameraPixelWidth = camera.pixelWidth, cameraPixelHeight = camera.pixelHeight,
                requestedSeed = requested, effectiveSeed = effective,
                tick = tick, mapFingerprint = fingerprint, terrainArt = terrainArt, cameraMode = rig.IsStrategic ? "strategic" : "tactical",
                pitch = Mathf.DeltaAngle(0, camera.transform.eulerAngles.x), yaw = Mathf.DeltaAngle(0, camera.transform.eulerAngles.y),
                orthographicSize = camera.orthographicSize, focus = rig.Focus, pixelsPerWorldUnit = pixels,
                axisX = x, axisZ = z, axisXLength = x.magnitude, axisZLength = z.magnitude,
                topBarPixels = layout.Top.height, bottomBarPixels = layout.Bottom.height,
                originalHudSkin = layout.OriginalSkin, portraitFrame = new CaptureRect(layout.Portrait),
                portraitImage = new CaptureRect(layout.PortraitImage), infoRect = new CaptureRect(layout.Info),
                minimapRect = new CaptureRect(layout.Minimap),
                infantryCardPixels = 2.15f * pixels,
                fortressCardPixels = ClassicSettlementRenderer.CardSize(Aoc.Simulation.SettlementKind.Fortress) * pixels
            };
            File.WriteAllText(stem + ".json", JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(stem + ".png");
            return stem;
        }
    }
}
