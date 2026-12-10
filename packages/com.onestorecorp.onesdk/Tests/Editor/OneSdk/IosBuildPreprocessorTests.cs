using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using UnityEditor;
using UnityEngine;

namespace OneStoreCorp.Sdk.Tests
{
    public class IosBuildPreprocessorTests
    {
        OneSdkSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<OneSdkSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        void Enable(bool purchasing, bool licenseChecker)
        {
            var serialized = new SerializedObject(_settings);
            serialized.FindProperty(OneSdkSettings.EnableInAppPurchasingProperty).boolValue = purchasing;
            serialized.FindProperty(OneSdkSettings.EnableAppLicenseCheckerProperty).boolValue = licenseChecker;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void Findings_IncludeTheCatalogChecks()
        {
            Enable(purchasing: true, licenseChecker: false);

            var findings = IosBuildPreprocessor.Findings(_settings, true,
                () => new[] { BuildValidator.Finding.Error("bad Apple App Store ID") });

            Assert.IsTrue(findings.Any(f => f.IsError && f.Message == "bad Apple App Store ID"));
        }

        [Test]
        public void Findings_IncludeTheStoreKitChecksWhenPurchasingIsOn()
        {
            Enable(purchasing: true, licenseChecker: false);

            var findings = IosBuildPreprocessor.Findings(_settings, true, () => new List<BuildValidator.Finding>(),
                () => new[] { BuildValidator.Finding.Error("no StoreKit file") });

            Assert.IsTrue(findings.Any(f => f.IsError && f.Message == "no StoreKit file"));

            Enable(purchasing: false, licenseChecker: false);
            var asked = false;
            IosBuildPreprocessor.Findings(_settings, true, () => new List<BuildValidator.Finding>(), () =>
            {
                asked = true;
                return new List<BuildValidator.Finding>();
            });
            Assert.IsFalse(asked, "without purchasing there is nothing to test against");
        }

        [Test]
        public void Findings_SkipTheCatalogWhenPurchasingIsOff()
        {
            Enable(purchasing: false, licenseChecker: true);
            var asked = false;

            IosBuildPreprocessor.Findings(_settings, true, () =>
            {
                asked = true;
                return new List<BuildValidator.Finding>();
            });

            Assert.IsFalse(asked);
        }

        [Test]
        public void Findings_DoNotAskForTheLicenseKey()
        {
            // The App License Checker and the ONE store key belong to Android builds.
            Enable(purchasing: true, licenseChecker: true);

            var findings = IosBuildPreprocessor.Findings(_settings, true, () => new List<BuildValidator.Finding>());

            CollectionAssert.IsEmpty(findings);
        }

        [Test]
        public void Findings_StillCheckTheSettingsAsset()
        {
            var findings = IosBuildPreprocessor.Findings(null, false, () => new List<BuildValidator.Finding>());

            Assert.IsTrue(findings.Any(f => f.IsError));
        }
    }
}
