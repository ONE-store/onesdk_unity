using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class IosStoreKitTests
    {
        const string Scheme =
            "<Scheme>\n" +
            "   <LaunchAction\n" +
            "      buildConfiguration = \"Debug\">\n" +
            "      <BuildableProductRunnable>\n" +
            "      </BuildableProductRunnable>\n" +
            "   </LaunchAction>\n" +
            "</Scheme>\n";

        const string StoreKitJson =
            "{\"identifier\":\"X\",\"nonRenewingSubscriptions\":[],\"products\":[" +
            "{\"productID\":\"coin_small\",\"type\":\"Consumable\"}," +
            "{\"productID\":\"no_ads\",\"type\":\"NonConsumable\"}]," +
            "\"subscriptionGroups\":[{\"subscriptions\":[{\"productID\":\"sub_hopper\",\"type\":\"RecurringSubscription\"}]}]," +
            "\"version\":{\"major\":3,\"minor\":0}}";

        string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "IosStoreKitTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "StoreKit"));
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_root, true);
        }

        static OneSdkProduct Product(string id, ProductKind kind, string appleAppStoreId = null, bool monthly = false)
            => new OneSdkProduct { id = id, kind = kind, appleAppStoreId = appleAppStoreId, oneStoreMonthly = monthly };

        List<BuildValidator.Finding> Check(string json, params OneSdkProduct[] catalog)
        {
            File.WriteAllText(Path.Combine(_root, "StoreKit", "Game.storekit"), json);
            return IosStoreKit.Check(_root, "StoreKit/Game.storekit", catalog);
        }

        [Test]
        public void ProjectPath_IsRelativeWithForwardSlashes()
        {
            Assert.AreEqual("StoreKit/Game.storekit", IosStoreKit.ProjectPath(_root, Path.Combine(_root, "StoreKit", "Game.storekit")));
        }

        [Test]
        public void ProjectPath_RejectsFilesOutsideTheProjectOrOfAnotherKind()
        {
            Assert.IsNull(IosStoreKit.ProjectPath(_root, Path.Combine(Path.GetTempPath(), "Game.storekit")), "outside");
            Assert.IsNull(IosStoreKit.ProjectPath(_root, Path.Combine(_root + "Other", "Game.storekit")), "a sibling folder that starts with the same name");
            Assert.IsNull(IosStoreKit.ProjectPath(_root, Path.Combine(_root, "StoreKit", "Game.json")), "another extension");
            Assert.IsNull(IosStoreKit.ProjectPath(_root, ""), "nothing chosen");
        }

        [Test]
        public void WithConfiguration_AddsTheReferenceAtTheEndOfTheLaunchAction()
        {
            var scheme = IosStoreKit.WithConfiguration(Scheme, "Game.storekit");

            StringAssert.Contains(
                "      </BuildableProductRunnable>\n" +
                "      <StoreKitConfigurationFileReference\n" +
                "         identifier = \"../../Game.storekit\">\n" +
                "      </StoreKitConfigurationFileReference>\n" +
                "   </LaunchAction>\n", scheme);
        }

        [Test]
        public void WithConfiguration_ReplacesAnEarlierFileAndAddsOnlyOnce()
        {
            var first = IosStoreKit.WithConfiguration(Scheme, "Old.storekit");

            var again = IosStoreKit.WithConfiguration(IosStoreKit.WithConfiguration(first, "Game.storekit"), "Game.storekit");

            Assert.AreEqual(1, again.Split(new[] { "StoreKitConfigurationFileReference\n" }, StringSplitOptions.None).Length - 1);
            StringAssert.Contains("identifier = \"../../Game.storekit\"", again);
            StringAssert.DoesNotContain("Old.storekit", again);
        }

        [Test]
        public void WithConfiguration_NeedsALaunchAction()
        {
            Assert.IsNull(IosStoreKit.WithConfiguration("<Scheme>\n</Scheme>\n", "Game.storekit"));
        }

        [Test]
        public void Products_ReadsEveryKindOfProduct()
        {
            var products = IosStoreKit.Products(StoreKitJson);

            CollectionAssert.AreEquivalent(new Dictionary<string, string>
            {
                { "coin_small", "Consumable" }, { "no_ads", "NonConsumable" }, { "sub_hopper", "RecurringSubscription" },
            }, products);
        }

        [Test]
        public void Check_FindsNothingWhenTheFileMatchesTheCatalog()
        {
            var findings = Check(StoreKitJson,
                Product("coin_small", ProductKind.Consumable),
                Product("remove_ads", ProductKind.NonConsumable, appleAppStoreId: "no_ads"),
                Product("sub_hopper", ProductKind.Subscription),
                Product("monthly_pass", ProductKind.Subscription, monthly: true));

            CollectionAssert.IsEmpty(findings, "the Apple App Store id is used, and a monthly product is not sold there");
        }

        [Test]
        public void Check_WarnsAboutMissingAndDifferentProducts()
        {
            var findings = Check(StoreKitJson,
                Product("coin_large", ProductKind.Consumable),
                Product("no_ads", ProductKind.Consumable));

            Assert.AreEqual(2, findings.Count);
            Assert.IsTrue(findings.All(f => !f.IsError));
            StringAssert.Contains("coin_large is in the Product Catalog but not in the StoreKit configuration", findings[0].Message);
            StringAssert.Contains("no_ads is Consumable in the Product Catalog but NonConsumable", findings[1].Message);
        }

        [Test]
        public void Check_StopsTheBuildWhenTheFileIsMissingOrBroken()
        {
            var missing = IosStoreKit.Check(_root, "StoreKit/None.storekit", null);
            var broken = Check("not json");
            var empty = Check("{\"identifier\":\"X\"}");

            Assert.IsTrue(missing.Single().IsError);
            Assert.IsTrue(broken.Single().IsError);
            Assert.IsTrue(empty.Single().IsError, "a JSON file without a StoreKit version is not a StoreKit configuration");
        }

        [Test]
        public void Check_IsEmptyWithoutAFile()
        {
            CollectionAssert.IsEmpty(IosStoreKit.Check(_root, " ", new[] { Product("coin_small", ProductKind.Consumable) }));
        }
    }
}
