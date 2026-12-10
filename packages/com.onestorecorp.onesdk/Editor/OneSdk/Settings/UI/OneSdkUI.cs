using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// UI Toolkit parts shared by the ONE store settings pages, so every page has the same layout, spacing and colours,
    /// and every setting, section and button carries a description that stays on screen.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The look is in OneSdkSettings.uss next to this file; class names start with <c>os-</c>. Colours are neutral
    /// semi-transparent greys plus fixed status colours, so one style sheet reads in both the light and the dark theme.
    /// </para>
    /// <para>
    /// Descriptions are required arguments: a part cannot be made without one. Not thread-safe; UI Toolkit runs only on
    /// the Unity main thread.
    /// </para>
    /// </remarks>
    public static class OneSdkUI
    {
        /// <summary>
        /// GUID of OneSdkSettings.uss. Loading by GUID keeps working wherever the package keeps this folder.
        /// </summary>
        const string StyleSheetGuid = "a1751250814b4091bc4bfb56ea90ff23";

        /// <summary>
        /// Page width in pixels below which a setting's label moves above its control.
        /// </summary>
        public const float NarrowWidth = 520f;

        /// <summary>
        /// Class added to the page while it is narrower than <see cref="NarrowWidth"/>.
        /// </summary>
        public const string NarrowClass = "os-narrow";

        /// <summary>
        /// Class of every description label, so tests and tools can find them all.
        /// </summary>
        public const string DescriptionClass = "os-description";

        /// <summary>
        /// The kind of a status line, which decides its icon.
        /// </summary>
        public enum State
        {
            /// <summary>
            /// No icon; a plain note such as "waiting for scripts to compile".
            /// </summary>
            None,
            /// <summary>
            /// Green check: the thing is set up.
            /// </summary>
            Ok,
            /// <summary>
            /// Yellow warning: works, but needs a look.
            /// </summary>
            Warning,
            /// <summary>
            /// Red error: Android builds fail until it is fixed.
            /// </summary>
            Error,
        }

        static StyleSheet _styleSheet;

        /// <summary>
        /// The shared style sheet, or null when the asset cannot be found (the parts still work, unstyled).
        /// </summary>
        internal static StyleSheet StyleSheet
        {
            get
            {
                if (_styleSheet == null)
                {
                    _styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(StyleSheetGuid));
                }

                return _styleSheet;
            }
        }

        /// <summary>
        /// The outer frame of a settings page: scroll view, margins, title and page description. Add the sections to
        /// the returned element.
        /// </summary>
        /// <param name="title">page title, as in the Project Settings tree</param>
        /// <param name="description">what the page is for, one or two sentences</param>
        /// <returns>
        /// The page; children added to it go into its scroll view.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="title"/> or <paramref name="description"/> is empty.</exception>
        public static Page CreatePage(string title, string description) => new Page(title, description);

        /// <summary>
        /// A titled block of the page: separator line, title, optional link at the right end, and a description.
        /// </summary>
        /// <param name="title">section title</param>
        /// <param name="description">what the section is for and who needs to change it</param>
        /// <param name="link">optional element shown at the right end of the title line, usually <see cref="ExternalLink(string, string)"/></param>
        /// <returns>
        /// The section; children added to it go below the description.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="title"/> or <paramref name="description"/> is empty.</exception>
        public static Section CreateSection(string title, string description, VisualElement link = null)
            => new Section(title, description, link);

        /// <summary>
        /// One setting in two columns: the label on the left; the control and, below it, a description that stays on
        /// screen on the right.
        /// </summary>
        /// <param name="label">setting name</param>
        /// <param name="control">the control without its own label, e.g. a Toggle bound with bindingPath</param>
        /// <param name="describe">returns the description for the control's current value; called again whenever the
        /// control's value changes and on <see cref="Setting.Refresh"/></param>
        /// <returns>
        /// The setting row.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="label"/> is empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="control"/> or <paramref name="describe"/> is null.</exception>
        public static Setting CreateSetting(string label, VisualElement control, Func<string> describe)
            => new Setting(label, control, describe);

        /// <summary>
        /// A line with a status icon and text, such as "OneStoreTangle.cs is generated and compiled."
        /// </summary>
        /// <param name="state">icon of the line</param>
        /// <param name="text">what is the case and, when something is wrong, what to do</param>
        /// <returns>
        /// The line; change it later with <see cref="StateLine.Set"/>.
        /// </returns>
        public static StateLine CreateStateLine(State state, string text) => new StateLine(state, text);

        /// <summary>
        /// A right-aligned button with a description to its left saying what pressing it creates or changes.
        /// </summary>
        /// <param name="button">the button</param>
        /// <param name="description">what the button does</param>
        /// <returns>
        /// The row.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="button"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="description"/> is empty.</exception>
        public static VisualElement CreateAction(Button button, string description)
        {
            if (button == null)
            {
                throw new ArgumentNullException(nameof(button));
            }

            var row = new VisualElement();
            row.AddToClassList("os-action");
            row.Add(CreateDescription(description, "os-action__description"));
            button.AddToClassList("os-action__button");
            row.Add(button);
            return row;
        }

        /// <summary>
        /// A button across the whole width with its description above it, like Unity IAP's Open Catalog block: for the
        /// one main action of a section.
        /// </summary>
        /// <param name="button">the button</param>
        /// <param name="description">what the button does</param>
        /// <returns>
        /// The block.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="button"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="description"/> is empty.</exception>
        public static VisualElement CreateWideAction(Button button, string description)
        {
            if (button == null)
            {
                throw new ArgumentNullException(nameof(button));
            }

            var block = new VisualElement();
            block.AddToClassList("os-action");
            block.AddToClassList("os-action--wide");
            block.Add(CreateDescription(description, "os-action__description"));
            button.AddToClassList("os-action__button");
            block.Add(button);
            return block;
        }

        /// <summary>
        /// The column descriptions of a table, shown above it so that they stay on screen.
        /// </summary>
        /// <param name="columns">column name and description pairs, in column order</param>
        /// <returns>
        /// The legend.
        /// </returns>
        /// <exception cref="ArgumentException">A column has an empty name or description.</exception>
        public static VisualElement CreateColumnLegend(params (string name, string description)[] columns)
        {
            var legend = new VisualElement();
            legend.AddToClassList("os-legend");
            foreach (var (name, description) in columns ?? Array.Empty<(string, string)>())
            {
                var row = new VisualElement();
                row.AddToClassList("os-legend__row");
                row.Add(CreateLabel(Require(name, "column name"), "os-legend__name"));
                row.Add(CreateDescription(description, "os-legend__description"));
                legend.Add(row);
            }

            return legend;
        }

        /// <summary>
        /// The Status card: the findings of the pre-build checks, errors first, or a line saying there is no problem.
        /// </summary>
        /// <param name="description">what the checks are and when they run</param>
        /// <param name="noProblemText">the line shown when there are no findings</param>
        /// <returns>
        /// The card; show new findings with <see cref="StatusCard.Set"/>.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="description"/> or <paramref name="noProblemText"/> is empty.</exception>
        public static StatusCard CreateStatusCard(string description, string noProblemText) => new StatusCard(description, noProblemText);

        /// <summary>
        /// A rounded badge summing up findings: <c>Ready</c>, <c>2 warnings</c>, <c>1 issue</c> or <c>1 issue · 2 warnings</c>.
        /// </summary>
        /// <returns>
        /// The badge; update it with <see cref="StatusBadge.Set"/>.
        /// </returns>
        public static StatusBadge CreateStatusBadge() => new StatusBadge();

        /// <summary>
        /// A text link with an arrow that opens <paramref name="url"/> in the browser.
        /// </summary>
        /// <param name="text">link text</param>
        /// <param name="url">address to open</param>
        /// <returns>
        /// The link.
        /// </returns>
        public static VisualElement ExternalLink(string text, string url) => ExternalLink(text, () => Application.OpenURL(url));

        /// <summary>
        /// A text link with an arrow that runs <paramref name="onClick"/>, e.g. to open another editor window.
        /// </summary>
        /// <param name="text">link text</param>
        /// <param name="onClick">what the link does</param>
        /// <returns>
        /// The link.
        /// </returns>
        public static VisualElement ExternalLink(string text, Action onClick)
        {
            var link = CreateLabel(Require(text, "link text") + " ↗", "os-link");
            link.AddManipulator(new Clickable(onClick));
            return link;
        }

        /// <summary>
        /// Shows <paramref name="hint"/> in dim text inside an empty text field, such as "Paste the license key". The hint
        /// hides while the field has focus or a value. Works in Unity 2022.3, which has no placeholder of its own.
        /// </summary>
        /// <param name="field">the text field</param>
        /// <param name="hint">what to enter</param>
        /// <returns>
        /// The hint label, for tests.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="hint"/> is empty.</exception>
        public static Label AddPlaceholder(TextField field, string hint)
        {
            var label = CreateLabel(Require(hint, "placeholder"), "os-placeholder");
            label.pickingMode = PickingMode.Ignore;
            var input = field.Q(className: TextField.inputUssClassName) ?? field;
            input.Add(label);
            var focused = false;
            void Update() => label.style.display = !focused && string.IsNullOrEmpty(field.value) ? DisplayStyle.Flex : DisplayStyle.None;
            field.RegisterCallback<FocusInEvent>(_ => { focused = true; Update(); });
            field.RegisterCallback<FocusOutEvent>(_ => { focused = false; Update(); });
            field.RegisterValueChangedCallback(_ => Update());
            Update();
            return label;
        }

        /// <summary>
        /// Numbered steps under a short lead-in, such as how to get a key; a step may end with a link.
        /// </summary>
        /// <param name="intro">what the steps achieve, e.g. Get your license key:</param>
        /// <param name="steps">each step's text and, when it opens a page, the link text and address (null for none)</param>
        /// <returns>
        /// The steps.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="intro"/> or a step text is empty.</exception>
        public static VisualElement CreateSteps(string intro, params (string text, string linkText, string url)[] steps)
        {
            var block = new VisualElement();
            block.AddToClassList("os-steps");
            block.Add(CreateLabel(Require(intro, "steps intro"), "os-steps__intro"));
            var number = 1;
            foreach (var (text, linkText, url) in steps ?? Array.Empty<(string, string, string)>())
            {
                var row = new VisualElement();
                row.AddToClassList("os-steps__row");
                row.Add(CreateLabel(number++ + ".", "os-steps__number"));
                row.Add(CreateLabel(Require(text, "step"), "os-steps__text"));
                if (!string.IsNullOrEmpty(linkText) && !string.IsNullOrEmpty(url))
                {
                    row.Add(ExternalLink(linkText, url));
                }

                block.Add(row);
            }

            return block;
        }

        /// <summary>
        /// A small rounded label for a section's title line, such as "Building for this store".
        /// </summary>
        /// <param name="text">the label</param>
        /// <param name="accent">whether it stands out, for the current choice</param>
        /// <returns>
        /// The tag; change it with <c>text</c> and <c>EnableInClassList("os-tag--accent", …)</c>.
        /// </returns>
        public static Label CreateTag(string text, bool accent = false)
        {
            var tag = CreateLabel(Require(text, "tag"), "os-tag");
            tag.EnableInClassList("os-tag--accent", accent);
            return tag;
        }

        /// <summary>
        /// Options side by side as buttons of the same size, the chosen one highlighted, so every option is seen without
        /// opening a menu. Put it in a <see cref="CreateSetting"/> for its description.
        /// </summary>
        /// <param name="names">the options, left to right</param>
        /// <param name="selected">index of the chosen option</param>
        /// <param name="picked">called with the index when the user picks another option</param>
        /// <returns>
        /// The row; change the highlight with <see cref="Choice.Select"/>.
        /// </returns>
        public static Choice CreateChoice(IReadOnlyList<string> names, int selected, Action<int> picked) => new Choice(names, selected, picked);

        /// <summary>
        /// The text of a badge for the given counts.
        /// </summary>
        internal static string BadgeText(int errors, int warnings)
        {
            if (errors == 0 && warnings == 0)
            {
                return "Ready";
            }

            var parts = new List<string>();
            if (errors > 0)
            {
                parts.Add(errors == 1 ? "1 issue" : errors + " issues");
            }

            if (warnings > 0)
            {
                parts.Add(warnings == 1 ? "1 warning" : warnings + " warnings");
            }

            return string.Join(" · ", parts);
        }

        static Label CreateLabel(string text, string className)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(className);
            return label;
        }

        static Label CreateDescription(string text, string className)
        {
            var label = CreateLabel(Require(text, "description"), className);
            label.AddToClassList(DescriptionClass);
            return label;
        }

        static string Require(string text, string what)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException($"A {what} is required.");
            }

            return text;
        }

        static void AttachStyleSheet(VisualElement element)
        {
            var sheet = StyleSheet;
            if (sheet != null && !element.styleSheets.Contains(sheet))
            {
                element.styleSheets.Add(sheet);
            }
        }

        static Texture IconFor(State state)
        {
            switch (state)
            {
                case State.Ok:
                    return EditorGUIUtility.IconContent("GreenCheckmark").image;
                case State.Warning:
                    return EditorGUIUtility.IconContent("console.warnicon.sml").image;
                case State.Error:
                    return EditorGUIUtility.IconContent("console.erroricon.sml").image;
                default:
                    return null;
            }
        }

        /// <summary>
        /// A settings page made by <see cref="CreatePage"/>.
        /// </summary>
        public sealed class Page : VisualElement
        {
            readonly ScrollView _scroll;

            /// <summary>
            /// The scroll view's content; <c>Add</c> puts children here.
            /// </summary>
            public override VisualElement contentContainer => _scroll.contentContainer;

            internal Page(string title, string description)
            {
                AddToClassList("os-root");
                AttachStyleSheet(this);
                style.flexGrow = 1;

                _scroll = new ScrollView(ScrollViewMode.Vertical);
                _scroll.AddToClassList("os-page");
                _scroll.contentContainer.AddToClassList("os-page__content");
                hierarchy.Add(_scroll);

                var header = new VisualElement();
                header.AddToClassList("os-page__header");
                header.Add(CreateLabel(Require(title, "page title"), "os-page__title"));
                Header = new VisualElement();
                Header.AddToClassList("os-page__header-end");
                header.Add(Header);
                Add(header);
                Add(CreateDescription(description, "os-page__description"));

                RegisterCallback<GeometryChangedEvent>(e => EnableInClassList(NarrowClass, e.newRect.width < NarrowWidth));
            }

            /// <summary>
            /// The right end of the title line, e.g. for a <see cref="StatusBadge"/>.
            /// </summary>
            public VisualElement Header { get; }

            /// <summary>
            /// Whether the page is narrower than <see cref="NarrowWidth"/> and stacks labels above controls.
            /// </summary>
            public bool IsNarrow => ClassListContains(NarrowClass);
        }

        /// <summary>
        /// A page section made by <see cref="CreateSection"/>.
        /// </summary>
        public sealed class Section : VisualElement
        {
            readonly VisualElement _content;

            /// <summary>
            /// The part below the description; <c>Add</c> puts children here.
            /// </summary>
            public override VisualElement contentContainer => _content;

            internal Section(string title, string description, VisualElement link)
            {
                AddToClassList("os-section");

                var header = new VisualElement();
                header.AddToClassList("os-section__header");
                header.Add(CreateLabel(Require(title, "section title"), "os-section__title"));
                if (link != null)
                {
                    header.Add(link);
                }

                hierarchy.Add(header);
                hierarchy.Add(CreateDescription(description, "os-section__description"));

                _content = new VisualElement();
                _content.AddToClassList("os-section__content");
                hierarchy.Add(_content);
            }
        }

        /// <summary>
        /// A setting row made by <see cref="CreateSetting"/>.
        /// </summary>
        public sealed class Setting : VisualElement
        {
            readonly Func<string> _describe;
            readonly Label _description;

            internal Setting(string label, VisualElement control, Func<string> describe)
            {
                if (control == null)
                {
                    throw new ArgumentNullException(nameof(control));
                }

                _describe = describe ?? throw new ArgumentNullException(nameof(describe));
                AddToClassList("os-setting");
                Add(CreateLabel(Require(label, "setting label"), "os-setting__label"));

                var body = new VisualElement();
                body.AddToClassList("os-setting__body");
                control.AddToClassList("os-setting__control");
                body.Add(control);
                _description = CreateLabel(" ", "os-setting__description");
                _description.AddToClassList(DescriptionClass);
                body.Add(_description);
                Add(body);

                Control = control;
                Refresh();

                // Change events bubble up from the control; describe() reads the new value.
                RegisterCallback<ChangeEvent<bool>>(_ => Refresh());
                RegisterCallback<ChangeEvent<int>>(_ => Refresh());
                RegisterCallback<ChangeEvent<string>>(_ => Refresh());
                RegisterCallback<ChangeEvent<Enum>>(_ => Refresh());
            }

            /// <summary>
            /// The control passed in.
            /// </summary>
            public VisualElement Control { get; }

            /// <summary>
            /// The description now shown.
            /// </summary>
            public string Description => _description.text;

            /// <summary>
            /// Asks for the description again, e.g. after the value was changed by Undo or by code.
            /// </summary>
            /// <exception cref="InvalidOperationException">The describe function returned an empty text.</exception>
            public void Refresh()
            {
                var text = _describe();
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new InvalidOperationException("A setting description is required for every value.");
                }

                _description.text = text;
            }
        }

        /// <summary>
        /// A status line made by <see cref="CreateStateLine"/>.
        /// </summary>
        public sealed class StateLine : VisualElement
        {
            readonly Image _icon;
            readonly Label _text;

            internal StateLine(State state, string text)
            {
                AddToClassList("os-state");
                _icon = new Image();
                _icon.AddToClassList("os-state__icon");
                Add(_icon);
                _text = CreateLabel(" ", "os-state__text");
                Add(_text);
                Set(state, text);
            }

            /// <summary>
            /// The icon now shown.
            /// </summary>
            public State State { get; private set; }

            /// <summary>
            /// The text now shown.
            /// </summary>
            public string Text => _text.text;

            /// <summary>
            /// Changes the icon and the text.
            /// </summary>
            /// <exception cref="ArgumentException"><paramref name="text"/> is empty.</exception>
            public void Set(State state, string text)
            {
                State = state;
                _text.text = Require(text, "status text");
                _icon.image = IconFor(state);
                _icon.style.display = state == State.None ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        /// <summary>
        /// The Status card made by <see cref="CreateStatusCard"/>.
        /// </summary>
        public sealed class StatusCard : VisualElement
        {
            readonly string _noProblemText;
            readonly VisualElement _lines;

            internal StatusCard(string description, string noProblemText)
            {
                _noProblemText = Require(noProblemText, "no-problem text");
                AddToClassList("os-card");
                Add(CreateLabel("Status", "os-card__title"));
                Add(CreateDescription(description, "os-card__description"));
                _lines = new VisualElement();
                _lines.AddToClassList("os-card__lines");
                Add(_lines);
                Set(null);
            }

            /// <summary>
            /// The lines now shown, top to bottom.
            /// </summary>
            public IEnumerable<StateLine> Lines => _lines.Children().OfType<StateLine>();

            /// <summary>
            /// Shows <paramref name="findings"/>, errors first, or the no-problem line when there are none.
            /// </summary>
            /// <param name="findings">findings to show; null means none</param>
            public void Set(IEnumerable<BuildValidator.Finding> findings)
            {
                _lines.Clear();
                var ordered = (findings ?? Enumerable.Empty<BuildValidator.Finding>()).OrderBy(f => f.IsError ? 0 : 1).ToList();
                if (ordered.Count == 0)
                {
                    _lines.Add(new StateLine(State.Ok, _noProblemText));
                    return;
                }

                foreach (var finding in ordered)
                {
                    _lines.Add(new StateLine(finding.IsError ? State.Error : State.Warning, finding.Message));
                }
            }
        }

        /// <summary>
        /// The option buttons made by <see cref="CreateChoice"/>.
        /// </summary>
        public sealed class Choice : VisualElement
        {
            readonly List<Button> _buttons = new List<Button>();

            internal Choice(IReadOnlyList<string> names, int selected, Action<int> picked)
            {
                AddToClassList("os-choice");
                for (var i = 0; i < names.Count; i++)
                {
                    var index = i;
                    var button = new Button(() => Pick(index)) { text = Require(names[i], "option") };
                    button.AddToClassList("os-choice__item");
                    _buttons.Add(button);
                    Add(button);
                }

                _picked = picked;
                Select(selected);
            }

            readonly Action<int> _picked;

            /// <summary>
            /// What a click on option <paramref name="index"/> does: highlights it and calls back, unless it is already
            /// chosen.
            /// </summary>
            internal void Pick(int index)
            {
                if (index != Selected)
                {
                    Select(index);
                    _picked?.Invoke(index);
                }
            }

            /// <summary>
            /// Index of the highlighted option.
            /// </summary>
            public int Selected { get; private set; }

            /// <summary>
            /// The option buttons, left to right.
            /// </summary>
            public IReadOnlyList<Button> Buttons => _buttons;

            /// <summary>
            /// Highlights option <paramref name="index"/> without calling back.
            /// </summary>
            public void Select(int index)
            {
                Selected = index;
                for (var i = 0; i < _buttons.Count; i++)
                {
                    _buttons[i].EnableInClassList("os-choice__item--on", i == index);
                }
            }
        }

        /// <summary>
        /// The badge made by <see cref="CreateStatusBadge"/>.
        /// </summary>
        public sealed class StatusBadge : Label
        {
            internal StatusBadge()
            {
                enableRichText = false;
                AddToClassList("os-badge");
                Set(null);
            }

            /// <summary>
            /// Counts <paramref name="findings"/> and shows the result in the colour of the worst one.
            /// </summary>
            /// <param name="findings">findings to count; null means none</param>
            public void Set(IEnumerable<BuildValidator.Finding> findings)
            {
                var list = (findings ?? Enumerable.Empty<BuildValidator.Finding>()).ToList();
                var errors = list.Count(f => f.IsError);
                var warnings = list.Count - errors;
                text = BadgeText(errors, warnings);
                EnableInClassList("os-badge--error", errors > 0);
                EnableInClassList("os-badge--warning", errors == 0 && warnings > 0);
                EnableInClassList("os-badge--ok", errors == 0 && warnings == 0);
            }
        }
    }
}
