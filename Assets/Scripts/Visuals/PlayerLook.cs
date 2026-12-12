using System.Collections.Generic;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The equipped skin and trail as colors. The comet, its aim line and charge pips use the
    /// skin; the dash trail uses the trail. Abilities (Arc, Shockwave) stay cyan.
    /// </summary>
    public static class PlayerLook
    {
        /// <summary>
        /// Brightness boost for bloom. Kept low because renderers clamp each channel at 1: a big
        /// boost raises the weak channels instead and washes colors toward white.
        /// </summary>
        private const float Glow = 1.3f;

        /// <summary>Minimum saturation for colored skins and trails, so they read as color, not white.</summary>
        private const float MinSaturation = 0.85f;

        /// <summary>Colors this pale are meant to be white or ice and keep their tint.</summary>
        private const float WhiteSaturation = 0.25f;

        /// <summary>Seconds for a two-color skin to pulse there and back.</summary>
        private const float PulseSeconds = 2.4f;

        private static readonly Dictionary<string, Color> parsed = new Dictionary<string, Color>();

        public static CosmeticDefinition Skin
        {
            get { return CosmeticCatalog.Get(ProfileService.Current.selectedSkin) ?? CosmeticCatalog.Get(CosmeticCatalog.DefaultSkin); }
        }

        public static CosmeticDefinition Trail
        {
            get { return CosmeticCatalog.Get(ProfileService.Current.selectedTrail) ?? CosmeticCatalog.Get(CosmeticCatalog.DefaultTrail); }
        }

        /// <summary>The comet's body color right now (two-color skins pulse).</summary>
        public static Color Body(float time)
        {
            return Body(Skin, time);
        }

        public static Color Body(CosmeticDefinition skin, float time)
        {
            return SkinColor(skin, time) * Glow;
        }

        /// <summary>A skin's color at a time, without the HDR boost (for UI previews).</summary>
        public static Color SkinColor(CosmeticDefinition skin, float time)
        {
            if (skin == null || skin.colors.Length == 0) return UITheme.Cyan;
            Color first = Pop(Parse(skin.colors[0]));
            if (skin.colors.Length == 1) return first;

            float t = Mathf.PingPong(time * 2f / PulseSeconds, 1f);
            return LerpHue(first, Pop(Parse(skin.colors[1])), Mathf.SmoothStep(0f, 1f, t));
        }

        /// <summary>Times per second a multi-color trail runs through all of its colors.</summary>
        public const float TrailCycleSpeed = 1.6f;

        /// <summary>Gradient keys along a multi-color trail (Unity allows 8).</summary>
        private const int TrailKeys = 6;

        private static readonly GradientColorKey[] cycleColors = new GradientColorKey[TrailKeys];
        private static readonly GradientAlphaKey[] trailAlpha =
        {
            // Stays bright for most of its length so every color shows, then fades.
            new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f),
        };

        /// <summary>True when a trail has more than one color and should cycle every frame.</summary>
        public static bool Cycles(CosmeticDefinition trail)
        {
            return trail != null && trail.colors.Length > 1;
        }

        /// <summary>Gradient for a trail at a time. Multi-color trails cycle through all their colors.</summary>
        public static Gradient TrailGradient(CosmeticDefinition trail, float time = 0f)
        {
            var gradient = new Gradient();
            SetTrailGradient(gradient, trail, time);
            return gradient;
        }

        /// <summary>
        /// Fills a gradient in place (no garbage, so it can run every frame). Colors scroll from
        /// head to tail, and the whole palette fits along one trail, so every color is visible.
        /// </summary>
        public static void SetTrailGradient(Gradient gradient, CosmeticDefinition trail, float time)
        {
            if (!Cycles(trail))
            {
                Color color = Pop(TrailColor(trail, 0)) * Glow;
                gradient.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) }, trailAlpha);
                return;
            }

            float phase = time * TrailCycleSpeed;
            for (int i = 0; i < TrailKeys; i++)
            {
                float along = i / (float)(TrailKeys - 1);
                cycleColors[i] = new GradientColorKey(SamplePalette(trail, along - phase) * Glow, along);
            }
            gradient.SetKeys(cycleColors, trailAlpha);
        }

        /// <summary>
        /// A point on a trail's colors as a loop (0-1 wraps back to the first color). Each color
        /// holds for a while before a quick blend to the next, so the pure colors show.
        /// </summary>
        private static Color SamplePalette(CosmeticDefinition trail, float position)
        {
            int count = trail.colors.Length;
            float scaled = Mathf.Repeat(position, 1f) * count;
            int index = Mathf.FloorToInt(scaled) % count;
            float blend = Mathf.InverseLerp(0.55f, 1f, scaled - Mathf.Floor(scaled));
            return LerpHue(Pop(Parse(trail.colors[index])), Pop(Parse(trail.colors[(index + 1) % count])), Mathf.SmoothStep(0f, 1f, blend));
        }

        /// <summary>Full brightness and strong saturation, except for colors meant to be white or pale.</summary>
        public static Color Pop(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (s < WhiteSaturation) return Color.HSVToRGB(h, s, 1f);
            // Pastels (rose gold) get stronger without turning into a different, fully saturated color.
            return Color.HSVToRGB(h, Mathf.Max(s, Mathf.Min(MinSaturation, s * 1.6f)), 1f);
        }

        /// <summary>Blends around the color wheel, so red to blue passes magenta instead of grey.</summary>
        private static Color LerpHue(Color a, Color b, float t)
        {
            Color.RGBToHSV(a, out float ha, out float sa, out float va);
            Color.RGBToHSV(b, out float hb, out float sb, out float vb);
            // A white end has no real hue: borrow the other's so it fades in saturation only.
            if (sa < 0.05f) ha = hb;
            if (sb < 0.05f) hb = ha;
            float delta = Mathf.Repeat(hb - ha + 0.5f, 1f) - 0.5f;
            return Color.HSVToRGB(Mathf.Repeat(ha + delta * t, 1f), Mathf.Lerp(sa, sb, t), Mathf.Lerp(va, vb, t));
        }

        /// <summary>A trail's first color, for UI.</summary>
        public static Color TrailColor(CosmeticDefinition trail, int index)
        {
            if (trail == null || trail.colors.Length == 0) return UITheme.Cyan;
            return Parse(trail.colors[Mathf.Clamp(index, 0, trail.colors.Length - 1)]);
        }

        /// <summary>Hex to color, cached because the comet asks every frame.</summary>
        public static Color Parse(string hex)
        {
            if (hex == null) return UITheme.Cyan;
            if (!parsed.TryGetValue(hex, out Color color))
            {
                color = ColorUtility.TryParseHtmlString(hex, out Color read) ? read : UITheme.Cyan;
                parsed[hex] = color;
            }
            return color;
        }
    }

}
