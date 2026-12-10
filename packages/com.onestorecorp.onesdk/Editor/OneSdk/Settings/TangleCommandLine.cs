using System;
using UnityEditor;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Generates the store key classes from the command line, without opening the editor UI. Pass the keys as
    /// environment variables of the Unity process and run it with <c>-executeMethod
    /// OneStoreCorp.Sdk.Editor.TangleCommandLine.Generate</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The keys come from environment variables rather than command-line arguments, which shell history and the process
    /// list would keep. A key that is not set is skipped; neither set exits with code 1. The keys are never logged.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class TangleCommandLine
    {
        /// <summary>
        /// Environment variable holding the ONE store license key.
        /// </summary>
        public const string OneStoreKeyVariable = "ONESDK_ONESTORE_LICENSE_KEY";

        /// <summary>
        /// Environment variable holding the Google Play public key.
        /// </summary>
        public const string GooglePlayKeyVariable = "ONESDK_GOOGLEPLAY_PUBLIC_KEY";

        /// <summary>
        /// Batch mode entry point: generates the classes of the keys that are set and exits Unity with 0, or with 1
        /// when no key is set or generation fails.
        /// </summary>
        public static void Generate()
        {
            int code;
            try
            {
                code = Run(Environment.GetEnvironmentVariable, TangleGenerator.GenerateOneStore, TangleGenerator.GenerateGooglePlay, Debug.Log);
            }
            catch (Exception e)
            {
                Debug.LogError("[ONE SDK] Failed to generate the key classes: " + e.Message);
                code = 1;
            }

            EditorApplication.Exit(code);
        }

        /// <summary>
        /// Generates a class for each key that is set. Split from <see cref="Generate"/> for EditMode tests.
        /// </summary>
        /// <returns>0 when at least one class was generated, 1 when no key is set</returns>
        internal static int Run(Func<string, string> getVariable, Action<string> generateOneStore, Action<string> generateGooglePlay, Action<string> log)
        {
            var generated = 0;
            if (TryGenerate(getVariable(OneStoreKeyVariable), generateOneStore, LicenseKeyProvider.OneStoreTangleClassName, log))
            {
                generated++;
            }

            if (TryGenerate(getVariable(GooglePlayKeyVariable), generateGooglePlay, LicenseKeyProvider.GooglePlayTangleClassName, log))
            {
                generated++;
            }

            if (generated == 0)
            {
                log($"[ONE SDK] No key given. Set {OneStoreKeyVariable} or {GooglePlayKeyVariable}.");
                return 1;
            }

            return 0;
        }

        static bool TryGenerate(string key, Action<string> generate, string className, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            generate(key);
            log("[ONE SDK] Generated " + TangleGenerator.OutputPath(className));
            return true;
        }
    }
}
