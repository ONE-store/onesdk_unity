using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Settings shared by every ONE store module: the module switches, and access to the license key (public key)
    /// issued by ONE Console.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in Project Settings > ONE store and stored as Resources/OneStoreSettings so runtime code can load it.
    /// Module specific settings, such as the In-App Purchasing products, live in their own assets on the module's
    /// page under Project Settings > ONE store.
    /// </para>
    /// <para>
    /// The license key itself is not stored in this asset: the settings page generates the obfuscated
    /// OneStoreTangle class into the project (like Unity IAP's GooglePlayTangle), and <see cref="LicenseKey"/> reads
    /// it.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "OneStoreSettings", menuName = "ONE store/Settings")]
    public sealed class OneStoreSettings : ScriptableObject
    {
        /// <summary>
        /// Name of the asset under a Resources folder, as passed to <c>Resources.Load</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string DefaultResourceName = "OneStoreSettings";

        [Tooltip("Include the In-App Purchasing module: ONE SDK dependency (onesdk-purchase-onestore), ProGuard rules and build validation.")]
        [SerializeField] bool enableInAppPurchasing = true;

        [Tooltip("Include the App License Checker module: ONE SDK dependency (onesdk-purchase-onestore, shared with In-App Purchasing) and ProGuard rules.")]
        [SerializeField] bool enableAppLicenseChecker = false;

        /// <summary>
        /// License key (public key) from the generated OneStoreTangle class.
        /// </summary>
        /// <value>
        /// the key, or <see langword="null"/> when the class is not generated or holds no key
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string LicenseKey => LicenseKeyProvider.Load();

        /// <summary>
        /// Whether a non-blank license key is available.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool HasLicenseKey => !string.IsNullOrWhiteSpace(LicenseKey);

        /// <summary>
        /// Whether the In-App Purchasing module is switched on (Modules section of Project Settings > ONE store).
        /// </summary>
        /// <value>
        /// <see langword="true"/> by default
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool EnableInAppPurchasing => enableInAppPurchasing;

        /// <summary>
        /// Whether the App License Checker module is switched on.
        /// </summary>
        /// <value>
        /// <see langword="false"/> by default
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool EnableAppLicenseChecker => enableAppLicenseChecker;

        /// <summary>
        /// Serialized property name of <see cref="EnableInAppPurchasing"/>, used by the settings page to draw its
        /// toggle.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string EnableInAppPurchasingProperty = "enableInAppPurchasing";

        /// <summary>
        /// Serialized property name of <see cref="EnableAppLicenseChecker"/>, used by the settings page to draw its
        /// toggle.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string EnableAppLicenseCheckerProperty = "enableAppLicenseChecker";

        /// <summary>
        /// Loads the settings asset from Resources.
        /// </summary>
        /// <returns>
        /// the asset, or <see langword="null"/> when no Resources/OneStoreSettings asset exists
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static OneStoreSettings Load() => Resources.Load<OneStoreSettings>(DefaultResourceName);
    }
}
