using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The player's choice about personalized ads. Players in the EEA, UK and Switzerland are
    /// asked before ads start (GDPR); everyone can change it in Settings. The ads backend reads
    /// it before starting and listens for changes.
    /// </summary>
    public static class AdConsent
    {
        #region Fields/Variables

        // 1 = personalized ads allowed, 0 = declined, missing = not asked yet.
        public const string ConsentKey = "Ricomet.AdConsent";
        // Editor only: a region code to pretend the device is in (set from the Ricomet menu).
        public const string RegionOverrideKey = "Ricomet.ConsentRegionOverride";
        public const string PrivacyPolicyUrl = "https://mms-gaming.com/PrivacyPolicy.html";

        /// <summary>Raised when the player answers or changes their choice. True means personalized ads.</summary>
        public static event Action<bool> consentChanged;

        // EEA (EU, Iceland, Liechtenstein, Norway), the UK and its Crown Dependencies, Gibraltar,
        // Switzerland, and EU territories with their own country codes. Two- and three-letter
        // codes, because the App Store storefront uses three.
        private static readonly HashSet<string> ConsentRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE",
            "IT", "LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE",
            "IS", "LI", "NO", "GB", "UK", "GG", "JE", "IM", "GI", "CH",
            "AX", "GF", "GP", "MQ", "RE", "YT", "MF",
            "AUT", "BEL", "BGR", "HRV", "CYP", "CZE", "DNK", "EST", "FIN", "FRA", "DEU", "GRC", "HUN", "IRL",
            "ITA", "LVA", "LTU", "LUX", "MLT", "NLD", "POL", "PRT", "ROU", "SVK", "SVN", "ESP", "SWE",
            "ISL", "LIE", "NOR", "GBR", "GGY", "JEY", "IMN", "GIB", "CHE",
            "ALA", "GUF", "GLP", "MTQ", "REU", "MYT", "MAF",
        };

        private static bool? required;

        #endregion

        #region Public Methods

        /// <summary>True when the player must be asked before ads start (EEA, UK, Switzerland, or unknown).</summary>
        public static bool IsRequired
        {
            get
            {
                if (required == null) required = IsRequiredFor(DeviceRegion(), StorefrontCountry());
                return required.Value;
            }
        }

        public static bool HasAnswered { get { return PlayerPrefs.HasKey(ConsentKey); } }

        /// <summary>True until a player who has to be asked has answered.</summary>
        public static bool NeedsPrompt { get { return IsRequired && !HasAnswered; } }

        /// <summary>Whether ad partners may personalize ads. Outside the consent regions it's allowed until the player turns it off.</summary>
        public static bool PersonalizedAds
        {
            get { return HasAnswered ? PlayerPrefs.GetInt(ConsentKey) == 1 : !IsRequired; }
        }

        /// <summary>Saves the player's choice and tells the ads backend.</summary>
        public static void Set(bool personalizedAds)
        {
            PlayerPrefs.SetInt(ConsentKey, personalizedAds ? 1 : 0);
            PlayerPrefs.Save();
            consentChanged?.Invoke(personalizedAds);
        }

        /// <summary>Forgets the answer so the player is asked again (editor testing).</summary>
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(ConsentKey);
            PlayerPrefs.Save();
            required = null;
        }

        /// <summary>
        /// Consent is needed if either the device region or the App Store country is in a consent
        /// region. If neither is known, ask anyway.
        /// </summary>
        public static bool IsRequiredFor(string deviceRegion, string storefrontCountry)
        {
            if (string.IsNullOrEmpty(deviceRegion) && string.IsNullOrEmpty(storefrontCountry)) return true;
            return IsConsentRegion(deviceRegion) || IsConsentRegion(storefrontCountry);
        }

        public static bool IsConsentRegion(string code)
        {
            return !string.IsNullOrEmpty(code) && ConsentRegions.Contains(code.Trim());
        }

        #endregion

        #region Private Methods

#if UNITY_IOS && !UNITY_EDITOR
        // Assets/Plugins/iOS/RicometRegion.mm
        [DllImport("__Internal")] private static extern string _Ricomet_DeviceRegion();
        [DllImport("__Internal")] private static extern string _Ricomet_StorefrontCountry();
#endif

        private static string DeviceRegion()
        {
#if UNITY_EDITOR
            string forced = PlayerPrefs.GetString(RegionOverrideKey, "");
            if (!string.IsNullOrEmpty(forced)) return forced;
#endif
#if UNITY_IOS && !UNITY_EDITOR
            return _Ricomet_DeviceRegion();
#else
            try
            {
                return System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;
            }
            catch (Exception)
            {
                return "";
            }
#endif
        }

        private static string StorefrontCountry()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return _Ricomet_StorefrontCountry();
#else
            return "";
#endif
        }

        #endregion
    }

}
