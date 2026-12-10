using System;
using System.Collections.Generic;
using System.Linq;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Window > ONE store > Editor Store: chooses how the editor store (<see cref="EditorStore"/>) answers while the
    /// game runs with the Play button — the next request's scenario, the products the player owns and a delay.
    /// </summary>
    /// <remarks>
    /// The same things game code and tests can set with <see cref="EditorStore.Next(EditorScenario)"/>,
    /// <see cref="EditorStore.Own"/> and <see cref="EditorStore.Delay"/>. Choices made before Play are applied when Play
    /// starts. Not thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    public sealed class EditorStoreWindow : EditorWindow
    {
        /// <summary>
        /// Title of the window.
        /// </summary>
        public const string Title = "Editor Store";

        /// <summary>
        /// Menu path of the window.
        /// </summary>
        public const string MenuPath = "Window/ONE store/" + Title;

        EditorStoreView _view;

        /// <summary>
        /// Opens the window, or brings it to the front.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void Open()
        {
            var window = GetWindow<EditorStoreWindow>();
            window.titleContent = new GUIContent(Title);
            window.minSize = new Vector2(420, 300);
            window.Show();
        }

        void CreateGUI()
        {
            _view = new EditorStoreView(OneSdkProducts.Load, OneSdkProducts.CurrentStore, () => EditorApplication.isPlaying);
            rootVisualElement.Add(_view);
            _view.schedule.Execute(_view.Refresh).Every(300);
        }

        void OnFocus() => _view?.RebuildProducts();
    }

    /// <summary>
    /// The content of the Editor Store window. Kept apart from the window so tests can build it without opening one.
    /// </summary>
    sealed class EditorStoreView : VisualElement
    {
        /// <summary>
        /// A row of the Next request section: the scenario (null for normal), its name, what it does and whether it is
        /// ONE store's alone.
        /// </summary>
        internal readonly struct ScenarioRow
        {
            public ScenarioRow(EditorScenario? scenario, string name, string description, bool oneStoreOnly = false)
            {
                Scenario = scenario;
                Name = name;
                Description = description;
                OneStoreOnly = oneStoreOnly;
            }

            public EditorScenario? Scenario { get; }
            public string Name { get; }
            public string Description { get; }
            public bool OneStoreOnly { get; }
        }

        internal static readonly ScenarioRow[] Scenarios =
        {
            new ScenarioRow(null, "Normal", "Every request succeeds."),
            new ScenarioRow(EditorScenario.UserCanceled, "User canceled", "The next purchase is canceled on the payment screen."),
            new ScenarioRow(EditorScenario.ItemAlreadyOwned, "Already owned", "The next purchase answers that the player already owns the product."),
            new ScenarioRow(EditorScenario.Pending, "Pending", "The next purchase waits, like a payment that finishes later, and stays pending in queries."),
            new ScenarioRow(EditorScenario.QueryFails, "Query fails", "The next product or purchase query fails."),
            new ScenarioRow(EditorScenario.NetworkError, "Network error", "The next request of any kind times out on the network."),
            new ScenarioRow(EditorScenario.Disconnected, "Disconnected", "The next request of any kind finds the store service disconnected."),
            new ScenarioRow(EditorScenario.NeedLogin, "Needs sign-in", "The next purchase, purchase query or license check needs a ONE store sign-in. Choose below how the sign-in screen ends.", true),
            new ScenarioRow(EditorScenario.NeedUpdate, "Needs update", "The next purchase, purchase query or license check needs the ONE store app installed or updated. Choose below how that screen ends.", true),
            new ScenarioRow(EditorScenario.NotLicensed, "Not licensed", "The next license check answers that this app isn't licensed.", true),
            new ScenarioRow(EditorScenario.LicenseFails, "License check fails", "The next license check can't reach the store and fails.", true),
        };

        internal static readonly string[] ScreenNames = { "Succeeds", "Closed", "Fails" };

        internal static string DescribeScreen(EditorScreen screen)
        {
            switch (screen)
            {
                case EditorScreen.Cancel: return "The user closes the screen, so the request ends with the sign-in or update still needed.";
                case EditorScreen.Fail: return "The screen can't finish, so the request ends with the sign-in or update still needed.";
                default: return "The user signs in, or installs or updates the ONE store app. With Auto Login / Update on, the request is tried once more and succeeds.";
            }
        }

        /// <summary>
        /// The ownership choices for a product type, in menu order; null is "Not owned".
        /// </summary>
        internal static EditorOwnership?[] OwnershipChoices(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Consumable:
                    return new EditorOwnership?[] { null, EditorOwnership.Unconfirmed };
                case ProductKind.Subscription:
                    return new EditorOwnership?[] { null, EditorOwnership.Unconfirmed, EditorOwnership.Confirmed, EditorOwnership.RenewalCanceled, EditorOwnership.Expired };
                default:
                    return new EditorOwnership?[] { null, EditorOwnership.Unconfirmed, EditorOwnership.Confirmed };
            }
        }

        internal static string OwnershipName(EditorOwnership? ownership)
        {
            switch (ownership)
            {
                case null: return "Not owned";
                case EditorOwnership.Unconfirmed: return "Unconfirmed";
                case EditorOwnership.Confirmed: return "Confirmed";
                case EditorOwnership.RenewalCanceled: return "Renewal canceled";
                default: return "Expired";
            }
        }

        internal static string DescribeOwnership(ProductKind kind, EditorOwnership? ownership)
        {
            var type = kind == ProductKind.Consumable ? "Consumable" : kind == ProductKind.Subscription ? "Subscription" : "Non-consumable";
            switch (ownership)
            {
                case null: return type + ". The player doesn't own it.";
                case EditorOwnership.Unconfirmed: return type + ". Bought but not yet granted: queries return it and the game has to grant it and call " + (kind == ProductKind.Consumable ? "Consume." : "Acknowledge.");
                case EditorOwnership.Confirmed: return type + (kind == ProductKind.Subscription ? ". Bought and confirmed; it renews." : ". Bought and confirmed; queries and restores return it.");
                case EditorOwnership.RenewalCanceled: return type + ". Confirmed, but renewal is canceled: still active until the period ends.";
                default: return type + ". It has ended; queries no longer return it.";
            }
        }

        readonly Func<OneSdkProducts> _catalog;
        readonly ProductStore _store;
        readonly Func<bool> _playing;
        readonly OneSdkUI.StateLine _status;
        readonly List<RadioButton> _radios = new List<RadioButton>();
        readonly List<Label> _armedTags = new List<Label>();
        readonly OneSdkUI.Choice _screen;
        readonly OneSdkUI.Setting _screenSetting;
        readonly VisualElement _products;
        readonly OneSdkUI.Setting _delaySetting;
        readonly Slider _delay;
        readonly DropdownField _promoted;
        readonly Button _send;
        readonly OneSdkUI.Setting _promotedSetting;
        readonly List<string> _promotable = new List<string>();

        internal EditorStoreView(Func<OneSdkProducts> catalog, ProductStore store, Func<bool> playing)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _store = store;
            _playing = playing ?? throw new ArgumentNullException(nameof(playing));
            style.flexGrow = 1;

            var page = OneSdkUI.CreatePage(EditorStoreWindow.Title,
                "Chooses how OneSdk.Purchase answers in the editor while the game runs with the Play button. " +
                "Game code and tests can set the same things with EditorStore.Next, EditorStore.Own and EditorStore.Delay.");
            _status = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Not playing.");
            page.Add(_status);
            Add(page);

            var next = OneSdkUI.CreateSection("Next request",
                "How the next request it applies to ends. The requests after it go back to normal, and so does this choice.");
            for (var i = 0; i < Scenarios.Length; i++)
            {
                next.Add(CreateScenarioRow(i));
            }

            _screen = OneSdkUI.CreateChoice(ScreenNames, (int)EditorStoreChoices.Screen, index =>
            {
                EditorStoreChoices.SetScenario(EditorStoreChoices.Scenario, (EditorScreen)index, _playing());
                _screenSetting?.Refresh();
            });
            _screenSetting = OneSdkUI.CreateSetting("ONE store screen", _screen, () => DescribeScreen((EditorScreen)_screen.Selected));
            next.Add(_screenSetting);
            page.Add(next);

            var owned = OneSdkUI.CreateSection("Owned products",
                "What the player already owns when the game queries or restores purchases, as if it had been bought earlier. " +
                "Products come from the Product Catalog of the store this build is for.");
            _products = new VisualElement();
            owned.Add(_products);
            page.Add(owned);

            var delay = OneSdkUI.CreateSection("Response delay",
                "Slows every answer down, to see the game's loading states.");
            _delay = new Slider(0f, 5f) { value = EditorStoreChoices.Delay, showInputField = true };
            _delay.RegisterValueChangedCallback(change =>
            {
                EditorStoreChoices.SetDelay(Mathf.Round(change.newValue * 10f) / 10f, _playing());
                _delaySetting?.Refresh();
            });
            _delaySetting = OneSdkUI.CreateSetting("Delay", _delay, () => EditorStoreChoices.Delay <= 0f
                ? "Answers come at once."
                : $"Every answer waits {EditorStoreChoices.Delay:0.0} seconds.");
            delay.Add(_delaySetting);
            page.Add(delay);

            if (_store == ProductStore.AppleAppStore)
            {
                var appStore = OneSdkUI.CreateSection("Apple App Store",
                    "What GetExtensions<AppStoreExtensions>() answers in the editor while it builds for iOS.");
                _promoted = new DropdownField();
                _send = new Button(SendPromoted) { text = "Send" };
                var row = new VisualElement();
                row.AddToClassList("os-promoted");
                _promoted.AddToClassList("os-promoted__field");
                row.Add(_promoted);
                row.Add(_send);
                _promotedSetting = OneSdkUI.CreateSetting("Promoted purchase", row, DescribePromoted);
                appStore.Add(_promotedSetting);
                appStore.Add(OneSdkUI.CreateColumnLegend(
                    ("Can make payments", "Always true."),
                    ("Storefront", "KOR, 143466: Korea."),
                    ("Refund and offer code sheets", "Close at once with Ok."),
                    ("App account token", "The token the purchase was made with, or none."),
                    ("Expiration date", "A subscription expires a month after it was bought; other products never do.")));
                page.Add(appStore);
            }

            var reset = OneSdkUI.CreateSection("Reset", "Starts over.");
            reset.Add(OneSdkUI.CreateAction(new Button(ResetAll) { text = "Reset" },
                "Clears the scenario, the owned products and the delay, here and in the editor store."));
            page.Add(reset);

            RebuildProducts();
            Refresh();
        }

        /// <summary>
        /// The scenario radio buttons, in <see cref="Scenarios"/> order.
        /// </summary>
        internal IReadOnlyList<RadioButton> Radios => _radios;

        /// <summary>
        /// The ownership menus of the products shown, by product id.
        /// </summary>
        internal Dictionary<string, DropdownField> OwnershipFields { get; } = new Dictionary<string, DropdownField>();

        VisualElement CreateScenarioRow(int index)
        {
            var row = Scenarios[index];
            var oneStore = _store == ProductStore.OneStore;
            var block = new VisualElement();
            block.AddToClassList("os-scenario");

            var line = new VisualElement();
            line.AddToClassList("os-scenario__line");
            var radio = new RadioButton(row.Name) { value = EditorStoreChoices.Scenario == row.Scenario };
            radio.AddToClassList("os-scenario__radio");
            radio.RegisterValueChangedCallback(change =>
            {
                if (change.newValue)
                {
                    Pick(index);
                }
            });
            line.Add(radio);
            if (row.OneStoreOnly)
            {
                line.Add(OneSdkUI.CreateTag("ONE store"));
            }

            var armed = OneSdkUI.CreateTag("Armed", accent: true);
            armed.style.display = DisplayStyle.None;
            line.Add(armed);
            block.Add(line);

            var description = row.Description;
            if (row.OneStoreOnly && !oneStore)
            {
                description += " Only when building for ONE store.";
                radio.SetEnabled(false);
            }

            var label = new Label(description) { enableRichText = false };
            label.AddToClassList(OneSdkUI.DescriptionClass);
            label.AddToClassList("os-scenario__description");
            block.Add(label);

            _radios.Add(radio);
            _armedTags.Add(armed);
            return block;
        }

        void Pick(int index)
        {
            for (var i = 0; i < _radios.Count; i++)
            {
                if (i != index)
                {
                    _radios[i].SetValueWithoutNotify(false);
                }
            }

            EditorStoreChoices.SetScenario(Scenarios[index].Scenario, (EditorScreen)_screen.Selected, _playing());
            Refresh();
        }

        /// <summary>
        /// Rebuilds the owned products from the Product Catalog, which may have changed in its own window.
        /// </summary>
        internal void RebuildProducts()
        {
            _products.Clear();
            OwnershipFields.Clear();
            var catalog = _catalog();
            var sold = catalog == null
                ? new List<OneSdkProduct>()
                : catalog.Products.Where(p => p != null && p.IsSoldIn(_store) && !string.IsNullOrEmpty(p.StoreIdFor(_store))).ToList();
            if (_promoted != null)
            {
                _promotable.Clear();
                _promotable.AddRange(sold.Select(p => p.StoreIdFor(_store)));
                _promoted.choices = new List<string>(_promotable);
                if (!_promotable.Contains(_promoted.value))
                {
                    _promoted.SetValueWithoutNotify(_promotable.Count > 0 ? _promotable[0] : null);
                }
            }

            if (sold.Count == 0)
            {
                _products.Add(OneSdkUI.CreateStateLine(OneSdkUI.State.Warning,
                    "No Product Catalog products are sold in this store yet, so there is nothing to own."));
                _products.Add(OneSdkUI.ExternalLink("Open Product Catalog", ProductCatalogWindow.Open));
                return;
            }

            foreach (var product in sold)
            {
                var id = product.StoreIdFor(_store);
                var kind = product.kind;
                var choices = OwnershipChoices(kind);
                var current = EditorStoreChoices.OwnershipOf(id);
                var index = Math.Max(0, Array.IndexOf(choices, current));
                var field = new DropdownField(choices.Select(OwnershipName).ToList(), index);
                OneSdkUI.Setting setting = null;
                field.RegisterValueChangedCallback(_ =>
                {
                    EditorStoreChoices.SetOwnership(id, choices[field.index], _playing());
                    setting?.Refresh();
                });
                setting = OneSdkUI.CreateSetting(id, field, () => DescribeOwnership(kind, choices[Math.Max(0, field.index)]));
                _products.Add(setting);
                OwnershipFields[id] = field;
            }
        }

        /// <summary>
        /// Updates the status line, the Armed tags and the choice after the editor store has used the scenario.
        /// </summary>
        internal void Refresh()
        {
            var playing = _playing();
            if (EditorStoreChoices.ForgetUsedScenario(playing))
            {
                for (var i = 0; i < _radios.Count; i++)
                {
                    _radios[i].SetValueWithoutNotify(Scenarios[i].Scenario == null);
                }
            }

            var store = _store == ProductStore.GooglePlay ? "Google Play" : _store == ProductStore.AppleAppStore ? "Apple App Store" : "ONE store";
            _status.Set(OneSdkUI.State.None, playing
                ? $"Playing as {store}. Changes here apply at once."
                : $"Not playing. The store is {store}, and these choices are applied when Play starts.");

            var armed = EditorStoreChoices.Scenario;
            for (var i = 0; i < _armedTags.Count; i++)
            {
                var on = armed.HasValue && Scenarios[i].Scenario == armed;
                _armedTags[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var needsScreen = armed == EditorScenario.NeedLogin || armed == EditorScenario.NeedUpdate;
            _screenSetting.SetEnabled(needsScreen);
            if (_send != null)
            {
                _send.SetEnabled(playing && _promotable.Count > 0);
                _promotedSetting.Refresh();
            }
        }

        /// <summary>
        /// The product id chosen to send as a promoted purchase, or null.
        /// </summary>
        internal DropdownField PromotedField => _promoted;

        string DescribePromoted()
        {
            if (_promotable.Count == 0)
            {
                return "No Product Catalog products are sold in the Apple App Store yet, so there is nothing to send.";
            }

            return _playing()
                ? "Sends this product as if the player tapped it on the App Store product page. The game gets it through SetPromotedPurchaseListener, as on a device."
                : "Press Play first: Play starts the editor store afresh, so a product sent before it would be lost.";
        }

        void SendPromoted()
        {
            if (!string.IsNullOrEmpty(_promoted?.value))
            {
                EditorStore.PromotePurchase(_promoted.value);
            }
        }

        void ResetAll()
        {
            EditorStoreChoices.Clear();
            for (var i = 0; i < _radios.Count; i++)
            {
                _radios[i].SetValueWithoutNotify(Scenarios[i].Scenario == null);
            }

            _screen.Select(0);
            _delay.SetValueWithoutNotify(0f);
            _delaySetting.Refresh();
            RebuildProducts();
            Refresh();
        }
    }
}
