using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Warns when a custom Gradle template switched on in Player Settings lacks what the ONE SDK dependencies need:
    /// mavenCentral() in settingsTemplate.gradle and android.useAndroidX=true (or the Unity placeholder that writes it)
    /// in gradleTemplate.properties. Unity's default templates have both, so nothing is checked while a template is off.
    /// </summary>
    /// <remarks>
    /// Findings are warnings only; a mirror of Maven Central or a hand-written property is a legitimate setup this check
    /// cannot see. The text checks are separate from the file and Player Settings reads so EditMode tests cover them.
    /// Not thread-safe; <see cref="Run"/> reads Player Settings on the Unity main thread.
    /// </remarks>
    internal static class GradleTemplateCheck
    {
        internal const string SettingsTemplatePath = "Assets/Plugins/Android/settingsTemplate.gradle";
        internal const string PropertiesTemplatePath = "Assets/Plugins/Android/gradleTemplate.properties";
        internal const string AdditionalPropertiesPlaceholder = "**ADDITIONAL_PROPERTIES**";

        internal const string MissingMavenCentral =
            "Custom Gradle Settings Template (" + SettingsTemplatePath + ") has no mavenCentral(), so Gradle cannot download the ONE SDK libraries from Maven Central and the build fails. " +
            "Add mavenCentral() to the repositories in its dependencyResolutionManagement block, or turn off Custom Gradle Settings Template in Player Settings > Publishing Settings. " +
            "If you reach Maven Central through a mirror, you can ignore this warning.";

        internal const string MissingAndroidX =
            "Custom Gradle Properties Template (" + PropertiesTemplatePath + ") has neither " + AdditionalPropertiesPlaceholder + " nor android.useAndroidX=true. " +
            "Unity writes android.useAndroidX=true in place of " + AdditionalPropertiesPlaceholder + ", and without it the AndroidX libraries that ONE SDK pulls in (through Google Play Billing) can fail the Gradle build. " +
            "Put the " + AdditionalPropertiesPlaceholder + " line back, or turn off Custom Gradle Properties Template in Player Settings > Publishing Settings.";

        static readonly Regex BlockComment = new Regex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
        // mavenCentral() or mavenCentral { content { ... } }
        static readonly Regex MavenCentral = new Regex(@"\bmavenCentral\s*[({]", RegexOptions.Compiled);
        static readonly Regex UseAndroidX = new Regex(@"^android\.useAndroidX\s*[=:]\s*true$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// Checks the project as it is now: the two custom templates switched on in Player Settings, read from disk.
        /// </summary>
        /// <returns>
        /// The warnings; empty when both templates are off or fine.
        /// </returns>
        internal static List<BuildValidator.Finding> Run()
        {
            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            return Check(
                IsTemplateOn("useCustomGradleSettingsTemplate"), ReadOrNull(Path.Combine(projectRoot, SettingsTemplatePath)),
                IsTemplateOn("useCustomGradlePropertiesTemplate"), ReadOrNull(Path.Combine(projectRoot, PropertiesTemplatePath)));
        }

        /// <summary>
        /// The warnings for the given template switches and contents. A template that is off or has no file is skipped,
        /// because Unity then uses its default template.
        /// </summary>
        /// <param name="settingsTemplateOn">Custom Gradle Settings Template is on in Player Settings</param>
        /// <param name="settingsTemplate">settingsTemplate.gradle text, or null when the file does not exist</param>
        /// <param name="propertiesTemplateOn">Custom Gradle Properties Template is on in Player Settings</param>
        /// <param name="propertiesTemplate">gradleTemplate.properties text, or null when the file does not exist</param>
        internal static List<BuildValidator.Finding> Check(bool settingsTemplateOn, string settingsTemplate, bool propertiesTemplateOn, string propertiesTemplate)
        {
            var findings = new List<BuildValidator.Finding>();
            if (settingsTemplateOn && settingsTemplate != null && !HasMavenCentral(settingsTemplate))
            {
                findings.Add(BuildValidator.Finding.Warning(MissingMavenCentral));
            }

            if (propertiesTemplateOn && propertiesTemplate != null && !HasAndroidX(propertiesTemplate))
            {
                findings.Add(BuildValidator.Finding.Warning(MissingAndroidX));
            }

            return findings;
        }

        /// <summary>
        /// Whether settings.gradle text declares mavenCentral() outside // and /* */ comments.
        /// </summary>
        internal static bool HasMavenCentral(string settingsGradle)
        {
            var code = BlockComment.Replace(settingsGradle ?? string.Empty, string.Empty);
            return Lines(code).Select(StripLineComment).Any(line => MavenCentral.IsMatch(line));
        }

        /// <summary>
        /// Whether gradle.properties text keeps the Unity placeholder or sets android.useAndroidX=true itself, outside
        /// # and ! comment lines.
        /// </summary>
        internal static bool HasAndroidX(string gradleProperties)
            => Lines(gradleProperties ?? string.Empty).Select(l => l.Trim())
                .Where(l => !l.StartsWith("#", StringComparison.Ordinal) && !l.StartsWith("!", StringComparison.Ordinal))
                .Any(l => l == AdditionalPropertiesPlaceholder || UseAndroidX.IsMatch(l));

        static IEnumerable<string> Lines(string text) => text.Split('\n').Select(l => l.TrimEnd('\r'));

        static string StripLineComment(string line)
        {
            var comment = line.IndexOf("//", StringComparison.Ordinal);
            return comment < 0 ? line : line.Substring(0, comment);
        }

        static string ReadOrNull(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

        /// <summary>
        /// A Player Settings template switch, read from the serialized player settings since Unity has no public API for
        /// it; true when the switch cannot be read, so an existing file is still checked.
        /// </summary>
        static bool IsTemplateOn(string propertyName)
        {
            var playerSettings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            if (playerSettings == null)
            {
                return true;
            }

            using (var serialized = new SerializedObject(playerSettings))
            {
                var property = serialized.FindProperty(propertyName);
                if (property == null)
                {
                    return true;
                }

                return property.propertyType == SerializedPropertyType.Boolean ? property.boolValue : property.intValue != 0;
            }
        }
    }
}
