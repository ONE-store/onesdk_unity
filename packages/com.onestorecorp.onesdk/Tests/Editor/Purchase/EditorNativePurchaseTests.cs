using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// The editor stand-in for the store: products come from the Product Catalog and purchases go through the same
    /// pending → confirm flow as on a device.
    /// </summary>
    public class EditorNativePurchaseTests
    {
        OneSdkProducts _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct { id = "coin_small", kind = ProductKind.Consumable,
                    defaultDescription = new ProductDescription { title = "Coin pouch", description = "Fills the wallet" } },
                new OneSdkProduct { id = "no_ads", kind = ProductKind.NonConsumable, googlePlayId = "gp_no_ads" },
                new OneSdkProduct { id = "sub_hopper", kind = ProductKind.Subscription },
                new OneSdkProduct { id = "a500", kind = ProductKind.Subscription, oneStoreMonthly = true },
            });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        EditorNativePurchase Store(ProductStore store = ProductStore.OneStore) => new EditorNativePurchase(() => _catalog, store);

        static T Answer<T>(System.Action<System.Action<T>> call)
        {
            T result = default;
            call(r => result = r);
            Assert.IsNotNull(result, "the editor store answers at once");
            return result;
        }

        ProductDetails Details(EditorNativePurchase store, string id, ProductType type)
            => Answer<ProductDetailsResult>(cb => store.QueryProductDetails(new[] { id }, type, cb)).ProductDetails.Single();

        [Test]
        public void Connect_IsOkUnderTheStoreName()
        {
            var result = Answer<PurchaseResult>(Store(ProductStore.GooglePlay).Connect);

            Assert.IsTrue(result.IsOk);
            Assert.AreEqual("googleplay", result.Store);
        }

        [Test]
        public void QueryProductDetails_ReturnsCatalogProductsOfThatType()
        {
            var result = Answer<ProductDetailsResult>(cb => Store().QueryProductDetails(new[] { "coin_small", "sub_hopper", "missing" }, ProductType.Inapp, cb));

            Assert.IsTrue(result.IsOk);
            Assert.AreEqual(new[] { "coin_small" }, result.ProductDetails.Select(d => d.ProductId).ToArray());
            Assert.AreEqual("Coin pouch", result.ProductDetails[0].Title);
            Assert.AreEqual("Fills the wallet", result.ProductDetails[0].Description);
            Assert.AreEqual("onestore", result.Store);
        }

        [Test]
        public void QueryProductDetails_UsesTheStoreIdOfTheChosenStore()
        {
            var store = Store(ProductStore.GooglePlay);

            var result = Answer<ProductDetailsResult>(cb => store.QueryProductDetails(new[] { "no_ads", "gp_no_ads" }, ProductType.Inapp, cb));

            Assert.AreEqual(new[] { "gp_no_ads" }, result.ProductDetails.Select(d => d.ProductId).ToArray());
        }

#pragma warning disable 618 // Auto marks ONE store monthly products.
        [Test]
        public void QueryProductDetails_MonthlyIsAutoOnOneStore()
        {
            Assert.AreEqual(ProductType.Auto, Details(Store(), "a500", ProductType.Auto).Type);
        }
