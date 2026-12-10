using System.Collections;
using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// Freezes the game for a fraction of a second, so an impact lands instead of passing by.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Time scale is global and survives everything - a scene load, this object being destroyed, the
    /// coroutine that was going to put it back never getting another frame. So the restore is also done
    /// on the way out, not only at the end of the freeze. Without that, a game stopped during a hit stop
    /// comes back stopped, with nothing left running that knows to start it again.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0.02f, 0.3f)] float duration = 0.1f;

        Coroutine running;

        /// <summary>
        /// Starts a freeze, restarting the timer if one is already running.
        /// </summary>
        public void Play()
        {
            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(Freeze());
        }

        IEnumerator Freeze()
        {
            Time.timeScale = 0f;

            // Real seconds, because scaled time is exactly what has been stopped.
            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = 1f;
            running = null;
        }

        void OnDisable()
        {
            // Either the freeze finished, in which case this changes nothing, or it was cut short and
            // this is the only thing left that can undo it.
            if (running != null)
            {
                running = null;
                Time.timeScale = 1f;
            }
        }
    }
}
