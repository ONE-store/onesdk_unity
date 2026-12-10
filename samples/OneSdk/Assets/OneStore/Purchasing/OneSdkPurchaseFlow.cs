using System;
using System.Collections.Generic;
using UnityEngine;
using Sdk = OneStoreCorp.Sdk.Purchase;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// The sample itself: in-app purchases driven straight through ONE SDK's facade, <c>OneSdk.Purchase</c>. This single
    /// file holds the whole flow in order, from connecting to subscription management.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The game never touches this class directly; it goes through <see cref="Storefront"/>. Read it top to bottom,
    /// which is the call order:
    /// </para>
    /// <code>
    ///   1. Connect                    Connect -> OnConnected
    ///   2. Fetch product info         QueryProductDetails per type (ids and kinds from OneSdkProducts)
    ///   3. Request a purchase         Purchase (the store's own options travel in PurchaseParams.StoreOptions)
    ///   4. Purchase result callback   OnPurchaseResult, PurchasesUpdated   -- do NOT grant here
    ///   5. Confirm                    Consume for consumables, Acknowledge for everything else
    ///   6. Subscription state         IsAutoRenewing carried by the QueryPurchases result
    ///   7. Check pending purchases    QueryPurchases per type
    ///   8. Restore purchases          = run 2 -> 7 again
    ///   9. Open subscription manager  LaunchManageSubscription (one call for every store)
    ///  10. Monthly product (auto)     ONE store's ManageRecurringProduct cancels or resumes it; re-read with 7
    ///   +. Sign-in / install recovery ONE store asks for a sign-in (code 10) or an update (11): show it and retry once
    ///   +. Promoted purchase          Apple App Store: a product tapped on the game's App Store page, bought as in 3
    /// </code>
    /// <para>
    /// The same file builds for both stores. Nothing is defined for a ONE store build; a Google Play build defines
    /// <c>ONESDK_STORE_GOOGLEPLAY</c>, and ONE SDK's ONE store assembly (OneStoreExtensions, OneStoreResult,
    /// OneStorePurchaseOptions, RecurringAction) is then left out of the build. Code that names those types sits under
    /// <c>#if !ONESDK_STORE_GOOGLEPLAY</c>; Google Play's under <c>#if ONESDK_STORE_GOOGLEPLAY</c>. In a Google Play
    /// build the ONE store-only actions (sign-in, update, monthly product) log why they did nothing.
    /// </para>
    /// <para>
    /// Rules: never swallow an error in a try/catch; never run game logic inside a callback. Results are converted to
    /// this sample's own types (PurchaseTypes.cs) and handed out as Storefront events only.
    /// </para>
    /// <para>
    /// How a ONE SDK result maps to this sample's StoreErrorKind. Every result carries the store-neutral PurchaseStatus,
    /// the store's own code (StoreCode, e.g. 10) and the error code to show users and support (ErrorCode, e.g.
    /// "ONESTORE-10").
    /// </para>
    /// <code>
    ///  PurchaseStatus                    StoreErrorKind
    ///  UserCanceled                      Canceled        User closed the payment sheet. Toast only
    ///  StoreActionRequired, code 10      NeedLogin       Retry after LaunchSignInFlow
    ///  StoreActionRequired, other codes  NeedUpdate      Retry after LaunchUpdateOrInstallFlow (11: install or update)
    ///  ServiceUnavailable                Network         Store app/server hiccup or timeout. Offer retry
    ///  ItemAlreadyOwned                  AlreadyOwned    Re-purchase before consume/acknowledge. Recover via QueryPurchases
    ///  SignatureInvalid                  Security        Do not grant
    ///  ItemUnavailable                   ProductUnavailable  Not registered, sales stopped, or a typo in the ID
    ///  PurchaseInProgress                Busy            Another purchase is still running
    ///  anything else                     Other           Show ErrorCode so the user can quote it
    /// </code>
    /// <para>
    /// A failure this sample decides without asking the store carries its own name instead: PRODUCT_NOT_FETCHED,
    /// PURCHASE_IN_PROGRESS, STORE_NOT_CONNECTED, ORDER_NOT_FOUND.
    /// </para>
    /// <para>
    /// Not thread-safe; ONE SDK calls back on the Unity main thread, and Storefront calls from there too.
    /// </para>
    /// </remarks>
    internal sealed class OneSdkPurchaseFlow
    {
        const int LogCapacity = 300;

        /// <summary>
        /// ONE store's RESULT_NEED_LOGIN: the user is not signed in to the ONE store app.
        /// </summary>
        const int NeedLoginCode = 10;

#pragma warning disable 618 // Auto is obsolete for new products; the sample still sells its existing monthly product.
        /// <summary>
        /// The product types this build asks the store about, in query order. Google Play has no monthly product.
        /// </summary>
        static readonly Sdk.ProductType[] QueriedTypes =
        {
            Sdk.ProductType.Inapp,
            Sdk.ProductType.Subs,
#if !ONESDK_STORE_GOOGLEPLAY
            Sdk.ProductType.Auto,
#endif
        };
#pragma warning restore 618

        readonly Storefront _owner;
        readonly IReadOnlyDictionary<string, CatalogExtras.Entry> _catalog;
        // Every product id below is the catalog id. The store's own id appears only in ONE SDK's types (ProductDetails,
        // PurchaseData) and is translated by _ids where they come in; see CatalogIds.
        // Product id -> details from the last product fetch. Ids the store did not return have no entry.
        readonly Dictionary<string, Sdk.ProductDetails> _details = new Dictionary<string, Sdk.ProductDetails>();
        // Purchase token -> a paid purchase that has not been consumed or acknowledged yet.
        readonly Dictionary<string, Sdk.PurchaseData> _pending = new Dictionary<string, Sdk.PurchaseData>();
        // Product ID -> the active subscription's PurchaseData from the last fetch, for opening its own page in the manager.
        readonly Dictionary<string, Sdk.PurchaseData> _subscriptionData = new Dictionary<string, Sdk.PurchaseData>();
        // Subscriptions acknowledged since the last fetch: the data kept for them is the one from before.
        readonly HashSet<string> _acknowledgedTokens = new HashSet<string>();
        // Purchase token -> the monthly product's PurchaseData. ManageRecurringProduct wants the whole signed record.
        readonly Dictionary<string, Sdk.PurchaseData> _monthlyByToken = new Dictionary<string, Sdk.PurchaseData>();
        readonly List<LogEntry> _log = new List<LogEntry>();

        Sdk.OneSdkProducts _products;
        CatalogIds _ids = new CatalogIds(null);
#if !ONESDK_STORE_GOOGLEPLAY
        Sdk.OneStoreExtensions _oneStore;
        // Auto Login / Update: ONE SDK shows the sign-in or update screen itself, so TryRecover leaves it alone.
        bool _sdkRecovers;
#endif
        StoreConnection _connection = StoreConnection.Idle;
        string _purchasingProductId;
        // A promoted purchase the Apple App Store handed over, kept until the product list has been fetched.
        Sdk.ProductDetails _promoted;
        bool _listensForPromotions;
#pragma warning disable 414 // Read only by the ONE store recovery; a Google Play build only resets it.
        bool _recoveredOnce;
#pragma warning restore 414
        string _storeCode;
        Sdk.ResultBase _lastResult;

        public OneSdkPurchaseFlow(Storefront owner, bool korean)
        {
            _owner = owner;
            _catalog = CatalogExtras.Load(korean);
        }

        static Sdk.OneSdkPurchase Api => OneStoreCorp.Sdk.OneSdk.Purchase;

        // ================================================================================================
        // 1. Connect to the store
        // ================================================================================================
        //
        // There is nothing to register: ONE SDK starts before the first scene and configures OneSdk.Purchase with the
        // key from Project Settings > ONE store (generated into OneStoreTangle / GooglePlayTangle). Every call connects by itself, so
        // Connect is optional; the sample calls it first so the shop knows whether the store can be used at all.
        //
        // The product list (ids, kinds, titles and coin payouts) is Resources/OneSdkProducts.asset, edited in the Product
        // Catalog window (Window > ONE store > Product Catalog). The build only warns when it is missing, so check it here.
        // A product may have its own id in ONE store or Google Play; the game still knows it by its catalog id, and this
        // flow translates where it talks to ONE SDK (CatalogIds).
        //
        // The store's own functions come from GetExtensions<T>(): OneStoreExtensions in a ONE store build,
        // GooglePlayExtensions in a Google Play build. In the editor ONE SDK's EditorStore gives the extensions of the
        // store the build target is for (its sign-in and update screens end as EditorStore.Next picks); otherwise they
        // are null off a device.
        public void Begin()
        {
            _products = Sdk.OneSdkProducts.Load();
            if (_products == null)
            {
                Log(LogLevel.Err, "The product list asset is missing. Open Window > ONE store > Product Catalog once to create Resources/OneSdkProducts.asset.");
                SetConnection(StoreConnection.Unavailable);
                return;
            }

            _ids = new CatalogIds(_products);
#if !ONESDK_STORE_GOOGLEPLAY
            _oneStore = Api.GetExtensions<Sdk.OneStoreExtensions>();
            OneStoreCorp.Sdk.OneSdkSettings settings = OneStoreCorp.Sdk.OneSdkSettings.Load();
            _sdkRecovers = settings != null && settings.AutoHandleLoginAndUpdate;
#endif
            // Purchases that finish outside a Purchase call: bought outside the game, or a pending payment completed.
            Api.PurchasesUpdated += OnPurchasesUpdated;
            Connect();
        }

        void ConnectNow()
        {
            Log(LogLevel.Call, "Connect");
            SetConnection(StoreConnection.Connecting);
            Api.Connect(OnConnected);
        }

        void OnConnected(Sdk.PurchaseResult result)
        {
            Remember(result);
            if (result.IsOk)
            {
                Log(LogLevel.Ok, "Connected");
                _recoveredOnce = false;
                SetConnection(StoreConnection.Connected);
                ListenForPromotedPurchases();
                FetchStoreCode();
                FetchProducts();
                return;
            }

            Log(LogLevel.Err, $"Connection failed: {Describe(result)}");
            LogHint(result);
            // Retry through ConnectNow, not Connect: the state is still Connecting here, so Connect would skip the retry.
            if (TryRecover(result, ConnectNow))
            {
                return;
            }

            SetConnection(StoreConnection.Failed);
            _owner.EmitPurchasesFetchFailed(ToError(result, result.Message, StoreErrorKind.NotConnected));
        }

        // The market code (x-market-code) an app server sends with ONE store server API requests; this sample shows it
        // on the debug screen. ONE store only; it answers separately from Connect.
        void FetchStoreCode()
        {
#if !ONESDK_STORE_GOOGLEPLAY
            _oneStore?.FetchStoreCode((result, code) =>
            {
                if (result.IsOk)
                {
                    _storeCode = code;
                }
                else
                {
                    Log(LogLevel.Warn, $"FetchStoreCode failed: {Describe(result)}");
                }
            });
#endif
        }

        // ================================================================================================
        // 2. Fetch product info
        // ================================================================================================
        //
        // QueryProductDetails takes one product type per call, so the list is asked type by type: Inapp (coin packs),
        // Subs (character passes) and, in a ONE store build, Auto (the legacy monthly product). OneSdkProducts.Ids(type)
        // gives this build's store ids of that type; a type with no ids is not asked.
        //
        // Ids the store does not sell are simply left out of the answer, which is how the monthly product disappears
        // for an app id it is not registered for. The shop draws what came back. A failed monthly query is logged and
        // skipped for the same reason; a failed Inapp or Subs query fails the whole fetch.
        //
        // What to look at in each ProductDetails:
        //   Title           Per-language product name registered in the store -> card title
        //   FormattedPrice  Display as is. ONE store sends digits only, no currency symbol ("1320")
        //   CurrencyCode    "KRW" -> appended after the number when displaying (ShopPanel.PriceLabel)
        // Descriptions and coin amounts are not sent; they come from the Product Catalog, badges from the shop data
        // (CatalogExtras).
        public void FetchProducts()
        {
            if (_connection != StoreConnection.Connected)
            {
                Log(LogLevel.Warn, "FetchProducts skipped: not connected");
                return;
            }

            Log(LogLevel.Call, "FetchProducts");
            _owner.BeginRequest();
            QueryProducts(0, new List<Sdk.ProductDetails>());
        }

        void QueryProducts(int typeIndex, List<Sdk.ProductDetails> found)
        {
            if (typeIndex >= QueriedTypes.Length)
            {
                OnProductsFetched(found);
                return;
            }

            Sdk.ProductType type = QueriedTypes[typeIndex];
            string[] ids = _products.Ids(type);
            if (ids.Length == 0)
            {
                QueryProducts(typeIndex + 1, found);
                return;
            }

            Api.QueryProductDetails(ids, type, result =>
            {
                Remember(result);
                if (result.IsOk)
                {
                    found.AddRange(result.ProductDetails);
                    QueryProducts(typeIndex + 1, found);
                    return;
                }

                if (IsOptional(type))
                {
                    Log(LogLevel.Warn, $"FetchProducts {type} failed, continuing without it: {Describe(result)}");
                    LogHint(result);
                    QueryProducts(typeIndex + 1, found);
                    return;
                }

                OnProductsFetchFailed(type, result);
            });
        }

        void OnProductsFetched(List<Sdk.ProductDetails> found)
        {
            _owner.EndRequest();
            _recoveredOnce = false;
            _details.Clear();
            foreach (Sdk.ProductDetails details in found)
            {
                _details[_ids.ToCatalog(details.ProductId)] = details;
            }

            // Shown in the order of the product list, not the order the queries answered.
            var visible = new List<StoreProduct>(_details.Count);
            var missing = new List<string>();
            foreach (Sdk.OneSdkProduct product in _products.Products)
            {
                string id = product?.id?.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                if (!_details.TryGetValue(id, out Sdk.ProductDetails details))
                {
                    missing.Add(_ids.Describe(id));
                    continue;
                }

                _catalog.TryGetValue(id, out CatalogExtras.Entry extra);
                visible.Add(new StoreProduct
                {
                    Id = id,
                    IsSubscription = details.Type != Sdk.ProductType.Inapp,
                    IsMonthly = IsMonthly(product),
                    Title = details.Title,
                    PriceText = details.FormattedPrice,
                    CurrencyCode = details.CurrencyCode,
                    Coins = extra.Coins,
                    BadgeText = extra.Badge,
                });
            }

            Log(LogLevel.Ok, $"FetchProducts · {visible.Count} products");
            foreach (StoreProduct product in visible)
            {
                Log(LogLevel.Info, $"Product {_ids.Describe(product.Id)}: {product.Title} {product.PriceText}");
            }

            if (missing.Count > 0)
            {
                Log(LogLevel.Warn, $"Not returned by the store (not registered for {Application.identifier}, or not on sale): {string.Join(", ", missing)}");
            }

            _owner.EmitProductsChanged(visible);

            // 7. Nothing restores automatically on connect, so chain the pending-purchase check here.
            FetchPurchases();
            OfferPromotedPurchase();
        }

        void OnProductsFetchFailed(Sdk.ProductType type, Sdk.ProductDetailsResult result)
        {
            _owner.EndRequest();
            Log(LogLevel.Err, $"FetchProducts {type} failed: {Describe(result)}");
            LogHint(result);
            if (TryRecover(result, FetchProducts))
            {
                return;
            }

            _owner.EmitPurchasesFetchFailed(ToError(result, result.Message, StoreErrorKind.Other));
        }

        // ================================================================================================
        // 3. Request a purchase
        // ================================================================================================
        //
        // Only one purchase runs at a time. The UI blocks first via Storefront.Busy; if it still gets here, the
        // failure is reported as an event.
        //
        // Each store's own options go in PurchaseParams.StoreOptions. In a ONE store build, OneStorePurchaseOptions
        // carries DeveloperPayload, which comes back verbatim on the purchase (OneStoreExtensions.DeveloperPayload), so
        // put something that identifies the order in it. In a live service with server-side validation, an order ID
        // issued by your server is the natural choice. A Google Play build sends no options: the sample has no base plan
        // or offer to choose, and GooglePlayPurchaseOptions.ObfuscatedAccountId is where a game's account id would go.
        public void Purchase(string productId)
        {
            if (productId == null || !_details.TryGetValue(productId, out Sdk.ProductDetails details))
            {
                _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PRODUCT_NOT_FETCHED",
                    "Products have not been fetched yet, or this product is not in the list.", StoreErrorKind.ProductUnavailable));
                return;
            }

            if (_connection != StoreConnection.Connected)
            {
                _owner.EmitPurchaseFailed(productId, new StoreError(-1, "STORE_NOT_CONNECTED",
                    "Not connected to the store. Connect first.", StoreErrorKind.NotConnected));
                return;
            }

            if (_purchasingProductId != null)
            {
                _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PURCHASE_IN_PROGRESS",
                    "Another purchase is already in progress.", StoreErrorKind.Busy));
                return;
            }

            var purchaseParams = new Sdk.PurchaseParams(details);
