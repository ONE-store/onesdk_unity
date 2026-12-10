using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// One colour over the whole screen, used for the moments a run turns.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A single image whose alpha is driven and whose colour is set by the caller, rather than one object
    /// per kind of flash. There is never more than one of these running: the things that ask for it are
    /// the things that end a run or nearly do, and two of those at once is not a case the game has.
    /// </para>
    /// <para>
    /// It sits above every panel so that a death still reads while the game over screen is arriving, and
    /// it never takes a tap - a flash that swallowed the first press after a death would feel like the
    /// button was broken.
    /// </para>
    /// <para>
    /// Timing is unscaled. A death runs a hit stop, and a flash measured in game time would hang in the
    /// air for as long as the stop lasted.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ScreenFlash : MonoBehaviour
    {
        [SerializeField] Image sheet;

        float remaining;
        float duration;
        float peak;

        void Awake()
        {
            sheet.raycastTarget = false;
            Clear();
        }

        /// <summary>
        /// Puts <paramref name="colour"/> over the screen and fades it out.
        /// </summary>
        public void Play(Color colour, float seconds, float alpha)
        {
            duration = Mathf.Max(0.01f, seconds);
            remaining = duration;
            peak = Mathf.Clamp01(alpha);

            colour.a = peak;
            sheet.color = colour;
            sheet.enabled = true;
        }

        void Clear()
        {
            remaining = 0f;
            sheet.enabled = false;
        }

        void Update()
        {
            if (remaining <= 0f)
            {
                return;
            }

            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f)
            {
                Clear();
                return;
            }

            Color colour = sheet.color;
            colour.a = peak * (remaining / duration);
            sheet.color = colour;
        }
    }
}
