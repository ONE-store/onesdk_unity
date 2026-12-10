using System.Collections.Generic;
using System.Linq;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Project Settings > ONE store > In-App Purchasing: each store's key and options, and the product catalog, in the
    /// order of Unity IAP's In-App Purchasing page (store blocks, then the catalog).
    /// </summary>
    /// <remarks>
    /// Listed while In-App Purchasing or App License Checker is on; with only the App License Checker, the page keeps the
    /// ONE store license key and test store. Edits the core settings asset (options) and the generated Tangle classes
    /// (keys). Not thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    sealed class PurchaseSettingsSection : ISettingsSection
    {
        /// <summary>
        /// Title of the page in the Project Settings tree.
        /// </summary>
        public const string PageTitle = "In-App Purchasing";

        /// <summary>
        /// Text of the ONE store key button, also used in messages that say how to save the key.
        /// </summary>
        public const string OneStoreButtonText = "Obfuscate License Key";

        /// <summary>
        /// Text of the Google Play key button.
        /// </summary>
        public const string GooglePlayButtonText = "Obfuscate Public Key";

        public string Title => PageTitle;
        public string Description => "Each store's key and options, and the products the game sells.";
        public int Order => 50;
        public string[] Keywords => new[] { "IAP", "purchasing", "OneSdk.Purchase", "ONE store", "Google Play", "Apple App Store", "iOS", "license key", "public key", "test store", "dev_option", "login", "update", "products", "catalog" };

        OneSdkSettings _settings;
        SerializedObject _serialized;
        readonly List<KeyField> _keys = new List<KeyField>();
        readonly List<VisualElement> _purchaseOnly = new List<VisualElement>();
        Label _oneStoreTag;
        Label _googlePlayTag;
        Label _appStoreTag;
        OneSdkUI.StateLine _minimumIos;
        OneSdkUI.StateLine _uiScene;
        VisualElement _setMinimumIos;
        OneSdkUI.StateLine _purchaseOff;
        OneSdkUI.StateLine _devBuildOff;
        OneSdkUI.StateLine _catalog;
        OneSdkUI.StateLine _storeKit;
        Button _clearStoreKit;

        public VisualElement CreateContent()
        {
            _settings = SettingsAssets.FindOrCreateCore();
            _serialized = new SerializedObject(_settings);
            LicenseKeyProvider.Reset();
            _keys.Clear();
            _purchaseOnly.Clear();

            var content = new VisualElement();
            _purchaseOff = OneSdkUI.CreateStateLine(OneSdkUI.State.None,
                "In-App Purchasing is off, so only the ONE store license key and test store are shown, for the App License Checker.");
            content.Add(_purchaseOff);
            content.Add(CreateOneStore());
            content.Add(PurchaseOnly(CreateGooglePlay()));
            content.Add(PurchaseOnly(CreateAppStore()));
            content.Add(PurchaseOnly(CreateCatalog()));

            content.Bind(_serialized);
            content.TrackSerializedObjectValue(_serialized, _ => Refresh(content));
            void OnProjectChanged()
            {
                LicenseKeyProvider.Reset();
                Refresh(content);
            }

            content.RegisterCallback<AttachToPanelEvent>(_ => EditorApplication.projectChanged += OnProjectChanged);
            content.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.projectChanged -= OnProjectChanged);
            Refresh(content);
            return content;
        }

        VisualElement CreateOneStore()
        {
            _oneStoreTag = OneSdkUI.CreateTag("Building for this store");
            var section = OneSdkUI.CreateSection("ONE store",
                "In-app payments on ONE store, used when Store is ONE store on the ONE store page.", _oneStoreTag);

            section.Add(OneSdkUI.CreateSteps("Get your license key:",
                ("Open", "ONE Console", EditorEnvironment.OneConsoleUrl),
                ("Choose this app.", null, null),
                ("Go to License Management and copy the license key.", null, null)));
            var key = new KeyField("License Key", LicenseKeyProvider.OneStoreTangleClassName,
                "The device uses it to check purchases and the app license.",
                "Paste the license key from ONE Console",
                OneStoreButtonText, LicenseKeyProvider.Load, TangleGenerator.GenerateOneStore, OneStoreKeyMissing);
            _keys.Add(key);
            section.Add(key);

            var autoHandle = _serialized.FindProperty(OneSdkSettings.AutoHandleLoginAndUpdateProperty);
            section.Add(PurchaseOnly(OneSdkUI.CreateSetting("Auto Login / Update", new Toggle { bindingPath = autoHandle.propertyPath }, () => autoHandle.boolValue
                ? "On: if the user is not signed in to ONE store, or the ONE store app needs an install or update, that screen opens by itself and the request is tried again once."
                : "Off: the request fails and the game handles it, for example by calling LaunchSignInFlow() or LaunchUpdateOrInstallFlow() and trying again.")));

            var devOption = _serialized.FindProperty(OneSdkSettings.DevOptionProperty);
            section.Add(OneSdkUI.CreateSetting("Test Store", new EnumField(DevOption.None) { bindingPath = devOption.propertyPath }, () =>
            {
                var option = (DevOption)devOption.intValue;
                return option == DevOption.None
                    ? "None: the app uses the live ONE store. Keep this for release."
                    : $"{option}: Development Builds use the ONE store {option} test store ({OneSdkSettings.ToDevOptionValue(option)}). Release builds always use the live store.";
            }));
            _devBuildOff = OneSdkUI.CreateStateLine(OneSdkUI.State.Warning, "Development Build is off, so the next build uses the live store.");
            section.Add(_devBuildOff);
            return section;
        }

        VisualElement CreateGooglePlay()
        {
            _googlePlayTag = OneSdkUI.CreateTag("Not in this build");
            var section = OneSdkUI.CreateSection("Google Play",
                "In-app payments on Google Play, used when Store is Google Play on the ONE store page.", _googlePlayTag);

            section.Add(OneSdkUI.CreateSteps("Get your public key:",
                ("Open", "Play Console", GooglePlayModules.PlayConsoleUrl),
                ("Choose this app.", null, null),
                ("Go to Monetization setup > Licensing and copy the key.", null, null)));
            var key = new KeyField("Public Key", LicenseKeyProvider.GooglePlayTangleClassName,
                "The device uses it to check purchases.",
                "Paste the public key from Play Console",
                GooglePlayButtonText, LicenseKeyProvider.LoadGooglePlay, TangleGenerator.GenerateGooglePlay, GooglePlayKeyMissing);
            _keys.Add(key);
            section.Add(key);
            return section;
        }

        VisualElement CreateAppStore()
        {
            _appStoreTag = OneSdkUI.CreateTag("Not in this build");
            var section = OneSdkUI.CreateSection("Apple App Store",
                "In-app payments on the Apple App Store (StoreKit 2), used in iOS builds.", _appStoreTag);
            section.Add(OneSdkUI.CreateStateLine(OneSdkUI.State.Ok,
                "No key needed: StoreKit checks the purchases. Before granting, verify them on your server with the App Store Server API."));

            var source = IosPackageSource.Resolve(IosBuildPreprocessor.ProjectRoot);
            section.Add(OneSdkUI.CreateSetting("Swift Package", new Label(source.Url + " @ " + source.Version) { enableRichText = false },
                () => (source.Overridden ? $"Set in {IosPackageSource.LocalFile} on this machine. " : string.Empty)
                      + "The iOS build adds this onesdk-ios package to the Xcode project, and Xcode downloads it. "
                      + (_settings.EnableInAppPurchasing
                          ? $"It links {IosBuildRules.PurchaseProduct}."
                          : $"In-App Purchasing is off, so it links only {IosBuildRules.BaseProduct}.")));

            var storeKit = _serialized.FindProperty(OneSdkSettings.StoreKitConfigurationProperty);
            section.Add(OneSdkUI.CreateSetting("StoreKit Configuration", new TextField { bindingPath = storeKit.propertyPath, isReadOnly = true },
                () => string.IsNullOrWhiteSpace(storeKit.stringValue)
                    ? "None: iOS builds leave the Xcode scheme as it is, so the app buys from the App Store sandbox."
                    : $"Simulator builds copy {storeKit.stringValue} next to the Xcode project and set it as the StoreKit configuration of the Unity-iPhone scheme, " +
                      "so the app run from Xcode buys its test products. Device builds still use the App Store sandbox."));
            _storeKit = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Checking...");
            section.Add(_storeKit);
            section.Add(OneSdkUI.CreateAction(new Button(ChooseStoreKit) { text = "Choose..." },
                "Picks a .storekit file inside the project folder. Make one in Xcode with File > New > File > StoreKit Configuration File."));
            _clearStoreKit = new Button(() => SetStoreKit(string.Empty)) { text = "Clear" };
            section.Add(OneSdkUI.CreateAction(_clearStoreKit, "Removes the file from these settings. The file itself stays where it is."));

            _uiScene = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Checking...");
            section.Add(_uiScene);
            _minimumIos = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Checking...");
            section.Add(_minimumIos);
            _setMinimumIos = OneSdkUI.CreateWideAction(new Button(SetMinimumIos) { text = "Set iOS " + MinimumIosText },
                "Sets Player Settings > iOS > Target minimum iOS Version to " + MinimumIosText + ", the lowest version ONE SDK runs on.");
            section.Add(_setMinimumIos);
            return section;
        }

        void ChooseStoreKit()
        {
            var file = EditorUtility.OpenFilePanel("Choose StoreKit Configuration", IosBuildPreprocessor.ProjectRoot, IosStoreKit.Extension);
            if (string.IsNullOrEmpty(file))
            {
                return;
            }

            var path = IosStoreKit.ProjectPath(IosBuildPreprocessor.ProjectRoot, file);
            if (path == null)
            {
                EditorUtility.DisplayDialog("StoreKit Configuration",
                    "Choose a .storekit file inside the project folder, so that every machine and CI build finds it at the same path.", "OK");
                return;
            }

            SetStoreKit(path);
        }

        void SetStoreKit(string path)
        {
            _serialized.Update();
            _serialized.FindProperty(OneSdkSettings.StoreKitConfigurationProperty).stringValue = path;
            _serialized.ApplyModifiedProperties();
        }

        void RefreshStoreKit()
        {
            var path = _settings.StoreKitConfiguration;
            var set = !string.IsNullOrWhiteSpace(path);
            _clearStoreKit.SetEnabled(set);
            Show(_storeKit, set);
            if (!set)
            {
                return;
            }

            var findings = IosBuildPreprocessor.StoreKitChecks(_settings);
            var errors = findings.Where(f => f.IsError).ToList();
            if (errors.Count > 0)
            {
                _storeKit.Set(OneSdkUI.State.Error, errors[0].Message + " Simulator builds stop until then.");
            }
            else if (findings.Count > 0)
            {
                _storeKit.Set(OneSdkUI.State.Warning, findings.Count == 1 ? findings[0].Message : $"{findings.Count} products differ. {findings[0].Message}");
            }
            else
            {
                _storeKit.Set(OneSdkUI.State.Ok, $"{path} has every Apple App Store product of the Product Catalog.");
            }
        }

        static string MinimumIosText => $"{IosBuildRules.MinimumIos.Major}.{IosBuildRules.MinimumIos.Minor}";

        static void SetMinimumIos()
        {
            PlayerSettings.iOS.targetOSVersionString = MinimumIosText;
            AssetDatabase.SaveAssets();
        }

        void RefreshMinimumIos()
        {
            var editor = UnityEngine.Application.unityVersion;
            var update = IosBuildRules.UiSceneUpdate(editor);
            _uiScene.Set(update == null ? OneSdkUI.State.Ok : OneSdkUI.State.Warning, update == null
                ? $"Unity {editor} generates the UIScene life cycle that iOS 27 needs."
                : $"Unity {editor} does not generate the UIScene life cycle that iOS 27 needs, so iOS builds stop. Update the editor to {update} or later.");

            var target = IosBuildRules.TargetIos(PlayerSettings.iOS.targetOSVersionString, UnityEngine.Application.unityVersion);
            var low = target < IosBuildRules.MinimumIos;
            _minimumIos.Set(low ? OneSdkUI.State.Warning : OneSdkUI.State.Ok, low
                ? $"Target minimum iOS Version is {target.Major}.{target.Minor}. iOS builds stop until it is {MinimumIosText} or later."
                : $"Target minimum iOS Version is {target.Major}.{target.Minor}, which ONE SDK supports.");
            Show(_setMinimumIos, low);
        }

        VisualElement CreateCatalog()
        {
            var section = OneSdkUI.CreateSection("Product Catalog",
                "The products the game sells, with their names in each language and what they grant. Edit them in the Product Catalog window.");
            _catalog = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Checking...");
            section.Add(_catalog);
            section.Add(OneSdkUI.CreateWideAction(new Button(ProductCatalogWindow.Open) { text = "Open Product Catalog" },
                "Opens the window where you add products and their store overrides (also in Window > ONE store)."));
            return section;
        }

        void Refresh(VisualElement content)
        {
            if (_settings == null)
            {
                return;
            }

            var purchase = _settings.EnableInAppPurchasing;
            Show(_purchaseOff, !purchase);
            _purchaseOnly.ForEach(e => Show(e, purchase));

            // The store define picks between the Android stores; an iOS build is always Apple App Store.
            var ios = EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS;
            var googlePlay = StoreSelection.IsGooglePlay;
            SetTag(_oneStoreTag, !ios && !googlePlay);
            SetTag(_googlePlayTag, !ios && googlePlay);
            SetTag(_appStoreTag, ios);
            RefreshMinimumIos();
            RefreshStoreKit();

            var option = (DevOption)_serialized.FindProperty(OneSdkSettings.DevOptionProperty).intValue;
            Show(_devBuildOff, option != DevOption.None && !googlePlay && !EditorUserBuildSettings.development);

            RefreshCatalog();
            _keys.ForEach(k => k.Refresh());
            content.Query<OneSdkUI.Setting>().ForEach(setting => setting.Refresh());
        }

        void RefreshCatalog()
        {
            var products = SettingsAssets.Find<OneSdkProducts>(OneSdkProducts.DefaultResourceName);
            var list = products?.Products ?? new List<OneSdkProduct>();
            var problems = ProductChecks.ForProducts(list).Select(p => p.Summary).Distinct().Count();
            if (list.Count == 0)
            {
                _catalog.Set(OneSdkUI.State.None, "No products yet. Add them in the Product Catalog, unless the game passes product IDs in code.");
                return;
            }

            var languages = list.Where(p => p != null)
                .SelectMany(p => new[] { p.defaultDescription }.Concat(p.translations ?? new List<ProductDescription>()))
                .Where(d => d != null).Select(d => OneSdkProduct.Normalize(d.locale)).Distinct().Count();
            var overrides = list.Count(p => p != null && (!string.IsNullOrWhiteSpace(p.oneStoreId) || p.oneStoreMonthly || !string.IsNullOrWhiteSpace(p.googlePlayId)
                || !string.IsNullOrWhiteSpace(p.appleAppStoreId)));
            var summary = $"{list.Count} product(s) · {languages} language(s) · {overrides} with a store override";
            _catalog.Set(problems == 0 ? OneSdkUI.State.Ok : OneSdkUI.State.Warning,
                problems == 0 ? summary + "." : $"{summary}. {problems} problem(s): see the Product Catalog.");
        }

        (OneSdkUI.State, string) OneStoreKeyMissing()
        {
            if (StoreSelection.IsGooglePlay)
            {
                return (OneSdkUI.State.None, "No key yet. Only ONE store builds use it; you can save it now.");
            }

            return _settings.EnableAppLicenseChecker
                ? (OneSdkUI.State.Error, "No key yet. Android builds fail until you save one, because App License Checker is on.")
                : (OneSdkUI.State.Warning, "No key yet. Purchases work, but the device does not check their signatures.");
        }

        static (OneSdkUI.State, string) GooglePlayKeyMissing()
            => StoreSelection.IsGooglePlay
                ? (OneSdkUI.State.Warning, "No key yet. Purchases work, but the device does not check their signatures.")
                : (OneSdkUI.State.None, "No key yet. Only Google Play builds use it; you can save it now.");

        VisualElement PurchaseOnly(VisualElement element)
        {
            _purchaseOnly.Add(element);
            return element;
        }

        static void SetTag(Label tag, bool building)
        {
            tag.text = building ? "Building for this store" : "Not in this build";
            tag.EnableInClassList("os-tag--accent", building);
        }

        static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
