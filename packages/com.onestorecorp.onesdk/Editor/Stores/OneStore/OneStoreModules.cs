using System.Collections.Generic;
using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes ONE store's purchase adapter to the core editor: added to a ONE store build with In-App Purchasing on.
    /// </summary>
    /// <remarks>
    /// The adapter and its ProGuard rules go only into the ONE store build. The key and the test store are on the ONE SDK
    /// Purchase page (<see cref="PurchaseModule"/>).
    /// </remarks>
    [InitializeOnLoad]
    static class OneStoreModules
    {
        /// <summary>
        /// Id of the adapter module; also the section header of its ProGuard rules and its entry in the build marker.
        /// </summary>
        public const string AdapterId = "purchasing-onestore";

        static OneStoreModules()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = AdapterId,
                DisplayName = "ONE store purchase adapter",
                Description = "onesdk-purchase-onestore in the ONE store build.",
                Order = 102,
                IsEnabled = s => s.EnableInAppPurchasing && !StoreSelection.IsGooglePlay,
                AndroidPackages = new[] { OneSdkArtifacts.PurchaseOneStore },
                ProguardRulesRelativePath = "Proguard/onestore-purchasing-proguard.txt",
                Validator = () => ValidateKey(SettingsAssets.FindCore()),
            });
        }

        /// <summary>
        /// Warns when purchases go without a license key: they still work, but their signatures are not verified. The
        /// App License Checker's need for the key is checked as an error by the core validation.
        /// </summary>
        internal static List<BuildValidator.Finding> ValidateKey(OneSdkSettings settings)
        {
            var findings = new List<BuildValidator.Finding>();
            if (settings != null && !settings.HasLicenseKey && !settings.EnableAppLicenseChecker)
            {
                findings.Add(BuildValidator.Finding.Warning(
                    "No ONE store license key: purchases work, but their signatures are not verified on the device. " +
                    "Enter the key in Project Settings > ONE store > " + PurchaseSettingsSection.PageTitle + " > ONE store."));
            }

            return findings;
        }
    }
}
