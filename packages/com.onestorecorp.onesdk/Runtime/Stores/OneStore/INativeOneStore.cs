using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Java calls behind <see cref="OneStoreExtensions"/>: OneSdk.purchase's ONE store extensions (monthly products,
    /// the ONE store app's screens, the install source, the license check).
    /// </summary>
    /// <remarks>
    /// Callbacks may arrive on any thread; <see cref="OneStoreExtensions"/> moves them to the Unity main thread.
    /// </remarks>
    internal interface INativeOneStore
    {
        /// <summary>
        /// Whether this build's store is ONE store (storeExtensions(OneStoreExtensions.class) is not null).
        /// </summary>
        bool HasOneStoreExtensions { get; }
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
    /// Stand-in for non-Android players, and for the Unity Editor unless <see cref="EditorStore.Enabled"/> is true
    /// and ONE store is the chosen store: there are no ONE store extensions, so
    /// <see cref="OneStoreExtensions"/> is never made over it. The calls still answer rather than throw.
    /// </summary>
    internal sealed class NoopNativeOneStore : INativeOneStore
    {
        const string NotAndroid = "ONE SDK purchases run only on Android devices.";

        public bool HasOneStoreExtensions => false;
        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
            => callback(new PurchaseResult { Status = PurchaseStatus.FeatureNotSupported, Operation = "manageRecurringProduct", Message = NotAndroid, ErrorCode = "ONESDK-FEATURE_NOT_SUPPORTED" });
        public void FetchStoreCode(Action<PurchaseResult, string> callback)
            => callback(new PurchaseResult { Status = PurchaseStatus.FeatureNotSupported, Operation = "fetchStoreCode", Message = NotAndroid, ErrorCode = "ONESDK-FEATURE_NOT_SUPPORTED" }, null);
        public string DeveloperPayload(PurchaseData purchase) => null;
        public void LaunchSignInFlow(Action<OneStoreResult> callback)
            => callback(new OneStoreResult { Status = OneStoreStatus.ServiceUnavailable, Operation = "launchSignInFlow", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback)
            => callback(new OneStoreResult { Status = OneStoreStatus.ServiceUnavailable, Operation = "launchUpdateOrInstallFlow", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
        public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.Unknown;
        public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback)
            => callback(new LicenseResult { Status = LicenseStatus.ServiceUnavailable, Store = "onesdk", Operation = strict ? "strictQueryLicense" : "queryLicense", Message = NotAndroid, ErrorCode = "ONESDK-SERVICE_UNAVAILABLE" });
    }
}
