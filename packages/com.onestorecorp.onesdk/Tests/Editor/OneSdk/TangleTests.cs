using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class TangleTests
    {
        const string Key = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA0123456789abcdefghijklmnopqrstuvwxyz+/=";
        const string PlayKey = "test-google-play-public-key-not-a-real-key";

        // Stand-in for a generated class; the provider only cares about the static Key() method.
        static class FakeTangle
        {
            public static string Key() => "FROM_TANGLE";
        }

        static class TangleWithoutKey
        {
            public static int Other() => 1;
        }

        /// <summary>Reads the payload back out of the generated source, as the compiled Key() would.</summary>
        static string Restore(string source)
        {
            var data = Convert.FromBase64String(Regex.Match(source, @"FromBase64String\(""([^""]*)""\)").Groups[1].Value);
            var order = Regex.Match(source, @"order = new int\[\] \{ ([^}]*) \}").Groups[1].Value.Split(',').Select(s => int.Parse(s.Trim())).ToArray();
            var xor = int.Parse(Regex.Match(source, @"const int key = (\d+);").Groups[1].Value);
            return KeyObfuscator.Deobfuscate(data, order, xor);
        }

        [TestCase(LicenseKeyProvider.OneStoreTangleClassName, Key)]
        [TestCase(LicenseKeyProvider.GooglePlayTangleClassName, PlayKey)]
        public void EachStoreGetsItsOwnClassThatHidesAndRestoresItsKey(string className, string key)
        {
            var source = TangleGenerator.BuildSource(className, key);

            StringAssert.Contains($"namespace {LicenseKeyProvider.TangleNamespace}", source);
            StringAssert.Contains($"public static class {className}", source);
            StringAssert.Contains($"public static string {LicenseKeyProvider.TangleKeyMethod}()", source);
            StringAssert.Contains("[Preserve]", source);
            StringAssert.DoesNotContain(key, source);
            Assert.AreEqual(key, Restore(source));
            Assert.AreEqual(TangleGenerator.OutputFolder + "/" + className + ".cs", TangleGenerator.OutputPath(className));
        }

        [Test]
        public void AKeyCompilesIntoTheEditorAndItsOwnStoresPlayerOnly()
        {
            var oneStore = TangleGenerator.BuildSource(LicenseKeyProvider.OneStoreTangleClassName, Key);
            var googlePlay = TangleGenerator.BuildSource(LicenseKeyProvider.GooglePlayTangleClassName, PlayKey);

            StringAssert.StartsWith("#if UNITY_EDITOR || !" + StoreSelection.GooglePlayDefine,
                oneStore.Split('\n').First(l => l.StartsWith("#if")));
            StringAssert.StartsWith("#if UNITY_EDITOR || " + StoreSelection.GooglePlayDefine,
                googlePlay.Split('\n').First(l => l.StartsWith("#if")));
            StringAssert.EndsWith("#endif\n", oneStore);
            StringAssert.EndsWith("#endif\n", googlePlay);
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
            // Only meaningful in a project without generated tangle classes; once the developer has obfuscated a key
            // the class exists by design, so the test is inconclusive rather than failing.
            LicenseKeyProvider.Reset();
            Assume.That(LicenseKeyProvider.FindTangleType(LicenseKeyProvider.OneStoreTangleClassName), Is.Null, "a generated OneStoreTangle is compiled into this project");
            Assume.That(LicenseKeyProvider.FindTangleType(LicenseKeyProvider.GooglePlayTangleClassName), Is.Null, "a generated GooglePlayTangle is compiled into this project");
            Assert.IsNull(LicenseKeyProvider.Load());
            Assert.IsNull(LicenseKeyProvider.LoadGooglePlay());
        }
    }
}
