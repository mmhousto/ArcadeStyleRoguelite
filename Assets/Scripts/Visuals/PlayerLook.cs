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
        /// <summary>Same HDR boost as NeonColors.Player, so every skin glows like the default.</summary>
        private const float Glow = 1.6f;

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
            Color first = Parse(skin.colors[0]);
            if (skin.colors.Length == 1) return first;

            float t = Mathf.PingPong(time * 2f / PulseSeconds, 1f);
            return Color.Lerp(first, Parse(skin.colors[1]), Mathf.SmoothStep(0f, 1f, t));
        }

        /// <summary>Gradient for a trail: its colors from head to tail, fading out at the end.</summary>
        public static Gradient TrailGradient(CosmeticDefinition trail)
        {
            string[] colors = trail != null && trail.colors.Length > 0 ? trail.colors : new[] { "#00F0FF" };
            int count = Mathf.Min(colors.Length, 7);
            var colorKeys = new GradientColorKey[count];
            for (int i = 0; i < count; i++)
                colorKeys[i] = new GradientColorKey(Parse(colors[i]) * Glow, count == 1 ? 0f : i / (float)(count - 1));

            var gradient = new Gradient();
            gradient.SetKeys(colorKeys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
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
