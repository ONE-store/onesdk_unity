using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Reads and writes the product catalog as JSON: this package's own format, and Unity IAP's
    /// <c>IAPProductCatalog.json</c> for games moving from Unity IAP.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Our format uses the field names of <see cref="OneSdkProduct"/> and names the kind so people can read and edit
    /// it: <c>{"products":[{"id":"coin_pack_small","kind":"Consumable","defaultDescription":{"locale":"en-US",
    /// "title":"Coin Pouch","description":""},"translations":[],"payouts":[{"type":"Currency","subtype":"coins",
    /// "quantity":3200,"data":""}],"oneStoreId":"","oneStoreMonthly":false,"googlePlayId":"","appleAppStoreId":""}]}</c>.
    /// </para>
    /// <para>
    /// Unity IAP's format is read through its own field names (<c>type</c> 0 Consumable, 1 NonConsumable,
    /// 2 Subscription; <c>storeIDs</c> "GooglePlay", "OneStore" and "AppleAppStore"; <c>defaultDescription</c> and
    /// <c>descriptions</c> with <c>googleLocale</c> as an index of <see cref="ProductLocales.All"/>; <c>payouts</c> with
    /// <c>t</c>, <c>st</c>, <c>q</c>, <c>d</c>), so no Unity IAP assembly is needed.
    /// </para>
    /// <para>
    /// Pure functions apart from JsonUtility; covered by EditMode tests.
    /// </para>
    /// </remarks>
    static class ProductCatalogJson
    {
        /// <summary>
        /// Store name of Google Play in Unity IAP's <c>storeIDs</c>.
        /// </summary>
        public const string UnityGooglePlayStore = "GooglePlay";

        /// <summary>
        /// Store name of ONE store in Unity IAP's <c>storeIDs</c>, as the Unity IAP custom store registers it.
        /// </summary>
        public const string UnityOneStoreStore = "OneStore";

        /// <summary>
        /// Store name of the Apple App Store in Unity IAP's <c>storeIDs</c>.
        /// </summary>
        public const string UnityAppStoreStore = "AppleAppStore";

        /// <summary>
        /// Format of a catalog file.
        /// </summary>
        public enum Format
        {
            /// <summary>This package's format: products with <c>kind</c>.</summary>
            OneSdk,
            /// <summary>Unity IAP's <c>IAPProductCatalog.json</c>: products with <c>type</c> and <c>storeIDs</c>.</summary>
            UnityIap,
        }

        /// <summary>
        /// Products read from a file, and the entries that were left out with the reason.
        /// </summary>
        public sealed class ParseResult
        {
            public Format Format;
            public readonly List<OneSdkProduct> Products = new List<OneSdkProduct>();
            public readonly List<string> Skipped = new List<string>();
        }

        /// <summary>
        /// What <see cref="Merge"/> did to the list.
        /// </summary>
        public struct MergeResult
        {
            public int Added;
            public int Updated;
            public int Unchanged;
        }

        [Serializable]
        sealed class CatalogDto
        {
            public List<ProductDto> products = new List<ProductDto>();
        }

        [Serializable]
        sealed class ProductDto
        {
            public string id;
            // JsonUtility writes enums as numbers; names keep the file readable.
            public string kind;
            public DescriptionDto defaultDescription;
            public List<DescriptionDto> translations;
            public List<PayoutDto> payouts;
            public string oneStoreId;
            public bool oneStoreMonthly;
            public string googlePlayId;
            public string appleAppStoreId;
        }

        [Serializable]
        sealed class DescriptionDto
        {
            public string locale;
            public string title;
            public string description;
        }

        [Serializable]
        sealed class PayoutDto
        {
            public string type;
            public string subtype;
            public double quantity;
            public string data;
        }

        [Serializable]
        sealed class UnityCatalogDto
        {
            public List<UnityProductDto> products = new List<UnityProductDto>();
        }

        [Serializable]
        sealed class UnityProductDto
        {
            public string id;
            public int type;
            public List<UnityStoreIdDto> storeIDs = new List<UnityStoreIdDto>();
            public UnityDescriptionDto defaultDescription;
            public List<UnityDescriptionDto> descriptions;
            public List<UnityPayoutDto> payouts;
        }

        [Serializable]
        sealed class UnityStoreIdDto
        {
            public string store;
            public string id;
        }

        [Serializable]
        sealed class UnityDescriptionDto
        {
            public int googleLocale = -1;
            public string title;
            public string description;
        }

        [Serializable]
        sealed class UnityPayoutDto
        {
            public string t;
            public string st;
            public double q;
            public string d;
        }

        static readonly Regex KindKey = new Regex("\"kind\"\\s*:");
        static readonly Regex UnityKey = new Regex("\"(type|storeIDs)\"\\s*:");
        static readonly Regex UnityEscape = new Regex(@"\\u([0-9a-fA-F]{4})");

        /// <summary>
        /// Which format <paramref name="json"/> is in: Unity IAP's when its products have <c>type</c> or
        /// <c>storeIDs</c> and no <c>kind</c>, ours otherwise.
        /// </summary>
        public static Format Detect(string json)
            => !KindKey.IsMatch(json ?? string.Empty) && UnityKey.IsMatch(json ?? string.Empty) ? Format.UnityIap : Format.OneSdk;

        /// <summary>
        /// Reads a catalog in either format. Entries without an id, or with a kind or type this catalog does not have,
        /// are skipped and listed in <see cref="ParseResult.Skipped"/>.
        /// </summary>
        /// <remarks>
        /// A store id the file leaves out is <see langword="null"/> in the result, so <see cref="Merge"/> keeps the
        /// existing value.
        /// </remarks>
        /// <exception cref="FormatException">The text is empty or not JSON.</exception>
        public static ParseResult Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The file is empty.");
            }

            var result = new ParseResult { Format = Detect(json) };
            try
            {
                if (result.Format == Format.UnityIap)
                {
                    ReadUnity(JsonUtility.FromJson<UnityCatalogDto>(json), result);
                }
                else
                {
                    ReadOwn(JsonUtility.FromJson<CatalogDto>(json), result);
                }
            }
            catch (ArgumentException e)
            {
                throw new FormatException("The file is not valid JSON: " + e.Message, e);
            }

            return result;
        }

        static void ReadOwn(CatalogDto catalog, ParseResult result)
        {
            for (var i = 0; i < (catalog?.products?.Count ?? 0); i++)
            {
                var dto = catalog.products[i];
                if (string.IsNullOrWhiteSpace(dto?.id))
                {
                    result.Skipped.Add($"Product #{i + 1}: no id.");
                    continue;
                }

                if (!TryParseKind(dto.kind, out var kind))
                {
                    result.Skipped.Add($"{dto.id.Trim()}: unknown kind \"{dto.kind}\" (Consumable, NonConsumable or Subscription).");
                    continue;
                }

                result.Products.Add(new OneSdkProduct
                {
                    id = dto.id.Trim(),
                    kind = kind,
                    defaultDescription = ToDescription(dto.defaultDescription),
                    translations = (dto.translations ?? new List<DescriptionDto>()).Where(d => d != null).Select(ToDescription).ToList(),
                    payouts = (dto.payouts ?? new List<PayoutDto>()).Where(p => p != null).Select(p => new ProductPayout
                    {
                        type = ParsePayoutType(p.type),
                        subtype = p.subtype ?? string.Empty,
                        quantity = p.quantity,
                        data = p.data ?? string.Empty,
                    }).ToList(),
                    oneStoreId = dto.oneStoreId?.Trim(),
                    oneStoreMonthly = dto.oneStoreMonthly,
                    googlePlayId = dto.googlePlayId?.Trim(),
                    appleAppStoreId = dto.appleAppStoreId?.Trim(),
                });
            }
        }

        static void ReadUnity(UnityCatalogDto catalog, ParseResult result)
        {
            for (var i = 0; i < (catalog?.products?.Count ?? 0); i++)
            {
                var dto = catalog.products[i];
                if (string.IsNullOrWhiteSpace(dto?.id))
                {
                    result.Skipped.Add($"Product #{i + 1}: no id.");
                    continue;
                }

                if (!TryFromUnityType(dto.type, out var kind))
                {
                    result.Skipped.Add($"{dto.id.Trim()}: unknown Unity IAP product type {dto.type}.");
                    continue;
                }

                result.Products.Add(new OneSdkProduct
                {
                    id = dto.id.Trim(),
                    kind = kind,
                    defaultDescription = ToDescription(dto.defaultDescription),
                    translations = (dto.descriptions ?? new List<UnityDescriptionDto>()).Where(d => d != null).Select(ToDescription).ToList(),
                    payouts = (dto.payouts ?? new List<UnityPayoutDto>()).Where(p => p != null).Select(p => new ProductPayout
                    {
                        type = ParsePayoutType(p.t),
                        subtype = p.st ?? string.Empty,
                        quantity = p.q,
                        data = p.d ?? string.Empty,
                    }).ToList(),
                    oneStoreId = UnityStoreId(dto, UnityOneStoreStore),
                    googlePlayId = UnityStoreId(dto, UnityGooglePlayStore),
                    appleAppStoreId = UnityStoreId(dto, UnityAppStoreStore),
                });
            }
        }

        static ProductDescription ToDescription(DescriptionDto dto) => new ProductDescription
        {
            locale = string.IsNullOrWhiteSpace(dto?.locale) ? ProductLocales.DefaultCode : dto.locale.Trim(),
            title = dto?.title ?? string.Empty,
            description = dto?.description ?? string.Empty,
        };

        static ProductDescription ToDescription(UnityDescriptionDto dto) => new ProductDescription
        {
            locale = ProductLocales.FromUnityIndex(dto?.googleLocale ?? -1) ?? ProductLocales.DefaultCode,
            title = Unescape(dto?.title),
            description = Unescape(dto?.description),
        };

        /// <summary>
        /// Unity IAP saves characters above 127 in titles and descriptions as <c>\uXXXX</c> text; this turns them back.
        /// </summary>
        internal static string Unescape(string text)
            => string.IsNullOrEmpty(text)
                ? string.Empty
                : UnityEscape.Replace(text, m => ((char)int.Parse(m.Groups[1].Value, NumberStyles.HexNumber)).ToString());

        static PayoutType ParsePayoutType(string name)
            => Enum.TryParse(name?.Trim(), true, out PayoutType type) && Enum.IsDefined(typeof(PayoutType), type) ? type : PayoutType.Other;

        static string UnityStoreId(UnityProductDto dto, string store)
        {
            foreach (var entry in dto.storeIDs ?? new List<UnityStoreIdDto>())
            {
                if (string.Equals(entry?.store, store, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(entry.id))
                {
                    return entry.id.Trim();
                }
            }

            return null;
        }

        /// <summary>
        /// The kind named by <paramref name="name"/>, ignoring case. Numbers are not accepted.
        /// </summary>
        internal static bool TryParseKind(string name, out ProductKind kind)
        {
            kind = default;
            var trimmed = name?.Trim();
            return !string.IsNullOrEmpty(trimmed) && !char.IsDigit(trimmed[0]) && trimmed[0] != '-'
                   && Enum.TryParse(trimmed, true, out kind) && Enum.IsDefined(typeof(ProductKind), kind);
        }

        /// <summary>
        /// The kind of a Unity IAP <c>ProductType</c> value: 0 Consumable, 1 NonConsumable, 2 Subscription.
        /// </summary>
        internal static bool TryFromUnityType(int type, out ProductKind kind)
        {
            switch (type)
            {
                case 0: kind = ProductKind.Consumable; return true;
                case 1: kind = ProductKind.NonConsumable; return true;
                case 2: kind = ProductKind.Subscription; return true;
                default: kind = default; return false;
            }
        }

        /// <summary>
        /// Merges <paramref name="imported"/> into <paramref name="target"/> by <see cref="OneSdkProduct.id"/>: an
        /// existing product is updated, a new one is added at the end.
        /// </summary>
        /// <remarks>
        /// Import adds and updates but never clears: the kind is taken from the file; a store id, the descriptions and
        /// the payouts only when the file has them; Monthly only when the file sets it. Clear values in the Product
        /// Catalog window. When <paramref name="target"/> already repeats an id, the first one is updated. Products of
        /// <paramref name="target"/> that the file does not list are kept.
        /// </remarks>
        public static MergeResult Merge(List<OneSdkProduct> target, IEnumerable<OneSdkProduct> imported)
        {
            var result = new MergeResult();
            foreach (var product in imported ?? new OneSdkProduct[0])
            {
                var id = product?.id?.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                var existing = target.Find(p => p != null && p.id?.Trim() == id);
                if (existing == null)
                {
                    target.Add(new OneSdkProduct
                    {
                        id = id,
                        kind = product.kind,
                        defaultDescription = product.defaultDescription ?? new ProductDescription(),
                        translations = product.translations ?? new List<ProductDescription>(),
                        payouts = product.payouts ?? new List<ProductPayout>(),
                        oneStoreId = product.oneStoreId ?? string.Empty,
                        oneStoreMonthly = product.oneStoreMonthly,
                        googlePlayId = product.googlePlayId ?? string.Empty,
                        appleAppStoreId = product.appleAppStoreId ?? string.Empty,
                    });
                    result.Added++;
                    continue;
                }

                var before = JsonUtility.ToJson(existing);
                existing.kind = product.kind;
                if (product.oneStoreId != null) existing.oneStoreId = product.oneStoreId;
                if (product.googlePlayId != null) existing.googlePlayId = product.googlePlayId;
                if (product.appleAppStoreId != null) existing.appleAppStoreId = product.appleAppStoreId;
                existing.oneStoreMonthly |= product.oneStoreMonthly;
                if (HasText(product))
                {
                    existing.defaultDescription = product.defaultDescription;
                    existing.translations = product.translations ?? new List<ProductDescription>();
                }

                if (product.payouts != null && product.payouts.Count > 0)
                {
                    existing.payouts = product.payouts;
                }

                if (JsonUtility.ToJson(existing) != before) result.Updated++; else result.Unchanged++;
            }

            return result;
        }

        static bool HasText(OneSdkProduct product)
            => (product.translations?.Count ?? 0) > 0
               || !string.IsNullOrEmpty(product.defaultDescription?.title)
               || !string.IsNullOrEmpty(product.defaultDescription?.description);

        /// <summary>
        /// The products in our format, indented. Every field is written, so importing the file again restores them all.
        /// </summary>
        public static string ToJson(IEnumerable<OneSdkProduct> products)
        {
            var catalog = new CatalogDto();
            foreach (var product in products ?? new OneSdkProduct[0])
            {
                if (product == null)
                {
                    continue;
                }

                catalog.products.Add(new ProductDto
                {
                    id = product.id ?? string.Empty,
                    kind = product.kind.ToString(),
                    defaultDescription = ToDto(product.defaultDescription ?? new ProductDescription()),
                    translations = (product.translations ?? new List<ProductDescription>()).Where(d => d != null).Select(ToDto).ToList(),
                    payouts = (product.payouts ?? new List<ProductPayout>()).Where(p => p != null).Select(p => new PayoutDto
                    {
                        type = p.type.ToString(),
                        subtype = p.subtype ?? string.Empty,
                        quantity = p.quantity,
                        data = p.data ?? string.Empty,
                    }).ToList(),
                    oneStoreId = product.oneStoreId ?? string.Empty,
                    oneStoreMonthly = product.oneStoreMonthly,
                    googlePlayId = product.googlePlayId ?? string.Empty,
                    appleAppStoreId = product.appleAppStoreId ?? string.Empty,
                });
            }

            return JsonUtility.ToJson(catalog, true);
        }

        static DescriptionDto ToDto(ProductDescription description) => new DescriptionDto
        {
            locale = description.locale ?? string.Empty,
            title = description.title ?? string.Empty,
            description = description.description ?? string.Empty,
        };
    }
}
