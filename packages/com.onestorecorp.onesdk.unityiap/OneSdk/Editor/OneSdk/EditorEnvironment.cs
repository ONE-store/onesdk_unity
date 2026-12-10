using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Editor environment facts shared by the settings page and the build validation of every ONE store module.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; called only from the Unity main thread.
    /// </remarks>
    public static class EditorEnvironment
    {
        /// <summary>
        /// UPM name of this package, as it appears under the project's Packages folder.
        /// </summary>
        public const string PackageName = "com.onestorecorp.onesdk.unityiap";

        /// <summary>
        /// ONE Console, where the license key and products are registered.
        /// </summary>
        public const string OneConsoleUrl = "https://dev.onestore.net";

        /// <summary>
        /// The fields read from this package's package.json; names are the JSON keys.
        /// </summary>
        [Serializable]
        class PackageManifest
        {
            public string version;
            public string unity;
        }

        static PackageManifest _manifest;

        /// <summary>
        /// package.json of this package, read once per domain. Empty fields when it cannot be read.
        /// </summary>
        static PackageManifest Manifest
        {
            get
            {
                if (_manifest == null)
                {
                    _manifest = new PackageManifest();
                    try
                    {
                        var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(EditorEnvironment).Assembly);
                        var path = info != null ? Path.Combine(info.resolvedPath, "package.json") : null;
                        if (path != null && File.Exists(path))
                        {
                            _manifest = UnityEngine.JsonUtility.FromJson<PackageManifest>(File.ReadAllText(path)) ?? _manifest;
                        }
                    }
                    catch (Exception)
                    {
                        // Leave the empty manifest; callers show "(unknown)".
                    }
                }

                return _manifest;
            }
        }

        /// <summary>
        /// This package's version from package.json, or null.
        /// </summary>
        public static string PackageVersion => string.IsNullOrEmpty(Manifest.version) ? null : Manifest.version;

        /// <summary>
        /// Minimum supported Unity Editor version from package.json "unity", or null.
        /// </summary>
        /// <remarks>
        /// Read from package.json rather than kept as a constant so that the two cannot drift apart.
        /// </remarks>
        public static string MinUnityVersion => string.IsNullOrEmpty(Manifest.unity) ? null : Manifest.unity;

        /// <summary>
        /// Version of the UPM package that contains the given assembly, or null.
        /// </summary>
        public static string GetPackageVersion(Assembly assembly)
        {
            return UnityEditor.PackageManager.PackageInfo.FindForAssembly(assembly)?.version;
        }

        /// <summary>
        /// Absolute path of a file inside this package. Works for embedded and cached packages.
        /// </summary>
        public static string GetPackageFilePath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine("Packages", PackageName, relativePath));
        }

        /// <summary>
        /// Whether a version string such as "5.4.3" is within [min, maxExclusive).
        /// </summary>
        /// <remarks>
        /// Pre-release and build suffixes ("-preview", "+build") and Unity release suffixes ("f3") are ignored. Any
        /// version that cannot be parsed, including null, is out of range.
        /// </remarks>
        public static bool IsVersionInRange(string version, string min, string maxExclusive)
        {
            if (!TryParse(version, out var v) || !TryParse(min, out var lo) || !TryParse(maxExclusive, out var hi))
            {
                return false;
            }

            return v >= lo && v < hi;
        }

        /// <summary>
        /// Parses the numeric part of a package or editor version, padding a missing minor or patch with zero.
        /// </summary>
        static bool TryParse(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            var core = text.Split('-', '+')[0];
            // Unity editor versions look like "2022.3.62f3"; drop the release suffix.
            var suffix = core.IndexOfAny(new[] { 'f', 'a', 'b', 'p' });
            if (suffix > 0 && core.IndexOf('.') >= 0 && suffix > core.LastIndexOf('.'))
            {
                core = core.Substring(0, suffix);
            }
            var parts = core.Split('.');
            if (parts.Length < 3)
            {
                core += string.Concat(Enumerable.Repeat(".0", 3 - parts.Length));
            }

            return Version.TryParse(core, out version);
        }
    }
}
