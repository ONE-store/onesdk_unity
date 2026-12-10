using System;
using UnityEngine;
using UnityEngine.Purchasing;
using Logger = OneStoreCorp.Sdk.OneStoreLogger;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// Builds and reads the Unity IAP receipt of a ONE store purchase.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The receipt is Unity's unified form, <c>{"Store":"OneStore","TransactionID":&lt;purchase token&gt;,"Payload":&lt;JSON
    /// receipt&gt;}</c>. The payload is <c>{"json":&lt;purchase JSON&gt;,"signature":&lt;signature&gt;}</c>, the same shape
    /// the earlier ONE store Unity plugin produced, so existing server-side verification code works unchanged.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class OneStoreReceipt
    {
        /// <summary>
        /// Builds the unified receipt of a purchase.
        /// </summary>
        /// <param name="purchaseData">the purchase; must not be <see langword="null"/></param>
        /// <returns>
        /// The receipt JSON, as an order's <c>Info.Receipt</c> carries it.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string Build(Sdk.Purchase.PurchaseData purchaseData)
        {
            return JsonUtility.ToJson(new UnifiedReceipt
            {
                Store = OneStorePurchasing.StoreName,
                TransactionID = purchaseData.PurchaseToken,
                Payload = ToJsonReceipt(purchaseData),
            });
        }

        /// <summary>
        /// Builds the receipt payload that a server verifies: the store's purchase JSON and its signature.
        /// </summary>
        /// <param name="purchaseData">the purchase; must not be <see langword="null"/></param>
        /// <returns>
        /// <c>{"json":&lt;purchase JSON&gt;,"signature":&lt;signature&gt;}</c>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string ToJsonReceipt(Sdk.Purchase.PurchaseData purchaseData)
            => JsonUtility.ToJson(new JsonReceipt { json = purchaseData.OriginalJson, signature = purchaseData.Signature });

        /// <summary>
        /// Restores the purchase record from a unified receipt.
        /// </summary>
        /// <param name="unifiedReceipt">a receipt from <see cref="Build"/>, or <see langword="null"/></param>
        /// <param name="purchaseData">the restored record, or <see langword="null"/> when the method returns <see langword="false"/></param>
        /// <returns>
        /// <see langword="true"/> if the receipt is a ONE store receipt with a purchase token; <see langword="false"/>
        /// otherwise, including for broken JSON.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The store's JSON does not say the product type or whether a subscription renews: the record comes back as
        /// <see cref="Sdk.Purchase.ProductType.Inapp"/> with <see cref="Sdk.Purchase.PurchaseData.IsAutoRenewing"/>
        /// <see langword="false"/>, and the caller sets the type from the product definition.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static bool TryParse(string unifiedReceipt, out Sdk.Purchase.PurchaseData purchaseData)
        {
            purchaseData = null;
            if (string.IsNullOrEmpty(unifiedReceipt))
            {
                return false;
            }

            try
            {
                var receipt = JsonUtility.FromJson<UnifiedReceipt>(unifiedReceipt);
                if (receipt == null || receipt.Store != OneStorePurchasing.StoreName || string.IsNullOrEmpty(receipt.Payload))
                {
                    return false;
                }

                var payload = JsonUtility.FromJson<JsonReceipt>(receipt.Payload);
                var meta = string.IsNullOrEmpty(payload?.json) ? null : JsonUtility.FromJson<PurchaseMeta>(payload.json);
                if (meta == null || string.IsNullOrEmpty(meta.purchaseToken))
                {
                    return false;
                }

                purchaseData = new Sdk.Purchase.PurchaseData
                {
                    ProductId = meta.productId ?? string.Empty,
                    PurchaseToken = meta.purchaseToken,
                    OrderId = meta.orderId ?? string.Empty,
                    State = ToState(meta.purchaseState),
                    IsConfirmed = meta.acknowledgeState == 1,
                    PurchaseTime = meta.purchaseTime,
                    Quantity = meta.quantity < 1 ? 1 : meta.quantity,
                    OriginalJson = payload.json,
                    Signature = payload.signature,
                };
                return true;
            }
            catch (ArgumentException e)
            {
                Logger.Warning("Could not read the ONE store receipt: {0}", e.Message);
                return false;
            }
        }

        /// <summary>
        /// ONE store purchaseState: 0 purchased, 1 canceled, 2 refunded; any other value is treated as not paid yet.
        /// </summary>
        static Sdk.Purchase.PurchaseState ToState(int purchaseState)
        {
            switch (purchaseState)
            {
                case 0: return Sdk.Purchase.PurchaseState.Purchased;
                case 1: return Sdk.Purchase.PurchaseState.Canceled;
                case 2: return Sdk.Purchase.PurchaseState.Refunded;
                default: return Sdk.Purchase.PurchaseState.Pending;
            }
        }

        /// <summary>
        /// The receipt payload as JsonUtility reads and writes it: the store's purchase JSON and its signature. Field
        /// names are the JSON keys.
        /// </summary>
        [Serializable]
        class JsonReceipt
        {
            public string json;
            public string signature;
        }

        /// <summary>
        /// The fields this store reads from ONE store's purchase JSON when it rebuilds a purchase from a receipt. Field
        /// names are the JSON keys; the rest of the JSON is ignored.
        /// </summary>
        [Serializable]
        class PurchaseMeta
        {
#pragma warning disable 649
            public string productId;
            public string orderId;
            public string purchaseToken;
            public int purchaseState;
            public long purchaseTime;
            public int acknowledgeState;
            public int quantity;
#pragma warning restore 649
        }
    }
}
