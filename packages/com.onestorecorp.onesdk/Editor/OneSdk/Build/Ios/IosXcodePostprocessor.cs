#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Adds onesdk-ios to the Xcode project Unity generated: the Swift package at the pinned tag, its product linked to
    /// UnityFramework (where the bridge compiles) and to the app (which embeds the dynamic frameworks), and the In-App
    /// Purchase capability. A simulator build also gets the StoreKit configuration of
    /// <see cref="OneSdkSettings.StoreKitConfiguration"/> in its Unity-iPhone scheme.
    /// </summary>
    /// <remarks>
    /// Compiled only when the active build target is iOS, because UnityEditor.iOS.Xcode exists only then;
    /// <see cref="IosBuildPreprocessor"/> stops an iOS build started from another target. Xcode downloads the package
    /// when it resolves the project.
    /// </remarks>
    internal sealed class IosXcodePostprocessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
            {
                return;
            }

            var settings = SettingsAssets.FindCore();
            var source = IosPackageSource.Resolve(IosBuildPreprocessor.ProjectRoot);
            var product = IosBuildRules.Product(settings != null && settings.EnableInAppPurchasing);

            var output = report.summary.outputPath;
            var projectPath = PBXProject.GetPBXProjectPath(output);
            if (File.ReadAllText(projectPath).Contains(source.Url))
            {
                // An Append build keeps the project of the last build, which already has the package.
                Debug.Log("[ONE SDK] The Xcode project already has " + source.Url + "; left as it is.");
            }
            else
            {
                AddPackage(projectPath, source, product);
            }

            if (PlayerSettings.iOS.sdkVersion == iOSSdkVersion.SimulatorSDK && settings != null && settings.EnableInAppPurchasing &&
                !string.IsNullOrWhiteSpace(settings.StoreKitConfiguration))
            {
                AddStoreKitConfiguration(output, projectPath, settings.StoreKitConfiguration);
            }
        }

        static void AddPackage(string projectPath, IosPackageSource.Source source, string product)
        {
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            var mainTarget = project.GetUnityMainTargetGuid();
            var packageGuid = project.AddRemotePackageReferenceAtVersion(source.Url, source.Version);
            project.AddRemotePackageFrameworkToProject(project.GetUnityFrameworkTargetGuid(), product, packageGuid, false);
            project.AddRemotePackageFrameworkToProject(mainTarget, product, packageGuid, false);
            project.WriteToFile(projectPath);

            var capabilities = new ProjectCapabilityManager(projectPath, null, targetGuid: mainTarget);
            capabilities.AddInAppPurchase();
            capabilities.WriteToFile();

            Debug.Log("[ONE SDK] Added the iOS package " + source + ", product " + product + ".");
        }

        /// <summary>
        /// Copies the StoreKit configuration next to the Xcode project, lists it among the project's files without adding
        /// it to a target (Xcode applies a scheme's StoreKit configuration only to a file of the project), and names it in
        /// the Unity-iPhone scheme's launch action. A later build replaces the file and the scheme's reference.
        /// </summary>
        /// <exception cref="BuildFailedException">The file is missing or the scheme has no launch action.</exception>
        static void AddStoreKitConfiguration(string output, string projectPath, string configuration)
        {
            var file = Path.Combine(IosBuildPreprocessor.ProjectRoot, configuration);
            var schemePath = Path.Combine(output, IosStoreKit.SchemePath);
            if (!File.Exists(file) || !File.Exists(schemePath))
            {
                throw new BuildFailedException($"[ONE SDK] StoreKit configuration not set: {file} or {schemePath} is missing.");
            }

            var fileName = Path.GetFileName(file);
            var scheme = IosStoreKit.WithConfiguration(File.ReadAllText(schemePath), fileName);
            if (scheme == null)
            {
                throw new BuildFailedException($"[ONE SDK] StoreKit configuration not set: {schemePath} has no LaunchAction.");
            }

            File.Copy(file, Path.Combine(output, fileName), true);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            if (project.FindFileGuidByProjectPath(fileName) == null)
            {
                project.AddFile(fileName, fileName, PBXSourceTree.Source);
                project.WriteToFile(projectPath);
            }

            File.WriteAllText(schemePath, scheme);
            Debug.Log("[ONE SDK] StoreKit configuration " + fileName + " set in the Unity-iPhone scheme.");
        }
    }
}
#endif
