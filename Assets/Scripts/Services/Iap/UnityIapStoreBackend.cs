using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Com.MMsGamingCo.Ricomet.Services
{

    /// <summary>
    /// Unity IAP 5 store. Only compiles when com.unity.purchasing 5+ is installed, and then
    /// replaces the test store automatically. Purchases are granted and saved through
    /// StoreService before they're confirmed, so a crash mid-purchase re-delivers instead of
    /// losing it.
    /// </summary>
    public class UnityIapStoreBackend : IStoreBackend
    {
        #region Fields/Variables

        private StoreController store;
        private readonly Dictionary<string, Product> products = new Dictionary<string, Product>();
        private List<ProductDefinition> definitions;

        public bool IsReady { get; private set; }

        #endregion

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            StoreService.Register(new UnityIapStoreBackend());
        }

        #region Public Methods

        public async void Initialize(StoreProduct[] catalog)
        {
            definitions = new List<ProductDefinition>();
            foreach (StoreProduct product in catalog)
            {
                ProductType type = product.kind == StoreProductKind.Consumable ? ProductType.Consumable : ProductType.NonConsumable;
                definitions.Add(new ProductDefinition(product.id, type));
            }

            store = UnityIAPServices.StoreController();

            // Every event before Connect: pending purchases from a previous session can arrive
            // as soon as the store connects.
            store.OnStoreDisconnected += OnStoreDisconnected;
            store.OnProductsFetched += OnProductsFetched;
            store.OnProductsFetchFailed += OnProductsFetchFailed;
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += OnPurchaseFailed;
            store.OnPurchaseDeferred += OnPurchaseDeferred;

            try
            {
                await store.Connect();
                store.FetchProducts(definitions);
            }
            catch (System.Exception e)
            {
                Debug.LogError(e);
            }
        }

        public string GetLocalizedPrice(string productId)
        {
            return products.TryGetValue(productId, out Product product) && product.metadata != null
                ? product.metadata.localizedPriceString
                : null;
        }

        public void Purchase(string productId)
        {
            if (!products.TryGetValue(productId, out Product product) || !product.availableToPurchase)
            {
                StoreService.ReportFailed(productId, "Error: That item isn't available right now.");
                return;
            }
            store.PurchaseProduct(product);
        }

        public void Restore()
        {
            store.RestoreTransactions((success, error) =>
            {
                if (!success) Debug.LogWarning("Restore failed: " + error);
                StoreService.ReportRestoreFinished(success, success ? "Purchases restored." : "Error: Could not restore purchases. Try again later.");
            });
        }

        #endregion

        #region Private Methods

        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            IsReady = false;
            Debug.LogWarning("Store disconnected: " + failure.Message);
        }

        private void OnProductsFetched(List<Product> fetched)
        {
            foreach (Product product in fetched)
                products[product.definition.id] = product;

            IsReady = true;
            StoreService.ReportReady();

            // Re-delivers unconfirmed purchases through OnPurchasePending and refreshes ownership.
            store.FetchPurchases();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogWarning("Store products failed to load: " + failure.FailureReason);
        }

        private void OnPurchasesFetched(Orders orders)
        {
            // Nothing to do: pending orders arrive through OnPurchasePending, and owned
            // non-consumables are already saved in the profile (or come back via Restore).
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning("Store purchases failed to load: " + failure.Message);
        }

        private void OnPurchasePending(PendingOrder order)
        {
            bool allSaved = true;
            foreach (CartItem item in order.CartOrdered.Items())
            {
                if (!StoreService.FulfillPending(item.Product.definition.id, order.Info.TransactionID))
                    allSaved = false;
            }

            // Only confirm what's granted and saved; anything else is re-delivered next launch.
            if (allSaved)
                store.ConfirmPurchase(order);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed)
                Debug.LogWarning("Purchase confirmation failed: " + failed.FailureReason + " " + failed.Details);
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            string productId = FirstProductId(order);
            bool cancelled = order.FailureReason == PurchaseFailureReason.UserCancelled;
            StoreService.ReportFailed(productId, cancelled ? "" : "Error: The purchase didn't go through. You weren't charged.");
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            StoreService.ReportDeferred(FirstProductId(order));
        }

        private static string FirstProductId(Order order)
        {
            foreach (CartItem item in order.CartOrdered.Items())
                return item.Product.definition.id;
            return "";
        }

        #endregion
    }

}
