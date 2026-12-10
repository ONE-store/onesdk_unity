using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase.UnityIap.Editor;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    public class OneStorePurchasingSettingsTests
    {
        static ProductCatalog GoodCatalog()
        {
            var catalog = new ProductCatalog();
            catalog.Add(new ProductCatalogItem { id = "p500", type = ProductType.Consumable });
            return catalog;
        }

        [Test]
        public void MonthlyProductIdsAreTrimmedWithoutEmptyIdsOrRepeats()
        {
            var settings = ScriptableObject.CreateInstance<OneStorePurchasingSettings>();
            try
            {
                settings.EditableMonthlyProductIds.AddRange(new[] { " a500 ", "a500", "", null, "   ", "week" });

                CollectionAssert.AreEquivalent(new[] { "a500", "week" }, settings.MonthlyProductIds);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [TestCase(DevOption.None, null)]
        [TestCase(DevOption.Korea, "onestore_00")]
        [TestCase(DevOption.Global, "onestore_01")]
        public void DevOptionValueConversion(DevOption option, string expected)
        {
            Assert.AreEqual(expected, OneStorePurchasingSettings.ToDevOptionValue(option));
        }

        [Test]
        public void ModuleValidationEmptyCatalogAndUnverifiedVersionAreWarnings()
        {
            var settings = ScriptableObject.CreateInstance<OneStorePurchasingSettings>();
            try
            {
                var findings = UnityIapModule.Validate(settings, true, new ProductCatalog(), null, "4.12.0");
                Assert.AreEqual(2, findings.Count);
                Assert.IsTrue(findings.All(f => !f.IsError));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ModuleValidationSettingsOutsideResourcesIsAnError()
        {
            var settings = ScriptableObject.CreateInstance<OneStorePurchasingSettings>();
            try
            {
                var findings = UnityIapModule.Validate(settings, false, GoodCatalog(), null, "5.4.3");
                Assert.AreEqual(1, findings.Count);
                Assert.IsTrue(findings[0].IsError);
                StringAssert.Contains(OneStorePurchasingSettings.DefaultResourceName + ".asset", findings[0].Message);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void ModuleValidationWithoutSettingsAssetAndAGoodCatalogHasNoFindings()
        {
            CollectionAssert.IsEmpty(UnityIapModule.Validate(null, true, GoodCatalog(), null, "5.4.3"));
        }
    }
}
