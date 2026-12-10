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
            public void LaunchManageSubscription(PurchaseData purchase) => Calls.Add("launchManageSubscription " + (purchase?.ProductId ?? "all"));
        }

        /// <summary>A store's options as the core sees them: an opaque slot it passes on.</summary>
        sealed class FakeStoreOptions : IStorePurchaseOptions
        {
            public string Payload;
        }

        /// <summary>Extensions of a store that has no assembly in this build, so nothing registers them.</summary>
        sealed class UnregisteredExtensions : IStoreExtensions
        {
        }

        FakeNativePurchase _native;
        OneSdkSettings _settings;

        [SetUp]
        public void SetUp()
        {
            ResetOneSdk();
            OneSdk.Native = new NoopNativeOneSdk();
            _native = new FakeNativePurchase();
            OneSdk.Purchase.Native = _native;
            _settings = ScriptableObject.CreateInstance<OneSdkSettings>();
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
        public void ManageSubscriptionIsForwardedForEveryStore()
        {
            // 구독 관리 화면은 스토어 확장이 아니라 OneSdk.Purchase 의 공통 호출이다(스토어 확장 없이도 부른다)
            OneSdk.Purchase.LaunchManageSubscription();
            OneSdk.Purchase.LaunchManageSubscription(Bought());

            CollectionAssert.AreEqual(new[] { "launchManageSubscription all", "launchManageSubscription coin_pack_small" },
                _native.Calls.FindAll(c => c.StartsWith("launchManageSubscription")));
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
            OneSdk.Purchase.Purchase(new PurchaseParams(details) { StoreOptions = new FakeStoreOptions { Payload = "order-7" } }, null);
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
            Assert.AreEqual("order-7", ((FakeStoreOptions)_native.LastParams.StoreOptions).Payload);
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
        public void InitializeTakesAutoLoginUpdateFromTheSettings()
        {
            Assert.IsFalse(_settings.AutoHandleLoginAndUpdate, "off by default");
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.AutoHandleLoginAndUpdateProperty).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            OneSdk.Initialize();

            Assert.IsTrue(OneSdk.Purchase.AutoHandleLoginAndUpdate);
        }

        [Test]
        public void WithoutAStoreScreenAStoreActionReachesTheGame()
        {
            var registered = OneSdkPurchase.StoreActionScreen;
            OneSdkPurchase.StoreActionScreen = null; // a Google Play build: the ONE store assembly is not there
            try
            {
                OneSdk.Purchase.AutoHandleLoginAndUpdate = true;
                PurchaseResult received = null;
                OneSdk.Purchase.Connect(r => received = r);

                _native.PendingPurchase(new PurchaseResult { Status = PurchaseStatus.StoreActionRequired, StoreCode = 10 });
                MainThreadDispatcher.Drain();

                Assert.AreEqual(PurchaseStatus.StoreActionRequired, received.Status);
                CollectionAssert.AreEqual(new[] { "connect" }, _native.Calls);
            }
            finally
            {
                OneSdkPurchase.StoreActionScreen = registered;
            }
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
            serialized.FindProperty(OneSdkSettings.EnableInAppPurchasingProperty).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            OneSdk.Initialize();
            OneSdk.ConfigurePurchase(_settings);
            OneSdk.ConfigurePurchase(null);

            CollectionAssert.IsEmpty(_native.Calls);
            Assert.AreSame(_native, OneSdk.Purchase.Native, "outside an Android player the switch does not change who answers");
        }

        [Test]
        public void PurchaseCallsAnswerModuleNotInstalledWithoutJava_WhenOnlyTheLicenseCheckerIsOn()
        {
            // 원스토어 빌드에서 결제 모듈을 끄고 라이선스만 켜면 Java 결제 모듈은 남지만 configure 되지 않아 DeveloperError 로 답한다.
            // Android 플레이어에서는 C# 이 Java 를 부르지 않고 ModuleNotInstalled 로 답한다.
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.EnableInAppPurchasingProperty).boolValue = false;
            serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            OneSdk.AnswerSwitchedOffPurchase = true; // as on an Android player
            var restoreStep = OneSdkPurchase.RestoreStep;
            OneSdkPurchase.RestoreStep = null; // Android: no Apple App Store sync before restoring
            try
            {
                OneSdk.Initialize();
                var results = new List<ResultBase>();
                var details = new ProductDetails { ProductId = "coin_pack_small", Type = ProductType.Inapp };

                OneSdk.Purchase.Connect(results.Add);
                OneSdk.Purchase.QueryProductDetails(new[] { "coin_pack_small" }, ProductType.Inapp, results.Add);
                OneSdk.Purchase.Purchase(new PurchaseParams(details), results.Add);
                OneSdk.Purchase.Consume(Bought(), results.Add);
                OneSdk.Purchase.Acknowledge(Bought(), results.Add);
                OneSdk.Purchase.QueryPurchases(ProductType.Subs, results.Add);
                OneSdk.Purchase.RestorePurchases(results.Add);
                OneSdk.Purchase.Disconnect();
                OneSdk.Purchase.LaunchManageSubscription();
                Assert.IsEmpty(results, "answered in a later frame, not inside the call");

                MainThreadDispatcher.Drain();
                MainThreadDispatcher.Drain();

                CollectionAssert.AreEqual(
                    new[] { "connect", "queryProductDetails", "purchase", "consume", "acknowledge", "queryPurchases", "restorePurchases" },
                    results.ConvertAll(r => r.Operation), "each callback once");
                foreach (var result in results)
                {
                    Assert.AreEqual(PurchaseStatus.ModuleNotInstalled, result.Status, result.ToString());
                    Assert.AreEqual("onesdk", result.Store, result.ToString());
                    Assert.AreEqual("ONESDK-MODULE_NOT_INSTALLED", result.ErrorCode, result.ToString());
                    Assert.AreEqual(ResultBase.NoStoreCode, result.StoreCode, result.ToString());
                    StringAssert.Contains("In-App Purchasing is switched off", result.Message);
                    Assert.IsNull(result.Hint, result.ToString());
                }

                CollectionAssert.IsEmpty(_native.Calls, "neither configured nor called");
                Assert.IsTrue(OneSdk.Purchase.ModuleNotInstalled);
            }
            finally
            {
                OneSdkPurchase.RestoreStep = restoreStep;
            }
        }

        [Test]
        public void ExtensionsOfAStoreLeftOutOfTheBuildAreNull()
        {
            Assert.IsNull(OneSdk.Purchase.GetExtensions<UnregisteredExtensions>());
        }

        [Test]
        public void TheEditorAnswersEveryCallAsNotSupported_WhenTheEditorStoreIsOff()
        {
            EditorStore.Enabled = false;
            try
            {
                ResetOneSdk();
                PurchaseResult result = null;
                OneSdk.Purchase.Connect(r => result = r);
                MainThreadDispatcher.Drain();

                Assert.AreEqual(PurchaseStatus.FeatureNotSupported, result.Status);
            }
            finally
            {
                EditorStore.Enabled = true;
                ResetOneSdk();
            }
        }

        [Test]
        public void TheEditorUsesTheEditorStoreByDefault()
        {
            ResetOneSdk();
            PurchaseResult result = null;
            OneSdk.Purchase.Connect(r => result = r);
            MainThreadDispatcher.Drain();

            Assert.IsTrue(result.IsOk, result.ToString());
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
