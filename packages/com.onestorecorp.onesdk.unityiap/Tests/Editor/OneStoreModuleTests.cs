using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>The Unity IAP custom store on a fake ONE SDK purchase API: event mapping, types and recovery.</summary>
    public class OneStoreModuleTests
    {
        class ConnectSpy : IStoreConnectCallback
        {
            public bool Succeeded;
            public StoreConnectionFailureDescription Failure;
            public void OnStoreConnectionSucceeded() => Succeeded = true;
            public void OnStoreConnectionFailed(StoreConnectionFailureDescription failureDescription) => Failure = failureDescription;
        }

        class ProductsSpy : IStoreProductsCallback
        {
            public IReadOnlyList<ProductDescription> Products;
            public ProductFetchFailureDescription Failure;
            public void OnProductsFetched(IReadOnlyList<ProductDescription> products) => Products = products;
            public void OnProductsFetchFailed(ProductFetchFailureDescription failureDescription) => Failure = failureDescription;
        }

        class PurchasesSpy : IStorePurchaseFetchCallback
        {
            public IReadOnlyList<Order> Orders;
            public PurchasesFetchFailureDescription Failure;
            public void OnAllPurchasesRetrieved(IReadOnlyList<Order> orders) => Orders = orders;
            public void OnPurchasesRetrievalFailed(PurchasesFetchFailureDescription failureReason) => Failure = failureReason;
        }

        class PurchaseSpy : IStorePurchaseCallback
        {
            public readonly List<PendingOrder> Succeeded = new List<PendingOrder>();
            public readonly List<FailedOrder> Failed = new List<FailedOrder>();
            public readonly List<DeferredOrder> Deferred = new List<DeferredOrder>();
            public void OnPurchaseSucceeded(PendingOrder order) => Succeeded.Add(order);
            public void OnPurchaseFailed(FailedOrder failedOrder) => Failed.Add(failedOrder);
            public void OnPurchaseDeferred(DeferredOrder deferredOrder) => Deferred.Add(deferredOrder);
        }

        class ConfirmSpy : IStorePurchaseConfirmCallback
        {
            public readonly List<string> Succeeded = new List<string>();
            public readonly List<FailedOrder> Failed = new List<FailedOrder>();
            public void OnConfirmOrderSucceeded(string orderId) => Succeeded.Add(orderId);
            public void OnConfirmOrderFailed(FailedOrder failedOrder) => Failed.Add(failedOrder);
        }

        /// <summary>Unity's Product constructor is internal; reflection lets the Cart-based purchase flow be tested.</summary>
        static Product NewProduct(string id, ProductType type) => NewProduct(new ProductDefinition(id, type));

        static Product NewProduct(ProductDefinition definition)
        {
            var ctor = typeof(Product).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null,
                new[] { typeof(ProductDefinition), typeof(ProductMetadata), typeof(bool) }, null);
            if (ctor == null)
            {
                Assert.Ignore("Unity IAP changed the internal Product constructor.");
            }

            return (Product)ctor.Invoke(new object[] { definition, new ProductMetadata(), true });
        }

        static Cart CartOf(string id, ProductType type) => new Cart(new CartItem(NewProduct(id, type)));

        /// <summary>Puts a product in the store's product cache, as Unity does after FetchProducts; the cache is internal to Unity IAP.</summary>
        static void CacheProduct(OneStoreModule store, Product product)
        {
            var cache = typeof(Store).GetField("ProductCache", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(store);
            var add = cache?.GetType().GetMethod("Add", new[] { typeof(Product) });
            if (add == null)
            {
                Assert.Ignore("Unity IAP changed the internal product cache.");
            }

            add.Invoke(cache, new object[] { product });
        }

        FakeNativePurchase _native;
        OneStoreModule _store;
        PurchaseSpy _purchases;

        [SetUp]
        public void SetUp()
        {
            MainThreadDispatcher.Drain();
            _native = new FakeNativePurchase();
            _store = NewStore(autoRecovery: false);
        }

        OneStoreModule NewStore(bool autoRecovery, string[] monthlyProductIds = null)
        {
            var purchase = new OneSdkPurchase(_native);
            purchase.Configure("LICENSE");
            var store = new OneStoreModule(purchase, purchase.OneStoreExtensions, autoRecovery, monthlyProductIds);
            _purchases = new PurchaseSpy();
            store.SetPurchaseCallback(_purchases);
            return store;
        }

        void Connect(OneStoreModule store = null)
        {
            store = store ?? _store;
            store.SetStoreConnectionCallback(new ConnectSpy());
            store.Connect();
            _native.Answer("connect", FakeNativePurchase.Ok());
        }

        // ---------------------------------------------------------------- connection

        [Test]
        public void WithoutThePurchaseApiEveryCallReportsTheReasonAndTheStoreIsUnavailable()
        {
            const string reason = "ONE store In-App Purchasing is only available on Android.";
            var store = new OneStoreModule(null, null, false);
            var connect = new ConnectSpy();
            var products = new ProductsSpy();
            store.SetStoreConnectionCallback(connect);
            store.SetProductsCallback(products);

            store.Connect();
            store.FetchProducts(new[] { new ProductDefinition("p500", ProductType.Consumable) });

            Assert.AreEqual(ConnectionState.Unavailable, store.ConnectionState);
            Assert.AreEqual(reason, connect.Failure.message);
            Assert.IsFalse(connect.Failure.isRetryable);
            Assert.AreEqual(reason, products.Failure.message);
            Assert.AreEqual(Sdk.Purchase.StoreType.Unknown, store.GetStoreType());

            Sdk.Purchase.OneStoreResult signIn = null;
            store.LaunchSignInFlow(r => signIn = r);
            Assert.IsNull(signIn, "not inside the call");
            MainThreadDispatcher.Drain();
            Assert.AreEqual(Sdk.Purchase.OneStoreStatus.ServiceUnavailable, signIn.Status);
            Assert.AreEqual(reason, signIn.Message);
        }

        [Test]
        public void ASuccessfulConnectionIsReportedAndFetchesTheStoreCode()
        {
            var spy = new ConnectSpy();
            _store.SetStoreConnectionCallback(spy);

            _store.Connect();
            Assert.AreEqual(ConnectionState.Connecting, _store.ConnectionState);

            _native.Answer("connect", FakeNativePurchase.Ok());
            Assert.IsTrue(spy.Succeeded);
            Assert.AreEqual(ConnectionState.Connected, _store.ConnectionState);
            Assert.AreEqual("MKT_ONE", _store.StoreCode);
            Assert.AreEqual(Sdk.Purchase.StoreType.OneStore, _store.GetStoreType());
        }

        [TestCase(PurchaseStatus.ServiceUnavailable, true, ConnectionState.Disconnected)]
        [TestCase(PurchaseStatus.StoreActionRequired, false, ConnectionState.Disconnected)]
        [TestCase(PurchaseStatus.ModuleNotInstalled, false, ConnectionState.Unavailable)]
        public void AFailedConnectionKeepsTheDiagnosticsAndIsRetryableOnlyWhenTransient(PurchaseStatus status, bool retryable, ConnectionState state)
        {
            var spy = new ConnectSpy();
            _store.SetStoreConnectionCallback(spy);
            _store.Connect();

            _native.Answer("connect", FakeNativePurchase.Fail(status, 1010));

            Assert.AreEqual(retryable, spy.Failure.isRetryable);
            StringAssert.Contains(status.ToString(), spy.Failure.message);
            StringAssert.Contains("ONESTORE-1010", spy.Failure.message);
            Assert.AreEqual(state, _store.ConnectionState);
            Assert.AreEqual(status, _store.LastResult.Status);
        }

        [Test]
        public void AConnectionWithoutThePurchaseModuleSaysHowToSwitchItOn()
        {
            _store.SetStoreConnectionCallback(new ConnectSpy());
            _store.Connect();

            LogAssert.Expect(LogType.Warning, "ONE SDK: ONE SDK's purchase module is not in this build. Switch on In-App Purchasing in Project Settings > ONE store.");
            _native.Answer("connect", FakeNativePurchase.Fail(PurchaseStatus.ModuleNotInstalled, 1010));
        }

        [Test]
        public void EndConnectionDisconnectsAndAPurchaseItCutOffFailsAsNotConnected()
        {
            Connect();
            _store.Purchase(CartOf("p500", ProductType.Consumable));

            _store.EndConnection();
            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.ServiceUnavailable));

            CollectionAssert.Contains(_native.Calls, "disconnect");
            Assert.AreEqual(ConnectionState.Disconnected, _store.ConnectionState);
            Assert.AreEqual(PurchaseFailureReason.StoreNotConnected, _purchases.Failed[0].FailureReason);
        }

        [Test]
        public void AnExtensionPurchaseBeforeConnectingOrAfterEndConnectionFailsAsNotConnected()
        {
            _store.Purchase(CartOf("p500", ProductType.Consumable), new OneStorePurchaseOptions { DeveloperPayload = "order-1" });

            Connect();
            _store.EndConnection();
            _store.PurchaseProduct(NewProduct("p500", ProductType.Consumable), null);

            Assert.AreEqual(2, _purchases.Failed.Count);
            Assert.AreEqual(PurchaseFailureReason.StoreNotConnected, _purchases.Failed[0].FailureReason);
            Assert.AreEqual(PurchaseFailureReason.StoreNotConnected, _purchases.Failed[1].FailureReason);
            CollectionAssert.DoesNotContain(_native.Calls, "purchase p500");
        }

        [Test]
        public void ASubscriptionUpdateAfterEndConnectionFailsAsNotConnected()
        {
            Connect();
            _store.SetPurchaseFetchCallback(new PurchasesSpy());
            _store.FetchPurchases();
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult { Purchases = { FakeNativePurchase.Bought("sub1", "old", Sdk.Purchase.ProductType.Subs, true) } });

            _store.EndConnection();
            _store.UpdateSubscription(NewProduct("sub2", ProductType.Subscription), "old", ReplacementMode.ChargeProratedPrice);

            Assert.AreEqual(PurchaseFailureReason.StoreNotConnected, _purchases.Failed[0].FailureReason);
            CollectionAssert.DoesNotContain(_native.Calls, "purchase sub2");
        }

        // ---------------------------------------------------------------- products and purchases

        [Test]
        public void FetchProductsQueriesPerTypeAndMergesIntoDescriptions()
        {
            Connect();
            var spy = new ProductsSpy();
            _store.SetProductsCallback(spy);

            _store.FetchProducts(new[]
            {
                new ProductDefinition("p500", ProductType.Consumable),
                new ProductDefinition("nc1", ProductType.NonConsumable),
                new ProductDefinition("sub1", ProductType.Subscription),
            });

            CollectionAssert.Contains(_native.Calls, "queryProductDetails Inapp p500,nc1");
            CollectionAssert.Contains(_native.Calls, "queryProductDetails Subs sub1");

            _native.AnswerProducts(Sdk.Purchase.ProductType.Inapp, new ProductDetailsResult
            {
                ProductDetails =
                {
                    new Sdk.Purchase.ProductDetails { ProductId = "p500", Title = "T p500", FormattedPrice = "₩1,000", PriceMicros = 1_000_000_000, CurrencyCode = "KRW" },
                    new Sdk.Purchase.ProductDetails { ProductId = "nc1" },
                },
            });
            Assert.IsNull(spy.Products, "no callback until both types have responded");

            _native.AnswerProducts(Sdk.Purchase.ProductType.Subs, new ProductDetailsResult
            {
                ProductDetails = { new Sdk.Purchase.ProductDetails { ProductId = "sub1", Type = Sdk.Purchase.ProductType.Subs, PriceMicros = 5_500_000_000 } },
            });

            Assert.AreEqual(3, spy.Products.Count);
            var p500 = spy.Products[0];
            Assert.AreEqual("p500", p500.storeSpecificId);
            Assert.AreEqual(ProductType.Consumable, p500.type);
            Assert.AreEqual("KRW", p500.metadata.isoCurrencyCode);
            Assert.AreEqual(1000m, p500.metadata.localizedPrice);
            Assert.AreEqual("₩1,000", p500.metadata.localizedPriceString);
            Assert.AreEqual("T p500", p500.metadata.localizedTitle);
            Assert.AreEqual(5500m, spy.Products[2].metadata.localizedPrice);
            Assert.AreEqual("T p500", _store.GetProductDetail("p500").Title);
        }

        [Test]
        public void FetchProductsReportsTheWholeFetchAsFailedWhenOneTypeFails()
        {
            Connect();
            var spy = new ProductsSpy();
            _store.SetProductsCallback(spy);
            _store.FetchProducts(new[] { new ProductDefinition("p500", ProductType.Consumable), new ProductDefinition("sub1", ProductType.Subscription) });

            _native.AnswerProducts(Sdk.Purchase.ProductType.Inapp, new ProductDetailsResult());
            _native.AnswerProducts(Sdk.Purchase.ProductType.Subs, new ProductDetailsResult { Status = PurchaseStatus.ServiceUnavailable });

            Assert.IsNull(spy.Products);
            Assert.AreEqual(ProductFetchFailureReason.ProviderUnavailable, spy.Failure.reason);
            Assert.IsTrue(spy.Failure.isRetryable);
        }

        [Test]
        public void FetchPurchasesQueriesBothTypesAndASignInFailureMeansNotAuthenticated()
        {
            Connect();
            var spy = new PurchasesSpy();
            _store.SetPurchaseFetchCallback(spy);

            _store.FetchPurchases();
            CollectionAssert.Contains(_native.Calls, "queryPurchases Inapp");
            CollectionAssert.Contains(_native.Calls, "queryPurchases Subs");

            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult());

            Assert.AreEqual(PurchasesFetchFailureReason.UserNotAuthenticated, spy.Failure.FailureReason);
        }

        [Test]
        public void APendingPaymentFoundByFetchPurchasesIsDeferred()
        {
            Connect();
            CacheProduct(_store, NewProduct("sub1", ProductType.Subscription));
            var spy = new PurchasesSpy();
            _store.SetPurchaseFetchCallback(spy);
            _store.FetchPurchases();

            var pending = FakeNativePurchase.Bought("sub1", "t-pending", Sdk.Purchase.ProductType.Subs);
            pending.State = PurchaseState.Pending;
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult { Purchases = { pending } });

            Assert.AreEqual(1, spy.Orders.Count);
            Assert.IsInstanceOf<DeferredOrder>(spy.Orders[0]);
            Assert.AreEqual("t-pending", spy.Orders[0].Info.TransactionID);
        }

