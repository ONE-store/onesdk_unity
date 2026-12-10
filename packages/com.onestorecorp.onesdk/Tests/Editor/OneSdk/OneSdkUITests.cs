using System;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkUITests
    {
        sealed class HostWindow : EditorWindow { }

        HostWindow _window;

        [TearDown]
        public void CloseWindow()
        {
            if (_window != null)
            {
                _window.Close();
                _window = null;
            }
        }

        /// <summary>
        /// Puts <paramref name="element"/> in a window so that UI Toolkit dispatches its change events.
        /// </summary>
        void Host(VisualElement element)
        {
            // UI Toolkit dispatches events only inside a panel, and a window needs a graphics device (not -nographics).
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device to open a window; run without -nographics.");
            }

            _window = ScriptableObject.CreateInstance<HostWindow>();
            _window.Show();
            _window.rootVisualElement.Add(element);
        }

        [Test]
        public void StyleSheetIsFoundByGuid()
        {
            Assert.IsNotNull(OneSdkUI.StyleSheet, "OneSdkSettings.uss must keep the GUID written in OneSdkUI");
            var page = OneSdkUI.CreatePage("ONE store", "What the page is for.");
            Assert.IsTrue(page.styleSheets.Contains(OneSdkUI.StyleSheet));
        }

        [Test]
        public void EveryPartRequiresADescription()
        {
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreatePage("ONE store", ""));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateSection("Modules", " "));
            Assert.Throws<ArgumentNullException>(() => OneSdkUI.CreateSetting("Auto Login / Update", new Toggle(), null));
            Assert.Throws<InvalidOperationException>(() => OneSdkUI.CreateSetting("Auto Login / Update", new Toggle(), () => ""));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateAction(new Button(), null));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateWideAction(new Button(), " "));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateColumnLegend(("Monthly", "")));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateStatusCard("", "No problems."));
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateStateLine(OneSdkUI.State.Ok, ""));
        }

        [Test]
        public void ChildrenGoBelowTheHeaderAndDescription()
        {
            var page = OneSdkUI.CreatePage("ONE store", "Page description.");
            var section = OneSdkUI.CreateSection("Modules", "Section description.", OneSdkUI.ExternalLink("ONE Console", "https://example.com"));
            var child = new Label("child");
            section.Add(child);
            page.Add(section);

            Assert.AreSame(section, child.parent, "the logical parent is the section");
            Assert.AreNotSame(section, child.hierarchy.parent, "but the child sits in the section's content block");
            var texts = page.Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.Less(texts.IndexOf("ONE store"), texts.IndexOf("Page description."));
            Assert.Less(texts.IndexOf("Modules"), texts.IndexOf("Section description."));
            Assert.Less(texts.IndexOf("Section description."), texts.IndexOf("child"));
            Assert.IsTrue(texts.Any(t => t.StartsWith("ONE Console")), "the link sits in the section header");
        }

        [Test]
        public void SettingShowsTheDescriptionOfTheCurrentValue()
        {
            var toggle = new Toggle();
            var setting = OneSdkUI.CreateSetting("Auto Login / Update", toggle, () => toggle.value ? "On: shown." : "Off: reported.");
            Assert.AreEqual("Off: reported.", setting.Description);

            Host(setting);
            toggle.value = true;
            Assert.AreEqual("On: shown.", setting.Description, "a change of the control redraws its description");

            toggle.SetValueWithoutNotify(false);
            setting.Refresh();
            Assert.AreEqual("Off: reported.", setting.Description, "Refresh() covers changes that send no event");
        }

        [Test]
        public void SettingFollowsEnumFields()
        {
            var field = new EnumField(OneSdkUI.State.None);
            var setting = OneSdkUI.CreateSetting("Test Store", field, () => "Value: " + field.value);
            Host(setting);

            field.value = OneSdkUI.State.Warning;
            Assert.AreEqual("Value: Warning", setting.Description);
        }

        [Test]
        public void DescriptionsAreMarkedSoPagesCanBeChecked()
        {
            var page = OneSdkUI.CreatePage("ONE store", "Page description.");
            var section = OneSdkUI.CreateSection("Modules", "Section description.");
            section.Add(OneSdkUI.CreateSetting("In-App Purchasing", new Toggle(), () => "Setting description."));
            section.Add(OneSdkUI.CreateAction(new Button { text = "Obfuscate" }, "Action description."));
            section.Add(OneSdkUI.CreateColumnLegend(("Monthly", "Column description.")));
            page.Add(section);

            var descriptions = page.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEquivalent(new[]
            {
                "Page description.", "Section description.", "Setting description.", "Action description.", "Column description.",
            }, descriptions);
        }

        [Test]
        public void StateLineHidesTheIconOnlyForPlainNotes()
        {
            var line = OneSdkUI.CreateStateLine(OneSdkUI.State.Error, "Not generated yet.");
            var icon = line.Q<Image>();
            Assert.AreEqual(DisplayStyle.Flex, icon.style.display.value);
            Assert.IsNotNull(icon.image, "built-in error icon");

            line.Set(OneSdkUI.State.None, "Waiting for scripts to compile.");
            Assert.AreEqual(DisplayStyle.None, icon.style.display.value);
            Assert.AreEqual("Waiting for scripts to compile.", line.Text);

            line.Set(OneSdkUI.State.Ok, "Generated.");
            Assert.IsNotNull(icon.image, "built-in check icon");
        }

        [Test]
        public void StatusCardListsErrorsFirstOrSaysThereIsNoProblem()
        {
            var card = OneSdkUI.CreateStatusCard("The same checks run before every Android build.", "No problems found.");
            var only = card.Lines.Single();
            Assert.AreEqual(OneSdkUI.State.Ok, only.State);
            Assert.AreEqual("No problems found.", only.Text);

            card.Set(new[]
            {
                BuildValidator.Finding.Warning("Catalog is empty."),
                BuildValidator.Finding.Error("License key is missing."),
            });
            var lines = card.Lines.ToList();
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual(OneSdkUI.State.Error, lines[0].State);
            Assert.AreEqual("License key is missing.", lines[0].Text);
            Assert.AreEqual(OneSdkUI.State.Warning, lines[1].State);
        }

        [TestCase(0, 0, "Ready")]
        [TestCase(0, 1, "1 warning")]
        [TestCase(0, 3, "3 warnings")]
        [TestCase(1, 0, "1 issue")]
        [TestCase(2, 1, "2 issues · 1 warning")]
        public void BadgeCountsIssuesAndWarnings(int errors, int warnings, string expected)
        {
            Assert.AreEqual(expected, OneSdkUI.BadgeText(errors, warnings));
        }

        [Test]
        public void BadgeTakesTheColourOfTheWorstFinding()
        {
            var badge = OneSdkUI.CreateStatusBadge();
            Assert.IsTrue(badge.ClassListContains("os-badge--ok"));

            badge.Set(new[] { BuildValidator.Finding.Warning("w") });
            Assert.IsTrue(badge.ClassListContains("os-badge--warning"));
            Assert.IsFalse(badge.ClassListContains("os-badge--ok"));

            badge.Set(new[] { BuildValidator.Finding.Warning("w"), BuildValidator.Finding.Error("e") });
            Assert.IsTrue(badge.ClassListContains("os-badge--error"));
            Assert.IsFalse(badge.ClassListContains("os-badge--warning"));
            Assert.AreEqual("1 issue · 1 warning", badge.text);
        }

        [Test]
        public void RootPageDescribesEverything()
        {
            var root = new VisualElement();
            var provider = OneSdkSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                Assert.IsNotNull(root.Q<OneSdkUI.StatusCard>(), "the Status card is on the page");
                Assert.IsNotNull(root.Q<OneSdkUI.StatusBadge>());
                var settings = root.Query<OneSdkUI.Setting>().ToList();
                Assert.GreaterOrEqual(settings.Count, 3, "Store and the two module switches");
                Assert.IsTrue(settings.All(s => !string.IsNullOrWhiteSpace(s.Description)));
                Assert.IsTrue(root.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
                var sections = root.Query<OneSdkUI.Section>().ToList().Select(s => s.Q<Label>(className: "os-section__title")?.text).ToList();
                CollectionAssert.IsSupersetOf(sections, new[] { "Store", "Modules" });
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void PurchasePageDescribesEverything()
        {
            var content = new PurchaseSettingsSection().CreateContent();

            var settings = content.Query<OneSdkUI.Setting>().ToList();
            var labels = settings.Select(s => s.Q<Label>(className: "os-setting__label").text).ToList();
            CollectionAssert.AreEqual(new[] { "License Key", "Auto Login / Update", "Test Store", "Public Key", "Swift Package", "StoreKit Configuration" }, labels);
            Assert.IsTrue(settings.All(s => !string.IsNullOrWhiteSpace(s.Description)));
            Assert.IsTrue(content.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
            var sections = content.Query<OneSdkUI.Section>().ToList().Select(s => s.Q<Label>(className: "os-section__title").text).ToList();
            CollectionAssert.AreEqual(new[] { "ONE store", "Google Play", "Apple App Store", "Product Catalog" }, sections);
            Assert.AreEqual(2, content.Query<KeyField>().ToList().Count, "a key per store");
            Assert.IsTrue(content.Query<KeyField>().ToList().All(k => !string.IsNullOrWhiteSpace(k.State.Text)));
        }

        [Test]
        public void AppStoreSectionNeedsNoKeyAndShowsTheMinimumIos()
        {
            var saved = PlayerSettings.iOS.targetOSVersionString;
            try
            {
                PlayerSettings.iOS.targetOSVersionString = "13.0";
                var content = new PurchaseSettingsSection().CreateContent();
                var appStore = content.Query<OneSdkUI.Section>().ToList()
                    .First(s => s.Q<Label>(className: "os-section__title").text == "Apple App Store");
                var lines = appStore.Query<OneSdkUI.StateLine>().ToList();

                Assert.IsTrue(lines.Any(l => l.Text.StartsWith("No key needed")));
                var minimum = lines.First(l => l.Text.StartsWith("Target minimum iOS Version"));
                Assert.AreEqual(OneSdkUI.State.Warning, minimum.State, minimum.Text);
                var set = appStore.Query<Button>().ToList().First(b => b.text == "Set iOS 15.0");
                Assert.IsFalse(Hidden(set), "the button shows while the minimum is too low");

                PlayerSettings.iOS.targetOSVersionString = "15.0";
                content = new PurchaseSettingsSection().CreateContent();
                appStore = content.Query<OneSdkUI.Section>().ToList()
                    .First(s => s.Q<Label>(className: "os-section__title").text == "Apple App Store");
                minimum = appStore.Query<OneSdkUI.StateLine>().ToList().First(l => l.Text.StartsWith("Target minimum iOS Version"));
                Assert.AreEqual(OneSdkUI.State.Ok, minimum.State, minimum.Text);
                Assert.IsTrue(Hidden(appStore.Query<Button>().ToList().First(b => b.text == "Set iOS 15.0")), "nothing to set");
            }
            finally
            {
                PlayerSettings.iOS.targetOSVersionString = saved;
            }
        }

        static bool Hidden(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.style.display.keyword == StyleKeyword.Undefined && e.style.display.value == DisplayStyle.None)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void KeyFieldAsksToSaveAKeyThatDiffersFromTheCompiledOne()
        {
            string written = null;
            var key = new KeyField("License Key", "TestTangle", "Where the key comes from.", "Paste the key", "Obfuscate License Key",
                () => "compiled", k => written = k, () => (OneSdkUI.State.Error, "No key yet."));

            Assert.AreEqual(OneSdkUI.State.Ok, key.State.State, key.State.Text);
            key.Field.SetValueWithoutNotify("new key");
            key.Refresh();
            Assert.AreEqual(OneSdkUI.State.Warning, key.State.State);
            StringAssert.Contains("Obfuscate License Key", key.State.Text);

            var missing = new KeyField("Public Key", "TestTangle", "Where the key comes from.", "Paste the key", "Obfuscate Public Key",
                () => null, k => written = k, () => (OneSdkUI.State.Error, "No key yet."));
            Assert.AreEqual(OneSdkUI.State.Error, missing.State.State);
            Assert.IsNull(written, "nothing is written until the button is pressed");
        }

        [Test]
        public void ModuleSwitchesDescribeBothStates()
        {
            foreach (var module in BuildRegistry.AllModules.Where(m => !string.IsNullOrEmpty(m.EnabledProperty)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(module.DescriptionOn), module.Id + " needs DescriptionOn");
                Assert.IsFalse(string.IsNullOrWhiteSpace(module.DescriptionOff), module.Id + " needs DescriptionOff");
                Assert.AreNotEqual(module.DescriptionOn, module.DescriptionOff, module.Id);
            }
        }

        [Test]
        public void PlaceholderShowsOnlyWhileTheFieldIsEmpty()
        {
            var field = new TextField();
            var hint = OneSdkUI.AddPlaceholder(field, "Paste the license key");

            Assert.AreEqual("Paste the license key", hint.text);
            Assert.AreEqual(DisplayStyle.Flex, hint.style.display.value);
            Host(field);
            field.value = "MIIB";
            Assert.AreEqual(DisplayStyle.None, hint.style.display.value, "hidden once a key is entered");
            field.value = string.Empty;
            Assert.AreEqual(DisplayStyle.Flex, hint.style.display.value);
            Assert.Throws<ArgumentException>(() => OneSdkUI.AddPlaceholder(new TextField(), " "));
        }

        [Test]
        public void WideActionPutsTheDescriptionAboveAFullWidthButton()
        {
            var button = new Button { text = "Open Product Catalog" };
            var block = OneSdkUI.CreateWideAction(button, "Opens the window.");

            Assert.IsTrue(block.ClassListContains("os-action--wide"));
            Assert.AreEqual(2, block.childCount);
            Assert.IsTrue(block[0].ClassListContains(OneSdkUI.DescriptionClass), "the description comes first");
            Assert.AreSame(button, block[1]);
        }

        [Test]
        public void ChoiceHighlightsOneOptionAndReportsAPick()
        {
            var picked = -1;
            var choice = OneSdkUI.CreateChoice(new[] { "ONE store", "Google Play" }, 0, i => picked = i);

            Assert.AreEqual(2, choice.Buttons.Count);
            Assert.IsTrue(choice.Buttons[0].ClassListContains("os-choice__item--on"));
            Assert.IsFalse(choice.Buttons[1].ClassListContains("os-choice__item--on"));
            choice.Select(1);
            Assert.AreEqual(1, choice.Selected);
            Assert.IsTrue(choice.Buttons[1].ClassListContains("os-choice__item--on"));
            Assert.AreEqual(-1, picked, "Select does not call back");
        }

        [Test]
        public void StepsAreNumberedAndCanEndWithALink()
        {
            var steps = OneSdkUI.CreateSteps("Get your key:", ("Open", "ONE Console", "https://example.com"), ("Choose this app.", null, null));

            var numbers = steps.Query<Label>(className: "os-steps__number").ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "1.", "2." }, numbers);
            Assert.AreEqual(1, steps.Query<Label>(className: "os-link").ToList().Count, "only the first step opens a page");
            Assert.Throws<ArgumentException>(() => OneSdkUI.CreateSteps(" "));
        }

        [Test]
        public void RootPageShowsBothStoresAndWhereToGoNext()
        {
            var root = new VisualElement();
            var provider = OneSdkSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                var choice = root.Q<OneSdkUI.Choice>();
                Assert.IsNotNull(choice);
                CollectionAssert.AreEqual(new[] { "ONE store", "Google Play" }, choice.Buttons.Select(b => b.text).ToList());
                StringAssert.Contains("Google Play", root.Q<Label>(className: "os-page__description").text, "the first line says both stores");
                Assert.IsTrue(root.Query<Label>(className: "os-link").ToList().Any(l => l.text.StartsWith(PurchaseSettingsSection.PageTitle)));
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void PickingAStoreShowsItBeforeTheDefineChanges()
        {
            // The page is not in a panel, so the scheduled define change never runs: nothing recompiles in this test.
            var root = new VisualElement();
            var provider = OneSdkSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                var before = StoreSelection.Current;
                var other = before == BuildStore.OneStore ? 1 : 0;
                var choice = root.Q<OneSdkUI.Choice>();

                choice.Pick(other);

                Assert.AreEqual(other, choice.Selected, "the new store is highlighted at once");
                Assert.IsFalse(choice.enabledSelf, "no second pick while switching");
                Assert.AreEqual(before, StoreSelection.Current, "the define changes a moment later, after the page has shown the pick");
                var lines = root.Query<OneSdkUI.StateLine>().ToList().Select(l => l.Text).ToList();
                Assert.IsTrue(lines.Any(t => t.StartsWith("Switching to " + OneSdkSettingsProvider.StoreNames[other])), string.Join("\n", lines));
                var store = root.Query<OneSdkUI.Setting>().ToList().First(s => s.Q<Label>(className: "os-setting__label").text == "Store");
                StringAssert.StartsWith(OneSdkSettingsProvider.StoreNames[other], store.Description, "the description follows the pick");
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void GooglePlaySaysWhyTheLicenseCheckerIsDimmed()
        {
            if (StoreSelection.Current != BuildStore.OneStore)
            {
                Assert.Ignore("Needs a project that builds for ONE store.");
            }

            var root = new VisualElement();
            var provider = OneSdkSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                var notice = root.Q<OneSdkUI.StateLine>(className: "os-setting__notice");
                Assert.AreEqual(DisplayStyle.None, notice.style.display.value, "hidden while ONE store is chosen");

                root.Q<OneSdkUI.Choice>().Pick(1);

                Assert.AreEqual(DisplayStyle.Flex, notice.style.display.value);
                StringAssert.StartsWith("ONE store only: Google Play builds have no license check", notice.Text);
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void PurchasePageTellsHowToGetEachKey()
        {
            var content = new PurchaseSettingsSection().CreateContent();

            Assert.AreEqual(2, content.Query(className: "os-steps").ToList().Count, "a key guide per store");
            var tags = content.Query<Label>(className: "os-tag").ToList();
            Assert.AreEqual(3, tags.Count, "ONE store, Google Play and Apple App Store");
            Assert.AreEqual(1, tags.Count(t => t.text == "Building for this store"));
            Assert.AreEqual(2, tags.Count(t => t.text == "Not in this build"));
        }

        [Test]
        public void TextIsShownAsWritten()
        {
            var line = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "Use OneStoreProducts.<ID> in code.");
            Assert.IsFalse(line.Q<Label>().enableRichText, "angle brackets in descriptions must not be read as rich text tags");
        }
    }
}
