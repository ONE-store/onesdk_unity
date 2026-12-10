#if UNITY_ANDROID
using UnityEngine;
#endif

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// ONE store's own purchase options: developer payload, display name and promotion.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class OneStorePurchaseOptions : IStorePurchaseOptions
#if UNITY_ANDROID
        , IJavaStoreOptions
#endif
    {
        /// <summary>
        /// Data returned unchanged with the purchase, for example the game's order id; up to 200 bytes, longer makes the
        /// purchase report <see cref="PurchaseStatus.DeveloperError"/>. Read it back with
        /// <see cref="OneStoreExtensions.DeveloperPayload"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string DeveloperPayload;
        /// <summary>
        /// Product name shown on the payment screen instead of the registered one, or <see langword="null"/> for the
        /// registered one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ProductName;
        /// <summary>
        /// The game's id of the user; set it to apply a ONE store promotion to the purchase, or leave it
        /// <see langword="null"/> for none.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string GameUserId;

        /// <summary>
        /// Whether the purchase takes part in a ONE store promotion, that is whether <see cref="GameUserId"/> is set.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsPromotionApplicable => GameUserId != null;

#if UNITY_ANDROID
        AndroidJavaObject IJavaStoreOptions.ToJava()
        {
            using (var optionsClass = new AndroidJavaClass(AndroidNativeOneStore.OneStoreApi + "OneStorePurchaseOptions"))
            using (var builder = optionsClass.CallStatic<AndroidJavaObject>("builder"))
            {
                if (DeveloperPayload != null) AndroidNativePurchase.Set(builder, "developerPayload", DeveloperPayload);
                if (ProductName != null) AndroidNativePurchase.Set(builder, "productName", ProductName);
                if (GameUserId != null) AndroidNativePurchase.Set(builder, "applyPromotion", GameUserId);
                return builder.Call<AndroidJavaObject>("build");
            }
        }
#endif
    }
}
