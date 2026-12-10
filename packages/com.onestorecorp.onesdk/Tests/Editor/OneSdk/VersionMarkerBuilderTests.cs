using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class VersionMarkerBuilderTests
    {
        [Test]
        public void WritesPluginVersionModulesAndOneLinePerJavaSdk()
        {
            var result = VersionMarkerBuilder.Build("2.0.0-preview.1", new[] { "common", "purchasing", "licensing" },
                new[] { "com.onestorecorp.onesdk:onesdk-bom:0.1.0", "com.onestorecorp.onesdk:onesdk-purchase-onestore:0.1.0" });

            StringAssert.StartsWith(VersionMarkerBuilder.Header + "\n", result);
            StringAssert.Contains("onesdk.unity.plugin=2.0.0-preview.1\n", result);
            StringAssert.Contains("onesdk.unity.modules=common,purchasing,licensing\n", result);
            StringAssert.Contains("onesdk.bom=0.1.0\n", result);
            StringAssert.Contains("onesdk.purchase.onestore=0.1.0\n", result);
        }

        [Test]
        public void DisabledModuleIsAbsent()
        {
            var result = VersionMarkerBuilder.Build("2.0.0", new[] { "common", "purchasing" },
                new[] { "com.onestorecorp.onesdk:onesdk-bom:0.1.0" });

            StringAssert.DoesNotContain("licensing", result);
        }

        [Test]
        public void UnknownPluginVersionIsMarkedInsteadOfEmpty()
        {
            StringAssert.Contains("onesdk.unity.plugin=unknown\n", VersionMarkerBuilder.Build(null, null, null));
        }

        [Test]
        public void ModulesLineIsOmittedWhenThereIsNoModule()
        {
            StringAssert.DoesNotContain(VersionMarkerBuilder.ModulesKey, VersionMarkerBuilder.Build("2.0.0", new string[0], null));
        }

        [Test]
        public void MalformedCoordinatesAreSkipped()
        {
            var result = VersionMarkerBuilder.Build("2.0.0", null, new[] { "com.onestorecorp.onesdk:onesdk-bom", "a:b:", ":b:1", "com.onestorecorp.onesdk:onesdk-bom:0.1.0" });

            Assert.AreEqual(1, result.Split('\n').Count(line => line.StartsWith("onesdk.") && !line.StartsWith("onesdk.unity.")));
            StringAssert.Contains("onesdk.bom=0.1.0\n", result);
        }

        [Test]
        public void InlineFormCarriesTheSameKeysOnOneLine()
        {
            var inline = VersionMarkerBuilder.BuildInline("2.0.0", new[] { "common", "purchasing" },
                new[] { "com.onestorecorp.onesdk:onesdk-bom:0.1.0" });

            Assert.AreEqual("onesdk.unity.plugin=2.0.0;onesdk.unity.modules=common,purchasing;onesdk.bom=0.1.0", inline);
            Assert.AreEqual(1, inline.Split('\n').Length);
        }

        [Test]
        public void DuplicateCoordinatesAreWrittenOnce()
        {
            var result = VersionMarkerBuilder.Build("2.0.0", new[] { "common", "common" },
                new[] { "com.onestorecorp.onesdk:onesdk-bom:0.1.0", " com.onestorecorp.onesdk:onesdk-bom:0.1.0 " });

            StringAssert.Contains("onesdk.unity.modules=common\n", result);
            Assert.AreEqual(1, result.Split('\n').Count(line => line.StartsWith("onesdk.") && !line.StartsWith("onesdk.unity.")));
        }
    }
}
