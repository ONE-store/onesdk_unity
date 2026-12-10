using System.Collections.Generic;
using System.Linq;
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>
    /// One row of ONE store Overrides: a catalog product with a ONE store value of its own, or a monthly ID that no
    /// catalog product has.
    /// </summary>
    internal sealed class OverrideRow
    {
        /// <summary>
        /// The catalog ID, or for a monthly ID that is not in the catalog, that ID.
        /// </summary>
        public string CatalogId;

        /// <summary>
        /// The default title in the catalog, or null when the row is not in the catalog.
        /// </summary>
        public string Title;

        /// <summary>
        /// The catalog product type, or null when the row is not in the catalog.
        /// </summary>
        public ProductType? Type;

        /// <summary>
        /// The OneStore store ID in the catalog, or null when ONE store uses the catalog ID.
        /// </summary>
        public string OneStoreId;

        /// <summary>
        /// Whether the ONE store ID is in the monthly list.
        /// </summary>
        public bool Monthly;

        /// <summary>
        /// Whether the row is a catalog product.
        /// </summary>
        public bool InCatalog => Type.HasValue;

        /// <summary>
        /// The ID ONE store knows the product by.
        /// </summary>
        public string ResolvedId => string.IsNullOrEmpty(OneStoreId) ? CatalogId : OneStoreId;
    }

    /// <summary>
    /// The rules of ONE store Overrides: which rows exist, how a ONE store product ID and the Monthly mark are saved, and
    /// the pre-build checks of both.
    /// </summary>
    /// <remarks>
    /// A ONE store product ID is saved in the catalog as the item's <c>OneStore</c> store ID, only when it differs from the
    /// catalog ID. Monthly is saved in the settings' monthly list by ONE store ID, because the store module compares
    /// it with the store-specific ID. Pure functions over the given catalog and list; the caller saves them. Not
    /// thread-safe; called only from the Unity main thread.
    /// </remarks>
    internal static class CatalogOverrides
    {
        /// <summary>
        /// The rows to show: catalog products with a OneStore store ID, a monthly mark, or listed in
        /// <paramref name="extraCatalogIds"/> (rows just added that have no value yet), in catalog order; then monthly IDs
        /// that no catalog product has.
        /// </summary>
        public static List<OverrideRow> BuildRows(ProductCatalog catalog, IEnumerable<string> monthly, IEnumerable<string> extraCatalogIds = null)
        {
            var monthlySet = Normalize(monthly);
            var extra = Normalize(extraCatalogIds);
            var rows = new List<OverrideRow>();
            var matched = new HashSet<string>();
            foreach (var item in Items(catalog))
            {
                var resolved = CatalogSync.ResolveOneStoreId(item);
                var storeId = item.GetStoreID(OneStorePurchasing.StoreName);
                var hasStoreId = !string.IsNullOrWhiteSpace(storeId);
                var isMonthly = monthlySet.Contains(resolved);
                if (isMonthly)
                {
                    matched.Add(resolved);
                }

                if (hasStoreId || isMonthly || extra.Contains(item.id.Trim()))
                {
                    rows.Add(new OverrideRow
                    {
                        CatalogId = item.id.Trim(),
                        Title = item.defaultDescription?.Title,
                        Type = item.type,
                        OneStoreId = hasStoreId ? storeId.Trim() : null,
                        Monthly = isMonthly,
                    });
                }
            }

            foreach (var id in monthlySet.Where(id => !matched.Contains(id)).OrderBy(id => id))
            {
                rows.Add(new OverrideRow { CatalogId = id, Monthly = true });
            }

            return rows;
        }

        /// <summary>
        /// The catalog item with this catalog ID, or null.
        /// </summary>
        public static ProductCatalogItem Find(ProductCatalog catalog, string catalogId)
            => Items(catalog).FirstOrDefault(item => item.id.Trim() == catalogId);

        /// <summary>
        /// Sets the ONE store product ID of <paramref name="item"/>: a OneStore store ID when it differs from the catalog
        /// ID, none when it is empty or the same. A monthly mark follows the ID.
        /// </summary>
        /// <returns>
        /// Whether anything changed.
        /// </returns>
        public static bool SetOneStoreId(ProductCatalogItem item, string oneStoreId, IList<string> monthly)
        {
            var before = CatalogSync.ResolveOneStoreId(item);
            var beforeStoreId = item.GetStoreID(OneStorePurchasing.StoreName);
            var trimmed = oneStoreId?.Trim();
            item.SetStoreID(OneStorePurchasing.StoreName, string.IsNullOrEmpty(trimmed) || trimmed == item.id.Trim() ? null : trimmed);
            var after = CatalogSync.ResolveOneStoreId(item);

            if (before != after && RemoveAll(monthly, before) && !monthly.Any(id => id?.Trim() == after))
            {
                monthly.Add(after);
            }

            return beforeStoreId != item.GetStoreID(OneStorePurchasing.StoreName);
        }

        /// <summary>
        /// Marks or unmarks the ONE store ID as monthly.
        /// </summary>
        /// <returns>
        /// Whether the list changed.
        /// </returns>
        public static bool SetMonthly(string oneStoreId, bool monthlyOn, IList<string> monthly)
        {
            var id = oneStoreId?.Trim();
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            var removed = RemoveAll(monthly, id);
            if (monthlyOn)
            {
                monthly.Add(id);
            }

            return removed != monthlyOn;
        }

        /// <summary>
        /// Removes the row: the item's OneStore store ID and its monthly mark, or for a row not in the catalog, the
        /// monthly ID.
        /// </summary>
        /// <param name="inCatalog">whether the row is a catalog product (<see cref="OverrideRow.InCatalog"/>); a monthly
        /// ID not in the catalog can equal another product's catalog ID when that product has a different ONE store ID</param>
        public static void RemoveRow(ProductCatalog catalog, string catalogId, bool inCatalog, IList<string> monthly)
        {
            var item = inCatalog ? Find(catalog, catalogId) : null;
            if (item == null)
            {
                RemoveAll(monthly, catalogId);
                return;
            }

            RemoveAll(monthly, CatalogSync.ResolveOneStoreId(item));
            item.SetStoreID(OneStorePurchasing.StoreName, null);
        }

        /// <summary>
        /// The problem of one row to show under it, or null when it is fine.
        /// </summary>
        public static string RowProblem(OverrideRow row, ProductCatalog catalog)
        {
            if (!row.InCatalog)
            {
                return "This ID is not in the IAP Catalog. Remove the row, or add the product to the catalog.";
            }

            var other = Items(catalog).FirstOrDefault(item => item.id.Trim() != row.CatalogId && CatalogSync.ResolveOneStoreId(item) == row.ResolvedId);
            if (other != null)
            {
                return $"{other.id.Trim()} uses the same ONE store Product ID.";
            }

            if (row.Monthly && row.Type != ProductType.Subscription)
            {
                return "Monthly works only for Subscription products. Change the type in the IAP Catalog, or clear Monthly.";
            }

            return null;
        }

        /// <summary>
        /// Pre-build checks of the catalog and the monthly list.
        /// </summary>
        /// <param name="catalog">the catalog; null when the file exists but cannot be read</param>
        /// <param name="catalogError">why the catalog could not be read, or null</param>
        /// <param name="monthly">the monthly list, or null</param>
        public static List<BuildValidator.Finding> Validate(ProductCatalog catalog, string catalogError, IEnumerable<string> monthly)
        {
            var findings = new List<BuildValidator.Finding>();
            if (catalog == null)
            {
                findings.Add(BuildValidator.Finding.Error(
                    $"{ProductCatalog.kCatalogPath} cannot be read ({catalogError}). Fix the file, for example a merge conflict left in it."));
                return findings;
            }

            var items = Items(catalog).ToList();
            if (items.Count == 0)
            {
                findings.Add(BuildValidator.Finding.Warning(
                    "The IAP Catalog has no products. Add products in Services > In-App Purchasing > IAP Catalog, unless the game defines products in code."));
            }

            foreach (var group in items.GroupBy(CatalogSync.ResolveOneStoreId).Where(g => g.Count() > 1))
            {
                var names = group.Select(item => item.id.Trim()).Distinct().ToList();
                findings.Add(BuildValidator.Finding.Error(names.Count == 1
                    ? $"The IAP Catalog lists {names[0]} more than once. Remove the repeat in the IAP Catalog."
                    : $"{string.Join(" and ", names)} have the same ONE store Product ID {group.Key}. Give each product its own ID in In-App Purchasing > ONE store Overrides."));
            }

            foreach (var id in Normalize(monthly).OrderBy(id => id))
            {
                var item = items.FirstOrDefault(i => CatalogSync.ResolveOneStoreId(i) == id);
                if (item == null)
                {
                    findings.Add(BuildValidator.Finding.Warning(
                        $"Monthly product {id} is not in the IAP Catalog. Remove its row in In-App Purchasing > ONE store Overrides."));
                }
                else if (item.type != ProductType.Subscription)
                {
                    findings.Add(BuildValidator.Finding.Error(
                        $"Monthly product {id} is a {item.type} product in the IAP Catalog. Make it a Subscription, or clear Monthly in ONE store Overrides."));
                }
            }

            return findings;
        }

        static IEnumerable<ProductCatalogItem> Items(ProductCatalog catalog)
            => catalog?.allValidProducts ?? (IEnumerable<ProductCatalogItem>)new ProductCatalogItem[0];

        static HashSet<string> Normalize(IEnumerable<string> ids)
            => new HashSet<string>((ids ?? Enumerable.Empty<string>()).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()));

        static bool RemoveAll(IList<string> list, string id)
        {
            var removed = false;
            for (var i = list.Count - 1; i >= 0; i--)
            {
                if (list[i]?.Trim() == id)
                {
                    list.RemoveAt(i);
                    removed = true;
                }
            }

            return removed;
        }
    }
}
