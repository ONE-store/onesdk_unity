using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// Auto Login / Update: OneSdk.Purchase shows the ONE store screen for store codes 10 and 11 and retries once.
    /// </summary>
    public class OneStoreRecoveryTests
    {
        /// <summary>Records the calls of both sides and holds each callback until the test delivers it.</summary>
        sealed class FakeNative : INativePurchase, INativeOneStore
        {
            public readonly List<string> Calls = new List<string>();
            public bool OneStore = true;
            public Action<PurchaseResult> PendingPurchase;
            public Action<PurchasesResult> PendingPurchases;
            public Action<ProductDetailsResult> PendingProducts;
            public Action<OneStoreResult> PendingScreen;

            public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) => Calls.Add("configure");
            public void Connect(Action<PurchaseResult> callback) { Calls.Add("connect"); PendingPurchase = callback; }
            public void Disconnect() => Calls.Add("disconnect");
            public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback) { Calls.Add("queryProductDetails"); PendingProducts = callback; }
            public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) { Calls.Add("purchase"); PendingPurchase = callback; }
            public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) { Calls.Add("consume"); PendingPurchase = callback; }
            public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) { Calls.Add("acknowledge"); PendingPurchase = callback; }
            public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) { Calls.Add("queryPurchases"); PendingPurchases = callback; }

            public bool HasOneStoreExtensions => OneStore;
            public void LaunchManageSubscription(PurchaseData purchase) => Calls.Add("launchManageSubscription");
            public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback) => Calls.Add("manageRecurringProduct");
            public void FetchStoreCode(Action<PurchaseResult, string> callback) => Calls.Add("fetchStoreCode");
            public string DeveloperPayload(PurchaseData purchase) => null;
            public void LaunchSignInFlow(Action<OneStoreResult> callback) { Calls.Add("launchSignInFlow"); PendingScreen = callback; }
            public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) { Calls.Add("launchUpdateOrInstallFlow"); PendingScreen = callback; }
            public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.OneStore;
            public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback) => Calls.Add("queryLicense");
        }

        FakeNative _native;

        static void ResetOneSdk()
            => typeof(OneSdk).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        [SetUp]
        public void SetUp()
        {
            ResetOneSdk();
            MainThreadDispatcher.Drain();
            _native = new FakeNative();
            OneSdk.Purchase.Native = _native;
            OneStoreNative.Instance = _native;
            OneSdkPurchase.StoreActionScreen = OneStoreRecovery.Show;
            OneSdk.Purchase.AutoHandleLoginAndUpdate = true;
        }

        [TearDown]
        public void TearDown()
        {
            OneStoreNative.Instance = null;
            ResetOneSdk();
            MainThreadDispatcher.Drain();
        }

        static PurchaseResult NeedsAction(int storeCode, string operation = "purchase")
            => new PurchaseResult { Status = PurchaseStatus.StoreActionRequired, Operation = operation, StoreCode = storeCode, Message = "store says no", ErrorCode = "ONESTORE-" + storeCode };

        static PurchaseParams Params() => new PurchaseParams(new ProductDetails { ProductId = "coin_pack_small", Type = ProductType.Inapp });

        [Test]
        public void NeedLoginShowsTheSignInAndRetriesOnce()
        {
            var received = new List<PurchasesResult>();
            OneSdk.Purchase.QueryPurchases(ProductType.Inapp, received.Add);

            _native.PendingPurchases(new PurchasesResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            MainThreadDispatcher.Drain();
            CollectionAssert.AreEqual(new[] { "queryPurchases", "launchSignInFlow" }, _native.Calls);
            CollectionAssert.IsEmpty(received, "the game waits for the screen");

            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.Ok });
            MainThreadDispatcher.Drain();
            CollectionAssert.AreEqual(new[] { "queryPurchases", "launchSignInFlow", "queryPurchases" }, _native.Calls);

            _native.PendingPurchases(new PurchasesResult { Status = PurchaseStatus.Ok });
            MainThreadDispatcher.Drain();
            Assert.AreEqual(1, received.Count);
            Assert.IsTrue(received[0].IsOk);
        }

        [Test]
        public void NeedUpdateShowsTheInstallOrUpdate()
        {
            OneSdk.Purchase.Connect(null);
            _native.PendingPurchase(NeedsAction(11, "connect"));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "connect", "launchUpdateOrInstallFlow" }, _native.Calls);
        }

        [Test]
        public void ProductQueryIsRecoveredToo()
        {
            ProductDetailsResult received = null;
            OneSdk.Purchase.QueryProductDetails(new[] { "coin_pack_small" }, ProductType.Inapp, r => received = r);
            _native.PendingProducts(new ProductDetailsResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
            MainThreadDispatcher.Drain();
            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.Ok });
            MainThreadDispatcher.Drain();
            _native.PendingProducts(new ProductDetailsResult { Status = PurchaseStatus.Ok });
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "queryProductDetails", "launchSignInFlow", "queryProductDetails" }, _native.Calls);
            Assert.IsTrue(received.IsOk);
        }

        [Test]
        public void ARetryThatFailsAgainIsReportedWithoutASecondScreen()
        {
            var received = new List<PurchaseResult>();
            OneSdk.Purchase.Purchase(Params(), received.Add);
            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();
            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.Ok });
            MainThreadDispatcher.Drain();

            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "purchase", "launchSignInFlow", "purchase" }, _native.Calls);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(PurchaseStatus.StoreActionRequired, received[0].Status);
            Assert.AreEqual(10, received[0].StoreCode);
        }

        [Test]
        public void ACanceledScreenReportsTheOriginalFailureWithHowTheScreenEnded()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Purchase(Params(), r => received = r);
            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();

            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.UserCanceled, StoreCode = 1, StoreCodeName = "RESULT_USER_CANCELED" });
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "purchase", "launchSignInFlow" }, _native.Calls, "no retry");
            Assert.AreEqual(PurchaseStatus.StoreActionRequired, received.Status);
            Assert.AreEqual(10, received.StoreCode);
            Assert.AreEqual("ONESTORE-10", received.ErrorCode);
            Assert.AreEqual("store says no (recovery screen: UserCanceled 1 RESULT_USER_CANCELED)", received.Message);
        }

        [Test]
        public void ASignInThatEndsAskingForAnUpdateIsReportedInPlaceOfTheOriginal()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Purchase(Params(), r => received = r);
            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();

            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.StoreActionRequired, Operation = "launchSignInFlow", StoreCode = 11, StoreCodeName = "RESULT_NEED_UPDATE", ErrorCode = "ONESTORE-11" });
            MainThreadDispatcher.Drain();

            Assert.AreEqual(PurchaseStatus.StoreActionRequired, received.Status);
            Assert.AreEqual(11, received.StoreCode);
            Assert.AreEqual("RESULT_NEED_UPDATE", received.StoreCodeName);
            Assert.AreEqual("ONESTORE-11", received.ErrorCode);
            Assert.AreEqual("launchSignInFlow", received.Operation);
        }

        [Test]
        public void WhenOffTheFailureReachesTheGameUntouched()
        {
            OneSdk.Purchase.AutoHandleLoginAndUpdate = false;
            PurchaseResult received = null;
            OneSdk.Purchase.Purchase(Params(), r => received = r);
            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "purchase" }, _native.Calls);
            Assert.AreEqual(10, received.StoreCode);
            Assert.AreEqual("store says no", received.Message);
        }

        [Test]
        public void OtherStoreActionsAreNotHandled()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Connect(r => received = r);
            _native.PendingPurchase(NeedsAction(1010, "connect"));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "connect" }, _native.Calls);
            Assert.AreEqual(1010, received.StoreCode);
        }

        [Test]
        public void ConfirmingIsNotHandled()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Consume(new PurchaseData { PurchaseToken = "t" }, r => received = r);
            _native.PendingPurchase(NeedsAction(10, "consume"));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "consume" }, _native.Calls);
            Assert.AreEqual(PurchaseStatus.StoreActionRequired, received.Status);
        }

        [Test]
        public void WithoutOneStoreExtensionsTheFailureReachesTheGame()
        {
            _native.OneStore = false;
            PurchaseResult received = null;
            OneSdk.Purchase.Purchase(Params(), r => received = r);
            _native.PendingPurchase(NeedsAction(10));
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "purchase" }, _native.Calls);
            Assert.AreEqual(10, received.StoreCode);
        }
    }
}
