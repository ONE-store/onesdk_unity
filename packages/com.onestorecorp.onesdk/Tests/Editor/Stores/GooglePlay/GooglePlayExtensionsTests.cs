using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class GooglePlayExtensionsTests
    {
        /// <summary>Records the Google Play-only calls.</summary>
        sealed class FakeNativeGooglePlay : INativeGooglePlay
        {
            public readonly List<string> Calls = new List<string>();
            public bool GooglePlay = true;

            public bool HasGooglePlayExtensions => GooglePlay;
            public string ObfuscatedAccountId(PurchaseData purchase) { Calls.Add("obfuscatedAccountId " + purchase.PurchaseToken); return "account-hash"; }
            public string ObfuscatedProfileId(PurchaseData purchase) { Calls.Add("obfuscatedProfileId " + purchase.PurchaseToken); return null; }
        }

        FakeNativeGooglePlay _native;

        [SetUp]
        public void SetUp()
        {
            _native = new FakeNativeGooglePlay();
            GooglePlayNative.Instance = _native;
        }

        [TearDown]
        public void TearDown() => GooglePlayNative.Instance = null;

        static PurchaseData Bought() => new PurchaseData { ProductId = "premium", ProductType = ProductType.Subs, PurchaseToken = "token-p" };

        [Test]
        public void TheEditorStoreAnswersWhileTheEditorBuildsForGooglePlay()
        {
            GooglePlayNative.Instance = null;
            var extensions = OneSdk.Purchase.GetExtensions<GooglePlayExtensions>();
            Assert.AreEqual(OneSdkProducts.CurrentStore == ProductStore.GooglePlay, extensions != null,
                "EditorStore answers the Google Play extensions only while the editor builds for Google Play");
        }

        [Test]
        public void GooglePlayExtensionsAreNullForAnotherStore()
        {
            _native.GooglePlay = false;
            Assert.IsNull(OneSdk.Purchase.GetExtensions<GooglePlayExtensions>());
        }

        [Test]
        public void CallsAreForwarded()
        {
            var play = OneSdk.Purchase.GetExtensions<GooglePlayExtensions>();

            Assert.AreEqual("account-hash", play.ObfuscatedAccountId(Bought()));
            Assert.IsNull(play.ObfuscatedProfileId(Bought()));

            CollectionAssert.AreEqual(new[]
            {
                "obfuscatedAccountId token-p",
                "obfuscatedProfileId token-p",
            }, _native.Calls);
        }

        [Test]
        public void AMissingPurchaseThrows()
        {
            var play = OneSdk.Purchase.GetExtensions<GooglePlayExtensions>();
            Assert.Throws<ArgumentNullException>(() => play.ObfuscatedAccountId(null));
            Assert.Throws<ArgumentNullException>(() => play.ObfuscatedProfileId(null));
        }

        [Test]
        public void ExtensionsOfTheOtherStoreAreNotInThisBuild()
        {
            Assert.IsNull(Type.GetType("OneStoreCorp.Sdk.Purchase.OneStoreExtensions, OneStoreCorp.Sdk.Purchase.OneStore"),
                "a Google Play build must not contain the ONE store assembly");
        }
    }
}
