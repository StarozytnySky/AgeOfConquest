using UnityEngine;
using UnityEngine.UIElements;

namespace Aoc.Frontend
{
    /// <summary>Full-screen illustrated scenery with bounded, presentation-only motion.</summary>
    internal sealed class CinematicMenuBackdrop : VisualElement
    {
        private readonly VisualElement scene;
        private readonly VisualElement mistNear, mistFar, leftGlow, rightGlow;
        private readonly VisualElement[] motes = new VisualElement[14];
        private readonly float aspect;
        private readonly bool animated;
        private IVisualElementScheduledItem ticker;
        private float time;

        /// <summary>Build independent scenery layers; nothing in this view consumes menu input.</summary>
        public CinematicMenuBackdrop(bool animate)
        {
            name = "cinematic-menu-backdrop";
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = new Color(.07f, .09f, .085f);
            animated = animate;
            scene = new VisualElement { pickingMode = PickingMode.Ignore };
            scene.style.position = Position.Absolute;
            Add(scene);
            Texture2D landscape = Resources.Load<Texture2D>("AocMenu/Landscape");
            aspect = landscape != null ? (float)landscape.width / landscape.height : 16f / 9f;
            scene.Add(Layer(landscape, 0, 0, 100, 100));
            Texture2D mist = Resources.Load<Texture2D>("AocMenu/Mist");
            mistFar = Layer(mist, 12, 48, 72, 22);
            mistNear = Layer(mist, 25, 66, 75, 26);
            scene.Add(mistFar);
            scene.Add(mistNear);
            Texture2D glow = Resources.Load<Texture2D>("AocMenu/Glow");
            leftGlow = Layer(glow, 22, 43, 9, 16);
            rightGlow = Layer(glow, 58, 48, 8, 14);
            scene.Add(leftGlow);
            scene.Add(rightGlow);
            for (int i = 0; i < motes.Length; i++)
            {
                var mote = new VisualElement { pickingMode = PickingMode.Ignore };
                mote.style.position = Position.Absolute;
                mote.style.width = mote.style.height = i % 3 == 0 ? 3f : 2f;
                mote.style.backgroundColor = new Color(.95f, .69f, .30f, .7f);
                mote.style.left = Length.Percent(26 + (i * 13 % 34));
                mote.style.top = Length.Percent(48 + (i * 7 % 25));
                scene.Add(mote);
                motes[i] = mote;
            }
            RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.width, e.newRect.height));
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (!animated) return;
                if (ticker == null) ticker = schedule.Execute(Animate).Every(33);
                else ticker.Resume();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => ticker?.Pause());
            ApplyFrame(0);
        }

        /// <summary>Create an aspect-independent image layer positioned in artwork coordinates.</summary>
        private static Image Layer(Texture2D texture, float x, float y, float width, float height)
        {
            var image = new Image { image = texture, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            image.style.position = Position.Absolute;
            image.style.left = Length.Percent(x);
            image.style.top = Length.Percent(y);
            image.style.width = Length.Percent(width);
            image.style.height = Length.Percent(height);
            return image;
        }

        /// <summary>Cover the viewport without distorting the landscape; retain overscan for motion.</summary>
        private void Fit(float width, float height)
        {
            if (width <= 0 || height <= 0 || float.IsNaN(width) || float.IsNaN(height)) return;
            float w = animated
                ? Mathf.Max(Mathf.Max(width + 16f, (height + 8f) * aspect), Mathf.Max(width, height * aspect) * 1.055f)
                : Mathf.Max(width, height * aspect);
            float h = w / aspect;
            scene.style.width = w;
            scene.style.height = h;
            scene.style.left = (width - w) * .5f;
            scene.style.top = (height - h) * .5f;
        }

        /// <summary>Use an unscaled, bounded animation clock and pause visual work when unfocused.</summary>
        private void Animate()
        {
            if (!Application.isFocused) return;
            time = Time.unscaledTime % 3600f;
            ApplyFrame(time);
        }

        /// <summary>Move only retained transforms and opacity, never rebuild the UI or texture.</summary>
        private void ApplyFrame(float t)
        {
            if (!animated) t = 0;
            Move(scene, animated ? Mathf.Sin(t * .105f) * 8f : 0f, animated ? Mathf.Cos(t * .091f) * 4f : 0f);
            Move(mistFar, Mathf.Sin(t * .16f) * 34f, Mathf.Sin(t * .11f) * 3f);
            Move(mistNear, -Mathf.Sin(t * .115f) * 48f, Mathf.Cos(t * .14f) * 5f);
            mistFar.style.opacity = .64f + .12f * Mathf.Sin(t * .21f);
            mistNear.style.opacity = .70f + .13f * Mathf.Cos(t * .19f);
            leftGlow.style.opacity = .70f + .16f * Mathf.Sin(t * 3.2f) + .08f * Mathf.Sin(t * 7.1f);
            rightGlow.style.opacity = .52f + .15f * Mathf.Sin(t * 2.8f + 1.7f);
            for (int i = 0; i < motes.Length; i++)
            {
                float phase = Mathf.Repeat(t * (.035f + i % 4 * .006f) + i * .173f, 1f);
                Move(motes[i], phase * 65f + Mathf.Sin(t * .55f + i) * 9f, -phase * 52f);
                motes[i].style.opacity = animated ? Mathf.Sin(phase * Mathf.PI) * .55f : 0;
            }
        }

        /// <summary>Apply a pixel-space translation without invalidating layout.</summary>
        private static void Move(VisualElement element, float x, float y) =>
            element.style.translate = new Translate(new Length(x), new Length(y), 0);
    }
}
