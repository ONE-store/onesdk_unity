using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    public class AppStoreExtensionsTests
    {
        /// <summary>Records the Apple App Store calls and keeps their callbacks.</summary>
        sealed class FakeNativeAppStore : INativeAppStore
        {
            public readonly List<string> Calls = new List<string>();
            public bool AppStore = true;
            public Action<AppStoreResult> Pending;
            public string Token;
            public long Expiration = -1;

            public bool HasAppStoreExtensions => AppStore;
            public void RestorePurchases(Action<AppStoreResult> callback) { Calls.Add("restorePurchases"); Pending = callback; }
            public void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback) { Calls.Add("beginRefundRequest " + purchase.OrderId); Pending = callback; }
            public string AppAccountToken(PurchaseData purchase) { Calls.Add("appAccountToken " + purchase.OrderId); return Token; }
            public long ExpirationDate(PurchaseData purchase) { Calls.Add("expirationDate " + purchase.OrderId); return Expiration; }
            public bool Payments = true;
            public bool FamilyShareable;
            public bool PromotedSupported = true;
            public Action<AppStoreStorefront> PendingStorefront;
            public Action<ProductDetails> Promoted;
            public bool CanMakePayments() { Calls.Add("canMakePayments"); return Payments; }
            public void Storefront(Action<AppStoreStorefront> callback) { Calls.Add("storefront"); PendingStorefront = callback; }
            public void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback) { Calls.Add("presentOfferCodeRedeemSheet"); Pending = callback; }
            public bool IsFamilyShareable(ProductDetails product) { Calls.Add("isFamilyShareable " + product.ProductId); return FamilyShareable; }
            public bool IsPromotedPurchaseSupported() { Calls.Add("isPromotedPurchaseSupported"); return PromotedSupported; }
            public void SetPromotedPurchaseListener(Action<ProductDetails> listener) { Calls.Add("setPromotedPurchaseListener " + (listener != null)); Promoted = listener; }
        }

        FakeNativeAppStore _native;

        [SetUp]
        public void SetUp()
        {
            _native = new FakeNativeAppStore();
            AppStoreNative.Instance = _native;
            MainThreadDispatcher.Drain();
        }

        [TearDown]
        public void TearDown()
        {
            AppStoreNative.Instance = null;
            MainThreadDispatcher.Drain();
        }

        static PurchaseData Bought() => new PurchaseData { ProductId = "pass", ProductType = ProductType.Subs, OrderId = "2000000456", PurchaseToken = "2000000123" };

        AppStoreExtensions Extensions() => OneSdk.Purchase.GetExtensions<AppStoreExtensions>();

        [Test]
        public void TheEditorStoreAnswersWhileTheEditorBuildsForIos()
        {
            AppStoreNative.Instance = null;
            var extensions = OneSdk.Purchase.GetExtensions<AppStoreExtensions>();
            Assert.AreEqual(OneSdkProducts.CurrentStore == ProductStore.AppleAppStore, extensions != null,
                "EditorStore answers the Apple App Store extensions only while the editor builds for iOS");
        }

        [Test]
        public void AnotherStoreHasNone()
        {
            _native.AppStore = false;
            Assert.IsNull(Extensions());
        }

        [Test]
        public void RestorePurchases_AnswersOnTheMainThreadOnce()
        {
            var received = new List<AppStoreResult>();
            Extensions().RestorePurchases(received.Add);
            _native.Pending(new AppStoreResult { Status = PurchaseStatus.Ok, Store = "appstore", Operation = "restorePurchases" });

            CollectionAssert.IsEmpty(received, "not inside the native callback");
            MainThreadDispatcher.Drain();

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(PurchaseStatus.Ok, received[0].Status);
            CollectionAssert.AreEqual(new[] { "restorePurchases" }, _native.Calls);
        }

        [Test]
        public void BeginRefundRequest_ForwardsThePurchase()
        {
            AppStoreResult received = null;
            Extensions().BeginRefundRequest(Bought(), r => received = r);
            _native.Pending(new AppStoreResult { Status = PurchaseStatus.UserCanceled });
            MainThreadDispatcher.Drain();

            Assert.AreEqual(PurchaseStatus.UserCanceled, received.Status);
            CollectionAssert.AreEqual(new[] { "beginRefundRequest 2000000456" }, _native.Calls);
        }

        [Test]
        public void ReadsAnswerAtOnce()
        {
            _native.Payments = false;
            _native.FamilyShareable = true;
            _native.PromotedSupported = false;
            var extensions = Extensions();

            Assert.IsFalse(extensions.CanMakePayments);
            Assert.IsTrue(extensions.IsFamilyShareable(new ProductDetails { ProductId = "pass", Type = ProductType.Subs }));
            Assert.IsFalse(extensions.IsPromotedPurchaseSupported);
            CollectionAssert.AreEqual(new[] { "canMakePayments", "isFamilyShareable pass", "isPromotedPurchaseSupported" }, _native.Calls);
            Assert.Throws<ArgumentNullException>(() => extensions.IsFamilyShareable(null));
        }

        [Test]
        public void Storefront_AnswersOnTheMainThread_NullWhenUnknown()
        {
            var answers = new List<AppStoreStorefront>();
            Extensions().Storefront(answers.Add);
            _native.PendingStorefront(new AppStoreStorefront { CountryCode = "KOR", StorefrontId = "143466" });
            CollectionAssert.IsEmpty(answers, "not inside the native callback");
            MainThreadDispatcher.Drain();

            Extensions().Storefront(answers.Add);
            _native.PendingStorefront(null);
            MainThreadDispatcher.Drain();

            Assert.AreEqual(2, answers.Count);
            Assert.AreEqual("KOR", answers[0].CountryCode);
            Assert.IsNull(answers[1]);
        }

        [Test]
        public void PresentOfferCodeRedeemSheet_AnswersOnTheMainThread()
        {
            AppStoreResult received = null;
            Extensions().PresentOfferCodeRedeemSheet(r => received = r);
            _native.Pending(new AppStoreResult { Status = PurchaseStatus.FeatureNotSupported, Operation = "presentOfferCodeRedeemSheet" });
            Assert.IsNull(received);
            MainThreadDispatcher.Drain();

            Assert.AreEqual(PurchaseStatus.FeatureNotSupported, received.Status);
            CollectionAssert.AreEqual(new[] { "presentOfferCodeRedeemSheet" }, _native.Calls);
        }

        [Test]
        public void PromotedPurchases_ReachTheListenerOnTheMainThread_UntilItIsRemoved()
        {
            var products = new List<ProductDetails>();
            Extensions().SetPromotedPurchaseListener(products.Add);
            _native.Promoted(new ProductDetails { ProductId = "pass", Type = ProductType.Subs });
            CollectionAssert.IsEmpty(products, "not inside the native callback");
            MainThreadDispatcher.Drain();
            Assert.AreEqual("pass", products[0].ProductId);

            Extensions().SetPromotedPurchaseListener(null);
            Assert.IsNull(_native.Promoted, "null removes the native listener too");
            CollectionAssert.AreEqual(new[] { "setPromotedPurchaseListener True", "setPromotedPurchaseListener False" }, _native.Calls);
        }

        [Test]
        public void StorefrontJson_KnownOrNot()
        {
            var storefront = AppStoreJson.ToStorefront("{\"known\":true,\"countryCode\":\"KOR\",\"storefrontId\":\"143466\"}");
            Assert.AreEqual("KOR", storefront.CountryCode);
            Assert.AreEqual("143466", storefront.StorefrontId);
            Assert.IsNull(AppStoreJson.ToStorefront("{\"known\":false}"));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Unreadable iOS storefront"));
            Assert.IsNull(AppStoreJson.ToStorefront("not json"));
        }

        [Test]
        public void MissingPurchase_Throws()
        {
            var extensions = Extensions();
            Assert.Throws<ArgumentNullException>(() => extensions.BeginRefundRequest(null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => extensions.AppAccountToken(null));
            Assert.Throws<ArgumentNullException>(() => extensions.ExpirationDate(null));
        }

        [Test]
        public void AppAccountToken_ParsesTheUuid()
        {
            var guid = Guid.NewGuid();
            _native.Token = guid.ToString().ToUpperInvariant();
            Assert.AreEqual(guid, Extensions().AppAccountToken(Bought()));

            _native.Token = null;
            Assert.IsNull(Extensions().AppAccountToken(Bought()));

            _native.Token = "not a uuid";
            Assert.IsNull(Extensions().AppAccountToken(Bought()));
        }

        [Test]
        public void ExpirationDate_IsUtcOrNull()
        {
            _native.Expiration = 1763337600123L;
            var date = Extensions().ExpirationDate(Bought());
            Assert.AreEqual(DateTimeKind.Utc, date.Value.Kind);
            Assert.AreEqual(new DateTime(2025, 11, 17, 0, 0, 0, 123, DateTimeKind.Utc), date.Value);

            _native.Expiration = -1;
            Assert.IsNull(Extensions().ExpirationDate(Bought()));
        }

        [Test]
        public void PurchaseOptions_CrossToTheBridgeAsJson()
        {
            var token = Guid.NewGuid();
            var buy = new PurchaseParams(new ProductDetails { ProductId = "gem", Type = ProductType.Inapp })
            {
                StoreOptions = new AppStorePurchaseOptions { AppAccountToken = token, SimulatesAskToBuyInSandbox = true },
            };

            var dto = JsonUtility.FromJson<IosJson.ParamsDto>(IosJson.Params(buy));

            StringAssert.Contains(token.ToString(), dto.storeOptions);
            StringAssert.Contains("\"simulatesAskToBuyInSandbox\":true", dto.storeOptions);
        }

        [Test]
        public void PurchaseOptions_WithoutToken_SendEmptyToken()
        {
            var buy = new PurchaseParams(new ProductDetails { ProductId = "gem", Type = ProductType.Inapp }) { StoreOptions = new AppStorePurchaseOptions() };

            var dto = JsonUtility.FromJson<IosJson.ParamsDto>(IosJson.Params(buy));

            StringAssert.Contains("\"appAccountToken\":\"\"", dto.storeOptions);
        }

        sealed class OtherStoreOptions : IStorePurchaseOptions
        {
        }

        [Test]
        public void AnotherStoresOptions_AreLeftOutWithAWarning()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Ignored OtherStoreOptions"));
            var buy = new PurchaseParams(new ProductDetails { ProductId = "gem", Type = ProductType.Inapp }) { StoreOptions = new OtherStoreOptions() };

            var dto = JsonUtility.FromJson<IosJson.ParamsDto>(IosJson.Params(buy));

            Assert.IsTrue(string.IsNullOrEmpty(dto.storeOptions));
        }

        [Test]
        public void SyncBeforeRestore_SyncsOnlyWithAppStoreExtensions()
        {
            ResultBase handed = null;
            var called = false;
            AppStoreNative.SyncBeforeRestore(r => { called = true; handed = r; });
            _native.Pending(new AppStoreResult { Status = PurchaseStatus.UserCanceled });
            MainThreadDispatcher.Drain();
            Assert.IsTrue(called);
            Assert.AreEqual(PurchaseStatus.UserCanceled, handed.Status);

            _native.AppStore = false;
            called = false;
            handed = new AppStoreResult();
            AppStoreNative.SyncBeforeRestore(r => { called = true; handed = r; });
            Assert.IsTrue(called, "answers at once");
            Assert.IsNull(handed);
        }

        [Test]
        public void TheAssemblyRegistersTheRestoreStep()
        {
            Assert.IsNotNull(OneSdkPurchase.RestoreStep);
        }
    }
}
