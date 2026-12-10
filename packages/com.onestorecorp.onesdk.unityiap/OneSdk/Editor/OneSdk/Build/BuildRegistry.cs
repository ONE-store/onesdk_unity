using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Registry of installed modules. Modules register from an [InitializeOnLoad] type; the settings pages and the
    /// Android build hooks consume it, filtered by the module switches in OneStoreSettings.
    /// </summary>
    /// <remarks>
    /// Rebuilt on every domain reload. Not thread-safe; used only from the Unity main thread.
    /// </remarks>
    public static class BuildRegistry
    {
        static readonly List<ModuleDescriptor> Modules = new List<ModuleDescriptor>();

        /// <summary>
        /// Every registered module, enabled or not, in <see cref="ModuleDescriptor.Order"/>.
        /// </summary>
        public static IReadOnlyList<ModuleDescriptor> AllModules => Modules;

        /// <summary>
        /// Registers or replaces (by Id) a module.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="module"/> is null or has no Id.</exception>
        public static void RegisterModule(ModuleDescriptor module)
        {
            if (module == null || string.IsNullOrEmpty(module.Id))
            {
                throw new ArgumentException("Module id is required", nameof(module));
            }

            Modules.RemoveAll(m => m.Id == module.Id);
            Modules.Add(module);
            Modules.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        /// <summary>
        /// The modules switched on in <paramref name="settings"/> plus the always-enabled ones, in order.
        /// </summary>
        public static IEnumerable<ModuleDescriptor> EnabledModules(OneStoreSettings settings)
            => Modules.Where(m => m.IsEnabledFor(settings)).OrderBy(m => m.Order);

        /// <summary>
        /// Whether an enabled module reads the shared license key.
        /// </summary>
        public static bool LicenseKeyRequired(OneStoreSettings settings) => EnabledModules(settings).Any(m => m.UsesLicenseKey);

        /// <summary>
        /// The test store meta-data value of the first enabled module that provides one, or null.
        /// </summary>
        public static string DevOptionValue(OneStoreSettings settings)
            => EnabledModules(settings).Select(m => m.DevOptionValue?.Invoke()).FirstOrDefault(v => !string.IsNullOrEmpty(v));

        /// <summary>
        /// BOM coordinates of the enabled modules, without duplicates.
        /// </summary>
        public static IEnumerable<string> AndroidPlatforms(OneStoreSettings settings)
            => EnabledModules(settings).SelectMany(m => m.AndroidPlatforms ?? new string[0]).Where(a => !string.IsNullOrEmpty(a)).Distinct();

        /// <summary>
        /// Library coordinates of the enabled modules, without duplicates.
        /// </summary>
        public static IEnumerable<string> AndroidPackages(OneStoreSettings settings)
            => EnabledModules(settings).SelectMany(m => m.AndroidPackages ?? new string[0]).Where(a => !string.IsNullOrEmpty(a)).Distinct();

        /// <summary>
        /// Concatenated ProGuard rules of the enabled modules, each under a "# ---- id ----" header, or an empty string.
        /// </summary>
        /// <param name="missingModules">ids of enabled modules whose rules file is missing; those are skipped</param>
        public static string CollectProguardRules(OneStoreSettings settings, out List<string> missingModules)
        {
            missingModules = new List<string>();
            var parts = new List<string>();
            foreach (var module in EnabledModules(settings).Where(m => !string.IsNullOrEmpty(m.ProguardRulesRelativePath)))
            {
                var path = EditorEnvironment.GetPackageFilePath(module.ProguardRulesRelativePath);
                if (!File.Exists(path))
                {
                    missingModules.Add(module.Id);
                    continue;
                }

                parts.Add($"# ---- {module.Id} ----\n{File.ReadAllText(path).Trim()}\n");
            }

            return string.Join("\n", parts);
        }

        /// <summary>
        /// Findings of every enabled module's own checks.
        /// </summary>
        public static IEnumerable<BuildValidator.Finding> RunModuleValidators(OneStoreSettings settings)
            => EnabledModules(settings).Where(m => m.Validator != null)
                .SelectMany(m => m.Validator() ?? Enumerable.Empty<BuildValidator.Finding>());

        /// <summary>
        /// Removes every module so a test starts from an empty registry.
        /// </summary>
        internal static void Clear() => Modules.Clear();
    }
}
