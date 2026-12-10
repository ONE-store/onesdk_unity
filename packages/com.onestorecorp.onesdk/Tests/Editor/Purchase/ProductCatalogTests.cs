using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using OneStoreCorp.Sdk.Editor;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkProductsTests
    {
        OneSdkProducts _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct { id = "coin_small", kind = ProductKind.Consumable },
                new OneSdkProduct { id = "no_ads", kind = ProductKind.NonConsumable },
                new OneSdkProduct { id = "sub_cat", kind = ProductKind.Subscription, googlePlayId = "sub_cat_play", appleAppStoreId = "sub.cat.ios" },
                new OneSdkProduct { id = "monthly_pass", kind = ProductKind.Subscription, oneStoreMonthly = true },
                new OneSdkProduct { id = "coin_big", kind = ProductKind.Consumable, oneStoreId = " coin_big_os " },
                new OneSdkProduct { id = "  ", kind = ProductKind.Consumable },
                new OneSdkProduct { id = "coin_small", kind = ProductKind.Consumable },
            });
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_catalog);

        // ProductStore is internal, so the public test methods below take it as object.
#pragma warning disable 618 // Auto is obsolete for new products; existing monthly products are still queried with it.
        [TestCase(ProductKind.Consumable, false, ProductStore.OneStore, ProductType.Inapp)]
        [TestCase(ProductKind.NonConsumable, false, ProductStore.OneStore, ProductType.Inapp)]
        [TestCase(ProductKind.Subscription, false, ProductStore.OneStore, ProductType.Subs)]
        [TestCase(ProductKind.Subscription, true, ProductStore.OneStore, ProductType.Auto)]
        [TestCase(ProductKind.Subscription, true, ProductStore.GooglePlay, ProductType.Subs)]
        [TestCase(ProductKind.Consumable, true, ProductStore.OneStore, ProductType.Inapp)]
        [TestCase(ProductKind.Consumable, false, ProductStore.AppleAppStore, ProductType.Inapp)]
        [TestCase(ProductKind.Subscription, false, ProductStore.AppleAppStore, ProductType.Subs)]
        [TestCase(ProductKind.Subscription, true, ProductStore.AppleAppStore, ProductType.Auto)]
        public void KindAndMonthlyMapToProductType(ProductKind kind, bool monthly, object store, ProductType expected)
        {
            Assert.AreEqual(expected, new OneSdkProduct { id = "x", kind = kind, oneStoreMonthly = monthly }.TypeFor((ProductStore)store));
        }
