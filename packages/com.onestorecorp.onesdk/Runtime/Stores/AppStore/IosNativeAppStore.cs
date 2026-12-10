#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Apple App Store extension calls of the Swift bridge (Plugins/iOS/OneSdkBridge.swift). Answers come back through the
    /// same request table as the purchase calls.
    /// </summary>
    internal sealed class IosNativeAppStore : INativeAppStore
    {
        [DllImport("__Internal")] static extern void oneSdk_appStore_restorePurchases(long requestId);
        [DllImport("__Internal")] static extern void oneSdk_appStore_beginRefundRequest(long requestId, string purchaseJson);
        // The bridge returns a strdup'd C string, which the marshaller frees after copying it.
        [DllImport("__Internal")] static extern string oneSdk_appStore_appAccountToken(string purchaseJson);
        [DllImport("__Internal")] static extern long oneSdk_appStore_expirationDate(string purchaseJson);
        [DllImport("__Internal")] static extern int oneSdk_appStore_canMakePayments();
        [DllImport("__Internal")] static extern void oneSdk_appStore_storefront(long requestId);
        [DllImport("__Internal")] static extern void oneSdk_appStore_presentOfferCodeRedeemSheet(long requestId);
        [DllImport("__Internal")] static extern int oneSdk_appStore_isFamilyShareable(string productJson);
        [DllImport("__Internal")] static extern int oneSdk_appStore_isPromotedPurchaseSupported();
        [DllImport("__Internal")] static extern void oneSdk_appStore_setPromotedPurchaseListener(int on);

        public IosNativeAppStore() => IosNativePurchase.EnsureAnswerCallback();

        public bool HasAppStoreExtensions => true;

        public void RestorePurchases(Action<AppStoreResult> callback)
            => oneSdk_appStore_restorePurchases(IosNativePurchase.Send(callback, Read));

        public void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback)
            => oneSdk_appStore_beginRefundRequest(IosNativePurchase.Send(callback, Read), IosJson.Purchase(purchase));

        public string AppAccountToken(PurchaseData purchase) => oneSdk_appStore_appAccountToken(IosJson.Purchase(purchase));

        public long ExpirationDate(PurchaseData purchase) => oneSdk_appStore_expirationDate(IosJson.Purchase(purchase));

        public bool CanMakePayments() => oneSdk_appStore_canMakePayments() != 0;

        public void Storefront(Action<AppStoreStorefront> callback)
            => oneSdk_appStore_storefront(IosNativePurchase.Send(callback, AppStoreJson.ToStorefront));

        public void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback)
            => oneSdk_appStore_presentOfferCodeRedeemSheet(IosNativePurchase.Send(callback, Read));

        public bool IsFamilyShareable(ProductDetails product) => oneSdk_appStore_isFamilyShareable(IosJson.Product(product)) != 0;

        public bool IsPromotedPurchaseSupported() => oneSdk_appStore_isPromotedPurchaseSupported() != 0;

        public void SetPromotedPurchaseListener(Action<ProductDetails> listener)
        {
            // Products the bridge cannot read are dropped with a warning rather than handed over as null.
            IosNativePurchase.Callbacks.SetPromotedPurchase(listener == null ? null : (Action<string>)(json =>
            {
                var product = IosJson.ToProductDetails(json);
                if (product != null)
                {
                    listener(product);
                }
            }));
            oneSdk_appStore_setPromotedPurchaseListener(listener != null ? 1 : 0);
        }

        static AppStoreResult Read(string json) => IosJson.Read<AppStoreResult>(json, null);
    }
}
#endif
