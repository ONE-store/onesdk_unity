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
    public class OneStoreUITests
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
            Assert.IsNotNull(OneStoreUI.StyleSheet, "OneStoreSettings.uss must keep the GUID written in OneStoreUI");
            var page = OneStoreUI.CreatePage("ONE store", "What the page is for.");
            Assert.IsTrue(page.styleSheets.Contains(OneStoreUI.StyleSheet));
        }

        [Test]
        public void EveryPartRequiresADescription()
        {
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreatePage("ONE store", ""));
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreateSection("Modules", " "));
            Assert.Throws<ArgumentNullException>(() => OneStoreUI.CreateSetting("Auto Login / Update", new Toggle(), null));
            Assert.Throws<InvalidOperationException>(() => OneStoreUI.CreateSetting("Auto Login / Update", new Toggle(), () => ""));
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreateAction(new Button(), null));
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreateColumnLegend(("Monthly", "")));
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreateStatusCard("", "No problems."));
            Assert.Throws<ArgumentException>(() => OneStoreUI.CreateStateLine(OneStoreUI.State.Ok, ""));
        }

        [Test]
        public void ChildrenGoBelowTheHeaderAndDescription()
        {
            var page = OneStoreUI.CreatePage("ONE store", "Page description.");
            var section = OneStoreUI.CreateSection("Modules", "Section description.", OneStoreUI.ExternalLink("ONE Console", "https://example.com"));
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
            var setting = OneStoreUI.CreateSetting("Auto Login / Update", toggle, () => toggle.value ? "On: shown." : "Off: reported.");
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
            var field = new EnumField(OneStoreUI.State.None);
            var setting = OneStoreUI.CreateSetting("Test Store", field, () => "Value: " + field.value);
            Host(setting);

            field.value = OneStoreUI.State.Warning;
            Assert.AreEqual("Value: Warning", setting.Description);
        }

        [Test]
        public void DescriptionsAreMarkedSoPagesCanBeChecked()
        {
            var page = OneStoreUI.CreatePage("ONE store", "Page description.");
            var section = OneStoreUI.CreateSection("Modules", "Section description.");
            section.Add(OneStoreUI.CreateSetting("In-App Purchasing", new Toggle(), () => "Setting description."));
            section.Add(OneStoreUI.CreateAction(new Button { text = "Obfuscate" }, "Action description."));
            section.Add(OneStoreUI.CreateColumnLegend(("Monthly", "Column description.")));
            page.Add(section);

            var descriptions = page.Query<Label>(className: OneStoreUI.DescriptionClass).ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEquivalent(new[]
            {
                "Page description.", "Section description.", "Setting description.", "Action description.", "Column description.",
            }, descriptions);
        }

        [Test]
        public void StateLineHidesTheIconOnlyForPlainNotes()
        {
            var line = OneStoreUI.CreateStateLine(OneStoreUI.State.Error, "Not generated yet.");
            var icon = line.Q<Image>();
            Assert.AreEqual(DisplayStyle.Flex, icon.style.display.value);
            Assert.IsNotNull(icon.image, "built-in error icon");

            line.Set(OneStoreUI.State.None, "Waiting for scripts to compile.");
            Assert.AreEqual(DisplayStyle.None, icon.style.display.value);
            Assert.AreEqual("Waiting for scripts to compile.", line.Text);

            line.Set(OneStoreUI.State.Ok, "Generated.");
            Assert.IsNotNull(icon.image, "built-in check icon");
        }

        [Test]
        public void StatusCardListsErrorsFirstOrSaysThereIsNoProblem()
        {
            var card = OneStoreUI.CreateStatusCard("The same checks run before every Android build.", "No problems found.");
            var only = card.Lines.Single();
            Assert.AreEqual(OneStoreUI.State.Ok, only.State);
            Assert.AreEqual("No problems found.", only.Text);

            card.Set(new[]
            {
                BuildValidator.Finding.Warning("Catalog is empty."),
                BuildValidator.Finding.Error("License key is missing."),
            });
            var lines = card.Lines.ToList();
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual(OneStoreUI.State.Error, lines[0].State);
            Assert.AreEqual("License key is missing.", lines[0].Text);
            Assert.AreEqual(OneStoreUI.State.Warning, lines[1].State);
        }

        [TestCase(0, 0, "Ready")]
        [TestCase(0, 1, "1 warning")]
        [TestCase(0, 3, "3 warnings")]
        [TestCase(1, 0, "1 issue")]
        [TestCase(2, 1, "2 issues · 1 warning")]
        public void BadgeCountsIssuesAndWarnings(int errors, int warnings, string expected)
        {
            Assert.AreEqual(expected, OneStoreUI.BadgeText(errors, warnings));
        }

        [Test]
        public void BadgeTakesTheColourOfTheWorstFinding()
        {
            var badge = OneStoreUI.CreateStatusBadge();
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
        public void OneStorePageDescribesEverything()
        {
            var root = new VisualElement();
            var provider = OneStoreSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                Assert.IsNotNull(root.Q<OneStoreUI.StatusCard>(), "the Status card is on the page");
                Assert.IsNotNull(root.Q<OneStoreUI.StatusBadge>());
                var settings = root.Query<OneStoreUI.Setting>().ToList();
                Assert.IsNotEmpty(settings, "module switches");
                Assert.IsTrue(settings.All(s => !string.IsNullOrWhiteSpace(s.Description)));
                Assert.IsTrue(root.Query<Label>(className: OneStoreUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void PlaceholderShowsOnlyWhileTheFieldIsEmpty()
        {
            var field = new TextField();
            var hint = OneStoreUI.AddPlaceholder(field, "Paste the license key");

            Assert.AreEqual(DisplayStyle.Flex, hint.style.display.value);
            Host(field);
            field.value = "MIIB";
            Assert.AreEqual(DisplayStyle.None, hint.style.display.value, "hidden once a key is entered");
            field.value = string.Empty;
            Assert.AreEqual(DisplayStyle.Flex, hint.style.display.value);
        }

        [Test]
        public void LicenseKeySectionTellsHowToGetTheKey()
        {
            var root = new VisualElement();
            var provider = OneStoreSettingsProvider.Create();
            provider.OnActivate(string.Empty, root);
            try
            {
                var numbers = root.Query<Label>(className: "os-steps__number").ToList().Select(l => l.text).ToList();
                CollectionAssert.AreEqual(new[] { "1.", "2.", "3." }, numbers);
                var button = root.Query<Button>().ToList().First(b => b.text == "Obfuscate License Key");
                Assert.IsTrue(button.parent.ClassListContains("os-action--wide"), "the key button spans the width");
            }
            finally
            {
                provider.OnDeactivate();
            }
        }

        [Test]
        public void TextIsShownAsWritten()
        {
            var line = OneStoreUI.CreateStateLine(OneStoreUI.State.None, "Use OneStoreProducts.<ID> in code.");
            Assert.IsFalse(line.Q<Label>().enableRichText, "angle brackets in descriptions must not be read as rich text tags");
        }
    }
}
