using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UIElements;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Editor
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>
    /// The ONE store Overrides section of the In-App Purchasing page: one row per catalog product that has a ONE store
    /// value of its own, a different product ID or the Monthly mark.
    /// </summary>
    /// <remarks>
    /// Like Store ID Overrides in Unity's IAP Catalog window, which lists only Apple, Google and Mac. A product ID is
    /// written to the catalog file as the item's OneStore store ID; Monthly to the settings' monthly list
    /// (<see cref="CatalogOverrides"/>). Every change reads the catalog file again first, so edits made in the IAP Catalog
    /// window in the meantime are kept. Not thread-safe; UI Toolkit runs only on the Unity main thread.
    /// </remarks>
    sealed class OverridesView
    {
        const string UndoName = "ONE store Overrides";

        readonly OneStorePurchasingSettings _settings;
        readonly HashSet<string> _added = new HashSet<string>();
        ProductCatalog _catalog;
        VisualElement _rows;
        OneStoreUI.StateLine _empty;
        OneStoreUI.StateLine _catalogState;
        Button _add;

        internal OverridesView(OneStorePurchasingSettings settings)
        {
            _settings = settings;
        }

        /// <summary>
        /// Rows now shown, for tests.
        /// </summary>
        internal IEnumerable<VisualElement> Rows => _rows.Children();

        /// <summary>
        /// Builds the section.
        /// </summary>
        internal VisualElement Create()
        {
            var section = OneStoreUI.CreateSection("ONE store Overrides",
                "Only for products that are different on ONE store; most products need no entry. Each entry shows the product's ID and " +
                "title from the IAP Catalog, where the products themselves are edited.",
                OneStoreUI.ExternalLink("IAP Catalog", UnityEditor.Purchasing.ProductCatalogEditor.ShowWindow));

            _rows = new VisualElement();
            section.Add(_rows);

            _empty = OneStoreUI.CreateStateLine(OneStoreUI.State.None,
                "No overrides. Every product uses its Catalog ID on ONE store.");
            section.Add(_empty);
            _catalogState = OneStoreUI.CreateStateLine(OneStoreUI.State.None, "Reading the IAP Catalog...");
            section.Add(_catalogState);

            _add = new Button(ShowProductPicker) { text = "+ Add Override" };
            section.Add(OneStoreUI.CreateAction(_add,
                "Pick a product from the IAP Catalog. Entries follow the IAP Catalog order, so the new one may appear above the others; " +
                "the page scrolls to it and puts the cursor in its ONE store Product ID."));

            section.RegisterCallback<AttachToPanelEvent>(_ => EditorApplication.projectChanged += Reload);
            section.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.projectChanged -= Reload);
            Reload();
            return section;
        }

        /// <summary>
        /// Reads the catalog file again and redraws the rows.
        /// </summary>
        internal void Reload()
        {
            _catalog = CatalogSync.ReadUnityCatalog(out var error);
            _rows.Clear();

            if (_catalog == null)
            {
                _catalogState.Set(OneStoreUI.State.Error,
                    $"{ProductCatalog.kCatalogPath} cannot be read ({error}). Fix the file first.");
                Show(_catalogState, true);
                Show(_empty, false);
                Show(_rows, false);
                _add.SetEnabled(false);
                return;
            }

            var rows = CatalogOverrides.BuildRows(_catalog, _settings.MonthlyProductIds, _added);
            var hasProducts = _catalog.allValidProducts.Count > 0;
            _catalogState.Set(OneStoreUI.State.None, "The IAP Catalog has no products yet. Add them there first.");
            Show(_catalogState, !hasProducts);
            Show(_empty, rows.Count == 0);
            Show(_rows, rows.Count > 0);
            _add.SetEnabled(hasProducts && Candidates(rows).Any());

            for (var i = 0; i < rows.Count; i++)
            {
                _rows.Add(CreateRow(rows[i]));
            }
        }

        /// <summary>
        /// One product's overrides, one field per line like a product of Unity's IAP Catalog window, so a long catalog ID,
        /// title or ONE store ID wraps or uses the whole width instead of being cut off.
        /// </summary>
        /// <summary>
        /// The box of one entry as it would be drawn for <paramref name="catalog"/>, for tests.
        /// </summary>
        internal VisualElement CreateEntry(OverrideRow row, ProductCatalog catalog)
        {
            _catalog = catalog;
            return CreateRow(row);
        }

        VisualElement CreateRow(OverrideRow row)
        {
            // A box per product, like Unity's IAP Catalog window: a shaded head naming the product by its catalog ID, and a
            // body with its title and the values that can be changed here.
            var block = new VisualElement();
            block.AddToClassList("os-override");
            block.name = row.CatalogId;

            var remove = new Button(() => Apply(monthly => CatalogOverrides.RemoveRow(_catalog, row.CatalogId, row.InCatalog, monthly), removed: row.CatalogId))
            {
                text = "−",
                tooltip = "Remove this product's overrides: its ONE store Product ID and the Monthly mark.",
            };
            remove.AddToClassList("os-override__remove");
            var head = new VisualElement();
            head.AddToClassList("os-override__head");
            head.Add(InfoRow("Catalog ID", row.CatalogId, remove));
            block.Add(head);

            var body = new VisualElement();
            body.AddToClassList("os-override__body");
            body.Add(InfoRow("Title", row.InCatalog ? (string.IsNullOrEmpty(row.Title) ? "(no title)" : row.Title) : "Not in the IAP Catalog"));

            var problem = CatalogOverrides.RowProblem(row, _catalog);
            if (problem != null)
            {
                var state = OneStoreUI.CreateStateLine(row.InCatalog ? OneStoreUI.State.Error : OneStoreUI.State.Warning, problem);
                state.AddToClassList("os-override__problem");
                body.Add(state);
            }

            if (row.InCatalog)
            {
                var field = CreateIdField(row);
                body.Add(OneStoreUI.CreateSetting("ONE store Product ID", field, () => string.IsNullOrWhiteSpace(field.value)
                    ? $"Empty: ONE store uses {row.CatalogId}. Fill in only if ONE Console registered the product under another ID."
                    : $"ONE store uses this ID instead of {row.CatalogId}."));
            }

            body.Add(CreateMonthly(row));
            block.Add(body);
            return block;
        }

        /// <summary>
        /// A read-only line of an entry: the label on the left, the value on the right, wrapping when long.
        /// </summary>
        static VisualElement InfoRow(string label, string value, VisualElement end = null)
        {
            var row = new VisualElement();
            row.AddToClassList("os-setting");
            row.AddToClassList("os-override__info");
            var name = new Label(label) { enableRichText = false };
            name.AddToClassList("os-setting__label");
            row.Add(name);
            var text = new Label(value) { enableRichText = false };
            text.AddToClassList("os-override__value");
            row.Add(text);
            if (end != null)
            {
                row.Add(end);
            }

            return row;
        }

        TextField CreateIdField(OverrideRow row)
        {
            // Delayed: the catalog file is written when the field is confirmed (Enter or focus out), not per keystroke.
            var field = new TextField { value = row.OneStoreId ?? string.Empty, isDelayed = true };
            OneStoreUI.AddPlaceholder(field, row.CatalogId);
            field.RegisterValueChangedCallback(e => Apply(monthly =>
            {
                var item = CatalogOverrides.Find(_catalog, row.CatalogId);
                if (item != null)
                {
                    CatalogOverrides.SetOneStoreId(item, e.newValue, monthly);
                }
            }));
            return field;
        }

        VisualElement CreateMonthly(OverrideRow row)
        {
            // Off and not a Subscription: nothing to choose. On but not a Subscription: keep the toggle so it can be cleared.
            if (row.InCatalog && row.Type != ProductType.Subscription && !row.Monthly)
            {
                return OneStoreUI.CreateSetting("Monthly", new Label("–"),
                    () => $"Only Subscription products can be monthly; this is a {row.Type} product.");
            }

            var toggle = new Toggle { value = row.Monthly };
            toggle.RegisterValueChangedCallback(e => Apply(monthly =>
            {
                var item = row.InCatalog ? CatalogOverrides.Find(_catalog, row.CatalogId) : null;
                CatalogOverrides.SetMonthly(item != null ? CatalogSync.ResolveOneStoreId(item) : row.CatalogId, e.newValue, monthly);
            }));
            return OneStoreUI.CreateSetting("Monthly", toggle, () => toggle.value
                ? "On: ONE store sells it as its old monthly product (auto type); the store module buys it that way."
                : "Off: a normal subscription on ONE store. Turn it on only for an old ONE store monthly product (auto type).");
        }

        /// <summary>
        /// Applies one change to a freshly read catalog and the monthly list, saves what changed, and redraws.
        /// </summary>
        void Apply(Action<IList<string>> change, string removed = null)
        {
            if (!CatalogSync.TryLoadUnityCatalog(out var catalog))
            {
                Reload();
                return;
            }

            _catalog = catalog;
            var before = Serialize(catalog);
            Undo.RecordObject(_settings, UndoName);
            var monthly = _settings.EditableMonthlyProductIds;
            var monthlyBefore = string.Join("\n", monthly);

            change(monthly);
            if (removed != null)
            {
                _added.Remove(removed);
            }

            if (Serialize(catalog) != before)
            {
                CatalogSync.SaveUnityCatalog(catalog);
            }

            if (string.Join("\n", monthly) != monthlyBefore)
            {
                EditorUtility.SetDirty(_settings);
                AssetDatabase.SaveAssetIfDirty(_settings);
            }

            Reload();
        }

        void ShowProductPicker()
        {
            var rows = CatalogOverrides.BuildRows(_catalog, _settings.MonthlyProductIds, _added);
            var picker = new CatalogProductDropdown(new AdvancedDropdownState(), Candidates(rows).ToList(), id =>
            {
                _added.Add(id);
                Reload();
                Reveal(_rows.Q(name: id));
            });
            picker.Show(_add.worldBound);
        }

        /// <summary>
        /// Brings a just-added entry into view: entries follow the IAP Catalog order, so it may appear above the others.
        /// Scrolls to it, puts the cursor in its ONE store Product ID field and outlines it for a moment.
        /// </summary>
        internal static void Reveal(VisualElement entry)
        {
            if (entry == null)
            {
                return;
            }

            entry.AddToClassList(NewClass);
            // After the next layout pass, when the entry has a size to scroll to.
            entry.schedule.Execute(() =>
            {
                entry.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(entry);
                entry.Q<TextField>()?.Focus();
            }).StartingIn(50);
            entry.schedule.Execute(() => entry.RemoveFromClassList(NewClass)).StartingIn(1500);
        }

        /// <summary>
        /// Class of an entry that was just added, outlined for a moment.
        /// </summary>
        internal const string NewClass = "os-override--new";

        IEnumerable<ProductCatalogItem> Candidates(List<OverrideRow> rows)
        {
            var taken = new HashSet<string>(rows.Select(r => r.CatalogId));
            return (_catalog?.allValidProducts ?? new List<ProductCatalogItem>()).Where(item => !taken.Contains(item.id.Trim()));
        }

        static string Serialize(ProductCatalog catalog) => ProductCatalog.Serialize(catalog);

        static void Show(VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>
        /// Searchable list of catalog products, grouped by product type.
        /// </summary>
        sealed class CatalogProductDropdown : AdvancedDropdown
        {
            readonly List<ProductCatalogItem> _items;
            readonly Action<string> _picked;

            internal CatalogProductDropdown(AdvancedDropdownState state, List<ProductCatalogItem> items, Action<string> picked) : base(state)
            {
                _items = items;
                _picked = picked;
                minimumSize = new Vector2(320, 300);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem("IAP Catalog products");
                foreach (var group in _items.GroupBy(item => item.type).OrderBy(g => g.Key))
                {
                    var folder = new AdvancedDropdownItem(group.Key.ToString());
                    foreach (var item in group)
                    {
                        var title = item.defaultDescription?.Title;
                        folder.AddChild(new ProductItem(item.id.Trim(), string.IsNullOrEmpty(title) ? item.id.Trim() : $"{item.id.Trim()}  —  {title}"));
                    }

                    root.AddChild(folder);
                }

                if (_items.Count == 0)
                {
                    root.AddChild(new AdvancedDropdownItem("Every product already has a row") { enabled = false });
                }

                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item)
            {
                if (item is ProductItem product)
                {
                    _picked(product.CatalogId);
                }
            }

            sealed class ProductItem : AdvancedDropdownItem
            {
                internal ProductItem(string catalogId, string label) : base(label)
                {
                    CatalogId = catalogId;
                }

                internal string CatalogId { get; }
            }
        }
    }
}
