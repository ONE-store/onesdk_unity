using Sdk = OneStoreCorp.Sdk.Purchase;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// Translates between a product's catalog id, which the game uses everywhere, and its id in the store this build is
    /// for, which the store sends and expects.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A product in the Product Catalog may have its own id in ONE store, Google Play or the Apple App Store
    /// (<c>oneStoreId</c>, <c>googlePlayId</c>, <c>appleAppStoreId</c>). The store layer translates at the edge, right
    /// where it calls ONE SDK or reads its answer, so the shop, the grants and the saved subscriptions only ever see the
    /// catalog id, the way Unity IAP's product id hides each store's own id.
    /// </para>
    /// <para>
    /// An id that is not in the catalog passes through unchanged, so a purchase of a product removed from the catalog is
    /// still handed to the game and confirmed rather than lost.
    /// </para>
    /// </remarks>
    public sealed class CatalogIds
    {
        readonly Sdk.OneSdkProducts _products;

        /// <param name="products">the catalog; <see langword="null"/> leaves every id unchanged</param>
        public CatalogIds(Sdk.OneSdkProducts products)
        {
            _products = products;
        }

        /// <summary>
        /// Whether <paramref name="storeId"/> belongs to a product in the catalog.
        /// </summary>
        public bool Knows(string storeId) => _products?.Find(storeId) != null;

        /// <summary>
        /// The catalog id of the product whose store id is <paramref name="storeId"/>, or <paramref name="storeId"/>
        /// itself when no product has it.
        /// </summary>
        public string ToCatalog(string storeId)
        {
            string catalogId = _products?.Find(storeId)?.id?.Trim();
            return string.IsNullOrEmpty(catalogId) ? storeId : catalogId;
        }

        /// <summary>
        /// The store id of the product whose catalog id is <paramref name="catalogId"/>, or <paramref name="catalogId"/>
        /// itself when no product has it.
        /// </summary>
        public string ToStore(string catalogId)
        {
            Sdk.OneSdkProduct product = ByCatalogId(catalogId);
            return product == null || product.StoreProductId.Length == 0 ? catalogId : product.StoreProductId;
        }

        /// <summary>
        /// <paramref name="catalogId"/> for a log line, followed by the store id when the two differ, so the log can be
        /// matched against the store's console.
        /// </summary>
        public string Describe(string catalogId)
        {
            string storeId = ToStore(catalogId);
            return storeId == catalogId ? catalogId : $"{catalogId} (store: {storeId})";
        }

        Sdk.OneSdkProduct ByCatalogId(string catalogId)
        {
            string wanted = catalogId?.Trim();
            if (_products == null || string.IsNullOrEmpty(wanted))
            {
                return null;
            }

            foreach (Sdk.OneSdkProduct product in _products.Products)
            {
                if (product != null && product.id?.Trim() == wanted)
                {
                    return product;
                }
            }

            return null;
        }
    }
}
