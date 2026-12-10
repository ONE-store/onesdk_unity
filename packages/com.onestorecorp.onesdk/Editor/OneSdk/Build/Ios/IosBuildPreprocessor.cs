using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Checks the project right before an iOS build: the settings asset, the product catalog, the minimum iOS version and
    /// the Xcode project type. An error stops the build with what to change; a warning is only logged.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; Unity runs build callbacks on the main thread.
    /// </remarks>
    internal sealed class IosBuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
            {
                return;
            }

#if !UNITY_IOS
            // The Xcode post-processor compiles only under UNITY_IOS, which follows the active build target. A scripted
            // iOS build started from another active platform would ship without onesdk-ios and fail on the device instead.
            throw new BuildFailedException("[ONE SDK] The active build target is not iOS, so the ONE SDK Xcode post-processing is not compiled. " +
                                           "Switch the platform to iOS first, or start Unity with -buildTarget iOS.");
#else
            var settings = SettingsAssets.FindCore();
            string firstError = null;
            var simulator = PlayerSettings.iOS.sdkVersion == iOSSdkVersion.SimulatorSDK;
            foreach (var finding in Findings(settings, SettingsAssets.IsLoadableAtRuntime(settings, OneSdkSettings.DefaultResourceName), ProductChecks.Validate,
                         () => simulator ? StoreKitChecks(settings) : new List<BuildValidator.Finding>()))
            {
                if (finding.IsError)
                {
                    Debug.LogError("[ONE SDK] " + finding.Message);
                    firstError = firstError ?? finding.Message;
                }
                else
                {
                    Debug.LogWarning("[ONE SDK] " + finding.Message);
                }
            }

            if (firstError != null)
            {
                throw new BuildFailedException("[ONE SDK] " + firstError);
            }

            var problems = IosBuildRules.Problems(PlayerSettings.iOS.targetOSVersionString, Application.unityVersion, XcodeProjectType());
            foreach (var problem in problems)
            {
                Debug.LogError("[ONE SDK] " + problem);
            }

            if (problems.Count > 0)
            {
                throw new BuildFailedException("[ONE SDK] " + problems[0]);
            }

            Debug.Log("[ONE SDK] iOS package " + IosPackageSource.Resolve(ProjectRoot) + ", product " +
                      IosBuildRules.Product(settings.EnableInAppPurchasing));
#endif
        }

        /// <summary>
        /// The settings checks of an iOS build: the shared settings asset, and the product catalog and the StoreKit
        /// configuration when purchasing is on. The App License Checker's license key and the ONE store and Google Play
        /// key warnings are left out, because they belong to Android builds.
        /// </summary>
        /// <param name="settings">the shared settings asset, or null when the project has none</param>
        /// <param name="settingsLoadableAtRuntime">whether the asset sits where Resources.Load finds it</param>
        /// <param name="catalogChecks">the product catalog checks (<see cref="ProductChecks.Validate()"/>)</param>
        /// <param name="storeKitChecks">the StoreKit configuration checks of a simulator build
        /// (<see cref="StoreKitChecks"/>), or null for none</param>
        /// <returns>
        /// The findings in check order; empty when everything is fine.
        /// </returns>
        internal static List<BuildValidator.Finding> Findings(OneSdkSettings settings, bool settingsLoadableAtRuntime,
                                                              Func<IEnumerable<BuildValidator.Finding>> catalogChecks,
                                                              Func<IEnumerable<BuildValidator.Finding>> storeKitChecks = null)
        {
            var findings = BuildValidator.ValidateCore(settings, settingsLoadableAtRuntime, false);
            if (settings != null && settings.EnableInAppPurchasing)
            {
                findings.AddRange(catalogChecks());
                if (storeKitChecks != null)
                {
                    findings.AddRange(storeKitChecks());
                }
            }

            return findings;
        }

        /// <summary>
        /// <see cref="IosStoreKit.Check"/> of the project as it is now: the settings' StoreKit configuration against the
        /// Product Catalog. The settings page shows the same findings.
        /// </summary>
        /// <param name="settings">the shared settings asset</param>
        internal static List<BuildValidator.Finding> StoreKitChecks(OneSdkSettings settings)
            => IosStoreKit.Check(ProjectRoot, settings.StoreKitConfiguration,
                SettingsAssets.Find<OneSdkProducts>(OneSdkProducts.DefaultResourceName)?.Products);

        /// <summary>
        /// The folder that holds Assets, where <see cref="IosPackageSource.LocalFile"/> lives.
        /// </summary>
        internal static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        /// <summary>
        /// Player Settings' Xcode project type, read from the serialized player settings because only Unity 6.5 and
        /// later have it (0 Objective-C); <see langword="null"/> where the setting does not exist.
        /// </summary>
        internal static int? XcodeProjectType()
        {
            var playerSettings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            if (playerSettings == null)
            {
                return null;
            }

            using (var serialized = new SerializedObject(playerSettings))
            {
                var property = serialized.FindProperty("xcodeProjectType");
                var readable = property != null &&
                               (property.propertyType == SerializedPropertyType.Integer || property.propertyType == SerializedPropertyType.Enum);
                return readable ? property.intValue : (int?)null;
            }
        }
    }
}
