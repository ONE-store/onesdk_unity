using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// ONE store's own functions beside the store-neutral <see cref="OneSdkPurchase"/>: monthly product management, the
    /// store code and developer payload, the ONE store app's own screens (sign-in, install or update), the store that
    /// installed the app, and the App License Checker. The subscription management screen is
    /// <see cref="OneSdkPurchase.LaunchManageSubscription"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Get it from <see cref="OneSdkPurchase.GetExtensions{T}"/>, which is <see langword="null"/> when this build's
    /// store is not ONE store. It mirrors Java <c>OneSdk.purchase.storeExtensions(OneStoreExtensions.class)</c>.
    /// </para>
    /// <para>
    /// ONE store purchases and license checks need the user signed in to the ONE store app and a recent ONE store
    /// service. When that is missing, they answer "store action required" with store code 10 (sign in) or 11 (install
    /// or update). ONE SDK never opens these screens by itself for purchases: call <see cref="LaunchSignInFlow"/> or
    /// <see cref="LaunchUpdateOrInstallFlow"/>, then call again what failed. The sign-in is the user's ONE store
    /// account, the account that buys and owns apps; it is not a sign-in to the game's own account and gives the game
    /// no user identity or token.
    /// </para>
    /// <para>
    /// The license checks use the license key from Project Settings > ONE store, the same key as purchases. Each
    /// callback is called exactly once, on the Unity main thread, never inside the call itself.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class OneStoreExtensions : IStoreExtensions
    {
        readonly INativeOneStore _native;

        /// <summary>
        /// Creates the extensions over the ONE store native calls; each read of
        /// <see cref="OneSdkPurchase.GetExtensions{T}"/> makes a new one.
        /// </summary>
        /// <param name="native">the Java side, or a fake</param>
        internal OneStoreExtensions(INativeOneStore native)
        {
            _native = native;
        }

        // ------------------------------------------------------------------ purchases

        /// <summary>
        /// Cancels or resumes the automatic payment of a monthly product.
        /// </summary>
        /// <param name="autoPurchase">
        /// a <see cref="ProductType.Auto"/> purchase, as reported by <see cref="OneSdkPurchase.QueryPurchases"/> for that
        /// type; another type reports <see cref="PurchaseStatus.DeveloperError"/>
        /// </param>
        /// <param name="action">what to change</param>
        /// <param name="callback">
        /// receives the outcome, with <paramref name="autoPurchase"/> in <see cref="PurchaseResult.Purchase"/> on success.
        /// <see langword="null"/> drops the result
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="autoPurchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Connects first if the store is not connected, like every purchase call. The change shows in the next
        /// <see cref="OneSdkPurchase.QueryPurchases"/>: <see cref="PurchaseData.IsAutoRenewing"/> is <see langword="false"/>
        /// after <see cref="RecurringAction.Cancel"/>. In a build with In-App Purchasing switched off it answers
        /// <see cref="PurchaseStatus.ModuleNotInstalled"/>, like <see cref="OneSdkPurchase"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
        {
            if (autoPurchase == null)
            {
                throw new ArgumentNullException(nameof(autoPurchase));
            }

            if (OneSdk.Purchase.ModuleNotInstalled)
            {
                OneSdkPurchase.OnMainThread(callback)(NotInstalledNativePurchase.Result<PurchaseResult>("manageRecurringProduct"));
                return;
            }

            _native.ManageRecurringProduct(autoPurchase, action, OneSdkPurchase.OnMainThread(callback));
        }

        /// <summary>
        /// Fetches the store code that ONE store's server-to-server API needs.
        /// </summary>
        /// <param name="callback">receives the result and the code; the code is <see langword="null"/> on failure. <see langword="null"/> drops the result</param>
        /// <remarks>
        /// <para>
        /// In a build with In-App Purchasing switched off it answers <see cref="PurchaseStatus.ModuleNotInstalled"/>,
        /// like <see cref="OneSdkPurchase"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void FetchStoreCode(Action<PurchaseResult, string> callback)
        {
            if (OneSdk.Purchase.ModuleNotInstalled)
            {
                var result = NotInstalledNativePurchase.Result<PurchaseResult>("fetchStoreCode");
                MainThreadDispatcher.RunOnMainThread(() => callback?.Invoke(result, null));
                return;
            }

            if (callback == null)
            {
                _native.FetchStoreCode((_, __) => { });
                return;
            }

            _native.FetchStoreCode((result, code) => MainThreadDispatcher.RunOnMainThread(() => callback(result, code)));
        }

        /// <summary>
        /// Returns the developer payload set with <see cref="OneStorePurchaseOptions.DeveloperPayload"/> when the purchase
        /// was made.
        /// </summary>
        /// <param name="purchase">a purchase record from this store</param>
        /// <returns>
        /// The payload, or <see langword="null"/> if none was set.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Synchronous.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public string DeveloperPayload(PurchaseData purchase) => _native.DeveloperPayload(purchase ?? throw new ArgumentNullException(nameof(purchase)));

        // ------------------------------------------------------------------ ONE store app screens

        /// <summary>
        /// Opens the sign-in screen of the ONE store app, for a purchase or license result that asks for a store action
        /// with store code 10.
        /// </summary>
        /// <param name="callback">receives the result; <see langword="null"/> drops it</param>
        /// <remarks>
        /// <para>
        /// Call it while the game is in the foreground. It needs no store connection, key or check in progress.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — the user signed in. Call again what failed.</description></item>
        /// <item><description><c>UserCanceled</c> — the user closed the screen. Let the user try again.</description></item>
        /// <item><description><c>StoreActionRequired</c> — the ONE store app is disabled, or the ONE store service
        /// must be installed or updated first (store code 11: call
        /// <see cref="LaunchUpdateOrInstallFlow"/>).</description></item>
        /// <item><description><c>ServiceUnavailable</c> — network or store service error or timeout. Try again later.</description></item>
        /// <item><description><c>DeveloperError</c> — a wrong argument. Fix the integration.</description></item>
        /// <item><description><c>Error</c> — any other failure, including a Java result this plugin could not read.
        /// Try again later; if it repeats, report <see cref="OneStoreResult.ErrorCode"/>.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void LaunchSignInFlow(Action<OneStoreResult> callback) => _native.LaunchSignInFlow(OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Opens the screen that installs or updates the ONE store service, for a purchase or license result that asks
        /// for a store action with store code 11.
        /// </summary>
        /// <param name="callback">receives the result; <see langword="null"/> drops it</param>
        /// <remarks>
        /// <para>
        /// Call it while the game is in the foreground. Results are the same as for <see cref="LaunchSignInFlow"/>,
        /// with <c>Ok</c> once the ONE store service is installed or updated; then call again what failed.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) => _native.LaunchUpdateOrInstallFlow(OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Returns the store that installed the app, for example to hide ONE store sign-in when Google Play installed
        /// it.
        /// </summary>
        /// <returns>
        /// <see cref="Purchase.StoreType.OneStore"/>, <see cref="Purchase.StoreType.Vending"/> (Google Play),
        /// <see cref="Purchase.StoreType.Etc"/> (another store), or <see cref="Purchase.StoreType.Unknown"/> (installed
        /// with adb or from a file, or not readable)
        /// </returns>
        /// <remarks>
        /// <para>
        /// Synchronous: reads the installer package name on the calling thread and needs no store connection. When
        /// ONE store developer mode is on, it returns <see cref="Purchase.StoreType.OneStore"/> whatever installed the
        /// app, so a test build behaves like a ONE store install.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public StoreType StoreType() => _native.StoreType();

        // ------------------------------------------------------------------ App License Checker

        /// <summary>
        /// Checks that the user owns the app, accepting a valid cached answer so offline users can keep playing.
        /// </summary>
        /// <param name="callback">receives the result; <see langword="null"/> drops it</param>
        /// <remarks>
        /// <para>
        /// Call it while the game is in the foreground, preferably during loading: the check may show a sign-in or
        /// install screen, and on the Android side it can block the main thread for up to ten seconds. A check made
        /// while the same kind of check is still running is joined to it, and both callbacks receive the same result.
        /// </para>
        /// <para>
        /// The key is the license key from Project Settings > ONE store; without one the check answers
        /// <c>DeveloperError</c>. <paramref name="callback"/> is called exactly once, on the Unity main thread.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Licensed</c> — the user owns the app. Continue; verify
        /// <see cref="LicenseResult.License"/> and <see cref="LicenseResult.Signature"/> on your server if
        /// needed.</description></item>
        /// <item><description><c>NotLicensed</c> — the user does not own the app, or the license signature did not
        /// verify (wrong key). Guide the user to buy, or limit features.</description></item>
        /// <item><description><c>UserCanceled</c> — the user closed the sign-in or install screen that the check
        /// opened. Let the user try again.</description></item>
        /// <item><description><c>StoreActionRequired</c> — the ONE store app is disabled or too old. Ask the user to
        /// enable or update it.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — network or store service error or timeout. Try again later.</description></item>
        /// <item><description><c>DeveloperError</c> — no license key, or the check ran while the app was in the
        /// background. Fix the integration.</description></item>
        /// <item><description><c>Error</c> — any other failure, including a Java result this plugin could not read.
        /// Try again later; if it repeats, report <see cref="LicenseResult.ErrorCode"/>.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        /// <seealso cref="StrictQueryLicense"/>
        public void QueryLicense(Action<LicenseResult> callback) => _native.QueryLicense(false, OneSdk.LicenseKey, OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Checks the license with the store's server every time; without the server the user cannot continue.
        /// </summary>
        /// <param name="callback">receives the result; <see langword="null"/> drops it</param>
        /// <remarks>
        /// <para>
        /// The same as <see cref="QueryLicense"/>, except that a cached answer is never used:
        /// <see cref="LicenseStatus.ServiceUnavailable"/> whenever the server cannot be reached.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        /// <seealso cref="QueryLicense"/>
        public void StrictQueryLicense(Action<LicenseResult> callback) => _native.QueryLicense(true, OneSdk.LicenseKey, OneSdkPurchase.OnMainThread(callback));
    }
}
