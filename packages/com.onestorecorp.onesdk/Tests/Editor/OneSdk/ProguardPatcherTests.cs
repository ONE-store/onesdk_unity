using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;

namespace OneStoreCorp.Sdk.Tests
{
    public class ProguardPatcherTests
    {
        const string Gradle = "android {\n    buildTypes {\n        release {\n            minifyEnabled true\n" +
            "            proguardFiles getDefaultProguardFile('proguard-android.txt'), 'proguard-unity.txt', 'proguard-user.txt'\n        }\n    }\n}\n";

        [Test]
        public void RegistersRulesFileNextToProguardUnityReference()
        {
            var result = ProguardPatcher.RegisterInGradle(Gradle);
            StringAssert.Contains("'proguard-unity.txt', 'proguard-onestore.txt', 'proguard-user.txt'", result);
        }

        [Test]
        public void ReturnsNullWhenAlreadyRegistered()
        {
            var once = ProguardPatcher.RegisterInGradle(Gradle);
            Assert.IsNull(ProguardPatcher.RegisterInGradle(once));
        }

        [Test]
        public void UsesMatchingQuoteStyleForDoubleQuotedReference()
        {
            var result = ProguardPatcher.RegisterInGradle(Gradle.Replace('\'', '"'));
            StringAssert.Contains("\"proguard-unity.txt\", \"proguard-onestore.txt\"", result);
        }

        [Test]
        public void RegistersRulesFileNextToEveryProguardUnityReference()
        {
            const string twoBuildTypes = "android {\n    buildTypes {\n        debug {\n" +
                "            proguardFiles getDefaultProguardFile('proguard-android.txt'), 'proguard-unity.txt'\n        }\n        release {\n" +
                "            proguardFiles getDefaultProguardFile('proguard-android.txt'), \"proguard-unity.txt\"\n        }\n    }\n}\n";

            var result = ProguardPatcher.RegisterInGradle(twoBuildTypes);

            StringAssert.Contains("'proguard-unity.txt', 'proguard-onestore.txt'\n", result);
            StringAssert.Contains("\"proguard-unity.txt\", \"proguard-onestore.txt\"\n", result);
            Assert.AreEqual(2, CountOccurrences(result, ProguardPatcher.RulesFileName));
        }

        [Test]
        public void ReturnsNullWhenReferenceNotFound()
        {
            Assert.IsNull(ProguardPatcher.RegisterInGradle("android {}"));
            Assert.IsNull(ProguardPatcher.RegisterInGradle(null));
        }

        [Test]
        public void AppendRulesIsIdempotentAndPreservesExistingContent()
        {
            var first = ProguardPatcher.AppendRules("-keep class a.** { *; }\n", "-keep class com.gaa.** { *; }");
            StringAssert.StartsWith("-keep class a.** { *; }\n", first);
            StringAssert.Contains(ProguardPatcher.BeginMarker, first);
            StringAssert.Contains("-keep class com.gaa.** { *; }", first);

            var second = ProguardPatcher.AppendRules(first, "-keep class com.gaa.sdk.** { *; }");
            Assert.AreEqual(1, CountOccurrences(second, ProguardPatcher.BeginMarker));
            StringAssert.Contains("-keep class com.gaa.sdk.** { *; }", second);
            StringAssert.DoesNotContain("-keep class com.gaa.** { *; }\n", second);
            StringAssert.StartsWith("-keep class a.** { *; }\n", second);
        }

        static int CountOccurrences(string text, string token)
        {
            var count = 0;
            var index = 0;
            while ((index = text.IndexOf(token, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += token.Length;
            }

            return count;
        }
    }
}
