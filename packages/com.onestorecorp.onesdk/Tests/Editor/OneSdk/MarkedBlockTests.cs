using System.Text.RegularExpressions;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    public class MarkedBlockTests
    {
        const string Begin = "# >>> begin";
        const string End = "# <<< end";

        static string Block(string body) => $"{Begin}\n{body}\n{End}\n";

        [Test]
        public void ReplacingABlockFollowedByCrLfDoesNotGrowTheFile()
        {
            var original = "line one\r\n\r\n" + Begin + "\r\nold\r\n" + End + "\r\ntail\r\n";

            var first = MarkedBlock.Replace(original, Begin, End, Block("new"));
            var second = MarkedBlock.Replace(first, Begin, End, Block("new"));

            Assert.AreEqual("line one\r\n\r\n" + Block("new") + "tail\r\n", first, "no stray \\r is left after the end marker");
            Assert.AreEqual(first, second, "a second run changes nothing");
        }

        [Test]
        public void ABeginMarkerWithoutAnEndMarkerLeavesTheTextUnchanged()
        {
            var text = "head\n\n" + Begin + "\nold\nuser content\n";

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(Begin)));
            var result = MarkedBlock.Replace(text, Begin, End, Block("new"));

            Assert.AreEqual(text, result);
        }

        [Test]
        public void AnEndMarkerOnlyBeforeTheBeginMarkerCountsAsMissing()
        {
            var text = End + "\nuser content\n" + Begin + "\nold\n";

            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(Begin)));
            var result = MarkedBlock.Replace(text, Begin, End, null);

            Assert.AreEqual(text, result);
        }
    }
}
