namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>Cloud copy of the profile. Registered by the Cloud Save adapter when it's installed.</summary>
    public interface ICloudProfileBackend
    {
        /// <summary>Uploads the profile soon (backends may batch frequent saves).</summary>
        void QueueUpload(PlayerProfile profile);
    }

}
