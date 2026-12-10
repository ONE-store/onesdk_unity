using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Java calls behind <see cref="OneSdkPurchase"/> and <see cref="OneStoreExtensions"/>: OneSdk.purchase and
    /// its ONE store extensions (purchases, the ONE store app's screens, the install source, the license check).
    /// </summary>
    /// <remarks>
    /// Callbacks may arrive on any thread; <see cref="OneSdkPurchase"/> moves them to the Unity main thread.
    /// </remarks>
    internal interface INativePurchase
    {
        /// <summary>
        /// Java <c>configure(PurchaseConfig)</c> with the license key and the PurchasesUpdated listener.
        /// </summary>
        void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated);
        /// <summary>
        /// Java <c>connect</c>; the callback gets the result once.
        /// </summary>
        void Connect(Action<PurchaseResult> callback);
        /// <summary>
        /// Java <c>disconnect</c>.
        /// </summary>
        void Disconnect();
        /// <summary>
        /// Java <c>queryProductDetails</c> for the ids of one type.
        /// </summary>
        void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback);
        /// <summary>
        /// Java <c>purchase</c> on the Unity player's Activity.
        /// </summary>
        void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback);
        /// <summary>
        /// Java <c>consume</c>.
        /// </summary>
        void Consume(PurchaseData purchase, Action<PurchaseResult> callback);
        /// <summary>
        /// Java <c>acknowledge</c>.
        /// </summary>
        void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback);
        /// <summary>
        /// Java <c>queryPurchases</c> for one type.
        /// </summary>
        void QueryPurchases(ProductType type, Action<PurchasesResult> callback);

        /// <summary>
        /// Whether this build's store is ONE store (storeExtensions(OneStoreExtensions.class) is not null).
        /// </summary>
        bool HasOneStoreExtensions { get; }
        /// <summary>
        /// Java <c>OneSdk.purchase.launchManageSubscription</c> (store-neutral) on the Unity player's Activity; a null
        /// purchase shows the list.
        /// </summary>
        void LaunchManageSubscription(PurchaseData purchase);
        /// <summary>
        /// Java <c>manageRecurringProduct</c>.
        /// </summary>
        void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback);
        /// <summary>
        /// Java <c>fetchStoreCode</c>; the code is null on failure.
        /// </summary>
        void FetchStoreCode(Action<PurchaseResult, string> callback);
        /// <summary>
        /// Java <c>developerPayload</c>, synchronous.
        /// </summary>
        string DeveloperPayload(PurchaseData purchase);
        /// <summary>
        /// Java <c>launchSignInFlow</c> on the Unity player's Activity.
        /// </summary>
        void LaunchSignInFlow(Action<OneStoreResult> callback);
        /// <summary>
        /// Java <c>launchUpdateOrInstallFlow</c> on the Unity player's Activity.
        /// </summary>
        void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback);
        /// <summary>
        /// Java <c>storeType(context)</c>, synchronous.
        /// </summary>
        StoreType StoreType();
        /// <summary>
        /// Java <c>queryLicense</c> or, when strict, <c>strictQueryLicense</c>, with the key from the settings.
        /// </summary>
        void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback);
    }

    /// <summary>
    /// Stand-in for the Unity Editor and non-Android players: every call with a callback answers FeatureNotSupported at
    /// once, and the rest do nothing.
    /// </summary>
    internal sealed class NoopNativePurchase : INativePurchase
    {
        const string NotAndroid = "ONE SDK purchases run only on Android devices.";

        static T Unsupported<T>(string operation) where T : ResultBase, new()
            => new T { Status = PurchaseStatus.FeatureNotSupported, Operation = operation, Message = NotAndroid, ErrorCode = "ONESDK-FEATURE_NOT_SUPPORTED" };

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) { }
        public void Connect(Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("connect"));
        public void Disconnect() { }
        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
            => callback(Unsupported<ProductDetailsResult>("queryProductDetails"));
        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("purchase"));
        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("consume"));
        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("acknowledge"));
        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) => callback(Unsupported<PurchasesResult>("queryPurchases"));

        public bool HasOneStoreExtensions => false;
        public void LaunchManageSubscription(PurchaseData purchase) { }
        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
            => callback(Unsupported<PurchaseResult>("manageRecurringProduct"));
        public void FetchStoreCode(Action<PurchaseResult, string> callback) => callback(Unsupported<PurchaseResult>("fetchStoreCode"), null);
        public string DeveloperPayload(PurchaseData purchase) => null;

        // Never reached: without the extensions OneSdkPurchase.OneStoreExtensions is null. Kept answering, not throwing.
        public void LaunchSignInFlow(Action<OneStoreResult> callback)
            => callback(new OneStoreResult { Status = OneStoreStatus.ServiceUnavailable, Operation = "launchSignInFlow", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback)
            => callback(new OneStoreResult { Status = OneStoreStatus.ServiceUnavailable, Operation = "launchUpdateOrInstallFlow", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
        public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.Unknown;
        public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback)
            => callback(new LicenseResult { Status = LicenseStatus.ServiceUnavailable, Store = "onesdk", Operation = strict ? "strictQueryLicense" : "queryLicense", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
    }
}
