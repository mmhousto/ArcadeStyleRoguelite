using System;
using System.Collections;
using Com.MMsGamingCo.Core.Services;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using Apple.GameKit;
#endif

namespace Com.MMsGamingCo.Ricomet.Services
{

    /// <summary>
    /// Links the Unity account (and so the Cloud Save profile) to the player's Game Center ID,
    /// so progress follows them to a new device. Needs Apple's GameKit Unity plugin and UGS
    /// Authentication. If that Game Center ID already has an account, the player switches to it
    /// and CloudProfileBackend merges its profile in.
    /// </summary>
    public class GameCenterAccountLink : MonoBehaviour
    {
        private const float SignInTimeout = 30f;

        private bool linked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
#if UNITY_IOS && !UNITY_EDITOR
            GameObject host = new GameObject("Game Center Link");
            DontDestroyOnLoad(host);
            host.AddComponent<GameCenterAccountLink>();
#endif
        }

        private void OnEnable()
        {
            GameServices.signedIn += OnGameCenterSignedIn;
        }

        private void OnDisable()
        {
            GameServices.signedIn -= OnGameCenterSignedIn;
        }

        private void OnGameCenterSignedIn()
        {
            if (!linked) StartCoroutine(LinkWhenReady());
        }

        private IEnumerator LinkWhenReady()
        {
            // Wait for the anonymous sign-in to finish so this links to it instead of racing it.
            float waited = 0f;
            while (AuthenticationManager.Instance != null && AuthenticationManager.Instance.IsSigningIn && waited < SignInTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Link();
        }

        private async void Link()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (AuthenticationManager.Instance == null || !GKLocalPlayer.Local.IsAuthenticated) return;

            try
            {
                GKLocalPlayer player = GKLocalPlayer.Local;
                var items = await player.FetchItems();
                linked = await AuthenticationManager.Instance.SignInWithGameCenter(
                    Convert.ToBase64String(items.GetSignature()),
                    player.TeamPlayerId,
                    items.PublicKeyUrl,
                    Convert.ToBase64String(items.GetSalt()),
                    items.Timestamp);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Game Center link failed: " + e.Message);
            }
#else
            await System.Threading.Tasks.Task.CompletedTask;
#endif
        }
    }

}
