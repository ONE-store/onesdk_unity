using System.Linq;
using NUnit.Framework;
using UnityEngine;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkSettingsTests
    {
        [TestCase("5.4.3", true)]
        [TestCase("5.4.0", true)]
        [TestCase("5.9.1-pre.2", true)]
        [TestCase("5.3.9", false)]
        [TestCase("6.0.0", false)]
        [TestCase(null, false)]
        [TestCase("garbage", false)]
        public void VersionRangeCheck(string version, bool expected)
        {
            Assert.AreEqual(expected, EditorEnvironment.IsVersionInRange(version, "5.4.0", "6.0.0"));
        }

        [TestCase("Assets/Resources/OneSdkSettings.asset", true)]
        [TestCase("Assets/Game/Resources/OneSdkSettings.asset", true)]
        [TestCase("Assets/Editor/Resources/OneSdkSettings.asset", false)]
        [TestCase("Assets/Tools/Editor/Settings/Resources/OneSdkSettings.asset", false)]
        [TestCase("Assets/Resources/OneStore/OneSdkSettings.asset", false)]
        [TestCase("Assets/Settings/OneSdkSettings.asset", false)]
        [TestCase("Assets/Resources/OtherSettings.asset", false)]
        [TestCase("", false)]
        public void OnlyAnAssetDirectlyInAPlayerResourcesFolderIsLoadable(string path, bool expected)
        {
            Assert.AreEqual(expected, SettingsAssets.IsLoadableAtRuntime(path, OneSdkSettings.DefaultResourceName));
        }

        [TestCase("2022.3.62f3", true)]
        [TestCase("6000.5.2f1", true)]
        [TestCase("2021.3.45f1", false)]
        public void UnityEditorVersionCheck(string version, bool expected)
        {
            Assert.AreEqual(expected, EditorEnvironment.IsVersionInRange(version, EditorEnvironment.MinUnityVersion, "9999.0.0"));
        }

        [Test]
        public void CoreValidationMissingLicenseKeyIsOnlyFinding()
        {
            // The validator reads the key from the generated OneStoreTangle class; with one compiled in there is nothing to report.
            LicenseKeyProvider.Reset();
            Assume.That(LicenseKeyProvider.FindTangleType(LicenseKeyProvider.OneStoreTangleClassName), Is.Null, "a generated OneStoreTangle is compiled into this project");

            var settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            try
            {
                var findings = BuildValidator.ValidateCore(settings, settingsLoadableAtRuntime: true, licenseKeyRequired: true);
                Assert.AreEqual(1, findings.Count, "only the license key is reported");
                Assert.IsTrue(findings[0].IsError);
                StringAssert.Contains("license key", findings[0].Message);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void TheLicenseKeyIsNotCheckedWhenNoEnabledModuleReadsIt()
        {
            var settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            try
            {
                var findings = BuildValidator.ValidateCore(settings, settingsLoadableAtRuntime: true, licenseKeyRequired: false);
                CollectionAssert.IsEmpty(findings, "a build with only another package's module needs no license key");
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void OnlyInAppPurchasingIsEnabledByDefault()
        {
            var settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            try
            {
                Assert.IsTrue(settings.EnableInAppPurchasing);
                Assert.IsFalse(settings.EnableAppLicenseChecker);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void CoreValidationMissingSettingsAssetIsError()
        {
            var findings = BuildValidator.ValidateCore(null, false, true);
            Assert.IsTrue(findings.Any(f => f.IsError && f.Message.Contains("settings asset")));
        }

        [Test]
        public void CoreValidationAssetOutsideResourcesIsError()
        {
            var settings = ScriptableObject.CreateInstance<OneSdkSettings>();
            try
            {
                var findings = BuildValidator.ValidateCore(settings, settingsLoadableAtRuntime: false, licenseKeyRequired: true);
                Assert.IsTrue(findings.Any(f => f.IsError && f.Message.Contains("Resources")));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }
    }
}
