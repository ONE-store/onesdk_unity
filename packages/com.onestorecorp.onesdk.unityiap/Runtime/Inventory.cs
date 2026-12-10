using System.Collections.Generic;
using System.Linq;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// What the store last reported: product details from FetchProducts and purchases from FetchPurchases and purchases.
    /// Feeds IOneStoreExtensions lookups, CheckEntitlement and the confirmation of orders that carry only a receipt.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; <see cref="OneStoreModule"/> uses it only from Unity IAP calls and main-thread callbacks.
    /// </remarks>
    internal sealed class Inventory
    {
        readonly Dictionary<string, Sdk.Purchase.ProductDetails> _productDetails = new Dictionary<string, Sdk.Purchase.ProductDetails>();
        readonly Dictionary<string, Sdk.Purchase.PurchaseData> _purchasesByProductId = new Dictionary<string, Sdk.Purchase.PurchaseData>();

        /// <summary>
        /// Adds or replaces product details by product id; entries without an id are skipped.
        /// </summary>
        public void UpdateProductDetails(IEnumerable<Sdk.Purchase.ProductDetails> details)
        {
            foreach (var detail in details)
            {
                if (!string.IsNullOrEmpty(detail?.ProductId))
                {
                    _productDetails[detail.ProductId] = detail;
                }
            }
        }

        /// <summary>
        /// Keeps one purchase per product id: the newest replaces the one before. A purchase without an id is skipped.
        /// </summary>
        public void UpdatePurchase(Sdk.Purchase.PurchaseData purchase)
        {
            if (!string.IsNullOrEmpty(purchase?.ProductId))
            {
                _purchasesByProductId[purchase.ProductId] = purchase;
            }
        }

        /// <summary>
        /// Replaces every purchase of one product type with the store's latest list of that type.
        /// </summary>
        public void ReplacePurchases(Sdk.Purchase.ProductType type, IEnumerable<Sdk.Purchase.PurchaseData> purchases)
        {
            foreach (var productId in _purchasesByProductId.Where(pair => pair.Value.ProductType == type).Select(pair => pair.Key).ToList())
            {
                _purchasesByProductId.Remove(productId);
            }

            foreach (var purchase in purchases)
            {
                UpdatePurchase(purchase);
            }
        }

        /// <summary>
        /// Looks up the details FetchProducts returned for a product id; a null id finds nothing.
        /// </summary>
        public bool TryGetProductDetails(string productId, out Sdk.Purchase.ProductDetails details)
            => _productDetails.TryGetValue(productId ?? string.Empty, out details);

        /// <summary>
        /// Looks up the latest purchase of a product id; a null id finds nothing.
        /// </summary>
        public bool TryGetPurchaseByProductId(string productId, out Sdk.Purchase.PurchaseData purchase)
            => _purchasesByProductId.TryGetValue(productId ?? string.Empty, out purchase);

        /// <summary>
        /// Returns the purchase with the token, or null.
        /// </summary>
        public Sdk.Purchase.PurchaseData FindPurchaseByToken(string purchaseToken)
            => _purchasesByProductId.Values.FirstOrDefault(p => p.PurchaseToken == purchaseToken);

        /// <summary>
        /// Forgets the purchase of a product, after it was consumed; an empty id does nothing.
        /// </summary>
        public void RemovePurchase(string productId)
        {
            if (!string.IsNullOrEmpty(productId))
            {
                _purchasesByProductId.Remove(productId);
            }
        }
    }
}
