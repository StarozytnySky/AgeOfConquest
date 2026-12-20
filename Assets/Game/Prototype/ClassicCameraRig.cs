using UnityEngine;

namespace Aoc.Prototype
{
    internal enum OverviewTarget { None, Site, Structure, Camp }

    /// <summary>Presentation-only, fixed-angle orthographic camera with frame-rate independent easing.</summary>
    public sealed class ClassicCameraRig
    {
        public const float Pitch = 45f;
        public const float Yaw = 45f;
        public const float MinimumZoom = 10f;
        public const float DefaultZoom = 18f;
        public const float MaximumZoom = 32f;
        // Riverside paired-image measurements: native X is screen-horizontal, and 64 source pixels span one world unit.
        public const float AuthoredYaw = 0f, AuthoredPitch = 45f, AuthoredPixelsPerWorldUnit = 64f;
        public const float AuthoredSpriteScale = 44f / AuthoredPixelsPerWorldUnit;
        public const float AuthoredMinimumZoom = 5f;
        private readonly float minimumZoom;
        private const float Response = 12f;
        private readonly Quaternion orientation;
        private readonly Vector3 right, forward, groundUp;
        private readonly float groundUpScale;
        private readonly Rect bounds;
        private readonly float distance;
        private readonly float verticalMargin;
        private readonly bool flatStrategic;
        private static Quaternion MapOrientation => Quaternion.Euler(90f, 0f, 0f);
        public Vector3 TacticalFocus => IsStrategic ? tacticalFocus : Focus;
        public float TacticalZoom => IsStrategic ? tacticalZoom : Zoom;
        private Vector3 targetFocus;
        private float targetZoom;
        private Vector3 tacticalFocus;
        private OverviewTarget focusedKind;
        private int focusedId;

        internal void ResetStrategicBuilding() => focusedKind = OverviewTarget.None;

        internal bool FocusStrategicBuilding(OverviewTarget kind, int id, Vector3 point)
        {
            if (!IsStrategic || id < 0 || kind == OverviewTarget.None) return false;
            bool repeat = focusedKind == kind && focusedId == id;
            SetStrategicReturnFocus(point);
            focusedKind = kind;
            focusedId = id;
            return repeat;
        }
        private float tacticalZoom;
        // Unclamped zoom implied by the last resize, until a new explicit zoom order.
        private double resizeReferenceZoom;
        public bool IsStrategic { get; private set; }
        public Vector3 Focus { get; private set; }
        public float Zoom { get; private set; }

        /// <summary>Initialize the rig with world-space X/Z bounds and a starting point.</summary>
        public ClassicCameraRig(Rect worldBounds, Vector3 start, float verticalMargin = 0f, float pitch = Pitch, float yaw = Yaw, float startZoom = DefaultZoom, float minimumZoom = MinimumZoom, bool flatStrategic = false)
        {
            bounds = worldBounds;
            this.flatStrategic = flatStrategic;
            this.minimumZoom = Mathf.Clamp(minimumZoom, AuthoredMinimumZoom, MaximumZoom);
            orientation = Quaternion.Euler(Mathf.Clamp(pitch, 20f, 80f), yaw, 0f);
            right = orientation * Vector3.right;
            forward = orientation * Vector3.forward;
            groundUp = new Vector3(forward.x, 0f, forward.z).normalized;
            groundUpScale = 1f / -forward.y;
            this.verticalMargin = Mathf.Max(0f, verticalMargin);
            distance = Mathf.Max(80f, new Vector2(bounds.width, bounds.height).magnitude);
            Focus = targetFocus = ClampFocus(start);
            Zoom = targetZoom = Mathf.Clamp(startZoom, this.minimumZoom, MaximumZoom);
        }

        /// <summary>Choose a one-source-pixel-per-screen-pixel initial zoom, within authored safety limits.</summary>
        public static float AuthoredZoom(int pixelHeight) =>
            Mathf.Clamp(pixelHeight / (2f * AuthoredPixelsPerWorldUnit), AuthoredMinimumZoom, MaximumZoom);

