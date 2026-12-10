using System.Collections.Generic;
using UnityEditor;
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    /// <summary>
    /// Describes the Unity IAP custom store to the core editor: its page, the test store meta-data and pre-build
    /// validation. It has no switch of its own; it is part of a build while the core In-App Purchasing module is.
    /// </summary>
    /// <remarks>
    /// The ONE SDK purchase adapter, the license key and the ProGuard rules belong to the core In-App Purchasing module
    /// (com.onestorecorp.onesdk). This assembly only compiles when com.unity.purchasing 5.4+ is installed (asmdef
    /// versionDefines), so without it the module does not register and its page is missing from the ONE store page.
    /// </remarks>
    [InitializeOnLoad]
    static class UnityIapModule
    {
        /// <summary>
        /// Module id; also its entry in the build marker.
        /// </summary>
        public const string Id = "unityiap";

        /// <summary>
        /// Lowest com.unity.purchasing version the custom store was verified with, inclusive.
        /// </summary>
        public const string VerifiedPurchasingMin = "5.4.0";

        /// <summary>
        /// First com.unity.purchasing version outside the verified range; a new major version may change the custom
        /// store API.
        /// </summary>
        public const string VerifiedPurchasingMaxExclusive = "6.0.0";

        static UnityIapModule()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor
            {
                Id = Id,
                DisplayName = "Unity IAP custom store",
                Description = "ONE store as a Unity IAP custom store; its options and ONE store Overrides are on its own page.",
                Order = 110,
                IsEnabled = s => s.EnableInAppPurchasing,
                Section = new PurchasingSettingsSection(),
                Validator = Validate,
                DevOptionValue = () => OneStorePurchasingSettings.ToDevOptionValue(FindSettings()?.DevOption ?? DevOption.None),
            });
        }

        /// <summary>
        /// The purchasing settings asset, or null when the project has none yet. Never creates one.
        /// </summary>
        public static OneStorePurchasingSettings FindSettings()
            => SettingsAssets.Find<OneStorePurchasingSettings>(OneStorePurchasingSettings.DefaultResourceName);

        /// <summary>
        /// Installed com.unity.purchasing version, or null when it cannot be determined.
        /// </summary>
        public static string GetPurchasingVersion()
            => EditorEnvironment.GetPackageVersion(typeof(UnityIAPServices).Assembly);

        /// <summary>
        /// Pre-build checks of the module: where the purchasing settings asset sits, the Unity IAP Catalog and ONE store
        /// Overrides, and the Unity IAP version.
        /// </summary>
        public static IEnumerable<BuildValidator.Finding> Validate()
        {
            var settings = FindSettings();
            var catalog = CatalogSync.ReadUnityCatalog(out var catalogError);
            return Validate(settings, settings == null || SettingsAssets.IsLoadableAtRuntime(settings, OneStorePurchasingSettings.DefaultResourceName),
                catalog, catalogError, GetPurchasingVersion());
        }

        /// <summary>
        /// The checks of <see cref="Validate()"/> on given inputs, so tests need neither the assets nor the package.
        /// </summary>
        /// <param name="settings">the purchasing settings, or null when the project has none yet</param>
        /// <param name="settingsLoadable">whether Resources.Load finds the settings asset</param>
        /// <param name="catalog">the Unity IAP Catalog; null when its file cannot be read</param>
        /// <param name="catalogError">why the catalog could not be read, or null</param>
        /// <param name="purchasingVersion">installed com.unity.purchasing version, or null</param>
        internal static List<BuildValidator.Finding> Validate(OneStorePurchasingSettings settings, bool settingsLoadable, ProductCatalog catalog,
            string catalogError, string purchasingVersion)
        {
            var findings = new List<BuildValidator.Finding>();
            if (settings != null && !settingsLoadable)
            {
                findings.Add(BuildValidator.Finding.Error(
                    $"{OneStorePurchasingSettings.DefaultResourceName}.asset is at {AssetDatabase.GetAssetPath(settings)}, where OneStorePurchasing.Register() " +
                    "cannot load it. Move it directly into a Resources folder that is not inside an Editor folder."));
            }

            findings.AddRange(CatalogOverrides.Validate(catalog, catalogError, settings?.MonthlyProductIds));

            if (!EditorEnvironment.IsVersionInRange(purchasingVersion, VerifiedPurchasingMin, VerifiedPurchasingMaxExclusive))
            {
                findings.Add(BuildValidator.Finding.Warning(
                    $"Unity IAP {purchasingVersion ?? "(unknown)"} is not verified with this package (verified: {VerifiedPurchasingMin} up to {VerifiedPurchasingMaxExclusive}). " +
                    "It may still work; test purchases on a device."));
            }

            return findings;
        }
    }
}
