#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Purchase;
using Sample.OneStore.Licensing;
using UnityEngine;
using UnityEngine.TestTools;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The licence gate is the sample's second entry point into the plugin, and the only one that does not
    /// involve purchasing. These check the two things that are easy to get wrong: that every ONE store outcome
    /// reaches the screen with its code intact, and that the assembly really is free of the purchasing stack.
    /// </summary>
    /// <remarks>
    /// ONE SDK's <see cref="EditorStore"/> answers the checks, a frame later as on a device. The check is ONE store's own,
    /// so those tests run only when this editor builds for ONE store (<see cref="TestStore"/>); in a Google Play or iOS
    /// build every check answers "Not a ONE store build".
    /// </remarks>
    public class LicenseFlowTests
    {
        GameObject host;
        AppLicense gate;

        [SetUp]
        public void SetUp()
        {
            EditorStore.Reset();
            host = new GameObject("license");
            gate = host.AddComponent<AppLicense>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            EditorStore.Reset();
        }

        [UnityTest]
        public IEnumerator AGrantedCheckReportsGrantedAndCarriesNoErrorCode()
        {
            TestStore.RequireOneStore("The license check");
            var states = new List<LicenseState>();
            gate.StateChanged += states.Add;
            gate.Query(strict: false);
            yield return StoreWait.Answers();

            CollectionAssert.AreEqual(new[] { LicenseState.Checking, LicenseState.Granted }, states,
                "the screen needs the Checking step to disable its buttons");
            Assert.AreEqual(0, gate.Last.Code);
            Assert.IsTrue(gate.Last.HasPayload, "a granted licence comes with a payload a server would verify");
        }

        [UnityTest]
        public IEnumerator ADeniedCheckIsAnAnswerRatherThanAnError()
        {
            TestStore.RequireOneStore("The license check");
            EditorStore.Next(EditorScenario.NotLicensed);

            gate.Query(strict: false);
            yield return StoreWait.Answers();

            Assert.AreEqual(LicenseState.Denied, gate.Last.State);
            Assert.AreEqual(0, gate.Last.Code, "Denied is what the store said, not a failure to ask");
            Assert.IsFalse(gate.Last.HasPayload);
        }

        [UnityTest]
        public IEnumerator AStrictCheckIsMarkedSoTheScreenCanSayTheServerAnswered()
        {
            TestStore.RequireOneStore("The license check");
            gate.Query(strict: true);
            yield return StoreWait.Answers();

            Assert.IsTrue(gate.Last.Strict);
        }

        [UnityTest]
        public IEnumerator NeedLoginShowsTheSignInAndThenTheRetryIsGranted()
        {
            TestStore.RequireOneStore("The license check");
            EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Succeed);
            var states = new List<LicenseState>();
            gate.StateChanged += states.Add;

            gate.Query(strict: false);
            yield return StoreWait.Answers();

            Assert.AreEqual(LicenseState.Granted, gate.Last.State,
                "RESULT_NEED_LOGIN is the one failure the app can clear by itself");
            CollectionAssert.AreEqual(new[] { LicenseState.Checking, LicenseState.Checking, LicenseState.Granted }, states,
                "the check runs again after the sign-in");
        }

        [UnityTest]
        public IEnumerator ARefusedSignInEndsAsAFailureCarryingTheSignInCode()
        {
            TestStore.RequireOneStore("The license check");
            EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Cancel);

            gate.Query(strict: false);
            yield return StoreWait.Answers();

            Assert.AreEqual(LicenseState.Failed, gate.Last.State);
            Assert.AreEqual(1, gate.Last.Code);
            Assert.AreEqual("RESULT_USER_CANCELED", gate.Last.CodeName);
        }

        public readonly struct Failure
        {
            public Failure(EditorScenario scenario, int code, string name)
            {
                Scenario = scenario;
                Code = code;
                Name = name;
            }

            public EditorScenario Scenario { get; }
            public int Code { get; }
            public string Name { get; }

            public override string ToString() => Scenario.ToString();
        }

        static readonly Failure[] Failures =
        {
            new Failure(EditorScenario.LicenseFails, 2, "RESULT_SERVICE_UNAVAILABLE"),
            new Failure(EditorScenario.NeedUpdate, 11, "RESULT_NEED_UPDATE"),
        };

        [UnityTest]
        public IEnumerator EveryFailureReachesTheScreenWithItsOneStoreCode([ValueSource(nameof(Failures))] Failure failure)
        {
            TestStore.RequireOneStore("The license check");
            EditorStore.Next(failure.Scenario);

            gate.Query(strict: false);
            yield return StoreWait.Answers();

            Assert.AreEqual(LicenseState.Failed, gate.Last.State);
            Assert.AreEqual(failure.Code, gate.Last.Code, "the code is the useful half of a licence failure");
            Assert.AreEqual(failure.Name, gate.Last.CodeName);
            StringAssert.Contains("ONESTORE-ALC-" + failure.Code, gate.Last.Message, "the error code for logs and support");
        }

        [UnityTest]
        public IEnumerator ASecondQueryWhileOneIsRunningIsIgnored()
        {
            TestStore.RequireOneStore("The license check");
            EditorStore.Delay = 5f;

            int reports = 0;
            gate.Checked += _ => reports++;
            gate.Query(strict: false);
            gate.Query(strict: false);
            yield return null;

            Assert.IsTrue(gate.Busy);
            Assert.AreEqual(0, reports, "the plugin allows one query at a time, so the gate holds the second");
        }

        /// <summary>
        /// The check and sign-in come from ONE SDK alone: its core (OneStoreCorp.Sdk) and its ONE store assembly. If the
        /// sample's purchase flow creeps into this assembly, a licensing-only project has to carry the shop along, and
        /// nothing else in the suite would notice.
        /// </summary>
        [UnityTest]
        public IEnumerator OutsideOneStoreEveryCheckSaysItIsNotAOneStoreBuild()
        {
            if (TestStore.IsOneStore)
            {
                Assert.Ignore("This is a ONE store build; the tests above cover its checks.");
            }

            var states = new List<LicenseState>();
            gate.StateChanged += states.Add;
            gate.Query(strict: false);
            yield return StoreWait.Answers();

            CollectionAssert.AreEqual(new[] { LicenseState.Checking, LicenseState.Unknown }, states);
            Assert.AreEqual("Not a ONE store build", gate.Last.Message, "the license screen shows this without blocking play");
            Assert.IsFalse(gate.Busy);
        }

        [Test]
        public void TheLicensingAssemblyDoesNotDependOnPurchasing()
        {
            string[] referenced = typeof(AppLicense).Assembly
                .GetReferencedAssemblies().Select(a => a.Name).ToArray();

            CollectionAssert.DoesNotContain(referenced, "Sample.OneStore.Purchasing");
            CollectionAssert.DoesNotContain(referenced, "OneStoreCorp.Sdk.Purchase.UnityIap");
            CollectionAssert.DoesNotContain(referenced, "Unity.Purchasing");
#if !ONESDK_STORE_GOOGLEPLAY
            // A Google Play build compiles the plugin calls out, so it references neither.
            CollectionAssert.Contains(referenced, "OneStoreCorp.Sdk", "OneSdk.Purchase is the way to the store's extensions");
            CollectionAssert.Contains(referenced, "OneStoreCorp.Sdk.Purchase.OneStore",
                "the check and sign-in are on OneStoreExtensions");
#endif
        }
    }
}
#endif
