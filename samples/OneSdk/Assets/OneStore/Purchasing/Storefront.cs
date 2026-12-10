using System;
using System.Collections.Generic;
using UnityEngine;
using OneStoreCorp.Sdk;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// The purchase entry point the game calls. One instance lives in the scene (the Bootstrap object), and the
    /// game knows only this component's methods and events.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The actual plugin calls live in <see cref="OneSdkPurchaseFlow"/> (a single file), and the editor goes through
    /// them too: there ONE SDK's <c>EditorStore</c> answers <c>OneSdk.Purchase</c> from the Product Catalog, so the
    /// same calls run with the Play button as on a device. Pick how a request ends in code (tests do this) with
    /// <c>EditorStore.Next</c>, <c>EditorStore.Own</c> and <c>EditorStore.Delay</c>.
    /// </para>
    /// <para>
    /// Nothing here touches game state (coins, characters, saves). It only forwards results as events, all raised on
    /// the Unity main thread. Not thread-safe; call it from the main thread.
    /// </para>
    /// </remarks>
    public sealed class Storefront : MonoBehaviour
    {
        /// <summary>
        /// The store connection state changed.
        /// </summary>
        public event Action<StoreConnection> ConnectionChanged;
        /// <summary>
        /// The product list arrived (prices and titles included). The shop draws its cards from this.
        /// </summary>
        public event Action<IReadOnlyList<StoreProduct>> ProductsChanged;
        /// <summary>
        /// A payment completed. The game grants, then calls <see cref="Confirm"/>. Restored pending orders arrive here too.
        /// </summary>
        public event Action<PurchaseResult> PurchasePending;
        /// <summary>
        /// The consume/acknowledge finished. The argument is the purchaseToken.
        /// </summary>
        public event Action<string> PurchaseConfirmed;
        /// <summary>
        /// A purchase failed. The arguments are the product ID (null when unknown) and the error.
        /// </summary>
        public event Action<string, StoreError> PurchaseFailed;
        /// <summary>
        /// Result of a pending-purchase fetch: the active subscriptions and the number of unconfirmed consumable
        /// orders. Each unconfirmed order also arrives separately as <see cref="PurchasePending"/>.
        /// </summary>
        public event Action<IReadOnlyList<SubscriptionInfo>, int> PurchasesFetched;
        /// <summary>
        /// A connect, product fetch or pending-purchase fetch failed, or the ONE store sign-in or update screen shown
        /// to recover from any request (a purchase included) did not succeed.
        /// </summary>
        public event Action<StoreError> PurchasesFetchFailed;
        /// <summary>
        /// <see cref="SetMonthlyRecurring"/> finished; true when the store accepted the change. The debug screen
        /// re-reads the subscriptions on success, because the change shows only in the next fetch.
        /// </summary>
        public event Action<bool> MonthlyRecurringChanged;
        /// <summary>
        /// The Apple App Store handed over a promoted purchase: a product the user tapped on the game's App Store page.
        /// The argument is its product ID. Nothing is bought yet; when the game is ready it calls
        /// <see cref="TakePromotedPurchase"/> and buys the product with <see cref="Purchase"/>, as a tap in the shop
        /// would. Raised once the product list has arrived, and only in an Apple App Store build.
        /// </summary>
        public event Action<string> PromotedPurchaseArrived;

        readonly List<StoreProduct> _products = new List<StoreProduct>();
        readonly List<SubscriptionInfo> _subscriptions = new List<SubscriptionInfo>();
        OneSdkPurchaseFlow _iap;
        int _inFlight;
        bool _initialized;

        /// <summary>
        /// The most recently fetched product list. Empty before the first fetch.
        /// </summary>
        public IReadOnlyList<StoreProduct> Products => _products;
        /// <summary>
        /// The subscriptions the most recent fetch reported (the same list <see cref="PurchasesFetched"/> carried), for a
        /// screen that opens after the fetch. Empty before the first fetch.
        /// </summary>
        public IReadOnlyList<SubscriptionInfo> Subscriptions => _subscriptions;
        /// <summary>
        /// A purchase or fetch is in flight. The shop disables its buttons while this is true.
        /// </summary>
        public bool Busy => _inFlight > 0;
        public StoreConnection Connection { get; private set; } = StoreConnection.Idle;

        /// <summary>
        /// The promoted purchase waiting to be bought (<see cref="PromotedPurchaseArrived"/>), or <see langword="null"/>.
        /// It stays until <see cref="TakePromotedPurchase"/>, so a game in the middle of a run can buy it afterwards.
        /// </summary>
        public string PromotedProductId { get; private set; }

        /// <summary>
        /// Snapshot for the debug screen. Built fresh on every read.
        /// </summary>
        public StorefrontStatus Status
        {
            get
            {
                return _iap != null ? _iap.Snapshot() : new StorefrontStatus
                {
                    Connection = Connection, Log = new List<LogEntry>(), PendingTokens = new List<string>(),
                    Purchases = new List<PurchaseRecord>(), StoreCode = string.Empty,
                };
            }
        }

        /// <summary>
        /// Call once at app start; later calls do nothing. It chains connect -> product fetch -> pending-purchase fetch.
        /// </summary>
        /// <param name="korean">true for Korean catalog badge text; the game (GameText) decides the language and passes it in</param>
        public void Initialize(bool korean)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            ConfigureSdkLogging();
            _iap = new OneSdkPurchaseFlow(this, korean);
            _iap.Begin();
        }

        /// <summary>
        /// Turns the SDK's logging up before the first store call.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This has to run before the first purchase call, not after: the interesting failures (a missing license
        /// key, a store that will not bind, a product list that comes back empty) all happen during registration and
        /// connection, and a log level set afterwards would miss exactly those.
        /// </para>
        /// <para>
        /// <c>OneSdk.SetDebugLog</c> lives in <c>OneStoreCorp.Sdk</c>, the core every build of the plugin has, whichever
        /// store it is for. So this is deliberately not reached through a store's extensions: an app that only checks
        /// licenses would otherwise have no way to raise the log level at all. A licensing-only app makes this same call
        /// at its own entry point; nothing here is purchasing's.
        /// </para>
        /// <para>
        /// One call covers both sides of JNI (the switch is forwarded to the Java SDK's own logger), so there is no
        /// second thing to turn on.
        /// </para>
        /// <para>
        /// This sample leaves it on in every build, release included, because the whole point of the sample is that
        /// you can watch what the SDK does: <c>adb logcat -s Unity</c> is how its behavior gets checked on a device,
        /// and a release build is the only build the store will accept a real purchase from.
        /// </para>
        /// <para>
        /// A shipping game wants the opposite. Detailed logging prints request and response bodies, and the store
        /// app's own logs carry a sign-in token in clear text, so gate the call:
        /// </para>
        /// <code>
        /// #if DEVELOPMENT_BUILD || UNITY_EDITOR
        ///     OneSdk.SetDebugLog(true);
        /// #endif
        /// </code>
        /// </remarks>
        static void ConfigureSdkLogging()
        {
            OneSdk.SetDebugLog(true);
        }

        /// <summary>
        /// Fetches the product list again; a pending-purchase fetch follows automatically. Does nothing while the
        /// store is not connected.
        /// </summary>
        public void RefreshProducts()
        {
            _iap?.FetchProducts();
        }

        /// <summary>
        /// Requests a purchase. The result is <see cref="PurchasePending"/> or <see cref="PurchaseFailed"/>, also when the
        /// store first asks for a sign-in or update and that screen fails.
        /// </summary>
        public void Purchase(string productId)
        {
            _iap?.Purchase(productId);
        }

        /// <summary>
        /// Returns <see cref="PromotedProductId"/> and clears it, so one promotion is bought once.
        /// </summary>
        public string TakePromotedPurchase()
        {
            string productId = PromotedProductId;
            PromotedProductId = null;
            return productId;
        }

        /// <summary>
        /// Call after granting. Consumables are consumed, subscriptions acknowledged. The result is
        /// <see cref="PurchaseConfirmed"/>, or <see cref="PurchaseFailed"/> when the token is not a known pending order.
        /// </summary>
        /// <param name="token">the purchase token from <see cref="PurchaseResult.Token"/></param>
        public void Confirm(string token)
        {
            _iap?.Confirm(token);
        }

        /// <summary>
        /// Restores purchases: re-receives active subscriptions and unconfirmed consumable orders. Coin packs that
        /// were already consumed do not come back. Reconnects first when the store is not connected.
        /// </summary>
        public void Restore()
        {
            _iap?.Restore();
        }

        /// <summary>
        /// The Restore button: restores purchases the way <see cref="Restore"/> does, but through the store-neutral
        /// RestorePurchases, which on iOS first syncs with the Apple App Store and may show its sign-in sheet. Other refreshes
        /// (opening the shop, coming back from the store, Retry) use <see cref="Restore"/>.
        /// </summary>
        public void RestorePurchases()
        {
            _iap?.RestorePurchases();
        }

        /// <summary>
        /// Opens the store's subscription manager. Re-read the state with <see cref="Restore"/> once the user returns.
        /// </summary>
        /// <param name="productId">subscription whose own page to open, or <see langword="null"/> for the list of all of them</param>
        /// <remarks>
        /// The subscription's purchase data and token from the last fetch go along. A product not currently
        /// subscribed opens the list too.
        /// </remarks>
        public void OpenSubscriptionManagement(string productId = null)
        {
            _iap?.OpenSubscriptionManagement(productId);
        }

        /// <summary>
        /// Cancels or resumes the automatic payment of a monthly (legacy auto) product. The result is
        /// <see cref="MonthlyRecurringChanged"/>; call <see cref="Restore"/> afterwards to see the new state. ONE store
        /// only: a Google Play build logs why it did nothing and reports false.
        /// </summary>
        /// <param name="token">the monthly purchase's token from <see cref="SubscriptionInfo.Token"/></param>
        /// <param name="recurring">true to resume the automatic payment, false to cancel it from the next billing date</param>
        public void SetMonthlyRecurring(string token, bool recurring)
        {
            _iap?.SetMonthlyRecurring(token, recurring);
        }

        // ---- Debug screen actions. The game's own flow never needs these; they exercise one store call each. ----

        /// <summary>
        /// Connects to the store again after <see cref="Disconnect"/>, or when a connection failed.
        /// </summary>
        public void Connect()
        {
            _iap?.Connect();
        }

        /// <summary>
        /// Ends the store connection. Every later call reports NotConnected until <see cref="Connect"/>.
        /// </summary>
        public void Disconnect()
        {
            _iap?.Disconnect();
        }

        /// <summary>
        /// Shows the ONE store sign-in; the result is a log line. A Google Play build only logs that there is none.
        /// </summary>
        public void SignIn()
        {
            _iap?.SignIn();
        }

        /// <summary>
        /// Installs or updates the ONE store app; the result is a log line. A Google Play build only logs that there is none.
        /// </summary>
        public void LaunchUpdate()
        {
            _iap?.LaunchUpdate();
        }

        /// <summary>
        /// Writes the store code, the install source and the app's identity to the log.
        /// </summary>
        public void LogStoreInfo()
        {
            _iap?.LogStoreInfo();
        }

        /// <summary>
        /// Empties the log.
        /// </summary>
        public void ClearLog()
        {
            _iap?.ClearLog();
        }

        // ---- Below is the channel OneSdkPurchaseFlow uses to hand results back. The game never calls these. ----

        internal void BeginRequest() => _inFlight++;
        internal void EndRequest() => _inFlight = Mathf.Max(0, _inFlight - 1);

        internal void EmitConnectionChanged(StoreConnection state)
        {
            Connection = state;
            ConnectionChanged?.Invoke(state);
        }

        internal void EmitProductsChanged(IReadOnlyList<StoreProduct> products)
        {
            _products.Clear();
            _products.AddRange(products);
            ProductsChanged?.Invoke(_products);
        }

        internal void EmitPurchasePending(PurchaseResult result) => PurchasePending?.Invoke(result);
        internal void EmitPurchaseConfirmed(string token) => PurchaseConfirmed?.Invoke(token);
        internal void EmitPurchaseFailed(string productId, StoreError error) => PurchaseFailed?.Invoke(productId, error);
        internal void EmitPurchasesFetched(IReadOnlyList<SubscriptionInfo> subscriptions, int pendingConsumables)
        {
            _subscriptions.Clear();
            _subscriptions.AddRange(subscriptions);
            PurchasesFetched?.Invoke(_subscriptions, pendingConsumables);
        }
        internal void EmitPurchasesFetchFailed(StoreError error) => PurchasesFetchFailed?.Invoke(error);
        internal void EmitMonthlyRecurringChanged(bool ok) => MonthlyRecurringChanged?.Invoke(ok);
        internal void EmitPromotedPurchase(string productId)
        {
            PromotedProductId = productId;
            PromotedPurchaseArrived?.Invoke(productId);
        }
    }
}