#pragma warning restore 618

        [Test]
        public void StoreIdFallsBackToTheCommonId()
        {
            var product = new OneSdkProduct { id = " base ", oneStoreId = "os", googlePlayId = "" };
            Assert.AreEqual("os", product.StoreIdFor(ProductStore.OneStore));
            Assert.AreEqual("base", product.StoreIdFor(ProductStore.GooglePlay), "an empty store id uses the common id, trimmed");
            Assert.AreEqual("base", product.StoreIdFor(ProductStore.AppleAppStore), "a missing Apple App Store id uses the common id");
            Assert.AreEqual(string.Empty, new OneSdkProduct().StoreIdFor(ProductStore.OneStore));
        }

        [TestCase(ProductStore.OneStore, "", "base")]
        [TestCase(ProductStore.OneStore, " os ", "os")]
        [TestCase(ProductStore.GooglePlay, "", "base")]
        [TestCase(ProductStore.GooglePlay, " gp ", "gp")]
        [TestCase(ProductStore.AppleAppStore, "", "base")]
        [TestCase(ProductStore.AppleAppStore, " com.game.ios ", "com.game.ios")]
        public void EachStoreUsesItsOwnIdOrTheCommonOne(object storeCase, string storeId, string expected)
        {
            var store = (ProductStore)storeCase;
            var product = new OneSdkProduct { id = "base", oneStoreId = "other_os", googlePlayId = "other_gp", appleAppStoreId = "other_ios" };
            switch (store)
            {
                case ProductStore.OneStore: product.oneStoreId = storeId; break;
                case ProductStore.GooglePlay: product.googlePlayId = storeId; break;
                default: product.appleAppStoreId = storeId; break;
            }

            Assert.AreEqual(expected, product.StoreIdFor(store));
        }

        [Test]
        public void StoreProductIdFollowsThisBuildsStore()
        {
            var product = new OneSdkProduct { id = "base", oneStoreId = "os", googlePlayId = "gp", appleAppStoreId = "ios" };
#if UNITY_IOS
            Assert.AreEqual(ProductStore.AppleAppStore, OneSdkProducts.CurrentStore);
            Assert.AreEqual("ios", product.StoreProductId);
#elif ONESDK_STORE_GOOGLEPLAY
            Assert.AreEqual(ProductStore.GooglePlay, OneSdkProducts.CurrentStore);
            Assert.AreEqual("gp", product.StoreProductId);
#else
            Assert.AreEqual(ProductStore.OneStore, OneSdkProducts.CurrentStore);
            Assert.AreEqual("os", product.StoreProductId);
#endif
        }

        [Test]
        public void IdsPerTypeInOneStore()
        {
            CollectionAssert.AreEqual(new[] { "coin_small", "no_ads", "coin_big_os" }, _catalog.Ids(ProductType.Inapp, ProductStore.OneStore),
                "this store's ids, in order, without empty and repeated ids");
            CollectionAssert.AreEqual(new[] { "sub_cat" }, _catalog.Ids(ProductType.Subs, ProductStore.OneStore));
#pragma warning disable 618
            CollectionAssert.AreEqual(new[] { "monthly_pass" }, _catalog.Ids(ProductType.Auto, ProductStore.OneStore));
#pragma warning restore 618
        }

        [Test]
        public void GooglePlayQueriesMonthlyProductsAsSubscriptions()
        {
            CollectionAssert.AreEqual(new[] { "coin_small", "no_ads", "coin_big" }, _catalog.Ids(ProductType.Inapp, ProductStore.GooglePlay));
            CollectionAssert.AreEqual(new[] { "sub_cat_play", "monthly_pass" }, _catalog.Ids(ProductType.Subs, ProductStore.GooglePlay));
#pragma warning disable 618
            CollectionAssert.IsEmpty(_catalog.Ids(ProductType.Auto, ProductStore.GooglePlay));
#pragma warning restore 618
            Assert.AreEqual("monthly_pass", _catalog.Find("monthly_pass", ProductStore.GooglePlay).id);
        }

        [Test]
        public void AppStoreLeavesOutMonthlyProducts()
        {
            CollectionAssert.AreEqual(new[] { "coin_small", "no_ads", "coin_big" }, _catalog.Ids(ProductType.Inapp, ProductStore.AppleAppStore));
            CollectionAssert.AreEqual(new[] { "sub.cat.ios" }, _catalog.Ids(ProductType.Subs, ProductStore.AppleAppStore),
                "the Apple App Store id, and no monthly product");
#pragma warning disable 618
            CollectionAssert.IsEmpty(_catalog.Ids(ProductType.Auto, ProductStore.AppleAppStore));
#pragma warning restore 618
            Assert.IsNull(_catalog.Find("monthly_pass", ProductStore.AppleAppStore), "the Apple App Store does not sell monthly products");
            Assert.AreEqual("monthly_pass", _catalog.Find("monthly_pass", ProductStore.OneStore).id);
            Assert.AreEqual("sub_cat", _catalog.Find("sub.cat.ios", ProductStore.AppleAppStore).id);
            Assert.IsNull(_catalog.Find("sub_cat", ProductStore.AppleAppStore), "the Apple App Store id replaces the common id");
            Assert.IsNull(_catalog.Find("sub.cat.ios", ProductStore.OneStore));
            Assert.AreEqual("coin_big", _catalog.Find("coin_big", ProductStore.AppleAppStore).id, "a ONE store id does not apply to the Apple App Store");
        }

        [Test]
        public void FindMatchesThisStoresId()
        {
            Assert.AreEqual("sub_cat", _catalog.Find("sub_cat_play", ProductStore.GooglePlay).id);
            Assert.IsNull(_catalog.Find("sub_cat_play", ProductStore.OneStore));
            Assert.AreEqual("coin_big", _catalog.Find("coin_big_os", ProductStore.OneStore).id);
            Assert.IsNull(_catalog.Find("coin_big_os", ProductStore.GooglePlay));
            Assert.IsNull(_catalog.Find(null, ProductStore.OneStore));
            Assert.IsNull(_catalog.Find("unknown", ProductStore.OneStore));
        }

        [Test]
        public void IsConsumableOnlyForConsumables()
        {
            Assert.IsTrue(_catalog.IsConsumable("coin_small"));
            Assert.IsFalse(_catalog.IsConsumable("no_ads"));
            Assert.IsFalse(_catalog.IsConsumable("unknown"));
            Assert.IsFalse(_catalog.IsConsumable(null));
        }

        [Test]
        public void DescriptionFallsBackToTheLanguageThenTheDefault()
        {
            var product = new OneSdkProduct
            {
                id = "coin",
                defaultDescription = new ProductDescription { locale = "en-US", title = "Coins" },
                translations =
                {
                    new ProductDescription { locale = "ko-KR", title = "코인" },
                    new ProductDescription { locale = "pt-BR", title = "Moedas (BR)" },
                    new ProductDescription { locale = "pt-PT", title = "Moedas (PT)" },
                },
            };

            Assert.AreEqual("코인", product.Description("ko-KR").title);
            Assert.AreEqual("코인", product.Description("ko_kr").title, "underscore and case do not matter");
            Assert.AreEqual("코인", product.Description("ko").title, "same language in another region");
            Assert.AreEqual("Moedas (PT)", product.Description("pt-PT").title, "an exact match wins over the first of the language");
            Assert.AreEqual("Moedas (BR)", product.Description("pt-AO").title);
            Assert.AreEqual("Coins", product.Description("en-GB").title);
            Assert.AreEqual("Coins", product.Description("ja-JP").title);
            Assert.AreEqual("Coins", product.Description(null).title);
            Assert.IsNotNull(new OneSdkProduct { defaultDescription = null }.Description("ko-KR"));
        }

        [Test]
        public void PayoutsAreNeverNull()
        {
            Assert.IsEmpty(new OneSdkProduct { payouts = null }.Payouts);
            var product = new OneSdkProduct { payouts = { new ProductPayout { type = PayoutType.Currency, subtype = "coins", quantity = 100 } } };
            Assert.AreEqual(100, product.Payouts[0].quantity);
        }
    }

    public class ProductCatalogJsonTests
    {
        const string UnityCatalog = @"{
  ""enableCodelessAutoInitialization"": true,
  ""products"": [
    { ""id"": ""coin_small"", ""type"": 0, ""storeIDs"": [],
      ""defaultDescription"": { ""googleLocale"": 21, ""title"": ""Coins"", ""description"": ""A few coins"" },
      ""descriptions"": [ { ""googleLocale"": 46, ""title"": ""\\uCF54\\uC778"", ""description"": """" } ],
      ""payouts"": [ { ""t"": ""Currency"", ""st"": ""coins"", ""q"": 100.0, ""d"": """" }, { ""t"": ""Bundle"", ""st"": ""x"", ""q"": 0.0, ""d"": """" } ] },
    { ""id"": ""no_ads"", ""type"": 1, ""storeIDs"": [ { ""store"": ""OneStore"", ""id"": ""no_ads_os"" } ] },
    { ""id"": ""sub_cat"", ""type"": 2, ""storeIDs"": [
        { ""store"": ""GooglePlay"", ""id"": ""sub_cat_play"" }, { ""store"": ""AppleAppStore"", ""id"": ""sub_cat_ios"" } ] },
    { ""id"": """", ""type"": 0 },
    { ""id"": ""weird"", ""type"": 7 }
  ]
}";

        [Test]
        public void OurFormatRoundTrips()
        {
            var products = new List<OneSdkProduct>
            {
                new OneSdkProduct
                {
                    id = "coin_small", kind = ProductKind.Consumable, oneStoreId = "", googlePlayId = "", appleAppStoreId = "",
                    defaultDescription = new ProductDescription { locale = "en-US", title = "Coins", description = "100 coins" },
                    translations = { new ProductDescription { locale = "ko-KR", title = "코인", description = "코인 100개" } },
                    payouts = { new ProductPayout { type = PayoutType.Currency, subtype = "coins", quantity = 100, data = "{}" } },
                },
                new OneSdkProduct { id = "sub_cat", kind = ProductKind.Subscription, oneStoreId = "", googlePlayId = "sub_cat_play", appleAppStoreId = "sub.cat.ios" },
                new OneSdkProduct { id = "monthly_pass", kind = ProductKind.Subscription, oneStoreId = "monthly_os", oneStoreMonthly = true, googlePlayId = "", appleAppStoreId = "" },
            };

            var json = ProductCatalogJson.ToJson(products);
            StringAssert.Contains("\"kind\": \"Subscription\"", json, "the kind is written by name");
            StringAssert.Contains("\"appleAppStoreId\": \"sub.cat.ios\"", json, "the Apple App Store id is written");
            StringAssert.Contains("\"type\": \"Currency\"", json, "the payout type is written by name");

            var parsed = ProductCatalogJson.Parse(json);
            Assert.AreEqual(ProductCatalogJson.Format.OneSdk, parsed.Format);
            CollectionAssert.IsEmpty(parsed.Skipped);
            CollectionAssert.AreEqual(products.Select(JsonUtility.ToJson), parsed.Products.Select(JsonUtility.ToJson));
        }

        [Test]
        public void OurFormatReadsTheDocExampleAndSkipsBadEntries()
        {
            var parsed = ProductCatalogJson.Parse(@"{ ""products"": [
  { ""id"": ""coin_pack_small"", ""kind"": ""Consumable"" },
  { ""id"": ""sub_char_cat"", ""kind"": ""subscription"", ""googlePlayId"": ""sub_char_cat_play"" },
  { ""id"": ""old_monthly"", ""kind"": ""Monthly"" },
  { ""id"": ""bad_kind"", ""kind"": ""Bundle"" },
  { ""id"": ""number_kind"", ""kind"": ""2"" },
  { ""kind"": ""Consumable"" }
] }");

            Assert.AreEqual(ProductCatalogJson.Format.OneSdk, parsed.Format);
            Assert.AreEqual("coin_pack_small:Consumable:null:null:null|sub_char_cat:Subscription:null:sub_char_cat_play:null", Describe(parsed.Products),
                "a file without appleAppStoreId still loads, with no Apple App Store id");
            Assert.AreEqual(4, parsed.Skipped.Count, "Monthly is no kind: it is a Subscription with oneStoreMonthly");
            Assert.AreEqual("en-US", parsed.Products[0].defaultDescription.locale, "a missing description gets the default language");
        }

        [Test]
        public void UnityCatalogIsImportedWithStoreIdsTitlesAndPayouts()
        {
            var parsed = ProductCatalogJson.Parse(UnityCatalog);

            Assert.AreEqual(ProductCatalogJson.Format.UnityIap, parsed.Format);
            Assert.AreEqual("coin_small:Consumable:null:null:null|no_ads:NonConsumable:no_ads_os:null:null|sub_cat:Subscription:null:sub_cat_play:sub_cat_ios",
                Describe(parsed.Products), "AppleAppStore is the Apple App Store id");
            Assert.AreEqual(2, parsed.Skipped.Count, "no id, unknown type");

            var coins = parsed.Products[0];
            Assert.AreEqual("en-US", coins.defaultDescription.locale, "googleLocale 21 is en_US");
            Assert.AreEqual("Coins", coins.defaultDescription.title);
            Assert.AreEqual("ko-KR", coins.translations[0].locale, "googleLocale 46 is ko_KR");
            Assert.AreEqual("코인", coins.translations[0].title, "Unity's \\uXXXX text is decoded");
            Assert.AreEqual(PayoutType.Currency, coins.payouts[0].type);
            Assert.AreEqual("coins", coins.payouts[0].subtype);
            Assert.AreEqual(100, coins.payouts[0].quantity);
            Assert.AreEqual(PayoutType.Other, coins.payouts[1].type, "an unknown payout type is Other");
        }

        [Test]
        public void NotJsonIsAFormatException()
        {
            Assert.Throws<FormatException>(() => ProductCatalogJson.Parse(""));
            Assert.Throws<FormatException>(() => ProductCatalogJson.Parse("<<<<<<< HEAD"));
        }

        [Test]
        public void MergeUpdatesByIdAndNeverClears()
        {
            var target = new List<OneSdkProduct>
            {
                new OneSdkProduct
                {
                    id = "coin_small", kind = ProductKind.Consumable,
                    defaultDescription = new ProductDescription { locale = "en-US", title = "Coins", description = "A few coins" },
                    translations = { new ProductDescription { locale = "ko-KR", title = "코인" } },
                    payouts = { new ProductPayout { type = PayoutType.Currency, subtype = "coins", quantity = 100 }, new ProductPayout { type = PayoutType.Other, subtype = "x" } },
                },
                new OneSdkProduct
                {
                    id = "no_ads", kind = ProductKind.Consumable, oneStoreId = "", googlePlayId = "no_ads_play",
                    defaultDescription = new ProductDescription { title = "keep me" }, payouts = { new ProductPayout { subtype = "keep" } },
                },
                new OneSdkProduct { id = "local_only", kind = ProductKind.Consumable },
                new OneSdkProduct { id = "sub_cat", kind = ProductKind.Subscription, oneStoreMonthly = true },
            };

            var result = ProductCatalogJson.Merge(target, ProductCatalogJson.Parse(UnityCatalog).Products);

            Assert.AreEqual(0, result.Added);
            Assert.AreEqual(2, result.Updated, "no_ads: kind and ONE store id; sub_cat: Google Play and Apple App Store ids");
            Assert.AreEqual(1, result.Unchanged, "coin_small: the same values");
            Assert.AreEqual("coin_small:Consumable:null:null:null|no_ads:NonConsumable:no_ads_os:no_ads_play:null|local_only:Consumable:null:null:null"
                + "|sub_cat:Subscription:null:sub_cat_play:sub_cat_ios",
                Describe(target));
            Assert.AreEqual("keep me", target[1].defaultDescription.title, "a product without text in the file keeps its text");
            Assert.AreEqual("keep", target[1].payouts[0].subtype, "a product without payouts in the file keeps its payouts");
            Assert.IsTrue(target[3].oneStoreMonthly, "Unity IAP has no Monthly, so it stays");

            ProductCatalogJson.Merge(target, new[] { new OneSdkProduct { id = "brand_new", kind = ProductKind.NonConsumable } });
            Assert.AreEqual("brand_new", target[4].id);
            Assert.AreEqual(string.Empty, target[4].oneStoreId, "a new product gets empty store ids, not null");
            Assert.AreEqual(string.Empty, target[4].appleAppStoreId);

            target[1].appleAppStoreId = "no_ads_ios";
            ProductCatalogJson.Merge(target, ProductCatalogJson.Parse(@"{ ""products"": [ { ""id"": ""no_ads"", ""kind"": ""NonConsumable"" } ] }").Products);
            Assert.AreEqual("no_ads_ios", target[1].appleAppStoreId, "a file without appleAppStoreId keeps the Apple App Store id");
        }

        [Test]
        public void ChecksFindEmptyAndRepeatedIds()
        {
            var products = new[]
            {
                new OneSdkProduct { id = "a" }, new OneSdkProduct { id = "a" }, new OneSdkProduct { id = "" },
                new OneSdkProduct { id = "b", googlePlayId = "shared" }, new OneSdkProduct { id = "c", googlePlayId = "shared" },
                new OneSdkProduct { id = "d", oneStoreId = "b" },
            };

            var problems = ProductChecks.ForProducts(products);
            var text = string.Join("\n", problems.Select(p => $"{p.Index}:{p.IsError}:{p.Message}"));
            Assert.IsTrue(problems.Any(p => p.Index == 0 && p.IsError && p.Message.StartsWith("Another product uses the ID a")), text);
            Assert.IsFalse(problems.Any(p => p.Message.Contains("ONE store Product ID a")), "a repeated product id is not reported again as a store id: " + text);
            Assert.IsTrue(problems.Any(p => p.Index == 2 && !p.IsError && p.Message.StartsWith("This product has no ID")), text);
            Assert.IsTrue(problems.Any(p => p.Index == 3 && p.IsError && p.Message.StartsWith("c use the same Google Play Product ID shared")), text);
            Assert.IsTrue(problems.Any(p => p.Index == 5 && p.IsError && p.Message.StartsWith("b use the same ONE store Product ID b")), text);
            CollectionAssert.IsEmpty(ProductChecks.ForProducts(new[] { new OneSdkProduct { id = "a" } }));
        }

        [Test]
        public void ChecksFindAppStoreIdsAppStoreConnectRejects()
        {
            var problems = ProductChecks.ForProducts(new[]
            {
                new OneSdkProduct { id = "coin-pack", appleAppStoreId = "" },
                new OneSdkProduct { id = "coin", appleAppStoreId = " com.game.coin_100 " },
                new OneSdkProduct { id = "gem", appleAppStoreId = "com.game.gem-100" },
                new OneSdkProduct { id = "pass", appleAppStoreId = "월정액" },
            });

            var text = string.Join("\n", problems.Select(p => $"{p.Index}:{p.IsError}:{p.Message}"));
            Assert.AreEqual(2, problems.Count, "an empty Apple App Store id is not checked; letters, digits, _ and . pass: " + text);
            Assert.IsTrue(problems.All(p => !p.IsError), "Android builds do not use the Apple App Store id: " + text);
            Assert.AreEqual(2, problems[0].Index);
            Assert.AreEqual("App Store Connect does not accept the Apple App Store Product ID com.game.gem-100. Use only letters, digits, underscores (_) and periods (.).",
                problems[0].Message);
            StringAssert.StartsWith("gem has the Apple App Store Product ID com.game.gem-100, which App Store Connect does not accept.", problems[0].Summary);
            StringAssert.EndsWith("in the Product Catalog (Window > ONE store > Product Catalog).", problems[0].Summary, "the summary says where to fix it");
            Assert.AreEqual(3, problems[1].Index);
        }

        [Test]
        public void ChecksFindMonthlyThatIsNotASubscriptionAndRepeatedLanguages()
        {
            var problems = ProductChecks.ForProducts(new[]
            {
                new OneSdkProduct { id = "pass", kind = ProductKind.Consumable, oneStoreMonthly = true },
                new OneSdkProduct
                {
                    id = "coin", defaultDescription = new ProductDescription { locale = "en-US" },
                    translations = { new ProductDescription { locale = "ko-KR" }, new ProductDescription { locale = "ko_kr" } },
                },
                new OneSdkProduct { id = "monthly", kind = ProductKind.Subscription, oneStoreMonthly = true },
            });

            Assert.AreEqual(2, problems.Count, string.Join("\n", problems.Select(p => p.Message)));
            Assert.IsTrue(problems[0].IsError && problems[0].Index == 0 && problems[0].Message.StartsWith("Monthly needs a Subscription"));
            Assert.IsTrue(!problems[1].IsError && problems[1].Index == 1 && problems[1].Message.StartsWith("Two descriptions use ko_kr"));
        }

        [Test]
        public void ValidateSaysOnceWhatIsWrongWithTheCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            try
            {
                var empty = ProductChecks.Validate(catalog, true, "Assets/Resources/OneSdkProducts.asset");
                Assert.AreEqual(1, empty.Count);
                Assert.IsFalse(empty[0].IsError, "a game may pass product ids in code");
                StringAssert.StartsWith("The product catalog has no products", empty[0].Message);
                Assert.AreEqual(1, ProductChecks.Validate(null, true, null).Count);

                catalog.MutableProducts.AddRange(new[] { new OneSdkProduct { id = "a" }, new OneSdkProduct { id = "a" }, new OneSdkProduct { id = "" }, new OneSdkProduct { id = " " } });
                var findings = ProductChecks.Validate(catalog, false, "Assets/Data/OneSdkProducts.asset");
                var text = string.Join("\n", findings.Select(f => f.Message));
                Assert.AreEqual(3, findings.Count, text);
                Assert.IsTrue(findings[0].IsError && findings[0].Message.StartsWith("More than one product uses the ID a"), "errors first, once per id: " + text);
                Assert.IsTrue(findings.Any(f => !f.IsError && f.Message.StartsWith("Assets/Data/OneSdkProducts.asset is not directly in a Resources folder")), text);
                Assert.IsTrue(findings.Any(f => !f.IsError && f.Message.StartsWith("2 product(s) have no ID")), text);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void LocalesFollowUnityIapsOrder()
        {
            Assert.AreEqual(88, ProductLocales.All.Count);
            Assert.AreEqual("en-US", ProductLocales.FromUnityIndex(21));
            Assert.AreEqual("ko-KR", ProductLocales.FromUnityIndex(46));
            Assert.IsNull(ProductLocales.FromUnityIndex(88));
            Assert.AreEqual(ProductLocales.All.Count, ProductLocales.All.Select(l => l.Code).Distinct().Count(), "codes are unique");
            Assert.AreEqual("Korean · ko-KR", ProductLocales.Find("ko_kr").DisplayName);
            Assert.AreEqual("xx-YY", ProductLocales.Find("xx-YY").Code, "an unknown code is kept");
            Assert.AreEqual("af-ZA", ProductLocales.NextUnused(new[] { "en-US" }));
            Assert.AreEqual("sq-SQ", ProductLocales.NextUnused(new[] { "af_za" }));
        }

        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void PurchasePageFollowsPurchaseOrTheLicenseChecker(bool purchase, bool license, bool listed)
        {
            var settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            try
            {
                var serialized = new SerializedObject(settings);
                serialized.FindProperty(OneSdkSettings.EnableInAppPurchasingProperty).boolValue = purchase;
                serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = license;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var pages = BuildRegistry.EnabledModules(settings).Where(m => m.Section != null).ToList();
                Assert.AreEqual(listed ? 1 : 0, pages.Count, string.Join(", ", pages.Select(m => m.Id)));
                if (listed)
                {
                    Assert.AreEqual(PurchaseModule.SettingsId, pages[0].Id);
                    Assert.IsInstanceOf<PurchaseSettingsSection>(pages[0].Section);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        static string Describe(IEnumerable<OneSdkProduct> products)
            => string.Join("|", products.Select(p => $"{p.id}:{p.kind}:{p.oneStoreId ?? "null"}:{p.googlePlayId ?? "null"}:{p.appleAppStoreId ?? "null"}"));
    }
}
