using Sample.Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// Gives every button on the canvas the same click sound.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Attaching the sound once here rather than per button means a button added to the scene later is not
    /// silently missing it, which is the sort of gap nobody notices until a build is in someone else's hands.
    /// Buttons created at runtime, after this Awake, are not covered.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ButtonClickSound : MonoBehaviour
    {
        [SerializeField] GameAudio gameAudio;

        void Awake()
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].onClick.AddListener(PlayClick);
            }
        }

        void PlayClick()
        {
            gameAudio.Play(GameAudio.Effect.ButtonPress);
        }
    }
}
