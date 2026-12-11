using TMPro;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Shared text for menus that show the Shards balance.
    /// </summary>
    public static class MetaMenuText
    {
        public static string Shards(int shards)
        {
            return shards.ToString("N0") + " SHARDS";
        }

        /// <summary>The balance in the top right corner of a panel.</summary>
        public static TextMeshProUGUI CreateShards(Transform parent)
        {
            TextMeshProUGUI text = UIFactory.CreateText(parent, "", 44, UITheme.Yellow, TextAnchor.MiddleRight);
            UIFactory.Place(text.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -10f), new Vector2(700f, 84f));
            return text;
        }
    }

}
