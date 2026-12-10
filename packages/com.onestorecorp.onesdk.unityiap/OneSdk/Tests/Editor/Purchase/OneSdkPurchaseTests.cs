using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkPurchaseTests
    {
        /// <summary>Records calls and holds each callback until the test delivers it.</summary>
        sealed class FakeNativePurchase : INativePurchase
        {
            public readonly List<string> Calls = new List<string>();
            public string ConfiguredKey;
            public Action<PurchasesResult> PurchasesUpdated;
            public Action<PurchaseResult> PendingPurchase;
            public Action<PurchasesResult> PendingPurchases;
            public Action<ProductDetailsResult> PendingProducts;
            public Action<PurchaseResult, string> PendingStoreCode;
            public bool OneStore = true;
            public PurchaseParams LastParams;

            public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated)
            {
                Calls.Add("configure");
                ConfiguredKey = publicKey;
                PurchasesUpdated = onPurchasesUpdated;
            }

            public void Connect(Action<PurchaseResult> callback) { Calls.Add("connect"); PendingPurchase = callback; }
            public void Disconnect() => Calls.Add("disconnect");
            public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
            {
                Calls.Add($"queryProductDetails {type} {string.Join(",", productIds)}");
                PendingProducts = callback;
            }
            public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
            {
                Calls.Add("purchase " + purchaseParams.ProductDetails.ProductId);
                LastParams = purchaseParams;
                PendingPurchase = callback;
            }
            public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) { Calls.Add("consume " + purchase.PurchaseToken); PendingPurchase = callback; }
            public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) { Calls.Add("acknowledge " + purchase.PurchaseToken); PendingPurchase = callback; }
            public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) { Calls.Add("queryPurchases " + type); PendingPurchases = callback; }

            public bool HasOneStoreExtensions => OneStore;
            public void LaunchManageSubscription(PurchaseData purchase) => Calls.Add("launchManageSubscription " + (purchase?.ProductId ?? "all"));
            public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
            {
                Calls.Add($"manageRecurringProduct {autoPurchase.PurchaseToken} {action}");
                PendingPurchase = callback;
            }
            public void FetchStoreCode(Action<PurchaseResult, string> callback) { Calls.Add("fetchStoreCode"); PendingStoreCode = callback; }
            public string DeveloperPayload(PurchaseData purchase) { Calls.Add("developerPayload"); return "payload"; }
            public void LaunchSignInFlow(Action<OneStoreResult> callback) => Calls.Add("launchSignInFlow");
            public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) => Calls.Add("launchUpdateOrInstallFlow");
            public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.Unknown;
            public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback) => Calls.Add("queryLicense");
        }

        FakeNativePurchase _native;
        OneStoreSettings _settings;

        [SetUp]
        public void SetUp()
        {
            ResetOneSdk();
            OneSdk.Native = new NoopNativeOneSdk();
            _native = new FakeNativePurchase();
            OneSdk.Purchase.Native = _native;
            _settings = ScriptableObject.CreateInstance<OneStoreSettings>();
            OneSdk.SettingsSource = () => _settings;
            MainThreadDispatcher.Drain();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
            ResetOneSdk();
            MainThreadDispatcher.Drain();
        }

        static void ResetOneSdk()
            => typeof(OneSdk).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);

        static PurchaseData Bought(string token = "token-1") => new PurchaseData { ProductId = "coin_pack_small", ProductType = ProductType.Inapp, PurchaseToken = token };

        [Test]
        public void AFailureKeepsItsHintWhenDelivered()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Connect(r => received = r);

            _native.PendingPurchase(new PurchaseResult { Status = PurchaseStatus.Error, StoreCode = 12, Hint = "Check the app signature." });
            MainThreadDispatcher.Drain();

            Assert.AreEqual("Check the app signature.", received.Hint);
        }

        [Test]
        public void ASuccessCarriesNoHint()
        {
            PurchaseResult received = null;
            OneSdk.Purchase.Connect(r => received = r);

            _native.PendingPurchase(new PurchaseResult { Status = PurchaseStatus.Ok, Operation = "connect" });
            MainThreadDispatcher.Drain();

            Assert.IsNull(received.Hint);
        }

        [Test]
        public void CallbacksArriveOnTheMainThreadOnce()
        {
            var received = new List<PurchaseResult>();
            OneSdk.Purchase.Connect(received.Add);

            _native.PendingPurchase(new PurchaseResult { Status = PurchaseStatus.Ok, Operation = "connect" });
            Assert.AreEqual(0, received.Count, "a Java thread must not run game code");

            MainThreadDispatcher.Drain();
            MainThreadDispatcher.Drain();
            Assert.AreEqual(1, received.Count);
            Assert.IsTrue(received[0].IsOk);
        }

        [Test]
        public void EachCallIsForwardedToTheJavaSide()
        {
            var details = new ProductDetails { ProductId = "coin_pack_small", Type = ProductType.Inapp };
            OneSdk.Purchase.QueryProductDetails(new[] { "coin_pack_small", "coin_pack_large" }, ProductType.Inapp, null);
            OneSdk.Purchase.Purchase(new PurchaseParams(details) { OneStoreOptions = new OneStorePurchaseOptions { DeveloperPayload = "order-7" } }, null);
            OneSdk.Purchase.Consume(Bought("t1"), null);
            OneSdk.Purchase.Acknowledge(Bought("t2"), null);
            OneSdk.Purchase.QueryPurchases(ProductType.Subs, null);
            OneSdk.Purchase.Disconnect();

            CollectionAssert.AreEqual(new[]
            {
                "queryProductDetails Inapp coin_pack_small,coin_pack_large",
                "purchase coin_pack_small",
                "consume t1",
                "acknowledge t2",
                "queryPurchases Subs",
                "disconnect",
            }, _native.Calls);
            Assert.AreEqual("order-7", _native.LastParams.OneStoreOptions.DeveloperPayload);
        }

        [Test]
        public void ANullCallbackIsAllowed()
        {
            OneSdk.Purchase.QueryPurchases(ProductType.Inapp, null);
            _native.PendingPurchases(new PurchasesResult());
            Assert.DoesNotThrow(MainThreadDispatcher.Drain);
        }

        [Test]
        public void MissingArgumentsAreRejectedBeforeJava()
        {
            Assert.Throws<ArgumentException>(() => OneSdk.Purchase.Purchase(null, _ => { }));
            Assert.Throws<ArgumentException>(() => OneSdk.Purchase.Purchase(new PurchaseParams(null), _ => { }));
            Assert.Throws<ArgumentNullException>(() => OneSdk.Purchase.Consume(null, _ => { }));
            Assert.Throws<ArgumentNullException>(() => OneSdk.Purchase.Acknowledge(null, _ => { }));
            CollectionAssert.IsEmpty(_native.Calls);
        }

        [Test]
        public void SubscriptionUpdateCarriesTheOldPurchaseAndMode()
        {
            var parameters = new PurchaseParams(new ProductDetails { ProductId = "sub_char_allpass", Type = ProductType.Subs })
                .SubscriptionUpdate(Bought("old"), ReplacementMode.ChargeProratedPrice);

            Assert.AreEqual("old", parameters.OldPurchase.PurchaseToken);
            Assert.AreEqual(ReplacementMode.ChargeProratedPrice, parameters.ReplacementMode);
        }

        [Test]
        public void ConfigureRunsOnceAfterInitWithTheLicenseKeyAndRaisesPurchasesUpdated()
        {
            OneSdk.ConfigurePurchase(_settings);
            CollectionAssert.IsEmpty(_native.Calls, "not before init");

            OneSdk.Initialize();
            OneSdk.ConfigurePurchase(_settings);
            OneSdk.ConfigurePurchase(_settings);
            CollectionAssert.AreEqual(new[] { "configure" }, _native.Calls);
            Assert.AreEqual(_settings.LicenseKey, _native.ConfiguredKey);

            var updates = new List<PurchasesResult>();
            OneSdk.Purchase.PurchasesUpdated += updates.Add;
            _native.PurchasesUpdated(new PurchasesResult { Purchases = { Bought() } });
            MainThreadDispatcher.Drain();
            Assert.AreEqual(1, updates.Count);
            Assert.AreEqual("token-1", updates[0].Purchases[0].PurchaseToken);
        }

        sealed class FailingOnceNativeOneSdk : INativeOneSdk
        {
            bool _failed;

            public void Initialize()
            {
                if (!_failed)
                {
                    _failed = true;
                    throw new InvalidOperationException("not yet");
                }
            }
        }

        [Test]
        public void AnInitRetriedAfterAFailureConfiguresPurchase()
        {
            OneSdk.Native = new FailingOnceNativeOneSdk();
            LogAssert.Expect(LogType.Error, "ONE SDK: [OneSdk] ONE SDK could not be started: not yet");

            OneSdk.Initialize();
            CollectionAssert.IsEmpty(_native.Calls, "not configured while ONE SDK is not started");

            OneSdk.Initialize();
            CollectionAssert.AreEqual(new[] { "configure" }, _native.Calls);
            Assert.AreEqual(_settings.LicenseKey, _native.ConfiguredKey);
        }

        [Test]
        public void ConfigureIsSkippedWhenThePurchaseModuleIsOff()
        {
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneStoreSettings.EnableInAppPurchasingProperty).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            OneSdk.Initialize();
            OneSdk.ConfigurePurchase(_settings);
            OneSdk.ConfigurePurchase(null);

            CollectionAssert.IsEmpty(_native.Calls);
        }

        [Test]
        public void OneStoreExtensionsAreNullForAnotherStore()
        {
            _native.OneStore = false;
            Assert.IsNull(OneSdk.Purchase.OneStoreExtensions);
        }

        [Test]
        public void ManageSubscriptionIsAPurchaseCall()
        {
            // 구독 관리 화면은 ONE store 확장이 아니라 OneSdk.Purchase 의 공통 호출이다
            OneSdk.Purchase.LaunchManageSubscription();
            OneSdk.Purchase.LaunchManageSubscription(Bought());

            CollectionAssert.AreEqual(new[] { "launchManageSubscription all", "launchManageSubscription coin_pack_small" },
                _native.Calls.FindAll(c => c.StartsWith("launchManageSubscription")));
        }

        [Test]
        public void OneStoreExtensionsForwardAndDispatch()
        {
            var extensions = OneSdk.Purchase.OneStoreExtensions;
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
            var extensions = OneSdk.Purchase.OneStoreExtensions;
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
        public void TheEditorAnswersEveryCallAsNotSupported()
        {
            ResetOneSdk();
            PurchaseResult result = null;
            OneSdk.Purchase.Connect(r => result = r);
            MainThreadDispatcher.Drain();

            Assert.AreEqual(PurchaseStatus.FeatureNotSupported, result.Status);
            Assert.IsNull(OneSdk.Purchase.OneStoreExtensions);
        }
    }

    public class JavaEnumTests
    {
        /// <summary>com.onestorecorp.onesdk.purchase.api.PurchaseStatus of ONE SDK 0.1.0, in declaration order.</summary>
        static readonly string[] JavaPurchaseStatus =
        {
            "OK", "USER_CANCELED", "ITEM_ALREADY_OWNED", "ITEM_NOT_OWNED", "ITEM_UNAVAILABLE", "PURCHASE_IN_PROGRESS",
            "PURCHASE_NOT_ALLOWED", "FEATURE_NOT_SUPPORTED", "PAYMENT_FAILED", "STORE_ACTION_REQUIRED", "SERVICE_UNAVAILABLE",
            "SIGNATURE_INVALID", "DEVELOPER_ERROR", "ERROR", "MODULE_NOT_INSTALLED", "NOT_INITIALIZED",
        };

        [Test]
        public void EveryJavaPurchaseStatusHasTheCSharpMemberOfTheSamePosition()
        {
            var values = (PurchaseStatus[])Enum.GetValues(typeof(PurchaseStatus));
            Assert.AreEqual(JavaPurchaseStatus.Length, values.Length);
            for (var i = 0; i < values.Length; i++)
            {
                Assert.AreEqual(values[i], JavaEnum.Parse(JavaPurchaseStatus[i], PurchaseStatus.Error), JavaPurchaseStatus[i]);
                Assert.AreEqual(JavaPurchaseStatus[i], JavaEnum.ToJavaName(values[i]));
            }
        }

        [Test]
        public void OtherEnumsMapBothWays()
        {
            Assert.AreEqual("INAPP", JavaEnum.ToJavaName(ProductType.Inapp));
            Assert.AreEqual("SUBS", JavaEnum.ToJavaName(ProductType.Subs));
#pragma warning disable 618 // Auto is obsolete for new products; the mapping must still work for existing ones.
            Assert.AreEqual("AUTO", JavaEnum.ToJavaName(ProductType.Auto));
            Assert.AreEqual(ProductType.Auto, JavaEnum.Parse("AUTO", ProductType.Inapp));
#pragma warning restore 618
            Assert.AreEqual("CANCEL", JavaEnum.ToJavaName(RecurringAction.Cancel));
            Assert.AreEqual("REACTIVATE", JavaEnum.ToJavaName(RecurringAction.Reactivate));
            Assert.AreEqual("WITH_TIME_PRORATION", JavaEnum.ToJavaName(ReplacementMode.WithTimeProration));
            Assert.AreEqual("CHARGE_FULL_PRICE", JavaEnum.ToJavaName(ReplacementMode.ChargeFullPrice));
            Assert.AreEqual(PurchaseState.Refunded, JavaEnum.Parse("REFUNDED", PurchaseState.Pending));
        }

        [Test]
        public void UnknownNamesFallBack()
        {
            Assert.AreEqual(PurchaseStatus.Error, JavaEnum.Parse("SOMETHING_NEW", PurchaseStatus.Error));
            Assert.AreEqual(PurchaseStatus.Error, JavaEnum.Parse(null, PurchaseStatus.Error));
            Assert.AreEqual(PurchaseStatus.Error, JavaEnum.Parse("3", PurchaseStatus.Error), "numbers are not names");
        }
    }
}
