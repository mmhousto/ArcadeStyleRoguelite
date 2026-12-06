using System;
using UnityEngine;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Stand-in store used when Unity IAP isn't installed. In the Editor and development
    /// builds every purchase succeeds instantly; in release builds the store is unavailable.
    /// </summary>
    public class TestStoreBackend : IStoreBackend
    {
        private readonly bool simulate;

        public bool IsReady { get { return simulate; } }

        public TestStoreBackend(bool simulate)
        {
            this.simulate = simulate;
        }

        public void Initialize(StoreProduct[] products)
        {
            if (simulate)
            {
                Debug.Log("Store: Unity IAP not installed, using the test store (purchases are free).");
                StoreService.ReportReady();
            }
        }

        public string GetLocalizedPrice(string productId)
        {
            return null;
        }

        public void Purchase(string productId)
        {
            if (!simulate)
            {
                StoreService.ReportFailed(productId, "Error: The store isn't available right now. Try again later.");
                return;
            }
            StoreService.FulfillPending(productId, "test_" + Guid.NewGuid().ToString("N"));
        }

        public void Restore()
        {
            StoreService.ReportRestoreFinished(simulate, simulate ? "Purchases restored." : "Error: The store isn't available right now.");
        }
    }

}
