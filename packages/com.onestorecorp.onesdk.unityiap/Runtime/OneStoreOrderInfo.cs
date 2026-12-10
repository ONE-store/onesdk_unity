using System.Collections.Generic;
using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// Order info of a ONE store order: the receipt, the transaction id and ONE SDK's purchase record.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every order this store hands to Unity IAP carries it as <c>Order.Info</c>; cast to read
    /// <see cref="PurchaseData"/>. Implemented here because Unity's own OrderInfo is internal.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class OneStoreOrderInfo : IOrderInfo
    {
        /// <summary>
        /// Creates the order info of a purchase.
        /// </summary>
        /// <param name="purchaseData">the purchase; must not be <see langword="null"/></param>
        public OneStoreOrderInfo(Sdk.Purchase.PurchaseData purchaseData)
        {
            PurchaseData = purchaseData;
            Receipt = OneStoreReceipt.Build(purchaseData);
            TransactionID = purchaseData.PurchaseToken;
        }

        /// <summary>
        /// ONE SDK's record of the purchase.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public Sdk.Purchase.PurchaseData PurchaseData { get; }

        // Not an Apple, Google or payment-provider order: Unity IAP reads these only for its built-in stores.
        public IAppleOrderInfo Apple => null;
        public IGoogleOrderInfo Google => null;
        public IPaymentProvidersOrderInfo PaymentProviders => null;
        public List<IPurchasedProductInfo> PurchasedProductInfo { get; set; } = new List<IPurchasedProductInfo>();
        public string Receipt { get; }
        public string TransactionID { get; }
    }
}
