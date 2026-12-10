using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class RestorePurchasesTests
    {
        /// <summary>Answers QueryPurchases at once from <see cref="Answer"/>; the rest is unused here.</summary>
        sealed class QueryingNative : INativePurchase
        {
            public readonly List<string> Calls = new List<string>();
            public Func<ProductType, PurchasesResult> Answer = _ => new PurchasesResult { Status = PurchaseStatus.Ok };

            public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
            {
                Calls.Add("queryPurchases " + type);
                callback(Answer(type));
            }

            public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) { }
            public void Connect(Action<PurchaseResult> callback) { }
            public void Disconnect() { }
            public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback) { }
            public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) { }
            public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) { }
            public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) { }
            public void LaunchManageSubscription(PurchaseData purchase) { }
        }

        QueryingNative _native;
        OneSdkPurchase _purchase;
        Action<Action<ResultBase>> _savedStep;

        [SetUp]
        public void SetUp()
        {
            _native = new QueryingNative();
            _purchase = new OneSdkPurchase(_native);
            _savedStep = OneSdkPurchase.RestoreStep;
            OneSdkPurchase.RestoreStep = null;
            MainThreadDispatcher.Drain();
        }

        [TearDown]
        public void TearDown()
        {
            OneSdkPurchase.RestoreStep = _savedStep;
            MainThreadDispatcher.Drain();
        }

        static void DrainAll()
        {
            for (var i = 0; i < 10; i++)
            {
                MainThreadDispatcher.Drain();
            }
        }

        static PurchaseData Owned(string id, ProductType type) => new PurchaseData { ProductId = id, ProductType = type, PurchaseToken = "t-" + id };

        static PurchasesResult Ok(params PurchaseData[] purchases)
            => new PurchasesResult { Status = PurchaseStatus.Ok, Store = "onestore", Operation = "queryPurchases", Purchases = new List<PurchaseData>(purchases) };

        static PurchasesResult Status(PurchaseStatus status)
            => new PurchasesResult { Status = status, Store = "onestore", Operation = "queryPurchases", StoreCode = 9, Message = status.ToString() };

        List<PurchasesResult> Restore()
        {
            var received = new List<PurchasesResult>();
            _purchase.RestorePurchases(received.Add);
            DrainAll();
            return received;
        }

#pragma warning disable 0618
        [Test]
        public void QueriesEveryTypeAndGathersThePurchases()
        {
            _native.Answer = type => type == ProductType.Inapp ? Ok(Owned("gem", type))
                : type == ProductType.Subs ? Ok(Owned("pass", type))
                : Ok(Owned("monthly", type));

            var received = Restore();

            CollectionAssert.AreEqual(new[] { "queryPurchases Inapp", "queryPurchases Subs", "queryPurchases Auto" }, _native.Calls);
            Assert.AreEqual(1, received.Count, "one callback");
            var result = received[0];
            Assert.AreEqual(PurchaseStatus.Ok, result.Status);
            Assert.AreEqual("restorePurchases", result.Operation);
            Assert.AreEqual("onestore", result.Store);
            CollectionAssert.AreEqual(new[] { "gem", "pass", "monthly" }, result.Purchases.ConvertAll(p => p.ProductId));
        }

        [Test]
        public void ATypeTheStoreDoesNotHaveIsSkipped()
        {
            _native.Answer = type => type == ProductType.Auto ? Status(PurchaseStatus.FeatureNotSupported) : Ok(Owned(type.ToString(), type));

            var result = Restore()[0];

            Assert.AreEqual(PurchaseStatus.Ok, result.Status);
            Assert.AreEqual(2, result.Purchases.Count);
        }
#pragma warning restore 0618

        [Test]
        public void AFailedMonthlyTypeIsSkippedWithAWarning()
        {
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("skipped the monthly type"));
#pragma warning disable 0618
            _native.Answer = type => type == ProductType.Auto ? Status(PurchaseStatus.ServiceUnavailable) : Ok(Owned(type.ToString(), type));
#pragma warning restore 0618

            var result = Restore()[0];

            Assert.AreEqual(PurchaseStatus.Ok, result.Status);
            Assert.AreEqual(2, result.Purchases.Count);
        }

        [Test]
        public void AFailureStopsAndIsReported()
        {
            _native.Answer = type => type == ProductType.Subs ? Status(PurchaseStatus.ServiceUnavailable) : Ok(Owned("gem", type));

            var received = Restore();

            Assert.AreEqual(2, _native.Calls.Count, "stops after the failing type");
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(PurchaseStatus.ServiceUnavailable, received[0].Status);
            Assert.AreEqual("restorePurchases", received[0].Operation);
            Assert.AreEqual(9, received[0].StoreCode);
            CollectionAssert.IsEmpty(received[0].Purchases);
        }

        [Test]
        public void NoTypeSupported_IsFeatureNotSupported()
        {
            _native.Answer = _ => Status(PurchaseStatus.FeatureNotSupported);

            var result = Restore()[0];

            Assert.AreEqual(PurchaseStatus.FeatureNotSupported, result.Status);
            Assert.AreEqual("restorePurchases", result.Operation);
        }

        [Test]
        public void TheRestoreStepRunsFirst()
        {
            var order = new List<string>();
            OneSdkPurchase.RestoreStep = done =>
            {
                order.Add("sync");
                done(new PurchasesResult { Status = PurchaseStatus.Ok });
            };
            _native.Answer = type =>
            {
                order.Add("query " + type);
                return Ok();
            };

            Assert.AreEqual(PurchaseStatus.Ok, Restore()[0].Status);
            Assert.AreEqual("sync", order[0]);
            Assert.AreEqual(4, order.Count);
        }

        [Test]
        public void AFailedRestoreStepIsReportedWithoutQuerying()
        {
            OneSdkPurchase.RestoreStep = done => done(new PurchaseResult
            {
                Status = PurchaseStatus.UserCanceled, Store = "appstore", Operation = "restorePurchases", ErrorCode = "APPSTORE-userCancelled",
            });

            var received = Restore();

            CollectionAssert.IsEmpty(_native.Calls);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(PurchaseStatus.UserCanceled, received[0].Status);
            Assert.AreEqual("appstore", received[0].Store);
            Assert.AreEqual("APPSTORE-userCancelled", received[0].ErrorCode);
        }

        [Test]
        public void ARestoreStepWithNothingToDoGoesOn()
        {
            OneSdkPurchase.RestoreStep = done => done(null);

            Assert.AreEqual(PurchaseStatus.Ok, Restore()[0].Status);
            Assert.AreEqual(3, _native.Calls.Count);
        }

        [Test]
        public void ANullCallbackIsAllowed()
        {
            Assert.DoesNotThrow(() => _purchase.RestorePurchases(null));
            DrainAll();
            Assert.AreEqual(3, _native.Calls.Count);
        }
    }
}
