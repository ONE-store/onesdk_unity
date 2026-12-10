using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The game's product catalog for <see cref="OneSdkPurchase"/>: ids, kinds, names in each language and payouts of
    /// the products, kept in one asset so the game builds the arguments of
    /// <see cref="OneSdkPurchase.QueryProductDetails"/>, picks <see cref="OneSdkPurchase.Consume"/> or
    /// <see cref="OneSdkPurchase.Acknowledge"/>, and shows and grants the products from it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in the Product Catalog window (Window > ONE store > Product Catalog), which also imports and exports it
    /// as JSON (including Unity IAP's <c>IAPProductCatalog.json</c>), and stored as Resources/OneSdkProducts so runtime
    /// code can load it. It needs no Unity IAP. The Unity IAP custom store (<c>com.onestorecorp.onesdk.unityiap</c>)
    /// uses Unity IAP's own catalog instead.
    /// </para>
    /// <para>
    /// The catalog does not query or confirm anything itself; <see cref="OneSdkPurchase"/> does, one to one with Java.
    /// </para>
    /// <code>
    /// var products = OneSdkProducts.Load();
    /// OneSdk.Purchase.QueryProductDetails(products.Ids(ProductType.Inapp), ProductType.Inapp, OnProducts);
    /// if (products.IsConsumable(purchase.ProductId)) OneSdk.Purchase.Consume(purchase, OnConfirmed);
    /// else OneSdk.Purchase.Acknowledge(purchase, OnConfirmed);
    /// var title = products.Find(purchase.ProductId)?.Description("ko-KR").title;
    /// </code>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "OneSdkProducts", menuName = "ONE store/Products")]
    public sealed class OneSdkProducts : ScriptableObject
    {
        /// <summary>
        /// Name of the asset under a Resources folder, as passed to <c>Resources.Load</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string DefaultResourceName = "OneSdkProducts";

        /// <summary>
        /// Serialized property name of the product list, used by the Product Catalog window to edit it.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string ProductsProperty = "products";

        [SerializeField] List<OneSdkProduct> products = new List<OneSdkProduct>();

        /// <summary>
        /// Every product in the catalog, in the order of the asset, including ones with an empty or repeated id.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public IReadOnlyList<OneSdkProduct> Products => products;

        /// <summary>
        /// The editable list behind <see cref="Products"/>, for the Product Catalog window and JSON import.
        /// </summary>
        internal List<OneSdkProduct> MutableProducts => products;

        /// <summary>
        /// The store this build is for: the Apple App Store in an iOS build (in the editor, when the active build target is
        /// iOS), Google Play when the scripting define <c>ONESDK_STORE_GOOGLEPLAY</c> is set, ONE store otherwise.
        /// </summary>
        internal static ProductStore CurrentStore
        {
            get
            {
#if UNITY_IOS
                return ProductStore.AppleAppStore;
#elif ONESDK_STORE_GOOGLEPLAY
                return ProductStore.GooglePlay;
#else
                return ProductStore.OneStore;
#endif
            }
        }

        /// <summary>
        /// The ids of the products of <paramref name="type"/> in the store this build is for, to pass to
        /// <see cref="OneSdkPurchase.QueryProductDetails"/>.
        /// </summary>
        /// <param name="type">product type to query</param>
        /// <returns>
        /// each product's <see cref="OneSdkProduct.StoreProductId"/>, in the order of the asset, without empty and
        /// repeated ids. Empty for <see cref="ProductType.Auto"/> in a Google Play build, which queries ONE store's
        /// monthly products as <see cref="ProductType.Subs"/>, and in an iOS build, which leaves them out.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string[] Ids(ProductType type) => Ids(type, CurrentStore);

        /// <summary>
        /// The product whose id in the store this build is for is <paramref name="storeProductId"/>, such as
        /// <see cref="PurchaseData.ProductId"/> of a purchase.
        /// </summary>
        /// <param name="storeProductId">the store's product id</param>
        /// <returns>
        /// the first matching product, or <see langword="null"/> when none matches or the store does not sell it (a monthly
        /// product in an iOS build)
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public OneSdkProduct Find(string storeProductId) => Find(storeProductId, CurrentStore);

        /// <summary>
        /// Whether a purchase of <paramref name="storeProductId"/> is confirmed with <see cref="OneSdkPurchase.Consume"/>
        /// rather than <see cref="OneSdkPurchase.Acknowledge"/>.
        /// </summary>
        /// <param name="storeProductId">the store's product id, such as <see cref="PurchaseData.ProductId"/></param>
        /// <returns>
        /// <see langword="true"/> when the product is <see cref="ProductKind.Consumable"/>; <see langword="false"/> for
        /// other kinds and for an id that is not in the catalog
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsConsumable(string storeProductId) => Find(storeProductId)?.kind == ProductKind.Consumable;

        /// <summary>
        /// Loads the catalog asset from Resources.
        /// </summary>
        /// <returns>
        /// the asset, or <see langword="null"/> when no Resources/OneSdkProducts asset exists
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static OneSdkProducts Load() => Resources.Load<OneSdkProducts>(DefaultResourceName);

        /// <summary>
        /// <see cref="Ids(ProductType)"/> for the given store, so tests cover every store in one project.
        /// </summary>
        internal string[] Ids(ProductType type, ProductStore store)
        {
            var ids = new List<string>();
            foreach (var product in products)
            {
                if (product == null || !product.IsSoldIn(store) || product.TypeFor(store) != type)
                {
                    continue;
                }

                var storeId = product.StoreIdFor(store);
                if (storeId.Length > 0 && !ids.Contains(storeId))
                {
                    ids.Add(storeId);
                }
            }

            return ids.ToArray();
        }

        /// <summary>
        /// <see cref="Find(string)"/> for the given store.
        /// </summary>
        internal OneSdkProduct Find(string storeProductId, ProductStore store)
        {
            var wanted = storeProductId?.Trim();
            if (string.IsNullOrEmpty(wanted))
            {
                return null;
            }

            foreach (var product in products)
            {
                if (product != null && product.IsSoldIn(store) && product.StoreIdFor(store) == wanted)
                {
                    return product;
                }
            }

            return null;
        }
    }
}
