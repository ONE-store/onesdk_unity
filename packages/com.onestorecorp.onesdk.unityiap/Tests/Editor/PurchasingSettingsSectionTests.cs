using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using OneStoreCorp.Sdk.Purchase.UnityIap.Editor;
using UnityEngine.UIElements;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    public class PurchasingSettingsSectionTests
    {
        [Test]
        public void EverySettingSectionAndButtonHasADescription()
        {
            var section = new PurchasingSettingsSection();
            Assert.IsNotEmpty(section.Description, "the page description");

            var content = section.CreateContent();
            // Only Store Options has a fixed set of settings; ONE store Overrides adds settings per override saved in the project.
            var storeOptions = content.Query<OneStoreUI.Section>().ToList()
                .Single(s => s.Q<Label>(className: "os-section__title").text == "Store Options");
            CollectionAssert.AreEqual(new[] { "Auto Login / Update", "Test Store" },
                storeOptions.Query<OneStoreUI.Setting>().ToList().Select(s => s.Q<Label>(className: "os-setting__label").text));
            Assert.IsTrue(content.Query<OneStoreUI.Setting>().ToList().All(s => !string.IsNullOrWhiteSpace(s.Description)));

            var descriptions = content.Query<Label>(className: OneStoreUI.DescriptionClass).ToList();
            Assert.IsTrue(descriptions.All(l => !string.IsNullOrWhiteSpace(l.text)));
            CollectionAssert.AreEqual(new[] { "Store Options", "ONE store Overrides" },
                content.Query<Label>(className: "os-section__title").ToList().Select(l => l.text));

            var buttons = content.Query<Button>().ToList().Where(b => b.ClassListContains("os-action__button")).ToList();
            CollectionAssert.AreEqual(new[] { "+ Add Override" }, buttons.Select(b => b.text));
            Assert.IsTrue(buttons.All(b => b.parent.Q<Label>(className: "os-action__description") != null), "each button carries a description");
        }

        [Test]
        public void EachOverrideIsABoxWithTheCatalogIdOnTopAndEveryFieldOnItsOwnLine()
        {
            var longId = "com.studio.coinrunner.coinpack.large";
            var catalog = new ProductCatalog();
            var coins = new ProductCatalogItem { id = longId, type = UnityEngine.Purchasing.ProductType.Consumable };
            coins.defaultDescription.Title = "Coin Vault — fourteen thousand coins with a bonus";
            coins.SetStoreID(OneStorePurchasing.StoreName, "0910012345");
            catalog.Add(coins);
            var settings = ScriptableObject.CreateInstance<OneStorePurchasingSettings>();
            try
            {
                var row = CatalogOverrides.BuildRows(catalog, new string[0]).Single();
                var box = new OverridesView(settings).CreateEntry(row, catalog);

                Assert.IsTrue(box.ClassListContains("os-override"));
                var head = box.Q(className: "os-override__head");
                CollectionAssert.AreEqual(new[] { "Catalog ID" }, head.Query<Label>(className: "os-setting__label").ToList().Select(l => l.text));
                Assert.AreEqual(longId, head.Q<Label>(className: "os-override__value").text, "the whole ID, not cut");
                Assert.IsNotNull(head.Q<Button>(), "the remove button sits on the head");

                var body = box.Q(className: "os-override__body");
                CollectionAssert.AreEqual(new[] { "Title", "ONE store Product ID", "Monthly" },
                    body.Query<Label>(className: "os-setting__label").ToList().Select(l => l.text));
                Assert.IsTrue(body.Query<OneStoreUI.Setting>().ToList().All(s => !string.IsNullOrWhiteSpace(s.Description)));
                StringAssert.StartsWith("ONE store uses this ID instead of " + longId, body.Query<OneStoreUI.Setting>().First().Description);

                OverridesView.Reveal(box);
                Assert.IsTrue(box.ClassListContains(OverridesView.NewClass), "a just-added entry is outlined");
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }
    }
}
