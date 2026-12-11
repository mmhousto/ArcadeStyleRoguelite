using TMPro;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Shared text for menus that show the Shards and Prisms balance.
    /// </summary>
    public static class MetaMenuText
    {
        public static string Shards(int shards)
        {
            return shards.ToString("N0") + " SHARDS";
        }

        /// <summary>Shards, plus Prisms in violet once the player has any.</summary>
        public static string Balance(PlayerProfile profile)
        {
            string text = Shards(profile.shards);
            if (profile.prisms > 0 || profile.totalPrismsEarned > 0)
                text += "   <color=#" + ColorUtility.ToHtmlStringRGB(UITheme.Violet) + ">" + profile.prisms.ToString("N0") + " PRISMS</color>";
            return text;
        }

        /// <summary>The balance in the top right corner of a panel.</summary>
        public static TextMeshProUGUI CreateShards(Transform parent)
        {
            TextMeshProUGUI text = UIFactory.CreateText(parent, "", 44, UITheme.Yellow, TextAnchor.MiddleRight);
            UIFactory.Place(text.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -10f), new Vector2(900f, 84f));
            UIFactory.FitText(text, 28f);
            return text;
        }
    }

}
