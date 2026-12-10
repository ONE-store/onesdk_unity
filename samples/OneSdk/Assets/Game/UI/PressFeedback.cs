using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// The debug screen's button feedback: while a finger is down on a control it shrinks a little and its images
    /// (frame, face, chip) darken, so a tap reads as a tap even when the call it makes answers silently. Button
    /// transitions stay off; this is the whole effect.
    /// </summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float PressedScale = 0.96f;
        const float PressedDarkening = 0.12f;

        readonly List<(Image image, Color color, Color pressed)> tinted = new List<(Image, Color, Color)>();

        public void OnPointerDown(PointerEventData eventData)
        {
            Release();
            transform.localScale = Vector3.one * PressedScale;
            foreach (Image image in GetComponentsInChildren<Image>())
            {
                // A clear image (an unselected tab, an unselected row frame) stays clear: darkening it would draw it.
                if (image.color.a <= 0f)
                {
                    continue;
                }

                Color pressed = Color.Lerp(image.color, Color.black, PressedDarkening);
                tinted.Add((image, image.color, pressed));
                image.color = pressed;
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData) => Release();

        void OnDisable() => Release();

        void Release()
        {
            transform.localScale = Vector3.one;
            foreach ((Image image, Color color, Color pressed) in tinted)
            {
                // The screen may have recoloured the control while it was held (a connect button turning primary);
                // only a colour this press set is put back.
                if (image != null && image.color == pressed)
                {
                    image.color = color;
                }
            }

            tinted.Clear();
        }
    }
}
