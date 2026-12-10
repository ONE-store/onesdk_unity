using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// The version and package name in the title screen's bottom left corner, which opens the IAP debug screen
    /// when tapped five times within three seconds. A hidden door, the way most apps hide theirs, so the sample
    /// can be inspected on a store build without a visible debug button.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It lives on the title rather than in the settings panel so the door is one step from launch, and it
    /// belongs to the title's own hierarchy, so it is gone the moment a run starts.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class VersionTap : MonoBehaviour
    {
        [SerializeField] Button versionButton;
        [SerializeField] TMP_Text versionLabel;
        [SerializeField] GameObject iapDebugRoot;

        const int TapsToOpen = 5;
        const float TapWindowSeconds = 3f;
        int taps;
        float firstTapTime;

        void Awake()
        {
            versionLabel.text = $"v{Application.version}  |  {Application.identifier}";
            versionButton.onClick.AddListener(OnVersionTapped);
        }

        void OnEnable()
        {
            taps = 0;
        }

        void OnVersionTapped()
        {
            if (taps == 0 || Time.unscaledTime - firstTapTime > TapWindowSeconds)
            {
                taps = 0;
                firstTapTime = Time.unscaledTime;
            }

            taps++;
            if (taps >= TapsToOpen)
            {
                taps = 0;
                iapDebugRoot.SetActive(true);
            }
        }
    }
}
