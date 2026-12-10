using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The onesdk-ios <c>AppStoreExtensions</c> calls behind <see cref="AppStoreExtensions"/>. iOS players talk to the
    /// Swift bridge; the editor gets the editor store while <see cref="EditorStore.Enabled"/> is true and the active build
    /// target is iOS, and a no-op otherwise, as other platforms do; tests get a fake.
    /// </summary>
    /// <remarks>
    /// Callbacks may arrive on any thread; <see cref="AppStoreExtensions"/> moves them to the Unity main thread.
    /// </remarks>
    internal interface INativeAppStore
    {
        /// <summary>
        /// Whether this player has Apple App Store extensions: an iOS player does, and the editor store in the editor
        /// while <see cref="EditorStore.Enabled"/> is true and the active build target is iOS.
        /// </summary>
        bool HasAppStoreExtensions { get; }
        /// <summary>
        /// <c>restorePurchases</c> (<c>AppStore.sync()</c>).
        /// </summary>
        void RestorePurchases(Action<AppStoreResult> callback);
        /// <summary>
        /// <c>beginRefundRequest(for:in:)</c> over the game's window.
        /// </summary>
        void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback);
        /// <summary>
        /// <c>appAccountToken(of:)</c> as a UUID string, or <see langword="null"/>.
        /// </summary>
        string AppAccountToken(PurchaseData purchase);
        /// <summary>
        /// <c>expirationDate(of:)</c> in milliseconds since the Unix epoch, or a negative number for none.
        /// </summary>
        long ExpirationDate(PurchaseData purchase);
        /// <summary>
        /// <c>canMakePayments</c> (<c>AppStore.canMakePayments</c>).
        /// </summary>
        bool CanMakePayments();
        /// <summary>
        /// <c>storefront(callback:)</c>; <see langword="null"/> when the App Store does not know it.
        /// </summary>
        void Storefront(Action<AppStoreStorefront> callback);
        /// <summary>
        /// <c>presentOfferCodeRedeemSheet(in:callback:)</c> over the game's window.
        /// </summary>
        void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback);
        /// <summary>
        /// <c>isFamilyShareable(_:)</c>.
        /// </summary>
        bool IsFamilyShareable(ProductDetails product);
        /// <summary>
        /// <c>isPromotedPurchaseSupported</c>.
        /// </summary>
        bool IsPromotedPurchaseSupported();
        /// <summary>
        /// <c>setPromotedPurchaseListener(_:)</c>; <see langword="null"/> removes the listener.
        /// </summary>
        void SetPromotedPurchaseListener(Action<ProductDetails> listener);
    }

    /// <summary>
    /// Players other than iOS, and the editor unless <see cref="EditorStore.Enabled"/> is true and the active build target
    /// is iOS: there are no Apple App Store extensions.
    /// </summary>
    internal sealed class NoopNativeAppStore : INativeAppStore
    {
        public bool HasAppStoreExtensions => false;
        public void RestorePurchases(Action<AppStoreResult> callback) { }
        public void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback) { }
        public string AppAccountToken(PurchaseData purchase) => null;
        public long ExpirationDate(PurchaseData purchase) => -1;
        public bool CanMakePayments() => false;
        public void Storefront(Action<AppStoreStorefront> callback) { }
        public void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback) { }
        public bool IsFamilyShareable(ProductDetails product) => false;
        public bool IsPromotedPurchaseSupported() => false;
        public void SetPromotedPurchaseListener(Action<ProductDetails> listener) { }
    }
}
