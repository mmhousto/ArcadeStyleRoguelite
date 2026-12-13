using System.Threading.Tasks;
using Com.MMsGamingCo.Core;
using Com.MMsGamingCo.Core.Services;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet.Services
{

    /// <summary>
    /// Keeps the player profile in Unity Cloud Save. Only compiles when Authentication and
    /// Cloud Save are installed. Signs in anonymously (Core AuthenticationManager), merges the
    /// cloud copy into the local profile, then uploads changes a few seconds after they happen.
    /// </summary>
    public class CloudProfileBackend : MonoBehaviour, ICloudProfileBackend
    {
        #region Fields/Variables

        private const float UploadDelay = 5f;

        private bool uploadQueued;
        private float uploadTimer;
        private bool synced;

        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameObject host = new GameObject("Cloud Save");
            DontDestroyOnLoad(host);
            ProfileService.RegisterCloud(host.AddComponent<CloudProfileBackend>());

            // Signs in anonymously on Start and keeps the same player ID between launches.
            if (AuthenticationManager.Instance == null)
                host.AddComponent<AuthenticationManager>();
        }

        #region MonoBehaviour Methods

        private void OnEnable()
        {
            AuthenticationManager.signedIn += OnSignedIn;
        }

        private void OnDisable()
        {
            AuthenticationManager.signedIn -= OnSignedIn;
        }

        private void Update()
        {
            if (!uploadQueued || !synced) return;

            uploadTimer -= Time.unscaledDeltaTime;
            if (uploadTimer <= 0f) Upload();
        }

        private void OnApplicationPause(bool paused)
        {
            // iOS may kill the app while it's in the background.
            if (paused && uploadQueued && synced) Upload();
        }

        #endregion

        #region Public Methods

        public void QueueUpload(PlayerProfile profile)
        {
            if (!uploadQueued) uploadTimer = UploadDelay;
            uploadQueued = true;
        }

        public async Task<bool> DeleteCloudData()
        {
            AuthenticationManager auth = AuthenticationManager.Instance;
            if (auth == null || !auth.IsSignedIn) return false;

            // Stop uploads so the profile isn't written back while it's being deleted.
            uploadQueued = false;
            synced = false;
            bool deleted = await auth.DeleteAccount();
            // The next launch signs in as a new anonymous player with an empty cloud save.
            if (!deleted) synced = true;
            return deleted;
        }

        #endregion

        #region Private Methods

        private async void OnSignedIn(string playerId)
        {
            // Merge before uploading anything, so this device never overwrites newer cloud progress.
            PlayerProfile cloud = await CloudSaveData.RetrieveObjectData<PlayerProfile>(PlayerProfile.Slot);
            synced = true;
            ProfileService.ApplyCloud(cloud);
        }

        private async void Upload()
        {
            uploadQueued = false;
            if (!CloudSaveData.CanUseCloud) return;
            await CloudSaveData.SaveObjectData(PlayerProfile.Slot, ProfileService.Current);
        }

        #endregion
    }

}
