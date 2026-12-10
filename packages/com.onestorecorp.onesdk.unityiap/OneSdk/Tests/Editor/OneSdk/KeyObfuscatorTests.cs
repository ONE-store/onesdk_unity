using System.Text;
using NUnit.Framework;

namespace OneStoreCorp.Sdk.Tests
{
    public class KeyObfuscatorTests
    {
        const string Key = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA0123456789abcdefghijklmnopqrstuvwxyz+/=";

        [Test]
        public void RoundTripRestoresTheKey()
        {
            KeyObfuscator.Obfuscate(Key, out var data, out var order, out var xor);

            Assert.AreEqual(Key, KeyObfuscator.Deobfuscate(data, order, xor));
            Assert.AreEqual(Encoding.UTF8.GetByteCount(Key), data.Length);
            Assert.GreaterOrEqual(xor, 2);
        }

        [Test]
        public void ObfuscatedBytesDoNotContainThePlainKey()
        {
            KeyObfuscator.Obfuscate(Key, out var data, out _, out _);

            var plain = Encoding.UTF8.GetBytes(Key);
            StringAssert.DoesNotContain(Key, Encoding.UTF8.GetString(data));
            Assert.AreNotEqual(plain, data);
            var samePositions = 0;
            for (var i = 0; i < data.Length; i++)
            {
                if (data[i] == plain[i]) samePositions++;
            }
            Assert.Less(samePositions, data.Length / 2);
        }

        [Test]
        public void EmptyKeyProducesEmptyPayloadAndNullOnRestore()
        {
            KeyObfuscator.Obfuscate("", out var data, out var order, out var xor);
            Assert.AreEqual(0, data.Length);
            Assert.AreEqual(0, order.Length);
            Assert.IsNull(KeyObfuscator.Deobfuscate(data, order, xor));
            Assert.IsNull(KeyObfuscator.Deobfuscate(null, null, 0));
        }

        [Test]
        public void InconsistentPayloadReturnsNull()
        {
            Assert.IsNull(KeyObfuscator.Deobfuscate(new byte[] { 1, 2 }, new[] { 0 }, 5));
            Assert.IsNull(KeyObfuscator.Deobfuscate(new byte[] { 1, 2 }, new[] { 0, 7 }, 5));
        }
    }
}
