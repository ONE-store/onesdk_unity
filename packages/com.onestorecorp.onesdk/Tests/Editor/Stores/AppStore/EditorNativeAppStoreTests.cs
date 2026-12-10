using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneStoreCorp.Sdk.Tests
{
    public class EditorNativeAppStoreTests
    {
        OneSdkProducts _catalog;
        EditorStoreState _state;
        EditorNativeAppStore _appStore;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct
                {
                    id = "coin_pack", kind = ProductKind.Consumable, appleAppStoreId = "",
                    defaultDescription = new ProductDescription { locale = "en-US", title = "Coin Pouch" },
                },
                new OneSdkProduct { id = "sub_pass", kind = ProductKind.Subscription, appleAppStoreId = "" },
            });
            _state = new EditorStoreState();
            _appStore = new EditorNativeAppStore(_state);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_catalog);

        [Test]
        public void TheFixedAnswersAreThoseOfAKoreanDeviceThatCanPay()
        {
            Assert.IsTrue(_appStore.HasAppStoreExtensions);
            Assert.IsTrue(_appStore.CanMakePayments());
            Assert.IsTrue(_appStore.IsPromotedPurchaseSupported());
            Assert.IsFalse(_appStore.IsFamilyShareable(new ProductDetails { ProductId = "coin_pack" }));

            AppStoreStorefront storefront = null;
            _appStore.Storefront(s => storefront = s);
            Assert.AreEqual("KOR", storefront.CountryCode);
            Assert.AreEqual("143466", storefront.StorefrontId);

            var results = new List<AppStoreResult>();
            _appStore.RestorePurchases(results.Add);
            _appStore.BeginRefundRequest(new PurchaseData { PurchaseToken = "t" }, results.Add);
            _appStore.PresentOfferCodeRedeemSheet(results.Add);
            Assert.AreEqual(3, results.Count, "every sheet closes at once, so restores never wait");
            Assert.IsTrue(results.TrueForAll(r => r.Status == PurchaseStatus.Ok && r.Store == "appstore"));
        }

        [Test]
        public void TheAccountTokenAndTheExpiryComeFromThePurchase()
        {
            var account = Guid.NewGuid();
            var bought = DateTimeOffset.FromUnixTimeMilliseconds(1_700_000_000_000);
            var subscription = new PurchaseData { PurchaseToken = "EDITOR-TOKEN-1", ProductType = ProductType.Subs, PurchaseTime = bought.ToUnixTimeMilliseconds() };
            var coins = new PurchaseData { PurchaseToken = "EDITOR-TOKEN-2", ProductType = ProductType.Inapp, PurchaseTime = bought.ToUnixTimeMilliseconds() };
            _state.Options[subscription.PurchaseToken] = new AppStorePurchaseOptions { AppAccountToken = account };

            Assert.AreEqual(account.ToString(), _appStore.AppAccountToken(subscription));
            Assert.IsNull(_appStore.AppAccountToken(coins), "bought without a token");
            Assert.AreEqual(bought.AddMonths(1).ToUnixTimeMilliseconds(), _appStore.ExpirationDate(subscription));
            Assert.AreEqual(-1, _appStore.ExpirationDate(coins), "only subscriptions expire");
        }

        [Test]
        public void APromotedPurchaseWaitsForTheListenerAndThenComesAtOnce()
        {
            var received = new List<ProductDetails>();

            EditorStore.PromotePurchase("coin_pack", ProductStore.AppleAppStore, () => _catalog, _state);
            Assert.AreEqual(1, _state.Promoted.Count, "kept until the game sets its listener, as on a device");

            _appStore.SetPromotedPurchaseListener(received.Add);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("coin_pack", received[0].ProductId);
            Assert.AreEqual("Coin Pouch", received[0].Title);
            Assert.AreEqual(ProductType.Inapp, received[0].Type);
            Assert.IsEmpty(_state.Promoted);

            EditorStore.PromotePurchase("sub_pass", ProductStore.AppleAppStore, () => _catalog, _state);
            Assert.AreEqual(2, received.Count);
            Assert.AreEqual(ProductType.Subs, received[1].Type);
        }

        [Test]
        public void APromotedPurchaseIsLeftOutOutsideTheAppleAppStoreOrTheCatalog()
        {
            EditorStore.PromotePurchase("coin_pack", ProductStore.OneStore, () => _catalog, _state);
            EditorStore.PromotePurchase("not_in_catalog", ProductStore.AppleAppStore, () => _catalog, _state);

            Assert.IsEmpty(_state.Promoted);
        }
    }
}
