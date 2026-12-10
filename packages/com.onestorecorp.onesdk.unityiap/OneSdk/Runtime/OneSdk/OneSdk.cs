using System;
using UnityEngine;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// C# entry point of ONE SDK: purchases, with ONE store's own functions, the app license check and the ONE store
    /// app's screens among them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It mirrors the Java class <c>com.onestorecorp.onesdk.OneSdk</c> one to one and does not depend on Unity IAP. The
    /// Unity IAP custom store is a separate package on top of it; a game can also call it directly.
    /// </para>
    /// <para>
    /// The plugin starts ONE SDK by itself before the first scene loads, so a game does not call <see cref="Initialize"/>.
    /// It also configures <see cref="Purchase"/> with the license key entered in Project Settings > ONE store when
    /// In-App Purchasing is switched on there, and keeps the key for the license check.
    /// </para>
    /// <para>
    /// A feature works only on an Android player whose build includes its module. In the editor and on other
    /// platforms nothing reaches a store: calls without a result do nothing, and calls with a result answer
    /// <see cref="PurchaseStatus.FeatureNotSupported"/>; ONE store's own functions
    /// (<see cref="OneSdkPurchase.OneStoreExtensions"/>) are <see langword="null"/> there, as in a build whose store
    /// is not ONE store. On Android, a purchase call whose module is not in the build answers
    /// <c>ModuleNotInstalled</c>, and one made before ONE SDK started answers <c>NotInitialized</c>.
    /// </para>
    /// <para>
    /// Every callback and event of the feature properties is delivered on the Unity main thread, never inside the
    /// call that started it.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// using OneStoreCorp.Sdk;
    /// using OneStoreCorp.Sdk.Purchase;
    /// using UnityEngine;
    ///
    /// public class OneStoreBootstrap : MonoBehaviour
    /// {
    ///     void Start()
    ///     {
    ///         OneSdk.SetDebugLog(Debug.isDebugBuild);
    ///
    ///         // null when this build's store is not ONE store (and in the editor): nothing to check then.
    ///         OneSdk.Purchase.OneStoreExtensions?.QueryLicense(OnLicense);
    ///     }
    ///
    ///     void OnLicense(LicenseResult result)
    ///     {
    ///         if (result.IsLicensed)
    ///         {
    ///             return;
    ///         }
    ///
    ///         if (result.Status == LicenseStatus.StoreActionRequired &amp;&amp; result.StoreCode == 10)
    ///         {
    ///             // Store code 10: the user must sign in to the ONE store app first.
    ///             var oneStore = OneSdk.Purchase.OneStoreExtensions;
    ///             oneStore.LaunchSignInFlow(signIn =>
    ///             {
    ///                 if (signIn.IsOk)
    ///                 {
    ///                     oneStore.QueryLicense(OnLicense);
    ///                 }
    ///             });
    ///             return;
    ///         }
    ///
    ///         Debug.LogWarning("License check failed: " + result);
    ///     }
    /// }
    /// </code>
    /// </example>
    public static class OneSdk
    {
        static INativeOneSdk _native;
        static OneSdkPurchase _purchase;

        /// <summary>
        /// ONE store purchases: products, purchases and ONE store's own functions, the license check among them (Java
        /// <c>OneSdk.purchase</c>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// Created on first access and kept for the rest of the run.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static OneSdkPurchase Purchase => _purchase ?? (_purchase = new OneSdkPurchase(CreateNativePurchase()));

        /// <summary>
        /// The license key from Project Settings > ONE store, as <see cref="Initialize"/> read it, or <see langword="null"/>
        /// before <see cref="Initialize"/> and without the settings asset. The license check passes it to Java with every
        /// call; Java has no setter for it.
        /// </summary>
        internal static string LicenseKey { get; private set; }

        /// <summary>
        /// The Java side. Tests swap in a fake.
        /// </summary>
        internal static INativeOneSdk Native
        {
            get => _native ?? (_native = CreateNative());
            set => _native = value;
        }

        /// <summary>
        /// Where <see cref="Initialize"/> reads the settings that configure <see cref="Purchase"/> and hold the license key.
        /// Tests swap in their own.
        /// </summary>
        internal static Func<OneStoreSettings> SettingsSource = OneStoreSettings.Load;

        /// <summary>
        /// Whether ONE SDK has been started in this run.
        /// </summary>
        /// <value>
        /// <see langword="true"/> after a successful <see cref="Initialize"/>, which the plugin runs before the first scene
        /// loads. Also <see langword="true"/> in the editor and on non-Android players, where starting does nothing.
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static bool IsInitialized { get; private set; }

        /// <summary>
        /// Starts ONE SDK with the application context (Java <c>OneSdk.initialize</c>), then configures <see cref="Purchase"/>
        /// with the license key from Project Settings > ONE store and keeps the key for the license check.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The plugin calls it before the first scene loads, so a game does not need to. Once it has succeeded, later
        /// calls do nothing.
        /// </para>
        /// <para>
        /// Never throws: a failed start is logged as an error and <see cref="IsInitialized"/> stays
        /// <see langword="false"/>, so the next call tries again and, once it succeeds, configures purchases too. A
        /// missing OneStoreSettings asset is logged as an error too, and purchases are then left unconfigured.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            try
            {
                Native.Initialize();
                IsInitialized = true;
                OneStoreLogger.Debug("[OneSdk] Started ONE SDK.");
            }
            catch (Exception e)
            {
                OneStoreLogger.Error("[OneSdk] ONE SDK could not be started: {0}", e.Message);
                return;
            }

            var settings = SettingsSource();
            if (settings == null)
            {
                // The Android build refuses to run without the asset, so this is a hole in that check. Say so: purchase is
                // not configured, so ONE SDK answers every purchase call with DeveloperError, and the license check has no
                // key and answers DeveloperError too.
                OneStoreLogger.Error("[OneSdk] OneStoreSettings not found in Resources: purchase was not configured, so every purchase call ends with DeveloperError, and the license check has no key. Open Project Settings > ONE store.");
            }

            LicenseKey = settings?.LicenseKey;
            ConfigurePurchase(settings);
        }

        /// <summary>
        /// Turns the debug log on or off on both sides of JNI: this plugin's flow log and ONE SDK's, which also covers
        /// the ONE store SDKs it wraps.
        /// </summary>
        /// <param name="enabled"><see langword="true"/> to write the debug log; off by default</param>
        /// <remarks>
        /// <para>
        /// The same switch as <see cref="OneStoreLogger.SetDebugLogEnabled"/>; see there for when to call it.
        /// </para>
        /// <para>
        /// <b>Turn it off before shipping.</b> It prints request and response bodies and purchase identifiers.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void SetDebugLog(bool enabled) => OneStoreLogger.SetDebugLogEnabled(enabled);

        static INativeOneSdk CreateNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativeOneSdk();