#if !ONESDK_STORE_GOOGLEPLAY
            purchaseParams.StoreOptions = new Sdk.OneStorePurchaseOptions
            {
                DeveloperPayload = productId + ":" + DateTime.UtcNow.Ticks,
            };
#endif

            Log(LogLevel.Call, $"Purchase {_ids.Describe(productId)}");
            _purchasingProductId = productId;
            _owner.BeginRequest();
            Api.Purchase(purchaseParams, result => OnPurchaseResult(productId, result));
        }

        // ================================================================================================
        // +. Promoted purchase (Apple App Store only)
        // ================================================================================================
        //
        // A product the user taps on the game's App Store page opens the game, and AppStoreExtensions hands it to the
        // listener set here. Nothing is bought yet: the game decides when, and buys it through Purchase like a tap in
        // the shop, so paying, granting, confirming and the error notices are the shop's own. The listener goes on as
        // soon as the store connects; a product that came earlier waited in ONE SDK until then.
        //
        // The flow holds the product until the product list has been fetched, because the shop that sells it draws
        // from that list, and then announces it as Storefront.PromotedPurchaseArrived under its catalog id. The
        // ProductDetails the App Store sent replaces the fetched one, so what the user tapped is what is bought.
        //
        // GetExtensions<AppStoreExtensions>() is null in Android builds, and in the editor unless the build target is iOS
        // (then ONE SDK's EditorStore answers it), so nothing listens there.
        void ListenForPromotedPurchases()
        {
            if (_listensForPromotions)
            {
                return;
            }

            Sdk.AppStoreExtensions appStore = Api.GetExtensions<Sdk.AppStoreExtensions>();
            if (appStore == null)
            {
                return;
            }

            _listensForPromotions = true;
            if (!appStore.IsPromotedPurchaseSupported)
            {
                Log(LogLevel.Info, "Promoted purchases need iOS 16.4 or later; not listening");
                return;
            }

            Log(LogLevel.Call, "SetPromotedPurchaseListener");
            appStore.SetPromotedPurchaseListener(OnPromotedPurchase);
        }

        // When the build target is not iOS, the PlayMode tests call this directly, as the listener would: the editor then
        // has no Apple App Store extensions.
        void OnPromotedPurchase(Sdk.ProductDetails details)
        {
            Log(LogLevel.Ok, $"Promoted purchase {_ids.Describe(_ids.ToCatalog(details.ProductId))}"
                             + (_details.Count == 0 ? ", waiting for the product list" : string.Empty));
            _promoted = details;
            OfferPromotedPurchase();
        }

        void OfferPromotedPurchase()
        {
            if (_promoted == null || _details.Count == 0)
            {
                return;
            }

            string productId = _ids.ToCatalog(_promoted.ProductId);
            _details[productId] = _promoted;
            _promoted = null;
            _owner.EmitPromotedPurchase(productId);
        }

        // ================================================================================================
        // 4. Purchase result callbacks
        // ================================================================================================
        //
        // A purchase call answers once, here. Ok with a Purchased record means payment is done but the app has not yet
        // granted the item and confirmed it (step 5):
        //   PurchaseData.PurchaseToken = the store's purchaseToken. It is the key of the idempotent grant ledger
        //   PurchaseData.OriginalJson + Signature = what a server would validate
        //
        // Do not grant coins or unlock characters here. The game receives the PurchasePending event, grants, and then
        // calls Confirm(token).
        //
        // Google Play can answer Ok with a Pending record (the user chose a slow payment method). Nothing is granted
        // then; the completed purchase arrives later through PurchasesUpdated. ONE store does not report Pending.
        void OnPurchaseResult(string productId, Sdk.PurchaseResult result)
        {
            Remember(result);
            _purchasingProductId = null;
            _owner.EndRequest();

            if (result.IsOk && result.Purchase != null)
            {
                Sdk.PurchaseData data = result.Purchase;
                switch (data.State)
                {
                    case Sdk.PurchaseState.Purchased:
                        _recoveredOnce = false;
                        Accept(data, isRestored: false);
                        return;
                    case Sdk.PurchaseState.Pending:
                        Log(LogLevel.Warn, $"Purchase {productId} is waiting for payment; it arrives through PurchasesUpdated once paid");
                        _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PAYMENT_PENDING",
                            "The payment has not completed yet. The item is granted once it does.", StoreErrorKind.Other));
                        return;
                    default:
                        Log(LogLevel.Err, $"Purchase {productId} came back {data.State}; nothing to grant");
                        _owner.EmitPurchaseFailed(productId, new StoreError(-1, "PURCHASE_" + data.State.ToString().ToUpperInvariant(),
                            $"The purchase came back {data.State}.", StoreErrorKind.Other));
                        return;
                }
            }

            bool quiet = result.Status == Sdk.PurchaseStatus.UserCanceled || result.Status == Sdk.PurchaseStatus.ItemAlreadyOwned;
            Log(quiet ? LogLevel.Warn : LogLevel.Err, $"Purchase failed {productId}: {Describe(result)}");
            LogHint(result);
            if (TryRecover(result, () => Purchase(productId), error => _owner.EmitPurchaseFailed(productId, error)))
            {
                return;
            }

            _owner.EmitPurchaseFailed(productId, ToError(result, result.Message, StoreErrorKind.Other));
        }

        // Purchases that finished outside a Purchase call. They are handled like restored ones: granted, then confirmed.
        void OnPurchasesUpdated(Sdk.PurchasesResult result)
        {
            Remember(result);
            if (!result.IsOk)
            {
                Log(LogLevel.Err, $"PurchasesUpdated: {Describe(result)}");
                LogHint(result);
                return;
            }

            Log(LogLevel.Ok, $"PurchasesUpdated · {result.Purchases.Count} purchases");
            foreach (Sdk.PurchaseData data in result.Purchases)
            {
                if (data.State == Sdk.PurchaseState.Purchased && !data.IsConfirmed)
                {
                    Accept(data, isRestored: true);
                }
                else
                {
                    Log(LogLevel.Info, $"PurchasesUpdated {LogId(data)} {data.State} confirmed={data.IsConfirmed}: nothing to grant");
                }
            }
        }

        void Accept(Sdk.PurchaseData data, bool isRestored)
        {
            _pending[data.PurchaseToken] = data;
            Track(data);
            WarnIfNotInCatalog(data);
            Log(LogLevel.Ok, $"Pending {LogId(data)} token={Short(data.PurchaseToken)} restored={isRestored}");
            _owner.EmitPurchasePending(new PurchaseResult(CatalogId(data), data.PurchaseToken, IsSubscription(data), isRestored));
        }

        // ================================================================================================
        // 5. Consume a consumable / acknowledge everything else
        // ================================================================================================
        //
        // The game calls Confirm(token) once it has finished granting. Which call confirms it is the game's decision,
        // and the product list says it: OneSdkProducts.IsConsumable -> Consume (the coin packs, buyable again), else
        // Acknowledge (subscriptions and the monthly product, which stay owned).
        // Before confirming, the same product cannot be bought again (ItemAlreadyOwned), and ONE store cancels and
        // refunds a payment that is not confirmed within 3 days. That is why step 7 re-checks pending purchases every
        // time the app starts.
        public void Confirm(string token)
        {
            if (token == null || !_pending.TryGetValue(token, out Sdk.PurchaseData data))
            {
                // The purchase was lost (domain reload, for example). A purchase fetch returns it again.
                Log(LogLevel.Err, $"Confirm skipped: unknown token {Short(token)}. Call Restore().");
                _owner.EmitPurchaseFailed(null, new StoreError(-1, "ORDER_NOT_FOUND",
                    "Could not find the order to confirm. Run a restore.", StoreErrorKind.Other));
                return;
            }

            bool consume = _products != null && _products.IsConsumable(data.ProductId);
            Log(LogLevel.Call, $"{(consume ? "Consume" : "Acknowledge")} token={Short(token)}");
            if (consume)
            {
                Api.Consume(data, result => OnConfirmed(data, result));
            }
            else
            {
                Api.Acknowledge(data, result => OnConfirmed(data, result));
            }
        }

        void OnConfirmed(Sdk.PurchaseData data, Sdk.PurchaseResult result)
        {
            Remember(result);
            string token = data.PurchaseToken;
            if (!result.IsOk)
            {
                Log(LogLevel.Err, $"Confirm failed token={Short(token)}: {Describe(result)}");
                LogHint(result);
                if (result.Status == Sdk.PurchaseStatus.ItemNotOwned)
                {
                    // Already consumed or refunded: it can never be confirmed, so stop offering it.
                    _pending.Remove(token);
                }

                _owner.EmitPurchaseFailed(CatalogId(data), ToError(result, result.Message, StoreErrorKind.Other));
                return;
            }

            _pending.Remove(token);
            // Only a fetch fills the subscription list, so without this an acknowledged subscription would leave the
            // pending list and appear nowhere (the screen reading "not owned") until the next fetch.
            if (IsSubscription(data))
            {
                _subscriptionData[CatalogId(data)] = data;
                _acknowledgedTokens.Add(token);
            }

            Log(LogLevel.Ok, $"Confirmed token={Short(token)}");
            _owner.EmitPurchaseConfirmed(token);
        }

        // ================================================================================================
        // 6. Subscription state  +  7. Check pending purchases  +  8. Restore
        // ================================================================================================
        //
        // ONE store has no dedicated subscription-state API. PurchaseData.IsAutoRenewing on the active subscriptions
        // returned by QueryPurchases is all there is.
        //   true  = will renew            -> "subscribed"
        //   false = cancellation booked, valid until the period ends -> "ending"
        //   not in list  = expired (or never owned). Expiry date, grace period and account hold are not exposed
        // Anything beyond that, the user sees for themselves in the subscription manager (step 9).
        //
        // QueryPurchases takes one type per call and returns only purchases not consumed: unconfirmed coin packs and
        // active subscriptions. A coin pack that was already consumed does not come back, so "restore" cannot hand out
        // past coin packs again. That is correct.
        //   IsConfirmed == false  = paid, never consumed or acknowledged. PurchasePending(IsRestored=true) lets the
        //                           game grant and confirm it
        //   IsConfirmed == true   = acknowledged subscriptions -- only visible here
        // There is no automatic restore on connect. The flow calls it once FetchProducts is done.
        public void FetchPurchases()
        {
            if (_connection != StoreConnection.Connected)
            {
                Log(LogLevel.Warn, "FetchPurchases skipped: not connected");
                return;
            }

            Log(LogLevel.Call, "FetchPurchases");
            _owner.BeginRequest();
            QueryPurchases(0, new List<Sdk.PurchaseData>());
        }

        void QueryPurchases(int typeIndex, List<Sdk.PurchaseData> found)
        {
            if (typeIndex >= QueriedTypes.Length)
            {
                OnPurchasesFetched(found);
                return;
            }

            Sdk.ProductType type = QueriedTypes[typeIndex];
            if (_products.Ids(type).Length == 0)
            {
                QueryPurchases(typeIndex + 1, found);
                return;
            }

            Api.QueryPurchases(type, result =>
            {
                Remember(result);
                if (result.IsOk)
                {
                    found.AddRange(result.Purchases);
                    QueryPurchases(typeIndex + 1, found);
                    return;
                }

                if (IsOptional(type))
                {
                    Log(LogLevel.Warn, $"FetchPurchases {type} failed, continuing without it: {Describe(result)}");
                    LogHint(result);
                    QueryPurchases(typeIndex + 1, found);
                    return;
                }

                OnPurchasesFetchFailed(type, result);
            });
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

            if (_details.Count == 0)
            {
                FetchProducts();
            }
            else
            {
                FetchPurchases();
            }
        }

        /// <summary>
        /// 8-1. The Restore button. Same gating as <see cref="Restore"/>, then the store-neutral RestorePurchases, which on
        /// iOS first syncs with the Apple App Store (it may show the Apple App Store sign-in sheet, so only a button calls it) and on
        /// ONE store and Google Play only queries. What comes back is handled exactly like step 7.
        /// </summary>
        public void RestorePurchases()
        {
            if (_connection != StoreConnection.Connected)
            {
                Connect();
                return;
            }

            if (_details.Count == 0)
            {
                FetchProducts();
                return;
            }

            Log(LogLevel.Call, "RestorePurchases");
            _owner.BeginRequest();
            Api.RestorePurchases(result =>
            {
                Remember(result);
                if (result.IsOk)
                {
                    OnPurchasesFetched(result.Purchases);
                    return;
                }

                _owner.EndRequest();
                if (result.Status == Sdk.PurchaseStatus.UserCanceled)
                {
                    // The user closed the Apple App Store sign-in sheet: nothing to report.
                    Log(LogLevel.Info, "RestorePurchases canceled by the user");
                    return;
                }

                Log(LogLevel.Err, $"RestorePurchases failed: {Describe(result)}");
                LogHint(result);
                if (TryRecover(result, RestorePurchases))
                {
                    return;
                }

                _owner.EmitPurchasesFetchFailed(ToError(result, result.Message, StoreErrorKind.Other));
            });
        }

        void OnPurchasesFetched(List<Sdk.PurchaseData> purchases)
        {
            _owner.EndRequest();
            _recoveredOnce = false;
            _subscriptionData.Clear();
            _acknowledgedTokens.Clear();
            _monthlyByToken.Clear();
            var subscriptions = new List<SubscriptionInfo>();
            int pendingConsumables = 0;
            int unconfirmed = 0;
            int confirmed = 0;

            var restored = new List<Sdk.PurchaseData>();
            foreach (Sdk.PurchaseData data in purchases)
            {
                if (data.State != Sdk.PurchaseState.Purchased)
                {
                    // A Google Play payment still pending: nothing to grant until it completes.
                    Log(LogLevel.Info, $"Purchase {LogId(data)} is {data.State}: not granted");
                    continue;
                }

                Track(data);
                WarnIfNotInCatalog(data);
                if (!data.IsConfirmed)
                {
                    unconfirmed++;
                    _pending[data.PurchaseToken] = data;
                    restored.Add(data);
                    if (!IsSubscription(data))
                    {
                        pendingConsumables++;
                    }
                }
                else
                {
                    confirmed++;
                }

                if (IsSubscription(data))
                {
                    _subscriptionData[CatalogId(data)] = data;
                    subscriptions.Add(new SubscriptionInfo(CatalogId(data), data.PurchaseToken, data.IsAutoRenewing));
                }
            }

            Log(unconfirmed > 0 ? LogLevel.Warn : LogLevel.Ok, $"Purchases: pending {unconfirmed}, confirmed {confirmed}, subscriptions {subscriptions.Count}");
            _owner.EmitPurchasesFetched(subscriptions, pendingConsumables);

            // Announce the subscription list first, then hand the unconfirmed purchases to the game one by one.
            // Coin packs are granted and then consumed; subscriptions that were never acknowledged follow.
            foreach (Sdk.PurchaseData data in restored)
            {
                Log(LogLevel.Warn, $"Restored pending {LogId(data)} token={Short(data.PurchaseToken)}");
                _owner.EmitPurchasePending(new PurchaseResult(CatalogId(data), data.PurchaseToken, IsSubscription(data), isRestored: true));
            }
        }

        void OnPurchasesFetchFailed(Sdk.ProductType type, Sdk.PurchasesResult result)
        {
            _owner.EndRequest();
            Log(LogLevel.Err, $"FetchPurchases {type} failed: {Describe(result)}");
            LogHint(result);
            if (TryRecover(result, FetchPurchases))
            {
                return;
            }

            _owner.EmitPurchasesFetchFailed(ToError(result, result.Message, StoreErrorKind.Other));
        }

        // ================================================================================================
        // 9. Open the subscription manager
        // ================================================================================================
        //
        // Cancelling, resuming and changing the payment method are left to the store's subscription manager rather
        // than done in the app. There is no result callback, so the game calls Restore() to re-read the state when the
        // user comes back. Pass nothing for the list, or a PurchaseData for that subscription. The stores want the whole
        // signed PurchaseData, not just the token, so the one kept from the last fetch is sent. A product with none (not
        // subscribed, or not fetched yet) opens the list instead. It is one store-neutral call, not a store extension:
        // the SDK opens the manager of the store in the build.
        public void OpenSubscriptionManagement(string productId)
        {
            Sdk.PurchaseData data = null;
            if (productId != null)
            {
                _subscriptionData.TryGetValue(productId, out data);
            }

            Log(LogLevel.Call, data != null
                ? $"LaunchManageSubscription {_ids.Describe(productId)} token={Short(data.PurchaseToken)}"
                : "LaunchManageSubscription (list)");
            Api.LaunchManageSubscription(data);
        }

        // ================================================================================================
        // 10. Monthly product (ONE store's legacy auto type): cancel or resume the automatic payment
        // ================================================================================================
        //
        // A product listed as Monthly in OneSdkProducts is queried and bought as ProductType.Auto, and confirmed with
        // Acknowledge like a subscription. Only this change is ONE store's own call: ManageRecurringProduct takes the
        // monthly purchase's whole PurchaseData (kept by token from the last fetch or purchase), and the new state shows
        // only as PurchaseData.IsAutoRenewing in the next QueryPurchases. Google Play has no monthly product.
        public void SetMonthlyRecurring(string token, bool recurring)
        {
#if !ONESDK_STORE_GOOGLEPLAY
            Sdk.RecurringAction action = recurring ? Sdk.RecurringAction.Reactivate : Sdk.RecurringAction.Cancel;
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "ManageRecurringProduct skipped: no ONE store extensions on this platform");
                _owner.EmitMonthlyRecurringChanged(false);
                return;
            }

            if (token == null || !_monthlyByToken.TryGetValue(token, out Sdk.PurchaseData data))
            {
                Log(LogLevel.Err, $"ManageRecurringProduct skipped: no monthly purchase with token {Short(token)}. Call Restore().");
                _owner.EmitMonthlyRecurringChanged(false);
                return;
            }

            Log(LogLevel.Call, $"ManageRecurringProduct {Short(token)} {action}");
            _owner.BeginRequest();
            _oneStore.ManageRecurringProduct(data, action, result =>
            {
                _owner.EndRequest();
                Remember(result);
                Log(result.IsOk ? LogLevel.Ok : LogLevel.Err, $"ManageRecurringProduct {action}: {result.Status}{(result.IsOk ? string.Empty : $" {result.ErrorCode} {result.Message}")}");
                LogHint(result);
                _owner.EmitMonthlyRecurringChanged(result.IsOk);
            });
