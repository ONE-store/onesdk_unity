using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes the In-App Purchasing module to the core editor: its switch, the ONE SDK ONE store purchase adapter
    /// (onesdk-purchase-onestore, which declares its own manifest queries), the shared license key and ProGuard rules.
    /// </summary>
    /// <remarks>
    /// The Unity IAP custom store's page, product validation and test store value come from the
    /// com.onestorecorp.onesdk.unityiap package, which registers its own module beside this one.
    /// </remarks>
    [InitializeOnLoad]
    static class PurchaseModule
    {
        /// <summary>
        /// Module id; also the section header of its ProGuard rules and its entry in the build marker.
        /// </summary>
        public const string Id = "purchasing";

        static PurchaseModule()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = Id,
                DisplayName = "In-App Purchasing",
                Description = "ONE store purchases through OneSdk.Purchase, and through the Unity IAP custom store when its package is installed. Uses the shared license key.",
                DescriptionOn = "On: sell products through Unity IAP on ONE store. Options are on the In-App Purchasing page.",
                DescriptionOff = "Off: ONE store purchases are left out of the build and the store reports itself unavailable.",
                Order = 100,
                EnabledProperty = OneStoreSettings.EnableInAppPurchasingProperty,
                IsEnabled = s => s.EnableInAppPurchasing,
                UsesLicenseKey = true,
                AndroidPackages = new[] { OneSdkArtifacts.PurchaseOneStore },
                ProguardRulesRelativePath = "Proguard/onestore-purchasing-proguard.txt",
            });
        }
    }
}
