using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Pre-build validation of the shared settings. Computes findings only; logging and exceptions are up to the caller.
    /// </summary>
    /// <remarks>
    /// Modules add their own checks through <see cref="ModuleDescriptor.Validator"/>. Thread-safe; it keeps no state.
    /// </remarks>
    public static class BuildValidator
    {
        /// <summary>
        /// One problem found before a build: an error stops the build, a warning is only logged.
        /// </summary>
        public readonly struct Finding
        {
            /// <summary>
            /// Whether the finding stops the build.
            /// </summary>
            public readonly bool IsError;
            /// <summary>
            /// What is wrong and what to do, as shown in the build log.
            /// </summary>
            public readonly string Message;

            /// <summary>
            /// Creates a finding.
            /// </summary>
            /// <param name="isError">true to stop the build, false to only log</param>
            /// <param name="message">what is wrong and what to do</param>
            public Finding(bool isError, string message)
            {
                IsError = isError;
                Message = message;
            }

            /// <summary>
            /// Creates a finding that stops the build.
            /// </summary>
            /// <param name="message">what is wrong and what to do</param>
            public static Finding Error(string message) => new Finding(true, message);
            /// <summary>
            /// Creates a finding that is only logged.
            /// </summary>
            /// <param name="message">what is wrong and what to do</param>
            public static Finding Warning(string message) => new Finding(false, message);
        }

        /// <summary>
        /// Every pre-build check of the project as it is now: the shared settings, the custom Gradle templates
        /// (<see cref="GradleTemplateCheck"/>), then each enabled module. The build and the ONE store settings page both
        /// call this, so they report the same findings.
        /// </summary>
        /// <returns>
        /// The findings in check order; empty when everything is fine.
        /// </returns>
        public static List<Finding> RunAll()
        {
            var settings = SettingsAssets.FindCore();
            var findings = ValidateCore(
                settings,
                SettingsAssets.IsLoadableAtRuntime(settings, OneSdkSettings.DefaultResourceName),
                BuildRegistry.LicenseKeyRequired(settings));
            findings.AddRange(GradleTemplateCheck.Run());
            findings.AddRange(BuildRegistry.RunModuleValidators(settings));
            return findings;
        }

        /// <summary>
        /// Errors in the shared settings: a missing settings asset, a missing license key while a module needs it, and an
        /// asset that Resources.Load cannot find at runtime.
        /// </summary>
        /// <param name="settings">the shared settings asset, or null when the project has none</param>
        /// <param name="settingsLoadableAtRuntime">whether the asset sits where Resources.Load finds it (<see cref="SettingsAssets.IsLoadableAtRuntime"/>)</param>
        /// <param name="licenseKeyRequired">an enabled module reads the license key (<see cref="BuildRegistry.LicenseKeyRequired"/>)</param>
        /// <returns>
        /// The findings, all errors; empty when the settings are fine.
        /// </returns>
        public static List<Finding> ValidateCore(OneSdkSettings settings, bool settingsLoadableAtRuntime, bool licenseKeyRequired)
        {
            var findings = new List<Finding>();

            if (settings == null)
            {
                findings.Add(Finding.Error("ONE store settings asset not found. Open Project Settings > ONE store once to create it."));
            }
            else
            {
                if (licenseKeyRequired && !settings.HasLicenseKey)
                {
                    findings.Add(Finding.Error("App License Checker needs the ONE store license key, but there is none yet. Paste the key from ONE Console in Project Settings > ONE store > In-App Purchasing > ONE store and press Obfuscate License Key."));
                }

                if (!settingsLoadableAtRuntime)
                {
                    findings.Add(Finding.Error($"ONE store settings asset is not at Resources/{OneSdkSettings.DefaultResourceName} and cannot be loaded at runtime."));
                }
            }

            return findings;
        }
    }
}
