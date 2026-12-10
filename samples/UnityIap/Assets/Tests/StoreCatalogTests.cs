using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStore.Generated;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The Unity IAP catalog JSON is the single source of products. OneStoreProducts.cs mirrors its IDs by hand, and the ONE
    /// store settings asset keeps only what the catalog cannot say: which products are ONE store monthly products. If either
    /// drifts from the catalog, the shop would sell IDs the store does not know or buy a monthly product as a plain subscription.
    /// Reads the files as text so this assembly needs neither Unity IAP nor the ONE store purchasing assembly.
    /// </summary>
    public class StoreCatalogTests
    {
        const string CatalogPath = "Assets/Resources/IAPProductCatalog.json";
        const string SettingsPath = "Assets/Resources/OneStorePurchasingSettings.asset";

        static string[] CatalogIds() =>
            Regex.Matches(File.ReadAllText(CatalogPath), "\"id\":\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();

        static string[] MonthlyIds() =>
            Regex.Match(File.ReadAllText(SettingsPath), @"monthlyProductIds:\s*\n((?:\s*-\s*\S+\s*\n?)*)").Groups[1].Value
                .Split('\n').Select(line => line.Trim().TrimStart('-').Trim()).Where(id => id.Length > 0).ToArray();

        [Test]
        public void ConstantsMatchTheCatalogInOrder()
        {
            CollectionAssert.AreEqual(CatalogIds(), OneStoreProducts.All);
        }

        [Test]
        public void OnlyA500IsMonthlyAndItIsASubscriptionInTheCatalog()
        {
            CollectionAssert.AreEqual(new[] { OneStoreProducts.A500 }, MonthlyIds());
            // ONE store Overrides allows Monthly only on Subscription products (ProductType 2); the build fails otherwise.
            StringAssert.Contains("\"id\":\"a500\",\"type\":2,", File.ReadAllText(CatalogPath));
        }

        [Test]
        public void CatalogHasFiveCoinPacksFourSubscriptionsAndOneMonthlyProduct()
        {
            Assert.AreEqual(5, OneStoreProducts.All.Count(id => id.StartsWith("coin_pack_")));
            Assert.AreEqual(4, OneStoreProducts.All.Count(id => id.StartsWith("sub_char_")));
            Assert.AreEqual(1, OneStoreProducts.All.Count(id => id == OneStoreProducts.A500), "the monthly (legacy auto) test product");
            Assert.AreEqual(10, OneStoreProducts.All.Length);
        }

        [Test]
        public void EveryProductHasKoreanAndEnglishTitles()
        {
            var json = File.ReadAllText(CatalogPath);
            // 21 = en_US (defaultDescription), 46 = ko_KR (descriptions[]) in Unity IAP 5.4's TranslationLocale.
            Assert.AreEqual(10, Regex.Matches(json, "\"googleLocale\":21,\"title\":\"[^\"]+\"").Count, "en_US titles");
            Assert.AreEqual(10, Regex.Matches(json, "\"googleLocale\":46,\"title\":\"[^\"]+\"").Count, "ko_KR titles");
        }

        [Test]
        public void CodelessAutoInitializationIsOff()
        {
            // Codeless IAP would initialize before OneStorePurchasing.Register() runs; the game registers the store itself.
            StringAssert.Contains("\"enableCodelessAutoInitialization\":false", File.ReadAllText(CatalogPath));
        }
    }
}
