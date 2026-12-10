using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Apple App Store features that the store-neutral <see cref="OneSdkPurchase"/> does not cover: syncing purchases, the
    /// refund sheet, and reading back the account token and the expiry of a purchase. The subscription management
    /// screen is <see cref="OneSdkPurchase.LaunchManageSubscription"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Get it from <see cref="OneSdkPurchase.GetExtensions{T}"/>, which is <see langword="null"/> on platforms other
    /// than iOS; in the Unity Editor the editor store answers it while <see cref="EditorStore.Enabled"/> is true and
    /// the active build target is iOS. It mirrors onesdk-ios
    /// <c>OneSdk.purchase.storeExtensions(AppStoreExtensions.self)</c>. The type is in every build, so code that uses
    /// it compiles for Android too.
    /// </para>
    /// <para>
    /// Each callback is called exactly once, on the Unity main thread, in a frame after the call; a
    /// <see langword="null"/> callback drops the result. Methods never throw except for a missing required argument.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var appStore = OneSdk.Purchase.GetExtensions&lt;AppStoreExtensions&gt;();
    /// if (appStore != null)
    /// {
    ///     // Which of the game's accounts made this purchase (set with AppStorePurchaseOptions.AppAccountToken).
    ///     Guid? account = appStore.AppAccountToken(purchase);
    /// }
    /// </code>
    /// </example>
    public sealed class AppStoreExtensions : IStoreExtensions
    {
        readonly INativeAppStore _native;

        /// <summary>
        /// Creates the extensions over the Apple App Store native calls; each call of
        /// <see cref="OneSdkPurchase.GetExtensions{T}"/> makes a new one.
        /// </summary>
        internal AppStoreExtensions(INativeAppStore native)
        {
            _native = native;
        }

        /// <summary>
        /// Syncs the user's purchases with the Apple App Store (<c>AppStore.sync()</c>).
        /// </summary>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// The Apple App Store may show its sign-in sheet, so call it only from a user action. A restore button needs only
        /// <see cref="OneSdkPurchase.RestorePurchases"/>, which calls this on iOS and then returns the purchases; call
        /// this directly only to sync without querying.
        /// </para>
        /// <para>
        /// Results: <c>Ok</c> — synced; <c>UserCanceled</c> — the user closed the sign-in sheet;
        /// <c>ServiceUnavailable</c> — no network; any other status as described on <see cref="PurchaseStatus"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void RestorePurchases(Action<AppStoreResult> callback)
            => _native.RestorePurchases(OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Shows the Apple App Store refund request sheet for a purchase over the game's window
        /// (<c>Transaction.beginRefundRequest</c>).
        /// </summary>
        /// <param name="purchase">a purchase from this store</param>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para>
        /// Results: <c>Ok</c> — the request was sent; <c>UserCanceled</c> — the user closed the sheet. Whether the refund
        /// is granted arrives later through <see cref="OneSdkPurchase.PurchasesUpdated"/> as a purchase whose state is
        /// <see cref="PurchaseState.Refunded"/>; take back what was granted then.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void BeginRefundRequest(PurchaseData purchase, Action<AppStoreResult> callback)
            => _native.BeginRefundRequest(purchase ?? throw new ArgumentNullException(nameof(purchase)), OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// The account token sent with the purchase (<see cref="AppStorePurchaseOptions.AppAccountToken"/>), or
        /// <see langword="null"/> when there was none. It answers at once.
        /// </summary>
        /// <param name="purchase">a purchase from this store</param>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// ONE store's counterpart is the developer payload. Available since 1.0.0.
        /// </remarks>
        public Guid? AppAccountToken(PurchaseData purchase)
        {
            var token = _native.AppAccountToken(purchase ?? throw new ArgumentNullException(nameof(purchase)));
            return Guid.TryParse(token, out var value) ? value : (Guid?)null;
        }

        /// <summary>
        /// When a subscription expires or renews next (<c>Transaction.expirationDate</c>), in UTC; <see langword="null"/>
        /// for in-app products and when StoreKit gives none. It answers at once.
        /// </summary>
        /// <param name="purchase">a purchase from this store</param>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public DateTime? ExpirationDate(PurchaseData purchase)
        {
            var millis = _native.ExpirationDate(purchase ?? throw new ArgumentNullException(nameof(purchase)));
            return millis < 0 ? (DateTime?)null : DateTimeOffset.FromUnixTimeMilliseconds(millis).UtcDateTime;
        }

        /// <summary>
        /// Whether this device can pay (<c>AppStore.canMakePayments</c>): <see langword="false"/> when Screen Time or
        /// device management blocks purchases. It answers at once.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Use it to hide the shop's buy buttons or explain why they do not work. The setting can change while the game
        /// runs, so read it each time the shop opens. Querying and restoring owned purchases still work when it is
        /// <see langword="false"/>; a purchase answers <see cref="PurchaseStatus.PurchaseNotAllowed"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public bool CanMakePayments => _native.CanMakePayments();

        /// <summary>
        /// The current storefront, the country or region of the user's App Store account (<c>Storefront.current</c>).
        /// </summary>
        /// <param name="callback">receives the storefront, or <see langword="null"/> when the App Store does not know
        /// it; a <see langword="null"/> callback drops the answer</param>
        /// <remarks>
        /// It shows nothing on screen. Available since 1.0.0.
        /// </remarks>
        public void Storefront(Action<AppStoreStorefront> callback)
            => _native.Storefront(OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Shows the Apple App Store sheet for entering a subscription offer code over the game's window
        /// (<c>AppStore.presentOfferCodeRedeemSheet(in:)</c>).
        /// </summary>
        /// <param name="callback">receives the result, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Results: <c>Ok</c> — the sheet was shown and has been closed; the callback arrives when it closes and does
        /// not say whether a code was redeemed; <c>FeatureNotSupported</c> — iOS earlier than 16. A purchase made with a code arrives through <see cref="OneSdkPurchase.PurchasesUpdated"/>;
        /// grant it there.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void PresentOfferCodeRedeemSheet(Action<AppStoreResult> callback)
            => _native.PresentOfferCodeRedeemSheet(OneSdkPurchase.OnMainThread(callback));

        /// <summary>
        /// Whether the product can be shared with the family (<c>Product.isFamilyShareable</c>). It answers at once.
        /// </summary>
        /// <param name="product">a product that <see cref="OneSdkPurchase.QueryProductDetails"/> or the promoted purchase
        /// listener returned in this run of the game; any other answers <see langword="false"/></param>
        /// <exception cref="ArgumentNullException"><paramref name="product"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsFamilyShareable(ProductDetails product)
            => _native.IsFamilyShareable(product ?? throw new ArgumentNullException(nameof(product)));

        /// <summary>
        /// Whether this iOS can deliver promoted purchases: iOS 16.4 or later. When <see langword="false"/>, the listener
        /// of <see cref="SetPromotedPurchaseListener"/> is never called. It answers at once.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsPromotedPurchaseSupported => _native.IsPromotedPurchaseSupported();

        /// <summary>
        /// Sets the listener that receives promoted purchases: in-app products that the user taps on the game's App Store
        /// page. <see langword="null"/> removes it.
        /// </summary>
        /// <param name="listener">receives the product on the Unity main thread, once per promoted purchase</param>
        /// <remarks>
        /// <para>
        /// The App Store only opens the game and hands over the product; nothing is bought until the game calls
        /// <see cref="OneSdkPurchase.Purchase"/> with it. To finish a tutorial or loading first, keep the product and buy
        /// it later. A product that arrives before a listener is set waits and is delivered as soon as one is set, so set
        /// it early, for example right after <see cref="OneSdk.Initialize"/>.
        /// </para>
        /// <para>
        /// iOS 16.4 or later (<see cref="IsPromotedPurchaseSupported"/>). Available since 1.0.0.
        /// </para>
        /// </remarks>
        public void SetPromotedPurchaseListener(Action<ProductDetails> listener)
            => _native.SetPromotedPurchaseListener(listener == null ? null : OneSdkPurchase.OnMainThread(listener));
    }
}
