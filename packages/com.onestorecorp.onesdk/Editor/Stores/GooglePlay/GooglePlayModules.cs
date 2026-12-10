using System.Collections.Generic;
using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes Google Play's purchase adapter to the core editor: added to a Google Play build with In-App Purchasing on.
    /// </summary>
    /// <remarks>
    /// The adapter goes only into the Google Play build; its library brings its own consumer ProGuard rules. The key is on
    /// the In-App Purchasing page (<see cref="PurchaseModule"/>).
    /// </remarks>
    [InitializeOnLoad]
    static class GooglePlayModules
    {
        /// <summary>
        /// Id of the adapter module; also its entry in the build marker.
        /// </summary>
        public const string AdapterId = "purchasing-googleplay";

        /// <summary>
        /// Where the Google Play public key is: Play Console > the app > Monetization setup > Licensing.
        /// </summary>
        public const string PlayConsoleUrl = "https://play.google.com/console";

        /// <summary>
        /// Kotlin BOM that aligns the Kotlin standard library. Play Billing brings kotlin-stdlib 1.8 and, through
        /// androidx lifecycle and kotlinx-coroutines 1.6, kotlin-stdlib-jdk7/jdk8 1.6; since 1.8 those two are part of
        /// kotlin-stdlib, so without the BOM the build fails with duplicate kotlin classes. An Android app gets this
        /// alignment from the Kotlin Gradle plugin, which Unity's Gradle project does not apply.
        /// </summary>
        public const string KotlinBom = "org.jetbrains.kotlin:kotlin-bom:1.8.22";

        static GooglePlayModules()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = AdapterId,
                DisplayName = "Google Play purchase adapter",
                Description = "onesdk-purchase-googleplay in the Google Play build.",
                Order = 104,
                IsEnabled = s => s.EnableInAppPurchasing && StoreSelection.IsGooglePlay,
                AndroidPlatforms = new[] { KotlinBom },
                AndroidPackages = new[] { OneSdkArtifacts.PurchaseGooglePlay },
                Validator = () => ValidateKey(SettingsAssets.FindCore()),
            });
        }

        /// <summary>
        /// Warns when purchases go without the Google Play public key: they still work, but their signatures are not
        /// verified.
        /// </summary>
        internal static List<BuildValidator.Finding> ValidateKey(OneSdkSettings settings)
        {
            var findings = new List<BuildValidator.Finding>();
            if (settings != null && !settings.HasGooglePlayKey)
            {
                findings.Add(BuildValidator.Finding.Warning(
                    "No Google Play public key: purchases work, but their signatures are not verified on the device. " +
                    "Enter the key in Project Settings > ONE store > " + PurchaseSettingsSection.PageTitle + " > Google Play."));
            }

            return findings;
        }
    }
}
