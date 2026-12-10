#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sample.OneStore.Licensing;
using UnityEngine;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The licence gate is the sample's second entry point into the plugin, and the only one that does not
    /// involve purchasing. These check the two things that are easy to get wrong: that every ONE store outcome
    /// reaches the screen with its code intact, and that the assembly really is free of the purchasing stack.
    /// </summary>
    public class LicenseFlowTests
    {
        GameObject host;
        AppLicense gate;

        [SetUp]
        public void SetUp()
        {
            FakeLicenseChecker.Reset();
            FakeLicenseChecker.DelaySeconds = 0f;
            host = new GameObject("license");
            gate = host.AddComponent<AppLicense>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            FakeLicenseChecker.Reset();
        }

        [Test]
        public void AGrantedCheckReportsGrantedAndCarriesNoErrorCode()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.Granted;

            var states = new List<LicenseState>();
            gate.StateChanged += states.Add;
            gate.Query(strict: false);

            CollectionAssert.AreEqual(new[] { LicenseState.Checking, LicenseState.Granted }, states,
                "the screen needs the Checking step to disable its buttons");
            Assert.AreEqual(0, gate.Last.Code);
            Assert.IsTrue(gate.Last.HasPayload, "a granted licence comes with a payload a server would verify");
        }

        [Test]
        public void ADeniedCheckIsAnAnswerRatherThanAnError()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.Denied;

            gate.Query(strict: false);

            Assert.AreEqual(LicenseState.Denied, gate.Last.State);
            Assert.AreEqual(0, gate.Last.Code, "Denied is what the store said, not a failure to ask");
            Assert.IsFalse(gate.Last.HasPayload);
        }

        [Test]
        public void AStrictCheckIsMarkedSoTheScreenCanSayTheServerAnswered()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.Granted;

            gate.Query(strict: true);

            Assert.IsTrue(gate.Last.Strict);
        }

        [Test]
        public void NeedLoginShowsTheSignInOnceAndThenTheRetryIsGranted()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.NeedLoginThenGranted;

            gate.Query(strict: false);

            Assert.AreEqual(1, FakeLicenseChecker.SignInPrompts,
                "RESULT_NEED_LOGIN is the one failure the app can clear by itself");
            Assert.AreEqual(LicenseState.Granted, gate.Last.State);
        }

        [Test]
        public void ARefusedSignInEndsAsAFailureCarryingTheSignInCode()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.NeedLoginCanceled;

            gate.Query(strict: false);

            Assert.AreEqual(LicenseState.Failed, gate.Last.State);
            Assert.AreEqual(12501, gate.Last.Code);
            Assert.AreEqual("SIGN_IN_CANCELED", gate.Last.CodeName);
        }

        [TestCase(FakeLicenseChecker.Scenario.NetworkError, 2, "RESULT_SERVICE_UNAVAILABLE")]
        [TestCase(FakeLicenseChecker.Scenario.NeedUpdate, 11, "RESULT_NEED_UPDATE")]
        [TestCase(FakeLicenseChecker.Scenario.SignatureMismatch, 2002, "ERROR_SIGNATURE_VERIFICATION")]
        [TestCase(FakeLicenseChecker.Scenario.NotForeground, 2104, "ERROR_NOT_FOREGROUND")]
        public void EveryFailureReachesTheScreenWithItsOneStoreCode(
            FakeLicenseChecker.Scenario scenario, int code, string codeName)
        {
            FakeLicenseChecker.Current = scenario;

            gate.Query(strict: false);

            Assert.AreEqual(LicenseState.Failed, gate.Last.State);
            Assert.AreEqual(code, gate.Last.Code, "the code is the useful half of a licence failure");
            Assert.AreEqual(codeName, gate.Last.CodeName);
        }

        [Test]
        public void ASecondQueryWhileOneIsRunningIsIgnored()
        {
            FakeLicenseChecker.Current = FakeLicenseChecker.Scenario.Granted;
            FakeLicenseChecker.DelaySeconds = 5f;

            int reports = 0;
            gate.Checked += _ => reports++;
            gate.Query(strict: false);
            gate.Query(strict: false);

            Assert.IsTrue(gate.Busy);
            Assert.AreEqual(0, reports, "the plugin allows one query at a time, so the gate holds the second");
        }

        /// <summary>
        /// The check and sign-in come from the plugin core (OneStoreCorp.Sdk.UnityIap.Core), which compiles without
        /// Unity IAP. If the purchasing stack creeps back into this assembly, a licensing-only project stops compiling
        /// without Unity IAP and nothing else in the suite would notice.
        /// </summary>
        [Test]
        public void TheLicensingAssemblyDoesNotDependOnPurchasing()
        {
            string[] referenced = typeof(AppLicense).Assembly
                .GetReferencedAssemblies().Select(a => a.Name).ToArray();

            CollectionAssert.DoesNotContain(referenced, "Sample.OneStore.Purchasing");
            CollectionAssert.DoesNotContain(referenced, "OneStoreCorp.Sdk.Purchase.UnityIap");
            CollectionAssert.DoesNotContain(referenced, "Unity.Purchasing");
            CollectionAssert.Contains(referenced, "OneStoreCorp.Sdk.UnityIap.Core",
                "the check and sign-in have to be reachable without Unity IAP");
        }
    }
}
#endif
