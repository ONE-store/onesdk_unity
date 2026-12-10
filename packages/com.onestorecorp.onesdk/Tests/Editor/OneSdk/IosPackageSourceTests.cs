using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class IosPackageSourceTests
    {
        [Test]
        public void WithoutLocalFile_UsesPinnedPackage()
        {
            var source = IosPackageSource.Resolve((IDictionary<string, string>)null);

            Assert.AreEqual(IosPackageSource.DefaultUrl, source.Url);
            Assert.AreEqual(IosPackageSource.DefaultVersion, source.Version);
            Assert.IsFalse(source.Overridden);
        }

        [Test]
        public void LocalValues_TakeOverBoth()
        {
            var source = IosPackageSource.Resolve(new Dictionary<string, string>
            {
                [IosPackageSource.UrlKey] = "https://github.com/ONE-store/onesdk_ios_qa.git",
                [IosPackageSource.VersionKey] = "0.2.0-qa.10",
            });

            Assert.AreEqual("https://github.com/ONE-store/onesdk_ios_qa.git", source.Url);
            Assert.AreEqual("0.2.0-qa.10", source.Version);
            Assert.IsTrue(source.Overridden);
        }

        [Test]
        public void LocalVersionOnly_KeepsPinnedUrl()
        {
            var source = IosPackageSource.Resolve(new Dictionary<string, string> { [IosPackageSource.VersionKey] = "0.2.0-rc.11" });

            Assert.AreEqual(IosPackageSource.DefaultUrl, source.Url);
            Assert.AreEqual("0.2.0-rc.11", source.Version);
            Assert.IsTrue(source.Overridden);
        }

        [Test]
        public void BlankLocalValues_KeepDefaults()
        {
            var source = IosPackageSource.Resolve(new Dictionary<string, string>
            {
                [IosPackageSource.UrlKey] = "  ",
                [IosPackageSource.VersionKey] = "",
            });

            Assert.AreEqual(IosPackageSource.DefaultUrl, source.Url);
            Assert.AreEqual(IosPackageSource.DefaultVersion, source.Version);
            Assert.IsFalse(source.Overridden);
        }

        [Test]
        public void ParseProperties_ReadsKeysAndSkipsComments()
        {
            var properties = IosPackageSource.ParseProperties(
                "# Source of the ONE SDK Android artifacts\r\n" +
                "onesdk.repo=local\r\n" +
                "! another comment\n" +
                "\n" +
                " onesdk.ios.version = 0.2.0-rc.9 \n" +
                "no separator\n" +
                "=no key\n" +
                "onesdk.ios.version=0.2.0-rc.11\n");

            Assert.AreEqual(2, properties.Count);
            Assert.AreEqual("local", properties["onesdk.repo"]);
            Assert.AreEqual("0.2.0-rc.11", properties["onesdk.ios.version"], "a later key wins");
        }

        [Test]
        public void ParseProperties_ToleratesNull()
        {
            Assert.AreEqual(0, IosPackageSource.ParseProperties(null).Count);
        }

        [Test]
        public void ResolveFromProjectRoot_ReadsOnlyTheLocalFile()
        {
            var root = Path.Combine(Path.GetTempPath(), "onesdk-ios-source-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                Assert.IsFalse(IosPackageSource.Resolve(root).Overridden, "no file");

                File.WriteAllText(Path.Combine(root, "onesdk.properties"), "onesdk.ios.version=0.0.1\n");
                Assert.IsFalse(IosPackageSource.Resolve(root).Overridden, "the shared file does not change the iOS package");

                File.WriteAllText(Path.Combine(root, IosPackageSource.LocalFile), "onesdk.ios.version=0.2.0-rc.11\n");
                Assert.AreEqual("0.2.0-rc.11", IosPackageSource.Resolve(root).Version);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
    }
}
