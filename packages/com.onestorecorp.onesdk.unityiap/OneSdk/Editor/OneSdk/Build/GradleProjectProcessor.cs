#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Post-processes the unityLibrary module after Unity generates the gradle project, so developers do not need to
    /// edit the gradle files, the manifest or ProGuard files themselves.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description>build.gradle: the ONE SDK BOM and one implementation line per enabled module (resolved from Maven Central).</description></item>
    /// <item><description>AndroidManifest.xml: the test store meta-data only for Development Builds (the ONE SDK libraries declare their own &lt;queries&gt;).</description></item>
    /// <item><description>ProGuard: concatenates the rules of every enabled module and registers them in build.gradle, or appends them to proguard-unity.txt.</description></item>
    /// <item><description>Build marker: the plugin version, enabled modules and ONE SDK BOM version as a java resource, plus one manifest meta-data as a fallback.</description></item>
    /// </list>
    /// <para>
    /// Compiled only while the active build target is Android, which is why <see cref="BuildPreprocessor"/> fails an
    /// Android build started from another active platform. Not thread-safe; Unity runs build callbacks on the main thread.
    /// </para>
    /// </remarks>
    internal sealed class GradleProjectProcessor : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            PatchDependencies(unityLibraryPath);
            PatchManifest(unityLibraryPath);
            PatchProguard(unityLibraryPath);
            WriteVersionMarker(unityLibraryPath);
        }

        /// <summary>
        /// Writes the build marker as a java resource, which AGP packages at the APK root.
        /// </summary>
        static void WriteVersionMarker(string unityLibraryPath)
        {
            var text = BuildMarker(VersionMarkerBuilder.Build);
            var resourcesPath = Path.Combine(unityLibraryPath, "src", "main", "resources");
            Directory.CreateDirectory(resourcesPath);
            File.WriteAllText(Path.Combine(resourcesPath, VersionMarkerBuilder.FileName), text);
            Debug.Log($"[ONE SDK] Wrote the build marker {VersionMarkerBuilder.FileName}, packaged at the APK root.");
        }

        /// <summary>
        /// Marker of the enabled modules only, so that it states what the app actually ships.
        /// </summary>
        static string BuildMarker(Func<string, IEnumerable<string>, IEnumerable<string>, string> format)
        {
            var settings = SettingsAssets.FindCore();
            // Module coordinates carry no version and the marker skips them, so the BOM line is what records the ONE SDK version.
            return format(
                EditorEnvironment.PackageVersion,
                BuildRegistry.EnabledModules(settings).Select(m => m.Id),
                BuildRegistry.AndroidPlatforms(settings).Concat(BuildRegistry.AndroidPackages(settings)));
        }

        /// <summary>
        /// Replaces the marked block with the enabled modules' dependencies, so a module switched off since an earlier
        /// build loses its library even in a reused gradle project. When no module contributes a library, the block is
        /// removed.
        /// </summary>
        static void PatchDependencies(string unityLibraryPath)
        {
            var settings = SettingsAssets.FindCore();
            var platforms = BuildRegistry.AndroidPlatforms(settings).ToList();
            var specs = BuildRegistry.AndroidPackages(settings).ToList();
            var gradlePath = Path.Combine(unityLibraryPath, "build.gradle");
            if (!File.Exists(gradlePath))
            {
                if (specs.Count > 0)
                {
                    Debug.LogWarning($"[ONE SDK] build.gradle not found; ONE SDK dependencies were not added: {gradlePath}");
                }

                return;
            }

            var original = File.ReadAllText(gradlePath);
            var patched = GradleDependenciesPatcher.Apply(original, platforms, specs);
            if (patched == original)
            {
                return;
            }

            File.WriteAllText(gradlePath, patched);
            Debug.Log(specs.Count > 0
                ? $"[ONE SDK] Added ONE SDK dependencies to unityLibrary/build.gradle: {string.Join(", ", platforms.Concat(specs))}"
                : "[ONE SDK] Every module is switched off; removed the ONE SDK dependency block from unityLibrary/build.gradle.");
        }

        /// <summary>
        /// Writes the test store meta-data (Development Builds only, removed otherwise) and the inline build marker.
        /// </summary>
        static void PatchManifest(string unityLibraryPath)
        {
            var manifestPath = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[ONE SDK] AndroidManifest.xml not found; the ONE store meta-data was not written: {manifestPath}");
                return;
            }

            var settings = SettingsAssets.FindCore();
            var devOptionValue = BuildRegistry.DevOptionValue(settings);
            if (devOptionValue != null && !(BuildPreprocessor.DevelopmentBuild ?? EditorUserBuildSettings.development))
            {
                Debug.Log($"[ONE SDK] Release build: test store setting ({devOptionValue}) is not written to the manifest.");
                devOptionValue = null;
            }

            var doc = new XmlDocument();
            doc.Load(manifestPath);
            var changed = AndroidManifestPatcher.Patch(doc, devOptionValue);
            // Fallback for the java resource marker, which a project that excludes java resources in packagingOptions drops.
            changed |= AndroidManifestPatcher.SetMetaData(doc, VersionMarkerBuilder.MetaDataName, BuildMarker(VersionMarkerBuilder.BuildInline));
            if (changed)
            {
                doc.Save(manifestPath);
            }

            if (devOptionValue != null)
            {
                Debug.Log($"[ONE SDK] Wrote onestore:dev_option={devOptionValue} (Development Build) to AndroidManifest.");
            }
        }

        /// <summary>
        /// Writes the enabled modules' rules to proguard-onestore.txt and registers it next to proguard-unity.txt in
        /// build.gradle; without that reference, appends the rules to proguard-unity.txt instead.
        /// </summary>
        static void PatchProguard(string unityLibraryPath)
        {
            var rules = BuildRegistry.CollectProguardRules(SettingsAssets.FindCore(), out var missing);
            foreach (var module in missing)
            {
                Debug.LogWarning($"[ONE SDK] ProGuard rules file of module '{module}' not found; skipped.");
            }

            if (string.IsNullOrEmpty(rules))
            {
                return;
            }

            var gradlePath = Path.Combine(unityLibraryPath, "build.gradle");
            var gradleText = File.Exists(gradlePath) ? File.ReadAllText(gradlePath) : null;

            var patchedGradle = ProguardPatcher.RegisterInGradle(gradleText);
            if (patchedGradle != null || (gradleText != null && gradleText.Contains(ProguardPatcher.RulesFileName)))
            {
                File.WriteAllText(Path.Combine(unityLibraryPath, ProguardPatcher.RulesFileName), rules);
                if (patchedGradle != null)
                {
                    File.WriteAllText(gradlePath, patchedGradle);
                }

                Debug.Log($"[ONE SDK] Registered ProGuard rules as {ProguardPatcher.RulesFileName}.");
                return;
            }

            // No proguard-unity.txt reference in build.gradle to register next to, so append to the file itself.
            var unityRulesPath = Path.Combine(unityLibraryPath, "proguard-unity.txt");
            var existing = File.Exists(unityRulesPath) ? File.ReadAllText(unityRulesPath) : string.Empty;
            File.WriteAllText(unityRulesPath, ProguardPatcher.AppendRules(existing, rules));
            Debug.Log("[ONE SDK] Appended ProGuard rules to proguard-unity.txt.");
        }
    }
}
#endif