#else
            Log(LogLevel.Err, $"ManageRecurringProduct skipped: monthly products are ONE store only, and this is a Google Play build (token {Short(token)}, recurring={recurring})");
            _owner.EmitMonthlyRecurringChanged(false);
#endif
        }

        // ================================================================================================
        // 11. Debug screen actions: one store call each, outside the game's own flow
        // ================================================================================================
        public void Connect()
        {
            if (_products == null)
            {
                Log(LogLevel.Err, "Connect skipped: the product list asset is missing");
                return;
            }

            if (_connection == StoreConnection.Connecting || _connection == StoreConnection.Connected)
            {
                Log(LogLevel.Warn, $"Connect skipped: already {_connection}");
                return;
            }

            ConnectNow();
        }

        // Disconnect releases the store connection; calls waiting for the store end with ServiceUnavailable. ONE SDK
        // would reconnect on the next call by itself, but this flow refuses store calls until Connect() again, so the
        // debug screen shows a clear disconnected state.
        public void Disconnect()
        {
            Log(LogLevel.Call, "Disconnect");
            Api.Disconnect();
            SetConnection(StoreConnection.Idle);
            Log(LogLevel.Ok, "Disconnect · disconnected; Connect to use the store again");
        }

        public void SignIn()
        {
#if !ONESDK_STORE_GOOGLEPLAY
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "LaunchSignInFlow skipped: no ONE store extensions on this platform");
                return;
            }

            Log(LogLevel.Call, "LaunchSignInFlow");
            _oneStore.LaunchSignInFlow(r => Log(r.IsOk ? LogLevel.Ok : LogLevel.Err, $"LaunchSignInFlow · {r}"));
