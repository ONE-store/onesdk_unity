#if UNITY_ANDROID
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// JNI calls to OneSdk.purchase's Google Play extensions. Every call is synchronous.
    /// </summary>
    internal sealed class AndroidNativeGooglePlay : INativeGooglePlay
    {
        /// <summary>
        /// Java package of the Google Play-only types: the extensions and the purchase options.
        /// </summary>
        internal const string GooglePlayApi = AndroidNativePurchase.Api + "googleplay.";

        static AndroidJavaObject GooglePlayExtensions() => JniHelper.GetStoreExtensions(GooglePlayApi + "GooglePlayExtensions");

        public bool HasGooglePlayExtensions
        {
            get
            {
                using (var extensions = GooglePlayExtensions())
                {
                    return extensions != null;
                }
            }
        }

        public string ObfuscatedAccountId(PurchaseData purchaseData) => Read("obfuscatedAccountId", purchaseData);

        public string ObfuscatedProfileId(PurchaseData purchaseData) => Read("obfuscatedProfileId", purchaseData);

        static string Read(string method, PurchaseData purchaseData)
        {
            using (var javaPurchase = AndroidNativePurchase.ToJava(purchaseData))
            using (var extensions = GooglePlayExtensions())
            {
                return extensions.Call<string>(method, javaPurchase);
            }
        }
    }
}
#endif
