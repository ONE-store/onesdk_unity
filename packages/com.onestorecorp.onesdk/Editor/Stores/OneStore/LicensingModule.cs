using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes the App License Checker module to the core editor: its switch, the ONE SDK library that holds the
    /// check (onesdk-purchase-onestore, the same as In-App Purchasing; the build adds it once) and its ProGuard rules.
    /// </summary>
    /// <remarks>
    /// ONE store only: the switch is kept but the module is left out of a Google Play build. It needs the ONE store
    /// license key, so a ONE store build with it on fails without the key. It has no settings of its own; the key is
    /// in the ONE store block of the In-App Purchasing page.
    /// </remarks>
    [InitializeOnLoad]
    static class LicensingModule
    {
        /// <summary>
        /// Module id; also the section header of its ProGuard rules and its entry in the build marker.
        /// </summary>
        public const string Id = "licensing";

        static LicensingModule()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = Id,
                DisplayName = "App License Checker",
                Description = "ONE store only. Verifies that the user acquired the app through ONE store (OneSdk.Purchase.GetExtensions<OneStoreExtensions>().QueryLicense). Needs the ONE store license key.",
                DescriptionOn = "On: the game can check that the app was installed from ONE store (QueryLicense()). Uses the ONE store license key.",
                DescriptionOff = "Off: the license check is left out of the build. Turn it on before calling QueryLicense().",
                Order = 200,
                EnabledProperty = OneSdkSettings.EnableAppLicenseCheckerProperty,
                IsEnabled = s => s.EnableAppLicenseChecker && !StoreSelection.IsGooglePlay,
                UsesLicenseKey = true,
                AndroidPackages = new[] { OneSdkArtifacts.PurchaseOneStore },
                ProguardRulesRelativePath = "Proguard/onestore-licensing-proguard.txt",
            });
        }
    }
}
