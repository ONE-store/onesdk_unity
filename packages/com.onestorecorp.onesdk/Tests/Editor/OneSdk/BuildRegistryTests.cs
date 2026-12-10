using System.Linq;
using NUnit.Framework;
using UnityEngine;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class BuildRegistryTests
    {
        OneSdkSettings _settings;
        ModuleDescriptor[] _saved;

        [SetUp]
        public void SetUp()
        {
            _saved = BuildRegistry.AllModules.ToArray();
            BuildRegistry.Clear();
            _settings = ScriptableObject.CreateInstance<OneSdkSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            BuildRegistry.Clear();
            foreach (var module in _saved)
            {
                BuildRegistry.RegisterModule(module);
            }
        }

        static ModuleDescriptor Module(string id, bool enabled, string package = null) => new ModuleDescriptor
        {
            Id = id,
            DisplayName = id,
            IsEnabled = _ => enabled,
            AndroidPackages = new[] { package ?? $"com.example:{id}" },
        };

        [Test]
        public void DisabledModulesAreExcludedFromPlatformsAndPackages()
        {
            BuildRegistry.RegisterModule(Module("a", true));
            BuildRegistry.RegisterModule(Module("b", false));
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "always", AndroidPlatforms = new[] { "com.example:bom:1.0", null }, AndroidPackages = new[] { "com.example:a" } });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "off", IsEnabled = _ => false, AndroidPlatforms = new[] { "com.example:other-bom:1.0" } });

            CollectionAssert.AreEqual(new[] { "com.example:bom:1.0" }, BuildRegistry.AndroidPlatforms(_settings).ToList());
            CollectionAssert.AreEqual(new[] { "com.example:a" }, BuildRegistry.AndroidPackages(_settings).ToList());
        }

        [Test]
        public void TwoModulesThatDeclareTheSameLibraryAddItOnce()
        {
            // In-App Purchasing and App License Checker both live in onesdk-purchase-onestore.
            BuildRegistry.RegisterModule(Module("purchasing", true, "com.onestorecorp.onesdk:onesdk-purchase-onestore"));
            BuildRegistry.RegisterModule(Module("licensing", true, "com.onestorecorp.onesdk:onesdk-purchase-onestore"));

            CollectionAssert.AreEqual(new[] { "com.onestorecorp.onesdk:onesdk-purchase-onestore" }, BuildRegistry.AndroidPackages(_settings).ToList());
        }

        [Test]
        public void RegisteringTheSameIdReplacesTheModule()
        {
            BuildRegistry.RegisterModule(Module("a", true, "com.example:old"));
            BuildRegistry.RegisterModule(Module("a", true, "com.example:new"));

            Assert.AreEqual(1, BuildRegistry.AllModules.Count);
            CollectionAssert.AreEqual(new[] { "com.example:new" }, BuildRegistry.AndroidPackages(_settings).ToList());
        }

        [Test]
        public void ProguardRulesAreConcatenatedForEnabledModulesAndMissingFilesReported()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "common", ProguardRulesRelativePath = "Proguard/onestore-common-proguard.txt" });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "ghost", ProguardRulesRelativePath = "Proguard/does-not-exist.txt" });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "off", IsEnabled = _ => false, ProguardRulesRelativePath = "Proguard/onestore-licensing-proguard.txt" });

            var rules = BuildRegistry.CollectProguardRules(_settings, out var missing);

            StringAssert.Contains("# ---- common ----", rules);
            StringAssert.Contains("com.gaa.sdk.base", rules);
            StringAssert.DoesNotContain("licensing", rules);
            CollectionAssert.AreEqual(new[] { "ghost" }, missing);
        }

        [TestCase(true, false, false, ExpectedResult = true, TestName = "LicenseKeyRequired: purchasing only")]
        [TestCase(false, true, false, ExpectedResult = true, TestName = "LicenseKeyRequired: license only")]
        [TestCase(true, true, true, ExpectedResult = true, TestName = "LicenseKeyRequired: everything")]
        [TestCase(false, false, true, ExpectedResult = false, TestName = "LicenseKeyRequired: another package's module only")]
        [TestCase(false, false, false, ExpectedResult = false, TestName = "LicenseKeyRequired: nothing")]
        public bool TheLicenseKeyIsRequiredWhileAModuleThatReadsItIsEnabled(bool purchase, bool license, bool other)
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "common" });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "purchase", IsEnabled = _ => purchase, UsesLicenseKey = true });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "license", IsEnabled = _ => license, UsesLicenseKey = true });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "extra", IsEnabled = _ => other });

            return BuildRegistry.LicenseKeyRequired(_settings);
        }

        [Test]
        public void ModuleValidatorsRunOnlyForEnabledModules()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "m1", Validator = () => new[] { BuildValidator.Finding.Warning("w") } });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "m2", Validator = () => null });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "m3", IsEnabled = _ => false, Validator = () => new[] { BuildValidator.Finding.Error("e") } });

            var findings = BuildRegistry.RunModuleValidators(_settings).ToList();
            Assert.AreEqual(1, findings.Count);
            Assert.IsFalse(findings[0].IsError);
        }

        [Test]
        public void RunAllReportsTheSharedChecksThenTheEnabledModules()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "m1", Validator = () => new[] { BuildValidator.Finding.Warning("module warning") } });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "off", IsEnabled = _ => false, Validator = () => new[] { BuildValidator.Finding.Error("off module") } });

            var settings = SettingsAssets.FindCore();
            var core = BuildValidator.ValidateCore(settings,
                SettingsAssets.IsLoadableAtRuntime(settings, OneSdkSettings.DefaultResourceName),
                BuildRegistry.LicenseKeyRequired(settings));
            var all = BuildValidator.RunAll();

            var expected = core.Concat(GradleTemplateCheck.Run()).Select(f => f.Message).Append("module warning").ToList();
            CollectionAssert.AreEqual(expected, all.Select(f => f.Message).ToList());
        }

        [Test]
        public void NullSettingsDisablesSwitchableModulesButKeepsAlwaysOnOnes()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "a", EnabledProperty = "x", IsEnabled = _ => true, AndroidPackages = new[] { "com.example:a" } });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "always", AndroidPackages = new[] { "com.example:always" } });

            CollectionAssert.AreEqual(new[] { "com.example:always" }, BuildRegistry.AndroidPackages(null).ToList());
        }

        [Test]
        public void ModulesAreOrderedByOrderAndDevOptionComesFromEnabledProvider()
        {
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "b", Order = 200, DevOptionValue = () => "onestore_02" });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "a", Order = 100, DevOptionValue = () => null });
            BuildRegistry.RegisterModule(new ModuleDescriptor { Id = "off", Order = 50, IsEnabled = _ => false, DevOptionValue = () => "onestore_00" });

            CollectionAssert.AreEqual(new[] { "off", "a", "b" }, BuildRegistry.AllModules.Select(m => m.Id).ToList());
            CollectionAssert.AreEqual(new[] { "a", "b" }, BuildRegistry.EnabledModules(_settings).Select(m => m.Id).ToList());
            Assert.AreEqual("onestore_02", BuildRegistry.DevOptionValue(_settings));
        }
    }
}
