#if UNITY_EDITOR
using System;
using System.Linq;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Apple App Store extensions of <see cref="EditorStore"/>: answers <see cref="AppStoreExtensions"/> in the editor
    /// while it builds for the Apple App Store.
    /// </summary>
    /// <remarks>
    /// Sheets close at once with <see cref="PurchaseStatus.Ok"/>, payments are allowed, and the storefront is Korea.
    /// The account token and the expiry come from the editor store's purchases; promoted purchases come from
    /// <see cref="EditorStore.PromotePurchase(string)"/>. Not thread-safe; used from the Unity main thread only.
    /// </remarks>
    internal sealed class EditorNativeAppStore : INativeAppStore
    {
        const string StoreName = "appstore";

        readonly EditorStoreState _given;

        /// <summary>
        /// Creates the extensions over <see cref="EditorStore.State"/>.
        /// </summary>
        public EditorNativeAppStore() : this(null) { }

        /// <summary>
        /// Creates the extensions over a given state, for tests; null follows <see cref="EditorStore.State"/>.
        /// </summary>
        internal EditorNativeAppStore(EditorStoreState state)
        {
            _given = state;
        }

        EditorStoreState State => _given ?? EditorStore.State;

        public bool HasAppStoreExtensions => true;

        public void RestorePurchases(Action<AppStoreResult> callback) => callback?.Invoke(Ok("restorePurchases"));

        public void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback) => callback?.Invoke(Ok("beginRefundRequest"));

        public string AppAccountToken(PurchaseData purchase)
        {
            var token = purchase?.PurchaseToken;
            return !string.IsNullOrEmpty(token)
                && State.Options.TryGetValue(token, out var options)
                && options is AppStorePurchaseOptions appStore
                && appStore.AppAccountToken.HasValue
                ? appStore.AppAccountToken.Value.ToString()
                : null;
        }

        public long ExpirationDate(PurchaseData purchase)
        {
            if (purchase == null)
            {
                return -1;
            }

            var kept = State.Owned.FirstOrDefault(p => p.PurchaseToken == purchase.PurchaseToken) ?? purchase;
            // A subscription renews monthly in the editor store; other products never expire.
            return kept.ProductType == ProductType.Inapp
                ? -1
                : DateTimeOffset.FromUnixTimeMilliseconds(kept.PurchaseTime).AddMonths(1).ToUnixTimeMilliseconds();
        }

        public bool CanMakePayments() => true;

        public void Storefront(Action<AppStoreStorefront> callback)
            => callback?.Invoke(new AppStoreStorefront { CountryCode = "KOR", StorefrontId = "143466" });

        public void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback) => callback?.Invoke(Ok("presentOfferCodeRedeemSheet"));

        public bool IsFamilyShareable(ProductDetails product) => false;

        public bool IsPromotedPurchaseSupported() => true;

        public void SetPromotedPurchaseListener(Action<ProductDetails> listener)
        {
            State.PromotedListener = listener;
            State.DeliverPromoted();
        }

        static AppStoreResult Ok(string operation)
            => new AppStoreResult { Status = PurchaseStatus.Ok, Store = StoreName, Operation = operation };
    }
}
#endif
