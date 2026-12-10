using System.Collections.Generic;
using System.IO;
using DebugSymbolFormat = Unity.Android.Types.DebugSymbolFormat;
using DebugSymbolLevel = Unity.Android.Types.DebugSymbolLevel;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Builds the game as an arm64 IL2CPP APK or AAB from the command line, into <c>Builds/</c> of this project.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Run with <c>Unity -batchmode -projectPath samples/UnityIap -buildTarget Android -executeMethod
    /// Sample.Game.Editor.SampleApkBuilder.&lt;entry point&gt; -quit</c>.
    /// The signed entry points read <c>onesdk-demo-release.properties</c> from this project's folder at build time; the file
    /// and the keystore it names are not in the repository. Passwords are never logged, only the property names
    /// found. The player settings a build changes are put back afterwards, so a build leaves ProjectSettings
    /// untouched. Every entry point exits the editor when it is done, with 0 on success and 1 otherwise, so they
    /// are for batch mode only.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class SampleApkBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/Game.unity";
        const string OutputFolder = "Builds";
        /// <summary>Launcher name of a Development Build, so it tells apart from the ONE SDK sample on one device.</summary>
        const string DevelopmentLabel = "Coin Runner Classic";
        const string PropertiesFile = "onesdk-demo-release.properties";
        const string DefaultKeystore = "onesdk-demo-release.jks";
        const string DefaultAlias = "onesdk-demo-release";

        /// <summary>
        /// Development Build signed with the Android debug key.
        /// </summary>
        public static void BuildDevelopment() => Build("coin-runner-dev.apk", development: true, signed: false);

        /// <summary>
        /// Development Build signed with the project's keystore.
        /// </summary>
        /// <remarks>
        /// ONE store checks the APK signature against the registration in ONE Console, so purchases work, and the
        /// build still carries the development conveniences: android:debuggable and, when a test store is chosen in
        /// the ONE store project settings, the test-store meta-data (onestore:dev_option).
        /// </remarks>
        public static void BuildDevelopmentSigned() => Build("coin-runner-dev-signed.apk", development: true, signed: true);

        /// <summary>
        /// Release build signed with the project's keystore, without the development meta-data.
        /// </summary>
        public static void BuildRelease() => Build("coin-runner-release.apk", development: false, signed: true);

        /// <summary>
        /// Release build as an Android App Bundle, for uploading to ONE Console.
        /// </summary>
        /// <remarks>
        /// Same as <see cref="BuildRelease"/> but an AAB carrying the native symbol tables. ONE store makes the APKs from
        /// it and checks their signature against the registration in ONE Console, so the key registered there must
        /// be the one in <c>onesdk-demo-release.properties</c>.
        /// </remarks>
        public static void BuildReleaseBundle() => Build("coin-runner-release.aab", development: false, signed: true, bundle: true);

        /// <summary>
        /// Builds one APK, or with <paramref name="bundle"/> one AAB, into <c>Builds/</c>, restores the player
        /// settings, and exits the editor.
        /// </summary>
        /// <remarks>
        /// A <c>-versionCode &lt;n&gt;</c> command-line argument overrides the project's version code for this build
        /// only, since every store upload needs a higher one.
        /// </remarks>
        static void Build(string fileName, bool development, bool signed, bool bundle = false)
        {
            var saved = PlayerSettingsSnapshot.Take();
            bool succeeded = false;
            try
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                if (!ApplyVersionCodeArgument())
                {
                    return;
                }

                EditorUserBuildSettings.buildAppBundle = bundle;
                if (bundle)
                {
                    UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
                    UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.IncludeInBundle;
                }

                EditorUserBuildSettings.development = development;
                if (development)
                {
                    PlayerSettings.productName = DevelopmentLabel;
                }

                PlayerSettings.Android.useCustomKeystore = false;
                if (signed && !ApplyProjectKeystore())
                {
                    return;
                }

                Directory.CreateDirectory(OutputFolder);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = Path.Combine(OutputFolder, fileName),
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = development ? BuildOptions.Development : BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                Debug.Log("[Sample] build " + report.summary.result + ": " + options.locationPathName + ", "
                          + report.summary.totalSize + " bytes, " + report.summary.totalErrors + " errors");
                succeeded = report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                saved.Restore();
                EditorApplication.Exit(succeeded ? 0 : 1);
            }
        }

        /// <summary>
        /// Applies the <c>-versionCode &lt;n&gt;</c> command-line argument, when given, to the player settings.
        /// </summary>
        /// <returns>
        /// <see langword="false"/>, after logging why, when the argument has no positive number after it.
        /// </returns>
        static bool ApplyVersionCodeArgument()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-versionCode");
            if (index < 0)
            {
                Debug.Log("[Sample] version code " + PlayerSettings.Android.bundleVersionCode + " (project)");
                return true;
            }

            if (index + 1 >= args.Length || !int.TryParse(args[index + 1], out int versionCode) || versionCode <= 0)
            {
                Debug.LogError("[Sample] -versionCode needs a positive number after it");
                return false;
            }

            PlayerSettings.Android.bundleVersionCode = versionCode;
            Debug.Log("[Sample] version code " + versionCode + " (-versionCode)");
            return true;
        }

        /// <summary>
        /// Points the player settings at the keystore named in <c>onesdk-demo-release.properties</c>.
        /// </summary>
        /// <returns>
        /// <see langword="false"/>, after logging why, when the file, its passwords or the keystore are missing.
        /// </returns>
        /// <remarks>
        /// The property names are matched loosely, because the file is usually shared with a Gradle build and
        /// different templates spell the same keys differently.
        /// </remarks>
        static bool ApplyProjectKeystore()
        {
            string propertiesPath = Path.GetFullPath(PropertiesFile);
            if (!File.Exists(propertiesPath))
            {
                Debug.LogError("[Sample] " + PropertiesFile + " not found at " + propertiesPath);
                return false;
            }

            var values = new Dictionary<string, string>();
            foreach (string raw in File.ReadAllLines(propertiesPath))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.Length == 0 || line.StartsWith("#") || eq <= 0)
                {
                    continue;
                }

                values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            Debug.Log("[Sample] " + PropertiesFile + " keys: " + string.Join(", ", values.Keys));
            string storePass = First(values, "storePassword", "keystore.password", "keystorePassword", "storePass", "keystorePass");
            string keyPass = First(values, "keyPassword", "keyalias.password", "keyaliasPassword", "keyPass", "keyaliasPass");
            string alias = First(values, "keyAlias", "keyalias", "keyalias.name", "alias") ?? DefaultAlias;
            string storeFile = First(values, "storeFile", "keystore", "keystore.path", "storePath");
            if (storePass == null || keyPass == null)
            {
                Debug.LogError("[Sample] " + PropertiesFile + " has no recognised password keys (storePassword/keyPassword or similar)");
                return false;
            }

            string storePath = ResolveKeystore(storeFile, Path.GetDirectoryName(propertiesPath));
            if (storePath == null)
            {
                Debug.LogError("[Sample] keystore file not found next to " + PropertiesFile);
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = storePath;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = keyPass;
            Debug.Log("[Sample] signing with " + Path.GetFileName(storePath) + " alias " + alias);
            return true;
        }

        /// <summary>
        /// The keystore's full path, or <see langword="null"/> when no candidate exists.
        /// </summary>
        /// <remarks>
        /// storeFile is often written for Gradle, relative to some module folder, so it is tried as given and then
        /// by file name alone, both next to the properties file, and last the default keystore name.
        /// </remarks>
        static string ResolveKeystore(string storeFile, string propertiesDir)
        {
            var candidates = new List<string>();
            if (storeFile != null)
            {
                candidates.Add(Path.IsPathRooted(storeFile) ? storeFile : Path.GetFullPath(Path.Combine(propertiesDir, storeFile)));
                candidates.Add(Path.Combine(propertiesDir, Path.GetFileName(storeFile)));
            }

            candidates.Add(Path.Combine(propertiesDir, DefaultKeystore));
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// The value of the first of <paramref name="keys"/> that is present and not empty, or
        /// <see langword="null"/>.
        /// </summary>
        static string First(Dictionary<string, string> values, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (values.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }

            return null;
        }

        /// <summary>
        /// The serialized settings a build overrides. Passwords are not serialized, so they are not kept.
        /// </summary>
        readonly struct PlayerSettingsSnapshot
        {
            readonly AndroidArchitecture _architectures;
            readonly ScriptingImplementation _backend;
            readonly bool _appBundle;
            readonly DebugSymbolLevel _symbolLevel;
            readonly DebugSymbolFormat _symbolFormat;
            readonly int _versionCode;
            readonly bool _development;
            readonly bool _customKeystore;
            readonly string _keystoreName;
            readonly string _aliasName;
            readonly string _productName;

            PlayerSettingsSnapshot(AndroidArchitecture architectures, ScriptingImplementation backend, bool appBundle,
                DebugSymbolLevel symbolLevel, DebugSymbolFormat symbolFormat, int versionCode, bool development,
                bool customKeystore, string keystoreName, string aliasName, string productName)
            {
                _productName = productName;
                _architectures = architectures;
                _backend = backend;
                _appBundle = appBundle;
                _symbolLevel = symbolLevel;
                _symbolFormat = symbolFormat;
                _versionCode = versionCode;
                _development = development;
                _customKeystore = customKeystore;
                _keystoreName = keystoreName;
                _aliasName = aliasName;
            }

            public static PlayerSettingsSnapshot Take() => new PlayerSettingsSnapshot(
                PlayerSettings.Android.targetArchitectures,
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android),
                EditorUserBuildSettings.buildAppBundle,
                UserBuildSettings.DebugSymbols.level,
                UserBuildSettings.DebugSymbols.format,
                PlayerSettings.Android.bundleVersionCode,
                EditorUserBuildSettings.development,
                PlayerSettings.Android.useCustomKeystore,
                PlayerSettings.Android.keystoreName,
                PlayerSettings.Android.keyaliasName,
                PlayerSettings.productName);

            public void Restore()
            {
                PlayerSettings.Android.targetArchitectures = _architectures;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, _backend);
                EditorUserBuildSettings.buildAppBundle = _appBundle;
                UserBuildSettings.DebugSymbols.level = _symbolLevel;
                UserBuildSettings.DebugSymbols.format = _symbolFormat;
                PlayerSettings.Android.bundleVersionCode = _versionCode;
                EditorUserBuildSettings.development = _development;
                PlayerSettings.Android.useCustomKeystore = _customKeystore;
                PlayerSettings.Android.keystoreName = _keystoreName;
                PlayerSettings.Android.keyaliasName = _aliasName;
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;
                PlayerSettings.productName = _productName;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
