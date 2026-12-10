using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class GradleDependenciesPatcherTests
    {
        const string UnityLibraryGradle = "apply plugin: 'com.android.library'\n\ndependencies {\n    implementation fileTree(dir: 'libs', include: ['*.jar'])\n}\n\nandroid {\n    namespace \"com.unity3d.player\"\n}\n";
        static readonly string[] Bom = { "com.onestorecorp.onesdk:onesdk-bom:0.1.0" };
        static readonly string[] NoBom = new string[0];

        [Test]
        public void WritesTheBomAsAPlatformAndOneImplementationLinePerSpec()
        {
            var result = GradleDependenciesPatcher.Apply(UnityLibraryGradle, Bom, new[] { "com.onestorecorp.onesdk:onesdk", "com.onestorecorp.onesdk:onesdk-extra" });

            StringAssert.StartsWith(UnityLibraryGradle, result);
            StringAssert.Contains(GradleDependenciesPatcher.BeginMarker, result);
            StringAssert.Contains("    implementation platform('com.onestorecorp.onesdk:onesdk-bom:0.1.0')\n    implementation 'com.onestorecorp.onesdk:onesdk'", result,
                "the platform line comes first");
            StringAssert.Contains("    implementation 'com.onestorecorp.onesdk:onesdk-extra'", result);
            StringAssert.EndsWith(GradleDependenciesPatcher.EndMarker + "\n", result);
        }

        [Test]
        public void ReplacesExistingBlockInsteadOfDuplicating()
        {
            var first = GradleDependenciesPatcher.Apply(UnityLibraryGradle, Bom, new[] { "com.onestorecorp.onesdk:onesdk", "com.onestorecorp.onesdk:onesdk-extra" });
            var second = GradleDependenciesPatcher.Apply(first, Bom, new[] { "com.onestorecorp.onesdk:onesdk" });

            Assert.AreEqual(1, Regex.Matches(second, Regex.Escape(GradleDependenciesPatcher.BeginMarker)).Count);
            Assert.AreEqual(1, Regex.Matches(second, Regex.Escape("onesdk-bom")).Count);
            StringAssert.DoesNotContain("onesdk-extra", second);
        }

        [Test]
        public void ReplacesABlockWrittenBeforeOneSdk()
        {
            var legacy = UnityLibraryGradle + "\n" + GradleDependenciesPatcher.BeginMarker + "\ndependencies {\n    implementation 'com.onestorecorp.onesdk:sdk-iap:21.04.00'\n}\n" + GradleDependenciesPatcher.EndMarker + "\n";

            var result = GradleDependenciesPatcher.Apply(legacy, Bom, new[] { "com.onestorecorp.onesdk:onesdk" });

            StringAssert.DoesNotContain("sdk-iap", result);
            StringAssert.Contains("implementation 'com.onestorecorp.onesdk:onesdk'", result);
        }

        [Test]
        public void EmptyOrBlankSpecsLeaveTextUnchanged()
        {
            Assert.AreEqual(UnityLibraryGradle, GradleDependenciesPatcher.Apply(UnityLibraryGradle, NoBom, new string[0]));
            Assert.AreEqual(UnityLibraryGradle, GradleDependenciesPatcher.Apply(UnityLibraryGradle, NoBom, new[] { "", "  " }));
            Assert.AreEqual(UnityLibraryGradle, GradleDependenciesPatcher.Apply(UnityLibraryGradle, null, null));
        }

        [Test]
        public void ABomWithoutAnySpecWritesNothing()
        {
            Assert.AreEqual(UnityLibraryGradle, GradleDependenciesPatcher.Apply(UnityLibraryGradle, Bom, new string[0]));
        }

        [Test]
        public void NoSpecsRemoveABlockLeftByAnEarlierBuild()
        {
            var patched = GradleDependenciesPatcher.Apply(UnityLibraryGradle, Bom, new[] { "com.onestorecorp.onesdk:onesdk" });

            var cleared = GradleDependenciesPatcher.Apply(patched, Bom, new string[0]);

            Assert.AreEqual(UnityLibraryGradle, cleared, "removing the block must restore the original file");
            StringAssert.DoesNotContain(GradleDependenciesPatcher.BeginMarker, cleared);
            StringAssert.DoesNotContain("onesdk", cleared);
        }

        [Test]
        public void RemoveKeepsTextThatWasNeverPatched()
        {
            Assert.AreEqual(UnityLibraryGradle, GradleDependenciesPatcher.Remove(UnityLibraryGradle));
            Assert.AreEqual(string.Empty, GradleDependenciesPatcher.Remove(null));
        }

        [Test]
        public void RemoveKeepsTextAroundTheBlock()
        {
            var patched = GradleDependenciesPatcher.Apply(UnityLibraryGradle, NoBom, new[] { "a:b:1" }) + "\n// hand-written tail\n";

            var cleared = GradleDependenciesPatcher.Remove(patched);

            StringAssert.StartsWith(UnityLibraryGradle, cleared);
            StringAssert.Contains("// hand-written tail", cleared);
            StringAssert.DoesNotContain("implementation 'a:b:1'", cleared);
        }

        [Test]
        public void DuplicateSpecsAreWrittenOnce()
        {
            var result = GradleDependenciesPatcher.Apply(string.Empty, new[] { "a:bom:1", " a:bom:1 " }, new[] { "a:b", " a:b " });
            Assert.AreEqual(1, Regex.Matches(result, "implementation 'a:b'").Count);
            Assert.AreEqual(1, Regex.Matches(result, Regex.Escape("implementation platform('a:bom:1')")).Count);
        }
    }
}
