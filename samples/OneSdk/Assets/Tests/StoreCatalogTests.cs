using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStore.Generated;

namespace Sample.Game.Tests
{
    /// <summary>
    /// ONE SDK's product catalog (OneSdkProducts.asset) is the single source of product IDs, kinds, titles and coin
    /// payouts, and its descriptions hold the shop badges. OneStoreProducts.cs (the constants the game uses, written by
    /// hand) follows it; if it drifts, the game would ask for IDs the store does not know. Reads the files as text so this assembly needs no ONE SDK assembly.
    /// </summary>
    public class StoreCatalogTests
    {
        const string ProductsPath = "Assets/Resources/OneSdkProducts.asset";

        // ProductKind as serialized: 0 Consumable, 1 NonConsumable, 2 Subscription. Monthly is oneStoreMonthly: 1.
        static (string Id, int Kind, bool Monthly)[] Products() =>
            Regex.Matches(File.ReadAllText(ProductsPath), @"- id: (\S+)\s+kind: (\d+)[\s\S]*?oneStoreMonthly: (\d)").Cast<Match>()
                .Select(m => (m.Groups[1].Value, int.Parse(m.Groups[2].Value), m.Groups[3].Value == "1")).ToArray();

        static string[] ProductListIds() => Products().Select(p => p.Id).ToArray();

        [Test]
        public void GameConstantsMatchTheProductListInOrder()
        {
            CollectionAssert.AreEqual(ProductListIds(), OneStoreProducts.All);
        }

        [Test]
        public void ListHasFiveCoinPacksFourSubscriptionsAndOneMonthlyProduct()
        {
            var products = Products();
            Assert.AreEqual(10, products.Length);
            Assert.IsTrue(products.Where(p => p.Id.StartsWith("coin_pack_")).All(p => p.Kind == 0), "coin packs are Consumable");
            Assert.AreEqual(5, products.Count(p => p.Kind == 0));
            Assert.IsTrue(products.Where(p => p.Id.StartsWith("sub_char_")).All(p => p.Kind == 2), "character passes are Subscription");
            Assert.AreEqual(5, products.Count(p => p.Kind == 2), "four passes and the monthly product");
            CollectionAssert.AreEqual(new[] { OneStoreProducts.A500 }, products.Where(p => p.Monthly).Select(p => p.Id).ToArray(), "the monthly (legacy auto) test product");
            Assert.IsTrue(products.Where(p => p.Monthly).All(p => p.Kind == 2), "Monthly is a Subscription");
        }

        [Test]
        public void EveryProductHasKoreanAndEnglishTitles()
        {
            var asset = File.ReadAllText(ProductsPath);
            Assert.AreEqual(10, Regex.Matches(asset, @"locale: en-US\s+title: \S").Count, "English titles");
            Assert.AreEqual(10, Regex.Matches(asset, @"locale: ko-KR\s+title: \S").Count, "Korean titles");
        }
    }
}
