using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Java calls behind <see cref="OneSdkPurchase"/>: the store-neutral OneSdk.purchase. Each store's own
    /// extensions have their own native calls in the store's assembly.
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
        /// Java <c>launchManageSubscription</c> on the Unity player's Activity; a null purchase shows the list.
        /// </summary>
        void LaunchManageSubscription(PurchaseData purchase);
    }

    /// <summary>
    /// Stand-in for players other than Android and iOS, and for the Unity Editor with
    /// <see cref="EditorStore.Enabled"/> off: every call with a callback answers FeatureNotSupported at
    /// once, and the rest do nothing.
    /// </summary>
    internal sealed class NoopNativePurchase : INativePurchase
    {
        const string NotSupportedHere = "ONE SDK purchases run only on Android and iOS devices.";

        static T Unsupported<T>(string operation) where T : ResultBase, new()
            => new T { Status = PurchaseStatus.FeatureNotSupported, Operation = operation, Message = NotSupportedHere, ErrorCode = "ONESDK-FEATURE_NOT_SUPPORTED" };

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) { }
        public void Connect(Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("connect"));
        public void Disconnect() { }
        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
            => callback(Unsupported<ProductDetailsResult>("queryProductDetails"));
        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("purchase"));
        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("consume"));
        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Unsupported<PurchaseResult>("acknowledge"));
        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) => callback(Unsupported<PurchasesResult>("queryPurchases"));
        public void LaunchManageSubscription(PurchaseData purchase) { }
    }

    /// <summary>
    /// Stand-in for the Java side on an Android player whose In-App Purchasing switch is off: every call with a
    /// callback answers ModuleNotInstalled at once, as Java does when the purchase module is not in the build, and
    /// the rest only write a warning. <see cref="OneSdk.ConfigurePurchase"/> puts it in place, because a build with
    /// App License Checker on still has the Java purchase module, which would answer DeveloperError instead.
    /// </summary>
    internal sealed class NotInstalledNativePurchase : INativePurchase
    {
        const string SwitchedOff = "In-App Purchasing is switched off in Project Settings > ONE store, so this build has no purchase module.";

        /// <summary>
        /// The result of a call that the switched-off module cannot make, shaped like Java's: ONE SDK answered it.
        /// </summary>
        /// <param name="operation">the Java name of the call</param>
        internal static T Result<T>(string operation) where T : ResultBase, new()
            => new T { Status = PurchaseStatus.ModuleNotInstalled, Store = "onesdk", Operation = operation, Message = SwitchedOff, ErrorCode = "ONESDK-MODULE_NOT_INSTALLED" };

        static void Ignored(string operation) => OneSdkLogger.Warning("[OneSdk] {0} ignored: {1}", operation, SwitchedOff);

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) => Ignored("configure");
        public void Connect(Action<PurchaseResult> callback) => callback(Result<PurchaseResult>("connect"));
        public void Disconnect() => Ignored("disconnect");
        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
            => callback(Result<ProductDetailsResult>("queryProductDetails"));
        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback) => callback(Result<PurchaseResult>("purchase"));
        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Result<PurchaseResult>("consume"));
        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) => callback(Result<PurchaseResult>("acknowledge"));
        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback) => callback(Result<PurchasesResult>("queryPurchases"));
        public void LaunchManageSubscription(PurchaseData purchase) => Ignored("launchManageSubscription");
    }
}
