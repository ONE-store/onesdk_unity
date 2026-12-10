using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    /// <summary>
    /// The JSON of the iOS bridge. The bridge-side strings below have the shape OneSdkBridge.swift writes:
    /// JSONSerialization output, nil strings left out, enums as Java constant names.
    /// </summary>
    public class IosJsonTests
    {
        const string Purchase =
            "{\"productId\":\"gem_100\",\"productType\":\"INAPP\",\"purchaseToken\":\"2000000123\",\"orderId\":\"2000000456\"," +
            "\"state\":\"PURCHASED\",\"isConfirmed\":false,\"isAutoRenewing\":false,\"purchaseTime\":1763337600123,\"quantity\":2," +
            "\"originalJson\":\"{\\\"type\\\":\\\"Consumable\\\"}\",\"signature\":\"eyJhbGciOiJFUzI1NiJ9.x.y\"}";

        [Test]
        public void PurchaseResult_ReadsEveryField()
        {
            var result = IosJson.ToPurchaseResult(
                "{\"status\":\"OK\",\"store\":\"appstore\",\"operation\":\"purchase\",\"storeCode\":-1,\"hasPurchase\":true,\"purchase\":" + Purchase + "}");

            Assert.AreEqual(PurchaseStatus.Ok, result.Status);
            Assert.AreEqual("appstore", result.Store);
            Assert.AreEqual("purchase", result.Operation);
            Assert.AreEqual(ResultBase.NoStoreCode, result.StoreCode);
            Assert.IsNull(result.StoreCodeName, "left out by the bridge");
            Assert.IsNull(result.Message);
            Assert.IsNull(result.ErrorCode);
            Assert.IsNull(result.Hint);

            var p = result.Purchase;
            Assert.AreEqual("gem_100", p.ProductId);
            Assert.AreEqual(ProductType.Inapp, p.ProductType);
            Assert.AreEqual("2000000123", p.PurchaseToken);
            Assert.AreEqual("2000000456", p.OrderId);
            Assert.AreEqual(PurchaseState.Purchased, p.State);
            Assert.IsFalse(p.IsConfirmed);
            Assert.IsFalse(p.IsAutoRenewing);
            Assert.AreEqual(1763337600123L, p.PurchaseTime);
            Assert.AreEqual(2, p.Quantity);
            Assert.AreEqual("{\"type\":\"Consumable\"}", p.OriginalJson);
            Assert.AreEqual("eyJhbGciOiJFUzI1NiJ9.x.y", p.Signature);
        }

        [Test]
        public void PurchaseResult_WithoutPurchase_HasNullRecord()
        {
            var result = IosJson.ToPurchaseResult(
                "{\"status\":\"USER_CANCELED\",\"store\":\"appstore\",\"operation\":\"purchase\",\"storeCode\":-1," +
                "\"storeCodeName\":\"userCancelled\",\"message\":\"The user cancelled the purchase\",\"errorCode\":\"APPSTORE-userCancelled\",\"hasPurchase\":false}");

            Assert.AreEqual(PurchaseStatus.UserCanceled, result.Status);
            Assert.IsNull(result.Purchase);
            Assert.AreEqual("userCancelled", result.StoreCodeName);
            Assert.AreEqual("The user cancelled the purchase", result.Message);
            Assert.AreEqual("APPSTORE-userCancelled", result.ErrorCode);
        }

        [Test]
        public void EveryPurchaseStatus_IsRead()
        {
            foreach (PurchaseStatus status in Enum.GetValues(typeof(PurchaseStatus)))
            {
                var name = JavaEnum.ToJavaName(status);
                var result = IosJson.ToPurchaseResult("{\"status\":\"" + name + "\",\"hasPurchase\":false}");
                Assert.AreEqual(status, result.Status, name);
            }

            Assert.AreEqual(16, Enum.GetValues(typeof(PurchaseStatus)).Length, "onesdk-ios has sixteen");
        }

        [Test]
        public void UnknownStatus_IsError()
        {
            Assert.AreEqual(PurchaseStatus.Error, IosJson.ToPurchaseResult("{\"status\":\"SOMETHING_NEW\"}").Status);
        }

        [Test]
        public void PurchasesResult_ReadsList_AndSkipsUnknownType()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Skipped odd: product type WEIRD"));

            var odd = Purchase.Replace("gem_100", "odd").Replace("\"INAPP\"", "\"WEIRD\"");
            var subs = Purchase.Replace("gem_100", "pass").Replace("\"INAPP\"", "\"SUBS\"").Replace("\"isAutoRenewing\":false", "\"isAutoRenewing\":true");
            var result = IosJson.ToPurchasesResult(
                "{\"status\":\"OK\",\"store\":\"appstore\",\"operation\":\"queryPurchases\",\"storeCode\":-1,\"purchases\":[" + Purchase + "," + odd + "," + subs + "]}");

            Assert.AreEqual(2, result.Purchases.Count);
            Assert.AreEqual("gem_100", result.Purchases[0].ProductId);
            Assert.AreEqual(ProductType.Subs, result.Purchases[1].ProductType);
            Assert.IsTrue(result.Purchases[1].IsAutoRenewing);
        }

        [Test]
        public void PurchasesResult_EmptyOrMissingList_IsEmpty()
        {
            CollectionAssert.IsEmpty(IosJson.ToPurchasesResult("{\"status\":\"OK\",\"purchases\":[]}").Purchases);
            CollectionAssert.IsEmpty(IosJson.ToPurchasesResult("{\"status\":\"OK\"}").Purchases);
        }

        [Test]
        public void PendingAskToBuy_HasEmptyJsonAndSignature()
        {
            var pending = "{\"productId\":\"gem_100\",\"productType\":\"INAPP\",\"purchaseToken\":\"\",\"orderId\":\"\",\"state\":\"PENDING\"," +
                          "\"isConfirmed\":false,\"isAutoRenewing\":false,\"purchaseTime\":0,\"quantity\":1,\"originalJson\":\"\",\"signature\":\"\"}";
            var p = IosJson.ToPurchaseResult("{\"status\":\"OK\",\"hasPurchase\":true,\"purchase\":" + pending + "}").Purchase;

            Assert.AreEqual(PurchaseState.Pending, p.State);
            Assert.AreEqual("", p.OriginalJson);
            Assert.AreEqual("", p.Signature);
        }

        [Test]
        public void ProductDetailsResult_ReadsSubscriptionOnlyWhenThere()
        {
            var inapp = "{\"productId\":\"gem_100\",\"type\":\"INAPP\",\"title\":\"100 Gems\",\"formattedPrice\":\"₩1,100\",\"priceMicros\":1100000000," +
                        "\"currencyCode\":\"KRW\",\"originalJson\":\"{}\",\"hasSubscription\":false}";
            var subs = "{\"productId\":\"pass\",\"type\":\"SUBS\",\"title\":\"Pass\",\"formattedPrice\":\"$4.99\",\"priceMicros\":4990000," +
                       "\"currencyCode\":\"USD\",\"originalJson\":\"{}\",\"hasSubscription\":true," +
                       "\"subscription\":{\"billingPeriod\":\"P1M\",\"introductoryPriceMicros\":0,\"freeTrialPeriod\":\"P1W\"}}";
            var result = IosJson.ToProductDetailsResult("{\"status\":\"OK\",\"productDetails\":[" + inapp + "," + subs + "]}");

            Assert.AreEqual(2, result.ProductDetails.Count);
            var gem = result.ProductDetails[0];
            Assert.AreEqual("₩1,100", gem.FormattedPrice);
            Assert.AreEqual(1100000000L, gem.PriceMicros);
            Assert.AreEqual("KRW", gem.CurrencyCode);
            Assert.IsNull(gem.Subscription);

            var pass = result.ProductDetails[1];
            Assert.AreEqual(ProductType.Subs, pass.Type);
            Assert.AreEqual("P1M", pass.Subscription.BillingPeriod);
            Assert.AreEqual("P1W", pass.Subscription.FreeTrialPeriod);
            Assert.IsNull(pass.Subscription.IntroductoryPrice);
            Assert.IsNull(pass.Subscription.GracePeriod);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"status\":")]
        public void UnreadableJson_IsErrorResult(string json)
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not read the iOS result"));

            var result = IosJson.ToPurchasesResult(json);

            Assert.AreEqual(PurchaseStatus.Error, result.Status);
            Assert.IsNotNull(result.Purchases);
        }

        [Test]
        public void ProductDescription_IsReadAndSentBack()
        {
            var json = "{\"productId\":\"gem_100\",\"type\":\"INAPP\",\"title\":\"100 Gems\",\"description\":\"A pouch of gems\"," +
                       "\"formattedPrice\":\"₩1,100\",\"priceMicros\":1100000000,\"currencyCode\":\"KRW\",\"hasSubscription\":false}";

            var product = IosJson.ToProductDetails(json);

            Assert.AreEqual("A pouch of gems", product.Description);
            StringAssert.Contains("\"description\":\"A pouch of gems\"", IosJson.Product(product));
            Assert.AreEqual("", IosJson.ToProductDetails(json.Replace(",\"description\":\"A pouch of gems\"", "")).Description, "absent is empty");
        }

        [Test]
        public void Purchase_RoundTripsThroughBridgeJson()
        {
            var original = new PurchaseData
            {
                ProductId = "pass",
                ProductType = ProductType.Subs,
                PurchaseToken = "1000",
                OrderId = "1001",
                State = PurchaseState.Purchased,
                IsConfirmed = true,
                IsAutoRenewing = true,
                PurchaseTime = 1763337600123L,
                Quantity = 1,
                OriginalJson = "{}",
                Signature = null,
            };

            var json = IosJson.Purchase(original);
            StringAssert.Contains("\"productType\":\"SUBS\"", json);
            StringAssert.Contains("\"state\":\"PURCHASED\"", json);
            StringAssert.Contains("\"orderId\":\"1001\"", json);

            var back = IosJson.ToPurchaseData(JsonUtility.FromJson<IosJson.PurchaseDto>(json));
            Assert.AreEqual(original.ProductId, back.ProductId);
            Assert.AreEqual(original.ProductType, back.ProductType);
            Assert.AreEqual(original.OrderId, back.OrderId);
            Assert.AreEqual(original.State, back.State);
            Assert.AreEqual(original.IsConfirmed, back.IsConfirmed);
            Assert.AreEqual(original.PurchaseTime, back.PurchaseTime);
            Assert.AreEqual("", back.Signature, "a null signature crosses as empty, as on Android");
        }

        [Test]
        public void Params_CarryProductQuantityAndSubscriptionUpdate()
        {
            var product = new ProductDetails { ProductId = "pass_plus", Type = ProductType.Subs, Title = "Pass+", FormattedPrice = "$9.99", PriceMicros = 9990000, CurrencyCode = "USD" };
            var old = new PurchaseData { ProductId = "pass", ProductType = ProductType.Subs, OrderId = "1001", State = PurchaseState.Purchased };

            var plain = JsonUtility.FromJson<IosJson.ParamsDto>(IosJson.Params(new PurchaseParams(product) { Quantity = 1 }));
            Assert.AreEqual("pass_plus", plain.product.productId);
            Assert.AreEqual("SUBS", plain.product.type);
            Assert.AreEqual(1, plain.quantity);
            Assert.IsFalse(plain.hasSubscriptionUpdate);

            var update = JsonUtility.FromJson<IosJson.ParamsDto>(IosJson.Params(new PurchaseParams(product).SubscriptionUpdate(old, ReplacementMode.ChargeProratedPrice)));
            Assert.IsTrue(update.hasSubscriptionUpdate);
            Assert.AreEqual("1001", update.oldPurchase.orderId);
            Assert.AreEqual("CHARGE_PRORATED_PRICE", update.replacementMode);
        }

        [Test]
        public void Ids_AndTypeName()
        {
            Assert.AreEqual("{\"ids\":[\"a\",\"b\"]}", IosJson.Ids(new List<string> { "a", "b" }));
            Assert.AreEqual("INAPP", IosJson.TypeName(ProductType.Inapp));
            Assert.AreEqual("SUBS", IosJson.TypeName(ProductType.Subs));
        }
    }

    public class IosCallbacksTests
    {
        [Test]
        public void AnswerReachesItsRequestOnce()
        {
            var callbacks = new IosCallbacks();
            var answers = new List<string>();
            var id = callbacks.Register(answers.Add);

            Assert.AreNotEqual(IosCallbacks.PurchasesUpdatedId, id);
            Assert.AreEqual(1, callbacks.PendingCount);
            Assert.IsTrue(callbacks.Dispatch(id, "first"));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Dropped an iOS answer"));
            Assert.IsFalse(callbacks.Dispatch(id, "second"));

            CollectionAssert.AreEqual(new[] { "first" }, answers);
            Assert.AreEqual(0, callbacks.PendingCount);
        }

        [Test]
        public void RequestsGetTheirOwnAnswers()
        {
            var callbacks = new IosCallbacks();
            string a = null, b = null;
            var idA = callbacks.Register(json => a = json);
            var idB = callbacks.Register(json => b = json);

            callbacks.Dispatch(idB, "for b");
            callbacks.Dispatch(idA, "for a");

            Assert.AreEqual("for a", a);
            Assert.AreEqual("for b", b);
        }

        [Test]
        public void PromotedPurchases_HaveTheirOwnId()
        {
            var callbacks = new IosCallbacks();
            var promoted = new List<string>();
            var updates = new List<string>();
            callbacks.SetPromotedPurchase(promoted.Add);
            callbacks.SetPurchasesUpdated(updates.Add);

            Assert.IsTrue(callbacks.Dispatch(IosCallbacks.PromotedPurchaseId, "a"));
            Assert.IsTrue(callbacks.Dispatch(IosCallbacks.PromotedPurchaseId, "b"));
            Assert.AreNotEqual(IosCallbacks.PromotedPurchaseId, callbacks.Register(_ => { }), "request ids never collide with it");

            CollectionAssert.AreEqual(new[] { "a", "b" }, promoted);
            CollectionAssert.IsEmpty(updates);
        }

        [Test]
        public void PurchasesUpdated_AnswersEveryTime()
        {
            var callbacks = new IosCallbacks();
            var updates = new List<string>();
            callbacks.SetPurchasesUpdated(updates.Add);

            callbacks.Dispatch(IosCallbacks.PurchasesUpdatedId, "one");
            callbacks.Dispatch(IosCallbacks.PurchasesUpdatedId, "two");

            CollectionAssert.AreEqual(new[] { "one", "two" }, updates);
        }

        [Test]
        public void UnknownId_IsDropped()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Dropped an iOS answer"));
            Assert.IsFalse(new IosCallbacks().Dispatch(42, "{}"));
        }
    }
}
