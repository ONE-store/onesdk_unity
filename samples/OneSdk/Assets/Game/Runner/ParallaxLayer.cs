using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Scrolls one band of background scenery at its own speed and repeats it forever.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Depth is how much of the camera's movement the layer copies: zero leaves it fixed in the world so it
    /// rushes past, one pins it to the camera so it never appears to move at all. Giving the far layer the
    /// higher depth is what reads as distance.
    /// </para>
    /// <para>
    /// The scenery is a handful of tiles moved around rather than an endless strip, so nothing is created
    /// or destroyed while the game runs.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] Transform target;

        [Tooltip("How much of the camera's movement this layer copies. Higher is further away.")]
        [SerializeField, Range(0f, 0.95f)] float depth = 0.5f;

        [SerializeField, Min(1f)] float tileWidth = 24f;
        [SerializeField] Transform[] tiles;

        float baseY;

        void Awake()
        {
            baseY = transform.position.y;
        }

        void LateUpdate()
        {
            if (target == null || tiles == null || tiles.Length == 0)
            {
                return;
            }

            float cameraX = target.position.x;
            transform.position = new Vector3(cameraX * depth, baseY, transform.position.z);

            // A tile that has fallen behind the camera is moved a whole span ahead of it, which is what
            // makes a short strip of scenery last the length of a run.
            float span = tileWidth * tiles.Length;
            float half = span * 0.5f;

            for (int i = 0; i < tiles.Length; i++)
            {
                Transform tile = tiles[i];
                Vector3 position = tile.position;

                while (position.x < cameraX - half)
                {
                    position.x += span;
                }

                while (position.x > cameraX + half)
                {
                    position.x -= span;
                }

                tile.position = position;
            }
        }
    }
}
