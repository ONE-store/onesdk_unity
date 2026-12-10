using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UIElements;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    /// <summary>
    /// The In-App Purchasing page, Project Settings > ONE store > In-App Purchasing: automatic login/update handling,
    /// test store and ONE store Overrides.
    /// </summary>
    /// <remarks>
    /// Built with UI Toolkit from <see cref="OneStoreUI"/>. Edits the OneStorePurchasingSettings asset and creates it on
    /// first open; products themselves are in the Unity IAP Catalog. Problems that also stop or warn the build (the
    /// settings asset location, the catalog and overrides, the Unity IAP version) are on the ONE store page's Status. Not
    /// thread-safe; UI Toolkit runs only on the Unity main thread.
    /// </remarks>
    sealed class PurchasingSettingsSection : ISettingsSection
    {
        public string Title => "In-App Purchasing";

        public string Description =>
            "ONE store options for Unity IAP. Read when OneStorePurchasing.Register() runs.";

        public int Order => 100;
        public string[] Keywords => new[] { "IAP", "purchasing", "billing", "product", "catalog", "override", "monthly", "test store", "login", "update" };

        OneStorePurchasingSettings _settings;
        SerializedObject _serialized;
        OneStoreUI.StateLine _devBuildOff;

        public VisualElement CreateContent()
        {
            _settings = SettingsAssets.FindOrCreate<OneStorePurchasingSettings>(OneStorePurchasingSettings.DefaultResourceName);
            _serialized = new SerializedObject(_settings);

            var content = new VisualElement();
            content.Add(CreateStoreOptions());
            content.Add(new OverridesView(_settings).Create());

            content.Bind(_serialized);
            content.TrackSerializedObjectValue(_serialized, _ => Refresh(content));
            void OnProjectChanged() => Refresh(content);
            content.RegisterCallback<AttachToPanelEvent>(_ => EditorApplication.projectChanged += OnProjectChanged);
            content.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.projectChanged -= OnProjectChanged);
            Refresh(content);
            return content;
        }

        VisualElement CreateStoreOptions()
        {
            var section = OneStoreUI.CreateSection("Store Options", "How the store behaves in the game and in test builds.");

            var autoHandle = _serialized.FindProperty("autoHandleLoginAndUpdate");
            section.Add(OneStoreUI.CreateSetting("Auto Login / Update", new Toggle { bindingPath = autoHandle.propertyPath }, () => autoHandle.boolValue
                ? "On: if the user is not signed in to ONE store, or the ONE store app needs an update, that screen opens by itself " +
                  "and the request is tried again."
                : "Off: the request fails and the game handles it, for example by calling LaunchSignInFlow() or LaunchUpdateOrInstallFlow()."));

            var devOption = _serialized.FindProperty("devOption");
            section.Add(OneStoreUI.CreateSetting("Test Store", new EnumField(DevOption.None) { bindingPath = devOption.propertyPath }, () =>
            {
                var option = (DevOption)devOption.intValue;
                var value = OneStorePurchasingSettings.ToDevOptionValue(option);
                switch (option)
                {
                    case DevOption.None:
                        return "None: the app uses the live ONE store.";
                    default:
                        return $"{option}: Development Builds use the ONE store {option} test store ({value}). Release builds always use the live store.";
                }
            }));
            _devBuildOff = OneStoreUI.CreateStateLine(OneStoreUI.State.Warning,
                "Development Build is off, so the next build uses the live store.");
            section.Add(_devBuildOff);
            return section;
        }

        void Refresh(VisualElement content)
        {
            if (_settings == null)
            {
                return;
            }

            content.Query<OneStoreUI.Setting>().ForEach(setting => setting.Refresh());

            var option = (DevOption)_serialized.FindProperty("devOption").intValue;
            Show(_devBuildOff, option != DevOption.None && !EditorUserBuildSettings.development);
        }

        static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
