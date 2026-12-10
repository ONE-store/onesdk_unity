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
        sealed class FakeNativeOneStore : INativeOneStore
        {
            public readonly List<string> Calls = new List<string>();
            public bool OneStore = true;
            public string LicenseKey;
            public Action<LicenseResult> PendingLicense;
            public Action<OneStoreResult> PendingScreen;
            public Action<PurchaseResult> PendingPurchase;
            public Action<PurchaseResult, string> PendingStoreCode;

            public bool HasOneStoreExtensions => OneStore;
            public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
            {
                Calls.Add($"manageRecurringProduct {autoPurchase.PurchaseToken} {action}");
                PendingPurchase = callback;
            }
            public void FetchStoreCode(Action<PurchaseResult, string> callback) { Calls.Add("fetchStoreCode"); PendingStoreCode = callback; }
            public string DeveloperPayload(PurchaseData purchase) { Calls.Add("developerPayload"); return "payload"; }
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

        FakeNativeOneStore _native;
        OneStoreExtensions _extensions;
        OneSdkSettings _settings;

        static void ResetOneSdk()
            => typeof(OneSdk).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        [SetUp]
        public void SetUp()
        {
            ResetOneSdk();
            MainThreadDispatcher.Drain();
            OneSdk.Native = new NoopNativeOneSdk();
            _native = new FakeNativeOneStore();
            OneStoreNative.Instance = _native;
            _extensions = new OneStoreExtensions(_native);
            _settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            OneSdk.SettingsSource = () => _settings;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
            OneStoreNative.Instance = null;
            ResetOneSdk();
            MainThreadDispatcher.Drain();
        }

        static PurchaseData Bought(string token = "token-1") => new PurchaseData { ProductId = "coin_pack_small", ProductType = ProductType.Inapp, PurchaseToken = token };

        [Test]
        public void TheEditorHasOneStoreExtensions_OnlyFromTheEditorStoreOfAOneStoreBuild()
        {
            try
            {
                EditorStore.Enabled = false;
                OneStoreNative.Instance = null;
                Assert.IsNull(OneSdk.Purchase.GetExtensions<OneStoreExtensions>(), "with the editor store off, like a Google Play build");

                EditorStore.Enabled = true;
                OneStoreNative.Instance = null;
                var oneStoreBuild = OneSdkProducts.CurrentStore == ProductStore.OneStore;
                Assert.AreEqual(oneStoreBuild, OneSdk.Purchase.GetExtensions<OneStoreExtensions>() != null,
                    "the editor store answers the ONE store extensions only when the build's store is ONE store");
            }
            finally
            {
                EditorStore.Enabled = true;
                OneStoreNative.Instance = null;
            }
        }

        [Test]
        public void OneStoreExtensionsAreNullForAnotherStore()
        {
            _native.OneStore = false;
            Assert.IsNull(OneSdk.Purchase.GetExtensions<OneStoreExtensions>());
        }

        [Test]
        public void OneStoreExtensionsForwardAndDispatch()
        {
            var extensions = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            string storeCode = null;

            extensions.FetchStoreCode((_, code) => storeCode = code);
            _native.PendingStoreCode(new PurchaseResult(), "MKT_ONE");
            Assert.AreEqual("payload", extensions.DeveloperPayload(Bought()));

            Assert.IsNull(storeCode, "a Java thread must not run game code");
            MainThreadDispatcher.Drain();
            Assert.AreEqual("MKT_ONE", storeCode);
            CollectionAssert.AreEqual(new[] { "fetchStoreCode", "developerPayload" }, _native.Calls);
        }

        [Test]
        public void ManageRecurringProductForwardsAndDispatches()
        {
            var extensions = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            PurchaseResult result = null;
#pragma warning disable 618 // Auto is obsolete for new products; existing ones are still managed.
            var purchase = new PurchaseData { ProductId = "monthly_pass", ProductType = ProductType.Auto, PurchaseToken = "token-m" };
#pragma warning restore 618

            extensions.ManageRecurringProduct(purchase, RecurringAction.Cancel, r => result = r);
            _native.PendingPurchase(new PurchaseResult { Status = PurchaseStatus.Ok, Purchase = purchase });

            Assert.IsNull(result, "a Java thread must not run game code");
            MainThreadDispatcher.Drain();
            Assert.AreEqual(PurchaseStatus.Ok, result.Status);
            Assert.AreSame(purchase, result.Purchase);
            CollectionAssert.AreEqual(new[] { "manageRecurringProduct token-m Cancel" }, _native.Calls);
            Assert.Throws<ArgumentNullException>(() => extensions.ManageRecurringProduct(null, RecurringAction.Cancel, null));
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
        public void WithOnlyTheLicenseCheckerOn_LicenseAndScreensReachJava_ButMonthlyAndStoreCodeAnswerModuleNotInstalled()
        {
            // 결제 모듈을 끄고 라이선스만 켠 원스토어 빌드: 확장은 라이선스 확인에 필요하니 그대로 있고, configure 가 필요한
            // 월정액 관리 · 스토어 코드만 결제 호출처럼 ModuleNotInstalled 로 답한다.
            var serialized = new UnityEditor.SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.EnableInAppPurchasingProperty).boolValue = false;
            serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            OneSdk.AnswerSwitchedOffPurchase = true; // as on an Android player
            OneSdk.Initialize();

            var extensions = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            Assert.IsNotNull(extensions, "the license check needs them");
#pragma warning disable 618 // Auto is obsolete for new products; existing ones are still managed.
            var monthly = new PurchaseData { ProductId = "monthly_pass", ProductType = ProductType.Auto, PurchaseToken = "token-m" };
#pragma warning restore 618
            var purchases = new List<PurchaseResult>();
            var storeCode = "unset";

            extensions.ManageRecurringProduct(monthly, RecurringAction.Cancel, purchases.Add);
            extensions.FetchStoreCode((result, code) => { purchases.Add(result); storeCode = code; });
            extensions.FetchStoreCode(null);
            Assert.IsEmpty(purchases, "answered in a later frame, not inside the call");
            MainThreadDispatcher.Drain();
            MainThreadDispatcher.Drain();

            CollectionAssert.AreEqual(new[] { "manageRecurringProduct", "fetchStoreCode" }, purchases.ConvertAll(r => r.Operation), "each callback once");
            foreach (var result in purchases)
            {
                Assert.AreEqual(PurchaseStatus.ModuleNotInstalled, result.Status, result.ToString());
                Assert.AreEqual("ONESDK-MODULE_NOT_INSTALLED", result.ErrorCode, result.ToString());
            }

            Assert.IsNull(storeCode);
            Assert.Throws<ArgumentNullException>(() => extensions.ManageRecurringProduct(null, RecurringAction.Cancel, null));

            extensions.QueryLicense(_ => { });
            extensions.StrictQueryLicense(_ => { });
            extensions.LaunchSignInFlow(_ => { });
            extensions.LaunchUpdateOrInstallFlow(_ => { });
            Assert.AreEqual("payload", extensions.DeveloperPayload(monthly));
            Assert.AreEqual(StoreType.Vending, extensions.StoreType());
            CollectionAssert.AreEqual(
                new[] { "queryLicense", "strictQueryLicense", "launchSignInFlow", "launchUpdateOrInstallFlow", "developerPayload", "storeType" },
                _native.Calls, "only the calls that need purchase configured stay in C#");
            Assert.AreEqual(_settings.LicenseKey, _native.LicenseKey);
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
        public void ExtensionsOfTheOtherStoreAreNotInThisBuild()
        {
            Assert.IsNull(Type.GetType("OneStoreCorp.Sdk.Purchase.GooglePlayExtensions, OneStoreCorp.Sdk.Purchase.GooglePlay"),
                "a ONE store build must not contain the Google Play assembly");
        }

        [Test]
        public void RecurringActionMapsToTheJavaNames()
        {
            Assert.AreEqual("CANCEL", JavaEnum.ToJavaName(RecurringAction.Cancel));
            Assert.AreEqual("REACTIVATE", JavaEnum.ToJavaName(RecurringAction.Reactivate));
        }

        [Test]
        public void StoreTypeKeepsTheJavaOrder()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, new[] { (int)StoreType.Unknown, (int)StoreType.OneStore, (int)StoreType.Vending, (int)StoreType.Etc });
        }
    }
}
