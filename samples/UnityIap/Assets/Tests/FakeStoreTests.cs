#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStore.Generated;
using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The editor fake has to speak exactly like the real store layer - same events, same order, same error
    /// codes - because everything the shop does before a device build is exercised against it.
    /// </summary>
    public class FakeStoreTests
    {
        GameObject host;
        Storefront storefront;

        [SetUp]
        public void SetUp()
        {
            FakeStore.Reset();
            FakeStore.Current = FakeStore.Scenario.PurchaseSuccess;
            FakeStore.DelaySeconds = 0f;
            FakeStore.ScenarioProductId = OneStoreProducts.SubCharHopper;
            host = new GameObject("storefront");
            storefront = host.AddComponent<Storefront>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            FakeStore.Reset();
        }

        [Test]
        public void InitializeConnectsAndListsEveryCatalogProduct()
        {
            var connections = new List<StoreConnection>();
            storefront.ConnectionChanged += connections.Add;

            storefront.Initialize(korean: true);

            CollectionAssert.AreEqual(new[] { StoreConnection.Connecting, StoreConnection.Connected }, connections);
            Assert.AreEqual(OneStoreProducts.All.Length, storefront.Products.Count);
            Assert.AreEqual("코인 주머니", storefront.Products[1].Title);
            Assert.AreEqual(3200, storefront.Products[1].Coins);
            Assert.AreEqual("KRW", storefront.Products[1].CurrencyCode);
            Assert.IsFalse(storefront.Busy);
        }

        [Test]
        public void SuccessfulPurchaseIsPendingUntilConfirmed()
        {
            storefront.Initialize(false);
            PurchaseResult? pending = null;
            string confirmed = null;
            storefront.PurchasePending += r => pending = r;
            storefront.PurchaseConfirmed += t => confirmed = t;

            storefront.Purchase(OneStoreProducts.CoinPackSmall);

            Assert.IsTrue(pending.HasValue);
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, pending.Value.ProductId);
            Assert.IsFalse(pending.Value.IsRestored);
            Assert.IsFalse(pending.Value.IsSubscription);
            CollectionAssert.Contains(storefront.Status.PendingTokens, pending.Value.Token);

            storefront.Confirm(pending.Value.Token);

            Assert.AreEqual(pending.Value.Token, confirmed);
            CollectionAssert.IsEmpty(storefront.Status.PendingTokens);
        }

        [TestCase(FakeStore.Scenario.UserCanceled, 1, "ONESTORE-1", StoreErrorKind.Canceled)]
        [TestCase(FakeStore.Scenario.NetworkError, 1009, "ONESTORE-1009", StoreErrorKind.Network)]
        [TestCase(FakeStore.Scenario.NeedLogin, 10, "ONESTORE-10", StoreErrorKind.NeedLogin)]
        [TestCase(FakeStore.Scenario.NeedUpdate, 11, "ONESTORE-11", StoreErrorKind.NeedUpdate)]
        [TestCase(FakeStore.Scenario.AlreadyOwned, 7, "ONESTORE-7", StoreErrorKind.AlreadyOwned)]
        public void FailureScenariosCarryTheOneStoreCodeAndErrorCode(FakeStore.Scenario scenario, int code, string name, StoreErrorKind kind)
        {
            storefront.Initialize(false);
            FakeStore.Current = scenario;
            StoreError? error = null;
            string failedProduct = null;
            storefront.PurchaseFailed += (id, e) => { failedProduct = id; error = e; };

            storefront.Purchase(OneStoreProducts.CoinPackStarter);

            Assert.AreEqual(OneStoreProducts.CoinPackStarter, failedProduct);
            Assert.AreEqual(code, error.Value.Code);
            Assert.AreEqual(name, error.Value.CodeName);
            Assert.AreEqual(kind, error.Value.Kind);
            Assert.AreEqual(name, storefront.Status.LastResultCodeName);
            Assert.IsFalse(storefront.Busy);
        }

        [Test]
        public void AFailureCarriesItsHintAndTheStatusShowsIt()
        {
            storefront.Initialize(false);
            FakeStore.Current = FakeStore.Scenario.NetworkError;
            StoreError? error = null;
            storefront.PurchaseFailed += (_, e) => error = e;

            storefront.Purchase(OneStoreProducts.CoinPackStarter);

            StringAssert.Contains("ONESTORE-1009", error.Value.Hint);
            Assert.AreEqual(error.Value.Hint, storefront.Status.LastResultHint);
            Assert.IsTrue(storefront.Status.Log.Any(entry => entry.Message.StartsWith("Hint: ")), "the hint is in the log beside the failure");
        }

        [Test]
        public void AnErrorMadeWithoutAHintHasNone()
        {
            var error = new StoreError(-1, "ORDER_NOT_FOUND", "no order", StoreErrorKind.Other);

            Assert.IsNull(error.Hint);
        }

        [Test]
        public void SubscriptionScenariosShapeTheRestoreResult()
        {
            storefront.Initialize(false);
            IReadOnlyList<SubscriptionInfo> subs = null;
            storefront.PurchasesFetched += (s, _) => subs = s;

            FakeStore.Current = FakeStore.Scenario.SubscribedRecurring;
            storefront.Restore();
            Assert.AreEqual(1, subs.Count);
            Assert.AreEqual(OneStoreProducts.SubCharHopper, subs[0].ProductId);
            Assert.IsTrue(subs[0].Recurring);

            FakeStore.Current = FakeStore.Scenario.SubscribedCanceled;
            storefront.Restore();
            Assert.IsFalse(subs[0].Recurring);

            FakeStore.Current = FakeStore.Scenario.SubscriptionExpired;
            storefront.Restore();
            CollectionAssert.IsEmpty(subs);
        }

        [Test]
        public void PendingConsumableComesBackAsARestoredPendingPurchase()
        {
            storefront.Initialize(false);
            FakeStore.Current = FakeStore.Scenario.PendingConsumable;
            PurchaseResult? pending = null;
            int pendingCount = -1;
            storefront.PurchasePending += r => pending = r;
            storefront.PurchasesFetched += (_, n) => pendingCount = n;

            storefront.Restore();

            Assert.IsTrue(pending.Value.IsRestored);
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, pending.Value.ProductId);
            Assert.AreEqual(1, pendingCount);
        }

        [Test]
        public void FetchFailureIsReportedAndLeavesNoProducts()
        {
            FakeStore.Current = FakeStore.Scenario.FetchFails;
            StoreError? error = null;
            storefront.PurchasesFetchFailed += e => error = e;

            storefront.Initialize(false);

            Assert.AreEqual(2, error.Value.Code);
            Assert.AreEqual(StoreErrorKind.Network, error.Value.Kind);
            Assert.AreEqual(0, storefront.Products.Count);
            Assert.IsFalse(storefront.Busy);
        }

        [Test]
        public void SubscriptionPurchaseIsMarkedAsSubscription()
        {
            storefront.Initialize(false);
            PurchaseResult? pending = null;
            storefront.PurchasePending += r => pending = r;

            storefront.Purchase(OneStoreProducts.SubCharAllpass);

            Assert.IsTrue(pending.Value.IsSubscription);
        }
    }
}
#endif
