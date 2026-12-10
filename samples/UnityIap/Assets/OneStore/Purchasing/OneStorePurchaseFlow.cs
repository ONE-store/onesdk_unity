using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase.UnityIap;
using Sdk = OneStoreCorp.Sdk.Purchase;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// The sample itself: ONE store IAP driven through the Unity IAP 5.x path. This single file holds the whole flow
    /// in order, from initialization to subscription management.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The game never touches this class directly; it goes through <see cref="Storefront"/>. Read it top to bottom,
    /// which is the call order:
    /// </para>
    /// <code>
    ///   1. Initialize / connect       Register -> StoreController -> Connect
    ///   2. Fetch product info         FetchProducts -> OnProductsFetched (localized price and title)
    ///   3. Request a purchase         PurchaseProduct (ONE store options travel with the call)
    ///   4. Purchase result callback   OnPurchasePending / OnPurchaseFailed   -- do NOT grant here
    ///   5. Consume a consumable       ConfirmPurchase -> OnPurchaseConfirmed  (subscriptions acknowledge)
    ///   6. Subscription state         IsAutoRenewing carried by the FetchPurchases result
    ///   7. Check pending purchases    FetchPurchases (only after FetchProducts)
    ///   8. Restore purchases          = run 2 -> 7 again
    ///   9. Open subscription manager  LaunchManageSubscription
    ///  10. Monthly product (auto)     ManageRecurringProduct cancels or resumes its automatic payment; re-read with 7
    ///   +. Sign-in / install recovery On a store action (sign-in, install/update), show the flow and retry once
    /// </code>
    /// <para>
    /// Rules: never swallow an error in a try/catch; never run game logic inside a callback. Results are converted to
    /// this sample's own types (PurchaseTypes.cs) and handed out as Storefront events only.
    /// </para>
    /// <para>
    /// How a ONE SDK result maps to this sample's StoreErrorKind. IOneStoreExtensions.LastResult carries the
    /// store-neutral PurchaseStatus, the ONE store code (StoreCode, e.g. 10) and the error code to show users and
    /// support (ErrorCode, e.g. "ONESTORE-10").
    /// </para>
    /// <code>
    ///  PurchaseStatus                    StoreErrorKind
    ///  UserCanceled                      Canceled        User closed the payment sheet. Toast only
    ///  StoreActionRequired, code 10      NeedLogin       Retry after LaunchSignInFlow
    ///  StoreActionRequired, other codes  NeedUpdate      Retry after LaunchUpdateOrInstallFlow (11: install or update)
    ///  ServiceUnavailable                Network         Store app/server hiccup or timeout. Offer retry
    ///  ItemAlreadyOwned                  AlreadyOwned    Re-purchase before consume/acknowledge. Recover via FetchPurchases
    ///  SignatureInvalid                  Security        Do not grant
    ///  ItemUnavailable                   ProductUnavailable  Not registered, sales stopped, or a typo in the ID
    ///  PurchaseInProgress                Busy            Another purchase is still running
    ///  anything else                     Other           Show ErrorCode so the user can quote it
    /// </code>
    /// <para>
    /// These purchase failure reasons skip that table, because Unity IAP or the ONE store custom store can decide them
    /// before ONE store is asked, and LastResult then holds an earlier result:
    /// ExistingPurchasePending is Busy, StoreNotConnected is NotConnected, PurchaseMissing and NotSupported are Other.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity IAP and ONE SDK call back on the Unity main thread, and Storefront calls from there too.
    /// </para>
    /// </remarks>
    internal sealed class OneStorePurchaseFlow
    {
        const int LogCapacity = 300;

        readonly Storefront _owner;
        readonly IReadOnlyDictionary<string, CatalogExtras.Entry> _catalog;
        readonly List<Product> _products = new List<Product>();
        readonly Dictionary<string, PendingOrder> _pendingOrders = new Dictionary<string, PendingOrder>();
        // Product ID -> the active subscription's PurchaseData from the last fetch, for opening its own page in the manager.
        readonly Dictionary<string, Sdk.PurchaseData> _subscriptionData = new Dictionary<string, Sdk.PurchaseData>();
        // Subscriptions acknowledged since the last fetch: the data kept for them is the one from before.
        readonly HashSet<string> _acknowledgedTokens = new HashSet<string>();
        readonly List<LogEntry> _log = new List<LogEntry>();
        // Product IDs listed as Monthly in the settings: Unity IAP calls them subscriptions, the debug screen tells them apart.
        readonly HashSet<string> _monthlyProductIds = new HashSet<string>();

        StoreController _controller;
        IOneStoreExtensions _oneStore;
        StoreConnection _connection = StoreConnection.Idle;
        string _purchasingProductId;
        bool _recoveredOnce;
        Sdk.ResultBase _lastReported;

        public OneStorePurchaseFlow(Storefront owner, bool korean)
        {
            _owner = owner;
            _catalog = CatalogExtras.Load(korean);
        }

        // ================================================================================================
        // 1. Initialize / connect to the store
        // ================================================================================================
        //
        // OneStorePurchasing.Register adds the "OneStore" custom store to Unity IAP and makes it the default.
        // Unity IAP installs its store factory at BeforeSceneLoad, so Register must run from the scene (Awake or
        // later), not from an earlier load hook.
        // The license key does NOT come from Resources/OneStoreSettings: it is read by reflection from the
        // OneStoreTangle class that Project Settings > ONE store generates, and ONE SDK picks it up before the
        // first scene. Register only logs whether the key is present.
        //
        // A failed connection arrives as OnStoreDisconnected(StoreConnectionFailureDescription). That type
        // carries only message and isRetryable -- no ONE store code. Read the code from
        // IOneStoreExtensions.LastResult. Only ServiceUnavailable (transient) reports isRetryable=true.
        public void Begin()
        {
            // Auto login/update and the monthly product list live in this asset, and the build only warns when it is
            // missing, so check it here. Products themselves are in the Unity IAP Catalog (see FetchProducts).
            OneStorePurchasingSettings purchasing = OneStorePurchasingSettings.Load();
            if (purchasing == null)
            {
                Log(LogLevel.Err, "The In-App Purchasing settings asset is missing. Open Project Settings > ONE store > In-App Purchasing once to create it.");
                SetConnection(StoreConnection.Unavailable);
                return;
            }

            _monthlyProductIds.UnionWith(purchasing.MonthlyProductIds);
            // Auto handling of sign-in and update (purchasing.AutoHandleLoginAndUpdate) is left off so this
            // file does it explicitly. Turning it on lets the SDK show the flow and retry once by itself.
            _oneStore = OneStorePurchasing.Register(purchasing);
            _controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);

            _controller.OnStoreConnected += OnStoreConnected;
            _controller.OnStoreDisconnected += OnStoreDisconnected;
            _controller.OnProductsFetched += OnProductsFetched;
            _controller.OnProductsFetchFailed += OnProductsFetchFailed;
            _controller.OnPurchasePending += OnPurchasePending;
            _controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _controller.OnPurchaseFailed += OnPurchaseFailed;
            _controller.OnPurchasesFetched += OnPurchasesFetched;
            _controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;

            Connect();
        }

        async void ConnectAsync()
        {
            Log(LogLevel.Call, "Connect");
            SetConnection(StoreConnection.Connecting);
            await _controller.Connect();
        }

        void OnStoreConnected()
        {
            // StoreCode (the market code (x-market-code) an app server sends with ONE store server API requests) is
            // fetched asynchronously right after connecting, so it may still be null here. Read
            // IOneStoreExtensions.StoreCode when you need it. (See Snapshot.)
            Log(LogLevel.Ok, "Connected");
            _recoveredOnce = false;
            SetConnection(StoreConnection.Connected);
            FetchProducts();
        }

        void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            Sdk.ResultBase result = _oneStore.LastResult;
            Log(LogLevel.Err, $"Connection failed: {failure.Message} (retryable={failure.IsRetryable})");
            LogHint(result);
            // Retry through ConnectAsync, not Connect: the state is still Connecting here, so Connect would skip the retry.
            if (TryRecover(result, ConnectAsync))
            {
                return;
            }

            SetConnection(StoreConnection.Failed);
            _owner.EmitPurchasesFetchFailed(ToError(result, failure.Message, StoreErrorKind.NotConnected));
        }

        // ================================================================================================
        // 2. Fetch product info
        // ================================================================================================
        //
        // Product definitions (ID and type) come from the Unity IAP Catalog (Resources/IAPProductCatalog.json),
        // read with Unity's standard CodelessCatalogProvider. The OneStoreProducts constants are generated from the
        // same catalog IDs. A product whose ONE store ID differs would carry a OneStore store ID in the catalog
        // (ONE store Overrides) and Unity IAP would send that ID; in this sample every ID is the same.
        //
        // What to look at in the resulting Product.metadata:
        //   localizedTitle        Per-language product name registered in ONE Console -> card title
        //   localizedPriceString  Tax-inclusive amount. ONE store sends digits only, no currency symbol
        //                         ("1320") -> display as is. Do not format it yourself
        //   isoCurrencyCode       "KRW" -> append it after the number when displaying (ShopPanel.PriceLabel)
        //   localizedDescription  Always empty on ONE store. Read descriptions and badges from the catalog
        //                         instead (CatalogExtras)
        //
        // Failure: OnProductsFetchFailed(ProductFetchFailed) gives a FailureReason string and the definitions
        // that failed. The ONE store code is in LastResult.
        public void FetchProducts()
        {
            if (_connection != StoreConnection.Connected)
            {
                Log(LogLevel.Warn, "FetchProducts skipped: not connected");
                return;
            }

            Log(LogLevel.Call, "FetchProducts");
            _owner.BeginRequest();
            CatalogProvider catalog = CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog());
            _controller.FetchProducts(catalog.GetProducts(OneStorePurchasing.StoreName));
        }

        void OnProductsFetched(List<Product> products)
        {
            _owner.EndRequest();
            _recoveredOnce = false;
            _products.Clear();
            _products.AddRange(products);

            var visible = new List<StoreProduct>(products.Count);
            Log(LogLevel.Ok, $"FetchProducts · {products.Count} products");
            foreach (Product product in products)
            {
                _catalog.TryGetValue(product.definition.storeSpecificId, out CatalogExtras.Entry extra);
                visible.Add(new StoreProduct
                {
                    Id = product.definition.storeSpecificId,
                    IsSubscription = product.definition.type == ProductType.Subscription,
                    IsMonthly = _monthlyProductIds.Contains(product.definition.storeSpecificId),
                    Title = product.metadata.localizedTitle,
                    PriceText = product.metadata.localizedPriceString,
                    CurrencyCode = product.metadata.isoCurrencyCode,
                    Coins = extra.Coins,
                    BadgeText = extra.Badge,
                });
                Log(LogLevel.Info, $"Product {product.definition.storeSpecificId}: {product.metadata.localizedTitle} {product.metadata.localizedPriceString}");
            }

            _owner.EmitProductsChanged(visible);

            // 7. Pending purchases can only become orders once products are cached: an order is built around the
            // fetched Product it belongs to. Nothing restores automatically on connect, so chain it here.
            FetchPurchases();
        }

        void OnProductsFetchFailed(ProductFetchFailed failed)
        {
            _owner.EndRequest();
            Sdk.ResultBase result = _oneStore.LastResult;
            Log(LogLevel.Err, $"FetchProducts failed: {failed.FailureReason} ({failed.FailedFetchProducts.Count} products)");
            LogHint(result);
            if (TryRecover(result, FetchProducts))
            {
                return;
            }

            _owner.EmitPurchasesFetchFailed(ToError(result, failed.FailureReason, StoreErrorKind.Other));
        }

        // ================================================================================================
        // 3. Request a purchase
        // ================================================================================================
        //
        // Only one purchase runs at a time. Calling again while one is in flight makes the store fail it
        // immediately with ExistingPurchasePending. The UI blocks first via Storefront.Busy; if it still gets
        // here, the failure is reported as an event.
        //
        // The ONE store options go with the call (the extension's PurchaseProduct; the StoreController's takes none).
        // DeveloperPayload is carried back verbatim on the receipt, so put something that identifies the order in
        // it. In a live service with server-side validation, an order ID issued by your server is the natural choice.
        public void Purchase(string productId)
        {
            Product product = _products.Find(p => p.definition.storeSpecificId == productId);
            if (product == null)
            {
                _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PRODUCT_NOT_FETCHED",
                    "Products have not been fetched yet, or this product is not in the list.", StoreErrorKind.ProductUnavailable));
                return;
            }

            if (_purchasingProductId != null)
            {
                _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PURCHASE_IN_PROGRESS",
                    "Another purchase is already in progress.", StoreErrorKind.Busy));
                return;
            }

            Log(LogLevel.Call, $"Purchase {productId}");
            _purchasingProductId = productId;
            _owner.BeginRequest();
            _oneStore.PurchaseProduct(product, new Sdk.OneStorePurchaseOptions
            {
                DeveloperPayload = productId + ":" + DateTime.UtcNow.Ticks,
            });
        }

        // ================================================================================================
        // 4. Purchase result callbacks
        // ================================================================================================
        //
        // Success is OnPurchasePending(PendingOrder). "Pending" means payment is done but the app has not yet
        // granted the item and confirmed it (step 5).
        //   order.Info.TransactionID  = the ONE store purchaseToken. It is the key of the idempotent grant ledger
        //   order.Info.Receipt        = {"Store":"OneStore","TransactionID":<token>,"Payload":{"json":..,"signature":..}}
        //                               Payload is identical to the v1.x JsonReceipt, so existing server-side
        //                               validation code keeps working unchanged
        //   (OneStoreOrderInfo)Info.PurchaseData = the ONE SDK purchase record (ProductId, IsAutoRenewing, IsConfirmed, ...)
        //
        // Do not grant coins or unlock characters here. The game receives the PurchasePending event, grants,
        // and then calls Confirm(token).
        //
        // Pending orders that come back from a purchase fetch (step 7) do NOT arrive through this callback.
        // Unity IAP 5.4's "fetched pending purchase reroute" applies to the built-in stores (Apple/Google) only
        // and excludes custom stores (PurchaseService.ShouldUseFetchedPendingPurchaseReroute), so step 7 raises
        // the same event with IsRestored=true by hand. Without that, a pending order that comes back after a
        // restart is never granted or confirmed.
        //
        // Failure is OnPurchaseFailed(FailedOrder): a FailureReason (Unity IAP enum) plus Details, which carry the
        // ONE SDK status, the ONE store code and name, the error code and the message. LastResult holds the same as values.
        //   UserCancelled <- UserCanceled, UserNotAuthenticated <- StoreActionRequired with code 10,
        //   PurchasingUnavailable <- ServiceUnavailable/other StoreActionRequired/PurchaseNotAllowed/ModuleNotInstalled/NotInitialized,
        //   ProductUnavailable <- ItemUnavailable, NotSupported <- FeatureNotSupported, DuplicateTransaction <- ItemAlreadyOwned,
        //   SignatureInvalid <- SignatureInvalid, PaymentDeclined <- PaymentFailed, ExistingPurchasePending <- PurchaseInProgress,
        //   Unknown <- anything else
        void OnPurchasePending(PendingOrder order)
        {
            _recoveredOnce = false;
            var info = order.Info as OneStoreOrderInfo;
            string token = order.Info.TransactionID;
            string productId = info != null ? info.PurchaseData.ProductId : ProductIdOf(order);
            bool isSubscription = IsSubscription(order);
            bool isRestored = _purchasingProductId != productId;

            _pendingOrders[token] = order;
            if (!isRestored)
            {
                _purchasingProductId = null;
                _owner.EndRequest();
            }

            Log(LogLevel.Ok, $"Pending {productId} token={Short(token)} restored={isRestored}");
            _owner.EmitPurchasePending(new PurchaseResult(productId, token, isSubscription, isRestored));
        }

        void OnPurchaseFailed(FailedOrder failed)
        {
            string productId = ProductIdOf(failed);
            Sdk.ResultBase result = _oneStore.LastResult;
            Log(failed.FailureReason == PurchaseFailureReason.UserCancelled || failed.FailureReason == PurchaseFailureReason.DuplicateTransaction ? LogLevel.Warn : LogLevel.Err, $"Purchase failed {productId}: {failed.FailureReason} / {failed.Details}");
            if (StoreAnswered(failed.FailureReason))
            {
                LogHint(result);
            }

            if (failed.FailureReason != PurchaseFailureReason.ExistingPurchasePending)
            {
                _purchasingProductId = null;
                _owner.EndRequest();
            }

            if (TryRecover(result, () => Purchase(productId), error => _owner.EmitPurchaseFailed(productId, error)))
            {
                return;
            }

            _owner.EmitPurchaseFailed(productId, ToError(failed.FailureReason, result, failed.Details));
        }

        // ================================================================================================
        // 5. Consume a consumable / acknowledge a subscription
        // ================================================================================================
        //
        // The game calls Confirm(token) once it has finished granting. Unity IAP's single ConfirmPurchase
        // reaches ONE SDK's Consume for consumables and Acknowledge for subscriptions and non-consumables (an
        // order already acknowledged succeeds without a store call).
        // Before confirming, the same product cannot be bought again (7 RESULT_ITEM_ALREADY_OWNED), and if it
        // is not confirmed within 3 days the store cancels and refunds the payment. That is why step 7 must
        // re-check pending orders every time the app starts.
        //
        // On success, OnPurchaseConfirmed(Order) arrives with the same order info as the PendingOrder, so
        // TransactionID is still the purchase token.
        // A failed confirmation arrives there too, as a FailedOrder. ONE store still holds the purchase unconfirmed,
        // so the order stays pending here: the game can call Confirm(token) again, and the next FetchPurchases hands
        // it back. The failure goes out as PurchaseFailed, never as PurchaseConfirmed.
        public void Confirm(string token)
        {
            if (!_pendingOrders.TryGetValue(token, out PendingOrder order))
            {
                // The order object was lost (domain reload, for example). A purchase fetch returns the same order.
                Log(LogLevel.Err, $"Confirm skipped: unknown token {Short(token)}. Call Restore().");
                _owner.EmitPurchaseFailed(null, new StoreError(-1, "ORDER_NOT_FOUND",
                    "Could not find the order to confirm. Run a restore.", StoreErrorKind.Other));
                return;
            }

            Log(LogLevel.Call, $"Confirm token={Short(token)}");
            _controller.ConfirmPurchase(order);
        }

        void OnPurchaseConfirmed(Order order)
        {
            Sdk.PurchaseData data = (order.Info as OneStoreOrderInfo)?.PurchaseData;
            string token = data?.PurchaseToken ?? order.Info.TransactionID;
            if (order is FailedOrder failed)
            {
                string productId = data?.ProductId ?? ProductIdOf(order);
                Sdk.ResultBase result = _oneStore.LastResult;
                Log(LogLevel.Err, $"Confirm failed token={Short(token)}: {failed.FailureReason} / {failed.Details}");
                if (StoreAnswered(failed.FailureReason))
                {
                    LogHint(result);
                }

                _owner.EmitPurchaseFailed(productId, ToError(failed.FailureReason, result, failed.Details));
                return;
            }

            _pendingOrders.Remove(token);

            // Only a fetch fills the subscription list, so without this an acknowledged subscription would leave the
            // pending list and appear nowhere (the screen reading "not owned") until the next fetch.
            if (data != null && IsSubscription(order))
            {
                _subscriptionData[data.ProductId] = data;
                _acknowledgedTokens.Add(token);
            }

            Log(LogLevel.Ok, $"Confirmed token={Short(token)}");
            _owner.EmitPurchaseConfirmed(token);
        }

        // ================================================================================================
        // 6. Subscription state  +  7. Check pending purchases  +  8. Restore
        // ================================================================================================
        //
        // ONE store has no dedicated subscription-state API. PurchaseData.IsAutoRenewing on the active
        // subscriptions returned by FetchPurchases is all there is.
        //   true  = will renew            -> "subscribed"
        //   false = cancellation booked, valid until the period ends -> "ending"
        //   not in list  = expired (or never owned). Expiry date, grace period and account hold are not exposed
        // Anything beyond that, the user sees for themselves in the subscription manager (step 9).
        //
        // FetchPurchases returns only unconsumed consumables and active subscriptions. A coin pack that was
        // already consumed does not come back, so "restore" cannot hand out past coin packs again. That is correct.
        //   Orders.PendingOrders   = orders not yet confirmed (consume/acknowledge). Custom stores get no step-4
        //                            callback for these, so we raise PurchasePending(IsRestored=true) ourselves
        //                            and let the game grant and confirm
        //   Orders.ConfirmedOrders = acknowledged subscriptions -- only visible here
        // There is no automatic restore on connect. The app calls it explicitly once FetchProducts is done.
        public void FetchPurchases()
        {
            if (_products.Count == 0)
            {
                Log(LogLevel.Warn, "FetchPurchases skipped: fetch products first");
                return;
            }

            Log(LogLevel.Call, "FetchPurchases");
            _owner.BeginRequest();
            _controller.FetchPurchases();
        }

        /// <summary>
        /// 8. Restore. Starts at step 1 when not connected, at step 2 when there are no products yet, otherwise redoes step 7 only.
        /// </summary>
        public void Restore()
        {
            if (_connection != StoreConnection.Connected)
            {
                Connect();
                return;
            }

            if (_products.Count == 0)
            {
                FetchProducts();
            }
            else
            {
                FetchPurchases();
            }
        }

        void OnPurchasesFetched(Orders orders)
        {
            _owner.EndRequest();
            _recoveredOnce = false;
            _subscriptionData.Clear();
            _acknowledgedTokens.Clear();
            var subscriptions = new List<SubscriptionInfo>();
            int pendingConsumables = 0;

            var restored = new List<PendingOrder>();
            foreach (PendingOrder order in orders.PendingOrders)
            {
                _pendingOrders[order.Info.TransactionID] = order;
                if (IsSubscription(order))
                {
                    AddSubscription(subscriptions, order);
                }
                else
                {
                    pendingConsumables++;
                }

                restored.Add(order);
            }

            foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            {
                if (IsSubscription(order))
                {
                    AddSubscription(subscriptions, order);
                }
            }

            Log(orders.PendingOrders.Count > 0 ? LogLevel.Warn : LogLevel.Ok, $"Purchases: pending {orders.PendingOrders.Count}, confirmed {orders.ConfirmedOrders.Count}, subscriptions {subscriptions.Count}");
            _owner.EmitPurchasesFetched(subscriptions, pendingConsumables);

            // Announce the subscription list first, then hand the unconfirmed orders to the game one by one.
            // Coin packs are granted and then consumed; subscriptions that were never acknowledged follow.
            foreach (PendingOrder order in restored)
            {
                var info = order.Info as OneStoreOrderInfo;
                string productId = info != null ? info.PurchaseData.ProductId : ProductIdOf(order);
                Log(LogLevel.Warn, $"Restored pending {productId} token={Short(order.Info.TransactionID)}");
                _owner.EmitPurchasePending(new PurchaseResult(productId, order.Info.TransactionID, IsSubscription(order), isRestored: true));
            }
        }

        void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            _owner.EndRequest();
            Sdk.ResultBase result = _oneStore.LastResult;
            Log(LogLevel.Err, $"FetchPurchases failed: {failure.FailureReason} {failure.Message}");
            LogHint(result);
            if (TryRecover(result, FetchPurchases))
            {
                return;
            }

            _owner.EmitPurchasesFetchFailed(ToError(result, failure.Message, StoreErrorKind.Other));
        }

        void AddSubscription(List<SubscriptionInfo> target, Order order)
        {
            var info = order.Info as OneStoreOrderInfo;
            if (info == null)
            {
                return;
            }

            Sdk.PurchaseData data = info.PurchaseData;
            _subscriptionData[data.ProductId] = data;
            target.Add(new SubscriptionInfo(data.ProductId, data.PurchaseToken, data.IsAutoRenewing));
        }

        // ================================================================================================
        // 9. Open the subscription manager
        // ================================================================================================
        //
        // Cancelling, resuming and changing the payment method are left to the ONE store subscription manager
        // rather than done in the app. There is no result callback, so the game calls Restore() to re-read the
        // state when the user comes back. Pass nothing for the list, or a PurchaseData for that subscription.
        // The SDK wants the whole signed PurchaseData, not just the token, so the one kept from the last
        // fetch is sent. A product with none (not subscribed, or not fetched yet) opens the list instead.
        public void OpenSubscriptionManagement(string productId)
        {
            Sdk.PurchaseData data = null;
            if (productId != null)
            {
                _subscriptionData.TryGetValue(productId, out data);
            }

            Log(LogLevel.Call, data != null
                ? $"LaunchManageSubscription {productId} token={Short(data.PurchaseToken)}"
                : "LaunchManageSubscription (list)");
            _oneStore.LaunchManageSubscription(data);
        }

        // ================================================================================================
        // 10. Monthly product (ONE store's legacy auto type): cancel or resume the automatic payment
        // ================================================================================================
        //
        // A product marked Monthly in ONE store Overrides is a Subscription to Unity IAP, and buying, confirming and
        // restoring it goes through the standard calls above. Only this change has no Unity IAP call: the
        // extension answers through its own callback, never through the StoreController, and the new state
        // shows only as PurchaseData.IsAutoRenewing in the next FetchPurchases.
        public void SetMonthlyRecurring(string token, bool recurring)
        {
            Sdk.RecurringAction action = recurring ? Sdk.RecurringAction.Reactivate : Sdk.RecurringAction.Cancel;
            if (_oneStore == null)
            {
                Log(LogLevel.Err, $"ManageRecurringProduct skipped: not registered");
                _owner.EmitMonthlyRecurringChanged(false);
                return;
            }

            Log(LogLevel.Call, $"ManageRecurringProduct {Short(token)} {action}");
            _owner.BeginRequest();
            _oneStore.ManageRecurringProduct(token, action, result =>
            {
                _owner.EndRequest();
                if (!result.IsOk)
                {
                    _lastReported = result;
                }

                Log(result.IsOk ? LogLevel.Ok : LogLevel.Err, $"ManageRecurringProduct {action}: {result.Status}{(result.IsOk ? string.Empty : $" {result.ErrorCode} {result.Message}")}");
                _owner.EmitMonthlyRecurringChanged(result.IsOk);
            });
        }

        // ================================================================================================
        // 11. Debug screen actions: one store call each, outside the game's own flow
        // ================================================================================================
        public void Connect()
        {
            if (_controller == null)
            {
                Log(LogLevel.Err, "Connect skipped: the store is not registered");
                return;
            }

            if (_connection == StoreConnection.Connecting || _connection == StoreConnection.Connected)
            {
                Log(LogLevel.Warn, $"Connect skipped: already {_connection}");
                return;
            }

            ConnectAsync();
        }

        // EndConnection drops the service binding; Unity IAP then refuses every call until Connect() again.
        public void Disconnect()
        {
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "EndConnection skipped: the store is not registered");
                return;
            }

            Log(LogLevel.Call, "EndConnection");
            _oneStore.EndConnection();
            SetConnection(StoreConnection.Idle);
            Log(LogLevel.Ok, "EndConnection · disconnected; Connect to use the store again");
        }

        public void SignIn()
        {
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "LaunchSignInFlow skipped: the store is not registered");
                return;
            }

            Log(LogLevel.Call, "LaunchSignInFlow");
            _oneStore.LaunchSignInFlow(r => Log(r.IsOk ? LogLevel.Ok : LogLevel.Err, $"LaunchSignInFlow · {r}"));
        }

        public void LaunchUpdate()
        {
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "LaunchUpdateOrInstallFlow skipped: the store is not registered");
                return;
            }

            Log(LogLevel.Call, "LaunchUpdateOrInstallFlow");
            _oneStore.LaunchUpdateOrInstallFlow(r => Log(r.IsOk ? LogLevel.Ok : LogLevel.Err, $"LaunchUpdateOrInstallFlow · {r}"));
        }

        public void LogStoreInfo()
        {
            string storeCode = _oneStore?.StoreCode;
            Log(LogLevel.Info, $"store {(string.IsNullOrEmpty(storeCode) ? "(code not fetched yet)" : storeCode)}"
                               + $" · installed from {_oneStore?.GetStoreType().ToString() ?? "-"}"
                               + $" · {Application.identifier} {Application.version} · {(Debug.isDebugBuild ? "development" : "release")} build");
        }

        public void ClearLog()
        {
            _log.Clear();
            Log(LogLevel.Info, "log cleared");
        }

        /// <summary>
        /// Unconfirmed orders and active subscriptions, one record per purchase token, for the debug screen.
        /// </summary>
        List<PurchaseRecord> Records()
        {
            var records = new List<PurchaseRecord>();
            var seen = new HashSet<string>();
            foreach (KeyValuePair<string, PendingOrder> pair in _pendingOrders)
            {
                Sdk.PurchaseData data = (pair.Value.Info as OneStoreOrderInfo)?.PurchaseData;
                if (data != null && seen.Add(data.PurchaseToken))
                {
                    records.Add(Record(data, pending: true, acknowledged: data.IsConfirmed));
                }
            }

            foreach (Sdk.PurchaseData data in _subscriptionData.Values)
            {
                if (seen.Add(data.PurchaseToken))
                {
                    records.Add(Record(data, pending: false, acknowledged: data.IsConfirmed || _acknowledgedTokens.Contains(data.PurchaseToken)));
                }
            }

            return records;
        }

        static PurchaseRecord Record(Sdk.PurchaseData data, bool pending, bool acknowledged) => new PurchaseRecord
        {
            ProductId = data.ProductId,
            Token = data.PurchaseToken,
            OrderId = data.OrderId,
            PurchaseTime = data.PurchaseTime > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(data.PurchaseTime).LocalDateTime : (DateTime?)null,
            Acknowledged = acknowledged,
            Quantity = data.Quantity,
            IsPending = pending,
            IsSubscription = data.ProductType != Sdk.ProductType.Inapp,
            Recurring = data.IsAutoRenewing,
        };

        // ================================================================================================
        // +. Sign-in / install-update recovery
        // ================================================================================================
        //
        // A store action (PurchaseStatus.StoreActionRequired) names what the user must do in the ONE store app:
        //   code 10       not signed in                -> LaunchSignInFlow
        //   other codes   app missing or outdated (11) -> LaunchUpdateOrInstallFlow
        // Both answer a ONE SDK OneStoreResult (OneSdk.Purchase.OneStoreExtensions, shared with the license checker). On success the
        // failed request is retried exactly once; on failure the screen's result goes out as PurchaseFailed for a
        // purchase and as PurchasesFetchFailed for anything else. One recovery is allowed until a request succeeds
        // again (connect, fetch or purchase), so a loop cannot form while the store keeps asking, yet a session
        // that expires hours later in a long-running game is recovered again. Capping it per app run instead left such a game with nothing but the notice.
        //
        // A sign-in that succeeds does not prove the store agrees. When the login token has expired, the
        // ONE store service can answer the sign-in flow with success and no screen while purchases still ask for
        // a sign-in. The retry then fails, recovery is spent, and the only way out is for the user to sign in
        // again in the ONE store app, which is what the NeedLogin notice asks for.
        // Turning on the SDK's AutoHandleLoginAndUpdate makes the SDK do this same work.
        bool TryRecover(Sdk.ResultBase result, Action retry, Action<StoreError> fail = null)
        {
            fail = fail ?? _owner.EmitPurchasesFetchFailed;
            if (result == null || _recoveredOnce || result.Status != Sdk.PurchaseStatus.StoreActionRequired)
            {
                return false;
            }

            _recoveredOnce = true;
            bool signIn = result.StoreCode == 10;
            Log(LogLevel.Call, signIn ? "Recover: LaunchSignInFlow" : "Recover: LaunchUpdateOrInstallFlow");
            Action<Sdk.OneStoreResult> onScreen = screen =>
            {
                Log(screen.IsOk ? LogLevel.Ok : LogLevel.Err, $"{(signIn ? "SignIn" : "Update")} result: {screen}");
                if (screen.IsOk)
                {
                    retry();
                }
                else
                {
                    fail(new StoreError(screen.StoreCode, screen.ErrorCode ?? screen.Status.ToString(),
                        screen.Message, signIn ? StoreErrorKind.NeedLogin : StoreErrorKind.NeedUpdate));
                }
            };

            if (signIn)
            {
                _oneStore.LaunchSignInFlow(onScreen);
            }
            else
            {
                _oneStore.LaunchUpdateOrInstallFlow(onScreen);
            }

            return true;
        }

        // ------------------------------------------------------------------------------------------------
        // State snapshot (debug screen)
        // ------------------------------------------------------------------------------------------------
        public StorefrontStatus Snapshot()
        {
            Sdk.ResultBase last = _oneStore?.LastResult ?? _lastReported;
            return new StorefrontStatus
            {
                Connection = _connection,
                StoreCode = _oneStore?.StoreCode ?? string.Empty,
                LastResultCode = last != null && last.StoreCode != Sdk.ResultBase.NoStoreCode ? last.StoreCode : 0,
                LastResultCodeName = last != null ? last.ErrorCode ?? last.Status.ToString() : string.Empty,
                LastResultMessage = last?.Message ?? string.Empty,
                LastResultHint = last?.Hint ?? string.Empty,
                PendingTokens = new List<string>(_pendingOrders.Keys),
                Purchases = Records(),
                Log = new List<LogEntry>(_log),
            };
        }

        // ------------------------------------------------------------------------------------------------
        // Conversion helpers. Build a StoreError from the ONE store code when there is one, otherwise from
        // the Unity IAP reason.
        // ------------------------------------------------------------------------------------------------
        StoreError ToError(PurchaseFailureReason reason, Sdk.ResultBase result, string details)
        {
            // Unity IAP decided this without asking the store. LastResult may hold a previous failure, so skip it.
            switch (reason)
            {
                case PurchaseFailureReason.ExistingPurchasePending:
                    return new StoreError(-1, reason.ToString(), details, StoreErrorKind.Busy);
                case PurchaseFailureReason.StoreNotConnected:
                    return new StoreError(-1, reason.ToString(), details, StoreErrorKind.NotConnected);
                case PurchaseFailureReason.PurchaseMissing:
                case PurchaseFailureReason.NotSupported:
                    return new StoreError(-1, reason.ToString(), details, StoreErrorKind.Other);
            }

            return ToError(result, details, KindOf(reason));
        }

        /// <summary>
        /// Writes ONE SDK's explanation of the failed result beside the failure line: what the ONE store code usually means
        /// and what to check. It is logged where the failure is, not where the error is built, because a failure the sample
        /// recovers from by itself (sign-in, update) never reaches <see cref="ToError(Sdk.ResultBase, string, StoreErrorKind)"/>.
        /// </summary>
        void LogHint(Sdk.ResultBase result)
        {
            if (result != null && !result.IsOk && !string.IsNullOrEmpty(result.Hint))
            {
                Log(LogLevel.Warn, $"Hint: {result.Hint}");
            }
        }

        /// <summary>
        /// Whether ONE store answered a failed purchase. Unity IAP or this sample decides the other reasons itself, and
        /// LastResult may then hold an earlier failure whose hint does not belong here.
        /// </summary>
        static bool StoreAnswered(PurchaseFailureReason reason)
            => reason != PurchaseFailureReason.ExistingPurchasePending
               && reason != PurchaseFailureReason.StoreNotConnected
               && reason != PurchaseFailureReason.PurchaseMissing
               && reason != PurchaseFailureReason.NotSupported;

        StoreError ToError(Sdk.ResultBase result, string fallbackMessage, StoreErrorKind fallbackKind)
        {
            if (result == null || result.IsOk)
            {
                return new StoreError(-1, "NO_ONESTORE_CODE", fallbackMessage, fallbackKind);
            }

            _lastReported = result;
            // CodeName is the error code users quote to support ("ONESTORE-12"); Code is the ONE store code, -1 when
            // ONE SDK answered without asking the store.
            return new StoreError(result.StoreCode, result.ErrorCode ?? result.Status.ToString(), result.Message, KindOf(result), result.Hint);
        }

        static StoreErrorKind KindOf(Sdk.ResultBase result)
        {
            switch (result.Status)
            {
                case Sdk.PurchaseStatus.UserCanceled: return StoreErrorKind.Canceled;
                case Sdk.PurchaseStatus.StoreActionRequired: return result.StoreCode == 10 ? StoreErrorKind.NeedLogin : StoreErrorKind.NeedUpdate;
                case Sdk.PurchaseStatus.ServiceUnavailable: return StoreErrorKind.Network;
                case Sdk.PurchaseStatus.ItemAlreadyOwned: return StoreErrorKind.AlreadyOwned;
                case Sdk.PurchaseStatus.SignatureInvalid: return StoreErrorKind.Security;
                case Sdk.PurchaseStatus.ItemUnavailable: return StoreErrorKind.ProductUnavailable;
                case Sdk.PurchaseStatus.PurchaseInProgress: return StoreErrorKind.Busy;
                default: return StoreErrorKind.Other;
            }
        }

        static StoreErrorKind KindOf(PurchaseFailureReason reason)
        {
            switch (reason)
            {
                case PurchaseFailureReason.UserCancelled: return StoreErrorKind.Canceled;
                case PurchaseFailureReason.UserNotAuthenticated: return StoreErrorKind.NeedLogin;
                case PurchaseFailureReason.PurchasingUnavailable: return StoreErrorKind.NeedUpdate;
                case PurchaseFailureReason.DuplicateTransaction: return StoreErrorKind.AlreadyOwned;
                case PurchaseFailureReason.SignatureInvalid: return StoreErrorKind.Security;
                case PurchaseFailureReason.ProductUnavailable: return StoreErrorKind.ProductUnavailable;
                case PurchaseFailureReason.StoreNotConnected: return StoreErrorKind.NotConnected;
                default: return StoreErrorKind.Other;
            }
        }

        static bool IsSubscription(Order order)
        {
            IReadOnlyList<CartItem> items = order.CartOrdered.Items();
            return items.Count > 0 && items[0].Product.definition.type == ProductType.Subscription;
        }

        static string ProductIdOf(Order order)
        {
            IReadOnlyList<CartItem> items = order.CartOrdered.Items();
            return items.Count > 0 ? items[0].Product.definition.storeSpecificId : null;
        }

        void SetConnection(StoreConnection state)
        {
            _connection = state;
            _owner.EmitConnectionChanged(state);
        }

        static string Short(string token) => string.IsNullOrEmpty(token) ? "-" : token.Length <= 8 ? token : token.Substring(0, 8);

        void Log(LogLevel level, string message)
        {
            if (_log.Count >= LogCapacity) _log.RemoveAt(0);
            _log.Add(new LogEntry(DateTime.Now, level, message));
            // A purchase is read as a sequence of these lines; a stack trace under each (Player Settings > Stack
            // Trace, Log) would bury them.
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[Storefront] {0} {1}", level.ToString().ToUpperInvariant(), message);
        }
    }
}
