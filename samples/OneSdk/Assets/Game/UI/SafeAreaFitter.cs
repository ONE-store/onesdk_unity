using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// Keeps a rect inside the part of the screen the device actually shows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// On a phone with a notch or a rounded corner, anchoring to the screen edge puts content where it
    /// cannot be read or tapped. The rect is anchored to the safe area instead, recalculated whenever the
    /// reported area changes - which it does on rotation and when the device reports it late during start.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rect;
        Rect appliedArea;
        Vector2Int appliedResolution;

        void Awake()
        {
            rect = GetComponent<RectTransform>();
        }

        void OnEnable()
        {
            Apply();
        }

        void Update()
        {
            Apply();
        }

        void Apply()
        {
            Rect area = Screen.safeArea;
            Vector2Int resolution = new Vector2Int(Screen.width, Screen.height);

            if (area == appliedArea && resolution == appliedResolution)
            {
                return;
            }

            if (resolution.x <= 0 || resolution.y <= 0)
            {
                return;
            }

            appliedArea = area;
            appliedResolution = resolution;

            Vector2 min = new Vector2(area.xMin / resolution.x, area.yMin / resolution.y);
            Vector2 max = new Vector2(area.xMax / resolution.x, area.yMax / resolution.y);

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