#else
            return new NoopNativeOneSdk();
#endif
        }

        static INativePurchase CreateNativePurchase()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativePurchase();
#else
            return new NoopNativePurchase();
#endif
        }

        /// <summary>
        /// Configures <see cref="Purchase"/> once, right after <see cref="Initialize"/>, with the license key and the PurchasesUpdated
        /// listener. Skipped when the In-App Purchasing module is switched off, since the build then has no purchase
        /// module to configure.
        /// </summary>
        /// <param name="settings">the project settings, or <see langword="null"/> when the asset is missing (skipped)</param>
        internal static void ConfigurePurchase(OneStoreSettings settings)
        {
            if (!IsInitialized || Purchase.IsConfigured || settings == null || !settings.EnableInAppPurchasing)
            {
                return;
            }

            try
            {
                Purchase.Configure(settings.LicenseKey);
                OneStoreLogger.Debug("[OneSdk] Configured OneSdk.purchase (license key {0}).", settings.HasLicenseKey ? "set" : "missing");
            }
            catch (Exception e)
            {
                OneStoreLogger.Error("[OneSdk] OneSdk.purchase could not be configured: {0}", e.Message);
            }
        }

        /// <summary>
        /// Clears the cached state, because with domain reload off statics survive between Play sessions in the editor.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsInitialized = false;
            LicenseKey = null;
            SettingsSource = OneStoreSettings.Load;
            _native = null;
            _purchase = null;
        }

        /// <summary>
        /// Starts ONE SDK and configures purchases before any game script runs.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeBeforeFirstScene() => Initialize();
    }
}
