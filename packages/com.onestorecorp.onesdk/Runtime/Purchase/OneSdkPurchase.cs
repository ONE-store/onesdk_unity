using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Store-neutral in-app purchases, used as <c>OneSdk.Purchase</c>; mirrors Java <c>OneSdk.purchase</c> one to one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Use it when the game calls ONE SDK directly instead of through Unity IAP. Typical use: <see cref="Connect"/>, then
    /// <see cref="QueryPurchases"/> to handle purchases that were never confirmed, <see cref="QueryProductDetails"/> for
    /// the shop, <see cref="Purchase"/> on a buy button, then grant the item and <see cref="Consume"/> or
    /// <see cref="Acknowledge"/> it. Purchases that finish outside a Purchase call arrive through
    /// <see cref="PurchasesUpdated"/>.
    /// </para>
    /// <para>
    /// Before you call it: nothing. The plugin starts ONE SDK before the first scene and configures this object with the
    /// license key from Project Settings &gt; ONE store and its own purchases-updated listener. Every request connects to
    /// the store by itself, and a lost connection is restored by the next request.
    /// </para>
    /// <para>
    /// Each callback is called exactly once, on the Unity main thread, in a frame after the call; a
    /// <see langword="null"/> callback drops the result. Failures are reported through
    /// <see cref="PurchaseStatus"/>; only a missing required argument throws.
    /// </para>
    /// <para>
    /// With Auto Login / Update on (Project Settings &gt; ONE store, ONE store build), a <c>StoreActionRequired</c> result
    /// with store code 10 or 11 from <see cref="Connect"/>, <see cref="QueryProductDetails"/>, <see cref="QueryPurchases"/>
    /// or <see cref="Purchase"/> first shows the ONE store sign-in or install/update screen; after it succeeds the call is
    /// made once more and the callback gets that result. If the screen does not succeed, the callback gets the original
    /// failure.
    /// </para>
    /// <para>
    /// Besides the results listed on each method, every call with a callback can report:
    /// </para>
    /// <list type="bullet">
    /// <item><description><c>ModuleNotInstalled</c> — In-App Purchasing is switched off for this build. Hide the shop.</description></item>
    /// <item><description><c>NotInitialized</c> — ONE SDK failed to start before the first scene; the log says why.</description></item>
    /// <item><description><c>FeatureNotSupported</c> — the game runs on a platform other than Android and iOS, or in the Unity Editor with <see cref="EditorStore.Enabled"/> off. Hide the shop.</description></item>
    /// <item><description><c>Error</c> — the Java result could not be read. Try again later.</description></item>
    /// </list>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// OneSdk.Purchase.QueryProductDetails(new[] { "gem_100" }, ProductType.Inapp, products =>
    /// {
    ///     if (!products.IsOk || products.ProductDetails.Count == 0) return;
    ///     OneSdk.Purchase.Purchase(new PurchaseParams(products.ProductDetails[0]), result =>
    ///     {
    ///         if (!result.IsOk || result.Purchase.State != PurchaseState.Purchased) return;
    ///         GrantGems(result.Purchase);
    ///         OneSdk.Purchase.Consume(result.Purchase, consumed => { });
    ///     });
    /// });
    /// </code>
    /// </example>
    /// <seealso cref="PurchaseStatus"/>
    public sealed class OneSdkPurchase
    {
        INativePurchase _native;

        /// <summary>
        /// Creates the purchase API over one native implementation; <see cref="OneSdk.Purchase"/> does this once per run.
        /// </summary>
        /// <param name="native">the Java side, or a no-op or fake</param>
        internal OneSdkPurchase(INativePurchase native)
        {
            _native = native;
        }

        /// <summary>
        /// The Java side. Tests swap in a fake.
        /// </summary>
        internal INativePurchase Native
        {
            get => _native;
            set => _native = value;
        }

        /// <summary>
        /// Whether In-App Purchasing is switched off for this Android build, so that the purchase calls of the store's
        /// own functions answer ModuleNotInstalled too.
        /// </summary>
        internal bool ModuleNotInstalled => _native is NotInstalledNativePurchase;

        /// <summary>
        /// Raised for purchases that finished outside a <see cref="Purchase"/> call: bought outside the game, or a pending
        /// payment that completed later.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Raised on the Unity main thread, once per update. Handle what arrives like a purchase result: grant, then
        /// confirm. The result of a Purchase call never arrives here. Updates that arrive while nothing is subscribed are
        /// dropped; <see cref="QueryPurchases"/> returns those purchases until they are confirmed.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public event Action<PurchasesResult> PurchasesUpdated;

        /// <summary>
        /// Whether a StoreActionRequired result of <see cref="Connect"/>, <see cref="QueryProductDetails"/>,
        /// <see cref="QueryPurchases"/> or <see cref="Purchase"/> is handed to <see cref="StoreActionScreen"/> before it
        /// reaches the game. <see cref="OneSdk.ConfigurePurchase"/> sets it from the settings.
        /// </summary>
        internal bool AutoHandleLoginAndUpdate { get; set; }

        /// <summary>
        /// Shows the screen a StoreActionRequired result asks for; registered by the store assembly that has such screens
        /// (ONE store), so it is <see langword="null"/> in a Google Play build.
        /// </summary>
        /// <remarks>
        /// Returns false when it does not handle the result. Otherwise it calls the second argument once, on the main
        /// thread: true after the screen succeeded, false after it did not, having rewritten the result to report.
        /// </remarks>
        internal static Func<ResultBase, Action<bool>, bool> StoreActionScreen;

        /// <summary>
        /// Whether <see cref="Configure"/> has run in this session.
        /// </summary>
        internal bool IsConfigured { get; private set; }

        /// <summary>
        /// Java configure(PurchaseConfig): the license key and this object's PurchasesUpdated listener.
        /// </summary>
        internal void Configure(string publicKey)
        {
            _native.Configure(publicKey, result => MainThreadDispatcher.RunOnMainThread(() => PurchasesUpdated?.Invoke(result)));
            IsConfigured = true;
        }

        /// <summary>
        /// Connects to the store and reports when purchases are ready to use.
        /// </summary>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Optional: every other call connects by itself. Call it at start to learn whether the store can be used before
        /// showing the shop. If already connected, the result is <c>Ok</c> at once; if a connection is in progress, the
        /// result is that connection's.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — ready. Query products and unconfirmed purchases.</description></item>
        /// <item><description><c>StoreActionRequired</c> — the ONE store app must be installed, updated or enabled. Resolve it with <c>OneStoreExtensions.LaunchUpdateOrInstallFlow</c>, then connect again.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — the store did not answer in time, the network failed, or <see cref="Disconnect"/> was called meanwhile. Retry later.</description></item>
        /// <item><description><c>FeatureNotSupported</c> — the store cannot be used here. Hide the shop.</description></item>
        /// <item><description><c>DeveloperError</c> — check the integration.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Connect(Action<PurchaseResult> callback) => Request(cb => _native.Connect(cb), callback);

        /// <summary>
        /// Releases the store connection now.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Calls that are waiting for the store, including a purchase on screen, end at once with
        /// <c>ServiceUnavailable</c>. The next call, or <see cref="Connect"/>, connects again; <see cref="PurchasesUpdated"/>
        /// keeps working. Nothing happens if not connected.
        /// </para>
        /// <para>
        /// Call it only when the game will not use purchases again. If the user pays on a store screen that stays open after
        /// the call, the result does not reach the game; <see cref="QueryPurchases"/> returns the purchase after
        /// reconnecting.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Disconnect() => _native.Disconnect();

        /// <summary>
        /// Looks up products to show in the shop.
        /// </summary>
        /// <param name="productIds">ids registered in the store, not empty; <see langword="null"/> is treated as empty</param>
        /// <param name="type">the type the ids are registered with</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — the products found; ids the store does not sell are left out.</description></item>
        /// <item><description><c>FeatureNotSupported</c> — the store does not have the type. Hide that part of the shop.</description></item>
        /// <item><description><c>StoreActionRequired</c> — resolve it in the ONE store app (see <see cref="PurchaseStatus.StoreActionRequired"/>), then retry.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — retry later.</description></item>
        /// <item><description><c>DeveloperError</c> — the id list was empty.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
        {
            var ids = productIds ?? new string[0];
            Request<ProductDetailsResult>(cb => _native.QueryProductDetails(ids, type, cb), callback);
        }

        /// <summary>
        /// Opens the store's payment screen over the game's activity, or changes a subscription when
        /// <paramref name="purchaseParams"/> carries <see cref="PurchaseParams.SubscriptionUpdate"/>.
        /// </summary>
        /// <param name="purchaseParams">what to buy; <see cref="PurchaseParams.ProductDetails"/> must be set</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <exception cref="ArgumentException"><paramref name="purchaseParams"/> or its ProductDetails is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Use it when the user taps a buy button. The result arrives only here, never through
        /// <see cref="PurchasesUpdated"/>, and exactly once even if the activity is destroyed meanwhile. If the process
        /// dies, <see cref="QueryPurchases"/> returns the purchase at the next start.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — <see cref="PurchaseResult.Purchase"/> holds the record. Grant the item, then <see cref="Consume"/> or <see cref="Acknowledge"/> it.</description></item>
        /// <item><description><c>UserCanceled</c> — do nothing.</description></item>
        /// <item><description><c>PurchaseInProgress</c> — another purchase has not finished. Ignore it.</description></item>
        /// <item><description><c>ItemAlreadyOwned</c> — find the purchase with <see cref="QueryPurchases"/> and confirm it.</description></item>
        /// <item><description><c>PaymentFailed</c> — ask the user to check the payment method.</description></item>
        /// <item><description><c>PurchaseNotAllowed</c> — do not offer a retry.</description></item>
        /// <item><description><c>StoreActionRequired</c> — resolve it in the ONE store app, then buy again.</description></item>
        /// <item><description><c>SignatureInvalid</c> — do not grant.</description></item>
        /// <item><description>any other status — as described on <see cref="PurchaseStatus"/>.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
        {
            if (purchaseParams?.ProductDetails == null)
            {
                throw new ArgumentException("PurchaseParams with ProductDetails is required", nameof(purchaseParams));
            }

            Request<PurchaseResult>(cb => _native.Purchase(purchaseParams, cb), callback);
        }

        /// <summary>
        /// Confirms a consumable purchase after granting it, so the user can buy it again.
        /// </summary>
        /// <param name="purchase">a purchase record from this store</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Whether a product is consumable is the game's decision. A purchase left unconfirmed is refunded by ONE store
        /// after three days.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — consumed.</description></item>
        /// <item><description><c>ItemNotOwned</c> — already consumed or refunded. Query the purchases again.</description></item>
        /// <item><description><c>DeveloperError</c> — the purchase is a subscription; use <see cref="Acknowledge"/>.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — retry later; the purchase stays unconfirmed.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback)
            => _native.Consume(Require(purchase), OnMainThread(callback));

        /// <summary>
        /// Confirms a non-consumable or subscription purchase after granting it; the purchase stays owned.
        /// </summary>
        /// <param name="purchase">a purchase record from this store</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — acknowledged.</description></item>
        /// <item><description><c>ItemNotOwned</c> — the purchase is no longer owned. Query the purchases again.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — retry later; the purchase stays unconfirmed.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback)
            => _native.Acknowledge(Require(purchase), OnMainThread(callback));

        /// <summary>
        /// Returns the purchases of one type that the user owns and that are not consumed: unconfirmed purchases,
        /// non-consumables and active subscriptions.
        /// </summary>
        /// <param name="type">the type to return</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Call it at start to handle purchases that were never confirmed. It is also the "restore purchases" of ONE store,
        /// which keeps purchases on its servers: query each type the game sells.
        /// </para>
        /// <para>
        /// Results:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — the purchases, possibly none.</description></item>
        /// <item><description><c>FeatureNotSupported</c> — the store does not have the type.</description></item>
        /// <item><description><c>StoreActionRequired</c> — resolve it in the ONE store app, then retry.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — retry later.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
            => Request<PurchasesResult>(cb => _native.QueryPurchases(type, cb), callback);

        /// <summary>
        /// Restores the user's purchases for a "Restore purchases" button: every purchase the user owns that is not
        /// consumed, of every product type the store has.
        /// </summary>
        /// <param name="callback">receives the purchases, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// The same call works on every store, so the button needs no platform check. On iOS it first syncs with the App
        /// Store (<c>AppStore.sync()</c>), which may show the Apple App Store sign-in sheet, then queries; ONE store and Google
        /// Play keep purchases on their servers, so there it only queries. Handle what arrives as at start: grant what is
        /// not granted yet, then confirm what is unconfirmed.
        /// </para>
        /// <para>
        /// Call it only from a user action. At start, call <see cref="QueryPurchases"/> for each type instead; it never
        /// shows a sheet.
        /// </para>
        /// <para>
        /// It is a Unity-layer call: the Java and Swift APIs have no restore, and this one is built from
        /// <see cref="QueryPurchases"/> for each type (and, on iOS, <c>AppStoreExtensions.RestorePurchases</c>).
        /// </para>
        /// <para>
        /// Results, with <see cref="ResultBase.Operation"/> <c>"restorePurchases"</c>:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>Ok</c> — <see cref="PurchasesResult.Purchases"/> holds the purchases of every type, possibly none. A type the store does not have is skipped, and so is a failure of ONE store's legacy monthly type (<see cref="ProductType.Auto"/>), with a warning in the log.</description></item>
        /// <item><description><c>UserCanceled</c> — iOS: the user closed the Apple App Store sign-in sheet.</description></item>
        /// <item><description><c>FeatureNotSupported</c> — the store has none of the types, or the game runs where purchases do not.</description></item>
        /// <item><description>any other status — the first failing step's, as described on <see cref="QueryPurchases"/>.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// restoreButton.onClick.AddListener(() => OneSdk.Purchase.RestorePurchases(result =>
        /// {
        ///     if (result.IsOk) result.Purchases.ForEach(GrantAndConfirm);
        /// }));
        /// </code>
        /// </example>
        public void RestorePurchases(Action<PurchasesResult> callback)
        {
            var step = RestoreStep;
            if (step == null)
            {
                QueryForRestore(0, null, null, callback);
                return;
            }

            step(synced =>
            {
                if (synced == null || synced.IsOk)
                {
                    QueryForRestore(0, null, null, callback);
                }
                else
                {
                    callback?.Invoke(ForRestore(synced, new List<PurchaseData>()));
                }
            });
        }

#pragma warning disable 0618 // ONE store monthly products are restored too
        static readonly ProductType[] RestoreTypes = { ProductType.Inapp, ProductType.Subs, ProductType.Auto };
#pragma warning restore 0618

        /// <summary>
        /// Queries <see cref="RestoreTypes"/> one after another from <paramref name="index"/>, gathering the purchases of
        /// the types that answer Ok and skipping those the store does not have and a failed monthly type; stops at the
        /// first other failure.
        /// </summary>
        void QueryForRestore(int index, PurchasesResult firstOk, PurchasesResult lastUnsupported, Action<PurchasesResult> callback)
        {
            if (index == RestoreTypes.Length)
            {
                var found = firstOk ?? lastUnsupported ?? new PurchasesResult { Status = PurchaseStatus.FeatureNotSupported };
                callback?.Invoke(ForRestore(found, found.Purchases));
                return;
            }

            QueryPurchases(RestoreTypes[index], result =>
            {
                if (result.IsOk)
                {
                    if (firstOk == null)
                    {
                        firstOk = result;
                    }
                    else
                    {
                        firstOk.Purchases.AddRange(result.Purchases);
                    }
                }
                else if (result.Status == PurchaseStatus.FeatureNotSupported)
                {
                    lastUnsupported = result;
                }
#pragma warning disable 0618
                else if (RestoreTypes[index] == ProductType.Auto)
#pragma warning restore 0618
                {
                    // The legacy monthly type is one most apps no longer sell; its failure does not hide the other types.
                    OneSdkLogger.Warning("[OneSdk] RestorePurchases skipped the monthly type: {0}", result);
                }
                else
                {
                    callback?.Invoke(ForRestore(result, new List<PurchaseData>()));
                    return;
                }

                QueryForRestore(index + 1, firstOk, lastUnsupported, callback);
            });
        }

        static PurchasesResult ForRestore(ResultBase from, List<PurchaseData> purchases) => new PurchasesResult
        {
            Status = from.Status,
            Store = from.Store,
            Operation = "restorePurchases",
            StoreCode = from.StoreCode,
            StoreCodeName = from.StoreCodeName,
            Message = from.Message,
            ErrorCode = from.ErrorCode,
            Hint = from.Hint,
            Purchases = purchases ?? new List<PurchaseData>(),
        };

        /// <summary>
        /// What <see cref="RestorePurchases"/> does before it queries: registered by the store assembly whose store must
        /// sync first (Apple App Store), and <see langword="null"/> elsewhere. It hands its result to the given action once, on
        /// the main thread, or <see langword="null"/> when there was nothing to do.
        /// </summary>
        internal static Action<Action<ResultBase>> RestoreStep;

        /// <summary>
        /// Opens the store's subscription management screen over the game's activity, where the user cancels a
        /// subscription or changes its payment method.
        /// </summary>
        /// <param name="purchase">
        /// a subscription from <see cref="QueryPurchases"/> to open that subscription, or <see langword="null"/> to show
        /// the list of the user's subscriptions
        /// </param>
        /// <remarks>
        /// <para>
        /// The game cannot cancel a subscription itself; it opens this screen instead, for example from a "Manage
        /// subscription" button. The same call works in every store build: ONE store opens the screen in the ONE store
        /// app, Google Play in the Play Store app. It needs no store connection and has no result; a change the user
        /// makes reaches the game through <see cref="QueryPurchases"/> or <see cref="PurchasesUpdated"/>.
        /// </para>
        /// <para>
        /// A record the store cannot read (from another store, or rebuilt without the store's original JSON) opens the
        /// list. A ONE store monthly product (<see cref="ProductType.Auto"/>) is not managed here; use the ONE store
        /// extensions' <c>ManageRecurringProduct</c>. In the Unity Editor no screen opens: the editor store keeps the
        /// subscription in <see cref="EditorStore.LastManagedSubscription"/> and writes a line to the log. On platforms
        /// other than Android and iOS nothing happens. If no app on the device can open the screen, a warning is
        /// written to the log.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// OneSdk.Purchase.LaunchManageSubscription(subscription);   // or no argument for the list
        /// </code>
        /// </example>
        public void LaunchManageSubscription(PurchaseData purchase = null) => _native.LaunchManageSubscription(purchase);

        /// <summary>
        /// This build's store's own functions, or <see langword="null"/> when this build's store is not the one
        /// <typeparamref name="T"/> belongs to.
        /// </summary>
        /// <typeparam name="T">the store's extensions type, for example <c>OneStoreExtensions</c></typeparam>
        /// <remarks>
        /// <para>
        /// It is also <see langword="null"/> when the store's package is not installed and on platforms other than
        /// Android and iOS. In the Unity Editor the editor store answers instead, while <see cref="EditorStore.Enabled"/>
        /// is true and this build's store is the one <typeparamref name="T"/> belongs to. Each call asks the Java side again and returns a new object.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public T GetExtensions<T>() where T : class, IStoreExtensions => StoreExtensionsRegistry.Get<T>();

        static PurchaseData Require(PurchaseData purchase)
            => purchase ?? throw new ArgumentNullException(nameof(purchase));

        /// <summary>
        /// Wraps a callback so that it runs on the Unity main thread; a null callback becomes one that drops the value.
        /// </summary>
        /// <summary>
        /// Sends a request and delivers its result on the main thread, first letting <see cref="TryRecover{T}"/> take over
        /// a StoreActionRequired result.
        /// </summary>
        /// <param name="send">calls the Java side with the callback it is given; called again for the one retry</param>
        /// <param name="callback">the game's callback, or <see langword="null"/></param>
        void Request<T>(Action<Action<T>> send, Action<T> callback) where T : ResultBase
        {
            send(OnMainThread<T>(result =>
            {
                if (!TryRecover(result, () => send(OnMainThread(callback)), callback))
                {
                    callback?.Invoke(result);
                }
            }));
        }

        /// <summary>
        /// When automatic handling is on and a store that has a screen for it is registered, hands a StoreActionRequired
        /// result to <see cref="StoreActionScreen"/>: on success the request runs once more and its result goes to the
        /// game as is; otherwise the game gets the result as the screen left it. Returns true when the result was taken
        /// over.
        /// </summary>
        bool TryRecover<T>(T result, Action retry, Action<T> report) where T : ResultBase
        {
            var screen = StoreActionScreen;
            if (!AutoHandleLoginAndUpdate || screen == null || result == null || result.Status != PurchaseStatus.StoreActionRequired)
            {
                return false;
            }

            return screen(result, succeeded =>
            {
                if (succeeded)
                {
                    retry();
                }
                else
                {
                    report?.Invoke(result);
                }
            });
        }

        internal static Action<T> OnMainThread<T>(Action<T> callback)
            => callback == null ? (Action<T>)(_ => { }) : value => MainThreadDispatcher.RunOnMainThread(() => callback(value));
    }
}