#pragma warning disable 618 // Auto is obsolete for new products; the store still sells the ones that exist.
        static readonly Sdk.Purchase.ProductType Auto = Sdk.Purchase.ProductType.Auto;
#pragma warning restore 618

        [Test]
        public void WithoutAMonthlyProductTheAutoTypeIsNeverQueried()
        {
            Connect();
            _store.SetPurchaseFetchCallback(new PurchasesSpy());
            _store.FetchPurchases();

            CollectionAssert.DoesNotContain(_native.Calls, "queryPurchases Auto");
        }

        [Test]
        public void AMonthlyProductIsQueriedBoughtAndRestoredAsAuto()
        {
            var store = NewStore(autoRecovery: false, monthlyProductIds: new[] { "a500" });
            Connect(store);
            var products = new ProductsSpy();
            store.SetProductsCallback(products);

            store.FetchProducts(new[] { new ProductDefinition("a500", ProductType.Subscription), new ProductDefinition("sub1", ProductType.Subscription) });
            CollectionAssert.Contains(_native.Calls, "queryProductDetails Auto a500");
            CollectionAssert.Contains(_native.Calls, "queryProductDetails Subs sub1");
            _native.AnswerProducts(Auto, new ProductDetailsResult { ProductDetails = { new Sdk.Purchase.ProductDetails { ProductId = "a500", Type = Auto } } });
            _native.AnswerProducts(Sdk.Purchase.ProductType.Subs, new ProductDetailsResult { ProductDetails = { new Sdk.Purchase.ProductDetails { ProductId = "sub1", Type = Sdk.Purchase.ProductType.Subs } } });
            Assert.AreEqual(2, products.Products.Count);
            Assert.AreEqual(ProductType.Subscription, products.Products[0].type, "Unity sees a monthly product as a subscription");

            store.Purchase(CartOf("a500", ProductType.Subscription));
            Assert.AreEqual(Auto, _native.LastParams.ProductDetails.Type);
            _native.Answer("purchase a500", FakeNativePurchase.Ok(FakeNativePurchase.Bought("a500", "t-a500", Auto)));
            Assert.AreEqual(1, _purchases.Succeeded.Count);

            var purchases = new PurchasesSpy();
            store.SetPurchaseFetchCallback(purchases);
            store.FetchPurchases();
            CollectionAssert.Contains(_native.Calls, "queryPurchases Auto");
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult());
            Assert.IsNull(purchases.Orders, "no callback until all three types have responded");
            _native.AnswerPurchases(Auto, new PurchasesResult { Purchases = { FakeNativePurchase.Bought("a500", "t-a500", Auto) } });
            Assert.IsNotNull(purchases.Orders);
            Assert.AreEqual(Auto, store.GetPurchaseData("t-a500").ProductType);
        }

        [Test]
        public void AMonthlyProductWithItsOwnOneStoreIdIsQueriedAndBoughtAsAutoUnderThatId()
        {
            // ONE store Overrides saves the ONE store Product ID in the monthly list, and Unity IAP hands it over as storeSpecificId.
            var store = NewStore(autoRecovery: false, monthlyProductIds: new[] { "a500" });
            Connect(store);
            store.SetProductsCallback(new ProductsSpy());
            var monthly = new ProductDefinition("monthly_pass", "a500", ProductType.Subscription);

            store.FetchProducts(new[] { monthly });
            CollectionAssert.Contains(_native.Calls, "queryProductDetails Auto a500");
            _native.AnswerProducts(Auto, new ProductDetailsResult { ProductDetails = { new Sdk.Purchase.ProductDetails { ProductId = "a500", Type = Auto } } });

            store.Purchase(new Cart(new CartItem(NewProduct(monthly))));
            Assert.AreEqual(Auto, _native.LastParams.ProductDetails.Type);
            Assert.AreEqual("a500", _native.LastParams.ProductDetails.ProductId);
        }

        [Test]
        public void ManageRecurringProductNeedsAKnownTokenAndForwardsTheResult()
        {
            var store = NewStore(autoRecovery: false, monthlyProductIds: new[] { "a500" });
            Connect(store);
            ResultBase result = null;

            store.ManageRecurringProduct("unknown", RecurringAction.Cancel, r => result = r);
            Assert.IsNull(result, "answered next frame, never inside the call");
            MainThreadDispatcher.Drain();
            Assert.AreEqual(PurchaseStatus.DeveloperError, result.Status);
            CollectionAssert.DoesNotContain(_native.Calls, "manageRecurringProduct unknown Cancel");

            store.SetPurchaseFetchCallback(new PurchasesSpy());
            store.FetchPurchases();
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult());
            _native.AnswerPurchases(Auto, new PurchasesResult { Purchases = { FakeNativePurchase.Bought("a500", "t-a500", Auto) } });

            result = null;
            store.ManageRecurringProduct("t-a500", RecurringAction.Cancel, r => result = r);
            CollectionAssert.Contains(_native.Calls, "manageRecurringProduct t-a500 Cancel");
            _native.Answer("manageRecurringProduct t-a500", FakeNativePurchase.Ok());
            Assert.IsTrue(result.IsOk);
            Assert.AreSame(result, store.LastResult);

            var unavailable = new OneStoreModule(null, null, false);
            unavailable.ManageRecurringProduct("t-a500", RecurringAction.Reactivate, r => result = r);
            MainThreadDispatcher.Drain();
            Assert.AreEqual(PurchaseStatus.FeatureNotSupported, result.Status);
        }

        [Test]
        public void APaidPurchaseBecomesAPendingOrderWithTheLegacyReceipt()
        {
            Connect();
            _store.PurchaseProduct(NewProduct("p500", ProductType.Consumable), new OneStorePurchaseOptions { DeveloperPayload = "order-7" });

            Assert.AreEqual("order-7", _native.LastParams.OneStoreOptions.DeveloperPayload);
            Assert.AreEqual(1, _native.LastParams.Quantity);
            Assert.AreEqual(Sdk.Purchase.ProductType.Inapp, _native.LastParams.ProductDetails.Type);
            _native.Answer("purchase p500", FakeNativePurchase.Ok(FakeNativePurchase.Bought("p500", "t1")));

            Assert.AreEqual(1, _purchases.Succeeded.Count);
            var info = (OneStoreOrderInfo)_purchases.Succeeded[0].Info;
            Assert.AreEqual("t1", info.TransactionID);
            StringAssert.Contains("\\\"signature\\\":\\\"sig-p500\\\"", info.Receipt);
            Assert.AreEqual("t1", _store.GetPurchaseData("t1").PurchaseToken);
        }

        [Test]
        public void OptionsTravelWithTheCallAndTheCartSetsTheQuantity()
        {
            Connect();
            var options = new OneStorePurchaseOptions { DeveloperPayload = "order-8", GameUserId = "user-1" };
            _store.Purchase(new Cart(new CartItem(NewProduct("p500", ProductType.Consumable), 3)), options);

            Assert.AreEqual(3, _native.LastParams.Quantity, "the cart is the only place a quantity comes from");
            Assert.AreEqual("order-8", _native.LastParams.OneStoreOptions.DeveloperPayload);
            Assert.AreEqual("user-1", _native.LastParams.OneStoreOptions.GameUserId);
            Assert.IsTrue(_native.LastParams.OneStoreOptions.IsPromotionApplicable);
            Assert.AreNotSame(options, _native.LastParams.OneStoreOptions, "the caller's object is copied, not kept");
            Assert.IsNull(options.ProductName, "and not changed");
            _native.Answer("purchase p500", FakeNativePurchase.Ok(FakeNativePurchase.Bought("p500", "t8")));

            // The next purchase carries nothing: options apply to one call only.
            _store.Purchase(CartOf("p500", ProductType.Consumable));
            Assert.IsNull(_native.LastParams.OneStoreOptions.DeveloperPayload);
            Assert.IsNull(_native.LastParams.OneStoreOptions.GameUserId);
            Assert.AreEqual(1, _native.LastParams.Quantity);
        }

        [Test]
        public void APendingPaymentIsDeferred()
        {
            Connect();
            _store.Purchase(CartOf("sub1", ProductType.Subscription));

            var pending = FakeNativePurchase.Bought("sub1", type: Sdk.Purchase.ProductType.Subs);
            pending.State = PurchaseState.Pending;
            _native.Answer("purchase sub1", FakeNativePurchase.Ok(pending));

            Assert.AreEqual(1, _purchases.Deferred.Count);
            Assert.IsEmpty(_purchases.Succeeded);
        }

        [TestCase(PurchaseStatus.UserCanceled, PurchaseFailureReason.UserCancelled)]
        [TestCase(PurchaseStatus.PurchaseInProgress, PurchaseFailureReason.ExistingPurchasePending)]
        [TestCase(PurchaseStatus.ItemAlreadyOwned, PurchaseFailureReason.DuplicateTransaction)]
        [TestCase(PurchaseStatus.StoreActionRequired, PurchaseFailureReason.PurchasingUnavailable)]
        public void AFailedPurchaseIsMappedAndKeepsTheResult(PurchaseStatus status, PurchaseFailureReason expected)
        {
            Connect();
            _store.Purchase(CartOf("p500", ProductType.Consumable));

            _native.Answer("purchase p500", FakeNativePurchase.Fail(status, 12));

            Assert.AreEqual(expected, _purchases.Failed[0].FailureReason);
            Assert.AreEqual("ONESTORE-12", _store.LastResult.ErrorCode);
        }

        [Test]
        public void AnUpdatedSubscriptionCarriesTheOldPurchase()
        {
            Connect();
            _store.SetPurchaseFetchCallback(new PurchasesSpy());
            _store.FetchPurchases();
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult { Purchases = { FakeNativePurchase.Bought("sub1", "old", Sdk.Purchase.ProductType.Subs, true) } });

            _store.UpdateSubscription(NewProduct("sub2", ProductType.Subscription), "old", ReplacementMode.ChargeProratedPrice,
                new OneStorePurchaseOptions { DeveloperPayload = "order-9" });

            Assert.AreEqual("old", _native.LastParams.OldPurchase.PurchaseToken);
            Assert.AreEqual(ReplacementMode.ChargeProratedPrice, _native.LastParams.ReplacementMode);
            Assert.AreEqual("order-9", _native.LastParams.OneStoreOptions.DeveloperPayload);

            _store.UpdateSubscription(NewProduct("sub2", ProductType.Subscription), "old", ReplacementMode.ChargeProratedPrice);
            Assert.IsNull(_native.LastParams.OneStoreOptions.DeveloperPayload, "the three-argument call carries no options");
        }

        // ---------------------------------------------------------------- confirmation

        [Test]
        public void AConsumableIsConsumedAndANonConsumableAcknowledgedOnce()
        {
            var confirm = new ConfirmSpy();
            _store.SetPurchaseConfirmCallback(confirm);

            _store.FinishTransaction(new PendingOrder(CartOf("p500", ProductType.Consumable), new OneStoreOrderInfo(FakeNativePurchase.Bought("p500", "t1"))));
            _native.Answer("consume t1", FakeNativePurchase.Ok());

            var nonConsumable = FakeNativePurchase.Bought("nc1", "t2");
            _store.FinishTransaction(new PendingOrder(CartOf("nc1", ProductType.NonConsumable), new OneStoreOrderInfo(nonConsumable)));
            _native.Answer("acknowledge t2", FakeNativePurchase.Ok());
            _store.FinishTransaction(new PendingOrder(CartOf("nc1", ProductType.NonConsumable), new OneStoreOrderInfo(nonConsumable)));

            CollectionAssert.AreEqual(new[] { "t1", "t2", "t2" }, confirm.Succeeded);
            Assert.AreEqual(1, _native.Calls.FindAll(c => c == "acknowledge t2").Count, "an acknowledged purchase needs no second call");
        }

        // ---------------------------------------------------------------- automatic recovery

        [Test]
        public void ASignInThatFailsReportsThePurchaseFailure()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            store.Purchase(CartOf("p500", ProductType.Consumable));

            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.StoreActionRequired, 10));
            Assert.IsEmpty(_purchases.Failed, "nothing is reported while the sign-in screen is up");

            CollectionAssert.AreEqual(new[] { "launchSignInFlow" }, _native.OneStoreCalls);
            _native.AnswerScreen(OneStoreStatus.UserCanceled);

            Assert.AreEqual(1, _purchases.Failed.Count);
            Assert.AreEqual(PurchaseFailureReason.UserNotAuthenticated, _purchases.Failed[0].FailureReason);
            StringAssert.Contains("recovery screen: UserCanceled", _purchases.Failed[0].Details, "how the screen ended is in the description");
            Assert.AreEqual(10, store.LastResult.StoreCode);
        }

        [Test]
        public void ASignInThatEndsAskingForAnUpdateReportsTheUpdateNotTheSignIn()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            store.Purchase(CartOf("p500", ProductType.Consumable));
            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.StoreActionRequired, 10));

            _native.AnswerScreen(OneStoreStatus.StoreActionRequired, FailureMapper.StoreCodeNeedUpdate);

            Assert.AreEqual(1, _purchases.Failed.Count);
            Assert.AreEqual(PurchaseFailureReason.PurchasingUnavailable, _purchases.Failed[0].FailureReason);
            StringAssert.Contains("ONESTORE-11", _purchases.Failed[0].Details);
            Assert.AreEqual(PurchaseStatus.StoreActionRequired, store.LastResult.Status);
            Assert.AreEqual(FailureMapper.StoreCodeNeedUpdate, store.LastResult.StoreCode, "the game is not sent back to the sign-in");
            CollectionAssert.AreEqual(new[] { "launchSignInFlow" }, _native.OneStoreCalls, "no second screen by itself");
        }

        [Test]
        public void ASignInRequestedByFetchPurchasesIsShownAndTheFetchRetried()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            var spy = new PurchasesSpy();
            store.SetPurchaseFetchCallback(spy);
            store.FetchPurchases();

            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult());
            Assert.IsNull(spy.Failure, "nothing is reported while the sign-in screen is up");
            CollectionAssert.AreEqual(new[] { "launchSignInFlow" }, _native.OneStoreCalls);

            _native.AnswerScreen(OneStoreStatus.Ok);
            Assert.AreEqual(2, _native.Calls.FindAll(c => c == "queryPurchases Inapp").Count);
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Inapp, new PurchasesResult());
            _native.AnswerPurchases(Sdk.Purchase.ProductType.Subs, new PurchasesResult());

            Assert.IsNotNull(spy.Orders);
            Assert.IsNull(spy.Failure);
        }

        [Test]
        public void ASignInRequestedByFetchProductsThatIsCanceledReportsTheFetchFailure()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            var spy = new ProductsSpy();
            store.SetProductsCallback(spy);
            store.FetchProducts(new[] { new ProductDefinition("p500", ProductType.Consumable) });

            _native.AnswerProducts(Sdk.Purchase.ProductType.Inapp, new ProductDetailsResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            Assert.IsNull(spy.Failure, "nothing is reported while the sign-in screen is up");
            _native.AnswerScreen(OneStoreStatus.UserCanceled);

            Assert.AreEqual(ProductFetchFailureReason.UserNotAuthenticated, spy.Failure.reason);
            StringAssert.Contains("recovery screen: UserCanceled", spy.Failure.message);
            Assert.AreEqual(1, _native.Calls.FindAll(c => c == "queryProductDetails Inapp p500").Count, "no retry without a successful screen");
            Assert.AreEqual(10, store.LastResult.StoreCode);
        }

        [Test]
        public void FetchProductsIsRetriedOnlyOnceAfterASuccessfulSignIn()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            var spy = new ProductsSpy();
            store.SetProductsCallback(spy);
            store.FetchProducts(new[] { new ProductDefinition("p500", ProductType.Consumable) });

            _native.AnswerProducts(Sdk.Purchase.ProductType.Inapp, new ProductDetailsResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            _native.AnswerScreen(OneStoreStatus.Ok);
            _native.AnswerProducts(Sdk.Purchase.ProductType.Inapp, new ProductDetailsResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });

            Assert.AreEqual(ProductFetchFailureReason.UserNotAuthenticated, spy.Failure.reason);
            Assert.AreEqual(2, _native.Calls.FindAll(c => c == "queryProductDetails Inapp p500").Count);
            CollectionAssert.AreEqual(new[] { "launchSignInFlow" }, _native.OneStoreCalls, "one screen per FetchProducts");
        }

        [Test]
        public void ASuccessfulUpdateBuysAgainOnceAndDeliversTheResult()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            store.Purchase(CartOf("p500", ProductType.Consumable));
            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.StoreActionRequired, 11));

            _native.AnswerScreen(OneStoreStatus.Ok);
            _native.Answer("purchase p500", FakeNativePurchase.Ok(FakeNativePurchase.Bought("p500")));

            Assert.AreEqual(2, _native.Calls.FindAll(c => c == "purchase p500").Count);
            Assert.AreEqual(1, _purchases.Succeeded.Count);
            Assert.IsEmpty(_purchases.Failed);
        }

        [Test]
        public void ASecondPurchaseWhileTheSignInScreenIsUpIsRefused()
        {
            var store = NewStore(autoRecovery: true);
            Connect(store);
            store.Purchase(CartOf("p500", ProductType.Consumable));
            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.StoreActionRequired, 10));

            store.Purchase(CartOf("p1000", ProductType.Consumable));

            Assert.AreEqual(PurchaseFailureReason.ExistingPurchasePending, _purchases.Failed[0].FailureReason);
            CollectionAssert.DoesNotContain(_native.Calls, "purchase p1000");
        }

        [Test]
        public void WithoutAutomaticRecoveryNoScreenIsShown()
        {
            Connect();
            _store.Purchase(CartOf("p500", ProductType.Consumable));
            _native.Answer("purchase p500", FakeNativePurchase.Fail(PurchaseStatus.StoreActionRequired, 10));

            CollectionAssert.IsEmpty(_native.OneStoreCalls);
            Assert.AreEqual(1, _purchases.Failed.Count);
        }

        [Test]
        public void APurchaseMadeOutsideTheAppBeforeTheCatalogIsKnownWaitsForFetchPurchases()
        {
            LogAssert_Expect();
            _native.PurchasesUpdated(new PurchasesResult { Purchases = { FakeNativePurchase.Bought("p500", "t9") } });
            MainThreadDispatcher.Drain();

            Assert.IsEmpty(_purchases.Succeeded);
            Assert.AreEqual("t9", _store.GetPurchaseData("t9").PurchaseToken, "kept for the next FetchPurchases and confirmations");
        }

        static void LogAssert_Expect()
            => UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("outside the app arrived before its product was fetched"));
    }
}
