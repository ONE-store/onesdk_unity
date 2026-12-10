using System.Collections.Generic;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class TangleCommandLineTests
    {
        const string OneStoreKey = "test-onestore-license-key-not-a-real-key";
        const string PlayKey = "test-google-play-public-key-not-a-real-key";

        readonly List<string> _oneStore = new List<string>();
        readonly List<string> _googlePlay = new List<string>();
        readonly List<string> _logs = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _oneStore.Clear();
            _googlePlay.Clear();
            _logs.Clear();
        }

        int Run(string oneStoreKey, string playKey)
            => TangleCommandLine.Run(
                name => name == TangleCommandLine.OneStoreKeyVariable ? oneStoreKey
                    : name == TangleCommandLine.GooglePlayKeyVariable ? playKey : null,
                _oneStore.Add, _googlePlay.Add, _logs.Add);

        [Test]
        public void EachKeyThatIsSetGeneratesItsOwnStoresClass()
        {
            Assert.AreEqual(0, Run(OneStoreKey, PlayKey));

            CollectionAssert.AreEqual(new[] { OneStoreKey }, _oneStore);
            CollectionAssert.AreEqual(new[] { PlayKey }, _googlePlay);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void AnUnsetKeyIsSkipped(string playKey)
        {
            Assert.AreEqual(0, Run(OneStoreKey, playKey));

            CollectionAssert.AreEqual(new[] { OneStoreKey }, _oneStore);
            CollectionAssert.IsEmpty(_googlePlay);
        }

        [Test]
        public void NoKeyFailsWithoutGeneratingAnything()
        {
            Assert.AreEqual(1, Run(null, ""));

            CollectionAssert.IsEmpty(_oneStore);
            CollectionAssert.IsEmpty(_googlePlay);
        }

        [Test]
        public void TheLogNamesTheFilesButNeverTheKeys()
        {
            Run(OneStoreKey, PlayKey);

            var log = string.Join("\n", _logs);
            StringAssert.Contains(TangleGenerator.OutputPath(LicenseKeyProvider.OneStoreTangleClassName), log);
            StringAssert.Contains(TangleGenerator.OutputPath(LicenseKeyProvider.GooglePlayTangleClassName), log);
            StringAssert.DoesNotContain(OneStoreKey, log);
            StringAssert.DoesNotContain(PlayKey, log);
        }
    }
}
