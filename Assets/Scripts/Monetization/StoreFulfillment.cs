namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Gives the player what they bought, exactly once. Stores can deliver the same purchase
    /// more than once (app closed before confirming, restores), so consumables are matched by
    /// transaction ID and non-consumables by ownership. Pure, so it's tested.
    /// </summary>
    public static class StoreFulfillment
    {
        public static FulfillmentResult Grant(PlayerProfile profile, string productId, string transactionId)
        {
            StoreProduct product = StoreCatalog.Get(productId);
            if (product == null || profile == null) return FulfillmentResult.UnknownProduct;

            if (product.kind == StoreProductKind.NonConsumable)
            {
                if (profile.OwnsProduct(product.id)) return FulfillmentResult.AlreadyGranted;
                profile.AddOwnedProduct(product.id);
            }
            else
            {
                if (profile.HasProcessedTransaction(transactionId)) return FulfillmentResult.AlreadyGranted;
                profile.RecordTransaction(transactionId);
            }

            product.grant?.Invoke(profile);
            profile.purchaseCount++;
            return FulfillmentResult.Granted;
        }
    }

}
