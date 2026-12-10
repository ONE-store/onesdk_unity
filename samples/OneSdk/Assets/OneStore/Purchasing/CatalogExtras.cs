using System.Collections.Generic;
using Sdk = OneStoreCorp.Sdk.Purchase;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// Reads the values the store does not provide from ONE SDK's product catalog (Resources/OneSdkProducts.asset): each
    /// product's title, its badge text (the catalog description), its coin amount (the coins payout) and whether it is a
    /// subscription, under its catalog id (the id the game uses; see <see cref="CatalogIds"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ONE store returns an empty description on a product fetch, so the titles and badges (English, plus a Korean
    /// translation) and the coin payouts are kept in the Product Catalog (Window > ONE store > Product Catalog) next to
    /// the product ids, the same way the Unity IAP sample keeps them in the IAP Catalog.
    /// </para>
    /// <para>
    /// Stateless; each <see cref="Load"/> reads the catalog again.
    /// </para>
    /// </remarks>
    public static class CatalogExtras
    {
        /// <summary>
        /// Payout subtype of the coins a coin pack grants, as entered in the Product Catalog.
        /// </summary>
        public const string CoinsSubtype = "coins";

        /// <summary>
        /// The values of one product.
        /// </summary>
        public readonly struct Entry
        {
            public Entry(string id, bool isSubscription, int coins, string badge, string title)
            {
                Id = id ?? string.Empty;
                IsSubscription = isSubscription;
                Coins = coins;
                Badge = badge ?? string.Empty;
                Title = title ?? string.Empty;
            }

            /// <summary>The product's catalog id, the id the game uses.</summary>
            public string Id { get; }

            /// <summary>Whether the product is a subscription (the monthly product included), so it stays owned.</summary>
            public bool IsSubscription { get; }

            /// <summary>Coins the product grants; 0 for products that grant none.</summary>
            public int Coins { get; }

            /// <summary>Badge text in the chosen language; empty for none.</summary>
            public string Badge { get; }

            /// <summary>Title in the chosen language, or the product id when the catalog has none.</summary>
            public string Title { get; }
        }

        /// <summary>
        /// The values of every product in the catalog, by catalog id.
        /// </summary>
        /// <param name="korean">Korean titles and badges instead of English ones</param>
        /// <returns>
        /// One entry per product id of the catalog; empty when the catalog asset is missing.
        /// </returns>
        public static IReadOnlyDictionary<string, Entry> Load(bool korean)
        {
            var result = new Dictionary<string, Entry>();
            foreach (Entry entry in LoadList(korean))
            {
                result[entry.Id] = entry;
            }

            return result;
        }

        /// <summary>
        /// The values of every product in the catalog, in the catalog's order.
        /// </summary>
        /// <param name="korean">Korean titles and badges instead of English ones</param>
        /// <returns>
        /// One entry per product with an id; empty when the catalog asset is missing.
        /// </returns>
        public static IReadOnlyList<Entry> LoadList(bool korean)
        {
            var result = new List<Entry>();
            var products = Sdk.OneSdkProducts.Load();
            if (products == null)
            {
                return result;
            }

            foreach (Sdk.OneSdkProduct product in products.Products)
            {
                if (product == null || string.IsNullOrWhiteSpace(product.id))
                {
                    continue;
                }

                string id = product.id.Trim();
                Sdk.ProductDescription text = product.Description(korean ? "ko-KR" : "en-US");
                // Like the Unity IAP sample: a translation without a badge shows the default one.
                string badge = string.IsNullOrEmpty(text.description) ? product.defaultDescription?.description : text.description;
                result.Add(new Entry(id, product.kind == Sdk.ProductKind.Subscription, Coins(product), badge,
                    string.IsNullOrEmpty(text.title) ? id : text.title));
            }

            return result;
        }

        static int Coins(Sdk.OneSdkProduct product)
        {
            double coins = 0;
            foreach (Sdk.ProductPayout payout in product.Payouts)
            {
                if (payout != null && payout.type == Sdk.PayoutType.Currency && payout.subtype == CoinsSubtype)
                {
                    coins += payout.quantity;
                }
            }

            return (int)coins;
        }
    }
}
