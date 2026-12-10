using System.Collections.Generic;
using NUnit.Framework;
using OneStore.Generated;
using Sample.Game.Core;
using Sample.Game.Shop;
using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Tests
{
    /// <summary>
    /// A coin pack pays out exactly once. These pin the ledger and the payout rule without a store or a scene.
    /// </summary>
    public class CoinGrantTests
    {
        static readonly List<StoreProduct> Products = new List<StoreProduct>
        {
            new StoreProduct { Id = OneStoreProducts.CoinPackStarter, Coins = 1000 },
            new StoreProduct { Id = OneStoreProducts.CoinPackSmall, Coins = 3200 },
            new StoreProduct { Id = OneStoreProducts.SubCharHopper, IsSubscription = true },
        };

        [SetUp]
        [TearDown]
        public void ClearLedger()
        {
            GameSave.CoinGrants = string.Empty;
        }

        [Test]
        public void ANewCoinPackPaysItsAmount()
        {
            var result = new PurchaseResult(OneStoreProducts.CoinPackSmall, "tok-1", isSubscription: false, isRestored: false);
            Assert.AreEqual(3200, CoinPurchaseHandler.Decide(result, Products, alreadyGranted: false));
        }

        [Test]
        public void AnAlreadyPaidTokenPaysNothingButStillConfirms()
        {
            var result = new PurchaseResult(OneStoreProducts.CoinPackSmall, "tok-1", false, isRestored: true);
            Assert.AreEqual(0, CoinPurchaseHandler.Decide(result, Products, alreadyGranted: true));
        }

        [Test]
        public void SubscriptionsAndUnknownProductsAreNotThisHandlersBusiness()
        {
            Assert.AreEqual(-1, CoinPurchaseHandler.Decide(new PurchaseResult(OneStoreProducts.SubCharHopper, "t", true, false), Products, false));
            Assert.AreEqual(-1, CoinPurchaseHandler.Decide(new PurchaseResult("coin_pack_unknown", "t", false, false), Products, false));
        }

        [Test]
        public void TheLedgerRoundTripsAndRemoves()
        {
            CoinGrantLedger.Record("SANDBOX-1", 1000);
            CoinGrantLedger.Record("SANDBOX-2", 3200);

            Assert.IsTrue(CoinGrantLedger.Contains("SANDBOX-1"));
            Assert.IsTrue(CoinGrantLedger.Contains("SANDBOX-2"));
            Assert.AreEqual(2, CoinGrantLedger.All().Count);

            CoinGrantLedger.Remove("SANDBOX-1");

            Assert.IsFalse(CoinGrantLedger.Contains("SANDBOX-1"));
            Assert.IsTrue(CoinGrantLedger.Contains("SANDBOX-2"));
            Assert.AreEqual("SANDBOX-2=3200", GameSave.CoinGrants);
        }

        [Test]
        public void RecordingTheSameTokenTwiceKeepsOneEntry()
        {
            CoinGrantLedger.Record("tok", 1000);
            CoinGrantLedger.Record("tok", 1000);
            Assert.AreEqual(1, CoinGrantLedger.All().Count);
        }

        [Test]
        public void GarbageInTheSaveIsIgnored()
        {
            GameSave.CoinGrants = "broken;=5;tok=abc;good=7";
            Assert.IsTrue(CoinGrantLedger.Contains("good"));
            Assert.IsFalse(CoinGrantLedger.Contains("tok"));
            Assert.AreEqual(1, CoinGrantLedger.All().Count);
        }
    }
}
