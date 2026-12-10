using UnityEngine;
using UnityEngine.Serialization;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Ad network keys and IDs. Create one with Create > Ricomet > Monetization Config and save
    /// it as Assets/Resources/MonetizationConfig.asset. Without it, defaults are used (test ads
    /// in the Editor and development builds, no ads in release).
    /// </summary>
    [CreateAssetMenu(fileName = "MonetizationConfig", menuName = "Ricomet/Monetization Config")]
    public class MonetizationConfig : ScriptableObject
    {
        public const string ResourcePath = "MonetizationConfig";

        private static MonetizationConfig _instance;
        public static MonetizationConfig Instance
        {
            get
            {
                if (_instance == null) _instance = Resources.Load<MonetizationConfig>(ResourcePath);
                if (_instance == null) _instance = CreateInstance<MonetizationConfig>();
                return _instance;
            }
        }

        [Header("LevelPlay (iOS)")]
        [Tooltip("App Key from the LevelPlay dashboard (Apps > your app).")]
        public string levelPlayAppKeyIos = "";
        [FormerlySerializedAs("rewardedAdUnitIos")]
        public string reviveAdUnitIos = "";
        public string doubleShardsAdUnitIos = "";
        public string rerollAdUnitIos = "";
        public string interstitialAdUnitIos = "";

        [Header("LevelPlay (Android)")]
        public string levelPlayAppKeyAndroid = "";
        [FormerlySerializedAs("rewardedAdUnitAndroid")]
        public string reviveAdUnitAndroid = "";
        public string doubleShardsAdUnitAndroid = "";
        public string rerollAdUnitAndroid = "";
        public string interstitialAdUnitAndroid = "";

        [Header("LevelPlay Placements")]
        [Tooltip("Placement name from the dashboard for every rewarded ad (used for capping and reporting).")]
        public string rewardedPlacement = "Game_Over";
        [Tooltip("Placement name from the dashboard for interstitials.")]
        public string interstitialPlacement = "Main_Menu";

        [Header("Testing")]
        [Tooltip("Show fake ads and use a fake store in the Editor and development builds when the real SDK isn't installed or configured.")]
        public bool testServicesInDevelopment = true;

        public string AppKey
        {
            get { return Application.platform == RuntimePlatform.Android ? levelPlayAppKeyAndroid : levelPlayAppKeyIos; }
        }

        /// <summary>The rewarded ad unit for a placement. Empty units fall back to the Revive unit.</summary>
        public string RewardedAdUnit(AdPlacement placement)
        {
            bool android = Application.platform == RuntimePlatform.Android;
            string revive = android ? reviveAdUnitAndroid : reviveAdUnitIos;
            string unit;
            switch (placement)
            {
                case AdPlacement.DoubleShards: unit = android ? doubleShardsAdUnitAndroid : doubleShardsAdUnitIos; break;
                case AdPlacement.Reroll: unit = android ? rerollAdUnitAndroid : rerollAdUnitIos; break;
                default: unit = revive; break;
            }
            return string.IsNullOrEmpty(unit) ? revive : unit;
        }

        public string InterstitialAdUnit
        {
            get { return Application.platform == RuntimePlatform.Android ? interstitialAdUnitAndroid : interstitialAdUnitIos; }
        }

        /// <summary>Editor or development build with test services turned on.</summary>
        public bool UseTestServices
        {
            get { return testServicesInDevelopment && (Application.isEditor || Debug.isDebugBuild); }
        }
    }

}
