using TMPro;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The Shards and Prisms balance in the top right corner of a menu. Two texts side by side,
    /// so each glows in its own color. Prisms show once the player has had any.
    /// </summary>
    public class BalanceDisplay
    {
        public TextMeshProUGUI shardsTxt;
        public TextMeshProUGUI prismsTxt;

        public void Set(PlayerProfile profile)
        {
            shardsTxt.text = MetaMenuText.Shards(profile.shards);
            bool showPrisms = profile.prisms > 0 || profile.totalPrismsEarned > 0;
            if (prismsTxt.gameObject.activeSelf != showPrisms) prismsTxt.gameObject.SetActive(showPrisms);
            prismsTxt.text = MetaMenuText.Prisms(profile.prisms);
        }
    }

}
