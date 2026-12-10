using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneStoreTangleTests
    {
        const string Key = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA0123456789abcdefghijklmnopqrstuvwxyz+/=";

        // Stand-in for the generated class; the provider only cares about the static Key() method.
        static class FakeTangle
        {
            public static string Key() => "FROM_TANGLE";
        }

        static class TangleWithoutKey
        {
            public static int Other() => 1;
        }

        [Test]
        public void GeneratedSourceDeclaresTheExpectedTypeAndHidesThePlainKey()
        {
            var source = TangleGenerator.BuildSource(Key);

            StringAssert.Contains($"namespace {LicenseKeyProvider.TangleNamespace}", source);
            StringAssert.Contains($"public static class {LicenseKeyProvider.TangleClassName}", source);
            StringAssert.Contains($"public static string {LicenseKeyProvider.TangleKeyMethod}()", source);
            StringAssert.Contains("[Preserve]", source);
            StringAssert.DoesNotContain(Key, source);
        }

        [Test]
        public void GeneratedPayloadRestoresTheKey()
        {
            var source = TangleGenerator.BuildSource(Key);

            var data = Convert.FromBase64String(Regex.Match(source, @"FromBase64String\(""([^""]*)""\)").Groups[1].Value);
            var order = Regex.Match(source, @"order = new int\[\] \{ ([^}]*) \}").Groups[1].Value.Split(',').Select(s => int.Parse(s.Trim())).ToArray();
            var xor = int.Parse(Regex.Match(source, @"const int key = (\d+);").Groups[1].Value);

            Assert.AreEqual(Key, KeyObfuscator.Deobfuscate(data, order, xor));
        }

        [Test]
        public void ProviderReadsKeyMethodOfTheTangleType()
        {
            Assert.AreEqual("FROM_TANGLE", LicenseKeyProvider.ReadKey(typeof(FakeTangle)));
            Assert.IsNull(LicenseKeyProvider.ReadKey(typeof(TangleWithoutKey)));
            Assert.IsNull(LicenseKeyProvider.ReadKey(null));
        }

        [Test]
        public void ProviderReturnsNullWhenNoTangleIsCompiled()
        {
            // Only meaningful in a project without a generated OneStoreTangle class; once the developer has obfuscated
            // a license key the class exists by design, so the test is inconclusive rather than failing.
            LicenseKeyProvider.Reset();
            Assume.That(LicenseKeyProvider.FindTangleType(), Is.Null, "a generated OneStoreTangle is compiled into this project");
            Assert.IsNull(LicenseKeyProvider.FindTangleType());
            Assert.IsNull(LicenseKeyProvider.Load());
        }
    }
}
