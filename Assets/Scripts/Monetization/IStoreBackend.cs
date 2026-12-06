namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// A real-money store (Unity IAP, or the test store in the Editor). Backends report back
    /// through StoreService: FulfillPending for each purchase, then the result events.
    /// </summary>
    public interface IStoreBackend
    {
        bool IsReady { get; }
        void Initialize(StoreProduct[] products);
        /// <summary>The store's localized price, or null if it isn't known yet.</summary>
        string GetLocalizedPrice(string productId);
        void Purchase(string productId);
        void Restore();
    }

}
