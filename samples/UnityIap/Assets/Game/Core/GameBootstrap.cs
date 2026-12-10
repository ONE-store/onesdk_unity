using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// Applies the frame rate the game expects, once, at startup.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Orientation is deliberately not set here. It belongs to the player settings, which is also what
    /// Unity writes android:screenOrientation from, and setting it again at runtime makes two places that
    /// decide it - with the runtime one silently winning. That is not theoretical: this held the game in
    /// portrait on a device after the player settings had been turned to landscape, and every test passed
    /// while it did, because no test runs the Android manifest.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField, Min(30)] int targetFrameRate = 60;
        [SerializeField] Storefront storefront;

        void Awake()
        {
            // Android ignores vSyncCount, but clearing it is what lets targetFrameRate take effect in the
            // editor and on desktop, so the feel is the same everywhere the sample is opened.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
        }

        void Start()
        {
            // Unity IAP plants its store factory at BeforeSceneLoad, so registering the ONE store has to wait
            // until Start. The language of the catalog badges is decided here, by the same rule every label uses,
            // so the store layer never has a second opinion on which language the player sees.
            if (storefront != null)
            {
                storefront.Initialize(GameText.IsKorean);
            }
        }
    }
}
