using System.Collections.Generic;
using System.Linq;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Builds the build marker that records which ONE SDK for Unity plugin, modules and ONE SDK version an app was built
    /// with.
    /// </summary>
    /// <remarks>
    /// The same entries are written twice: as a java resource under unityLibrary/src/main/resources, which AGP packages
    /// at the APK root (base/root in an app bundle), and as one manifest meta-data, which survives a project that
    /// excludes java resources in packagingOptions. Only the enabled modules are listed. Text generation only, covered
    /// by EditMode tests. Thread-safe; it keeps no state.
    /// </remarks>
    public static class VersionMarkerBuilder
    {
        /// <summary>
        /// Vendor prefixed so that it cannot collide with a java resource of another dependency.
        /// </summary>
        public const string FileName = "onesdk-unity.properties";
        /// <summary>
        /// Meta-data name of the inline form, following the onestore:dev_option convention.
        /// </summary>
        public const string MetaDataName = "onesdk:unity";
        /// <summary>
        /// Key of the Unity package version.
        /// </summary>
        public const string PluginVersionKey = "onesdk.unity.plugin";

        /// <summary>
        /// Key of the comma-separated ids of the enabled modules.
        /// </summary>
        public const string ModulesKey = "onesdk.unity.modules";

        /// <summary>
        /// First line of the properties form.
        /// </summary>
        public const string Header = "# ONE SDK for Unity build marker (auto-generated, do not edit)";

        const string UnknownVersion = "unknown";

        /// <summary>
        /// The properties form: a header, the plugin version, the enabled module ids and one line per versioned Maven
        /// coordinate (in practice the ONE SDK BOM, since module coordinates carry no version).
        /// </summary>
        public static string Build(string pluginVersion, IEnumerable<string> moduleIds, IEnumerable<string> androidPackageSpecs)
        {
            var lines = Entries(pluginVersion, moduleIds, androidPackageSpecs).Select(e => $"{e.Key}={e.Value}");
            return Header + "\n" + string.Join("\n", lines) + "\n";
        }

        /// <summary>
        /// The same entries on one line for a manifest meta-data value. Keys are identical to the properties form,
        /// so both can be parsed the same way; entries are separated by ';' and only the module list contains ','.
        /// </summary>
        public static string BuildInline(string pluginVersion, IEnumerable<string> moduleIds, IEnumerable<string> androidPackageSpecs)
        {
            return string.Join(";", Entries(pluginVersion, moduleIds, androidPackageSpecs).Select(e => $"{e.Key}={e.Value}"));
        }

        /// <summary>
        /// Ordered marker entries. Gradle coordinates that are not 'group:artifact:version' are skipped, and the
        /// module list is omitted when no module is enabled.
        /// </summary>
        static IEnumerable<KeyValuePair<string, string>> Entries(string pluginVersion, IEnumerable<string> moduleIds, IEnumerable<string> androidPackageSpecs)
        {
            var ids = Clean(moduleIds).ToList();
            yield return new KeyValuePair<string, string>(PluginVersionKey,
                string.IsNullOrWhiteSpace(pluginVersion) ? UnknownVersion : pluginVersion.Trim());

            if (ids.Count > 0)
            {
                yield return new KeyValuePair<string, string>(ModulesKey, string.Join(",", ids));
            }

            foreach (var spec in Clean(androidPackageSpecs))
            {
                var parts = spec.Split(':').Select(p => p.Trim()).ToArray();
                if (parts.Length != 3 || parts.Any(string.IsNullOrEmpty))
                {
                    continue;
                }

                yield return new KeyValuePair<string, string>(KeyFor(parts[1]), parts[2]);
            }
        }

        /// <summary>
        /// Marker key of an artifact, its id with '.' for '-': 'onesdk-bom' becomes 'onesdk.bom'.
        /// </summary>
        static string KeyFor(string artifactId) => artifactId.Replace('-', '.');

        static IEnumerable<string> Clean(IEnumerable<string> values)
            => (values ?? Enumerable.Empty<string>()).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct();
    }
}