#pragma warning restore 618

        [TestCase(0, "1000")]       // ONE store sends digits only
        [TestCase(1, "₩1,000")]     // Google Play
        [TestCase(2, "₩1,000")]     // Apple App Store
        public void QueryProductDetails_PriceLooksLikeTheStore(int which, string formatted)
        {
            var details = Details(Store((ProductStore)which), "sub_hopper", ProductType.Subs);

            Assert.AreEqual(formatted, details.FormattedPrice);
            Assert.AreEqual("KRW", details.CurrencyCode);
            Assert.AreEqual(1000L * 1000000L, details.PriceMicros);
            Assert.IsNotNull(details.Subscription);
        }

        [Test]
        public void Purchase_IsPendingUntilConsumed_ThenCanBeBoughtAgain()
        {
            var store = Store();
            var details = Details(store, "coin_small", ProductType.Inapp);

            var bought = Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb));
            Assert.IsTrue(bought.IsOk);
            Assert.AreEqual(PurchaseState.Purchased, bought.Purchase.State);
            Assert.IsFalse(bought.Purchase.IsConfirmed);
            StringAssert.StartsWith("EDITOR-", bought.Purchase.OrderId);

            var again = Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb));
            Assert.AreEqual(PurchaseStatus.ItemAlreadyOwned, again.Status);

            var pending = Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb));
            Assert.AreEqual(1, pending.Purchases.Count);

            var consumed = Answer<PurchaseResult>(cb => store.Consume(bought.Purchase, cb));
            Assert.IsTrue(consumed.IsOk);
            CollectionAssert.IsEmpty(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases);
            Assert.IsTrue(Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb)).IsOk);
        }

        [Test]
        public void NonConsumable_StaysOwnedAfterAcknowledge()
        {
            var store = Store();
            var details = Details(store, "no_ads", ProductType.Inapp);
            var bought = Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb));

            Assert.IsTrue(Answer<PurchaseResult>(cb => store.Acknowledge(bought.Purchase, cb)).IsOk);

            var owned = Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases.Single();
            Assert.IsTrue(owned.IsConfirmed);
            Assert.AreEqual(PurchaseStatus.ItemAlreadyOwned, Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(details), cb)).Status);
        }

        [Test]
        public void Subscription_IsAutoRenewing()
        {
            var store = Store();
            var bought = Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(Details(store, "sub_hopper", ProductType.Subs)), cb));

            Assert.IsTrue(bought.Purchase.IsAutoRenewing);
            Assert.AreEqual(ProductType.Subs, Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Subs, cb)).Purchases.Single().ProductType);
        }

        [Test]
        public void ConsumeOfAPurchaseTheStoreDoesNotHave_IsItemNotOwned()
        {
            var unknown = new PurchaseData { ProductId = "coin_small", PurchaseToken = "elsewhere" };

            Assert.AreEqual(PurchaseStatus.ItemNotOwned, Answer<PurchaseResult>(cb => Store().Consume(unknown, cb)).Status);
        }

        [Test]
        public void ReturnedPurchases_AreCopies()
        {
            var store = Store();
            var bought = Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(Details(store, "no_ads", ProductType.Inapp)), cb));

            bought.Purchase.IsConfirmed = true;

            Assert.IsFalse(Answer<PurchasesResult>(cb => store.QueryPurchases(ProductType.Inapp, cb)).Purchases.Single().IsConfirmed);
        }

        [Test]
        public void WithoutACatalog_NoProductsComeBack()
        {
            var store = new EditorNativePurchase(() => null, ProductStore.OneStore);

            var result = Answer<ProductDetailsResult>(cb => store.QueryProductDetails(new[] { "coin_small" }, ProductType.Inapp, cb));

            Assert.IsTrue(result.IsOk);
            CollectionAssert.IsEmpty(result.ProductDetails);
        }

        [Test]
        public void OneSdkPurchaseRestore_WorksOverTheEditorStore()
        {
            var store = Store();
            var purchase = new OneSdkPurchase(store);
            Answer<PurchaseResult>(cb => store.Purchase(new PurchaseParams(Details(store, "sub_hopper", ProductType.Subs)), cb));

            var savedStep = OneSdkPurchase.RestoreStep;
            OneSdkPurchase.RestoreStep = null;
            PurchasesResult restored = null;
            try
            {
                purchase.RestorePurchases(r => restored = r);
                for (var i = 0; i < 10; i++)
                {
                    MainThreadDispatcher.Drain();
                }
            }
            finally
            {
                OneSdkPurchase.RestoreStep = savedStep;
            }

            Assert.IsNotNull(restored);
            Assert.IsTrue(restored.IsOk, restored.ToString());
            Assert.AreEqual("sub_hopper", restored.Purchases.Single().ProductId);
        }
    }
}
