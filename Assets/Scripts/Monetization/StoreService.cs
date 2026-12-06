using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// The game's single entry point for real-money purchases. A backend registers itself
    /// (Unity IAP when installed); otherwise the test store runs in the Editor and development
    /// builds. Purchases are granted and saved here before the backend confirms them.
    /// </summary>
    public static class StoreService
    {
        private static IStoreBackend backend;
        private static bool initialized;

        public static event Action storeReady;
        public static event Action<StoreProduct> purchaseCompleted;
        /// <summary>Product ID and a player-facing message. Empty message = the player cancelled.</summary>
        public static event Action<string, string> purchaseFailed;
        public static event Action<string> purchaseDeferred;
        public static event Action<bool, string> restoreFinished;

        public static bool IsReady { get { return backend != null && backend.IsReady; } }
        public static bool IsPurchasing { get; private set; }

        /// <summary>Called by a backend adapter before the first scene loads.</summary>
        public static void Register(IStoreBackend storeBackend)
        {
            backend = storeBackend;
        }

        /// <summary>Starts the store once. Safe to call from every scene.</summary>
        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;

            if (backend == null)
                backend = new TestStoreBackend(MonetizationConfig.Instance.UseTestServices);
            backend.Initialize(StoreCatalog.All);
        }

        public static string PriceFor(StoreProduct product)
        {
            string price = backend != null ? backend.GetLocalizedPrice(product.id) : null;
            return string.IsNullOrEmpty(price) ? product.fallbackPrice : price;
        }

        public static void Purchase(StoreProduct product)
        {
            if (product == null || IsPurchasing) return;
            if (!IsReady)
            {
                purchaseFailed?.Invoke(product.id, "Error: The store isn't available right now. Try again later.");
                return;
            }

            IsPurchasing = true;
            backend.Purchase(product.id);
        }

        public static void Restore()
        {
            if (!IsReady)
            {
                restoreFinished?.Invoke(false, "Error: The store isn't available right now. Try again later.");
                return;
            }
            backend.Restore();
        }

        #region Backend callbacks

        public static void ReportReady()
        {
            storeReady?.Invoke();
        }

        /// <summary>
        /// Grants and saves a delivered purchase. Returns true when the backend may confirm it
        /// with the store (granted now or earlier); false keeps it pending for a later launch.
        /// </summary>
        public static bool FulfillPending(string productId, string transactionId)
        {
            FulfillmentResult result = StoreFulfillment.Grant(ProfileService.Current, productId, transactionId);
            if (result == FulfillmentResult.UnknownProduct) return false;

            ProfileService.Save();
            IsPurchasing = false;
            if (result == FulfillmentResult.Granted)
                purchaseCompleted?.Invoke(StoreCatalog.Get(productId));
            return true;
        }

        public static void ReportFailed(string productId, string message)
        {
            IsPurchasing = false;
            purchaseFailed?.Invoke(productId, message);
        }

        public static void ReportDeferred(string productId)
        {
            IsPurchasing = false;
            purchaseDeferred?.Invoke(productId);
        }

        public static void ReportRestoreFinished(bool success, string message)
        {
            restoreFinished?.Invoke(success, message);
        }

        #endregion
    }

}
