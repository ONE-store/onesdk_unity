using System.Collections.Generic;
using UnityEngine.Purchasing;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// Reads the values the store does not provide from the Unity IAP catalog (Resources/IAPProductCatalog.json).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Those values are the coin amount a coin pack grants (payouts: Currency/coins) and the badge text
    /// (description, en_US by default plus a ko_KR translation). ONE store returns an empty description on a product
    /// fetch, so the catalog is the single source for these. It is also why adding a product means editing the
    /// catalog, not the code.
    /// </para>
    /// <para>
    /// Stateless; each <see cref="Load"/> reads the catalog again.
    /// </para>
    /// </remarks>
    public static class CatalogExtras
    {
        /// <summary>
        /// Payout subtype that marks a Currency payout as coins.
        /// </summary>
        public const string CoinPayoutSubtype = "coins";

        /// <summary>
        /// The catalog values of one product.
        /// </summary>
        public readonly struct Entry
        {
            public Entry(int coins, string badge, string title)
            {
                Coins = coins;
                Badge = badge ?? string.Empty;
                Title = title ?? string.Empty;
            }

            public int Coins { get; }
            public string Badge { get; }
            /// <summary>
            /// Display name from the catalog. The store's localizedTitle wins; this is for the editor fake and debug output.
            /// </summary>
            public string Title { get; }
        }

        /// <summary>
        /// Product ID -> (coin amount, badge and title in the current language). Products missing from the catalog
        /// have no entry, and a missing catalog gives an empty map.
        /// </summary>
        /// <param name="korean">true for the ko_KR text, falling back to the default text where it is empty</param>
        public static IReadOnlyDictionary<string, Entry> Load(bool korean)
        {
            var result = new Dictionary<string, Entry>();
            ProductCatalog catalog = ProductCatalog.LoadDefaultCatalog();
            if (catalog == null)
            {
                return result;
            }

            foreach (ProductCatalogItem item in catalog.allValidProducts)
            {
                result[item.id.Trim()] = new Entry(CoinsOf(item), BadgeOf(item, korean), TitleOf(item, korean));
            }

            return result;
        }

        static int CoinsOf(ProductCatalogItem item)
        {
            double total = 0;
            foreach (ProductCatalogPayout payout in item.Payouts)
            {
                if (payout.type == ProductCatalogPayout.ProductCatalogPayoutType.Currency && payout.subtype == CoinPayoutSubtype)
                {
                    total += payout.quantity;
                }
            }

            return (int)total;
        }

        static string TitleOf(ProductCatalogItem item, bool korean)
        {
            if (korean)
            {
                LocalizedProductDescription ko = item.GetDescription(TranslationLocale.ko_KR);
                if (ko != null && !string.IsNullOrEmpty(ko.Title))
                {
                    return ko.Title;
                }
            }

            return item.defaultDescription?.Title ?? item.id;
        }

        static string BadgeOf(ProductCatalogItem item, bool korean)
        {
            if (korean)
            {
                LocalizedProductDescription ko = item.GetDescription(TranslationLocale.ko_KR);
                if (ko != null && !string.IsNullOrEmpty(ko.Description))
                {
                    return ko.Description;
                }
            }

            return item.defaultDescription?.Description ?? string.Empty;
        }
    }
}
