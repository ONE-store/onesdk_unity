using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    public class OneStoreReceiptTests
    {
        const string Signature = "c2lnbmF0dXJl";

        /// <summary>A purchase as ONE store reports it: the store's JSON is what the receipt carries and the server verifies.</summary>
        static Sdk.Purchase.PurchaseData Purchase(string productId, string token, int acknowledgeState = 0) => new Sdk.Purchase.PurchaseData
        {
            ProductId = productId,
            PurchaseToken = token,
            OriginalJson = $"{{\"orderId\":\"o-1\",\"productId\":\"{productId}\",\"purchaseToken\":\"{token}\",\"purchaseState\":0,\"purchaseTime\":1700000000000,\"acknowledgeState\":{acknowledgeState},\"quantity\":2}}",
            Signature = Signature,
        };

        [Test]
        public void UnifiedReceiptFieldsFollowTheContract()
        {
            var receipt = JsonUtility.FromJson<UnifiedReceipt>(OneStoreReceipt.Build(Purchase("p500", "tok-abc")));

            Assert.AreEqual("OneStore", receipt.Store);
            Assert.AreEqual("tok-abc", receipt.TransactionID);
            StringAssert.StartsWith("{\"json\":", receipt.Payload, "the legacy {json, signature} payload");
            StringAssert.Contains("\"signature\":\"" + Signature + "\"", receipt.Payload);
        }

        [Test]
        public void TheStoreRecordIsRestoredFromTheReceipt()
        {
            var original = Purchase("p500", "tok-abc", acknowledgeState: 1);

            Assert.IsTrue(OneStoreReceipt.TryParse(OneStoreReceipt.Build(original), out var restored));
            Assert.AreEqual(original.OriginalJson, restored.OriginalJson);
            Assert.AreEqual(Signature, restored.Signature);
            Assert.AreEqual("tok-abc", restored.PurchaseToken);
            Assert.AreEqual("p500", restored.ProductId);
            Assert.AreEqual("o-1", restored.OrderId);
            Assert.AreEqual(Sdk.Purchase.PurchaseState.Purchased, restored.State);
            Assert.IsTrue(restored.IsConfirmed);
            Assert.AreEqual(2, restored.Quantity);
            Assert.AreEqual(1700000000000, restored.PurchaseTime);
        }

        [Test]
        public void DoesNotParseOtherStoreReceipts()
        {
            var google = JsonUtility.ToJson(new UnifiedReceipt { Store = "GooglePlay", TransactionID = "t", Payload = "{}" });
            Assert.IsFalse(OneStoreReceipt.TryParse(google, out _));
            Assert.IsFalse(OneStoreReceipt.TryParse(null, out _));
            Assert.IsFalse(OneStoreReceipt.TryParse("not json", out _));
            Assert.IsFalse(OneStoreReceipt.TryParse(JsonUtility.ToJson(new UnifiedReceipt { Store = "OneStore", Payload = "{}" }), out _));
        }

        [Test]
        public void OrderInfoUsesPurchaseTokenAsTransactionId()
        {
            var info = new OneStoreOrderInfo(Purchase("p500", "tok-xyz"));

            Assert.AreEqual("tok-xyz", info.TransactionID);
            Assert.IsNull(info.Apple);
            Assert.IsNull(info.Google);
            Assert.AreEqual("p500", info.PurchaseData.ProductId);
        }
    }
}
