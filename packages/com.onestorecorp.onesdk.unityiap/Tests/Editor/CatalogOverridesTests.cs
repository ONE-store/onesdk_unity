using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.TestTools;
using OneStoreCorp.Sdk.Purchase.UnityIap.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    public class CatalogOverridesTests
    {
        static ProductCatalogItem Item(string id, ProductType type, string oneStoreId = null, string title = null)
        {
            var item = new ProductCatalogItem { id = id, type = type };
            if (oneStoreId != null)
            {
                item.SetStoreID(OneStorePurchasing.StoreName, oneStoreId);
            }

            if (title != null)
            {
                item.defaultDescription.Title = title;
            }

            return item;
        }

        static ProductCatalog Catalog(params ProductCatalogItem[] items)
        {
            var catalog = new ProductCatalog();
            foreach (var item in items)
            {
                catalog.Add(item);
            }

            return catalog;
        }

        static int OneStoreEntryCount(ProductCatalogItem item)
            => item.allStoreIDs.Count(s => s.store == OneStorePurchasing.StoreName);

        // ---------------------------------------------------------------- BuildRows

        [Test]
        public void RowsAreItemsWithAOneStoreIdOrAMonthlyMarkInCatalogOrderThenMonthlyIdsNotInTheCatalog()
        {
            var catalog = Catalog(
                Item("coin_100", ProductType.Consumable, "p500"),
                Item("vip", ProductType.NonConsumable),
                Item("a500", ProductType.Subscription, title: "Monthly Pass"),
                Item("week", ProductType.Subscription, "os_week"));
            var monthly = new[] { "zz_gone", "a500", " os_week ", "", null, "b_gone" };

            var rows = CatalogOverrides.BuildRows(catalog, monthly);

            CollectionAssert.AreEqual(new[] { "coin_100", "a500", "week", "b_gone", "zz_gone" }, rows.Select(r => r.CatalogId));
            CollectionAssert.AreEqual(new[] { true, true, true, false, false }, rows.Select(r => r.InCatalog));
            CollectionAssert.AreEqual(new[] { false, true, true, true, true }, rows.Select(r => r.Monthly));
            Assert.AreEqual("p500", rows[0].OneStoreId);
            Assert.IsNull(rows[1].OneStoreId, "a500 uses its catalog ID");
            Assert.AreEqual("a500", rows[1].ResolvedId);
            Assert.AreEqual("Monthly Pass", rows[1].Title);
            Assert.AreEqual(ProductType.Subscription, rows[1].Type);
            Assert.AreEqual("os_week", rows[2].ResolvedId, "monthly matches by ONE store ID");
            Assert.IsNull(rows[3].Type);
        }

        [Test]
        public void AnItemWithNothingToOverrideIsNotARow()
        {
            var catalog = Catalog(Item("vip", ProductType.NonConsumable), Item("a500", ProductType.Subscription));

            CollectionAssert.IsEmpty(CatalogOverrides.BuildRows(catalog, null));
            CollectionAssert.IsEmpty(CatalogOverrides.BuildRows(null, null));
        }

        [Test]
        public void ExtraCatalogIdsJustAddedAppearAsRowsWithoutValues()
        {
            var catalog = Catalog(
                Item("gem", ProductType.Consumable),
                Item("coin_100", ProductType.Consumable, "p500"),
                Item("vip", ProductType.NonConsumable));

            var rows = CatalogOverrides.BuildRows(catalog, new[] { "gone" }, new[] { "gem", "ghost" });

            CollectionAssert.AreEqual(new[] { "gem", "coin_100", "gone" }, rows.Select(r => r.CatalogId), "an extra ID not in the catalog is no row");
            Assert.IsTrue(rows[0].InCatalog);
            Assert.IsNull(rows[0].OneStoreId);
            Assert.IsFalse(rows[0].Monthly);
        }

        [Test]
        public void FindMatchesTheTrimmedCatalogId()
        {
            var item = Item(" coin_100 ", ProductType.Consumable);
            var catalog = Catalog(item, Item("vip", ProductType.NonConsumable));

            Assert.AreSame(item, CatalogOverrides.Find(catalog, "coin_100"));
            Assert.IsNull(CatalogOverrides.Find(catalog, "gone"));
        }

        // ---------------------------------------------------------------- SetOneStoreId

        [Test]
        public void ADifferentProductIdIsSavedAsOneOneStoreEntry()
        {
            var item = Item("coin_100", ProductType.Consumable);
            var monthly = new List<string>();

            Assert.IsTrue(CatalogOverrides.SetOneStoreId(item, " p500 ", monthly));
            Assert.AreEqual("p500", item.GetStoreID(OneStorePurchasing.StoreName));

            Assert.IsTrue(CatalogOverrides.SetOneStoreId(item, "p600", monthly));
            Assert.AreEqual("p600", item.GetStoreID(OneStorePurchasing.StoreName));
            Assert.AreEqual(1, OneStoreEntryCount(item));
            CollectionAssert.IsEmpty(monthly, "a product that is not monthly gets no mark");
        }

        [TestCase("coin_100")]
        [TestCase(" coin_100 ")]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void TheCatalogIdOrAnEmptyValueRemovesTheOneStoreEntry(string value)
        {
            var item = Item("coin_100", ProductType.Consumable, "p500");

            Assert.IsTrue(CatalogOverrides.SetOneStoreId(item, value, new List<string>()));
            Assert.IsNull(item.GetStoreID(OneStorePurchasing.StoreName));
            Assert.AreEqual(0, OneStoreEntryCount(item));
        }

        [Test]
        public void SettingTheSameValueReportsNoChange()
        {
            var withId = Item("coin_100", ProductType.Consumable, "p500");
            var withoutId = Item("vip", ProductType.NonConsumable);

            Assert.IsFalse(CatalogOverrides.SetOneStoreId(withId, "p500", new List<string>()));
            Assert.IsFalse(CatalogOverrides.SetOneStoreId(withoutId, "", new List<string>()));
            Assert.IsFalse(CatalogOverrides.SetOneStoreId(withoutId, "vip", new List<string>()));
        }

        [Test]
        public void OtherStoresIdsArePreserved()
        {
            var item = Item("coin_100", ProductType.Consumable, "p500");
            item.SetStoreID(GooglePlay.Name, "coin_100_google");

            CatalogOverrides.SetOneStoreId(item, "p600", new List<string>());
            Assert.AreEqual("coin_100_google", item.GetStoreID(GooglePlay.Name));

            CatalogOverrides.SetOneStoreId(item, "", new List<string>());
            Assert.AreEqual("coin_100_google", item.GetStoreID(GooglePlay.Name));
            Assert.AreEqual(1, item.allStoreIDs.Count);
        }

        [Test]
        public void AMonthlyMarkFollowsTheProductIdAndBackWhenCleared()
        {
            var item = Item("a500", ProductType.Subscription);
            var monthly = new List<string> { "other", "a500" };

            CatalogOverrides.SetOneStoreId(item, "os_a500", monthly);
            CollectionAssert.AreEquivalent(new[] { "other", "os_a500" }, monthly);

            CatalogOverrides.SetOneStoreId(item, "", monthly);
            CollectionAssert.AreEquivalent(new[] { "other", "a500" }, monthly);
        }

        // ---------------------------------------------------------------- SetMonthly · RemoveRow

        [Test]
        public void SetMonthlyAddsAndRemovesTheTrimmedIdAndReportsChanges()
        {
            var monthly = new List<string>();

            Assert.IsTrue(CatalogOverrides.SetMonthly(" a500 ", true, monthly));
            CollectionAssert.AreEqual(new[] { "a500" }, monthly);
            Assert.IsFalse(CatalogOverrides.SetMonthly("a500", true, monthly), "already on");
            CollectionAssert.AreEqual(new[] { "a500" }, monthly);

            Assert.IsTrue(CatalogOverrides.SetMonthly("a500", false, monthly));
            CollectionAssert.IsEmpty(monthly);
            Assert.IsFalse(CatalogOverrides.SetMonthly("a500", false, monthly), "already off");

            Assert.IsFalse(CatalogOverrides.SetMonthly("  ", true, monthly));
            CollectionAssert.IsEmpty(monthly);
        }

        [Test]
        public void SetMonthlyCollapsesRepeatsOfTheId()
        {
            var monthly = new List<string> { "a500", " a500 ", "week" };

            CatalogOverrides.SetMonthly("a500", true, monthly);
            CollectionAssert.AreEquivalent(new[] { "week", "a500" }, monthly);
        }

        [Test]
        public void RemovingACatalogRowClearsItsOneStoreIdAndMonthlyMark()
        {
            var item = Item("a500", ProductType.Subscription, "os_a500");
            item.SetStoreID(GooglePlay.Name, "a500_google");
            var catalog = Catalog(item);
            var monthly = new List<string> { "os_a500", "other" };

            CatalogOverrides.RemoveRow(catalog, "a500", true, monthly);

            Assert.IsNull(item.GetStoreID(OneStorePurchasing.StoreName));
            Assert.AreEqual("a500_google", item.GetStoreID(GooglePlay.Name));
            CollectionAssert.AreEqual(new[] { "other" }, monthly);
            Assert.AreEqual(1, catalog.allProducts.Count, "the catalog product stays");
        }

        [Test]
        public void RemovingARowNotInTheCatalogRemovesTheMonthlyId()
        {
            var catalog = Catalog(Item("a500", ProductType.Subscription));
            var monthly = new List<string> { "gone", "a500" };

            CatalogOverrides.RemoveRow(catalog, "gone", false, monthly);

            CollectionAssert.AreEqual(new[] { "a500" }, monthly);
            Assert.AreEqual(1, catalog.allProducts.Count);
        }

        [Test]
        public void AMonthlyIdEqualToAnotherProductsCatalogIdIsRemovedAsItsOwnRow()
        {
            // coin_100 is known to ONE store as p500, so a monthly "coin_100" matches no product and is a row of its own.
            var item = Item("coin_100", ProductType.Subscription, "p500");
            var catalog = Catalog(item);
            var monthly = new List<string> { "coin_100", "p500" };

            var rows = CatalogOverrides.BuildRows(catalog, monthly);
            Assert.AreEqual(2, rows.Count);
            Assert.IsTrue(rows[0].InCatalog && rows[0].Monthly);
            Assert.IsFalse(rows[1].InCatalog);

            CatalogOverrides.RemoveRow(catalog, "coin_100", false, monthly);

            Assert.AreEqual("p500", item.GetStoreID(OneStorePurchasing.StoreName), "the catalog product is untouched");
            CollectionAssert.AreEqual(new[] { "p500" }, monthly);
        }

        [Test]
        public void MovingAMonthlyMarkDoesNotRepeatAnIdAlreadyInTheList()
        {
            var item = Item("a500", ProductType.Subscription, "os_a500");
            var monthly = new List<string> { "os_a500", "a500" };

            CatalogOverrides.SetOneStoreId(item, "", monthly);

            CollectionAssert.AreEqual(new[] { "a500" }, monthly);
        }

        [Test]
        public void ARepeatedCatalogIdIsReportedAsARepeat()
        {
            var findings = CatalogOverrides.Validate(Catalog(Item("gem", ProductType.Consumable), Item("gem", ProductType.Consumable)), null, null);

            Assert.AreEqual(1, findings.Count);
            Assert.IsTrue(findings[0].IsError);
            StringAssert.Contains("more than once", findings[0].Message);
        }

        // ---------------------------------------------------------------- RowProblem

        [Test]
        public void ARowNotInTheCatalogHasAProblem()
        {
            var catalog = Catalog(Item("a500", ProductType.Subscription));
            var row = CatalogOverrides.BuildRows(catalog, new[] { "gone" }).Single();

            StringAssert.Contains("not in the IAP Catalog", CatalogOverrides.RowProblem(row, catalog));
        }

        [Test]
        public void RowsSharingAOneStoreIdNameTheOtherProduct()
        {
            var catalog = Catalog(Item("coin_100", ProductType.Consumable, "p500"), Item("p500", ProductType.Consumable));
            var rows = CatalogOverrides.BuildRows(catalog, null, new[] { "p500" });

            StringAssert.Contains("p500 uses the same", CatalogOverrides.RowProblem(rows.Single(r => r.CatalogId == "coin_100"), catalog));
            StringAssert.Contains("coin_100 uses the same", CatalogOverrides.RowProblem(rows.Single(r => r.CatalogId == "p500"), catalog));
        }

        [Test]
        public void AMonthlyRowThatIsNotASubscriptionHasAProblem()
        {
            var catalog = Catalog(Item("coin_100", ProductType.Consumable));
            var row = CatalogOverrides.BuildRows(catalog, new[] { "coin_100" }).Single();

            StringAssert.Contains("Subscription", CatalogOverrides.RowProblem(row, catalog));
        }

        [Test]
        public void FineRowsHaveNoProblem()
        {
            var catalog = Catalog(
                Item("coin_100", ProductType.Consumable, "p500"),
                Item("a500", ProductType.Subscription, "os_a500"));
            var rows = CatalogOverrides.BuildRows(catalog, new[] { "os_a500" });

            Assert.AreEqual(2, rows.Count);
            Assert.IsTrue(rows.All(r => CatalogOverrides.RowProblem(r, catalog) == null));
        }

        // ---------------------------------------------------------------- Validate

        [Test]
        public void AnUnreadableCatalogIsAnErrorWithTheReason()
        {
            var findings = CatalogOverrides.Validate(null, "Unexpected character", new[] { "a500" });

            Assert.AreEqual(1, findings.Count);
            Assert.IsTrue(findings[0].IsError);
            StringAssert.Contains(ProductCatalog.kCatalogPath, findings[0].Message);
            StringAssert.Contains("Unexpected character", findings[0].Message);
        }

        [Test]
        public void AnEmptyCatalogIsAWarning()
        {
            var findings = CatalogOverrides.Validate(new ProductCatalog(), null, null);

            Assert.AreEqual(1, findings.Count);
            Assert.IsFalse(findings[0].IsError);
            StringAssert.Contains("no products", findings[0].Message);
        }

        [Test]
        public void TwoProductsWithTheSameOneStoreIdAreAnErrorNamingBoth()
        {
            var catalog = Catalog(
                Item("coin_100", ProductType.Consumable, "p500"),
                Item("gem_500", ProductType.Consumable, " p500 "),
                Item("vip", ProductType.NonConsumable));

            var findings = CatalogOverrides.Validate(catalog, null, null);

            Assert.AreEqual(1, findings.Count);
            Assert.IsTrue(findings[0].IsError);
            StringAssert.Contains("coin_100", findings[0].Message);
            StringAssert.Contains("gem_500", findings[0].Message);
        }

        [Test]
        public void AMonthlyIdNotInTheCatalogIsAWarning()
        {
            var catalog = Catalog(Item("a500", ProductType.Subscription, "os_a500"));

            // a500 is the catalog ID, but ONE store knows the product as os_a500.
            var findings = CatalogOverrides.Validate(catalog, null, new[] { "a500" });

            Assert.AreEqual(1, findings.Count);
            Assert.IsFalse(findings[0].IsError);
            StringAssert.Contains("a500 is not in the IAP Catalog", findings[0].Message);
        }

        [Test]
        public void AMonthlyProductThatIsNotASubscriptionIsAnError()
        {
            var catalog = Catalog(Item("coin_100", ProductType.Consumable, "p500"));

            var findings = CatalogOverrides.Validate(catalog, null, new[] { "p500" });

            Assert.AreEqual(1, findings.Count);
            Assert.IsTrue(findings[0].IsError);
            StringAssert.Contains("p500", findings[0].Message);
        }

        [Test]
        public void ACleanCatalogAndMonthlyListHaveNoFindings()
        {
            var catalog = Catalog(
                Item("coin_100", ProductType.Consumable, "p500"),
                Item("vip", ProductType.NonConsumable),
                Item("a500", ProductType.Subscription, "os_a500"),
                Item("week", ProductType.Subscription));

            CollectionAssert.IsEmpty(CatalogOverrides.Validate(catalog, null, new[] { " os_a500 ", "", null }));
        }

        // ---------------------------------------------------------------- Catalog file

        [Test]
        public void OneStoreIdSurvivesSerializationRoundTrip()
        {
            var item = Item("coin_100", ProductType.Consumable);
            CatalogOverrides.SetOneStoreId(item, "p500", new List<string>());

            var restored = ProductCatalog.Deserialize(ProductCatalog.Serialize(Catalog(item))).allProducts.Single();

            Assert.AreEqual("p500", restored.GetStoreID(OneStorePurchasing.StoreName));
            Assert.AreEqual("p500", CatalogSync.ResolveOneStoreId(restored));
        }

        [Test]
        public void UnreadableCatalogIsReportedInsteadOfReadAsEmpty()
        {
            // Read as empty, saving would overwrite the file and drop every product and store ID in it.
            var path = ProductCatalog.kCatalogPath;
            var original = File.Exists(path) ? File.ReadAllText(path) : null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "<<<<<<< HEAD\n{\"products\": [");
            try
            {
                Assert.IsNull(CatalogSync.ReadUnityCatalog(out var error));
                Assert.IsNotNull(error);

                LogAssert.Expect(LogType.Error, new Regex("Could not read"));
                Assert.IsFalse(CatalogSync.TryLoadUnityCatalog(out _));
            }
            finally
            {
                if (original != null)
                {
                    File.WriteAllText(path, original);
                }
                else
                {
                    File.Delete(path);
                }
            }
        }
    }
}
