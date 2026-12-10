using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes the App License Checker module to the core editor: its switch, the ONE SDK library that holds the
    /// check (onesdk-purchase-onestore, the same as In-App Purchasing; the build adds it once) and its ProGuard rules.
    /// </summary>
    /// <remarks>
    /// It reads the shared license key, so the key field and the build check apply while it is on. It has no settings of
    /// its own, so no page of its own.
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
                Description = "Verifies that the user acquired the app through ONE store (OneSdk.Purchase.OneStoreExtensions.QueryLicense). Uses the shared license key.",
                DescriptionOn = "On: the game can check that the app was installed from ONE store (QueryLicense()).",
                DescriptionOff = "Off: the license check is left out of the build. Turn it on before calling QueryLicense().",
                Order = 200,
                EnabledProperty = OneStoreSettings.EnableAppLicenseCheckerProperty,
                IsEnabled = s => s.EnableAppLicenseChecker,
                UsesLicenseKey = true,
                AndroidPackages = new[] { OneSdkArtifacts.PurchaseOneStore },
                ProguardRulesRelativePath = "Proguard/onestore-licensing-proguard.txt",
            });
        }
    }
}
