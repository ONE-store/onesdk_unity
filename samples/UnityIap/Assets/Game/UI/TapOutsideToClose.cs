using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// Makes a modal's dim - the darkened screen around the panel - act as its close button.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Tapping outside a panel is how phones dismiss a sheet, and a dim that swallows the tap without doing
    /// anything reads as a stuck screen. This forwards the tap to the real close button, so whatever that
    /// button does (and whoever listens to it) happens exactly once, from one place.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Button))]
    public sealed class TapOutsideToClose : MonoBehaviour
    {
        [SerializeField] Button close;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => close.onClick.Invoke());
        }
    }
}
