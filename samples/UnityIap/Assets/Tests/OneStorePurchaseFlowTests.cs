#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using OneStore.Generated;
using OneStoreCorp.Sdk.Purchase.UnityIap;
using Sample.OneStore.Purchasing;
using UnityEngine;
using UnityEngine.Purchasing;
using Object = UnityEngine.Object;
using Sdk = OneStoreCorp.Sdk.Purchase;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The real store layer, fed the Unity IAP callbacks it listens to. The editor fake stands in for it everywhere
    /// else, so what only this layer decides is checked here.
    /// </summary>
    public class OneStorePurchaseFlowTests
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        GameObject host;
        Storefront storefront;
        FakeExtensions extensions;
        object flow;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("storefront");
            storefront = host.AddComponent<Storefront>();
            extensions = new FakeExtensions();
            Type flowType = typeof(Storefront).Assembly.GetType("Sample.OneStore.Purchasing.OneStorePurchaseFlow", true);
            flow = Activator.CreateInstance(flowType, storefront, false);
            flowType.GetField("_oneStore", Private).SetValue(flow, extensions);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
        }

        /// <summary>
        /// Unity IAP reports a failed ConfirmPurchase through OnPurchaseConfirmed too. Reporting it as confirmed would let
        /// the coin handler drop the purchase from its ledger, and the next restore would pay the same purchase again.
        /// </summary>
        [Test]
        public void AFailedConfirmationStaysPendingAndIsReportedAsAPurchaseFailure()
        {
            var data = new Sdk.PurchaseData
            {
                ProductId = OneStoreProducts.CoinPackSmall,
                PurchaseToken = "token-1",
                ProductType = Sdk.ProductType.Inapp,
            };
            var order = new PendingOrder(new Cart(new CartItem(NewProduct(OneStoreProducts.CoinPackSmall, ProductType.Consumable))),
                new OneStoreOrderInfo(data));
            string confirmed = null;
            string failedProduct = null;
            StoreError? error = null;
            storefront.PurchaseConfirmed += t => confirmed = t;
            storefront.PurchaseFailed += (id, e) => { failedProduct = id; error = e; };
            Call("OnPurchasePending", order);

            extensions.LastResult = new Sdk.PurchaseResult
            {
                Status = Sdk.PurchaseStatus.ServiceUnavailable,
                StoreCode = 1009,
                ErrorCode = "ONESTORE-1009",
                Message = "service response timed out",
            };
            Call("OnPurchaseConfirmed", new FailedOrder(order, PurchaseFailureReason.PurchasingUnavailable, "ServiceUnavailable"));

            Assert.IsNull(confirmed, "a failed confirmation is not a confirmation");
            Assert.AreEqual(OneStoreProducts.CoinPackSmall, failedProduct);
            Assert.AreEqual(StoreErrorKind.Network, error.Value.Kind);
            Assert.AreEqual("ONESTORE-1009", error.Value.CodeName);
            var status = (StorefrontStatus)flow.GetType().GetMethod("Snapshot").Invoke(flow, null);
            CollectionAssert.Contains(status.PendingTokens, "token-1", "the order stays pending, so Confirm can run again");
        }

        void Call(string method, object argument) => flow.GetType().GetMethod(method, Private).Invoke(flow, new[] { argument });

        /// <summary>Unity's Product constructor is internal; reflection lets an order be built around one.</summary>
        static Product NewProduct(string id, ProductType type)
        {
            ConstructorInfo ctor = typeof(Product).GetConstructor(Private, null,
                new[] { typeof(ProductDefinition), typeof(ProductMetadata), typeof(bool) }, null);
            if (ctor == null)
            {
                Assert.Ignore("Unity IAP changed the internal Product constructor.");
            }

            return (Product)ctor.Invoke(new object[] { new ProductDefinition(id, type), new ProductMetadata(), true });
        }

        /// <summary>Only the last result is read on this path; anything else would be a store call the test did not expect.</summary>
        sealed class FakeExtensions : IOneStoreExtensions
        {
            public string StoreCode => null;
            public Sdk.ResultBase LastResult { get; set; }
            public void PurchaseProduct(Product product, Sdk.OneStorePurchaseOptions options) => throw new NotSupportedException();
            public void Purchase(ICart cart, Sdk.OneStorePurchaseOptions options) => throw new NotSupportedException();
            public Sdk.ProductDetails GetProductDetail(string productId) => throw new NotSupportedException();
            public Sdk.PurchaseData GetPurchaseData(string purchaseToken) => throw new NotSupportedException();
            public void UpdateSubscription(Product product, string oldPurchaseToken, Sdk.ReplacementMode replacementMode) => throw new NotSupportedException();
            public void UpdateSubscription(Product product, string oldPurchaseToken, Sdk.ReplacementMode replacementMode, Sdk.OneStorePurchaseOptions options) => throw new NotSupportedException();
            public void LaunchSignInFlow(Action<Sdk.OneStoreResult> onResult) => throw new NotSupportedException();
            public void LaunchUpdateOrInstallFlow(Action<Sdk.OneStoreResult> onResult) => throw new NotSupportedException();
            public void LaunchManageSubscription(Sdk.PurchaseData purchaseData = null) => throw new NotSupportedException();
            public void ManageRecurringProduct(string purchaseToken, Sdk.RecurringAction action, Action<Sdk.ResultBase> onResult) => throw new NotSupportedException();
            public void EndConnection() => throw new NotSupportedException();
            public Sdk.StoreType GetStoreType() => throw new NotSupportedException();
        }
    }
}
#endif
