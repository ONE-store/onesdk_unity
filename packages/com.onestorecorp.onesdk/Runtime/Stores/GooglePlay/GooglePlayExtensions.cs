using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Google Play features that the store-neutral <see cref="OneSdkPurchase"/> does not cover: reading back the
    /// account identifiers attached to a purchase. The subscription management screen is
    /// <see cref="OneSdkPurchase.LaunchManageSubscription"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Get it from <see cref="OneSdkPurchase.GetExtensions{T}"/>, which is <see langword="null"/> on platforms other
    /// than Android; in the Unity Editor the editor store answers it while <see cref="EditorStore.Enabled"/> is true. It mirrors Java
    /// <c>OneSdk.purchase.storeExtensions(GooglePlayExtensions.class)</c>. This type exists only in a Google Play build
    /// (scripting define <c>ONESDK_STORE_GOOGLEPLAY</c>).
    /// </para>
    /// <para>
    /// Methods never throw except for a missing required argument.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var play = OneSdk.Purchase.GetExtensions&lt;GooglePlayExtensions&gt;();
    /// if (play != null)
    /// {
    ///     // After a restart, find the account an unprocessed purchase belongs to.
    ///     var account = play.ObfuscatedAccountId(purchase);
    /// }
    /// </code>
    /// </example>
    public sealed class GooglePlayExtensions : IStoreExtensions
    {
        readonly INativeGooglePlay _native;

        /// <summary>
        /// Creates the extensions over the Google Play native calls; each call of
        /// <see cref="OneSdkPurchase.GetExtensions{T}"/> makes a new one.
        /// </summary>
        /// <param name="native">the Java side, or a fake</param>
        internal GooglePlayExtensions(INativeGooglePlay native)
        {
            _native = native;
        }

        /// <summary>
        /// Returns the obfuscated account identifier attached to the purchase with
        /// <see cref="GooglePlayPurchaseOptions.ObfuscatedAccountId"/>.
        /// </summary>
        /// <param name="purchase">a purchase record from Google Play</param>
        /// <returns>the identifier, or <see langword="null"/> if none was attached or the record is not from Google Play</returns>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/></exception>
        /// <remarks>
        /// <para>
        /// Use it to find out which of the game's accounts a purchase belongs to, for example for a purchase found
        /// again after a restart. The value is read from the purchase record itself, so it also works for a
        /// <see cref="PurchaseData"/> the game restored from its own storage. A purchase made outside the game, for
        /// example with a promo code in the Google Play app, has no identifier.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public string ObfuscatedAccountId(PurchaseData purchase)
            => _native.ObfuscatedAccountId(purchase ?? throw new ArgumentNullException(nameof(purchase)));

        /// <summary>
        /// Returns the obfuscated profile identifier attached to the purchase with
        /// <see cref="GooglePlayPurchaseOptions.ObfuscatedProfileId"/>.
        /// </summary>
        /// <param name="purchase">a purchase record from Google Play</param>
        /// <returns>the identifier, or <see langword="null"/> if none was attached or the record is not from Google Play</returns>
        /// <exception cref="ArgumentNullException"><paramref name="purchase"/> is <see langword="null"/></exception>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ObfuscatedProfileId(PurchaseData purchase)
            => _native.ObfuscatedProfileId(purchase ?? throw new ArgumentNullException(nameof(purchase)));
    }
}
