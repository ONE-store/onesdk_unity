using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class GradleTemplateCheckTests
    {
        // Unity's default templates (2022.3 and 6000.5 are the same here), trimmed to the parts the check reads.
        const string DefaultSettings = "pluginManagement {\n    repositories {\n        **ARTIFACTORYREPOSITORY**\n        gradlePluginPortal()\n        google()\n        mavenCentral()\n    }\n}\n\n" +
                                       "dependencyResolutionManagement {\n    repositoriesMode.set(RepositoriesMode.PREFER_SETTINGS)\n    repositories {\n        **ARTIFACTORYREPOSITORY**\n        google()\n        mavenCentral()\n    }\n}\n";
        const string DefaultProperties = "org.gradle.jvmargs=-Xmx**JVM_HEAP_SIZE**M\norg.gradle.parallel=true\nunityStreamingAssets=**STREAMING_ASSETS**\n**ADDITIONAL_PROPERTIES**\n";

        static readonly string SettingsWithoutCentral = DefaultSettings.Replace("mavenCentral()", string.Empty);
        static readonly string PropertiesWithoutPlaceholder = DefaultProperties.Replace("**ADDITIONAL_PROPERTIES**\n", string.Empty);

        [Test]
        public void DefaultTemplateTextPasses()
        {
            Assert.IsTrue(GradleTemplateCheck.HasMavenCentral(DefaultSettings));
            Assert.IsTrue(GradleTemplateCheck.HasAndroidX(DefaultProperties));
            CollectionAssert.IsEmpty(GradleTemplateCheck.Check(true, DefaultSettings, true, DefaultProperties));
        }

        [Test]
        public void MissingMavenCentralWarns()
        {
            Assert.IsFalse(GradleTemplateCheck.HasMavenCentral(SettingsWithoutCentral));

            var findings = GradleTemplateCheck.Check(true, SettingsWithoutCentral, true, DefaultProperties);
            Assert.AreEqual(1, findings.Count);
            Assert.IsFalse(findings[0].IsError, "a mirror of Maven Central is legitimate, so the build goes on");
            Assert.AreEqual(GradleTemplateCheck.MissingMavenCentral, findings[0].Message);
        }

        [Test]
        public void MavenCentralWithAContentFilterCounts()
        {
            Assert.IsTrue(GradleTemplateCheck.HasMavenCentral("repositories {\n    mavenCentral {\n        content { includeGroup 'com.onestorecorp.onesdk' }\n    }\n}\n"));
        }

        [Test]
        public void CommentedOutMavenCentralDoesNotCount()
        {
            Assert.IsFalse(GradleTemplateCheck.HasMavenCentral("repositories {\n    // mavenCentral()\n    google() // mavenCentral()\n}\n"));
            Assert.IsFalse(GradleTemplateCheck.HasMavenCentral("repositories {\n    /* mavenCentral()\n       mavenCentral() */\n    google()\n}\n"));
            Assert.IsTrue(GradleTemplateCheck.HasMavenCentral("repositories {\n    /* mirror */ mavenCentral()\n}\n"));
        }

        [Test]
        public void MissingPlaceholderAndAndroidXWarns()
        {
            Assert.IsFalse(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder));

            var findings = GradleTemplateCheck.Check(true, DefaultSettings, true, PropertiesWithoutPlaceholder);
            Assert.AreEqual(1, findings.Count);
            Assert.IsFalse(findings[0].IsError);
            Assert.AreEqual(GradleTemplateCheck.MissingAndroidX, findings[0].Message);
        }

        [Test]
        public void HandWrittenUseAndroidXCountsWithoutThePlaceholder()
        {
            Assert.IsTrue(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "android.useAndroidX=true\r\n"));
            Assert.IsTrue(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "  android.useAndroidX = true\n"));
            Assert.IsFalse(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "android.useAndroidX=false\n"));
        }

        [Test]
        public void CommentedOutPropertyLinesDoNotCount()
        {
            Assert.IsFalse(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "# **ADDITIONAL_PROPERTIES**\n"));
            Assert.IsFalse(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "! android.useAndroidX=true\n"));
            Assert.IsFalse(GradleTemplateCheck.HasAndroidX(PropertiesWithoutPlaceholder + "#android.useAndroidX=true\n"));
        }

        [Test]
        public void BothMissingReportsSettingsThenProperties()
        {
            var findings = GradleTemplateCheck.Check(true, SettingsWithoutCentral, true, PropertiesWithoutPlaceholder);

            Assert.AreEqual(2, findings.Count);
            Assert.AreEqual(GradleTemplateCheck.MissingMavenCentral, findings[0].Message);
            Assert.AreEqual(GradleTemplateCheck.MissingAndroidX, findings[1].Message);
        }

        [Test]
        public void TemplatesSwitchedOffAreNotChecked()
        {
            CollectionAssert.IsEmpty(GradleTemplateCheck.Check(false, SettingsWithoutCentral, false, PropertiesWithoutPlaceholder),
                "Unity uses its default templates, which have both");
        }

        [Test]
        public void TemplateSwitchedOnWithoutAFileIsNotChecked()
        {
            CollectionAssert.IsEmpty(GradleTemplateCheck.Check(true, null, true, null));
        }

        [Test]
        public void MessagesNameTheFileWhatIsMissingAndTheFix()
        {
            StringAssert.Contains(GradleTemplateCheck.SettingsTemplatePath, GradleTemplateCheck.MissingMavenCentral);
            StringAssert.Contains("mavenCentral()", GradleTemplateCheck.MissingMavenCentral);
            StringAssert.Contains("Custom Gradle Settings Template in Player Settings", GradleTemplateCheck.MissingMavenCentral);

            StringAssert.Contains(GradleTemplateCheck.PropertiesTemplatePath, GradleTemplateCheck.MissingAndroidX);
            StringAssert.Contains("android.useAndroidX=true", GradleTemplateCheck.MissingAndroidX);
            StringAssert.Contains("Custom Gradle Properties Template in Player Settings", GradleTemplateCheck.MissingAndroidX);
        }
    }
}
