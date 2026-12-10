using System;
using System.Collections.Generic;
using System.Linq;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// One product in the Product Catalog window: its ID and type, and the Descriptions, Payouts and Store Overrides
    /// groups, like a product of Unity IAP's IAP Catalog window.
    /// </summary>
    /// <remarks>
    /// Reads the product from the catalog when built and writes every change through
    /// <see cref="ProductCatalogView.Edit"/>. Not thread-safe; UI Toolkit runs only on the main thread.
    /// </remarks>
    sealed class ProductBoxView : VisualElement
    {
        readonly ProductCatalogView _view;
        readonly VisualElement _body;
        readonly Label _arrow;
        readonly Label _id;
        readonly VisualElement _tags;
        readonly VisualElement _problems;
        readonly Foldout _payouts;
        readonly Toggle _monthly;
        readonly List<OneSdkUI.Setting> _settings = new List<OneSdkUI.Setting>();

        internal ProductBoxView(ProductCatalogView view, int index)
        {
            _view = view;
            Index = index;
            AddToClassList("os-catalog__box");

            // A shaded head naming the product by its ID: the arrow and ID open and close the box; the remove button sits
            // at the right end, outside that area.
            var head = new VisualElement();
            head.AddToClassList("os-catalog__head");
            var opener = new VisualElement();
            opener.AddToClassList("os-catalog__opener");
            _arrow = new Label { enableRichText = false };
            _arrow.AddToClassList("os-catalog__arrow");
            opener.Add(_arrow);
            _id = new Label { enableRichText = false };
            _id.AddToClassList("os-catalog__head-value");
            opener.Add(_id);
            _tags = new VisualElement();
            _tags.AddToClassList("os-catalog__tags");
            opener.Add(_tags);
            opener.AddManipulator(new Clickable(() => SetOpen(!IsOpen)));
            head.Add(opener);
            var remove = new Button(RemoveProduct) { text = "×", tooltip = "Remove this product" };
            remove.AddToClassList("os-catalog__remove");
            head.Add(remove);
            Add(head);

            _body = new VisualElement();
            _body.AddToClassList("os-catalog__body");
            Add(_body);

            _problems = new VisualElement();
            _problems.AddToClassList("os-catalog__problems");
            _body.Add(_problems);

            var id = Text(Product.id, value => Product.id = value, "Edit Product ID");
            _body.Add(Setting("Product ID", id,
                () => "The ID game code uses. Both stores use it unless a store override below says otherwise."));

            var kind = new EnumField(Product.kind);
            kind.RegisterValueChangedCallback(e => _view.Edit("Edit Product Type", () => Product.kind = (ProductKind)e.newValue));
            _body.Add(Setting("Type", kind, () => DescribeKind(Product.kind)));

            _body.Add(CreateDescriptions());
            _payouts = CreatePayouts();
            _body.Add(_payouts);
            _monthly = new Toggle { value = Product.oneStoreMonthly };
            _body.Add(CreateOverrides());
            ShowOpen(view.IsOpen(index));
        }

        /// <summary>
        /// Whether the box shows its body.
        /// </summary>
        internal bool IsOpen => _body.style.display != DisplayStyle.None;

        /// <summary>
        /// Opens or closes the box and remembers it across rebuilds.
        /// </summary>
        internal void SetOpen(bool open)
        {
            _view.SetOpen(Index, open);
            ShowOpen(open);
        }

        void ShowOpen(bool open)
        {
            _body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            _arrow.text = open ? "▼" : "▶";
        }

        /// <summary>
        /// Index of the product in the catalog.
        /// </summary>
        internal int Index { get; }

        /// <summary>
        /// The product ID shown in the head.
        /// </summary>
        internal string HeaderText => _id.text;

        /// <summary>
        /// The tags shown in the head: the type, the overrides and the problem count.
        /// </summary>
        internal IReadOnlyList<string> Tags => _tags.Query<Label>().ToList().Select(l => l.text).ToList();

        /// <summary>
        /// The descriptions now shown in the box, for tests.
        /// </summary>
        internal IEnumerable<string> Descriptions => this.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().Select(l => l.text);

        OneSdkProduct Product => _view.Products[Index];

        string IdOrPlaceholder => string.IsNullOrWhiteSpace(Product.id) ? "the Product ID" : Product.id.Trim();

        /// <summary>
        /// Whether the product's ID or one of its titles contains <paramref name="text"/>, ignoring case.
        /// </summary>
        internal bool Matches(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return true;
            }

            var product = Product;
            var titles = new[] { product.defaultDescription }.Concat(product.translations ?? new List<ProductDescription>())
                .Where(d => d != null).Select(d => d.title);
            return new[] { product.id }.Concat(titles).Any(s => s != null && s.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Updates the header, the descriptions and the problem lines from the product as it is now.
        /// </summary>
        internal void Refresh(IReadOnlyList<ProductChecks.Problem> problems)
        {
            var product = Product;
            _id.text = string.IsNullOrWhiteSpace(product.id) ? "(no ID)" : product.id.Trim();
            _id.EnableInClassList("os-catalog__head-value--empty", string.IsNullOrWhiteSpace(product.id));
            _tags.Clear();
            _tags.Add(OneSdkUI.CreateTag(product.kind.ToString()));
            if (!string.IsNullOrWhiteSpace(product.oneStoreId)) _tags.Add(OneSdkUI.CreateTag("ONE store ID", accent: true));
            if (product.oneStoreMonthly) _tags.Add(OneSdkUI.CreateTag("ONE store Monthly", accent: true));
            if (!string.IsNullOrWhiteSpace(product.googlePlayId)) _tags.Add(OneSdkUI.CreateTag("Google Play ID", accent: true));
            if (!string.IsNullOrWhiteSpace(product.appleAppStoreId)) _tags.Add(OneSdkUI.CreateTag("Apple App Store ID", accent: true));
            if (problems.Count > 0)
            {
                var problemTag = OneSdkUI.CreateTag((problems.Any(p => p.IsError) ? "✖ " : "⚠ ") + $"{problems.Count} problem(s)");
                problemTag.AddToClassList("os-tag--problem");
                _tags.Add(problemTag);
            }

            _payouts.text = $"Payouts ({product.payouts?.Count ?? 0})";
            _monthly.SetEnabled(product.kind == ProductKind.Subscription || product.oneStoreMonthly);

            _problems.Clear();
            foreach (var problem in problems)
            {
                _problems.Add(OneSdkUI.CreateStateLine(problem.IsError ? OneSdkUI.State.Error : OneSdkUI.State.Warning, problem.Message));
            }

            _settings.ForEach(s => s.Refresh());
        }

        /// <summary>
        /// Asks, then removes the product with everything in it.
        /// </summary>
        internal void RemoveProduct() => _view.ConfirmAndRemove("Delete Product?",
            $"Delete {Name} with its descriptions, payouts and store overrides?", () => _view.RemoveProduct(Index));

        string Name => string.IsNullOrWhiteSpace(Product.id) ? "this product" : Product.id.Trim();

        /// <summary>
        /// Adds the first language the product does not have yet; does nothing when it has them all.
        /// </summary>
        internal void AddTranslation()
        {
            var next = ProductLocales.NextUnused(UsedLocales(null));
            if (next != null)
            {
                _view.Edit("Add Translation", () => Product.translations.Add(new ProductDescription { locale = next }), structural: true);
            }
        }

        /// <summary>
        /// Adds an empty Currency payout.
        /// </summary>
        internal void AddPayout() => _view.Edit("Add Payout", () => Product.payouts.Add(new ProductPayout { type = PayoutType.Currency }), structural: true);

        VisualElement CreateDescriptions()
        {
            var group = Group("Descriptions",
                "The name and description the game shows for this product, in each language; read them with Description(locale). " +
                "The default one is used when no language matches.", open: true);

            group.Add(DescriptionBlock(Product.defaultDescription ?? (Product.defaultDescription = new ProductDescription()), null));

            var header = new Label("Translations") { enableRichText = false };
            header.AddToClassList("os-catalog__subheader");
            group.Add(header);
            var translations = Product.translations ?? (Product.translations = new List<ProductDescription>());
            for (var i = 0; i < translations.Count; i++)
            {
                var at = i;
                if (translations[i] != null)
                {
                    var translation = translations[i];
                    group.Add(DescriptionBlock(translation, () => _view.ConfirmAndRemove("Delete Translation?",
                        $"Delete the {ProductLocales.Find(translation.locale).DisplayName} title and description of {Name}?",
                        () => _view.Edit("Remove Translation", () => Product.translations.RemoveAt(at), structural: true))));
                }
            }

            var add = new Button(AddTranslation) { text = "+ Add Translation" };
            add.SetEnabled(ProductLocales.NextUnused(UsedLocales(null)) != null);
            group.Add(OneSdkUI.CreateAction(add, "Adds a language this product does not have yet."));
            return group;
        }

        /// <summary>
        /// One description on three lines, Locale, Title and Description, like a description of Unity IAP's catalog;
        /// a translation also gets a remove button on its Locale line.
        /// </summary>
        VisualElement DescriptionBlock(ProductDescription description, Action remove)
        {
            // A small card like the product box, one step lighter: the locale in its head, the texts in its body.
            var block = new VisualElement();
            block.AddToClassList("os-catalog__description");
            block.AddToClassList("os-catalog__sub");

            var choices = ProductLocales.All.Where(l => !UsedLocales(description).Contains(OneSdkProduct.Normalize(l.Code)))
                .Select(l => l.DisplayName).ToList();
            var current = ProductLocales.Find(description.locale).DisplayName;
            if (!choices.Contains(current))
            {
                choices.Insert(0, current);
            }

            var localeRow = new VisualElement();
            localeRow.AddToClassList("os-catalog__row");
            localeRow.AddToClassList("os-catalog__sub-head");
            var locale = new DropdownField("Locale", choices, current);
            locale.AddToClassList("os-catalog__field");
            locale.RegisterValueChangedCallback(e =>
            {
                var code = ProductLocales.All.FirstOrDefault(l => l.DisplayName == e.newValue).Code ?? description.locale;
                // Rebuilt so the other drop-downs of this product drop the language just taken.
                _view.Edit("Edit Language", () => description.locale = code, structural: true);
            });
            localeRow.Add(locale);
            if (remove != null)
            {
                localeRow.Add(RemoveButton(remove, "Remove this language"));
            }
            else
            {
                var tag = OneSdkUI.CreateTag("Default");
                tag.AddToClassList("os-catalog__sub-tag");
                localeRow.Add(tag);
            }

            block.Add(localeRow);

            var body = new VisualElement();
            body.AddToClassList("os-catalog__sub-body");
            var title = Text(description.title, value => description.title = value, "Edit Title", "Title");
            title.AddToClassList("os-catalog__field");
            body.Add(title);

            var text = Text(description.description, value => description.description = value, "Edit Description", "Description");
            text.AddToClassList("os-catalog__field");
            body.Add(text);
            block.Add(body);
            return block;
        }

        Foldout CreatePayouts()
        {
            var payouts = Product.payouts ?? (Product.payouts = new List<ProductPayout>());
            var group = Group($"Payouts ({payouts.Count})",
                "What the player gets for this product, as your game defines it: currency, items or resources. Your game gives them after a purchase.",
                open: payouts.Count > 0);

            for (var i = 0; i < payouts.Count; i++)
            {
                var payout = payouts[i];
                if (payout == null)
                {
                    continue;
                }

                var at = i;
                // A small card like a description: the payout type and remove in its head, the rest in its body.
                var block = new VisualElement();
                block.AddToClassList("os-catalog__payout");
                block.AddToClassList("os-catalog__sub");

                var typeRow = new VisualElement();
                typeRow.AddToClassList("os-catalog__row");
                typeRow.AddToClassList("os-catalog__sub-head");
                var type = new EnumField("Type", payout.type);
                type.AddToClassList("os-catalog__field");
                type.RegisterValueChangedCallback(e => _view.Edit("Edit Payout", () => payout.type = (PayoutType)e.newValue));
                typeRow.Add(type);
                typeRow.Add(RemoveButton(() => _view.ConfirmAndRemove("Delete Payout?",
                    $"Delete the payout {payout.type} {payout.subtype} × {payout.quantity} of {Name}?",
                    () => _view.Edit("Remove Payout", () => Product.payouts.RemoveAt(at), structural: true)), "Remove this payout"));
                block.Add(typeRow);
                var body = new VisualElement();
                body.AddToClassList("os-catalog__sub-body");
                block.Add(body);

                var subtype = Text(payout.subtype, value => payout.subtype = value, "Edit Payout", "Subtype");
                subtype.maxLength = ProductPayout.MaxSubtypeLength;
                subtype.AddToClassList("os-catalog__field");
                body.Add(subtype);

                var quantity = new DoubleField("Quantity") { value = payout.quantity, isDelayed = true };
                quantity.AddToClassList("os-catalog__field");
                quantity.RegisterValueChangedCallback(e => _view.Edit("Edit Payout", () => payout.quantity = e.newValue));
                body.Add(quantity);

                var data = Text(payout.data, value => payout.data = value, "Edit Payout", "Data");
                data.maxLength = ProductPayout.MaxDataLength;
                data.AddToClassList("os-catalog__field");
                body.Add(data);

                group.Add(block);
            }

            var add = new Button(AddPayout) { text = "+ Add Payout" };
            group.Add(OneSdkUI.CreateAction(add, "Adds one thing the player gets for this product."));
            return group;
        }

        VisualElement CreateOverrides()
        {
            var product = Product;
            var hasOverride = !string.IsNullOrWhiteSpace(product.oneStoreId) || product.oneStoreMonthly || !string.IsNullOrWhiteSpace(product.googlePlayId)
                              || !string.IsNullOrWhiteSpace(product.appleAppStoreId);
            var group = Group("Store Overrides",
                "Values that differ on one store only. Leave them empty for most products.", open: hasOverride);

            var fields = new VisualElement();
            fields.AddToClassList("os-catalog__overrides");
            group.Add(fields);

            var oneStoreId = Text(product.oneStoreId, value => Product.oneStoreId = value, "Edit ONE store Product ID");
            fields.Add(Setting("ONE store Product ID", oneStoreId, () => string.IsNullOrWhiteSpace(Product.oneStoreId)
                ? $"Empty: ONE store uses {IdOrPlaceholder}. Enter an ID only when ONE Console registered the product under another one."
                : $"ONE store uses this ID instead of {IdOrPlaceholder}."));

            _monthly.RegisterValueChangedCallback(e =>
            {
                if (e.target == _monthly)
                {
                    _view.Edit("Edit Monthly", () => Product.oneStoreMonthly = e.newValue);
                }
            });
            fields.Add(Setting("Monthly", _monthly, DescribeMonthly));

            var googlePlayId = Text(product.googlePlayId, value => Product.googlePlayId = value, "Edit Google Play Product ID");
            fields.Add(Setting("Google Play Product ID", googlePlayId, () => string.IsNullOrWhiteSpace(Product.googlePlayId)
                ? $"Empty: Google Play uses {IdOrPlaceholder}. Enter an ID only when Play Console registered the product under another one."
                : $"Google Play uses this ID instead of {IdOrPlaceholder}."));

            var appleAppStoreId = Text(product.appleAppStoreId, value => Product.appleAppStoreId = value, "Edit Apple App Store Product ID");
            fields.Add(Setting("Apple App Store Product ID", appleAppStoreId, () => string.IsNullOrWhiteSpace(Product.appleAppStoreId)
                ? $"Empty: the Apple App Store uses {IdOrPlaceholder}. Enter an ID only when App Store Connect registered the product under another one."
                : $"The Apple App Store uses this ID instead of {IdOrPlaceholder}."));
            return group;
        }

        string DescribeMonthly()
        {
            var product = Product;
            if (product.kind != ProductKind.Subscription)
            {
                return product.oneStoreMonthly
                    ? "Monthly needs a Subscription product. Change the type, or clear Monthly."
                    : "Only Subscription products can be monthly.";
            }

            return product.oneStoreMonthly
                ? "On: ONE store sells it as its legacy monthly product, so a ONE store build queries and buys it as one. A Google Play build treats it as a subscription, and an iOS build leaves it out."
                : "Off: a normal subscription on ONE store too. Turn it on only for a monthly product registered before ONE store stopped taking new ones.";
        }

        static string DescribeKind(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Consumable:
                    return "Consumable: bought again and again, such as coins. Confirm the purchase with Consume.";
                case ProductKind.NonConsumable:
                    return "Non-consumable: owned for good, such as removing ads. Confirm the purchase with Acknowledge.";
                default:
                    return "Subscription: renews until the user cancels. Confirm the purchase with Acknowledge.";
            }
        }

        HashSet<string> UsedLocales(ProductDescription except)
        {
            var product = Product;
            return new HashSet<string>(new[] { product.defaultDescription }.Concat(product.translations ?? new List<ProductDescription>())
                .Where(d => d != null && d != except).Select(d => OneSdkProduct.Normalize(d.locale)));
        }

        Foldout Group(string title, string description, bool open)
        {
            var group = new Foldout { text = title, value = open };
            group.AddToClassList("os-catalog__group");
            var label = new Label(description) { enableRichText = false };
            label.AddToClassList(OneSdkUI.DescriptionClass);
            label.AddToClassList("os-catalog__group-description");
            group.Add(label);
            // Change events of the fields inside must not reach the box's foldout.
            group.RegisterValueChangedCallback(e => e.StopPropagation());
            return group;
        }

        OneSdkUI.Setting Setting(string label, VisualElement control, Func<string> describe)
        {
            var setting = OneSdkUI.CreateSetting(label, control, describe);
            _settings.Add(setting);
            return setting;
        }

        TextField Text(string value, Action<string> set, string undoName, string label = null)
        {
            // Delayed: one Undo step per edit (Enter or focus out), not per keystroke.
            var field = new TextField(label) { value = value ?? string.Empty, isDelayed = true };
            field.RegisterValueChangedCallback(e => _view.Edit(undoName, () => set(e.newValue ?? string.Empty)));
            return field;
        }

        static Button RemoveButton(Action remove, string tooltip)
        {
            var button = new Button(remove) { text = "×", tooltip = tooltip };
            button.AddToClassList("os-catalog__row-remove");
            return button;
        }
    }
}
