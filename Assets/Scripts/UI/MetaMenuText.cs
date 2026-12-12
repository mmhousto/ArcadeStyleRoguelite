using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        public static string Prisms(int prisms)
        {
            return prisms.ToString("N0") + " PRISMS";
        }

        /// <summary>The balance in the top right corner of a panel: Shards in yellow, Prisms in violet.</summary>
        public static BalanceDisplay CreateBalance(Transform parent)
        {
            RectTransform row = UIFactory.CreateRect("Balance", parent);
            UIFactory.Place(row, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -10f), new Vector2(1100f, 84f));
            HorizontalLayoutGroup layout = UIFactory.AddHorizontalLayout(row, 36f, TextAnchor.MiddleRight);
            // Each text takes its preferred width, so the pair hugs the right edge.
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var balance = new BalanceDisplay
            {
                shardsTxt = UIFactory.CreateText(row, "", 44, UITheme.Yellow, TextAnchor.MiddleRight),
                prismsTxt = UIFactory.CreateText(row, "", 44, UITheme.Violet, TextAnchor.MiddleRight),
            };
            balance.shardsTxt.textWrappingMode = TextWrappingModes.NoWrap;
            balance.prismsTxt.textWrappingMode = TextWrappingModes.NoWrap;
            balance.prismsTxt.gameObject.SetActive(false);
            return balance;
        }
    }

}
