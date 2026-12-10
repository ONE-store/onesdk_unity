#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using OneStore.Generated;
using Sample.OneStore.Purchasing;
using UnityEngine;
using UnityEngine.TestTools;
using EditorOwnership = OneStoreCorp.Sdk.Purchase.EditorOwnership;
using EditorScenario = OneStoreCorp.Sdk.Purchase.EditorScenario;
using EditorScreen = OneStoreCorp.Sdk.Purchase.EditorScreen;
using EditorStore = OneStoreCorp.Sdk.Purchase.EditorStore;

namespace Sample.Game.Tests
{
    /// <summary>
    /// What reaches the game through <see cref="Storefront"/> when ONE SDK's editor store answers: the same events,
    /// order and error codes as on a device, because everything the shop does before a device build is exercised this way.
    /// </summary>
    /// <remarks>
    /// The editor store answers as the store this editor builds for (<see cref="TestStore"/>), so the expected ids, prices
    /// and codes are that store's. The sign-in and update screens are ONE store's own and are tested only there.
    /// </remarks>
    public class StorefrontTests
    {
        GameObject host;
        Storefront storefront;

        [SetUp]
        public void SetUp()
        {
            EditorStore.Reset();
            host = new GameObject("storefront");
            storefront = host.AddComponent<Storefront>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            EditorStore.Reset();
        }

        [UnityTest]
        public IEnumerator InitializeConnectsAndListsEveryCatalogProduct()
        {
            var connections = new List<StoreConnection>();
            storefront.ConnectionChanged += connections.Add;

            storefront.Initialize(korean: true);
            yield return StoreWait.Answers();

            CollectionAssert.AreEqual(new[] { StoreConnection.Connecting, StoreConnection.Connected }, connections);
            Assert.AreEqual(TestStore.SoldCount, storefront.Products.Count);
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, storefront.Products[1].Id);
            Assert.AreEqual(3200, storefront.Products[1].Coins);
            Assert.AreEqual("보너스 +15%", storefront.Products[1].BadgeText, "badges follow the language the game passed in");
            Assert.AreEqual(TestStore.PriceText, storefront.Products[1].PriceText);
            Assert.AreEqual("KRW", storefront.Products[1].CurrencyCode);
            Assert.IsFalse(storefront.Busy);
        }

        [UnityTest]
        public IEnumerator SuccessfulPurchaseIsPendingUntilConfirmed()
        {
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            PurchaseResult? pending = null;
            string confirmed = null;
            storefront.PurchasePending += r => pending = r;
            storefront.PurchaseConfirmed += t => confirmed = t;

            storefront.Purchase(OneStoreProducts.CoinPackSmall);
            yield return StoreWait.Answers();

            Assert.IsTrue(pending.HasValue);
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, pending.Value.ProductId);
            Assert.IsFalse(pending.Value.IsRestored);
            Assert.IsFalse(pending.Value.IsSubscription);
            CollectionAssert.Contains(storefront.Status.PendingTokens, pending.Value.Token);

            storefront.Confirm(pending.Value.Token);
            yield return StoreWait.Answers();

            Assert.AreEqual(pending.Value.Token, confirmed);
            CollectionAssert.IsEmpty(storefront.Status.PendingTokens);
        }

        /// <summary>
        /// A purchase that ends in a store error, with the code this store gives. In a ONE store build the sign-in and update
        /// screens are closed, so those failures reach the game too.
        /// </summary>
        public readonly struct Failure
        {
            public Failure(EditorScenario scenario, int code, string name, StoreErrorKind kind)
            {
                Scenario = scenario;
                Code = code;
                Name = name;
                Kind = kind;
            }

            public EditorScenario Scenario { get; }
            public int Code { get; }
            public string Name { get; }
            public StoreErrorKind Kind { get; }

            public override string ToString() => Scenario.ToString();
        }

#if UNITY_IOS
        // onesdk-ios names StoreKit errors instead of numbering them, so the code is -1.
        static readonly Failure[] Failures =
        {
            new Failure(EditorScenario.UserCanceled, -1, "APPSTORE-userCancelled", StoreErrorKind.Canceled),
            new Failure(EditorScenario.NetworkError, -1, "APPSTORE-networkError", StoreErrorKind.Network),
            new Failure(EditorScenario.ItemAlreadyOwned, -1, "ONESDK-ITEM_ALREADY_OWNED", StoreErrorKind.AlreadyOwned),
        };

        const int QueryFailsCode = -1;
#elif ONESDK_STORE_GOOGLEPLAY
        static readonly Failure[] Failures =
        {
            new Failure(EditorScenario.UserCanceled, 1, "GOOGLEPLAY-1", StoreErrorKind.Canceled),
            new Failure(EditorScenario.NetworkError, 12, "GOOGLEPLAY-12", StoreErrorKind.Network),
            new Failure(EditorScenario.ItemAlreadyOwned, 7, "GOOGLEPLAY-7", StoreErrorKind.AlreadyOwned),
        };

        const int QueryFailsCode = 2;
