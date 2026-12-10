#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Sample.OneStore.Licensing
{
    /// <summary>
    /// Editor-only stand-in for the App License Checker. The checker runs on Android only, so in the editor
    /// <see cref="AppLicense"/> branches here.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The whole file sits inside <c>#if UNITY_EDITOR</c>, so a device build does not even carry the symbol.
    /// </para>
    /// <para>
    /// Following the <see cref="Current"/> scenario it produces a <see cref="LicenseReport"/> of the shape the real
    /// path produces, including the integer ONE store code and its name, so the screen can be checked against every
    /// outcome without a device. When <see cref="DelaySeconds"/> is 0 the report is raised synchronously, so EditMode
    /// tests can use it too.
    /// </para>
    /// <para>
    /// Not thread-safe; used from the Unity main thread only.
    /// </para>
    /// </remarks>
    public static class FakeLicenseChecker
    {
        /// <summary>
        /// The outcome the next query produces.
        /// </summary>
        public enum Scenario
        {
            /// <summary>
            /// The user acquired the app. Payload and signature come back.
            /// </summary>
            Granted,
            /// <summary>
            /// ONE store has no purchase record for this user. <see cref="SignatureMismatch"/> can mean the same on a device.
            /// </summary>
            Denied,
            /// <summary>
            /// 10 RESULT_NEED_LOGIN, then the sign-in succeeds and the retry is granted.
            /// </summary>
            NeedLoginThenGranted,
            /// <summary>
            /// 10 RESULT_NEED_LOGIN, and the user backs out of the sign-in (12501 SIGN_IN_CANCELED).
            /// </summary>
            NeedLoginCanceled,
            /// <summary>
            /// 2 RESULT_SERVICE_UNAVAILABLE. What a strict query does with no network.
            /// </summary>
            NetworkError,
            /// <summary>
            /// 11 RESULT_NEED_UPDATE. The ONE store service is missing or too old.
            /// </summary>
            NeedUpdate,
            /// <summary>
            /// 2002 ERROR_SIGNATURE_VERIFICATION. Wrong license key, or no purchase record.
            /// </summary>
            SignatureMismatch,
            /// <summary>
            /// 2104 ERROR_NOT_FOREGROUND. The query ran while the app was in the background.
            /// </summary>
            NotForeground,
        }

        /// <summary>
        /// Whether the editor uses the stand-in. On by default: the real checker can only answer "not Android" here.
        /// </summary>
        public static bool Active = true;

        /// <summary>
        /// The scenario the next query plays out.
        /// </summary>
        public static Scenario Current = Scenario.Granted;

        /// <summary>
        /// Simulated latency, in seconds of real time. 0 means synchronous.
        /// </summary>
        public static float DelaySeconds;

        /// <summary>
        /// How many sign-in flows this fake has pretended to show. The tests read it.
        /// </summary>
        public static int SignInPrompts { get; private set; }

        /// <summary>
        /// Clears state left over between play sessions and tests. Called by tests.
        /// </summary>
        public static void Reset()
        {
            Current = Scenario.Granted;
            DelaySeconds = 0f;
            SignInPrompts = 0;
        }

        /// <summary>
        /// Plays out <see cref="Current"/> and reports through <paramref name="owner"/>, as the real path would.
        /// </summary>
        internal static void Query(AppLicense owner, bool strict)
        {
            switch (Current)
            {
                case Scenario.Granted:
                    Run(owner, () => owner.Report(new LicenseReport(LicenseState.Granted, 0, string.Empty,
                        string.Empty, strict, hasPayload: true)));
                    return;

                case Scenario.Denied:
                    Run(owner, () => owner.Report(new LicenseReport(LicenseState.Denied, 0, string.Empty,
                        string.Empty, strict, false)));
                    return;

                case Scenario.NeedLoginThenGranted:
                    // The real gate shows the ONE store sign-in and asks again. The fake counts the prompt and
                    // answers the retry, so the screen walks the same two steps it would on a device.
                    Run(owner, () =>
                    {
                        SignInPrompts++;
                        owner.Report(new LicenseReport(LicenseState.Granted, 0, string.Empty, string.Empty,
                            strict, hasPayload: true));
                    });
                    return;

                case Scenario.NeedLoginCanceled:
                    Run(owner, () =>
                    {
                        SignInPrompts++;
                        owner.Report(new LicenseReport(LicenseState.Failed, 12501, "SIGN_IN_CANCELED",
                            "fake: the user backed out of the ONE store sign-in.", strict, false));
                    });
                    return;

                case Scenario.NetworkError:
                    Fail(owner, strict, 2, "RESULT_SERVICE_UNAVAILABLE",
                        "fake: cannot reach the ONE store server.");
                    return;

                case Scenario.NeedUpdate:
                    Fail(owner, strict, 11, "RESULT_NEED_UPDATE",
                        "fake: the ONE store service must be installed or updated.");
                    return;

                case Scenario.SignatureMismatch:
                    Fail(owner, strict, 2002, "ERROR_SIGNATURE_VERIFICATION",
                        "fake: license key mismatch, or no purchase record for this app.");
                    return;

                case Scenario.NotForeground:
                    Fail(owner, strict, 2104, "ERROR_NOT_FOREGROUND",
                        "fake: the check cannot run from the background.");
                    return;
            }
        }

        static void Fail(AppLicense owner, bool strict, int code, string codeName, string message)
            => Run(owner, () => owner.Report(new LicenseReport(LicenseState.Failed, code, codeName,
                message, strict, false)));

        /// <summary>
        /// Runs immediately when the delay is 0 or the editor is not playing, otherwise defers via a coroutine on
        /// <see cref="AppLicense"/>.
        /// </summary>
        static void Run(AppLicense owner, Action action)
        {
            if (DelaySeconds <= 0f || !Application.isPlaying)
            {
                action();
                return;
            }

            owner.StartCoroutine(After(DelaySeconds, action));
        }

        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
#endif
