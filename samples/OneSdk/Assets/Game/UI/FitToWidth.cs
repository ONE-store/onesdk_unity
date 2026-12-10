using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// Shrinks a screen evenly when the device is narrower than what it has to show, and leaves it at its
    /// own size otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The shop's board is centred like every other popup, and its tabs stand out of its left edge. On a phone
    /// there is room to spare; on a 4:3 tablet the open tab would run off the screen. Scaling the whole screen
    /// down a little there keeps the board centred and the layout the same everywhere, rather than laying
    /// the shop out a second time for one shape of screen.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitToWidth : MonoBehaviour
    {
        /// <summary>
        /// The width, in reference units, that must fit: centred, so the wider side counts twice.
        /// </summary>
        [SerializeField, Min(1f)] float width = 1840f;

        /// <summary>
        /// The scale for a screen of <paramref name="available"/> units across: never larger than 1.
        /// </summary>
        public float ScaleFor(float available) => Mathf.Min(1f, available / width);

        void OnEnable() => Apply();

        void OnRectTransformDimensionsChange() => Apply();

        void Apply()
        {
            RectTransform rect = (RectTransform)transform;
            float scale = ScaleFor(rect.rect.width);
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
