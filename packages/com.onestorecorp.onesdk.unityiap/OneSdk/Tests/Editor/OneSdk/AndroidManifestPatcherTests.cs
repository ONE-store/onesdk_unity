using System.Xml;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class AndroidManifestPatcherTests
    {
        const string Bare = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\" package=\"com.unity3d.player\">" +
            "<application android:label=\"app\"><activity android:name=\"A\" /></application></manifest>";

        static XmlDocument Load(string xml)
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            return doc;
        }

        static int Count(XmlDocument doc, string xpath)
        {
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("android", AndroidManifestPatcher.AndroidNamespace);
            return doc.SelectNodes(xpath, ns).Count;
        }

        [Test]
        public void SetDevOptionWritesMetaDataAndRemovesItForNull()
        {
            var doc = Load(Bare);
            Assert.IsTrue(AndroidManifestPatcher.SetDevOption(doc, "onestore_03"));
            Assert.AreEqual("onestore_03", AndroidManifestPatcher.GetDevOption(doc));

            Assert.IsFalse(AndroidManifestPatcher.SetDevOption(doc, "onestore_03"), "same value must not change anything");
            Assert.IsTrue(AndroidManifestPatcher.SetDevOption(doc, "onestore_00"));
            Assert.AreEqual("onestore_00", AndroidManifestPatcher.GetDevOption(doc));
            Assert.AreEqual(1, Count(doc, "/manifest/application/meta-data[@android:name='onestore:dev_option']"));

            Assert.IsTrue(AndroidManifestPatcher.SetDevOption(doc, null));
            Assert.IsNull(AndroidManifestPatcher.GetDevOption(doc));
            Assert.IsFalse(AndroidManifestPatcher.SetDevOption(doc, null));
        }

        [Test]
        public void ReleaseBuildRemovesDeveloperLeftDevOption()
        {
            var xml = Bare.Replace("<activity", "<meta-data android:name=\"onestore:dev_option\" android:value=\"onestore_03\" /><activity");
            var doc = Load(xml);
            Assert.IsTrue(AndroidManifestPatcher.Patch(doc, null));
            Assert.IsNull(AndroidManifestPatcher.GetDevOption(doc));
            Assert.AreEqual(0, Count(doc, "/manifest/queries"), "the ONE SDK libraries declare <queries>; the patcher adds none");
        }

        [Test]
        public void StringApiReturnsValidXml()
        {
            var result = AndroidManifestPatcher.Patch(Bare, "onestore_01");
            var doc = Load(result);
            Assert.AreEqual("onestore_01", AndroidManifestPatcher.GetDevOption(doc));
        }

        [Test]
        public void MetaDataOfAnActivityIsNeitherReadNorRemoved()
        {
            const string manifest = "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">" +
                                    "<application><activity android:name=\".Main\">" +
                                    "<meta-data android:name=\"onestore:dev_option\" android:value=\"onestore_09\" />" +
                                    "</activity></application></manifest>";
            var doc = new XmlDocument();
            doc.LoadXml(manifest);

            Assert.IsNull(AndroidManifestPatcher.GetDevOption(doc), "only a direct child of <application> counts");

            // Removing it would throw, because it is not a child of <application>.
            Assert.IsFalse(AndroidManifestPatcher.SetDevOption(doc, null));
            StringAssert.Contains("onestore_09", doc.OuterXml, "the activity's own meta-data must survive");

            Assert.IsTrue(AndroidManifestPatcher.SetDevOption(doc, "onestore_00"));
            Assert.AreEqual("onestore_00", AndroidManifestPatcher.GetDevOption(doc));
            StringAssert.Contains("onestore_09", doc.OuterXml);
        }

    }
}
