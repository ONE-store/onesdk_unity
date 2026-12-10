using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneStoreExtensionsTests
    {
        /// <summary>Records the ONE store-only calls and holds each callback until the test delivers it.</summary>
        sealed class FakeNativePurchase : INativePurchase
        {
            public readonly List<string> Calls = new List<string>();
            public string LicenseKey;
            public Action<LicenseResult> PendingLicense;
            public Action<OneStoreResult> PendingScreen;

            public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) { }
            public void Connect(Action<PurchaseResult> callback) { }
            public void Disconnect() { }
            public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback) { }
            public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) { }
            public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) { }
            public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) { }
            public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) { }
            public bool HasOneStoreExtensions => true;
            public void LaunchManageSubscription(PurchaseData purchase) { }
            public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback) { }
            public void FetchStoreCode(Action<PurchaseResult, string> callback) { }
            public string DeveloperPayload(PurchaseData purchase) => null;

            public void LaunchSignInFlow(Action<OneStoreResult> callback) { Calls.Add("launchSignInFlow"); PendingScreen = callback; }
            public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) { Calls.Add("launchUpdateOrInstallFlow"); PendingScreen = callback; }
            public StoreType StoreType() { Calls.Add("storeType"); return global::OneStoreCorp.Sdk.Purchase.StoreType.Vending; }
            public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback)
            {
                Calls.Add(strict ? "strictQueryLicense" : "queryLicense");
                LicenseKey = publicKey;
                PendingLicense = callback;
            }
        }

        FakeNativePurchase _native;
        OneStoreExtensions _extensions;
        OneStoreSettings _settings;

        static void ResetOneSdk()
            => typeof(OneSdk).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        [SetUp]
        public void SetUp()
        {
            ResetOneSdk();
            MainThreadDispatcher.Drain();
            OneSdk.Native = new NoopNativeOneSdk();
            _native = new FakeNativePurchase();
            _extensions = new OneStoreExtensions(_native);
            _settings = ScriptableObject.CreateInstance<OneStoreSettings>();
            OneSdk.SettingsSource = () => _settings;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
            ResetOneSdk();
        }

        [Test]
        public void TheEditorHasNoOneStoreExtensions()
        {
            Assert.IsNull(OneSdk.Purchase.OneStoreExtensions, "the editor's store is not ONE store, like a Google Play build");
        }

        [Test]
        public void LicenseChecksCarryTheKeyThatInitRead()
        {
            OneSdk.Initialize();

            _extensions.QueryLicense(_ => { });
            Assert.AreEqual(_settings.LicenseKey, _native.LicenseKey);

            _extensions.StrictQueryLicense(_ => { });
            CollectionAssert.AreEqual(new[] { "queryLicense", "strictQueryLicense" }, _native.Calls);
        }

        [Test]
        public void BeforeInitTheLicenseCheckHasNoKey()
        {
            _extensions.QueryLicense(_ => { });

            Assert.IsNull(_native.LicenseKey, "Java answers DeveloperError to a missing key; nothing is made up here");
        }

        [Test]
        public void LicenseResultsArriveOnTheMainThreadOnce()
        {
            var results = new List<LicenseResult>();
            _extensions.StrictQueryLicense(results.Add);
            _native.PendingLicense(new LicenseResult { Status = LicenseStatus.Licensed });
            Assert.IsEmpty(results, "a Java thread must not run game code");

            MainThreadDispatcher.Drain();
            MainThreadDispatcher.Drain();
            Assert.AreEqual(1, results.Count);
            Assert.IsTrue(results[0].IsLicensed);
        }

        [Test]
        public void ScreensAreForwardedAndAnsweredOnTheMainThreadOnce()
        {
            var results = new List<OneStoreResult>();

            _extensions.LaunchSignInFlow(results.Add);
            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.Ok, Operation = "launchSignInFlow" });
            Assert.IsEmpty(results, "a Java thread must not run game code");
            MainThreadDispatcher.Drain();

            _extensions.LaunchUpdateOrInstallFlow(null);
            _native.PendingScreen(new OneStoreResult { Status = OneStoreStatus.UserCanceled });
            Assert.DoesNotThrow(MainThreadDispatcher.Drain, "a null callback is allowed");

            Assert.AreEqual(1, results.Count);
            Assert.IsTrue(results[0].IsOk);
            Assert.AreEqual(StoreType.Vending, _extensions.StoreType());
            CollectionAssert.AreEqual(new[] { "launchSignInFlow", "launchUpdateOrInstallFlow", "storeType" }, _native.Calls);
        }

        [Test]
        public void EveryJavaLicenseStatusHasTheCSharpMemberOfTheSamePosition()
        {
            string[] java = { "LICENSED", "NOT_LICENSED", "USER_CANCELED", "STORE_ACTION_REQUIRED", "SERVICE_UNAVAILABLE", "DEVELOPER_ERROR", "ERROR" };
            var values = (LicenseStatus[])Enum.GetValues(typeof(LicenseStatus));
            Assert.AreEqual(java.Length, values.Length);
            for (var i = 0; i < values.Length; i++)
            {
                Assert.AreEqual(values[i], JavaEnum.Parse(java[i], LicenseStatus.Error), java[i]);
            }
        }

        [Test]
        public void EveryJavaOneStoreStatusHasTheCSharpMemberOfTheSamePosition()
        {
            string[] java = { "OK", "USER_CANCELED", "STORE_ACTION_REQUIRED", "SERVICE_UNAVAILABLE", "DEVELOPER_ERROR", "ERROR" };
            var values = (OneStoreStatus[])Enum.GetValues(typeof(OneStoreStatus));
            Assert.AreEqual(java.Length, values.Length);
            for (var i = 0; i < values.Length; i++)
            {
                Assert.AreEqual(values[i], JavaEnum.Parse(java[i], OneStoreStatus.Error), java[i]);
            }
        }

        [Test]
        public void StoreTypeKeepsTheJavaOrder()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, new[] { (int)StoreType.Unknown, (int)StoreType.OneStore, (int)StoreType.Vending, (int)StoreType.Etc });
        }
    }
}