        /// <summary>Preserve the measured pixel density at the initial viewport, subject to tactical limits.</summary>
        public static float MeasuredZoom(float referenceZoom, float referenceHeight, int pixelHeight, bool authored)
        {
            float minimum = authored ? AuthoredMinimumZoom : MinimumZoom;
            if (float.IsNaN(referenceZoom) || float.IsInfinity(referenceZoom) || referenceZoom <= 0f)
                return authored ? AuthoredZoom(pixelHeight) : DefaultZoom;
            if (float.IsNaN(referenceHeight) || float.IsInfinity(referenceHeight) || referenceHeight <= 0f || pixelHeight <= 0)
                return Mathf.Clamp(referenceZoom, minimum, MaximumZoom);
            return Mathf.Clamp(referenceZoom * (pixelHeight / referenceHeight), minimum, MaximumZoom);
        }

        /// <summary>Move the desired focus in screen-relative directions, preserving diagonal speed.</summary>
        public void Pan(Vector2 direction, float sensitivity, float deltaTime)
        {
            if (IsStrategic) return;
            direction = Vector2.ClampMagnitude(direction, 1f);
            float speed = Mathf.Max(8f, Zoom * .9f) * sensitivity;
            targetFocus = ClampFocus(targetFocus + (right * direction.x + groundUp * direction.y) *
                (speed * Mathf.Clamp(deltaTime, 0f, .1f)));
        }

        /// <summary>Zoom around a normalized viewport position, keeping its ground point fixed when bounds permit.</summary>
        public void ZoomAt(float wheelSteps, Vector2 viewport, float aspect, float sensitivity)
        {
            if (IsStrategic || wheelSteps == 0f) return;
            float next = Mathf.Clamp(targetZoom * Mathf.Exp(-Mathf.Clamp(wheelSteps, -8f, 8f) * .14f * sensitivity),
                minimumZoom, MaximumZoom);
            // An explicit wheel order also establishes a new density at a tactical limit.
            // Otherwise a subsequent resize can restore the old, unclamped density against the user's intent.
            resizeReferenceZoom = 0d;
            if (next == targetZoom) return;
            // Preserve the currently visible anchor, not the old target pose. A new
            // pointer position supersedes pending pan/anchor easing, but retains wheel accumulation.
            targetFocus = ClampFocus(Focus + Offset(viewport, aspect, Zoom - next));
            targetZoom = next;
        }

        /// <summary>Calculate the ground offset of an orthographic viewport point for a given half-height.</summary>
        public static Vector3 GroundOffset(Vector2 viewport, float aspect, float size)
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 f = rotation * Vector3.forward;
            Vector3 up = new Vector3(f.x, 0f, f.z).normalized;
            return ((rotation * Vector3.right) * ((viewport.x * 2f - 1f) * aspect) +
                up * ((viewport.y * 2f - 1f) / -f.y)) * size;
        }

        /// <summary>Ground projection for the calibrated instance rather than the default profile.</summary>
        public Vector3 Offset(Vector2 viewport, float aspect, float size) =>
            (right * ((viewport.x * 2f - 1f) * aspect) + groundUp * ((viewport.y * 2f - 1f) * groundUpScale)) * size;

        /// <summary>Center smoothly on a point without changing the selected zoom level.</summary>
        public void Center(Vector3 point)
        {
            if (!IsStrategic) targetFocus = ClampFocus(point);
        }

        /// <summary>Enter the overview without losing the exact current tactical pose.</summary>
        public void EnterStrategic(float aspect, Rect safeViewport)
        {
            if (!IsStrategic)
            {
                ResetStrategicBuilding();
                tacticalFocus = Focus;
                tacticalZoom = Zoom;
                IsStrategic = true;
            }
            FitStrategic(aspect, safeViewport);
        }

        /// <summary>Fit all four ground corners inside the usable viewport, preserving the classic orientation.</summary>
        public void FitStrategic(float aspect, Rect safeViewport)
        {
            if (!IsStrategic) return;
            aspect = Mathf.Max(.01f, aspect);
            Vector3 center = new Vector3(bounds.center.x, 0f, bounds.center.y);
            if (flatStrategic)
            {
                Zoom = targetZoom = Mathf.Max(bounds.width / (2f * aspect * Mathf.Max(.01f,safeViewport.width)),
                    bounds.height / (2f * Mathf.Max(.01f,safeViewport.height)));
                Focus = targetFocus = center - new Vector3((safeViewport.center.x*2f-1f)*Zoom*aspect,0,
                    (safeViewport.center.y*2f-1f)*Zoom);
                return;
            }
            float horizontal = (Mathf.Abs(right.x) * bounds.width + Mathf.Abs(right.z) * bounds.height) * .5f;
            float vertical = (Mathf.Abs(groundUp.x) * bounds.width + Mathf.Abs(groundUp.z) * bounds.height) * .5f / groundUpScale;
            Zoom = targetZoom = Mathf.Max((horizontal + 5f) / (aspect * Mathf.Max(.01f, safeViewport.width)),
                (vertical + 5f + verticalMargin) / Mathf.Max(.01f, safeViewport.height));
            Focus = targetFocus = center - Offset(safeViewport.center, aspect, Zoom);
        }

