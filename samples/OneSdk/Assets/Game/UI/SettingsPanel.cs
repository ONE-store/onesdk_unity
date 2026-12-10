using Sample.Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// The sound and language settings.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The version label and the hidden way into the IAP debug screen are on the title screen
    /// (<see cref="VersionTap"/>), not here.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] GameAudio gameAudio;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Toggle muteToggle;
        [SerializeField] Button languageButton;
        [SerializeField] TMP_Text languageLabel;

        // Following the device comes first, so that one full turn of the button always ends where it began.
        static readonly SystemLanguage[] LanguageCycle =
            { SystemLanguage.Unknown, SystemLanguage.Korean, SystemLanguage.English };

        void OnEnable()
        {
            // The controls are filled in before the listeners are attached, so restoring the saved values
            // does not read back as the player having just changed them.
            volumeSlider.SetValueWithoutNotify(gameAudio.Volume);
            muteToggle.SetIsOnWithoutNotify(gameAudio.Muted);

            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            muteToggle.onValueChanged.AddListener(OnMuteChanged);
            languageButton.onClick.AddListener(CycleLanguage);
            ShowLanguage();
        }

        void OnDisable()
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            muteToggle.onValueChanged.RemoveListener(OnMuteChanged);
            languageButton.onClick.RemoveListener(CycleLanguage);

            GameSave.Flush();
        }

        void OnVolumeChanged(float value)
        {
            gameAudio.SetVolume(value);

            // Hearing the change is the only way to judge it.
            gameAudio.Play(GameAudio.Effect.Coin);
        }

        void OnMuteChanged(bool muted)
        {
            gameAudio.SetMuted(muted);
        }

        void CycleLanguage()
        {
            int next = (System.Array.IndexOf(LanguageCycle, GameSave.Language) + 1) % LanguageCycle.Length;
            GameSave.Language = LanguageCycle[next];
            GameText.Use(GameSave.Language == SystemLanguage.Unknown ? Application.systemLanguage : GameSave.Language);
            LocalizedText.RefreshAll();
            ShowLanguage();
        }

        // Each language is named in itself, the way a player looking for their own would read it.
        void ShowLanguage()
        {
            switch (GameSave.Language)
            {
                case SystemLanguage.Korean:
                    languageLabel.text = "한국어";
                    break;
                case SystemLanguage.English:
                    languageLabel.text = "English";
                    break;
                default:
                    languageLabel.text = GameText.Get(TextKey.LanguageSystem);
                    break;
            }
        }
    }
}
