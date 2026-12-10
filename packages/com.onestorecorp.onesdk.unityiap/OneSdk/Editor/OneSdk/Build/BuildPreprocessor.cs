using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Validates the ONE store settings right before an Android build. Errors (e.g. a missing license key) stop the build.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; Unity runs build callbacks on the main thread.
    /// </remarks>
    internal sealed class BuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        /// <summary>
        /// Whether the Android build in progress is a Development Build, from the options the build was started with.
        /// EditorUserBuildSettings.development is only the Build Settings window checkbox, which a scripted
        /// BuildPipeline.BuildPlayer call does not follow; null until the first Android build of the session.
        /// </summary>
        internal static bool? DevelopmentBuild { get; private set; }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
            {
                return;
            }

            DevelopmentBuild = (report.summary.options & BuildOptions.Development) != 0;

#if !UNITY_ANDROID
            // The gradle post-processor compiles only under UNITY_ANDROID, which follows the active build target. A
            // scripted Android build started from another active platform would ship without the Java SDKs, <queries>
            // and ProGuard rules, and fail on the device instead of here.
            throw new BuildFailedException("[ONE SDK] The active build target is not Android, so the ONE store gradle post-processing is not compiled. " +
                                           "Switch the platform to Android first, or start Unity with -buildTarget Android.");
#else
            Validate();
#endif
        }

        /// <summary>
        /// Logs every finding, then fails the build with the first error so all problems show up in one build.
        /// </summary>
        static void Validate()
        {
            var findings = BuildValidator.RunAll();

            string firstError = null;
            foreach (var finding in findings)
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
        }
    }
}
