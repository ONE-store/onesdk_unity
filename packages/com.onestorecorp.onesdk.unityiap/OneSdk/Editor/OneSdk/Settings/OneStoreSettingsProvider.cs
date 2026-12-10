using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Project Settings > ONE store: the Status of the pre-build checks, the module switches and the license key that
    /// every module shares.
    /// </summary>
    /// <remarks>
    /// A module's own settings are its own page under this one (<see cref="ModuleSettingsProvider"/>). Built with UI
    /// Toolkit from <see cref="OneStoreUI"/>. Edits the OneStoreSettings asset and creates it on first open. Not
    /// thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    public sealed class OneStoreSettingsProvider : SettingsProvider
    {
        /// <summary>
        /// Display name of the page in the Project Settings tree: the brand, like Google's and Firebase's.
        /// </summary>
        public const string PageName = "ONE store";

        /// <summary>
        /// Settings path of the page; module pages are registered under it.
        /// </summary>
        public const string SettingsPath = "Project/" + PageName;

        const string ObfuscateButtonText = "Obfuscate License Key";

        SerializedObject _serialized;
        OneStoreSettings _settings;
        OneStoreUI.Page _page;
        OneStoreUI.StatusBadge _badge;
        OneStoreUI.StatusCard _status;
        VisualElement _keyBody;
        OneStoreUI.StateLine _keyNotNeeded;
        TextField _keyField;
        OneStoreUI.StateLine _keyState;
        Button _obfuscate;
        string _enabledModules;

        OneStoreSettingsProvider(string path, SettingsScope scope, IEnumerable<string> keywords) : base(path, scope, keywords) { }

        /// <summary>
        /// Creates the page. Unity calls it when it builds the Project Settings tree.
        /// </summary>
        [SettingsProvider]
        public static SettingsProvider Create()
        {
            var keywords = new List<string> { "ONE store", "onestore", "ONE SDK", "license key", "android", "modules", "status" };
            return new OneStoreSettingsProvider(SettingsPath, SettingsScope.Project, keywords);
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            _settings = SettingsAssets.FindOrCreateCore();
            _serialized = new SerializedObject(_settings);
            LicenseKeyProvider.Reset();
            _enabledModules = EnabledModuleIds();

            var page = _page = OneStoreUI.CreatePage(PageName,
                "Settings shared by all ONE store modules. Each module's own options are on its page below.");
            var version = new Label($"ONE SDK {EditorEnvironment.PackageVersion ?? string.Empty}".TrimEnd()) { enableRichText = false };
            version.AddToClassList("os-page__version");
            page.Header.Add(version);
            _badge = OneStoreUI.CreateStatusBadge();
            page.Header.Add(_badge);

            _status = OneStoreUI.CreateStatusCard(
                "The same checks run before every Android build. Errors stop the build.",
                "No problems found.");
            page.Add(_status);
            page.Add(CreateModules());
            page.Add(CreateLicenseKey());

            page.Bind(_serialized);
            page.TrackSerializedObjectValue(_serialized, _ => OnSettingsChanged());
            rootElement.Add(page);

            EditorApplication.projectChanged += Refresh;
            Refresh();
        }

        public override void OnDeactivate()
        {
            EditorApplication.projectChanged -= Refresh;
        }

        VisualElement CreateModules()
        {
            var section = OneStoreUI.CreateSection("Modules",
                "Turn on only what the game uses; modules that are off are left out of the build. Most games keep In-App Purchasing on. " +
                "A paid app that only checks its license can turn it off.");

            var switchable = BuildRegistry.AllModules.Where(m => !string.IsNullOrEmpty(m.EnabledProperty)).OrderBy(m => m.Order).ToList();
            if (switchable.Count == 0)
            {
                section.Add(OneStoreUI.CreateStateLine(OneStoreUI.State.Warning, "No module with a switch is compiled. Reinstall the package."));
                return section;
            }

            foreach (var module in switchable)
            {
                var property = _serialized.FindProperty(module.EnabledProperty);
                if (property == null)
                {
                    continue;
                }

                var toggle = new Toggle { bindingPath = module.EnabledProperty };
                var on = module.DescriptionOn ?? module.Description ?? "On: the module is part of Android builds.";
                var off = module.DescriptionOff ?? module.Description ?? "Off: the module is left out of Android builds.";
                // Read the property, not the toggle: binding fills the toggle after the page is built.
                section.Add(OneStoreUI.CreateSetting(module.DisplayName, toggle, () => property.boolValue ? on : off));
            }

            return section;
        }

        VisualElement CreateLicenseKey()
        {
            // Same flow as Unity IAP's Receipt Obfuscator block, which developers already know: key field, one button,
            // one status line. The key is never kept in the settings asset; it is written as the obfuscated
            // OneStoreTangle class and read back from the compiled class.
            var section = OneStoreUI.CreateSection("License Key",
                "The app's license key. The device uses it to verify purchases and the license.");

            _keyNotNeeded = OneStoreUI.CreateStateLine(OneStoreUI.State.None, "Not needed: no enabled module uses the license key.");
            section.Add(_keyNotNeeded);

            _keyBody = new VisualElement();
            _keyBody.Add(OneStoreUI.CreateSteps("Get your license key:",
                ("Open", "ONE Console", EditorEnvironment.OneConsoleUrl),
                ("Choose this app.", null, null),
                ("Go to License Management and copy the license key.", null, null)));
            _keyField = new TextField { value = LicenseKeyProvider.Load() ?? string.Empty };
            _keyField.RegisterValueChangedCallback(_ => RefreshKey());
            OneStoreUI.AddPlaceholder(_keyField, "Paste the license key from ONE Console");
            _keyBody.Add(OneStoreUI.CreateSetting("License Key", _keyField,
                () => "Saved as obfuscated code (" + LicenseKeyProvider.TangleClassName + ".cs), not in the settings. " +
                      "Still verify receipts on your server."));
            _keyState = OneStoreUI.CreateStateLine(OneStoreUI.State.None, "Checking...");
            _keyBody.Add(_keyState);
            _obfuscate = new Button(Obfuscate) { text = ObfuscateButtonText };
            _keyBody.Add(OneStoreUI.CreateWideAction(_obfuscate, "Saves the key. It is used after scripts recompile."));
            section.Add(_keyBody);
            return section;
        }

        void Obfuscate()
        {
            var key = _keyField.value?.Trim() ?? string.Empty;
            if (key.Length == 0)
            {
                return;
            }

            TangleGenerator.Generate(key);
            Debug.Log($"[ONE SDK] Generated {TangleGenerator.OutputPath}. The key is available after scripts recompile.");
            RefreshKey();
        }

        void OnSettingsChanged()
        {
            // A module switched on or off adds or removes its page under this one.
            var enabled = EnabledModuleIds();
            if (enabled != _enabledModules)
            {
                _enabledModules = enabled;
                SettingsService.NotifySettingsProviderChanged();
            }

            Refresh();
        }

        /// <summary>
        /// Runs the checks again and redraws everything that depends on them.
        /// </summary>
        void Refresh()
        {
            if (_settings == null)
            {
                return;
            }

            var findings = BuildValidator.RunAll();
            _status.Set(findings);
            _badge.Set(findings);
            _page.Query<OneStoreUI.Setting>().ForEach(setting => setting.Refresh());
            RefreshKey();
        }

        void RefreshKey()
        {
            var needed = BuildRegistry.LicenseKeyRequired(_settings);
            _keyNotNeeded.style.display = needed ? DisplayStyle.None : DisplayStyle.Flex;
            _keyBody.style.display = needed ? DisplayStyle.Flex : DisplayStyle.None;

            var compiledKey = LicenseKeyProvider.Load();
            var entered = _keyField.value?.Trim() ?? string.Empty;
            _obfuscate.SetEnabled(entered.Length > 0 && entered != compiledKey);

            if (compiledKey != null)
            {
                if (entered.Length > 0 && entered != compiledKey)
                {
                    _keyState.Set(OneStoreUI.State.Warning, $"The key above is not saved yet. Press {ObfuscateButtonText}.");
                }
                else
                {
                    _keyState.Set(OneStoreUI.State.Ok, "The key is saved.");
                }
            }
            else if (TangleGenerator.Exists())
            {
                _keyState.Set(OneStoreUI.State.None, "The key is saved. Waiting for scripts to compile.");
            }
            else
            {
                _keyState.Set(OneStoreUI.State.Error, "No key yet. Android builds fail until you save one.");
            }
        }

        string EnabledModuleIds() => string.Join(",", BuildRegistry.EnabledModules(_settings).Select(m => m.Id));
    }
}
