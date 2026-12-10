using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OneStoreCorp.Sdk.Tests
{
    public class OneSdkLoggerTests
    {
        [TearDown]
        public void TearDown() => OneSdkLogger.SetDebugLogEnabled(false);

        [Test]
        public void FlowAndBodyLogsAreWrittenOnlyWithDebugLogging()
        {
            OneSdkLogger.SetDebugLogEnabled(false);
            Assert.IsFalse(OneSdkLogger.IsDebugEnabled);
            OneSdkLogger.Debug("[Test] flow");
            OneSdkLogger.Verbose("[Test] body");
            LogAssert.NoUnexpectedReceived();

            OneSdkLogger.SetDebugLogEnabled(true);
            Assert.IsTrue(OneSdkLogger.IsDebugEnabled);
            OneSdkLogger.Debug("[Test] flow");
            OneSdkLogger.Verbose("[Test] body");
            LogAssert.Expect(LogType.Log, new Regex(@"^ONE SDK: \[Test\] flow$"));
            LogAssert.Expect(LogType.Log, new Regex(@"^ONE SDK: \[Test\] body$"));
        }

        [Test]
        public void WarningsAreWrittenEitherWay()
        {
            OneSdkLogger.SetDebugLogEnabled(false);
            OneSdkLogger.Warning("[Test] warning");
            LogAssert.Expect(LogType.Warning, new Regex(@"\[Test\] warning"));
        }
    }
}
