using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Tests
{
    public class EditorNativeGooglePlayTests
    {
        [Test]
        public void TheObfuscatedIdsAreThoseThePurchaseWasMadeWith()
        {
            var state = new EditorStoreState();
            var googlePlay = new EditorNativeGooglePlay(state);
            var withIds = new PurchaseData { PurchaseToken = "EDITOR-TOKEN-1" };
            var without = new PurchaseData { PurchaseToken = "EDITOR-TOKEN-2" };
            state.Options[withIds.PurchaseToken] = new GooglePlayPurchaseOptions { ObfuscatedAccountId = "account-7", ObfuscatedProfileId = "profile-3" };

            Assert.IsTrue(googlePlay.HasGooglePlayExtensions);
            Assert.AreEqual("account-7", googlePlay.ObfuscatedAccountId(withIds));
            Assert.AreEqual("profile-3", googlePlay.ObfuscatedProfileId(withIds));
            Assert.IsNull(googlePlay.ObfuscatedAccountId(without));
            Assert.IsNull(googlePlay.ObfuscatedProfileId(null));
        }
    }
}
