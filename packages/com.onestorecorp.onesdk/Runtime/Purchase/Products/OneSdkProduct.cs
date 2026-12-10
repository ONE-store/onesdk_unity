using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// One product of the <see cref="OneSdkProducts"/> catalog: its id and kind, its name and description in each
    /// language, what it grants, and the values that differ on ONE store, Google Play or the Apple App Store.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in the Product Catalog window (Window > ONE store > Product Catalog). The fields are public so the window
    /// and JSON import can fill them; game code reads <see cref="StoreProductId"/>, <see cref="Type"/>,
    /// <see cref="Description"/> and <see cref="Payouts"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [Serializable]
    public sealed class OneSdkProduct
    {
        /// <summary>
        /// Product id. Every store uses it unless <see cref="oneStoreId"/>, <see cref="googlePlayId"/> or
        /// <see cref="appleAppStoreId"/> is set.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string id;

        /// <summary>
        /// Kind of the product, which gives its <see cref="Type"/> and whether it is consumed.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductKind kind;

        /// <summary>
        /// Name and description in the default language, used when no translation matches.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductDescription defaultDescription = new ProductDescription();

        /// <summary>
        /// Name and description in other languages, one per language.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public List<ProductDescription> translations = new List<ProductDescription>();

        /// <summary>
        /// What the game grants for the product; see <see cref="Payouts"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public List<ProductPayout> payouts = new List<ProductPayout>();

        /// <summary>
        /// The product's id in ONE store when it differs from <see cref="id"/>; empty otherwise.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string oneStoreId;

        /// <summary>
        /// Whether ONE store sells this <see cref="ProductKind.Subscription"/> as its legacy monthly product
        /// (<see cref="ProductType.Auto"/>). A Google Play build queries it as a subscription; an Apple App Store build leaves
        /// it out, since the Apple App Store has no such product.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool oneStoreMonthly;

        /// <summary>
        /// The product's id in Google Play when it differs from <see cref="id"/>; empty otherwise.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string googlePlayId;

        /// <summary>
        /// The product's id in the Apple App Store (App Store Connect) when it differs from <see cref="id"/>; empty otherwise.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string appleAppStoreId;

        static readonly ProductPayout[] NoPayouts = new ProductPayout[0];

        /// <summary>
        /// The product's id in the store this build is for: <see cref="appleAppStoreId"/> in an iOS build (in the editor, when
        /// the active build target is iOS), <see cref="googlePlayId"/> in a Google Play build (scripting define
        /// <c>ONESDK_STORE_GOOGLEPLAY</c>), <see cref="oneStoreId"/> in a ONE store build, or <see cref="id"/> when that
        /// one is empty.
        /// </summary>
        /// <value>
        /// the trimmed id, or an empty string when the product has no id at all
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string StoreProductId => StoreIdFor(OneSdkProducts.CurrentStore);

        /// <summary>
        /// The store's product type to query this product with: <see cref="ProductType.Inapp"/> for
        /// <see cref="ProductKind.Consumable"/> and <see cref="ProductKind.NonConsumable"/>, <see cref="ProductType.Subs"/>
        /// for <see cref="ProductKind.Subscription"/>, and <see cref="ProductType.Auto"/> for a subscription with
        /// <see cref="oneStoreMonthly"/> in a ONE store or iOS build. An iOS build does not sell such a product, so
        /// <see cref="OneSdkProducts"/> leaves it out there.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductType Type => TypeFor(OneSdkProducts.CurrentStore);

        /// <summary>
        /// What the game grants for the product, in the order of the catalog.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public IReadOnlyList<ProductPayout> Payouts => (IReadOnlyList<ProductPayout>)payouts ?? NoPayouts;

        /// <summary>
        /// The name and description to show for <paramref name="locale"/>.
        /// </summary>
        /// <param name="locale">a language code such as <c>ko-KR</c>; <c>ko_KR</c> also works, and case does not
        /// matter</param>
        /// <returns>
        /// the description of exactly that language; otherwise the first one of the same language in another region
        /// (<c>ko</c> of <c>ko-KR</c>); otherwise <see cref="defaultDescription"/>. Never <see langword="null"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductDescription Description(string locale)
        {
            var fallback = defaultDescription ?? new ProductDescription();
            var wanted = Normalize(locale);
            if (wanted.Length == 0)
            {
                return fallback;
            }

            foreach (var candidate in Candidates())
            {
                if (Normalize(candidate.locale) == wanted)
                {
                    return candidate;
                }
            }

            var language = Language(wanted);
            foreach (var candidate in Candidates())
            {
                if (Language(Normalize(candidate.locale)) == language)
                {
                    return candidate;
                }
            }

            return fallback;
        }

        /// <summary>
        /// The id in <paramref name="store"/>, falling back to <see cref="id"/>.
        /// </summary>
        internal string StoreIdFor(ProductStore store)
        {
            var storeId = store == ProductStore.GooglePlay ? googlePlayId : store == ProductStore.AppleAppStore ? appleAppStoreId : oneStoreId;
            var chosen = string.IsNullOrWhiteSpace(storeId) ? id : storeId;
            return chosen?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// <see cref="Type"/> in <paramref name="store"/>.
        /// </summary>
        internal ProductType TypeFor(ProductStore store)
        {
            switch (kind)
            {
                case ProductKind.Subscription:
#pragma warning disable 618 // Auto is obsolete for new products; existing monthly products are still queried with it.
                    return oneStoreMonthly && store != ProductStore.GooglePlay ? ProductType.Auto : ProductType.Subs;
#pragma warning restore 618
                default:
                    return ProductType.Inapp;
            }
        }

        /// <summary>
        /// Whether <paramref name="store"/> sells the product: every store but the Apple App Store, which has no
        /// <see cref="ProductType.Auto"/> product.
        /// </summary>
        internal bool IsSoldIn(ProductStore store)
        {
#pragma warning disable 618 // Auto is obsolete for new products; it marks the monthly products the Apple App Store does not have.
            return store != ProductStore.AppleAppStore || TypeFor(store) != ProductType.Auto;
#pragma warning restore 618
        }

        IEnumerable<ProductDescription> Candidates()
        {
            if (defaultDescription != null)
            {
                yield return defaultDescription;
            }

            foreach (var translation in translations ?? new List<ProductDescription>())
            {
                if (translation != null)
                {
                    yield return translation;
                }
            }
        }

        /// <summary>
        /// <paramref name="locale"/> trimmed, lower case, with <c>_</c> as <c>-</c>.
        /// </summary>
        internal static string Normalize(string locale) => (locale ?? string.Empty).Trim().Replace('_', '-').ToLowerInvariant();

        static string Language(string normalized)
        {
            var dash = normalized.IndexOf('-');
            return dash < 0 ? normalized : normalized.Substring(0, dash);
        }
    }
}
