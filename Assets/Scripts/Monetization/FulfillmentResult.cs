namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>What happened when a purchase was handed to the profile.</summary>
    public enum FulfillmentResult
    {
        /// <summary>Content given now.</summary>
        Granted,
        /// <summary>Already given earlier (re-delivered or restored). Safe to confirm.</summary>
        AlreadyGranted,
        /// <summary>Not a product this build knows. Don't confirm; a later build may.</summary>
        UnknownProduct
    }

}
