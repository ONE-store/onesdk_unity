using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneStoreLoggerTests
    {
        [TearDown]
        public void TearDown() => OneStoreLogger.SetDebugLogEnabled(false);

        [Test]
        public void FlowAndBodyLogsAreWrittenOnlyWithDebugLogging()
        {
            OneStoreLogger.SetDebugLogEnabled(false);
            Assert.IsFalse(OneStoreLogger.IsDebugEnabled);
            OneStoreLogger.Debug("[Test] flow");
            OneStoreLogger.Verbose("[Test] body");
            LogAssert.NoUnexpectedReceived();

            OneStoreLogger.SetDebugLogEnabled(true);
            Assert.IsTrue(OneStoreLogger.IsDebugEnabled);
            OneStoreLogger.Debug("[Test] flow");
            OneStoreLogger.Verbose("[Test] body");
            LogAssert.Expect(LogType.Log, new Regex(@"^ONE SDK: \[Test\] flow$"));
            LogAssert.Expect(LogType.Log, new Regex(@"^ONE SDK: \[Test\] body$"));
        }

        [Test]
        public void WarningsAreWrittenEitherWay()
        {
            OneStoreLogger.SetDebugLogEnabled(false);
            OneStoreLogger.Warning("[Test] warning");
            LogAssert.Expect(LogType.Warning, new Regex(@"\[Test\] warning"));
        }
    }
}
