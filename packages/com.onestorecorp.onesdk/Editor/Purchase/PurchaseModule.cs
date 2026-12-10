using UnityEditor;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes the In-App Purchasing switch and its page to the core editor. The switch itself adds nothing: the store
    /// modules under Editor/Stores add the purchase adapter of the store this project builds for
    /// (onesdk-purchase-onestore or onesdk-purchase-googleplay) while the switch is on.
    /// </summary>
    [InitializeOnLoad]
    static class PurchaseModule
    {
        /// <summary>
        /// Module id; also its entry in the build marker.
        /// </summary>
        public const string Id = "purchasing";

        /// <summary>
        /// Id of the page module: the In-App Purchasing page, listed while In-App Purchasing or App License Checker is
        /// on, which also gives the ONE store build its test store.
        /// </summary>
        public const string SettingsId = "purchase-settings";

        static PurchaseModule()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = Id,
                DisplayName = "In-App Purchasing",
                Description = "Purchases through OneSdk.Purchase, with the purchase adapter of the store chosen above.",
                DescriptionOn = "On: the game buys with OneSdk.Purchase in the store chosen above. Its keys, options and products are on the In-App Purchasing page.",
                DescriptionOff = "Off: purchasing is left out of the build, for an app that only checks its license. OneSdk.Purchase still compiles, but every call reports that the module is not installed.",
                Order = 100,
                EnabledProperty = OneSdkSettings.EnableInAppPurchasingProperty,
                IsEnabled = s => s.EnableInAppPurchasing,
                Validator = () => ProductChecks.Validate(),
            });
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = SettingsId,
                DisplayName = "In-App Purchasing settings",
                Description = "The In-App Purchasing page under ONE store.",
                Order = 101,
                IsEnabled = s => s.EnableInAppPurchasing || s.EnableAppLicenseChecker,
                Section = new PurchaseSettingsSection(),
                DevOptionValue = () => StoreSelection.IsGooglePlay ? null : OneSdkSettings.ToDevOptionValue(SettingsAssets.FindCore()?.DevOption ?? DevOption.None),
            });
        }
    }
}
