using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using Logger = OneStoreCorp.Sdk.OneStoreLogger;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>
    /// The ONE store custom store for Unity IAP 5, on top of <see cref="OneSdk.Purchase"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Games do not create or call it directly: <see cref="OneStorePurchasing.Register(bool)"/> creates it and adds it to
    /// Unity IAP, which drives it through the StoreController, and the ONE store functions are reached through
    /// <see cref="IOneStoreExtensions"/>.
    /// </para>
    /// <para>
    /// It translates the standard Unity IAP flow (Connect, FetchProducts, FetchPurchases, Purchase, ConfirmPurchase,
    /// CheckEntitlement) into ONE SDK calls and maps the results back to Unity IAP orders and failure reasons
    /// (<see cref="FailureMapper"/>). Connecting, queueing and reconnecting are ONE SDK's job; this layer maps events and
    /// types, keeps what the store last reported, and runs the optional automatic sign-in and update recovery. Unity IAP
    /// callbacks are raised on the Unity main thread.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class OneStoreModule : UnityEngine.Purchasing.Extension.Store, IOneStoreExtensions
    {
        /// <summary>
        /// What every call reports when there is no purchase API: the editor and non-Android players.
        /// </summary>
        internal const string NotAndroidReason = "ONE store In-App Purchasing is only available on Android.";

        /// <summary>
        /// What a purchase started through <see cref="IOneStoreExtensions"/> reports while the store is not Connected.
        /// </summary>
        const string NotConnectedReason = "The store is not connected. Connect through the StoreController first.";

#pragma warning disable 618 // Auto is obsolete for new products; the store still sells the ones that exist.
        /// <summary>
        /// The ONE SDK type of a product listed as Monthly in the settings.
        /// </summary>
        static readonly Sdk.Purchase.ProductType MonthlyType = Sdk.Purchase.ProductType.Auto;
#pragma warning restore 618

        readonly OneSdkPurchase _purchase;
        readonly Sdk.Purchase.OneStoreExtensions _oneStore;
        readonly bool _autoHandleLoginAndUpdate;
        readonly string _unavailableReason;
        readonly Inventory _inventory = new Inventory();
        /// <summary>
        /// Ids of the products listed as Monthly: Unity sees them as Subscriptions, the store as Auto.
        /// </summary>
        readonly HashSet<string> _monthlyProductIds;
        /// <summary>
        /// The types FetchPurchases asks for: Inapp and Subs, plus Auto when a monthly product is listed.
        /// </summary>
        readonly Sdk.Purchase.ProductType[] _queriedTypes;

        /// <summary>
        /// The product whose purchase waits on a sign-in or update screen. ONE SDK refuses a second purchase only while
        /// one is in its hands; between the first answer and the retry it is not, so the guard is kept here.
        /// </summary>
        string _purchaseInRecovery;
        bool _disconnectedByApp;
        bool _storeCodeRequested;

        /// <summary>
        /// Creates the store and subscribes it to purchases that finish outside a purchase call.
        /// </summary>
        /// <param name="purchase">ONE SDK's purchase API, or null when the store cannot work (not Android)</param>
        /// <param name="oneStore">the ONE store app's own actions (sign-in, install or update, install source), or null</param>
        /// <param name="autoHandleLoginAndUpdate">whether to show the sign-in or update screen by itself and retry once</param>
        /// <param name="monthlyProductIds">ids of the products listed as Monthly, or null for none</param>
        /// <param name="unavailableReason">what every call reports when purchase is null</param>
        internal OneStoreModule(OneSdkPurchase purchase, Sdk.Purchase.OneStoreExtensions oneStore, bool autoHandleLoginAndUpdate,
            IReadOnlyCollection<string> monthlyProductIds = null, string unavailableReason = NotAndroidReason)
        {
            _purchase = purchase;
            _oneStore = oneStore;
            _autoHandleLoginAndUpdate = autoHandleLoginAndUpdate;
            _unavailableReason = unavailableReason ?? NotAndroidReason;
            _monthlyProductIds = new HashSet<string>(monthlyProductIds ?? Array.Empty<string>());
            _queriedTypes = _monthlyProductIds.Count == 0
                ? new[] { Sdk.Purchase.ProductType.Inapp, Sdk.Purchase.ProductType.Subs }
                : new[] { Sdk.Purchase.ProductType.Inapp, Sdk.Purchase.ProductType.Subs, MonthlyType };

            if (_purchase != null)
            {
                _purchase.PurchasesUpdated += OnPurchasesUpdated;
            }
            else
            {
                ConnectionState = ConnectionState.Unavailable;
            }
        }

        /// <summary>
        /// Connection state as Unity IAP reads it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// It stays Connected after a successful Connect even when the service binding drops: Unity IAP refuses every
        /// request while the store is not Connected, and ONE SDK reconnects on the next request, so reporting the drop
        /// would only block that reconnect. It is Unavailable off Android and in a build without the purchase module, and
        /// Disconnected after <see cref="EndConnection"/> or a failed Connect.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public ConnectionState ConnectionState { get; private set; } = ConnectionState.Disconnected;

        public string StoreCode { get; private set; }

        public Sdk.Purchase.ResultBase LastResult { get; private set; }

        T Record<T>(T result) where T : Sdk.Purchase.ResultBase
        {
            LastResult = result;
            return result;
        }

        // ================================================================ Store (Unity IAP)

        public override void Connect()
        {
            if (_purchase == null)
            {
                ConnectionState = ConnectionState.Unavailable;
                ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription(_unavailableReason, false));
                return;
            }

            Logger.Debug("[Connection] Unity IAP Connect");
            ConnectionState = ConnectionState.Connecting;
            _disconnectedByApp = false;
            ConnectOnce(recovered: false);
        }

        void ConnectOnce(bool recovered)
        {
            _purchase.Connect(result =>
            {
                Record(result);
                if (result.IsOk)
                {
                    Logger.Debug("[Connection] Store connected; Unity IAP can now fetch products and purchases.");
                    ConnectionState = ConnectionState.Connected;
                    FetchStoreCodeOnce();
                    ConnectCallback?.OnStoreConnectionSucceeded();
                    return;
                }

                if (!recovered && TryRecover(result, () => ConnectOnce(recovered: true), FailConnection))
                {
                    return;
                }

                FailConnection(result, null);
            });
        }

        void FailConnection(Sdk.Purchase.ResultBase result, string note)
        {
            Logger.Debug("[Connection] Store connection failed: {0}{1}", FailureMapper.Describe(result), note);
            if (result.Status == PurchaseStatus.ModuleNotInstalled)
            {
                // The game asked for purchases, so a module left out of the build is a setup mistake worth saying plainly.
                Logger.Warning("ONE SDK's purchase module is not in this build. Switch on In-App Purchasing in Project Settings > ONE store.");
            }

            // A build without the purchase module cannot connect however often it tries: that is Unity IAP's Unavailable.
            ConnectionState = result.Status == PurchaseStatus.ModuleNotInstalled ? ConnectionState.Unavailable : ConnectionState.Disconnected;
            ConnectCallback?.OnStoreConnectionFailed(new StoreConnectionFailureDescription(FailureMapper.Describe(result) + note,
                FailureMapper.IsRetryable(result)));
        }

        void FetchStoreCodeOnce()
        {
            var extensions = _purchase.OneStoreExtensions;
            if (_storeCodeRequested || extensions == null)
            {
                return;
            }

            _storeCodeRequested = true;
            extensions.FetchStoreCode((result, code) =>
            {
                if (result.IsOk && !string.IsNullOrEmpty(code))
                {
                    StoreCode = code;
                    Logger.Debug("[Connection] Store code: {0}", code);
                }
                else
                {
                    _storeCodeRequested = false;
                    Logger.Debug("[Connection] Store code not fetched: {0}", FailureMapper.Describe(result));
                }
            });
        }

        public override void FetchProducts(IReadOnlyCollection<ProductDefinition> products)
        {
            if (_purchase == null)
            {
                ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(
                    ProductFetchFailureReason.ProviderUnavailable, _unavailableReason));
                return;
            }

            // Query per ONE SDK type derived from the Unity ProductType. Unknown types are skipped (Unity reports them as unretrieved).
            var definitionsByStoreId = new Dictionary<string, ProductDefinition>();
            var idsByType = new Dictionary<Sdk.Purchase.ProductType, List<string>>();
            foreach (var definition in products)
            {
                var type = SdkTypeOf(definition);
                if (type == null)
                {
                    Logger.Warning("Product '{0}' has unsupported type {1}. Skipped.", definition.storeSpecificId, definition.type);
                    continue;
                }

                definitionsByStoreId[definition.storeSpecificId] = definition;
                if (!idsByType.TryGetValue(type.Value, out var ids))
                {
                    idsByType[type.Value] = ids = new List<string>();
                }

                ids.Add(definition.storeSpecificId);
            }

            Logger.Debug("[Products] FetchProducts: {0} definition(s), {1} type(s) to query.", products.Count, idsByType.Count);
            if (idsByType.Count == 0)
            {
                ProductsCallback?.OnProductsFetched(new List<ProductDescription>());
                return;
            }

            QueryProductsOnce(idsByType, definitionsByStoreId, recovered: false);
        }

        void QueryProductsOnce(Dictionary<Sdk.Purchase.ProductType, List<string>> idsByType,
            Dictionary<string, ProductDefinition> definitionsByStoreId, bool recovered)
        {
            var remaining = idsByType.Count;
            var details = new List<Sdk.Purchase.ProductDetails>();
            Sdk.Purchase.ProductDetailsResult failure = null;

            foreach (var pair in idsByType)
            {
                Logger.Debug("[Products] QueryProductDetails({0}): {1}", pair.Key, string.Join(", ", pair.Value));
                _purchase.QueryProductDetails(pair.Value, pair.Key, result =>
                {
                    Record(result);
                    if (result.IsOk)
                    {
                        details.AddRange(result.ProductDetails);
                        Logger.Debug("[Products] QueryProductDetails({0}): {1} of {2} returned.", pair.Key, result.ProductDetails.Count, pair.Value.Count);
                    }
                    else
                    {
                        failure = failure ?? result;
                    }

                    if (--remaining > 0)
                    {
                        return;
                    }

                    if (failure != null)
                    {
                        if (!recovered && TryRecover(failure, () => QueryProductsOnce(idsByType, definitionsByStoreId, recovered: true), FailProductsFetch))
                        {
                            return;
                        }

                        FailProductsFetch(failure, null);
                        return;
                    }

                    _inventory.UpdateProductDetails(details);
                    var missing = definitionsByStoreId.Keys.Except(details.Select(d => d.ProductId)).ToList();
                    Logger.Debug("[Products] FetchProducts: {0} product(s) returned{1}", details.Count,
                        missing.Count > 0 ? "; not found in the store: " + string.Join(", ", missing) : ".");
                    ProductsCallback?.OnProductsFetched(details.Select(d => ToProductDescription(d, definitionsByStoreId)).ToList());
                });
            }
        }

        void FailProductsFetch(Sdk.Purchase.ResultBase failure, string note)
        {
            Logger.Debug("[Products] FetchProducts failed: {0}{1}", FailureMapper.Describe(failure), note);
            ProductsCallback?.OnProductsFetchFailed(new ProductFetchFailureDescription(FailureMapper.ToProductFetchFailureReason(failure),
                FailureMapper.Describe(failure) + note, FailureMapper.IsRetryable(failure)));
        }

        /// <summary>
        /// The ONE SDK type a definition is queried, bought and restored as: Unity's type mapped by
        /// <see cref="FailureMapper.ToSdkProductType"/>, except that a Subscription listed as Monthly is Auto. Null for a
        /// type the store does not have.
        /// </summary>
        Sdk.Purchase.ProductType? SdkTypeOf(ProductDefinition definition)
        {
            var type = definition != null ? FailureMapper.ToSdkProductType(definition.type) : null;
            return type == Sdk.Purchase.ProductType.Subs && _monthlyProductIds.Contains(definition.storeSpecificId) ? MonthlyType : type;
        }

        static ProductDescription ToProductDescription(Sdk.Purchase.ProductDetails details, IReadOnlyDictionary<string, ProductDefinition> definitions)
        {
            var metadata = new ProductMetadata(
                details.FormattedPrice,
                details.Title,
                string.Empty,
                details.CurrencyCode,
                details.PriceMicros / 1_000_000m);

            var type = definitions.TryGetValue(details.ProductId, out var definition) ? definition.type : ProductType.Unknown;
            return new ProductDescription(details.ProductId, metadata, null, null, type);
        }

        public override void FetchPurchases()
        {
            if (_purchase == null)
            {
                PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(
                    PurchasesFetchFailureReason.PurchasingUnavailable, _unavailableReason));
                return;
            }

            QueryPurchasesOnce(recovered: false);
        }

        void QueryPurchasesOnce(bool recovered)
        {
            var remaining = _queriedTypes.Length;
            var purchases = new List<Sdk.Purchase.PurchaseData>();
            Sdk.Purchase.PurchasesResult failure = null;

            foreach (var type in _queriedTypes)
            {
                Logger.Debug("[Purchases] QueryPurchases({0})", type);
                _purchase.QueryPurchases(type, result =>
                {
                    Record(result);
                    if (result.IsOk)
                    {
                        _inventory.ReplacePurchases(type, result.Purchases);
                        purchases.AddRange(result.Purchases);
                        Logger.Debug("[Purchases] QueryPurchases({0}): {1} owned{2}", type, result.Purchases.Count, Describe(result.Purchases));
                    }
                    else
                    {
                        failure = failure ?? result;
                    }

                    if (--remaining > 0)
                    {
                        return;
                    }

                    if (failure != null)
                    {
                        if (!recovered && TryRecover(failure, () => QueryPurchasesOnce(recovered: true), FailPurchasesFetch))
                        {
                            return;
                        }

                        FailPurchasesFetch(failure, null);
                        return;
                    }

                    var orders = BuildOrders(purchases);
                    Logger.Debug("[Purchases] FetchPurchases: {0} pending, {1} confirmed, {2} deferred (from {3} store purchase(s)).",
                        orders.Count(o => o is PendingOrder), orders.Count(o => o is ConfirmedOrder), orders.Count(o => o is DeferredOrder), purchases.Count);
                    PurchaseFetchCallback?.OnAllPurchasesRetrieved(orders);
                });
            }
        }

        void FailPurchasesFetch(Sdk.Purchase.ResultBase failure, string note)
        {
            Logger.Debug("[Purchases] FetchPurchases failed: {0}{1}", FailureMapper.Describe(failure), note);
            PurchaseFetchCallback?.OnPurchasesRetrievalFailed(new PurchasesFetchFailureDescription(
                FailureMapper.ToPurchasesFetchFailureReason(failure), FailureMapper.Describe(failure) + note));
        }

        /// <summary>
        /// Converts purchases into Unity orders. Purchased and Pending ones count: a Pending purchase waits for payment
        /// and becomes DeferredOrder, as it does when a purchase returns it; confirmed non-consumables become
        /// ConfirmedOrder, the rest PendingOrder. Purchases whose product was not cached by FetchProducts cannot be built
        /// and are skipped.
        /// </summary>
        List<Order> BuildOrders(IEnumerable<Sdk.Purchase.PurchaseData> purchases)
        {
            var orders = new List<Order>();
            foreach (var purchase in purchases)
            {
                if (purchase.State != Sdk.Purchase.PurchaseState.Purchased && purchase.State != Sdk.Purchase.PurchaseState.Pending)
                {
                    Logger.Debug("[Purchases] Skipped {0}: {1}.", purchase.ProductId, purchase.State);
                    continue;
                }

                var product = ReadOnlyProductCache.FindByStoreSpecificId(purchase.ProductId);
                if (product == null)
                {
                    Logger.Warning("Purchase for '{0}' skipped: product was not fetched. Call FetchProducts before FetchPurchases.", purchase.ProductId);
                    continue;
                }

                var cart = new Cart(new CartItem(product, purchase.Quantity));
                var info = new OneStoreOrderInfo(purchase);
                var isConsumable = product.definition != null && product.definition.type == ProductType.Consumable;
                if (purchase.State == Sdk.Purchase.PurchaseState.Pending)
                {
                    orders.Add(new DeferredOrder(cart, info));
                }
                else if (purchase.IsConfirmed && !isConsumable)
                {
                    orders.Add(new ConfirmedOrder(cart, info));
                }
                else
                {
                    orders.Add(new PendingOrder(cart, info));
                }
            }

            return orders;
        }

        public override void Purchase(ICart cart) => Purchase(cart, null);

        public void PurchaseProduct(Product product, OneStorePurchaseOptions options)
            => Purchase(new Cart(new CartItem(product ?? throw new ArgumentNullException(nameof(product)))), options);

        public void Purchase(ICart cart, OneStorePurchaseOptions options)
        {
            if (_purchase == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchasingUnavailable, _unavailableReason));
                return;
            }

            if (FailIfNotConnected(cart))
            {
                return;
            }

            var items = cart.Items();
            if (items == null || items.Count != 1)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.NotSupported,
                    "ONE store supports exactly one product per purchase."));
                return;
            }

            var item = items[0];
            var definition = item.Product.definition;
            var type = SdkTypeOf(definition);
            if (type == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.ProductUnavailable,
                    $"Product '{item.Product.uSku}' has an unsupported type."));
                return;
            }

            Logger.Debug("[Purchase] Unity IAP Purchase {0} ({1}), quantity {2}, purchase options {3}.", definition.storeSpecificId,
                definition.type, item.Quantity, options != null ? "set" : "none");

            var purchaseParams = new PurchaseParams(DetailsFor(definition.storeSpecificId, type.Value, item.Product))
            {
                Quantity = Math.Max(1, item.Quantity),
                OneStoreOptions = OptionsFor(options, item.Product),
            };
            StartPurchase(cart, purchaseParams, recovered: false);
        }

        /// <summary>
        /// Refuses a purchase while the store is not Connected (connecting, or after <see cref="EndConnection"/>), as the
        /// StoreController does: its ConfirmPurchase would refuse the order anyway.
        /// </summary>
        bool FailIfNotConnected(ICart cart)
        {
            if (ConnectionState == ConnectionState.Connected)
            {
                return false;
            }

            Logger.Debug("[Purchase] Refused: the store is {0}.", ConnectionState);
            PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.StoreNotConnected, NotConnectedReason));
            return true;
        }

        /// <summary>
        /// The product details FetchProducts returned, or the id and type alone — all a purchase is routed by.
        /// </summary>
        Sdk.Purchase.ProductDetails DetailsFor(string productId, Sdk.Purchase.ProductType type, Product product)
            => _inventory.TryGetProductDetails(productId, out var details)
                ? details
                : new Sdk.Purchase.ProductDetails { ProductId = productId, Type = type, Title = product?.metadata?.localizedTitle ?? string.Empty };

        /// <summary>
        /// The options the store receives: the caller's, copied so the caller's object is never changed, with the
        /// product's localized title standing in for a missing product name.
        /// </summary>
        static OneStorePurchaseOptions OptionsFor(OneStorePurchaseOptions options, Product product) => new OneStorePurchaseOptions
        {
            DeveloperPayload = options?.DeveloperPayload,
            ProductName = options?.ProductName ?? product?.metadata?.localizedTitle,
            GameUserId = options?.GameUserId,
        };

        void StartPurchase(ICart cart, PurchaseParams purchaseParams, bool recovered)
        {
            if (!recovered && _purchaseInRecovery != null)
            {
                Logger.Debug("[Purchase] Refused {0}: {1} waits on a sign-in or update screen.", purchaseParams.ProductDetails.ProductId, _purchaseInRecovery);
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.ExistingPurchasePending,
                    $"A purchase for '{_purchaseInRecovery}' is already in progress."));
                return;
            }

            _purchase.Purchase(purchaseParams, result =>
            {
                Record(result);
                if (!result.IsOk)
                {
                    // The cart stays this call's own while the sign-in or update screen is up, so that a failed
                    // recovery is still reported for it.
                    var productId = purchaseParams.ProductDetails.ProductId;
                    if (!recovered && TryRecover(result,
                            () => { _purchaseInRecovery = null; StartPurchase(cart, purchaseParams, recovered: true); },
                            (failed, note) => { _purchaseInRecovery = null; FailPurchase(cart, failed, note); }))
                    {
                        _purchaseInRecovery = productId;
                        return;
                    }

                    FailPurchase(cart, result, null);
                    return;
                }

                var purchase = result.Purchase;
                switch (purchase?.State)
                {
                    case Sdk.Purchase.PurchaseState.Purchased:
                        _inventory.UpdatePurchase(purchase);
                        Logger.Debug("[Purchase] {0} paid; reported to Unity IAP as pending ({1}). Grant it, then confirm the order.",
                            purchase.ProductId, Short(purchase.PurchaseToken));
                        PurchaseCallback?.OnPurchaseSucceeded(new PendingOrder(cart, new OneStoreOrderInfo(purchase)));
                        break;
                    case Sdk.Purchase.PurchaseState.Pending:
                        Logger.Debug("[Purchase] {0} is waiting for payment; reported to Unity IAP as deferred.", purchase.ProductId);
                        PurchaseCallback?.OnPurchaseDeferred(new DeferredOrder(cart, new OneStoreOrderInfo(purchase)));
                        break;
                    default:
                        PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.Unknown,
                            "Purchase succeeded but no purchased record was returned."));
                        break;
                }
            });
        }

        void FailPurchase(ICart cart, Sdk.Purchase.ResultBase result, string note)
        {
            var reason = _disconnectedByApp && result.Status == PurchaseStatus.ServiceUnavailable
                ? PurchaseFailureReason.StoreNotConnected
                : FailureMapper.ToPurchaseFailureReason(result);
            Logger.Debug("[Purchase] {0} failed: {1}{2} -> {3}", cart.Items()?.FirstOrDefault()?.Product?.definition?.storeSpecificId,
                FailureMapper.Describe(result), note, reason);
            PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, reason, FailureMapper.Describe(result) + note));
        }

        /// <summary>
        /// Purchases that did not come back from a Purchase call (a purchase finished outside the app, a pending payment
        /// completed later). They reach Unity IAP as OnPurchasePending, like a purchase the game started.
        /// </summary>
        void OnPurchasesUpdated(Sdk.Purchase.PurchasesResult result)
        {
            Record(result);
            if (!result.IsOk)
            {
                Logger.Warning("Purchases update failed: {0}", FailureMapper.Describe(result));
                return;
            }

            foreach (var purchase in result.Purchases.Where(p => p.State == Sdk.Purchase.PurchaseState.Purchased))
            {
                _inventory.UpdatePurchase(purchase);
                var product = ReadOnlyProductCache?.FindByStoreSpecificId(purchase.ProductId);
                if (product == null)
                {
                    Logger.Warning("Purchase of '{0}' made outside the app arrived before its product was fetched; FetchPurchases will report it.",
                        purchase.ProductId);
                    continue;
                }

                Logger.Debug("[Purchases] {0} was bought outside the app; reported to Unity IAP as pending ({1}).",
                    purchase.ProductId, Short(purchase.PurchaseToken));
                PurchaseCallback?.OnPurchaseSucceeded(new PendingOrder(new Cart(new CartItem(product, purchase.Quantity)), new OneStoreOrderInfo(purchase)));
            }
        }

        public override void FinishTransaction(PendingOrder pendingOrder)
        {
            if (_purchase == null)
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.PurchasingUnavailable, _unavailableReason));
                return;
            }

            var item = pendingOrder.CartOrdered?.Items()?.FirstOrDefault();
            var definition = item?.Product?.definition;
            var purchase = ResolvePurchaseData(pendingOrder, definition);
            if (purchase == null)
            {
                ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder, PurchaseFailureReason.PurchaseMissing,
                    "Could not resolve ONE store purchase data from the order receipt."));
                return;
            }

            var consumable = definition?.type == ProductType.Consumable;
            if (!consumable && purchase.IsConfirmed)
            {
                Logger.Debug("[Finish] {0} {1} is already acknowledged; no store call.", purchase.ProductId, Short(purchase.PurchaseToken));
                ConfirmCallback?.OnConfirmOrderSucceeded(pendingOrder.Info.TransactionID);
                return;
            }

            Logger.Debug("[Finish] ConfirmPurchase {0} ({1}) -> {2}.", purchase.ProductId, Short(purchase.PurchaseToken),
                consumable ? "consume" : "acknowledge");

            void OnConfirmed(Sdk.Purchase.PurchaseResult result)
            {
                Record(result);
                if (!result.IsOk)
                {
                    Logger.Debug("[Finish] ConfirmPurchase {0} failed: {1}", purchase.ProductId, FailureMapper.Describe(result));
                    ConfirmCallback?.OnConfirmOrderFailed(new FailedOrder(pendingOrder,
                        FailureMapper.ToPurchaseFailureReason(result), FailureMapper.Describe(result)));
                    return;
                }

                if (consumable)
                {
                    _inventory.RemovePurchase(purchase.ProductId);
                }
                else
                {
                    purchase.IsConfirmed = true;
                    _inventory.UpdatePurchase(purchase);
                }

                ConfirmCallback?.OnConfirmOrderSucceeded(pendingOrder.Info.TransactionID);
            }

            if (consumable)
            {
                _purchase.Consume(purchase, OnConfirmed);
            }
            else
            {
                _purchase.Acknowledge(purchase, OnConfirmed);
            }
        }

        Sdk.Purchase.PurchaseData ResolvePurchaseData(Order order, ProductDefinition definition)
        {
            if (order.Info is OneStoreOrderInfo info && info.PurchaseData != null)
            {
                return info.PurchaseData;
            }

            var known = _inventory.FindPurchaseByToken(order.Info?.TransactionID);
            if (known != null)
            {
                return known;
            }

            if (!OneStoreReceipt.TryParse(order.Info?.Receipt, out var fromReceipt))
            {
                return null;
            }

            // The store's JSON has no product type; the definition says which it is.
            fromReceipt.ProductType = SdkTypeOf(definition) ?? Sdk.Purchase.ProductType.Inapp;
            return fromReceipt;
        }

        public override void CheckEntitlement(ProductDefinition product)
        {
            if (_purchase == null || !_inventory.TryGetPurchaseByProductId(product.storeSpecificId, out var purchase)
                || purchase.State != Sdk.Purchase.PurchaseState.Purchased)
            {
                Logger.Debug("[Entitlement] {0}: NotEntitled (no owned purchase in the last query).", product.storeSpecificId);
                EntitlementCallback?.OnCheckEntitlement(product, EntitlementStatus.NotEntitled);
                return;
            }

            var status = product.type == ProductType.Consumable ? EntitlementStatus.EntitledUntilConsumed
                : purchase.IsConfirmed ? EntitlementStatus.FullyEntitled
                : EntitlementStatus.EntitledButNotFinished;
            Logger.Debug("[Entitlement] {0}: {1}", product.storeSpecificId, status);
            EntitlementCallback?.OnCheckEntitlement(product, status);
        }

        // ================================================================ Automatic sign-in / update recovery

        /// <summary>
        /// When automatic handling is on and the store asks for a sign-in (store code 10) or an install / update (11),
        /// shows that screen and runs retry once on success, or onFailed when the screen does not succeed. Returns
        /// true when the failure was taken over.
        /// </summary>
        /// <remarks>
        /// onFailed receives the result to report and a note for its description, and LastResult becomes that result.
        /// A screen that ends asking for a store action itself (an update after the sign-in) is reported in place of
        /// the original, so the game is not sent back to the screen that already failed; any other screen failure keeps
        /// the original result and adds how the screen ended to the description.
        /// </remarks>
        bool TryRecover(Sdk.Purchase.ResultBase result, Action retry, Action<Sdk.Purchase.ResultBase, string> onFailed)
        {
            if (!_autoHandleLoginAndUpdate || _oneStore == null || result.Status != PurchaseStatus.StoreActionRequired)
            {
                return false;
            }

            Action<Sdk.Purchase.OneStoreResult> onScreen = screen =>
            {
                Logger.Debug("[Recovery] Result: {0}", screen);
                if (screen.IsOk)
                {
                    retry();
                }
                else if (screen.Status == OneStoreStatus.StoreActionRequired)
                {
                    onFailed(Record(FromScreen(result, screen)), null);
                }
                else
                {
                    onFailed(Record(result), ScreenNote(screen));
                }
            };

            switch (result.StoreCode)
            {
                case FailureMapper.StoreCodeNeedLogin:
                    Logger.Debug("[Recovery] Sign-in needed: showing the ONE store sign-in, then retrying once.");
                    _oneStore.LaunchSignInFlow(onScreen);
                    return true;
                case FailureMapper.StoreCodeNeedUpdate:
                    Logger.Debug("[Recovery] Update needed: showing the ONE store install/update, then retrying once.");
                    _oneStore.LaunchUpdateOrInstallFlow(onScreen);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// A screen that ended asking for a store action, as the result of the request it was shown for.
        /// </summary>
        static Sdk.Purchase.ResultBase FromScreen(Sdk.Purchase.ResultBase original, Sdk.Purchase.OneStoreResult screen) => new Sdk.Purchase.PurchaseResult
        {
            Status = PurchaseStatus.StoreActionRequired,
            Store = original.Store,
            Operation = screen.Operation,
            StoreCode = screen.StoreCode,
            StoreCodeName = screen.StoreCodeName,
            Message = screen.Message,
            ErrorCode = screen.ErrorCode,
        };

        /// <summary>
        /// " (recovery screen: UserCanceled 1 RESULT_USER_CANCELED, message)": how a screen ended, for a failure description.
        /// </summary>
        static string ScreenNote(Sdk.Purchase.OneStoreResult screen)
            => $" (recovery screen: {screen.Status}"
                + (screen.StoreCode != Sdk.Purchase.OneStoreResult.NoStoreCode ? $" {screen.StoreCode} {screen.StoreCodeName}" : string.Empty)
                + (screen.Message != null ? $", {screen.Message}" : string.Empty) + ")";

        // ================================================================ IOneStoreExtensions

        public Sdk.Purchase.ProductDetails GetProductDetail(string productId)
            => _inventory.TryGetProductDetails(productId, out var details) ? details : null;

        public Sdk.Purchase.PurchaseData GetPurchaseData(string purchaseToken) => _inventory.FindPurchaseByToken(purchaseToken);

        public void UpdateSubscription(Product product, string oldPurchaseToken, ReplacementMode replacementMode)
            => UpdateSubscription(product, oldPurchaseToken, replacementMode, null);

        public void UpdateSubscription(Product product, string oldPurchaseToken, ReplacementMode replacementMode, OneStorePurchaseOptions options)
        {
            var cart = new Cart(new CartItem(product ?? throw new ArgumentNullException(nameof(product))));
            if (_purchase == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchasingUnavailable, _unavailableReason));
                return;
            }

            if (FailIfNotConnected(cart))
            {
                return;
            }

            if (product.definition == null || product.definition.type != ProductType.Subscription)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.NotSupported,
                    "UpdateSubscription requires a Subscription product."));
                return;
            }

            var oldPurchase = _inventory.FindPurchaseByToken(oldPurchaseToken);
            if (oldPurchase == null)
            {
                PurchaseCallback?.OnPurchaseFailed(new FailedOrder(cart, PurchaseFailureReason.PurchaseMissing,
                    "UpdateSubscription requires the purchase token of a current subscription from FetchPurchases."));
                return;
            }

            Logger.Debug("[Purchase] UpdateSubscription {0} -> {1} ({2}), purchase options {3}.", oldPurchase.ProductId, product.definition.storeSpecificId,
                replacementMode, options != null ? "set" : "none");
            var purchaseParams = new PurchaseParams(DetailsFor(product.definition.storeSpecificId, SdkTypeOf(product.definition) ?? Sdk.Purchase.ProductType.Subs, product))
            {
                OneStoreOptions = OptionsFor(options, product),
            }.SubscriptionUpdate(oldPurchase, replacementMode);
            StartPurchase(cart, purchaseParams, recovered: false);
        }

        public void LaunchSignInFlow(Action<Sdk.Purchase.OneStoreResult> onResult) => WithOneStore(onResult, oneStore => oneStore.LaunchSignInFlow(onResult));

        public void LaunchUpdateOrInstallFlow(Action<Sdk.Purchase.OneStoreResult> onResult) => WithOneStore(onResult, oneStore => oneStore.LaunchUpdateOrInstallFlow(onResult));

        public void LaunchManageSubscription(Sdk.Purchase.PurchaseData purchaseData = null)
        {
            Logger.Debug("[Purchases] LaunchManageSubscription {0}", purchaseData?.ProductId ?? "(subscription list)");
            _purchase?.LaunchManageSubscription(purchaseData);
        }

        public void ManageRecurringProduct(string purchaseToken, RecurringAction action, Action<Sdk.Purchase.ResultBase> onResult)
        {
            const string operation = "manageRecurringProduct";
            var extensions = _purchase?.OneStoreExtensions;
            if (extensions == null)
            {
                Answer(onResult, new Sdk.Purchase.PurchaseResult
                {
                    Status = PurchaseStatus.FeatureNotSupported,
                    Operation = operation,
                    Message = _purchase == null ? _unavailableReason : "This build's store is not ONE store.",
                    ErrorCode = "ONESDK-FEATURE_NOT_SUPPORTED",
                });
                return;
            }

            var purchase = _inventory.FindPurchaseByToken(purchaseToken);
            if (purchase == null)
            {
                Answer(onResult, new Sdk.Purchase.PurchaseResult
                {
                    Status = PurchaseStatus.DeveloperError,
                    Operation = operation,
                    Message = "ManageRecurringProduct requires the purchase token of a monthly product from FetchPurchases.",
                    ErrorCode = "ONESDK-DEVELOPER_ERROR",
                });
                return;
            }

            Logger.Debug("[Purchases] ManageRecurringProduct {0} ({1}) -> {2}.", purchase.ProductId, Short(purchase.PurchaseToken), action);
            extensions.ManageRecurringProduct(purchase, action, result =>
            {
                Record(result);
                Logger.Debug("[Purchases] ManageRecurringProduct {0}: {1}.", purchase.ProductId, result.IsOk ? "ok" : FailureMapper.Describe(result));
                onResult?.Invoke(result);
            });
        }

        /// <summary>
        /// Delivers a result this store made without asking the store: next frame, like every ONE SDK answer.
        /// </summary>
        static void Answer(Action<Sdk.Purchase.ResultBase> onResult, Sdk.Purchase.ResultBase result)
        {
            if (onResult != null)
            {
                MainThreadDispatcher.RunOnMainThread(() => onResult(result));
            }
        }

        void WithOneStore(Action<Sdk.Purchase.OneStoreResult> onResult, Action<Sdk.Purchase.OneStoreExtensions> run)
        {
            if (_oneStore == null)
            {
                // Next frame, like every OneStoreExtensions answer: never inside the call that asked.
                var unavailable = new Sdk.Purchase.OneStoreResult
                {
                    Status = OneStoreStatus.ServiceUnavailable,
                    Message = _unavailableReason,
                    ErrorCode = "ONESDK-SERVICE_UNAVAILABLE",
                };
                if (onResult != null)
                {
                    MainThreadDispatcher.RunOnMainThread(() => onResult(unavailable));
                }

                return;
            }

            run(_oneStore);
        }

        public void EndConnection()
        {
            if (_purchase == null)
            {
                return;
            }

            Logger.Debug("[Connection] EndConnection: disconnecting from the ONE store service.");
            _disconnectedByApp = true;
            ConnectionState = ConnectionState.Disconnected;
            _purchase.Disconnect();
        }

        public Sdk.Purchase.StoreType GetStoreType() => _oneStore?.StoreType() ?? Sdk.Purchase.StoreType.Unknown;

        // ================================================================ Logging

        /// <summary>
        /// First 8 characters of a purchase token: enough to tell purchases apart in a log, not to reuse one.
        /// </summary>
        internal static string Short(string token) => string.IsNullOrEmpty(token) ? "-" : token.Length <= 8 ? token : token.Substring(0, 8) + "…";

        /// <summary>
        /// ": p500 (Purchased, not confirmed, 1a2b3c4d…)" per purchase, for the flow log.
        /// </summary>
        static string Describe(IReadOnlyCollection<Sdk.Purchase.PurchaseData> purchases)
            => purchases.Count == 0 ? "." : ": " + string.Join(", ", purchases.Select(p =>
                $"{p.ProductId} ({p.State}, {(p.IsConfirmed ? "confirmed" : "not confirmed")}, {Short(p.PurchaseToken)})"));
    }
}
