using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Run with <c>Unity -batchmode -projectPath samples/OneSdk -buildTarget Android -executeMethod
    /// Sample.Game.Editor.SampleApkBuilder.&lt;entry point&gt; -quit</c>.
    /// One project makes three apps: ONE store (<c>com.onestorecorp.onesdk.demo.unity</c>), Google Play (the same id
    /// plus <c>.play</c>, built with the scripting define <c>ONESDK_STORE_GOOGLEPLAY</c>), and a ONE store monthly test
    /// app whose application id is given on the command line. The store define decides at
    /// compile time which store's code is in the APK, so the Google Play APK carries no ONE store code and the other way
    /// round.
    /// </para>
    /// <para>
    /// The signed entry points read <c>onesdk-demo-release.properties</c> from this project's folder at build time, or
    /// the file named by <c>-signingProperties</c>; the files and the keystores they name are not in the repository.
    /// Passwords are never logged, only the property names found. The player settings a build changes (store define
    /// and application id among them) are put back afterwards, so a build leaves ProjectSettings untouched. Every entry
    /// point exits the editor when it is done, with 0 on success and 1 otherwise, so they are for batch mode only.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class SampleApkBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/Game.unity";
        const string OutputFolder = "Builds";
        const string PropertiesFile = "onesdk-demo-release.properties";
        const string DefaultKeystore = "onesdk-demo-release.jks";
        const string DefaultAlias = "onesdk-demo-release";

        const string GooglePlayDefine = "ONESDK_STORE_GOOGLEPLAY";
        const string OneStoreAppId = "com.onestorecorp.onesdk.demo.unity";
        const string GooglePlayAppId = OneStoreAppId + ".play";

        const string IconFolder = "Assets/Game/Art/Icon/";
        const string IconBackground = IconFolder + "IconBackground.png";
        const string IconForeground = IconFolder + "IconForeground.png";
        const string OneStoreIconForeground = IconFolder + "IconOneStoreForeground.png";

        /// <summary>
        /// The app one entry point builds: its store, application id and signing files.
        /// </summary>
        sealed class App
        {
            public string Name;
            /// <summary>Launcher name of a Development Build, so the apps on one device tell apart; release keeps the product name.</summary>
            public string DevelopmentLabel;
            public bool GooglePlay;
            public string ApplicationId;
            public string Properties = PropertiesFile;
            public string Keystore = DefaultKeystore;
            public string Alias = DefaultAlias;
            /// <summary>Whether this build turns App License Checker off: the old app's license key is not in this project.</summary>
            public bool WithoutLicenseCheck;
        }

        static readonly App OneStore = new App { Name = "onestore", DevelopmentLabel = "Coin Runner ONE", ApplicationId = OneStoreAppId };
        static readonly App GooglePlay = new App
        {
            Name = "googleplay", DevelopmentLabel = "Coin Runner Play", GooglePlay = true, ApplicationId = GooglePlayAppId,
        };
        static readonly App MonthlyTest = new App
        {
            Name = "onestore-monthly", DevelopmentLabel = "Coin Runner Pass", ApplicationId = "", WithoutLicenseCheck = true,
        };

        /// <summary>
        /// ONE store Development Build signed with the Android debug key.
        /// </summary>
        public static void BuildDevelopment() => Build(OneStore, development: true, signed: false);

        /// <summary>
        /// ONE store Development Build signed with the project's keystore.
        /// </summary>
        /// <remarks>
        /// ONE store checks the APK signature against the registration in ONE Console, so purchases work, and the
        /// build still carries the development conveniences: android:debuggable and, when a test store is chosen in
        /// the ONE store project settings, the test-store meta-data (onestore:dev_option).
        /// </remarks>
        public static void BuildDevelopmentSigned() => Build(OneStore, development: true, signed: true);

        /// <summary>
        /// ONE store release build signed with the project's keystore, without the development meta-data.
        /// </summary>
        public static void BuildRelease() => Build(OneStore, development: false, signed: true);

        /// <summary>
        /// Google Play Development Build signed with the project's keystore.
        /// </summary>
        public static void BuildGooglePlayDevelopmentSigned() => Build(GooglePlay, development: true, signed: true);

        /// <summary>
        /// Google Play release build signed with the project's keystore.
        /// </summary>
        public static void BuildGooglePlayRelease() => Build(GooglePlay, development: false, signed: true);

        /// <summary>
        /// ONE store Development Build of an app that has the monthly product <c>a500</c>, which new apps can no longer
        /// register.
        /// </summary>
        /// <remarks>
        /// Needs <c>-applicationId &lt;id&gt;</c>, the app registered with the product, and usually
        /// <c>-signingProperties &lt;file&gt;</c>, that app's signing file, because ONE store checks the signature
        /// against that app's registration. App License Checker is off for this build: the license key in this project
        /// belongs to the demo app.
        /// </remarks>
        public static void BuildMonthlyTestDevelopmentSigned() => Build(MonthlyTest, development: true, signed: true);

        /// <summary>
        /// ONE store release build as an Android App Bundle, for uploading to ONE Console.
        /// </summary>
        /// <remarks>
        /// Same as <see cref="BuildRelease"/> but an AAB carrying the native symbol tables. ONE store makes the APKs from
        /// it and checks their signature against the registration in ONE Console, so the key registered there must
        /// be the one in <c>onesdk-demo-release.properties</c>.
        /// </remarks>
        public static void BuildReleaseBundle() => Build(OneStore, development: false, signed: true, bundle: true);

        /// <summary>
        /// Google Play release build as an Android App Bundle, for uploading to Play Console.
        /// </summary>
        /// <remarks>
        /// Same as <see cref="BuildGooglePlayRelease"/> but an AAB carrying the native symbol tables, which Play Console
        /// reads for crash reports. The key in <c>onesdk-demo-release.properties</c> is the upload key; Play App Signing
        /// signs what users install.
        /// </remarks>
        public static void BuildGooglePlayReleaseBundle() => Build(GooglePlay, development: false, signed: true, bundle: true);

        /// <summary>
        /// Builds one APK, or with <paramref name="bundle"/> one AAB, into <c>Builds/</c>, restores the player
        /// settings, and exits the editor.
        /// </summary>
        /// <remarks>
        /// A <c>-versionCode &lt;n&gt;</c> command-line argument overrides the project's version code for this build
        /// only, since every store upload needs a higher one.
        /// </remarks>
        static void Build(App app, bool development, bool signed, bool bundle = false)
        {
            var saved = PlayerSettingsSnapshot.Take();
            var fileName = $"coin-runner-{app.Name}-{(development ? "dev" : "release")}{(signed ? "" : "-unsigned")}{(bundle ? ".aab" : ".apk")}";
            bool succeeded = false;
            try
            {
                string applicationId = CommandLineValue("-applicationId") ?? app.ApplicationId;
                if (string.IsNullOrEmpty(applicationId))
                {
                    Debug.LogError("[Sample] " + app.Name + " needs -applicationId <id>");
                    return;
                }

                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, WithStoreDefine(saved.Defines, app.GooglePlay));
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, applicationId);
                if (development)
                {
                    PlayerSettings.productName = app.DevelopmentLabel;
                }

                SetAdaptiveIcon(app.GooglePlay ? IconForeground : OneStoreIconForeground);
                if (app.WithoutLicenseCheck)
                {
                    SetLicenseChecker(false);
                }

                Debug.Log($"[Sample] building {app.Name}: {applicationId}, define {(app.GooglePlay ? GooglePlayDefine : "(none)")}");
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
                PlayerSettings.Android.useCustomKeystore = false;
                if (signed && !ApplyProjectKeystore(app))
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
                if (app.WithoutLicenseCheck)
                {
                    SetLicenseChecker(saved.LicenseChecker);
                }

                saved.Restore();
                EditorApplication.Exit(succeeded ? 0 : 1);
            }
        }

        /// <summary>
        /// Puts the shared background and the given foreground into every adaptive icon slot: Google Play gets the plain
        /// icon, the ONE store apps the one with the ONE store badge. The minimum SDK is 26, so the legacy and round
        /// icons are never shown.
        /// </summary>
        static void SetAdaptiveIcon(string foregroundPath)
        {
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBackground);
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(foregroundPath);
            if (background == null || foreground == null)
            {
                throw new FileNotFoundException("Adaptive icon layer is missing: " + foregroundPath);
            }

            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in icons)
            {
                icon.SetTextures(background, foreground);
            }

            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, icons);
        }

        /// <summary>
        /// The project's Android defines with the Google Play define added or removed; the other defines are kept.
        /// </summary>
        static string[] WithStoreDefine(string[] defines, bool googlePlay)
        {
            var others = defines.Where(d => d != GooglePlayDefine);
            return (googlePlay ? others.Append(GooglePlayDefine) : others).ToArray();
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
        /// The command-line value after <paramref name="name"/>, or <see langword="null"/> when the argument is absent
        /// or has nothing after it.
        /// </summary>
        static string CommandLineValue(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        /// <summary>
        /// Switches App License Checker in the ONE SDK settings asset.
        /// </summary>
        static void SetLicenseChecker(bool on)
        {
            var settings = Resources.Load<OneStoreCorp.Sdk.OneSdkSettings>(OneStoreCorp.Sdk.OneSdkSettings.DefaultResourceName);
            if (settings == null)
            {
                return;
            }

            var serialized = new SerializedObject(settings);
            serialized.FindProperty(OneStoreCorp.Sdk.OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = on;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Points the player settings at the keystore named in the app's signing properties file.
        /// </summary>
        /// <returns>
        /// <see langword="false"/>, after logging why, when the file, its passwords or the keystore are missing.
        /// </returns>
        /// <remarks>
        /// The property names are matched loosely, because the file is usually shared with a Gradle build and
        /// different templates spell the same keys differently.
        /// </remarks>
        static bool ApplyProjectKeystore(App app)
        {
            string properties = CommandLineValue("-signingProperties") ?? app.Properties;
            string propertiesPath = Path.GetFullPath(properties);
            if (!File.Exists(propertiesPath))
            {
                Debug.LogError("[Sample] " + properties + " not found at " + propertiesPath);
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

            Debug.Log("[Sample] " + properties + " keys: " + string.Join(", ", values.Keys));
            string storePass = First(values, "storePassword", "keystore.password", "keystorePassword", "storePass", "keystorePass");
            string keyPass = First(values, "keyPassword", "keyalias.password", "keyaliasPassword", "keyPass", "keyaliasPass");
            string alias = First(values, "keyAlias", "keyalias", "keyalias.name", "alias") ?? app.Alias;
            string storeFile = First(values, "storeFile", "keystore", "keystore.path", "storePath");
            if (storePass == null || keyPass == null)
            {
                Debug.LogError("[Sample] " + properties + " has no recognised password keys (storePassword/keyPassword or similar)");
                return false;
            }

            string storePath = ResolveKeystore(storeFile, Path.GetDirectoryName(propertiesPath), app.Keystore);
            if (storePath == null)
            {
                Debug.LogError("[Sample] keystore file not found next to " + properties);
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
        static string ResolveKeystore(string storeFile, string propertiesDir, string defaultKeystore)
        {
            var candidates = new List<string>();
            if (storeFile != null)
            {
                candidates.Add(Path.IsPathRooted(storeFile) ? storeFile : Path.GetFullPath(Path.Combine(propertiesDir, storeFile)));
                candidates.Add(Path.Combine(propertiesDir, Path.GetFileName(storeFile)));
            }

            candidates.Add(Path.Combine(propertiesDir, defaultKeystore));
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
            readonly string _applicationId;
            readonly string _productName;

            /// <summary>The Android scripting defines before the build.</summary>
            public readonly string[] Defines;

            /// <summary>Whether App License Checker was on before the build.</summary>
            public readonly bool LicenseChecker;

            PlayerSettingsSnapshot(AndroidArchitecture architectures, ScriptingImplementation backend, bool appBundle,
                DebugSymbolLevel symbolLevel, DebugSymbolFormat symbolFormat, int versionCode, bool development,
                bool customKeystore, string keystoreName, string aliasName, string applicationId, string productName,
                string[] defines, bool licenseChecker)
            {
                _applicationId = applicationId;
                _productName = productName;
                Defines = defines;
                LicenseChecker = licenseChecker;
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
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                PlayerSettings.productName,
                AndroidDefines(),
                Resources.Load<OneStoreCorp.Sdk.OneSdkSettings>(OneStoreCorp.Sdk.OneSdkSettings.DefaultResourceName)?.EnableAppLicenseChecker ?? false);

            static string[] AndroidDefines()
            {
                PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android, out string[] defines);
                return defines ?? new string[0];
            }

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
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, _applicationId);
                PlayerSettings.productName = _productName;
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, Defines);
                SetAdaptiveIcon(IconForeground);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
