using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Tests
{
    public class ProductCatalogWindowTests
    {
        OneSdkProducts _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct
                {
                    id = "coin_pack", kind = ProductKind.Consumable, oneStoreId = "", googlePlayId = "",
                    defaultDescription = new ProductDescription { locale = "en-US", title = "Coin Pouch" },
                    translations = { new ProductDescription { locale = "ko-KR", title = "코인 주머니" } },
                    payouts = { new ProductPayout { type = PayoutType.Currency, subtype = "coins", quantity = 3200 } },
                },
                new OneSdkProduct { id = "a500", kind = ProductKind.Subscription, oneStoreMonthly = true, oneStoreId = "", googlePlayId = "" },
            });
        }

        System.Func<string, string, bool> _confirm;
        string _asked;
        bool _answer;

        [SetUp]
        public void FakeTheDialog()
        {
            _confirm = ProductCatalogView.Confirm;
            _asked = null;
            ProductCatalogView.Confirm = (title, message) => { _asked = title + " " + message; return _answer; };
        }

        [TearDown]
        public void TearDown()
        {
            ProductCatalogView.Confirm = _confirm;
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void EveryPartOfTheWindowIsDescribed()
        {
            var view = new ProductCatalogView(_catalog);

            Assert.AreEqual(2, view.Boxes.Count);
            var settings = view.Query<OneSdkUI.Setting>().ToList();
            Assert.GreaterOrEqual(settings.Count, 1 + 2 * 6, "Search, and per product ID, Type and four store overrides");
            Assert.IsTrue(settings.All(s => !string.IsNullOrWhiteSpace(s.Description)));
            Assert.IsTrue(view.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
            var sections = view.Query<OneSdkUI.Section>().ToList().Select(s => s.Q<Label>(className: "os-section__title").text).ToList();
            CollectionAssert.AreEqual(new[] { "Products", "Columns", "Tools" }, sections);
        }

        [Test]
        public void HeaderShowsIdTitleKindAndOverrides()
        {
            var view = new ProductCatalogView(_catalog);

            Assert.AreEqual("coin_pack", view.Boxes[0].HeaderText, "the head names the product by its ID only");
            CollectionAssert.AreEqual(new[] { "Consumable" }, view.Boxes[0].Tags);
            CollectionAssert.AreEqual(new[] { "Subscription", "ONE store Monthly" }, view.Boxes[1].Tags);
        }

        [Test]
        public void AddingAProductWithoutAnIdTurnsAddOffAndMarksIt()
        {
            var view = new ProductCatalogView(_catalog);
            var add = view.Query<Button>().ToList().First(b => b.text == "+ Add Product");

            view.AddProduct();

            Assert.AreEqual(3, _catalog.Products.Count);
            Assert.AreEqual(3, view.Boxes.Count);
            Assert.IsTrue(view.IsOpen(2), "the new product opens");
            Assert.IsFalse(add.enabledSelf, "one product without an ID at a time");
            Assert.AreEqual("(no ID)", view.Boxes[2].HeaderText);
            Assert.IsTrue(view.Boxes[2].Tags.Any(t => t.StartsWith("⚠ 1 problem")), string.Join(", ", view.Boxes[2].Tags));
            Assert.IsTrue(view.Boxes[2].Query<OneSdkUI.StateLine>().ToList().Any(l => l.Text.StartsWith("This product has no ID")),
                "the problem is shown under the product");
        }

        [Test]
        public void RemovingAProductCanBeUndone()
        {
            var view = new ProductCatalogView(_catalog);
            Undo.IncrementCurrentGroup();

            view.RemoveProduct(0);
            Assert.AreEqual(1, _catalog.Products.Count);
            Assert.AreEqual("a500", view.Boxes[0].HeaderText.Split(' ')[0]);

            Undo.PerformUndo();
            view.Rebuild();
            Assert.AreEqual(2, _catalog.Products.Count);
            Assert.AreEqual("coin_pack", _catalog.Products[0].id);
        }

        [Test]
        public void TranslationsTakeTheNextUnusedLanguageAndPayoutsAreAdded()
        {
            var view = new ProductCatalogView(_catalog);

            view.Boxes[0].AddTranslation();
            Assert.AreEqual(2, _catalog.Products[0].translations.Count);
            Assert.AreEqual("af-ZA", _catalog.Products[0].translations[1].locale, "the first language of the list not used yet");

            view.Boxes[1].AddPayout();
            Assert.AreEqual(PayoutType.Currency, _catalog.Products[1].payouts[0].type);
            Assert.AreEqual(2, view.Boxes.Count, "the boxes were rebuilt");
        }

        [Test]
        public void EachDescriptionHasLocaleTitleAndDescriptionLines()
        {
            var view = new ProductCatalogView(_catalog);

            var blocks = view.Boxes[0].Query(className: "os-catalog__description").ToList();
            Assert.AreEqual(2, blocks.Count, "default and one translation");
            foreach (var block in blocks)
            {
                var labels = block.Query<Label>(className: "unity-base-field__label").ToList().Select(l => l.text).ToList();
                CollectionAssert.AreEqual(new[] { "Locale", "Title", "Description" }, labels);
                Assert.IsFalse(block.Query<TextField>().ToList().Any(f => f.multiline), "one line each");
            }

            Assert.IsNull(blocks[0].Q<Button>(), "the default description cannot be removed");
            Assert.AreEqual("Default", blocks[0].Q(className: "os-catalog__sub-head").Q<Label>(className: "os-tag").text);
            Assert.IsNotNull(blocks[1].Q(className: "os-catalog__sub-head").Q<Button>(), "a translation has its remove button in its head");
            foreach (var block in blocks)
            {
                Assert.IsTrue(block.ClassListContains("os-catalog__sub"), "a small card like the product box");
                Assert.AreEqual("Locale", block.Q(className: "os-catalog__sub-head").Q<Label>(className: "unity-base-field__label").text);
                Assert.IsNotNull(block.Q(className: "os-catalog__sub-body"));
            }
            var add = view.Query<Button>().ToList().First(b => b.text == "+ Add Product");
            Assert.IsTrue(add.parent.ClassListContains("os-action--wide"), "Add Product spans the width");
        }

        [Test]
        public void EachPayoutHasTypeSubtypeQuantityAndDataLines()
        {
            var view = new ProductCatalogView(_catalog);

            var payouts = view.Boxes[0].Query<Foldout>().ToList().First(f => f.text.StartsWith("Payouts"));
            var blocks = payouts.Query(className: "os-catalog__payout").ToList();
            Assert.AreEqual(1, blocks.Count);
            var labels = blocks[0].Query<Label>(className: "unity-base-field__label").ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "Type", "Subtype", "Quantity", "Data" }, labels);
            Assert.IsNotNull(blocks[0].Q(className: "os-catalog__sub-head").Q<Button>(), "each payout has its remove button in its head");
            Assert.AreEqual("Type", blocks[0].Q(className: "os-catalog__sub-head").Q<Label>(className: "unity-base-field__label").text);
        }

        [Test]
        public void DeletingAsksFirstAndSaysHowToUndo()
        {
            var view = new ProductCatalogView(_catalog);

            _answer = false;
            view.Boxes[0].RemoveProduct();
            Assert.AreEqual(2, _catalog.Products.Count, "Do Not Delete keeps the product");
            StringAssert.StartsWith("Delete Product? Delete coin_pack", _asked);
            StringAssert.Contains(ProductCatalogView.UndoHint, _asked);

            _answer = true;
            view.Boxes[0].RemoveProduct();
            Assert.AreEqual(1, _catalog.Products.Count);
            Assert.AreEqual("a500", _catalog.Products[0].id);
        }

        [Test]
        public void WindowSaysEditsCanBeUndone()
        {
            var view = new ProductCatalogView(_catalog);

            var page = view.Q<Label>(className: "os-page__description");
            StringAssert.Contains("Ctrl+Z", page.text);
        }

        [Test]
        public void TheHeadOpensAndClosesTheBox()
        {
            var view = new ProductCatalogView(_catalog);
            var box = view.Boxes[0];

            Assert.IsFalse(box.IsOpen, "closed until opened");
            box.SetOpen(true);
            Assert.IsTrue(box.IsOpen);
            Assert.IsTrue(view.IsOpen(0), "remembered across rebuilds");
            view.Rebuild();
            Assert.IsTrue(view.Boxes[0].IsOpen);
            Assert.IsNotNull(view.Boxes[0].Q(className: "os-catalog__head").Q<Button>(), "remove sits on the head");
        }

        [Test]
        public void StoreOverridesAreIndentedLikeTheOtherGroups()
        {
            var view = new ProductCatalogView(_catalog);

            var overrides = view.Boxes[0].Q(className: "os-catalog__overrides");
            Assert.IsNotNull(overrides);
            var labels = overrides.Query<Label>(className: "os-setting__label").ToList().Select(l => l.text).ToList();
            CollectionAssert.AreEqual(new[] { "ONE store Product ID", "Monthly", "Google Play Product ID", "Apple App Store Product ID" }, labels);
        }

        [Test]
        public void MonthlyIsLockedUnlessTheProductIsASubscription()
        {
            _catalog.MutableProducts[1].oneStoreMonthly = false;
            var view = new ProductCatalogView(_catalog);

            Setting(view.Boxes[0], "Monthly", out var consumable);
            Setting(view.Boxes[1], "Monthly", out var subscription);
            Assert.IsFalse(consumable.Control.enabledSelf);
            StringAssert.StartsWith("Only Subscription products", consumable.Description);
            Assert.IsTrue(subscription.Control.enabledSelf);
            StringAssert.StartsWith("Off:", subscription.Description);

            view.Edit("test", () => _catalog.MutableProducts[1].oneStoreMonthly = true);
            StringAssert.StartsWith("On:", subscription.Description);
        }

        static void Setting(VisualElement box, string label, out OneSdkUI.Setting setting)
        {
            setting = box.Query<OneSdkUI.Setting>().ToList().First(s => s.Q<Label>(className: "os-setting__label").text == label);
        }
    }
}
