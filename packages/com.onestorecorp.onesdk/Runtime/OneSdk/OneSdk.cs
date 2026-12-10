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
    /// A feature reaches a store only on an Android or iOS player whose build includes its module. In the Unity
    /// Editor, while <see cref="EditorStore.Enabled"/> is true, the editor store answers <see cref="Purchase"/> from
    /// the Product Catalog, and the own functions of this build's store (<see cref="OneSdkPurchase.GetExtensions{T}"/>)
    /// too. On other platforms, and in the editor with the editor store off, nothing reaches a store: calls without a
    /// result do nothing, calls with a result answer <see cref="PurchaseStatus.FeatureNotSupported"/>, and the store's
    /// own functions are <see langword="null"/>. On a device, a purchase call whose module is not in the build answers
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
    /// public class OneSdkBootstrap : MonoBehaviour
    /// {
    ///     void Start()
    ///     {
    ///         OneSdk.SetDebugLog(Debug.isDebugBuild);
    ///
    ///         // null on iOS, and in the editor unless ONE store is the build's store: nothing to check then.
    ///         OneSdk.Purchase.GetExtensions&lt;OneStoreExtensions&gt;()?.QueryLicense(OnLicense);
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
    ///             var oneStore = OneSdk.Purchase.GetExtensions&lt;OneStoreExtensions&gt;();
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
        internal static Func<OneSdkSettings> SettingsSource = OneSdkSettings.Load;

        /// <summary>
        /// Whether ONE SDK has been started in this run.
        /// </summary>
        /// <value>
        /// <see langword="true"/> after a successful <see cref="Initialize"/>, which the plugin runs before the first scene
        /// loads. Also <see langword="true"/> in the editor and on players other than Android and iOS, where starting does nothing.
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
        /// missing OneSdkSettings asset is logged as an error too, and purchases are then left unconfigured.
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
                OneSdkLogger.Debug("[OneSdk] Started ONE SDK.");
            }
            catch (Exception e)
            {
                OneSdkLogger.Error("[OneSdk] ONE SDK could not be started: {0}", e.Message);
                return;
            }

            var settings = SettingsSource();
            if (settings == null)
            {
                // The Android build refuses to run without the asset, so this is a hole in that check. Say so: purchase is
                // not configured, so ONE SDK answers every purchase call with DeveloperError, and the license check has no
                // key and answers DeveloperError too.
                OneSdkLogger.Error("[OneSdk] OneSdkSettings not found in Resources: purchase was not configured, so every purchase call ends with DeveloperError, and the license check has no key. Open Project Settings > ONE store.");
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
        /// The same switch as <see cref="OneSdkLogger.SetDebugLogEnabled"/>; see there for when to call it.
        /// </para>
        /// <para>
        /// <b>Turn it off before shipping.</b> It prints request and response bodies and purchase identifiers.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void SetDebugLog(bool enabled) => OneSdkLogger.SetDebugLogEnabled(enabled);

        static INativeOneSdk CreateNative()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativeOneSdk();
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosNativeOneSdk();
#else
            return new NoopNativeOneSdk();
#endif
        }

        static INativePurchase CreateNativePurchase()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativePurchase();
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosNativePurchase();
#elif UNITY_EDITOR
            return EditorStore.Enabled ? new EditorNativePurchase() : (INativePurchase)new NoopNativePurchase();
#else
            return new NoopNativePurchase();
#endif
        }

        /// <summary>
        /// Whether <see cref="ConfigurePurchase"/> makes <see cref="Purchase"/> answer ModuleNotInstalled itself when In-App
        /// Purchasing is switched off: on an Android player only. There a build with App License Checker on keeps the Java
        /// purchase module, which would answer DeveloperError because it was never configured. The iOS build links no
        /// purchase module and its Swift side answers ModuleNotInstalled itself, and the editor store ignores the switch.
        /// Tests set it.
        /// </summary>
        internal static bool AnswerSwitchedOffPurchase = OnAndroidPlayer;

#if UNITY_ANDROID && !UNITY_EDITOR
        const bool OnAndroidPlayer = true;
#else
        const bool OnAndroidPlayer = false;
#endif

        /// <summary>
        /// Configures <see cref="Purchase"/> once, right after <see cref="Initialize"/>, with this build's store key (the ONE
        /// store license key, or the Google Play public key in a Google Play build), the PurchasesUpdated listener and the
        /// Auto Login / Update switch. Skipped when the In-App Purchasing module is switched off, since the build then has no purchase
        /// module to configure; on an Android player <see cref="Purchase"/> then answers ModuleNotInstalled without calling
        /// Java (<see cref="AnswerSwitchedOffPurchase"/>).
        /// </summary>
        /// <param name="settings">the project settings, or <see langword="null"/> when the asset is missing (skipped)</param>
        internal static void ConfigurePurchase(OneSdkSettings settings)
        {
            if (!IsInitialized || Purchase.IsConfigured || settings == null)
            {
                return;
            }

            if (!settings.EnableInAppPurchasing)
            {
                if (AnswerSwitchedOffPurchase)
                {
                    Purchase.Native = new NotInstalledNativePurchase();
                }

                return;
            }

            Purchase.AutoHandleLoginAndUpdate = settings.AutoHandleLoginAndUpdate;
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                // Apple App Store needs no key: StoreKit verifies the transactions.
                Purchase.Configure(null);
                OneSdkLogger.Debug("[OneSdk] Configured OneSdk.purchase (Apple App Store, no key needed).");
#elif ONESDK_STORE_GOOGLEPLAY
                Purchase.Configure(settings.GooglePlayKey);
                OneSdkLogger.Debug("[OneSdk] Configured OneSdk.purchase (Google Play public key {0}).", settings.HasGooglePlayKey ? "set" : "missing");
#else
                Purchase.Configure(settings.LicenseKey);
                OneSdkLogger.Debug("[OneSdk] Configured OneSdk.purchase (license key {0}).", settings.HasLicenseKey ? "set" : "missing");
#endif
            }
            catch (Exception e)
            {
                OneSdkLogger.Error("[OneSdk] OneSdk.purchase could not be configured: {0}", e.Message);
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
            SettingsSource = OneSdkSettings.Load;
            AnswerSwitchedOffPurchase = OnAndroidPlayer;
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
