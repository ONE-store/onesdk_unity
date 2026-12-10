using System;
using System.Collections.Generic;
using System.IO;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Which onesdk-ios Swift package an iOS build adds to the Xcode project: its git address and the exact tag.
    /// </summary>
    /// <remarks>
    /// The package pins one address and tag. A developer of this plugin can point one project at another channel or
    /// build with <c>onesdk.ios.package</c> and <c>onesdk.ios.version</c> in <c>onesdk.local.properties</c> next to the
    /// project's Assets folder, a file that is not committed; game developers have no setting for it.
    /// </remarks>
    internal static class IosPackageSource
    {
        /// <summary>
        /// The Swift package the plugin is built against.
        /// </summary>
        internal const string DefaultUrl = "https://github.com/ONE-store/onesdk_ios.git";

        /// <summary>
        /// The exact tag of <see cref="DefaultUrl"/> the plugin is built against.
        /// </summary>
        internal const string DefaultVersion = "1.0.1";

        /// <summary>
        /// The file next to Assets that may override the package on one machine.
        /// </summary>
        internal const string LocalFile = "onesdk.local.properties";

        /// <summary>
        /// Key in <see cref="LocalFile"/> for the package's git address.
        /// </summary>
        internal const string UrlKey = "onesdk.ios.package";

        /// <summary>
        /// Key in <see cref="LocalFile"/> for the package's exact tag.
        /// </summary>
        internal const string VersionKey = "onesdk.ios.version";

        /// <summary>
        /// A package address and tag, and whether <see cref="LocalFile"/> changed either.
        /// </summary>
        internal readonly struct Source
        {
            public readonly string Url;
            public readonly string Version;
            public readonly bool Overridden;

            public Source(string url, string version, bool overridden)
            {
                Url = url;
                Version = version;
                Overridden = overridden;
            }

            public override string ToString() => $"{Url} @ {Version}{(Overridden ? " (" + LocalFile + ")" : "")}";
        }

        /// <summary>
        /// The package for the project whose root folder (the one holding Assets) is <paramref name="projectRoot"/>.
        /// </summary>
        internal static Source Resolve(string projectRoot)
        {
            var path = Path.Combine(projectRoot, LocalFile);
            return Resolve(File.Exists(path) ? ParseProperties(File.ReadAllText(path)) : null);
        }

        /// <summary>
        /// The package, with the values of <see cref="LocalFile"/> taking over the defaults; a missing or blank value
        /// keeps the default.
        /// </summary>
        /// <param name="local">the keys of <see cref="LocalFile"/>, or <see langword="null"/> without the file</param>
        internal static Source Resolve(IDictionary<string, string> local)
        {
            var url = Value(local, UrlKey);
            var version = Value(local, VersionKey);
            return new Source(url ?? DefaultUrl, version ?? DefaultVersion, url != null || version != null);
        }

        static string Value(IDictionary<string, string> properties, string key)
            => properties != null && properties.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        /// <summary>
        /// Reads the subset of the Java properties format that the project's properties files use: one
        /// <c>key=value</c> per line, <c>#</c> and <c>!</c> comment lines, blank lines; a later key wins.
        /// </summary>
        internal static Dictionary<string, string> ParseProperties(string text)
        {
            var properties = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == '!')
                {
                    continue;
                }

                var separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                properties[line.Substring(0, separator).Trim()] = line.Substring(separator + 1).Trim();
            }

            return properties;
        }
    }
}
