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
    /// Besides the results listed on each method, every call with a callback can report:
    /// </para>
    /// <list type="bullet">
    /// <item><description><c>ModuleNotInstalled</c> — In-App Purchasing is switched off for this build. Hide the shop.</description></item>
    /// <item><description><c>NotInitialized</c> — ONE SDK failed to start before the first scene; the log says why.</description></item>
    /// <item><description><c>FeatureNotSupported</c> — the game runs in the Unity Editor or on a platform other than Android. Hide the shop.</description></item>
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
        /// <item><description><c>StoreActionRequired</c> — the ONE store app must be installed, updated or enabled. Resolve it with <see cref="OneStoreExtensions.LaunchUpdateOrInstallFlow"/>, then connect again.</description></item>
        /// <item><description><c>ServiceUnavailable</c> — the store did not answer in time, the network failed, or <see cref="Disconnect"/> was called meanwhile. Retry later.</description></item>
        /// <item><description><c>FeatureNotSupported</c> — the store cannot be used here. Hide the shop.</description></item>
        /// <item><description><c>DeveloperError</c> — check the integration.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void Connect(Action<PurchaseResult> callback) => _native.Connect(OnMainThread(callback));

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
            => _native.QueryProductDetails(productIds ?? new string[0], type, OnMainThread(callback));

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

            _native.Purchase(purchaseParams, OnMainThread(callback));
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
            => _native.QueryPurchases(type, OnMainThread(callback));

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
        /// The game cannot cancel a subscription itself; it opens this screen instead. It mirrors Java
        /// <c>OneSdk.purchase.launchManageSubscription</c>, a store-neutral call: it needs no store connection and has
        /// no result. A record the store cannot read opens the list. A ONE store monthly product
        /// (<see cref="ProductType.Auto"/>) is not managed here; use <see cref="OneStoreExtensions.ManageRecurringProduct"/>.
        /// In the Unity Editor and on platforms other than Android nothing happens.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void LaunchManageSubscription(PurchaseData purchase = null) => _native.LaunchManageSubscription(purchase);

        /// <summary>
        /// ONE store's own functions (subscriptions, store code, sign-in and update screens, install source, license
        /// check), or <see langword="null"/> when this build's store is not ONE store.
        /// </summary>
        /// <remarks>
        /// <para>
        /// It is also <see langword="null"/> in the Unity Editor, on platforms other than Android, and when neither
        /// In-App Purchasing nor App License Checker is switched on. Each read asks the Java side again and returns a
        /// new object.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public OneStoreExtensions OneStoreExtensions => _native.HasOneStoreExtensions ? new OneStoreExtensions(_native) : null;

        static PurchaseData Require(PurchaseData purchase)
            => purchase ?? throw new ArgumentNullException(nameof(purchase));

        /// <summary>
        /// Wraps a callback so that it runs on the Unity main thread; a null callback becomes one that drops the value.
        /// </summary>
        internal static Action<T> OnMainThread<T>(Action<T> callback)
            => callback == null ? (Action<T>)(_ => { }) : value => MainThreadDispatcher.RunOnMainThread(() => callback(value));
    }
}
