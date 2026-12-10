using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Window > ONE store > Product Catalog: where the products of <see cref="OneSdkProducts"/> are added and edited,
    /// like Unity IAP's IAP Catalog window.
    /// </summary>
    /// <remarks>
    /// Edits Assets/Resources/OneSdkProducts.asset, creating it when the window first opens, and saves it when the window
    /// loses focus or closes. Not thread-safe; Unity calls it only from the main thread.
    /// </remarks>
    public sealed class ProductCatalogWindow : EditorWindow
    {
        /// <summary>
        /// Title of the window, also used in messages that say where to edit products.
        /// </summary>
        public const string Title = "Product Catalog";

        /// <summary>
        /// Menu path of the window.
        /// </summary>
        public const string MenuPath = "Window/ONE store/" + Title;

        OneSdkProducts _products;

        /// <summary>
        /// Opens the window, or brings it to the front.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void Open()
        {
            var window = GetWindow<ProductCatalogWindow>();
            window.titleContent = new GUIContent(Title);
            window.minSize = new Vector2(420, 300);
            window.Show();
        }

        void CreateGUI()
        {
            _products = SettingsAssets.FindOrCreate<OneSdkProducts>(OneSdkProducts.DefaultResourceName);
            rootVisualElement.Add(new ProductCatalogView(_products));
        }

        void OnLostFocus() => Save();

        void OnDisable() => Save();

        void Save()
        {
            if (_products != null)
            {
                AssetDatabase.SaveAssetIfDirty(_products);
            }
        }
    }

    /// <summary>
    /// The content of the Product Catalog window: the product boxes, the column guide and the tools. Kept apart from
    /// the window so tests can build it without opening one.
    /// </summary>
    /// <remarks>
    /// Every change goes through <see cref="Edit"/>, which records Undo and marks the asset dirty. Adding or removing
    /// products, languages or payouts rebuilds the boxes; other changes only refresh texts and checks.
    /// </remarks>
    sealed class ProductCatalogView : VisualElement
    {
        readonly OneSdkProducts _asset;
        readonly OneSdkUI.Page _page;
        readonly OneSdkUI.StatusBadge _badge;
        readonly VisualElement _list;
        readonly TextField _search;
        readonly OneSdkUI.StateLine _count;
        readonly Button _add;
        readonly Label _addDescription;
        readonly HashSet<int> _open = new HashSet<int>();
        readonly List<ProductBoxView> _boxes = new List<ProductBoxView>();

        /// <summary>
        /// How to undo, said wherever something can be lost.
        /// </summary>
        internal const string UndoHint = "Undo (Ctrl+Z, or ⌘Z on Mac) brings it back.";

        /// <summary>
        /// Asks before a delete and returns whether to go on, like Unity IAP's catalog. Tests replace it so no dialog
        /// opens.
        /// </summary>
        internal static Func<string, string, bool> Confirm = (title, message) => EditorUtility.DisplayDialog(title, message, "Delete", "Do Not Delete");

        internal ProductCatalogView(OneSdkProducts asset)
        {
            _asset = asset ?? throw new ArgumentNullException(nameof(asset));
            style.flexGrow = 1;

            _page = OneSdkUI.CreatePage(ProductCatalogWindow.Title,
                $"The products OneSdk.Purchase sells, saved in {AssetPath}. Game code loads them with OneSdkProducts.Load(). " +
                "Every change, deletes included, can be undone with Ctrl+Z (⌘Z on Mac).");
            _badge = OneSdkUI.CreateStatusBadge();
            _page.Header.Add(_badge);
            Add(_page);

            var products = OneSdkUI.CreateSection("Products",
                "Add every product the game sells. Most products need only an ID and a type; open a product to add its names, payouts and store overrides.");
            _search = new TextField();
            _search.RegisterValueChangedCallback(_ => ApplyFilter());
            products.Add(OneSdkUI.CreateSetting("Search", _search,
                () => string.IsNullOrWhiteSpace(_search.value)
                    ? "Type part of an ID or a title to show only the matching products."
                    : "Showing only the products whose ID or title contains this text."));
            _count = OneSdkUI.CreateStateLine(OneSdkUI.State.None, "No products yet.");
            products.Add(_count);
            _list = new VisualElement();
            products.Add(_list);
            _add = new Button(AddProduct) { text = "+ Add Product" };
            var addRow = OneSdkUI.CreateWideAction(_add, "Adds an empty product at the end and opens it.");
            _addDescription = addRow.Q<Label>(className: OneSdkUI.DescriptionClass);
            products.Add(addRow);
            _page.Add(products);

            var columns = OneSdkUI.CreateSection("Columns",
                "What the fields inside Descriptions and Payouts mean.");
            columns.Add(OneSdkUI.CreateColumnLegend(
                ("Language", "Which language the title and description are in. The default one is used when the game asks for a language the product does not have."),
                ("Title", "The product name the game shows in its shop."),
                ("Description", "A longer text the game can show under the title."),
                ("Payout Type", "What kind of thing the player gets: Currency, Item, Resource or Other."),
                ("Subtype", "Your game's own name for it. Up to 64 characters."),
                ("Quantity", "How many the player gets."),
                ("Data", "Any extra value your game needs. Up to 1024 characters.")));
            _page.Add(columns);

            var tools = OneSdkUI.CreateSection("Tools",
                "Copy the catalog to and from files. Import brings in products from another project or from Unity IAP; " +
                "Export keeps a copy you can read, review in version control, or move to another project.");
            tools.Add(OneSdkUI.CreateAction(new Button(Import) { text = "Import JSON" },
                "Reads a JSON file into this catalog: this window's own format (made by Export JSON), or Unity IAP's IAPProductCatalog.json " +
                "with its store IDs, titles in each language and payouts. Products with the same ID are updated and new ones are added at " +
                "the end; nothing is removed, and empty values in the file keep what the catalog has. Undo reverts the whole import."));
            tools.Add(OneSdkUI.CreateAction(new Button(Export) { text = "Export JSON" },
                "Writes every product, with all its fields, to a JSON file in this window's format. Import JSON reads it back, for example " +
                "in another project. It is not Unity IAP's catalog format."));
            _page.Add(tools);

            RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += Rebuild);
            RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= Rebuild);
            Rebuild();
        }

        /// <summary>
        /// The catalog's products, in asset order.
        /// </summary>
        internal IReadOnlyList<OneSdkProduct> Products => _asset.Products;

        /// <summary>
        /// The boxes now shown, one per product.
        /// </summary>
        internal IReadOnlyList<ProductBoxView> Boxes => _boxes;

        string AssetPath => AssetDatabase.GetAssetPath(_asset) is var path && path.Length > 0 ? path : SettingsAssets.AssetPath(OneSdkProducts.DefaultResourceName);

        /// <summary>
        /// Changes the catalog with Undo, then rebuilds the boxes (<paramref name="structural"/>) or refreshes them.
        /// </summary>
        internal void Edit(string undoName, Action change, bool structural = false)
        {
            Undo.RecordObject(_asset, undoName);
            change();
            EditorUtility.SetDirty(_asset);
            if (structural)
            {
                Rebuild();
            }
            else
            {
                Refresh();
            }
        }

        /// <summary>
        /// Remembers whether the box of product <paramref name="index"/> is open across rebuilds.
        /// </summary>
        internal void SetOpen(int index, bool open)
        {
            if (open) _open.Add(index); else _open.Remove(index);
        }

        internal bool IsOpen(int index) => _open.Contains(index);

        internal void AddProduct()
        {
            Edit("Add Product", () => _asset.MutableProducts.Add(new OneSdkProduct
            {
                id = string.Empty,
                oneStoreId = string.Empty,
                googlePlayId = string.Empty,
            }), structural: true);
            SetOpen(_asset.Products.Count - 1, true);
            Rebuild();
        }

        /// <summary>
        /// Asks with <see cref="Confirm"/>, then runs <paramref name="remove"/> if the user agreed.
        /// </summary>
        /// <returns>whether it was removed</returns>
        internal bool ConfirmAndRemove(string title, string message, Action remove)
        {
            if (!Confirm(title, message + " " + UndoHint))
            {
                return false;
            }

            remove();
            return true;
        }

        internal void RemoveProduct(int index)
        {
            // Open boxes after the removed one move up by one.
            var open = _open.Where(i => i != index).Select(i => i > index ? i - 1 : i).ToList();
            _open.Clear();
            open.ForEach(i => _open.Add(i));
            Edit("Remove Product", () => _asset.MutableProducts.RemoveAt(index), structural: true);
        }

        /// <summary>
        /// Builds a box for every product again, keeping which ones are open.
        /// </summary>
        internal void Rebuild()
        {
            _list.Clear();
            _boxes.Clear();
            for (var i = 0; i < _asset.Products.Count; i++)
            {
                if (_asset.Products[i] == null)
                {
                    continue;
                }

                var box = new ProductBoxView(this, i);
                _boxes.Add(box);
                _list.Add(box);
            }

            ApplyFilter();
            Refresh();
        }

        /// <summary>
        /// Updates texts, checks and the badge without rebuilding the boxes, so the focused field keeps its focus.
        /// </summary>
        internal void Refresh()
        {
            var problems = ProductChecks.ForProducts(_asset.Products);
            foreach (var box in _boxes)
            {
                box.Refresh(problems.Where(p => p.Index == box.Index).ToList());
            }

            _badge.Set(ProductChecks.Validate(_asset, SettingsAssets.IsLoadableAtRuntime(_asset, OneSdkProducts.DefaultResourceName), AssetPath));

            var count = _asset.Products.Count;
            var shown = _boxes.Count(b => b.style.display != DisplayStyle.None);
            _count.Set(OneSdkUI.State.None, count == 0
                ? "No products yet. Press + Add Product, or Import JSON below."
                : shown == count ? $"{count} product(s)." : $"{shown} of {count} product(s) match the search.");

            var blank = _asset.Products.Any(p => p != null && string.IsNullOrWhiteSpace(p.id));
            _add.SetEnabled(!blank);
            _addDescription.text = blank
                ? "Give the product without an ID its ID first; then you can add another."
                : "Adds an empty product at the end and opens it.";
        }

        void ApplyFilter()
        {
            var text = _search?.value?.Trim() ?? string.Empty;
            foreach (var box in _boxes)
            {
                box.style.display = box.Matches(text) ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_count != null)
            {
                Refresh();
            }
        }

        void Import()
        {
            var path = EditorUtility.OpenFilePanel("Import Products", "Assets", "json");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            ProductCatalogJson.ParseResult parsed;
            try
            {
                parsed = ProductCatalogJson.Parse(File.ReadAllText(path));
            }
            catch (Exception e) when (e is FormatException || e is IOException)
            {
                EditorUtility.DisplayDialog("Import Products", $"Could not read {Path.GetFileName(path)}: {e.Message}", "OK");
                return;
            }

            var merged = default(ProductCatalogJson.MergeResult);
            Edit("Import Products", () => merged = ProductCatalogJson.Merge(_asset.MutableProducts, parsed.Products), structural: true);
            AssetDatabase.SaveAssetIfDirty(_asset);

            var format = parsed.Format == ProductCatalogJson.Format.UnityIap ? "Unity IAP catalog" : "ONE SDK products";
            var message = $"{Path.GetFileName(path)} ({format}): {merged.Added} added, {merged.Updated} updated, {merged.Unchanged} unchanged.";
            if (parsed.Skipped.Count > 0)
            {
                message += $"\n\nSkipped {parsed.Skipped.Count}:\n" + string.Join("\n", parsed.Skipped);
            }

            Debug.Log("[ONE SDK] Import Products: " + message);
            EditorUtility.DisplayDialog("Import Products", message, "OK");
        }

        void Export()
        {
            var path = EditorUtility.SaveFilePanel("Export Products", "", "products", "json");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            File.WriteAllText(path, ProductCatalogJson.ToJson(_asset.Products));
            Debug.Log($"[ONE SDK] Exported {_asset.Products.Count} product(s) to {path}");
        }
    }
}
