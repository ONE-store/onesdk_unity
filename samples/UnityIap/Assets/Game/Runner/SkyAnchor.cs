using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Keeps a node at a fixed place in the camera's view, whatever the screen's shape.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The sun, the moon and the stars are at infinity: they do not slide past, so they are placed against
    /// the view rather than against the world. Doing it as a fraction of the view rather than as world
    /// coordinates is what keeps the sun on screen on a tall phone and on a tablet alike, since the
    /// camera's height is derived from the aspect ratio and is not the same number on both.
    /// </para>
    /// <para>
    /// The alternative was a parallax band with a very high depth. That works until a long run puts the
    /// camera thousands of units out, at which point the band wraps and the sun jumps across the sky.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class SkyAnchor : MonoBehaviour
    {
        [SerializeField] Camera view;

        [Tooltip("Where in the view to sit, as a fraction of the half width and half height.")]
        [SerializeField] Vector2 viewportOffset;

        /// <summary>
        /// Where this sits in the view, as a fraction of the half width and half height from its middle.
        /// </summary>
        /// <remarks>
        /// Read by the layout test that keeps the sun out from behind the readouts. Being a fraction of
        /// the half view rather than a world position is what makes that test possible at all: the same
        /// number is the same place on every shape of screen.
        /// </remarks>
        public Vector2 ViewportOffset => viewportOffset;

        void LateUpdate()
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            Vector3 centre = view.transform.position;

            transform.position = new Vector3(
                centre.x + viewportOffset.x * halfWidth,
                centre.y + viewportOffset.y * halfHeight,
                0f);
        }
    }
}
