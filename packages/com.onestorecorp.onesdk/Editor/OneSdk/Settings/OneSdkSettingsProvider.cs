using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Project Settings > ONE store: the Status of the pre-build checks, the store this project builds for and the
    /// module switches.
    /// </summary>
    /// <remarks>
    /// A module's own settings, the stores' keys among them, are its own page under this one
    /// (<see cref="ModuleSettingsProvider"/>). Built with UI Toolkit from <see cref="OneSdkUI"/>. Edits the
    /// OneSdkSettings asset and creates it on first open. Not thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    public sealed class OneSdkSettingsProvider : SettingsProvider
    {
        /// <summary>
        /// Display name of the page in the Project Settings tree: the brand, like Google's and Firebase's.
        /// </summary>
        public const string PageName = "ONE store";

        /// <summary>
        /// Settings path of the page; module pages are registered under it.
        /// </summary>
        public const string SettingsPath = "Project/" + PageName;

        /// <summary>
        /// Menu path that opens the page.
        /// </summary>
        public const string MenuPath = "Window/ONE store/Settings";

        /// <summary>
        /// Menu order of <see cref="MenuPath"/>: more than 10 after the windows' default 1000, so it sits last, below a
        /// separator.
        /// </summary>
        internal const int MenuPriority = 1100;

        /// <summary>
        /// Opens a Project Settings page by its settings path; tests replace it so no window opens.
        /// </summary>
        internal static System.Action<string> OpenSettings = path => SettingsService.OpenProjectSettings(path);

        /// <summary>
        /// Names of the stores in the Store drop-down, in <see cref="BuildStore"/> order.
        /// </summary>
        internal static readonly List<string> StoreNames = new List<string> { "ONE store", "Google Play" };

        /// <summary>
        /// Note under the Store choice when the active platform is iOS, whose store is always the Apple App Store.
        /// </summary>
        internal const string IosNote = "The active platform is iOS: builds and the editor store use the Apple App Store. This choice applies to Android builds.";

        /// <summary>
        /// Warning under the Store choice when the active platform is neither Android nor iOS.
        /// </summary>
        internal const string NotAndroidNote = "The active platform is not Android, so scripts are not compiled for this store yet. Switch the platform to Android.";

        SerializedObject _serialized;
        OneSdkSettings _settings;
        OneSdkUI.Page _page;
        OneSdkUI.StatusBadge _badge;
        OneSdkUI.StatusCard _status;
        OneSdkUI.StateLine _platformNote;
        OneSdkUI.Choice _store;
        OneSdkUI.StateLine _switching;
        OneSdkUI.StateLine _licenseNotice;
        SerializedProperty _licenseProperty;
        BuildStore? _pending;
        Label _building;
        Toggle _licenseToggle;
        string _enabledModules;

        OneSdkSettingsProvider(string path, SettingsScope scope, IEnumerable<string> keywords) : base(path, scope, keywords) { }

        /// <summary>
        /// Creates the page. Unity calls it when it builds the Project Settings tree.
        /// </summary>
        [SettingsProvider]
        public static SettingsProvider Create()
        {
            var keywords = new List<string> { "ONE store", "onestore", "ONE SDK", "Google Play", "store", "android", "modules", "status" };
            return new OneSdkSettingsProvider(SettingsPath, SettingsScope.Project, keywords);
        }

        /// <summary>
        /// Opens Project Settings at this page.
        /// </summary>
        [MenuItem(MenuPath, priority = MenuPriority)]
        public static void Open() => OpenSettings(SettingsPath);

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            // The module pages are built from the asset; a newly created one needs them listed again.
            var created = SettingsAssets.FindCore() == null;
            _settings = SettingsAssets.FindOrCreateCore();
            _serialized = new SerializedObject(_settings);
            _enabledModules = EnabledModuleIds();
            if (created)
            {
                EditorApplication.delayCall += SettingsService.NotifySettingsProviderChanged;
            }

            var page = _page = OneSdkUI.CreatePage(PageName,
                "Sell on ONE store and Google Play with one API, OneSdk.Purchase, without Unity IAP. Pick the store each Android build is for below.");
            var version = new Label($"ONE SDK {EditorEnvironment.PackageVersion ?? string.Empty}".TrimEnd()) { enableRichText = false };
            version.AddToClassList("os-page__version");
            page.Header.Add(version);
            _building = new Label { enableRichText = false };
            _building.AddToClassList("os-page__version");
            page.Header.Add(_building);
            _badge = OneSdkUI.CreateStatusBadge();
            page.Header.Add(_badge);

            _status = OneSdkUI.CreateStatusCard(
                "The same checks run before every Android build. Errors stop the build.",
                "No problems found.");
            page.Add(_status);
            page.Add(CreateStore());
            page.Add(CreateModules());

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

        VisualElement CreateStore()
        {
            var section = OneSdkUI.CreateSection("Store",
                "Same game code for both stores. Each Android build carries only the chosen store's code, so no build holds the other store's " +
                "payment code. The choice is the scripting define " + StoreSelection.GooglePlayDefine + ", and Unity recompiles every script " +
                "when a define changes: switching takes a while, but the editor checks the chosen store's code right away. Pick the store before you build.");

            // Both stores side by side, so nobody has to open a menu to learn that Google Play is there too.
            _store = OneSdkUI.CreateChoice(StoreNames, (int)StoreSelection.Current, index => SwitchStore((BuildStore)index));
            section.Add(OneSdkUI.CreateSetting("Store", _store, () => (ShownStore == BuildStore.GooglePlay
                    ? "Google Play: Android builds buy through Google Play. ONE store code, including the App License Checker, is left out."
                    : "ONE store: Android builds buy through ONE store. Google Play code is left out.")));

            var next = new VisualElement();
            next.AddToClassList("os-steps__row");
            var nextText = new Label("Next: enter the store's key on") { enableRichText = false };
            nextText.AddToClassList(OneSdkUI.DescriptionClass);
            nextText.AddToClassList("os-steps__text");
            next.Add(nextText);
            next.Add(OneSdkUI.ExternalLink(PurchaseSettingsSection.PageTitle,
                () => SettingsService.OpenProjectSettings(SettingsPath + "/" + PurchaseSettingsSection.PageTitle)));
            section.Add(next);

            _switching = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Switching...");
            _switching.style.display = DisplayStyle.None;
            section.Add(_switching);

            _platformNote = OneSdkUI.CreateStateLine(OneSdkUI.State.Warning, NotAndroidNote);
            section.Add(_platformNote);
            return section;
        }

        VisualElement CreateModules()
        {
            var section = OneSdkUI.CreateSection("Modules",
                "Turn on only what the game uses; modules that are off are left out of the build. Most games keep In-App Purchasing on. " +
                "A paid app that only checks its license can turn it off.");

            var switchable = BuildRegistry.AllModules.Where(m => !string.IsNullOrEmpty(m.EnabledProperty)).OrderBy(m => m.Order).ToList();
            if (switchable.Count == 0)
            {
                section.Add(OneSdkUI.CreateStateLine(OneSdkUI.State.Warning, "No module with a switch is compiled. Reinstall the package."));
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
                var oneStoreOnly = module.Id == LicensingModule.Id;
                if (oneStoreOnly)
                {
                    _licenseToggle = toggle;
                }

                // Read the property, not the toggle: binding fills the toggle after the page is built.
                section.Add(OneSdkUI.CreateSetting(module.DisplayName, toggle, () => property.boolValue ? on : off));
                if (oneStoreOnly)
                {
                    // The dimmed switch alone does not say why it cannot be changed; this line does, while Google Play is chosen.
                    _licenseProperty = property;
                    _licenseNotice = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "ONE store only.");
                    _licenseNotice.AddToClassList("os-setting__notice");
                    section.Add(_licenseNotice);
                }
            }

            return section;
        }

        /// <summary>
        /// The store the page shows: the one just picked while the switch is pending, otherwise the define's.
        /// </summary>
        BuildStore ShownStore => _pending ?? StoreSelection.Current;

        /// <summary>
        /// Shows the new choice first, then changes the scripting define a moment later. The define change recompiles
        /// every script and freezes the editor; changed at once, the page would stay frozen on the old choice.
        /// </summary>
        void SwitchStore(BuildStore store)
        {
            _pending = store;
            _store.SetEnabled(false);
            _switching.Set(OneSdkUI.State.None, $"Switching to {StoreNames[(int)store]}: scripts are recompiling. The editor may pause for a minute.");
            _switching.style.display = DisplayStyle.Flex;
            _building.text = "· Building for " + StoreNames[(int)store];
            _licenseToggle?.SetEnabled(store != BuildStore.GooglePlay);
            UpdateLicenseNotice();
            _page.Query<OneSdkUI.Setting>().ForEach(setting => setting.Refresh());
            _store.schedule.Execute(() =>
            {
                StoreSelection.Set(store);
                _pending = null;
                SettingsService.NotifySettingsProviderChanged();
                Refresh();
            }).StartingIn(150);
        }

        /// <summary>
        /// While Google Play is chosen, says under the App License Checker switch why it is dimmed and what that means for
        /// the game; hidden for ONE store.
        /// </summary>
        void UpdateLicenseNotice()
        {
            if (_licenseNotice == null)
            {
                return;
            }

            var googlePlay = ShownStore == BuildStore.GooglePlay;
            _licenseNotice.style.display = googlePlay ? DisplayStyle.Flex : DisplayStyle.None;
            if (!googlePlay)
            {
                return;
            }

            if (_licenseProperty.boolValue)
            {
                _licenseNotice.Set(OneSdkUI.State.Warning,
                    "ONE store only: Google Play builds have no license check, even with this switch on. " +
                    "Skip QueryLicense() in Google Play builds; the switch still applies to ONE store builds.");
            }
            else
            {
                _licenseNotice.Set(OneSdkUI.State.None,
                    "ONE store only: Google Play builds have no license check, so this switch cannot be turned on here.");
            }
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
            // The license switch keeps its value for the ONE store build; the Google Play build never includes it.
            _licenseToggle?.SetEnabled(ShownStore != BuildStore.GooglePlay);
            UpdateLicenseNotice();
            if (_pending == null)
            {
                // Recompiling rebuilds the page; when nothing recompiles (another active platform), unlock it here.
                _store?.Select((int)StoreSelection.Current);
                _store?.SetEnabled(true);
                if (_switching != null) _switching.style.display = DisplayStyle.None;
            }
            _building.text = "· Building for " + StoreNames[(int)ShownStore];
            var target = EditorUserBuildSettings.activeBuildTarget;
            _platformNote.style.display = target == BuildTarget.Android ? DisplayStyle.None : DisplayStyle.Flex;
            if (target == BuildTarget.iOS)
            {
                _platformNote.Set(OneSdkUI.State.None, IosNote);
            }
            else
            {
                _platformNote.Set(OneSdkUI.State.Warning, NotAndroidNote);
            }
            _page.Query<OneSdkUI.Setting>().ForEach(setting => setting.Refresh());
        }

        string EnabledModuleIds() => string.Join(",", BuildRegistry.EnabledModules(_settings).Select(m => m.Id));
    }
}
