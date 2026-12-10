using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class StoreSelectionTests
    {
        [Test]
        public void GooglePlayAddsTheDefineAndKeepsTheOthers()
        {
            CollectionAssert.AreEqual(new[] { "GAME_DEBUG", StoreSelection.GooglePlayDefine },
                StoreSelection.WithStore(new[] { "GAME_DEBUG" }, BuildStore.GooglePlay));
            CollectionAssert.AreEqual(new[] { "GAME_DEBUG", StoreSelection.GooglePlayDefine },
                StoreSelection.WithStore(new[] { "GAME_DEBUG", StoreSelection.GooglePlayDefine }, BuildStore.GooglePlay), "set once");
        }

        [Test]
        public void OneStoreRemovesTheDefineOnly()
        {
            CollectionAssert.AreEqual(new[] { "GAME_DEBUG" },
                StoreSelection.WithStore(new[] { StoreSelection.GooglePlayDefine, "GAME_DEBUG" }, BuildStore.OneStore));
            CollectionAssert.IsEmpty(StoreSelection.WithStore(new string[0], BuildStore.OneStore));
        }

        [TestCase(DevOption.None, null)]
        [TestCase(DevOption.Korea, "onestore_00")]
        [TestCase(DevOption.Global, "onestore_01")]
        public void DevOptionValueConversion(DevOption option, string expected)
        {
            Assert.AreEqual(expected, OneSdkSettings.ToDevOptionValue(option));
        }
    }

    /// <summary>
    /// The registered store modules against the store this project's defines select now: the ONE store sample project
    /// runs the ONE store half, a project with the Google Play define the other.
    /// </summary>
    public class StoreModulesTests
    {
        OneSdkSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_settings);

        [Test]
        public void OnlyThisBuildsStoreAdapterIsAdded()
        {
            var packages = BuildRegistry.AndroidPackages(_settings).ToList();

            CollectionAssert.Contains(packages, OneSdkArtifacts.Core);
            if (StoreSelection.IsGooglePlay)
            {
                CollectionAssert.Contains(packages, OneSdkArtifacts.PurchaseGooglePlay);
                CollectionAssert.Contains(BuildRegistry.AndroidPlatforms(_settings).ToList(), GooglePlayModules.KotlinBom, "Play Billing needs the Kotlin standard library aligned");
                CollectionAssert.DoesNotContain(packages, OneSdkArtifacts.PurchaseOneStore, "App License Checker is ONE store only");
                Assert.IsFalse(BuildRegistry.LicenseKeyRequired(_settings));
            }
            else
            {
                CollectionAssert.Contains(packages, OneSdkArtifacts.PurchaseOneStore);
                CollectionAssert.DoesNotContain(packages, OneSdkArtifacts.PurchaseGooglePlay);
                CollectionAssert.DoesNotContain(BuildRegistry.AndroidPlatforms(_settings).ToList(), GooglePlayModules.KotlinBom);
                Assert.IsTrue(BuildRegistry.LicenseKeyRequired(_settings), "App License Checker needs the ONE store key");
            }
        }

        [Test]
        public void PurchasesAloneNeedNoKey()
        {
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsFalse(BuildRegistry.LicenseKeyRequired(_settings));
            // Whether this project has the keys compiled in decides whether there is a warning, never an error.
            var oneStore = OneStoreModules.ValidateKey(_settings);
            Assert.AreEqual(_settings.HasLicenseKey ? 0 : 1, oneStore.Count);
            Assert.IsTrue(oneStore.All(f => !f.IsError));
            var googlePlay = GooglePlayModules.ValidateKey(_settings);
            Assert.AreEqual(_settings.HasGooglePlayKey ? 0 : 1, googlePlay.Count);
            Assert.IsTrue(googlePlay.All(f => !f.IsError));
        }
    }
}
