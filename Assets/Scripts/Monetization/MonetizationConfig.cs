using UnityEngine;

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
        public string rewardedAdUnitIos = "";
        public string interstitialAdUnitIos = "";

        [Header("LevelPlay (Android)")]
        public string levelPlayAppKeyAndroid = "";
        public string rewardedAdUnitAndroid = "";
        public string interstitialAdUnitAndroid = "";

        [Header("Testing")]
        [Tooltip("Show fake ads and use a fake store in the Editor and development builds when the real SDK isn't installed or configured.")]
        public bool testServicesInDevelopment = true;

        public string AppKey
        {
            get { return Application.platform == RuntimePlatform.Android ? levelPlayAppKeyAndroid : levelPlayAppKeyIos; }
        }

        public string RewardedAdUnit
        {
            get { return Application.platform == RuntimePlatform.Android ? rewardedAdUnitAndroid : rewardedAdUnitIos; }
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
