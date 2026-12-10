using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// ONE store test store to purchase against, written to AndroidManifest as the <c>onestore:dev_option</c> meta-data.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Written only into Development Builds; a release build never carries it.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum DevOption
    {
        /// <summary>
        /// Production store. No meta-data is written.
        /// </summary>
        None = -1,
        /// <summary>
        /// ONE store Korea test store (<c>onestore_00</c>).
        /// </summary>
        Korea = 0,
        /// <summary>
        /// ONE store Global test store (<c>onestore_01</c>).
        /// </summary>
        Global = 1,
    }

    /// <summary>
    /// In-App Purchasing settings: automatic sign-in and update handling, test store and the ONE store monthly products.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in Project Settings &gt; ONE store &gt; In-App Purchasing and stored as Resources/OneStorePurchasingSettings.
    /// The license key is not here; it is in the shared OneStoreSettings asset. Products themselves are in the Unity IAP
    /// Catalog: a product whose ONE store ID differs from its catalog ID has a <c>OneStore</c> store ID there, and only
    /// what the catalog cannot say (which products are monthly) is kept here.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "OneStorePurchasingSettings", menuName = "ONE store/Purchasing Settings")]
    public sealed class OneStorePurchasingSettings : ScriptableObject
    {
        /// <summary>
        /// Name of the asset under Resources that <see cref="Load"/> reads.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string DefaultResourceName = "OneStorePurchasingSettings";

        [Tooltip("On RESULT_NEED_LOGIN / RESULT_NEED_UPDATE, automatically show the sign-in or update screen and retry the original request once on success. " +
                 "When off, the failure is reported and the app handles it through IOneStoreExtensions.")]
        [SerializeField] bool autoHandleLoginAndUpdate;

        [Tooltip("Test store for purchase testing. Injected into AndroidManifest only for Development Builds and automatically excluded from release builds.")]
        [SerializeField] DevOption devOption = DevOption.None;

        [Tooltip("ONE store product IDs of the legacy monthly (auto) products. Edited in ONE store Overrides on the In-App Purchasing page.")]
        [SerializeField] List<string> monthlyProductIds = new List<string>();

        /// <summary>
        /// Serialized name of the monthly product list, for editor tooling.
        /// </summary>
        internal const string MonthlyProductIdsProperty = nameof(monthlyProductIds);

        /// <summary>
        /// Whether the store shows ONE store's sign-in or install/update screen by itself when a request needs it, and
        /// retries the request once after the screen succeeds.
        /// </summary>
        /// <remarks>
        /// <para>
        /// When off, the failure reaches the game, which resolves it through
        /// <see cref="IOneStoreExtensions.LaunchSignInFlow"/> or <see cref="IOneStoreExtensions.LaunchUpdateOrInstallFlow"/>.
        /// Read once, when <see cref="OneStorePurchasing.Register(bool)"/> creates the store.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public bool AutoHandleLoginAndUpdate => autoHandleLoginAndUpdate;

        /// <summary>
        /// Test store written into Development Builds.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public DevOption DevOption => devOption;

        /// <summary>
        /// ONE store product IDs of the legacy monthly (<c>auto</c>) products, trimmed and without empty IDs or repeats.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The IDs are ONE store IDs: the catalog ID, or the product's <c>OneStore</c> store ID in the Unity IAP Catalog
        /// when it has one. Read once, when <see cref="OneStorePurchasing.Register(bool)"/> creates the store: the store
        /// queries and buys these as ONE SDK <c>ProductType.Auto</c> and the rest of the Subscriptions as <c>Subs</c>.
        /// Unity IAP sees a monthly product as a Subscription.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public IReadOnlyCollection<string> MonthlyProductIds =>
            new HashSet<string>((monthlyProductIds ?? new List<string>()).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()));

        /// <summary>
        /// The monthly list as stored, for editor tooling (ONE store Overrides).
        /// </summary>
        internal List<string> EditableMonthlyProductIds => monthlyProductIds ?? (monthlyProductIds = new List<string>());

        /// <summary>
        /// Loads the settings asset from Resources.
        /// </summary>
        /// <returns>
        /// The settings, or <see langword="null"/> when the asset does not exist yet; opening Project Settings &gt; ONE
        /// store &gt; In-App Purchasing creates it.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static OneStorePurchasingSettings Load() => Resources.Load<OneStorePurchasingSettings>(DefaultResourceName);

        /// <summary>
        /// Returns the <c>onestore:dev_option</c> meta-data value of a test store.
        /// </summary>
        /// <param name="option">the test store</param>
        /// <returns>
        /// "onestore_00" or "onestore_01", or <see langword="null"/> for <see cref="UnityIap.DevOption.None"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string ToDevOptionValue(DevOption option)
        {
            return option == DevOption.None ? null : $"onestore_{(int)option:00}";
        }
    }
}
