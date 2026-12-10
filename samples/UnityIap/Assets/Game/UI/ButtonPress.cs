using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// Presses a button down when it is touched, and lets it back up when it is released.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The art is drawn with a shadow under the face, so a press reads best as the face dropping onto that
    /// shadow rather than as a colour change. The button sinks by a couple of reference pixels and shrinks
    /// very slightly; anything larger looks like the whole screen moved.
    /// </para>
    /// <para>
    /// The movement is driven from pointer events rather than from the button's own transition because the
    /// transition only tints, and it is unscaled because every menu this is used on runs with time stopped.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Button))]
    public sealed class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Min(0f)] float sinkPixels = 6f;
        [SerializeField, Range(0.9f, 1f)] float pressedScale = 0.97f;
        [SerializeField, Min(0.01f)] float returnSeconds = 0.08f;

        RectTransform rect;
        Vector2 restPosition;
        bool held;
        float progress;

        void Awake()
        {
            rect = (RectTransform)transform;
            restPosition = rect.anchoredPosition;
        }

        void OnDisable()
        {
            // A button hidden while held would come back still pressed.
            held = false;
            progress = 0f;
            Apply();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            held = true;
            progress = 1f;
            Apply();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            held = false;
        }

        void Update()
        {
            if (held || progress <= 0f)
            {
                return;
            }

            progress = Mathf.Max(0f, progress - Time.unscaledDeltaTime / returnSeconds);
            Apply();
        }

        void Apply()
        {
            rect.anchoredPosition = restPosition + Vector2.down * (sinkPixels * progress);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, pressedScale, progress);
        }
    }
}