        /// <summary>Choose the saved tactical destination without moving the overview or changing its zoom.</summary>
        public void SetStrategicReturnFocus(Vector3 point)
        {
            ResetStrategicBuilding();
            if (IsStrategic) tacticalFocus = ClampFocus(point);
        }

        /// <summary>Restore the exact tactical view; no strategic pose leaks into tactical zoom limits.</summary>
        public void ExitStrategic()
        {
            if (!IsStrategic) return;
            IsStrategic = false;
            Focus = targetFocus = tacticalFocus;
            Zoom = targetZoom = tacticalZoom;
        }

        /// <summary>Preserve tactical pixel density on a viewport-height change, including the saved overview return pose.</summary>
        public void ResizeTactical(int previousHeight, int newHeight)
        {
            if (previousHeight <= 0 || newHeight <= 0 || previousHeight == newHeight) return;
            // Keep the intended density even when an intermediate viewport reaches a limit.
            // An explicit wheel order resets this reference to the newly visible tactical pose.
            double previous = resizeReferenceZoom > 0d ? resizeReferenceZoom : IsStrategic ? tacticalZoom : Zoom;
            resizeReferenceZoom = previous * newHeight / previousHeight;
            float next = Mathf.Clamp((float)resizeReferenceZoom, minimumZoom, MaximumZoom);
            if (IsStrategic)
            {
                tacticalZoom = next;
                return; // Overview is fitted separately to the new aspect and safe viewport.
            }
            // Cancel pending anchored zoom/pan: its original pointer projection no longer exists.
            Zoom = targetZoom = next;
            targetFocus = Focus;
        }

        /// <summary>Discard pending easing so drag selection and pause keep an unchanged projection.</summary>
        public void Stop()
        {
            targetFocus = Focus;
            targetZoom = Zoom;
        }

        /// <summary>Ease focus and zoom using the same factor to preserve the cursor anchor during a zoom.</summary>
        public void Advance(float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-Response * Mathf.Clamp(deltaTime, 0f, .1f));
            Focus = Vector3.Lerp(Focus, targetFocus, blend);
            Zoom = Mathf.Lerp(Zoom, targetZoom, blend);
            if ((Focus - targetFocus).sqrMagnitude < .000001f && Mathf.Abs(Zoom - targetZoom) < .001f)
            {
                Focus = targetFocus;
                Zoom = targetZoom;
            }
        }

        /// <summary>Publish the stable orientation and current smoothed pose to the Unity camera.</summary>
        public void Apply(Camera camera)
        {
            camera.orthographic = true;
            camera.orthographicSize = Zoom;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = distance * 3f;
            if (IsStrategic && flatStrategic)
                camera.transform.SetPositionAndRotation(Focus + Vector3.up * distance, MapOrientation);
            else camera.transform.SetPositionAndRotation(Focus - forward * distance, orientation);
        }

        /// <summary>Get a proportional screen-edge pan vector in viewport coordinates.</summary>
        public static Vector2 EdgeDirection(Vector2 viewport)
        {
            const float edge = .025f;
            if (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return Vector2.zero;
            return new Vector2(Mathf.Clamp01((viewport.x - (1f - edge)) / edge) - Mathf.Clamp01((edge - viewport.x) / edge),
                Mathf.Clamp01((viewport.y - (1f - edge)) / edge) - Mathf.Clamp01((edge - viewport.y) / edge));
        }

        /// <summary>Keep the camera focus inside the map while allowing edge areas to remain visible.</summary>
        private Vector3 ClampFocus(Vector3 point) => new Vector3(Mathf.Clamp(point.x, bounds.xMin, bounds.xMax), 0f,
            Mathf.Clamp(point.z, bounds.yMin, bounds.yMax));
    }
}
