using System;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class IosBuildRulesTests
    {
        [Test]
        public void Product_FollowsInAppPurchasingSwitch()
        {
            Assert.AreEqual("OneSDKPurchase", IosBuildRules.Product(true));
            Assert.AreEqual("OneSDK", IosBuildRules.Product(false));
        }

        [TestCase("6000.5.2f1", 15)]
        [TestCase("6000.4.0f1", 15)]
        [TestCase("6000.3.9f1", 13)]
        [TestCase("6000.0.58f2", 13)]
        [TestCase("6001.0.0a1", 15)]
        [TestCase("2022.3.62f3", 12)]
        [TestCase("2022.3.23f1", 12)]
        [TestCase("2022.3.72f1", 13)]
        [TestCase("", 12)]
        [TestCase(null, 12)]
        public void BuiltInMinimumIos_ByEditorVersion(string unityVersion, int major)
        {
            Assert.AreEqual(new Version(major, 0), IosBuildRules.BuiltInMinimumIos(unityVersion));
        }

        [TestCase("15.0", "2022.3.62f3", "15.0")]
        [TestCase(" 16.4 ", "2022.3.62f3", "16.4")]
        [TestCase("", "6000.5.2f1", "15.0")]
        [TestCase("", "6000.0.58f2", "13.0")]
        [TestCase("not a version", "2022.3.62f3", "12.0")]
        public void TargetIos_PlayerSettingsOrBuiltIn(string set, string unityVersion, string expected)
        {
            Assert.AreEqual(Version.Parse(expected), IosBuildRules.TargetIos(set, unityVersion));
        }

        [Test]
        public void Problems_NoneForIos15AndObjectiveC()
        {
            CollectionAssert.IsEmpty(IosBuildRules.Problems("15.0", "2022.3.72f1", 0));
            CollectionAssert.IsEmpty(IosBuildRules.Problems("", "6000.5.2f1", 0));
            CollectionAssert.IsEmpty(IosBuildRules.Problems("17.0", "6000.0.68f1", null));
        }

        [Test]
        public void Problems_LowMinimumIos_SaysWhereToRaiseIt()
        {
            var problems = IosBuildRules.Problems("13.0", "6000.0.68f1", 0);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("iOS 15.0", problems[0]);
            StringAssert.Contains("is 13.0", problems[0]);
            StringAssert.Contains("Target minimum iOS Version", problems[0]);
        }

        [Test]
        public void Problems_EmptyMinimumOnOldEditor_UsesBuiltInValue()
        {
            var problems = IosBuildRules.Problems("", "2022.3.72f1", null);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("is 13.0", problems[0]);
        }

        [Test]
        public void Problems_SwiftXcodeProject_IsRefused()
        {
            var problems = IosBuildRules.Problems("15.0", "6000.5.2f1", 1);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("Objective-C", problems[0]);
        }

        [Test]
        public void Problems_ListsEveryProblem()
        {
            Assert.AreEqual(2, IosBuildRules.Problems("14.0", "6000.5.2f1", 1).Count);
        }

        [TestCase("2022.3.62f3", "2022.3.72f1")]
        [TestCase("2022.3.72f1", null)]
        [TestCase("2022.3.80f1", null)]
        [TestCase("6000.0.58f2", "6000.0.68f1")]
        [TestCase("6000.0.68f1", null)]
        [TestCase("6000.1.17f1", "6000.3.8f1")]
        [TestCase("6000.2.9f1", "6000.3.8f1")]
        [TestCase("6000.3.7f1", "6000.3.8f1")]
        [TestCase("6000.3.8f1", null)]
        [TestCase("6000.4.0b7", "6000.4.0b8")]
        [TestCase("6000.4.0b8", null)]
        [TestCase("6000.4.0f1", null)]
        [TestCase("6000.5.0a2", "6000.5.0a3")]
        [TestCase("6000.5.2f1", null)]
        [TestCase("6000.6.0a1", null)]
        [TestCase("6001.0.0a1", null)]
        public void UiSceneUpdate_ByStream(string unityVersion, string expected)
        {
            Assert.AreEqual(expected, IosBuildRules.UiSceneUpdate(unityVersion));
        }

        [Test]
        public void Problems_EditorWithoutUiScene_SaysWhichVersionToUse()
        {
            var problems = IosBuildRules.Problems("15.0", "2022.3.62f3", 0);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("UIScene", problems[0]);
            StringAssert.Contains("2022.3.72f1", problems[0]);
        }

        [TestCase("6000.4.0b8", "6000.4.0f1", -1)]
        [TestCase("6000.4.0a9", "6000.4.0b1", -1)]
        [TestCase("6000.3.10f1", "6000.3.8f1", 1)]
        [TestCase("2022.3.72f1", "2022.3.72f1", 0)]
        [TestCase("6000.0.68p1", "6000.0.68f1", 0)]
        public void Compare_OrdersUnityVersions(string a, string b, int sign)
        {
            Assert.AreEqual(sign, System.Math.Sign(IosBuildRules.Compare(a, b)));
        }
    }
}
