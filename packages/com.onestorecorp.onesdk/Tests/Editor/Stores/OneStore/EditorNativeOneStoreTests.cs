using System;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// The editor ONE store: its extensions answer in the editor, and a sign-in or update the store asks for goes through
    /// the same screen-then-retry path as on a device.
    /// </summary>
    public class EditorNativeOneStoreTests
    {
        OneSdkProducts _catalog;
        EditorStoreState _state;
        EditorNativePurchase _store;
        EditorNativeOneStore _oneStore;
        INativeOneStore _savedOneStore;
        Func<ResultBase, Action<bool>, bool> _savedScreen;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct { id = "coin_small", kind = ProductKind.Consumable },
                new OneSdkProduct { id = "a500", kind = ProductKind.Subscription, oneStoreMonthly = true },
            });
            _state = new EditorStoreState();
            _store = new EditorNativePurchase(() => _catalog, ProductStore.OneStore, _state);
            _oneStore = new EditorNativeOneStore(_state);
            _savedOneStore = OneStoreNative.Instance;
            OneStoreNative.Instance = _oneStore;
            _savedScreen = OneSdkPurchase.StoreActionScreen;
            OneSdkPurchase.StoreActionScreen = OneStoreRecovery.Show;
            MainThreadDispatcher.Drain();
        }

        [TearDown]
        public void TearDown()
        {
            OneStoreNative.Instance = _savedOneStore;
            OneSdkPurchase.StoreActionScreen = _savedScreen;
            Object.DestroyImmediate(_catalog);
            MainThreadDispatcher.Drain();
        }

        static T Answer<T>(Action<Action<T>> call)
        {
            T result = default;
            call(r => result = r);
            for (var i = 0; i < 10; i++)
            {
                MainThreadDispatcher.Drain();
            }

            Assert.IsNotNull(result, "answered");
            return result;
        }

        ProductDetails Details(string id, ProductType type)
            => Answer<ProductDetailsResult>(cb => _store.QueryProductDetails(new[] { id }, type, cb)).ProductDetails.Single();

        OneSdkPurchase Facade(bool autoHandle) => new OneSdkPurchase(_store) { AutoHandleLoginAndUpdate = autoHandle };

        [Test]
        public void TheExtensionsAreThere()
        {
            Assert.IsTrue(_oneStore.HasOneStoreExtensions);
            Assert.AreEqual(StoreType.OneStore, _oneStore.StoreType());
            Assert.IsNotNull(OneSdk.Purchase.GetExtensions<OneStoreExtensions>());
        }

        [TestCase(EditorScreen.Succeed, OneStoreStatus.Ok)]
        [TestCase(EditorScreen.Cancel, OneStoreStatus.UserCanceled)]
        [TestCase(EditorScreen.Fail, OneStoreStatus.ServiceUnavailable)]
        public void SignInScreen_EndsAsChosen(EditorScreen screen, OneStoreStatus status)
        {
            _state.NextScreen = screen;

            Assert.AreEqual(status, Answer<OneStoreResult>(_oneStore.LaunchSignInFlow).Status);
            Assert.AreEqual(OneStoreStatus.Ok, Answer<OneStoreResult>(_oneStore.LaunchSignInFlow).Status, "the choice is used once");
        }

        [Test]
        public void NeedLogin_AsksForTheSignIn()
        {
            _state.Next = EditorScenario.NeedLogin;

            var result = Answer<PurchaseResult>(cb => _store.Purchase(new PurchaseParams(Details("coin_small", ProductType.Inapp)), cb));

            Assert.AreEqual(PurchaseStatus.StoreActionRequired, result.Status);
            Assert.AreEqual(10, result.StoreCode);
            Assert.AreEqual("RESULT_NEED_LOGIN", result.StoreCodeName);
            Assert.AreEqual("ONESTORE-10", result.ErrorCode);
        }

        [Test]
        public void NeedLogin_ThenSignIn_RetriesThePurchase()
        {
            var details = Details("coin_small", ProductType.Inapp);
            _state.Next = EditorScenario.NeedLogin;
            _state.NextScreen = EditorScreen.Succeed;

            var result = Answer<PurchaseResult>(cb => Facade(true).Purchase(new PurchaseParams(details), cb));

            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(1, _state.ScreensShown);
            Assert.AreEqual("coin_small", result.Purchase.ProductId);
        }

        [Test]
        public void NeedLogin_ThenCancel_EndsWithTheStoreAction()
        {
            var details = Details("coin_small", ProductType.Inapp);
            _state.Next = EditorScenario.NeedLogin;
            _state.NextScreen = EditorScreen.Cancel;

            var result = Answer<PurchaseResult>(cb => Facade(true).Purchase(new PurchaseParams(details), cb));

            Assert.AreEqual(PurchaseStatus.StoreActionRequired, result.Status);
            Assert.AreEqual(10, result.StoreCode);
            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => _store.QueryPurchases(ProductType.Inapp, cb)).Purchases);
        }

        [Test]
        public void NeedUpdate_ThenInstall_RetriesTheQuery()
        {
            _state.Own("coin_small", EditorOwnership.Unconfirmed);
            _state.Next = EditorScenario.NeedUpdate;

            var result = Answer<PurchasesResult>(cb => Facade(true).QueryPurchases(ProductType.Inapp, cb));

            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(1, _state.ScreensShown);
            Assert.AreEqual(1, result.Purchases.Count);
        }

        [Test]
        public void WithAutoHandleOff_NoScreenIsShown()
        {
            _state.Next = EditorScenario.NeedUpdate;

            var result = Answer<PurchasesResult>(cb => Facade(false).QueryPurchases(ProductType.Inapp, cb));

            Assert.AreEqual(PurchaseStatus.StoreActionRequired, result.Status);
            Assert.AreEqual(11, result.StoreCode);
            Assert.AreEqual(0, _state.ScreensShown);
        }

        [Test]
        public void NeedLogin_IsOnlyAOneStoreScenario()
        {
            var googlePlay = new EditorNativePurchase(() => _catalog, ProductStore.GooglePlay, _state);
            _state.Next = EditorScenario.NeedLogin;

            Assert.IsTrue(Answer<PurchasesResult>(cb => googlePlay.QueryPurchases(ProductType.Inapp, cb)).IsOk);
        }

