#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The onesdk-ios <c>OneSdk.purchase</c> calls behind <see cref="OneSdkPurchase"/>, through the Swift bridge in
    /// Plugins/iOS/OneSdkBridge.swift. Every value crosses as JSON (<see cref="IosJson"/>); every answer comes back
    /// through one callback with the request id (<see cref="IosCallbacks"/>).
    /// </summary>
    internal sealed class IosNativePurchase : INativePurchase
    {
        delegate void AnswerCallback(long requestId, string json);

        [DllImport("__Internal")] static extern void oneSdk_setAnswerCallback(AnswerCallback callback);
        [DllImport("__Internal")] static extern void oneSdk_purchaseConfigure(string publicKey);
        [DllImport("__Internal")] static extern void oneSdk_connect(long requestId);
        [DllImport("__Internal")] static extern void oneSdk_disconnect();
        [DllImport("__Internal")] static extern void oneSdk_queryProductDetails(long requestId, string idsJson, string type);
        [DllImport("__Internal")] static extern void oneSdk_purchase(long requestId, string paramsJson);
        [DllImport("__Internal")] static extern void oneSdk_consume(long requestId, string purchaseJson);
        [DllImport("__Internal")] static extern void oneSdk_acknowledge(long requestId, string purchaseJson);
        [DllImport("__Internal")] static extern void oneSdk_queryPurchases(long requestId, string type);
        [DllImport("__Internal")] static extern void oneSdk_launchManageSubscription(string purchaseJson);

        /// <summary>
        /// The requests of this run; static because the bridge's callback is a static function.
        /// </summary>
        internal static readonly IosCallbacks Callbacks = new IosCallbacks();

        static bool _callbackSet;

        public IosNativePurchase() => EnsureAnswerCallback();

        /// <summary>
        /// Gives the bridge the callback that answers every request, once per run; the Apple App Store extensions use it too.
        /// </summary>
        internal static void EnsureAnswerCallback()
        {
            if (!_callbackSet)
            {
                oneSdk_setAnswerCallback(OnAnswer);
                _callbackSet = true;
            }
        }

        [MonoPInvokeCallback(typeof(AnswerCallback))]
        static void OnAnswer(long requestId, string json)
        {
            try
            {
                Callbacks.Dispatch(requestId, json);
            }
            catch (Exception e)
            {
                // An exception must not unwind into Swift.
                OneSdkLogger.Error("[OneSdk] An iOS answer callback threw: {0}", e);
            }
        }

        internal static long Send<T>(Action<T> callback, Func<string, T> read) => Callbacks.Register(json => callback(read(json)));

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated)
        {
            Callbacks.SetPurchasesUpdated(json => onPurchasesUpdated(IosJson.ToPurchasesResult(json)));
            oneSdk_purchaseConfigure(publicKey);
        }

        public void Connect(Action<PurchaseResult> callback)
            => oneSdk_connect(Send(callback, IosJson.ToPurchaseResult));

        public void Disconnect() => oneSdk_disconnect();

        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
            => oneSdk_queryProductDetails(Send(callback, IosJson.ToProductDetailsResult), IosJson.Ids(productIds), IosJson.TypeName(type));

        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
            => oneSdk_purchase(Send(callback, IosJson.ToPurchaseResult), IosJson.Params(purchaseParams));

        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback)
            => oneSdk_consume(Send(callback, IosJson.ToPurchaseResult), IosJson.Purchase(purchase));

        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback)
            => oneSdk_acknowledge(Send(callback, IosJson.ToPurchaseResult), IosJson.Purchase(purchase));

        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
            => oneSdk_queryPurchases(Send(callback, IosJson.ToPurchasesResult), IosJson.TypeName(type));

        public void LaunchManageSubscription(PurchaseData purchase)
            => oneSdk_launchManageSubscription(purchase == null ? null : IosJson.Purchase(purchase));
    }
}
#endif