#else
            Log(LogLevel.Warn, "LaunchSignInFlow skipped: the ONE store sign-in does not exist in a Google Play build");
#endif
        }

        public void LaunchUpdate()
        {
#if !ONESDK_STORE_GOOGLEPLAY
            if (_oneStore == null)
            {
                Log(LogLevel.Err, "LaunchUpdateOrInstallFlow skipped: no ONE store extensions on this platform");
                return;
            }

            Log(LogLevel.Call, "LaunchUpdateOrInstallFlow");
            _oneStore.LaunchUpdateOrInstallFlow(r => Log(r.IsOk ? LogLevel.Ok : LogLevel.Err, $"LaunchUpdateOrInstallFlow · {r}"));
#else
            Log(LogLevel.Warn, "LaunchUpdateOrInstallFlow skipped: the ONE store app update does not exist in a Google Play build");
#endif
        }

        public void LogStoreInfo()
        {
#if !ONESDK_STORE_GOOGLEPLAY
            string store = $"ONE store {(string.IsNullOrEmpty(_storeCode) ? "(code not fetched yet)" : _storeCode)}"
                           + $" · installed from {_oneStore?.StoreType().ToString() ?? "-"}";
#else
            string store = "Google Play build";
#endif
            Log(LogLevel.Info, $"store {store} · {Application.identifier} {Application.version} · {(Debug.isDebugBuild ? "development" : "release")} build");
        }

        public void ClearLog()
        {
            _log.Clear();
            Log(LogLevel.Info, "log cleared");
        }

        /// <summary>
        /// Unconfirmed purchases and active subscriptions, one record per purchase token, for the debug screen.
        /// </summary>
        List<PurchaseRecord> Records()
        {
            var records = new List<PurchaseRecord>();
            var seen = new HashSet<string>();
            foreach (Sdk.PurchaseData data in _pending.Values)
            {
                if (seen.Add(data.PurchaseToken))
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

        PurchaseRecord Record(Sdk.PurchaseData data, bool pending, bool acknowledged) => new PurchaseRecord
        {
            ProductId = CatalogId(data),
            Token = data.PurchaseToken,
            OrderId = data.OrderId,
            PurchaseTime = data.PurchaseTime > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(data.PurchaseTime).LocalDateTime : (DateTime?)null,
            Acknowledged = acknowledged,
            Quantity = data.Quantity,
            IsPending = pending,
            IsSubscription = IsSubscription(data),
            Recurring = data.IsAutoRenewing,
        };

        // ================================================================================================
        // +. Sign-in / install-update recovery (ONE store only)
        // ================================================================================================
        //
        // A store action (PurchaseStatus.StoreActionRequired) names what the user must do in the ONE store app:
        //   code 10       not signed in                -> LaunchSignInFlow
        //   other codes   app missing or outdated (11) -> LaunchUpdateOrInstallFlow
        // Both answer a OneStoreResult (OneStoreExtensions, shared with the license checker). On success the failed
        // request is retried exactly once; on failure the screen's result goes out as PurchaseFailed for a purchase and
        // as PurchasesFetchFailed for anything else. One recovery is allowed until a request succeeds again (connect,
        // fetch or purchase), so a loop cannot form while the store keeps asking, yet a session that expires hours later
        // in a long-running game is recovered again. Capping it per app run instead left such a game with nothing but
        // the notice.
        //
        // A sign-in that succeeds does not prove the store agrees. When the login token has expired, the ONE store
        // service can answer the sign-in flow with success and no screen while purchases still ask for a sign-in. The
        // retry then fails, recovery is spent, and the only way out is for the user to sign in again in the ONE store
        // app, which is what the NeedLogin notice asks for.
        //
        // With Auto Login / Update on (OneSdkSettings, on in this sample), ONE SDK has already shown the
        // screen and retried once before the result gets here, so a StoreActionRequired that still arrives means the
        // user closed the screen or the retry asked again. The flow then reports it instead of showing the screen twice.
        //
        // Google Play never answers StoreActionRequired, so a Google Play build has nothing to recover.
        bool TryRecover(Sdk.ResultBase result, Action retry, Action<StoreError> fail = null)
        {
#if !ONESDK_STORE_GOOGLEPLAY
            fail = fail ?? _owner.EmitPurchasesFetchFailed;
            if (result == null || _recoveredOnce || _sdkRecovers || _oneStore == null || result.Status != Sdk.PurchaseStatus.StoreActionRequired)
            {
                return false;
            }

            _recoveredOnce = true;
            bool signIn = result.StoreCode == NeedLoginCode;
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
#else
            return false;
#endif
        }

        // ------------------------------------------------------------------------------------------------
        // State snapshot (debug screen)
        // ------------------------------------------------------------------------------------------------
        public StorefrontStatus Snapshot()
        {
            Sdk.ResultBase last = _lastResult;
            return new StorefrontStatus
            {
                Connection = _connection,
                StoreCode = _storeCode ?? string.Empty,
                LastResultCode = last != null && last.StoreCode != Sdk.ResultBase.NoStoreCode ? last.StoreCode : 0,
                LastResultCodeName = last != null ? last.ErrorCode ?? last.Status.ToString() : string.Empty,
                LastResultMessage = last?.Message ?? string.Empty,
                LastResultHint = last?.Hint ?? string.Empty,
                PendingTokens = new List<string>(_pending.Keys),
                Purchases = Records(),
                Log = new List<LogEntry>(_log),
            };
        }

        // ------------------------------------------------------------------------------------------------
        // Conversion helpers
        // ------------------------------------------------------------------------------------------------

        // The latest result of any ONE SDK call, for the debug screen's header.
        void Remember(Sdk.ResultBase result)
        {
            if (result != null)
            {
                _lastResult = result;
            }
        }

        /// <summary>
        /// Writes ONE SDK's explanation of the failed result beside the failure line: what the store code usually means
        /// and what to check. It is logged where the failure is, not where the error is built, because a failure the
        /// sample recovers from by itself (sign-in, update) never reaches <see cref="ToError"/>.
        /// </summary>
        void LogHint(Sdk.ResultBase result)
        {
            if (result != null && !result.IsOk && !string.IsNullOrEmpty(result.Hint))
            {
                Log(LogLevel.Warn, $"Hint: {result.Hint}");
            }
        }

        static StoreError ToError(Sdk.ResultBase result, string fallbackMessage, StoreErrorKind fallbackKind)
        {
            if (result == null || result.IsOk)
            {
                return new StoreError(-1, "NO_ONESTORE_CODE", fallbackMessage, fallbackKind);
            }

            // CodeName is the error code users quote to support ("ONESTORE-12"); Code is the store's code, -1 when ONE
            // SDK answered without asking the store.
            return new StoreError(result.StoreCode, result.ErrorCode ?? result.Status.ToString(), result.Message, KindOf(result), result.Hint);
        }

        static StoreErrorKind KindOf(Sdk.ResultBase result)
        {
            switch (result.Status)
            {
                case Sdk.PurchaseStatus.UserCanceled: return StoreErrorKind.Canceled;
                case Sdk.PurchaseStatus.StoreActionRequired: return result.StoreCode == NeedLoginCode ? StoreErrorKind.NeedLogin : StoreErrorKind.NeedUpdate;
                case Sdk.PurchaseStatus.ServiceUnavailable: return StoreErrorKind.Network;
                case Sdk.PurchaseStatus.ItemAlreadyOwned: return StoreErrorKind.AlreadyOwned;
                case Sdk.PurchaseStatus.SignatureInvalid: return StoreErrorKind.Security;
                case Sdk.PurchaseStatus.ItemUnavailable: return StoreErrorKind.ProductUnavailable;
                case Sdk.PurchaseStatus.PurchaseInProgress: return StoreErrorKind.Busy;
                default: return StoreErrorKind.Other;
            }
        }

        static string Describe(Sdk.ResultBase result)
            => $"{result.Status}" + (result.ErrorCode != null ? $" {result.ErrorCode}" : string.Empty) + (result.Message != null ? $" / {result.Message}" : string.Empty);

        // The catalog id of a purchase, which is what the game knows the product by.
        string CatalogId(Sdk.PurchaseData data) => _ids.ToCatalog(data.ProductId);

        // A purchase for log lines: its catalog id, and the store's id when that differs.
        string LogId(Sdk.PurchaseData data) => _ids.Describe(CatalogId(data));

        // A product removed from the catalog can still have a paid purchase. It goes to the game under the store's id
        // rather than being dropped, so it is still granted and confirmed; the warning says why the id looks unfamiliar.
        void WarnIfNotInCatalog(Sdk.PurchaseData data)
        {
            if (!_ids.Knows(data.ProductId))
            {
                Log(LogLevel.Warn, $"{data.ProductId} is not in the Product Catalog; passed to the game under the store's id");
            }
        }

        // Subscriptions and the monthly product stay owned and are acknowledged; one-time products are not subscriptions.
        static bool IsSubscription(Sdk.PurchaseData data) => data.ProductType != Sdk.ProductType.Inapp;

        // Keeps the monthly product's record by token, for ManageRecurringProduct.
        void Track(Sdk.PurchaseData data)
        {
            if (IsMonthly(_products?.Find(data.ProductId)))
            {
                _monthlyByToken[data.PurchaseToken] = data;
            }
        }

        // Only the monthly product may be missing for this app; every other type has to answer.
        static bool IsOptional(Sdk.ProductType type)
        {
#pragma warning disable 618
            return type == Sdk.ProductType.Auto;
#pragma warning restore 618
        }

        // A product marked Monthly in the Product Catalog is ONE store's legacy monthly product in a ONE store build
        // (ProductType.Auto); a Google Play build queries it as a subscription.
        static bool IsMonthly(Sdk.OneSdkProduct product)
        {
#pragma warning disable 618
            return product != null && product.Type == Sdk.ProductType.Auto;
#pragma warning restore 618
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
