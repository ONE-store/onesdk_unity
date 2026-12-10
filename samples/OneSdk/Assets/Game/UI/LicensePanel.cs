using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sample.Game.Core;
using Sample.OneStore.Licensing;

namespace Sample.Game.UI
{
    /// <summary>
    /// The App License Checker screen. Asks <see cref="AppLicense"/> and shows what came back.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Nothing here changes the game. A licence check is a question a real game answers for itself - quit,
    /// warn, restrict a mode - and a sample that picked one of those would be teaching its own guess rather
    /// than the API. So the screen shows the verdict and the raw response code and stops.
    /// </para>
    /// <para>
    /// The code is shown on purpose. Most licence failures are developer-facing (wrong key, service too old,
    /// queried from the background), and the number is the part that says which.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class LicensePanel : MonoBehaviour
    {
        [SerializeField] AppLicense gate;
        [SerializeField] TMP_Text statusText;
        [SerializeField] TMP_Text codeText;
        [SerializeField] TMP_Text noteText;
        [SerializeField] Button queryButton;
        [SerializeField] Button strictButton;
        [SerializeField] GameObject editorRow;
        [SerializeField] Button scenarioButton;
        [SerializeField] TMP_Text scenarioLabel;

        void Awake()
        {
            queryButton.onClick.AddListener(() => Query(strict: false));
            strictButton.onClick.AddListener(() => Query(strict: true));
            gate.StateChanged += OnStateChanged;

#if UNITY_EDITOR && !ONESDK_STORE_GOOGLEPLAY
            scenarioButton.onClick.AddListener(NextScenario);
            RefreshScenarioLabel();
#else
            // The scenario picker is editor furniture for ONE store. A device answers for itself.
            editorRow.SetActive(false);
#endif
            Refresh();
        }

        void Query(bool strict)
        {
#if UNITY_EDITOR && !ONESDK_STORE_GOOGLEPLAY
            if (!gate.Busy)
            {
                EditorLicenseScenarios.Arm();
            }
#endif
            gate.Query(strict);
        }

        void OnDestroy()
        {
            if (gate != null)
            {
                gate.StateChanged -= OnStateChanged;
            }
        }

        /// <summary>
        /// Called when the screen opens. The previous answer is kept - re-asking is the player's call.
        /// </summary>
        public void OnShown() => Refresh();

        void OnStateChanged(LicenseState state) => Refresh();

        void Refresh()
        {
            LicenseReport report = gate.Last;
            statusText.text = GameText.Get(StatusKey(report.State));

            // Granted and Denied are answers, not errors, and carry no code. Everything else does.
            codeText.text = report.State == LicenseState.Failed
                ? $"[{report.Code} {report.CodeName}] {report.Message}"
                : string.Empty;

            noteText.text = report.State == LicenseState.Granted || report.State == LicenseState.Denied
                ? GameText.Get(report.Strict ? TextKey.LicenseServerNote : TextKey.LicenseCachedNote)
                : string.Empty;

            bool busy = gate.Busy;
            queryButton.interactable = !busy;
            strictButton.interactable = !busy;
        }

        static TextKey StatusKey(LicenseState state)
        {
            switch (state)
            {
                case LicenseState.Checking: return TextKey.LicenseChecking;
                case LicenseState.Granted: return TextKey.LicenseGranted;
                case LicenseState.Denied: return TextKey.LicenseDenied;
                case LicenseState.Failed: return TextKey.LicenseFailed;
                default: return TextKey.LicenseUnknown;
            }
        }

#if UNITY_EDITOR && !ONESDK_STORE_GOOGLEPLAY
        void NextScenario()
        {
            EditorLicenseScenarios.Next();
            RefreshScenarioLabel();
        }

        void RefreshScenarioLabel() => scenarioLabel.text = "Scenario: " + EditorLicenseScenarios.Current;
#endif
    }
}
