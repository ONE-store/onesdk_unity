using NUnit.Framework;
using OneStore.Generated;
using Sample.OneStore.Purchasing;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The store layer reads titles, badges (the descriptions) and coin amounts from the Product Catalog
    /// (Resources/OneSdkProducts.asset) because the store itself sends no description. These pin the values the shop will
    /// show, in both languages.
    /// </summary>
    public class CatalogExtrasTests
    {
        [Test]
        public void EveryCatalogProductHasAnEntry()
        {
            var entries = CatalogExtras.Load(korean: false);
            foreach (string id in OneStoreProducts.All)
            {
                Assert.IsTrue(entries.ContainsKey(id), id);
            }
        }

        [TestCase(OneStoreProducts.CoinPackStarter, 1000)]
        [TestCase(OneStoreProducts.CoinPackSmall, 3200)]
        [TestCase(OneStoreProducts.CoinPackMedium, 6000)]
        [TestCase(OneStoreProducts.CoinPackLarge, 14000)]
        [TestCase(OneStoreProducts.CoinPackMega, 33000)]
        public void CoinPacksCarryTheirPayout(string id, int coins)
        {
            Assert.AreEqual(coins, CatalogExtras.Load(korean: false)[id].Coins);
        }

        [TestCase(OneStoreProducts.SubCharHopper)]
        [TestCase(OneStoreProducts.SubCharAllpass)]
        public void SubscriptionsGrantNoCoins(string id)
        {
            Assert.AreEqual(0, CatalogExtras.Load(korean: false)[id].Coins);
        }

        [Test]
        public void BadgesFollowTheLanguage()
        {
            var english = CatalogExtras.Load(korean: false);
            var korean = CatalogExtras.Load(korean: true);

            Assert.AreEqual("+15% Bonus", english[OneStoreProducts.CoinPackSmall].Badge);
            Assert.AreEqual("보너스 +15%", korean[OneStoreProducts.CoinPackSmall].Badge);
            Assert.AreEqual("Best Value · +80%", english[OneStoreProducts.CoinPackMega].Badge);
            Assert.AreEqual("최고 가치 · +80%", korean[OneStoreProducts.CoinPackMega].Badge);
        }

        [Test]
        public void TitlesFollowTheLanguage()
        {
            Assert.AreEqual("Coin Pouch", CatalogExtras.Load(korean: false)[OneStoreProducts.CoinPackSmall].Title);
            Assert.AreEqual("코인 주머니", CatalogExtras.Load(korean: true)[OneStoreProducts.CoinPackSmall].Title);
        }

        [Test]
        public void ListKeepsTheCatalogOrder()
        {
            var list = CatalogExtras.LoadList(korean: false);
            var ids = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                ids[i] = list[i].Id;
            }

            CollectionAssert.AreEqual(OneStoreProducts.All, ids);
        }

        [TestCase(OneStoreProducts.CoinPackStarter, false)]
        [TestCase(OneStoreProducts.CoinPackMega, false)]
        [TestCase(OneStoreProducts.SubCharHopper, true)]
        [TestCase(OneStoreProducts.SubCharAllpass, true)]
        [TestCase(OneStoreProducts.A500, true)]
        public void ListSaysWhichProductsAreSubscriptions(string id, bool subscription)
        {
            Assert.AreEqual(subscription, CatalogExtras.Load(korean: false)[id].IsSubscription);
        }

        [Test]
        public void StarterHasNoBadgeInEitherLanguage()
        {
            Assert.AreEqual(string.Empty, CatalogExtras.Load(korean: false)[OneStoreProducts.CoinPackStarter].Badge);
            Assert.AreEqual(string.Empty, CatalogExtras.Load(korean: true)[OneStoreProducts.CoinPackStarter].Badge);
        }
    }
}
