using NUnit.Framework;
using OneStore.Generated;
using OneStoreCorp.Sdk.Purchase;
using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The store layer hands the game catalog ids and gives ONE SDK store ids. A product with its own ONE store id must
    /// come back to the game under its catalog id, or the shop cannot find its title, coins or subscription. The product
    /// here has the same own id in every store, so the tests hold whichever store this editor builds for.
    /// </summary>
    public class CatalogIdsTests
    {
        OneSdkProducts _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            JsonUtility.FromJsonOverwrite(
                "{\"products\":[" +
                "{\"id\":\"coin_pack_small\",\"kind\":0,\"oneStoreId\":\"store_coin_small\",\"googlePlayId\":\"store_coin_small\",\"appleAppStoreId\":\"store_coin_small\"}," +
                "{\"id\":\"sub_char_hopper\",\"kind\":2}" +
                "]}",
                _catalog);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void StoreIdComesBackAsTheCatalogId()
        {
            var ids = new CatalogIds(_catalog);

            Assert.IsTrue(ids.Knows("store_coin_small"));
            Assert.AreEqual("coin_pack_small", ids.ToCatalog("store_coin_small"));
            Assert.AreEqual("store_coin_small", ids.ToStore("coin_pack_small"));
        }

        [Test]
        public void ProductWithoutItsOwnStoreIdKeepsOneId()
        {
            var ids = new CatalogIds(_catalog);

            Assert.AreEqual("sub_char_hopper", ids.ToCatalog("sub_char_hopper"));
            Assert.AreEqual("sub_char_hopper", ids.ToStore("sub_char_hopper"));
        }

        [Test]
        public void IdOutsideTheCatalogPassesThrough()
        {
            var ids = new CatalogIds(_catalog);

            Assert.IsFalse(ids.Knows("removed_product"));
            Assert.AreEqual("removed_product", ids.ToCatalog("removed_product"));
            Assert.AreEqual("removed_product", ids.ToStore("removed_product"));
        }

        [Test]
        public void CatalogIdIsNotTakenForAStoreId()
        {
            // Once a product has its own store id, the store never sends the catalog id for it.
            Assert.IsFalse(new CatalogIds(_catalog).Knows("coin_pack_small"));
        }

        [Test]
        public void LogShowsTheStoreIdOnlyWhenItDiffers()
        {
            var ids = new CatalogIds(_catalog);

            Assert.AreEqual("coin_pack_small (store: store_coin_small)", ids.Describe("coin_pack_small"));
            Assert.AreEqual("sub_char_hopper", ids.Describe("sub_char_hopper"));
        }

        [Test]
        public void MissingCatalogLeavesEveryIdAlone()
        {
            var ids = new CatalogIds(null);

            Assert.IsFalse(ids.Knows("coin_pack_small"));
            Assert.AreEqual("coin_pack_small", ids.ToCatalog("coin_pack_small"));
            Assert.AreEqual("coin_pack_small", ids.ToStore("coin_pack_small"));
        }

        [Test]
        public void EveryShippedProductComesBackUnderItsCatalogId()
        {
            var ids = new CatalogIds(OneSdkProducts.Load());

            foreach (string id in OneStoreProducts.All)
            {
                Assert.AreEqual(id, ids.ToCatalog(ids.ToStore(id)), id);
#if !UNITY_IOS
                // ONE store and Google Play sell the shipped products under their catalog ids; the App Store has its own
                // (appleAppStoreId).
                Assert.AreEqual(id, ids.ToStore(id), id);
#endif
            }
        }
    }
}
