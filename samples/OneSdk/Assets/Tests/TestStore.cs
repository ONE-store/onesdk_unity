#if UNITY_EDITOR
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using Sample.OneStore.Purchasing;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The store ONE SDK's editor store answers as in this editor, and what it answers with there, so a test expects that
    /// store's product ids, prices and error codes rather than ONE store's.
    /// </summary>
    /// <remarks>
    /// The store follows the build, as on a device: Apple App Store when the active build target is iOS, Google Play with
    /// the scripting define <c>ONESDK_STORE_GOOGLEPLAY</c>, ONE store otherwise. The values are the editor store's: every
    /// product costs 1,000 won, which ONE store sends as bare digits and the other two format with the symbol.
    /// </remarks>
    public static class TestStore
    {
#if UNITY_IOS
        /// <summary>The store's name, for the reason a ONE store only test is skipped.</summary>
        public const string Name = "Apple App Store";

        /// <summary>Whether this is a ONE store build.</summary>
        public static readonly bool IsOneStore = false;

        /// <summary>A product's price as the store sends it.</summary>
        public const string PriceText = "₩1,000";

        /// <summary>A product's price as the shop shows it on a button or chip.</summary>
        public const string PriceLabel = "₩1,000";

        /// <summary>The error code of <see cref="EditorScenario.NetworkError"/>, as the notice shows it.</summary>
        public const string NetworkErrorCode = "APPSTORE-networkError";
#elif ONESDK_STORE_GOOGLEPLAY
        /// <summary>The store's name, for the reason a ONE store only test is skipped.</summary>
        public const string Name = "Google Play";

        /// <summary>Whether this is a ONE store build.</summary>
        public static readonly bool IsOneStore = false;

        /// <summary>A product's price as the store sends it.</summary>
        public const string PriceText = "₩1,000";

        /// <summary>A product's price as the shop shows it on a button or chip.</summary>
        public const string PriceLabel = "₩1,000";

        /// <summary>The error code of <see cref="EditorScenario.NetworkError"/>, as the notice shows it.</summary>
        public const string NetworkErrorCode = "GOOGLEPLAY-12";
#else
        /// <summary>The store's name, for the reason a ONE store only test is skipped.</summary>
        public const string Name = "ONE store";

        /// <summary>Whether this is a ONE store build.</summary>
        public static readonly bool IsOneStore = true;

        /// <summary>A product's price as the store sends it.</summary>
        public const string PriceText = "1000";

        /// <summary>A product's price as the shop shows it on a button or chip.</summary>
        public const string PriceLabel = "1000 KRW";

        /// <summary>The error code of <see cref="EditorScenario.NetworkError"/>, as the notice shows it.</summary>
        public const string NetworkErrorCode = "ONESTORE-1009";
#endif

        /// <summary>
        /// The id this store knows the catalog product <paramref name="catalogId"/> by — the id
        /// <see cref="EditorStore.Own"/> takes and <see cref="EditorStore.LastManagedSubscription"/> gives.
        /// </summary>
        public static string Id(string catalogId) => new CatalogIds(OneSdkProducts.Load()).ToStore(catalogId);

        /// <summary>
        /// How many catalog products this store sells. An iOS build leaves out the ONE store monthly product.
        /// </summary>
        public static int SoldCount
        {
            get
            {
                OneSdkProducts catalog = OneSdkProducts.Load();
                return catalog.Ids(ProductType.Inapp).Length + catalog.Ids(ProductType.Subs).Length + catalog.Ids(ProductType.Auto).Length;
            }
        }

        /// <summary>
        /// Skips the calling test outside a ONE store build, for what only ONE store has: the sign-in and update screens
        /// and the license check.
        /// </summary>
        public static void RequireOneStore(string what)
        {
            if (!IsOneStore)
            {
                Assert.Ignore($"{what} exists only in a ONE store build; this editor builds for {Name}.");
            }
        }
    }
}
#endif
