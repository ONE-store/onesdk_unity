using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Checks of the product catalog. The Product Catalog window shows each problem under its product; the ONE store
    /// page's Status and the pre-build check show one line per problem through <see cref="Validate"/>.
    /// </summary>
    /// <remarks>
    /// Repeated ids and a monthly product that is not a subscription are errors: a repeated id silently hides a product,
    /// and the store would be asked for the wrong type. The rest are warnings, since a game may also pass product ids
    /// in code. Pure functions apart from the asset lookup in <see cref="Validate"/>; covered by EditMode tests.
    /// </remarks>
    static class ProductChecks
    {
        /// <summary>
        /// Where the catalog is edited, for the fix in a message.
        /// </summary>
        const string Where = "in the Product Catalog (Window > ONE store > Product Catalog)";

        /// <summary>
        /// The characters App Store Connect accepts in a product id: letters, digits, underscores and periods.
        /// </summary>
        static readonly Regex AppleAppStoreIdCharacters = new Regex("^[A-Za-z0-9_.]+$");

        /// <summary>
        /// One problem of one product.
        /// </summary>
        internal readonly struct Problem
        {
            /// <summary>Index of the product in the catalog.</summary>
            public readonly int Index;
            /// <summary>Whether Android builds fail because of it.</summary>
            public readonly bool IsError;
            /// <summary>What is wrong with this product and what to do, shown under it in the window.</summary>
            public readonly string Message;
            /// <summary>The same problem for the whole catalog, shown once in Status however many products share it.</summary>
            public readonly string Summary;

            public Problem(int index, bool isError, string message, string summary)
            {
                Index = index;
                IsError = isError;
                Message = message;
                Summary = summary;
            }
        }

        /// <summary>
        /// Every problem of every product, in catalog order.
        /// </summary>
        /// <param name="products">the catalog's products; null entries are skipped</param>
        internal static List<Problem> ForProducts(IReadOnlyList<OneSdkProduct> products)
        {
            var problems = new List<Problem>();
            products = products ?? new OneSdkProduct[0];

            var noId = Enumerable.Range(0, products.Count).Where(i => products[i] != null && string.IsNullOrWhiteSpace(products[i].id)).ToList();
            foreach (var i in noId)
            {
                problems.Add(new Problem(i, false,
                    "This product has no ID, so it is never queried. Enter an ID or remove the product.",
                    $"{noId.Count} product(s) have no ID, so they are never queried. Enter an ID or remove them {Where}."));
            }

            AddRepeated(problems, products, p => p.id?.Trim(), (id, others, all) =>
                ($"Another product uses the ID {id}. Give each product its own ID.",
                 $"More than one product uses the ID {id}. Give each product its own ID {Where}."));
            AddRepeated(problems, products, p => p.StoreIdFor(ProductStore.OneStore), (id, others, all) =>
                ($"{others} use the same ONE store Product ID {id}. Give each product its own ID.",
                 $"{all} use the same ONE store Product ID {id}. Give each product its own ID {Where}."), distinctIdsOnly: true);
            AddRepeated(problems, products, p => p.StoreIdFor(ProductStore.GooglePlay), (id, others, all) =>
                ($"{others} use the same Google Play Product ID {id}. Give each product its own ID.",
                 $"{all} use the same Google Play Product ID {id}. Give each product its own ID {Where}."), distinctIdsOnly: true);

            for (var i = 0; i < products.Count; i++)
            {
                var product = products[i];
                if (product == null)
                {
                    continue;
                }

                var name = Name(product);
                if (product.oneStoreMonthly && product.kind != ProductKind.Subscription)
                {
                    problems.Add(new Problem(i, true,
                        "Monthly needs a Subscription product. Change the type, or clear Monthly.",
                        $"{name} is marked Monthly but is a {product.kind} product. Make it a Subscription, or clear Monthly {Where}."));
                }

                var appleAppStoreId = product.appleAppStoreId?.Trim();
                if (!string.IsNullOrEmpty(appleAppStoreId) && !AppleAppStoreIdCharacters.IsMatch(appleAppStoreId))
                {
                    problems.Add(new Problem(i, false,
                        $"App Store Connect does not accept the Apple App Store Product ID {appleAppStoreId}. Use only letters, digits, underscores (_) and periods (.).",
                        $"{name} has the Apple App Store Product ID {appleAppStoreId}, which App Store Connect does not accept. Use only letters, digits, underscores (_) and periods (.) {Where}."));
                }

                var seen = new HashSet<string>();
                var descriptions = new[] { product.defaultDescription }.Concat(product.translations ?? new List<ProductDescription>());
                foreach (var description in descriptions.Where(d => d != null))
                {
                    var locale = OneSdkProduct.Normalize(description.locale);
                    if (locale.Length > 0 && !seen.Add(locale))
                    {
                        problems.Add(new Problem(i, false,
                            $"Two descriptions use {description.locale}; only the first is used. Remove one.",
                            $"{name} has two {description.locale} descriptions; only the first is used. Remove one {Where}."));
                    }
                }
            }

            return problems.OrderBy(p => p.Index).ToList();
        }

        /// <summary>
        /// The catalog's findings for <see cref="BuildValidator.RunAll"/>: a catalog that the game cannot load or that
        /// has no products, then one line per problem of <see cref="ForProducts"/>.
        /// </summary>
        internal static List<BuildValidator.Finding> Validate()
        {
            var catalog = SettingsAssets.Find<OneSdkProducts>(OneSdkProducts.DefaultResourceName);
            return Validate(catalog, catalog == null || SettingsAssets.IsLoadableAtRuntime(catalog, OneSdkProducts.DefaultResourceName),
                catalog == null ? null : AssetDatabase.GetAssetPath(catalog));
        }

        /// <summary>
        /// <see cref="Validate()"/> for a given catalog, for tests.
        /// </summary>
        internal static List<BuildValidator.Finding> Validate(OneSdkProducts catalog, bool loadableAtRuntime, string assetPath)
        {
            var findings = new List<BuildValidator.Finding>();
            if (catalog == null || catalog.Products.Count == 0)
            {
                findings.Add(BuildValidator.Finding.Warning(
                    $"The product catalog has no products. Add them {Where}, unless the game passes product IDs in code."));
                return findings;
            }

            if (!loadableAtRuntime)
            {
                findings.Add(BuildValidator.Finding.Warning(
                    $"{assetPath} is not directly in a Resources folder, so OneSdkProducts.Load() returns null in the game. " +
                    $"Move it to {SettingsAssets.AssetPath(OneSdkProducts.DefaultResourceName)}."));
            }

            foreach (var problem in ForProducts(catalog.Products).GroupBy(p => p.Summary).Select(g => g.First()))
            {
                findings.Add(problem.IsError ? BuildValidator.Finding.Error(problem.Summary) : BuildValidator.Finding.Warning(problem.Summary));
            }

            return findings.OrderByDescending(f => f.IsError).ToList();
        }

        /// <summary>
        /// Adds a problem for each product whose key is shared with another product.
        /// </summary>
        /// <param name="distinctIdsOnly">count only products with different ids, so that a repeated product id is not
        /// reported again as a repeated store id</param>
        static void AddRepeated(List<Problem> problems, IReadOnlyList<OneSdkProduct> products, System.Func<OneSdkProduct, string> key,
            System.Func<string, string, string, (string message, string summary)> describe, bool distinctIdsOnly = false)
        {
            var groups = Enumerable.Range(0, products.Count)
                .Where(i => products[i] != null && !string.IsNullOrWhiteSpace(products[i].id) && !string.IsNullOrEmpty(key(products[i])))
                .GroupBy(i => key(products[i]));
            foreach (var group in groups)
            {
                var indices = group.ToList();
                var ids = indices.Select(i => products[i].id.Trim()).Distinct().ToList();
                if (indices.Count < 2 || (distinctIdsOnly && ids.Count < 2))
                {
                    continue;
                }

                foreach (var i in indices)
                {
                    var others = string.Join(", ", ids.Where(id => id != products[i].id.Trim()));
                    var (message, summary) = describe(group.Key, others, string.Join(", ", ids));
                    problems.Add(new Problem(i, true, message, summary));
                }
            }
        }

        static string Name(OneSdkProduct product) => string.IsNullOrWhiteSpace(product.id) ? "A product without an ID" : product.id.Trim();
    }
}
