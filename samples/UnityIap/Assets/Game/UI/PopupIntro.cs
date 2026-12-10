using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// Brings a popup in rather than switching it on: the board pops up from a little under its size, runs a
    /// few percent past it and settles, fading in as it grows, while the dim behind it darkens.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first cut grew from 92% along a smooth step and read as a zoom that stopped dead. A board that
    /// overshoots and settles reads as something landing, which is what a popup in a game is expected to do;
    /// the fade hides the first, smallest frames, where a scaled board looks like a different size of board.
    /// </para>
    /// <para>
    /// Unscaled, because nearly every popup opens with time stopped - the title, a pause, the end of a run.
    /// Short enough that a tap aimed at a button the moment the popup appears still lands on it.
    /// </para>
    /// <para>
    /// Everything is left at rest when the popup is hidden, so anything that measures it while it is closed -
    /// the layout tests do - reads the rect it was built with.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class PopupIntro : MonoBehaviour
    {
        /// <summary>
        /// What grows in: the board, its shadow, and anything that hangs off it (the shop's tabs).
        /// </summary>
        [SerializeField] RectTransform[] parts = new RectTransform[0];
        [SerializeField] Image dim;
        [SerializeField, Min(0.01f)] float seconds = 0.24f;
        [SerializeField, Range(0.5f, 1f)] float startScale = 0.85f;

        /// <summary>
        /// How far past its size the board runs before settling; 0 is no overshoot.
        /// </summary>
        [SerializeField, Range(0f, 3f)] float overshoot = 1f;

        /// <summary>
        /// The share of the intro the fade takes: the board is fully opaque well before it settles.
        /// </summary>
        [SerializeField, Range(0.05f, 1f)] float fadeShare = 0.45f;

        CanvasGroup[] fades;
        float dimAlpha;

        void Awake()
        {
            dimAlpha = dim.color.a;
            fades = new CanvasGroup[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                // Not ??: a missing Unity component compares equal to null without being null.
                fades[i] = parts[i].GetComponent<CanvasGroup>();
                if (fades[i] == null)
                {
                    fades[i] = parts[i].gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        void OnEnable()
        {
            StartCoroutine(Play());
        }

        void OnDisable()
        {
            Apply(1f);
        }

        IEnumerator Play()
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Apply(t / seconds);
                yield return null;
            }

            Apply(1f);
        }

        void Apply(float progress)
        {
            float size = Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(progress));
            float alpha = Mathf.Clamp01(progress / fadeShare);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].localScale = new Vector3(size, size, 1f);
                if (fades != null)
                {
                    fades[i].alpha = alpha;
                }
            }

            Color color = dim.color;
            color.a = dimAlpha * Mathf.Clamp01(progress * 2f);
            dim.color = color;
        }

        /// <summary>
        /// 0 to 1, running past 1 and coming back: the standard back ease, scaled by <see cref="overshoot"/>.
        /// </summary>
        float EaseOutBack(float t)
        {
            float c1 = 1.70158f * overshoot;
            float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
