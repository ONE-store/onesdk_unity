using UnityEngine;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// ONE store test store that a Development Build is pointed at, written into AndroidManifest as
    /// <c>onestore:dev_option</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Written only into Development Builds of the ONE store build; a release build never carries it.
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
    /// Settings shared by every ONE SDK module: the module switches, the ONE store test store, and access to the
    /// stores' public keys.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in Project Settings > ONE store and stored as Resources/OneSdkSettings so runtime code can load it.
    /// Module specific settings, such as the In-App Purchasing products, live in their own assets on the module's
    /// page under Project Settings > ONE store.
    /// </para>
    /// <para>
    /// The keys themselves are not stored in this asset: the store pages generate the obfuscated classes OneStoreTangle
    /// and GooglePlayTangle into the project (like Unity IAP's GooglePlayTangle), and <see cref="LicenseKey"/> and
    /// <see cref="GooglePlayKey"/> read them.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "OneSdkSettings", menuName = "ONE store/Settings")]
    public sealed class OneSdkSettings : ScriptableObject
    {
        /// <summary>
        /// Name of the asset under a Resources folder, as passed to <c>Resources.Load</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string DefaultResourceName = "OneSdkSettings";

        [Tooltip("Include In-App Purchasing: the store adapter of this build (onesdk-purchase-onestore or onesdk-purchase-googleplay), ProGuard rules and build validation.")]
        [SerializeField] bool enableInAppPurchasing = true;

        [Tooltip("Include the App License Checker (ONE store builds only): ONE SDK dependency (onesdk-purchase-onestore) and ProGuard rules.")]
        [SerializeField] bool enableAppLicenseChecker = false;

        [Tooltip("ONE store test store for purchase testing. Injected into AndroidManifest only for Development Builds of the ONE store build.")]
        [SerializeField] DevOption devOption = DevOption.None;

        [Tooltip("On RESULT_NEED_LOGIN / RESULT_NEED_UPDATE, automatically show the ONE store sign-in or install/update screen and retry the original request once on success (ONE store build only). " +
                 "When off, the failure reaches the game, which resolves it through OneStoreExtensions.")]
        [SerializeField] bool autoHandleLoginAndUpdate;

        [Tooltip("StoreKit configuration file (.storekit), relative to the project folder, that iOS simulator builds set in the Xcode scheme so that purchases run against its test products. Empty leaves the scheme as it is.")]
        [SerializeField] string storeKitConfiguration = "";

        /// <summary>
        /// ONE store license key (public key) from the generated OneStoreTangle class. Purchases verify signatures with it
        /// when it is set; the App License Checker needs it.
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
        /// Google Play public key (Play Console license key) from the generated GooglePlayTangle class. Purchases verify
        /// signatures with it when it is set.
        /// </summary>
        /// <value>
        /// the key, or <see langword="null"/> when the class is not generated or holds no Google Play key
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string GooglePlayKey => LicenseKeyProvider.LoadGooglePlay();

        /// <summary>
        /// Whether a non-blank Google Play public key is available.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool HasGooglePlayKey => !string.IsNullOrWhiteSpace(GooglePlayKey);

        /// <summary>
        /// ONE store test store written into Development Builds of the ONE store build.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public DevOption DevOption => devOption;

        /// <summary>
        /// Whether <see cref="OneStoreCorp.Sdk.Purchase.OneSdkPurchase"/> shows ONE store's sign-in or install/update
        /// screen by itself when Connect, QueryProductDetails, QueryPurchases or Purchase answers StoreActionRequired with
        /// store code 10 or 11, and retries that call once after the screen succeeds.
        /// </summary>
        /// <value>
        /// <see langword="false"/> by default: the failure reaches the game, which calls
        /// <c>OneStoreExtensions.LaunchSignInFlow</c> or <c>LaunchUpdateOrInstallFlow</c> itself
        /// </value>
        /// <remarks>
        /// <para>
        /// Read once, when ONE SDK starts before the first scene. Has no effect in a Google Play build.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public bool AutoHandleLoginAndUpdate => autoHandleLoginAndUpdate;

        /// <summary>
        /// StoreKit configuration file (<c>.storekit</c>) that iOS simulator builds copy next to the Xcode project and set
        /// as the StoreKit configuration of the Unity-iPhone scheme, so that an app run from Xcode buys the file's test
        /// products instead of App Store products.
        /// </summary>
        /// <value>
        /// the path relative to the project folder (the folder that holds Assets), with forward slashes; empty by
        /// default, which leaves the scheme as it is
        /// </value>
        /// <remarks>
        /// <para>
        /// Used only by the editor when it builds for the iOS simulator SDK. Device builds keep the App Store sandbox.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public string StoreKitConfiguration => storeKitConfiguration ?? string.Empty;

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
        /// Serialized property name of <see cref="DevOption"/>, used by the ONE store page to draw its popup.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string DevOptionProperty = "devOption";

        /// <summary>
        /// Serialized property name of <see cref="AutoHandleLoginAndUpdate"/>, used by the ONE store page to draw its
        /// toggle.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string AutoHandleLoginAndUpdateProperty = "autoHandleLoginAndUpdate";

        /// <summary>
        /// Serialized property name of <see cref="StoreKitConfiguration"/>, used by the In-App Purchasing page to show and
        /// change the file.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string StoreKitConfigurationProperty = "storeKitConfiguration";

        /// <summary>
        /// Converts the test store into the <c>onestore:dev_option</c> manifest value.
        /// </summary>
        /// <param name="option">the test store</param>
        /// <returns>
        /// "onestore_00" or "onestore_01", or <see langword="null"/> for <see cref="Sdk.DevOption.None"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string ToDevOptionValue(DevOption option) => option == Sdk.DevOption.None ? null : $"onestore_{(int)option:00}";

        /// <summary>
        /// Loads the settings asset from Resources.
        /// </summary>
        /// <returns>
        /// the asset, or <see langword="null"/> when no Resources/OneSdkSettings asset exists
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static OneSdkSettings Load() => Resources.Load<OneSdkSettings>(DefaultResourceName);
    }
}
