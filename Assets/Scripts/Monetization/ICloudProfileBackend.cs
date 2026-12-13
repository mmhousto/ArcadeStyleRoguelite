using System.Threading.Tasks;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>Cloud copy of the profile. Registered by the Cloud Save adapter when it's installed.</summary>
    public interface ICloudProfileBackend
    {
        /// <summary>Uploads the profile soon (backends may batch frequent saves).</summary>
        void QueueUpload(PlayerProfile profile);

        /// <summary>
        /// Deletes the cloud copy and the player's cloud account. Returns false if it couldn't
        /// (offline or an error); nothing is deleted locally in that case.
        /// </summary>
        Task<bool> DeleteCloudData();
    }

}
