#if UNITY_ANDROID
using UnityEngine;
#endif

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Google Play's own purchase options: which base plan, purchase option and offer to buy, the account identifiers
    /// to attach to the purchase, and whether the price was personalized.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Set it on <see cref="PurchaseParams.StoreOptions"/>. Google Play sells subscriptions as base plans (for example
    /// monthly and yearly) with optional offers, and one-time products as purchase options with optional offers. Name
    /// what to buy by the ids set in the Google Play Console; ONE SDK finds the matching offer itself. Leave all three
    /// ids out to buy the default: the base offer of the only base plan of a subscription, or of the only purchase
    /// option of a one-time product. If the product has more than one to choose from, or the combination does not fit
    /// the product, the purchase reports <see cref="PurchaseStatus.DeveloperError"/>. The prices and periods of the
    /// offers are in <see cref="ProductDetails.OriginalJson"/>.
    /// </para>
    /// <para>
    /// This type exists only in a Google Play build (scripting define <c>ONESDK_STORE_GOOGLEPLAY</c>).
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// OneSdk.Purchase.Purchase(new PurchaseParams(premium)
    /// {
    ///     StoreOptions = new GooglePlayPurchaseOptions { BasePlanId = "yearly", OfferId = "first-year-discount", ObfuscatedAccountId = hashedUserId },
    /// }, OnPurchased);
    /// </code>
    /// </example>
    public sealed class GooglePlayPurchaseOptions : IStorePurchaseOptions
#if UNITY_ANDROID
        , IJavaStoreOptions
#endif
    {
        /// <summary>
        /// The base plan of a subscription to buy, or <see langword="null"/> for the default.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string BasePlanId;
        /// <summary>
        /// The purchase option of a one-time product to buy, or <see langword="null"/> for the default.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string PurchaseOptionId;
        /// <summary>
        /// The offer to buy, or <see langword="null"/> for the base offer.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string OfferId;
        /// <summary>
        /// The game's obfuscated account identifier to attach to the purchase, or <see langword="null"/>. Never put a
        /// plain user id or e-mail here. Read it back with <see cref="GooglePlayExtensions.ObfuscatedAccountId"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ObfuscatedAccountId;
        /// <summary>
        /// The game's obfuscated profile identifier to attach to the purchase, or <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ObfuscatedProfileId;
        /// <summary>
        /// Whether the price shown to the user was personalized (EU consumer rules).
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool OfferPersonalized;

#if UNITY_ANDROID
        AndroidJavaObject IJavaStoreOptions.ToJava()
        {
            using (var optionsClass = new AndroidJavaClass(AndroidNativeGooglePlay.GooglePlayApi + "GooglePlayPurchaseOptions"))
            using (var builder = optionsClass.CallStatic<AndroidJavaObject>("builder"))
            {
                if (BasePlanId != null) AndroidNativePurchase.Set(builder, "basePlanId", BasePlanId);
                if (PurchaseOptionId != null) AndroidNativePurchase.Set(builder, "purchaseOptionId", PurchaseOptionId);
                if (OfferId != null) AndroidNativePurchase.Set(builder, "offerId", OfferId);
                if (ObfuscatedAccountId != null) AndroidNativePurchase.Set(builder, "obfuscatedAccountId", ObfuscatedAccountId);
                if (ObfuscatedProfileId != null) AndroidNativePurchase.Set(builder, "obfuscatedProfileId", ObfuscatedProfileId);
                AndroidNativePurchase.Set(builder, "offerPersonalized", OfferPersonalized);
                return builder.Call<AndroidJavaObject>("build");
            }
        }
#endif
    }
}
