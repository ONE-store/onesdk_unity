using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// The scenarios a game picks with <see cref="EditorStore"/>: each answers with the status and store code the
    /// device SDK of the chosen store gives.
    /// </summary>
    public class EditorStoreScenarioTests
    {
        OneSdkProducts _catalog;
        EditorStoreState _state;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct { id = "coin_small", kind = ProductKind.Consumable },
                new OneSdkProduct { id = "no_ads", kind = ProductKind.NonConsumable },
                new OneSdkProduct { id = "sub_hopper", kind = ProductKind.Subscription },
            });
            _state = new EditorStoreState();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            EditorStore.Reset();
        }

        EditorNativePurchase Store(int which = 0) => new EditorNativePurchase(() => _catalog, (ProductStore)which, _state);

        static T Answer<T>(System.Action<System.Action<T>> call)
        {
            T result = default;
            call(r => result = r);
            Assert.IsNotNull(result, "the editor store answers at once outside Play");
            return result;
        }

        static PurchaseResult Buy(EditorNativePurchase store, string id, ProductType type = ProductType.Inapp)
        {
            var details = Answer<ProductDetailsResult>(cb => store.QueryProductDetails(new[] { id }, type, cb)).ProductDetails.Single();
            return Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb));
        }

        [TestCase(0, 1, "RESULT_USER_CANCELED", "ONESTORE-1")]
        [TestCase(1, 1, "USER_CANCELED", "GOOGLEPLAY-1")]
        [TestCase(2, -1, "userCancelled", "APPSTORE-userCancelled")]
        public void UserCanceled_AnswersLikeTheStore(int which, int code, string codeName, string errorCode)
        {
            _state.Next = EditorScenario.UserCanceled;

            var result = Buy(Store(which), "coin_small");

            Assert.AreEqual(PurchaseStatus.UserCanceled, result.Status);
            Assert.AreEqual(code, result.StoreCode);
            Assert.AreEqual(codeName, result.StoreCodeName);
            Assert.AreEqual(errorCode, result.ErrorCode);
        }

        [Test]
        public void Next_AppliesToOneRequestOnly()
        {
            var store = Store();
            _state.Next = EditorScenario.UserCanceled;

            Assert.AreEqual(PurchaseStatus.UserCanceled, Buy(store, "coin_small").Status);
            Assert.IsTrue(Buy(store, "coin_small").IsOk);
        }

        [Test]
        public void APurchaseScenario_WaitsForAPurchase()
        {
            var store = Store();
            _state.Next = EditorScenario.UserCanceled;

            Assert.IsTrue(Answer<PurchaseResult>(store.Connect).IsOk);
            Assert.AreEqual(PurchaseStatus.UserCanceled, Buy(store, "coin_small").Status);
        }

        [Test]
        public void ItemAlreadyOwned_EvenWhenNotOwned()
        {
            _state.Next = EditorScenario.ItemAlreadyOwned;

            var result = Buy(Store(), "coin_small");

            Assert.AreEqual(PurchaseStatus.ItemAlreadyOwned, result.Status);
            Assert.AreEqual("ONESTORE-7", result.ErrorCode);
        }

        [TestCase(0, "ONESTORE-1009")]
        [TestCase(1, "GOOGLEPLAY-12")]
        [TestCase(2, "APPSTORE-networkError")]
        public void NetworkError_HitsTheNextRequestOfAnyKind(int which, string errorCode)
        {
            _state.Next = EditorScenario.NetworkError;

            var result = Answer<PurchaseResult>(Store(which).Connect);

            Assert.AreEqual(PurchaseStatus.ServiceUnavailable, result.Status);
            Assert.AreEqual(errorCode, result.ErrorCode);
        }

        [TestCase(0, "ONESTORE-1007")]
        [TestCase(1, "GOOGLEPLAY--1")]
        public void Disconnected_IsServiceUnavailable(int which, string errorCode)
        {
            _state.Next = EditorScenario.Disconnected;

            var result = Answer<PurchasesResult>(cb => Store(which).QueryPurchases(ProductType.Inapp, cb));

            Assert.AreEqual(PurchaseStatus.ServiceUnavailable, result.Status);
            Assert.AreEqual(errorCode, result.ErrorCode);
        }

        [Test]
        public void QueryFails_LeavesAPurchaseAloneAndFailsTheNextQuery()
        {
            var store = Store();
            var details = Answer<ProductDetailsResult>(cb => store.QueryProductDetails(new[] { "coin_small" }, ProductType.Inapp, cb)).ProductDetails.Single();
            _state.Next = EditorScenario.QueryFails;

            Assert.IsTrue(Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb)).IsOk);
            Assert.AreEqual(PurchaseStatus.ServiceUnavailable, Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Status);
        }

        [Test]
        public void QueryFails_FailsTheNextQueryWithCode2()
        {
            _state.Next = EditorScenario.QueryFails;

            var result = Answer<ProductDetailsResult>(cb => Store().QueryProductDetails(new[] { "coin_small" }, ProductType.Inapp, cb));

            Assert.AreEqual(PurchaseStatus.ServiceUnavailable, result.Status);
            Assert.AreEqual("ONESTORE-2", result.ErrorCode);
            CollectionAssert.IsEmpty(result.ProductDetails);
        }

        [Test]
        public void Pending_StaysPendingInQueries()
        {
            var store = Store(1);
            _state.Next = EditorScenario.Pending;

            var bought = Buy(store, "coin_small");

            Assert.IsTrue(bought.IsOk);
            Assert.AreEqual(PurchaseState.Pending, bought.Purchase.State);
            Assert.AreEqual(PurchaseState.Pending, Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases.Single().State);
        }

        [Test]
        public void Own_Unconfirmed_ComesBackFromQueryPurchases()
        {
            _state.Own("coin_small", EditorOwnership.Unconfirmed);

            var owned = Answer<PurchasesResult>(cb => Store().QueryPurchases(ProductType.Inapp, cb)).Purchases.Single();

            Assert.AreEqual("coin_small", owned.ProductId);
            Assert.IsFalse(owned.IsConfirmed);
            Assert.AreEqual(PurchaseState.Purchased, owned.State);
        }

        [TestCase(EditorOwnership.Confirmed, true)]
        [TestCase(EditorOwnership.RenewalCanceled, false)]
        public void Own_Subscription_SetsRenewal(EditorOwnership ownership, bool renewing)
        {
            _state.Own("sub_hopper", ownership);

            var owned = Answer<PurchasesResult>(cb => Store().QueryPurchases(ProductType.Subs, cb)).Purchases.Single();

            Assert.IsTrue(owned.IsConfirmed);
            Assert.AreEqual(renewing, owned.IsAutoRenewing);
        }

        [Test]
        public void Own_AProductNotInTheCatalog_IsLeftOut()
        {
            _state.Own("unknown", EditorOwnership.Confirmed);

            var store = Store();

            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases);
            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases);
        }

        [Test]
        public void Own_AfterTheStoreStarted_StillCounts()
        {
            var store = Store();
            Answer<PurchaseResult>(store.Connect);

            _state.Own("no_ads", EditorOwnership.Confirmed);

            Assert.AreEqual("no_ads", Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases.Single().ProductId);
        }

        [Test]
        public void Own_Again_ChangesThePurchaseAndKeepsItsToken()
        {
            var store = Store();
            _state.Own("sub_hopper", EditorOwnership.Confirmed);
            var before = Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases.Single();

            _state.Own("sub_hopper", EditorOwnership.RenewalCanceled);
            var after = Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases.Single();

            Assert.AreEqual(before.PurchaseToken, after.PurchaseToken);
            Assert.IsFalse(after.IsAutoRenewing);
        }

        [Test]
        public void Own_Expired_TakesTheSubscriptionAway()
        {
            var store = Store();
            _state.Own("sub_hopper", EditorOwnership.Confirmed);
            Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb));

            _state.Own("sub_hopper", EditorOwnership.Expired);

            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases);
        }

        [Test]
        public void LaunchManageSubscription_RemembersWhatItOpened()
        {
            var store = Store();
            _state.Own("sub_hopper", EditorOwnership.Confirmed);
            var subscription = Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases.Single();

            store.LaunchManageSubscription(subscription);
            Assert.AreEqual("sub_hopper", _state.LastManaged);

            store.LaunchManageSubscription(null);
            Assert.IsNull(_state.LastManaged, "the list");
        }

        [Test]
        public void Delay_IsIgnoredOutsidePlay()
        {
            _state.Delay = 5f;

            Answer<PurchaseResult>(Store().Connect);
        }

        [Test]
        public void PublicApi_DrivesTheSharedState()
        {
            EditorStore.Next(EditorScenario.UserCanceled);
            EditorStore.Delay = 2f;
            EditorStore.Own("no_ads");

            Assert.AreEqual(EditorScenario.UserCanceled, EditorStore.State.Next);
            Assert.AreEqual(2f, EditorStore.Delay);

            EditorStore.Reset();

            Assert.IsNull(EditorStore.State.Next);
            Assert.AreEqual(0f, EditorStore.Delay);
            var store = new EditorNativePurchase(() => _catalog, ProductStore.OneStore, EditorStore.State);
            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases);
        }
    }
}