#else
        static readonly Failure[] Failures =
        {
            new Failure(EditorScenario.UserCanceled, 1, "ONESTORE-1", StoreErrorKind.Canceled),
            new Failure(EditorScenario.NetworkError, 1009, "ONESTORE-1009", StoreErrorKind.Network),
            new Failure(EditorScenario.NeedLogin, 10, "ONESTORE-10", StoreErrorKind.NeedLogin),
            new Failure(EditorScenario.NeedUpdate, 11, "ONESTORE-11", StoreErrorKind.NeedUpdate),
            new Failure(EditorScenario.ItemAlreadyOwned, 7, "ONESTORE-7", StoreErrorKind.AlreadyOwned),
        };

        const int QueryFailsCode = 2;
#endif

        [UnityTest]
        public IEnumerator FailuresCarryTheStoresCodeAndErrorCode([ValueSource(nameof(Failures))] Failure failure)
        {
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            EditorStore.Next(failure.Scenario, EditorScreen.Cancel);
            StoreError? error = null;
            string failedProduct = null;
            storefront.PurchaseFailed += (id, e) => { failedProduct = id; error = e; };

            storefront.Purchase(OneStoreProducts.CoinPackStarter);
            yield return StoreWait.Answers();

            Assert.AreEqual(OneStoreProducts.CoinPackStarter, failedProduct);
            Assert.AreEqual(failure.Code, error.Value.Code);
            Assert.AreEqual(failure.Name, error.Value.CodeName);
            Assert.AreEqual(failure.Kind, error.Value.Kind);
            Assert.AreEqual(failure.Name, storefront.Status.LastResultCodeName);
            Assert.IsFalse(storefront.Busy);
        }

        [UnityTest]
        public IEnumerator ASignInThatSucceedsRetriesThePurchase()
        {
            TestStore.RequireOneStore("The sign-in screen");
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Succeed);
            PurchaseResult? pending = null;
            StoreError? error = null;
            storefront.PurchasePending += r => pending = r;
            storefront.PurchaseFailed += (_, e) => error = e;

            storefront.Purchase(OneStoreProducts.CoinPackStarter);
            yield return StoreWait.Answers();

            Assert.IsNull(error, "the sign-in succeeded, so the retried purchase should go through");
            Assert.AreEqual(OneStoreProducts.CoinPackStarter, pending.Value.ProductId);
        }

        [Test]
        public void AnErrorMadeWithoutAHintHasNone()
        {
            var error = new StoreError(-1, "ORDER_NOT_FOUND", "no order", StoreErrorKind.Other);

            Assert.IsNull(error.Hint);
        }

        [UnityTest]
        public IEnumerator SubscriptionStatesShapeTheRestoreResult()
        {
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            IReadOnlyList<SubscriptionInfo> subs = null;
            storefront.PurchasesFetched += (s, _) => subs = s;

            EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
            storefront.Restore();
            yield return StoreWait.Answers();
            Assert.AreEqual(1, subs.Count);
            Assert.AreEqual(OneStoreProducts.SubCharHopper, subs[0].ProductId);
            Assert.IsTrue(subs[0].Recurring);

            EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.RenewalCanceled);
            storefront.Restore();
            yield return StoreWait.Answers();
            Assert.IsFalse(subs[0].Recurring);

            EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Expired);
            storefront.Restore();
            yield return StoreWait.Answers();
            CollectionAssert.IsEmpty(subs);
        }

        [UnityTest]
        public IEnumerator PendingConsumableComesBackAsARestoredPendingPurchase()
        {
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            EditorStore.Own(TestStore.Id(OneStoreProducts.CoinPackSmall), EditorOwnership.Unconfirmed);
            PurchaseResult? pending = null;
            int pendingCount = -1;
            storefront.PurchasePending += r => pending = r;
            storefront.PurchasesFetched += (_, n) => pendingCount = n;

            storefront.Restore();
            yield return StoreWait.Answers();

            Assert.IsTrue(pending.Value.IsRestored);
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, pending.Value.ProductId);
            Assert.AreEqual(1, pendingCount);
        }

        [UnityTest]
        public IEnumerator FetchFailureIsReportedAndLeavesNoProducts()
        {
            EditorStore.Next(EditorScenario.QueryFails);
            StoreError? error = null;
            storefront.PurchasesFetchFailed += e => error = e;

            storefront.Initialize(false);
            yield return StoreWait.Answers();

            Assert.AreEqual(QueryFailsCode, error.Value.Code);
            Assert.AreEqual(StoreErrorKind.Network, error.Value.Kind);
            Assert.AreEqual(0, storefront.Products.Count);
            Assert.IsFalse(storefront.Busy);
        }

        [UnityTest]
        public IEnumerator SubscriptionPurchaseIsMarkedAsSubscription()
        {
            storefront.Initialize(false);
            yield return StoreWait.Answers();
            PurchaseResult? pending = null;
            storefront.PurchasePending += r => pending = r;

            storefront.Purchase(OneStoreProducts.SubCharAllpass);
            yield return StoreWait.Answers();

            Assert.IsTrue(pending.Value.IsSubscription);
        }
    }
}
#endif
