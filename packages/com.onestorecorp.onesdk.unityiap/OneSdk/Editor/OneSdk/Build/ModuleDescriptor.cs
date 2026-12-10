using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Describes one ONE store module (In-App Purchasing, App License Checker, the shared base, and modules of other packages) to the core editor:
    /// its page and switch, ONE SDK dependencies, ProGuard rules and validation.
    /// </summary>
    /// <remarks>
    /// Filled once in a module's [InitializeOnLoad] constructor and passed to <see cref="BuildRegistry.RegisterModule"/>.
    /// Not thread-safe; used only from the Unity main thread.
    /// </remarks>
    public sealed class ModuleDescriptor
    {
        /// <summary>
        /// Stable id; registering again with the same id replaces the module. Also the section header of its ProGuard
        /// rules and its entry in the build marker.
        /// </summary>
        public string Id;

        /// <summary>
        /// Label of the module switch on the ONE store page.
        /// </summary>
        public string DisplayName;

        /// <summary>
        /// Sort key of the module; switches on the ONE store page and the build steps follow it in ascending order.
        /// Module pages are ordered by <see cref="ISettingsSection.Order"/> instead.
        /// </summary>
        public int Order;
        /// <summary>
        /// Name of the serialized bool on OneStoreSettings that the module switch edits. null means the module has no switch.
        /// </summary>
        public string EnabledProperty;
        /// <summary>
        /// Reads the switch from the settings asset. null means always enabled.
        /// </summary>
        /// <remarks>
        /// Set it together with <see cref="EnabledProperty"/>: this decides what is built, that one what the page draws.
        /// </remarks>
        public Func<OneStoreSettings, bool> IsEnabled;
        /// <summary>
        /// One line shown as the tooltip of the module switch, or null for a generic one.
        /// </summary>
        public string Description;
        /// <summary>
        /// Description shown under the module switch while it is on: what the module gives the game and how to use it.
        /// null falls back to <see cref="Description"/>.
        /// </summary>
        public string DescriptionOn;
        /// <summary>
        /// Description shown under the module switch while it is off: what the build leaves out and what happens if the
        /// game still calls the module. null falls back to <see cref="Description"/>.
        /// </summary>
        public string DescriptionOff;
        /// <summary>
        /// The module reads the shared license key. The settings page shows the key, and the build requires it, only while
        /// an enabled module says so.
        /// </summary>
        public bool UsesLicenseKey;
        /// <summary>
        /// The module's own page under Project Settings > ONE store, listed while the module is enabled. null when it has no settings.
        /// </summary>
        public ISettingsSection Section;
        /// <summary>
        /// BOM coordinates added to unityLibrary/build.gradle as platform(...), e.g. "com.onestorecorp.onesdk:onesdk-bom:1.0.0".
        /// </summary>
        public string[] AndroidPlatforms = new string[0];
        /// <summary>
        /// Gradle coordinates added to unityLibrary/build.gradle, e.g. "com.onestorecorp.onesdk:onesdk-purchase-onestore" (version from the BOM). The
        /// same coordinate declared by several modules is added once.
        /// The libraries declare their own manifest &lt;queries&gt;, which the manifest merger brings into the app.
        /// </summary>
        public string[] AndroidPackages = new string[0];
        /// <summary>
        /// ProGuard rules file inside this package, relative to the package root.
        /// </summary>
        public string ProguardRulesRelativePath;
        /// <summary>
        /// Extra pre-build checks, run only while the module is enabled. Errors stop the build; warnings are logged.
        /// </summary>
        public Func<IEnumerable<BuildValidator.Finding>> Validator;
        /// <summary>
        /// onestore:dev_option meta-data value to inject into Development Builds, or null. Owned by the In-App Purchasing
        /// module; when several enabled modules provide one, the first in <see cref="Order"/> wins.
        /// </summary>
        public Func<string> DevOptionValue;

        /// <summary>
        /// Whether the module is part of a build with <paramref name="settings"/>. Without a settings asset only the
        /// always-enabled modules are.
        /// </summary>
        public bool IsEnabledFor(OneStoreSettings settings) => IsEnabled == null || (settings != null && IsEnabled(settings));
    }
}