#pragma warning disable 618 // Auto marks ONE store monthly products.
        [Test]
        public void ManageRecurringProduct_CancelsAndReactivates()
        {
            _state.Own("a500", EditorOwnership.Confirmed);
            var monthly = Answer<PurchasesResult>(cb => _store.QueryPurchases(ProductType.Auto, cb)).Purchases.Single();

            Assert.IsTrue(Answer<PurchaseResult>(cb => _oneStore.ManageRecurringProduct(monthly, RecurringAction.Cancel, cb)).IsOk);
            Assert.IsFalse(Answer<PurchasesResult>(cb => _store.QueryPurchases(ProductType.Auto, cb)).Purchases.Single().IsAutoRenewing);

            Assert.IsTrue(Answer<PurchaseResult>(cb => _oneStore.ManageRecurringProduct(monthly, RecurringAction.Reactivate, cb)).IsOk);
            Assert.IsTrue(Answer<PurchasesResult>(cb => _store.QueryPurchases(ProductType.Auto, cb)).Purchases.Single().IsAutoRenewing);
        }
#pragma warning restore 618

        [Test]
        public void ManageRecurringProduct_OfAPurchaseNotOwned_IsItemNotOwned()
        {
            var result = Answer<PurchaseResult>(cb => _oneStore.ManageRecurringProduct(new PurchaseData { PurchaseToken = "elsewhere" }, RecurringAction.Cancel, cb));

            Assert.AreEqual(PurchaseStatus.ItemNotOwned, result.Status);
            Assert.AreEqual("ONESTORE-8", result.ErrorCode);
        }

        [Test]
        public void FetchStoreCode_GivesACode()
        {
            PurchaseResult result = null;
            string code = null;
            _oneStore.FetchStoreCode((r, c) => { result = r; code = c; });

            Assert.IsTrue(result.IsOk);
            Assert.IsFalse(string.IsNullOrEmpty(code));
        }

        [Test]
        public void DeveloperPayload_ComesFromThePurchaseOptions()
        {
            var parameters = new PurchaseParams(Details("coin_small", ProductType.Inapp))
            {
                StoreOptions = new OneStorePurchaseOptions { DeveloperPayload = "order-42" },
            };
            var bought = Answer<PurchaseResult>(cb => _store.Purchase(parameters, cb));

            Assert.AreEqual("order-42", _oneStore.DeveloperPayload(bought.Purchase));
        }

        [TestCase(null, LicenseStatus.Licensed, -1, null)]
        [TestCase(EditorScenario.NotLicensed, LicenseStatus.NotLicensed, -1, "ONESTORE-ALC-NOT_LICENSED")]
        [TestCase(EditorScenario.LicenseFails, LicenseStatus.ServiceUnavailable, 2, "ONESTORE-ALC-2")]
        [TestCase(EditorScenario.NeedLogin, LicenseStatus.StoreActionRequired, 10, "ONESTORE-ALC-10")]
        [TestCase(EditorScenario.NeedUpdate, LicenseStatus.StoreActionRequired, 11, "ONESTORE-ALC-11")]
        public void QueryLicense_EndsAsChosen(EditorScenario? scenario, LicenseStatus status, int storeCode, string errorCode)
        {
            _state.Next = scenario;

            var result = Answer<LicenseResult>(cb => _oneStore.QueryLicense(false, "key", cb));

            Assert.AreEqual(status, result.Status);
            Assert.AreEqual("onestore", result.Store);
            Assert.AreEqual(storeCode, result.StoreCode);
            Assert.AreEqual(errorCode, result.ErrorCode, "the device SDK's license error code");
        }

        [Test]
        public void QueryLicense_NeedLogin_IsNotRetriedForTheGame()
        {
            _state.Next = EditorScenario.NeedLogin;

            var first = Answer<LicenseResult>(cb => _oneStore.QueryLicense(true, "key", cb));
            var second = Answer<LicenseResult>(cb => _oneStore.QueryLicense(true, "key", cb));

            Assert.AreEqual("RESULT_NEED_LOGIN", first.StoreCodeName);
            Assert.AreEqual(0, _state.ScreensShown, "no sign-in screen of its own: the game shows it");
            Assert.AreEqual(LicenseStatus.Licensed, second.Status, "the scenario is used once");
        }

        [TestCase(EditorScreen.Succeed, OneStoreStatus.Ok)]
        [TestCase(EditorScreen.Cancel, OneStoreStatus.UserCanceled)]
        public void QueryLicense_NeedLogin_ThenTheGameSignsIn(EditorScreen screen, OneStoreStatus signIn)
        {
            _state.Next = EditorScenario.NeedLogin;
            _state.NextScreen = screen;

            Answer<LicenseResult>(cb => _oneStore.QueryLicense(false, "key", cb));
            var shown = Answer<OneStoreResult>(cb => _oneStore.LaunchSignInFlow(cb));
            var again = Answer<LicenseResult>(cb => _oneStore.QueryLicense(false, "key", cb));

            Assert.AreEqual(signIn, shown.Status);
            Assert.AreEqual(LicenseStatus.Licensed, again.Status);
        }

        [Test]
        public void PublicNext_TakesTheScreenToo()
        {
            try
            {
                EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Cancel);

                Assert.AreEqual(EditorScenario.NeedLogin, EditorStore.State.Next);
                Assert.AreEqual(EditorScreen.Cancel, EditorStore.State.NextScreen);
            }
            finally
            {
                EditorStore.Reset();
            }
        }
    }
}
