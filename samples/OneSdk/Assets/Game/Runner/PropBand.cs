using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The silhouettes standing on the far ridge: trees, pyramids, towers, whatever the biome is made of.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A prop only ever changes what it is while it is off screen. That is the whole trick: the props
    /// scroll with their parallax band, and as each one passes the left edge it comes back on the right as
    /// something from the new biome. The change arrives from ahead of the player, the way a change of
    /// scenery does when you walk into one, and nothing is ever seen fading into anything else.
    /// </para>
    /// <para>
    /// The alternative was cross-fading two full sets of scenery, which puts a pyramid and a tree on the
    /// same spot at half opacity for the length of the transition and looks exactly as bad as it sounds.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class PropBand : MonoBehaviour
    {
        [SerializeField] Transform cameraTransform;
        [SerializeField] SpriteRenderer[] slots;

        [Tooltip("How far from the camera a prop has to be before it may be re-dressed. It has to clear " +
                 "half the view - 13.4 units on the widest screen the game runs on - or a prop changes " +
                 "into something else while the player is looking straight at it.")]
        [SerializeField, Min(1f)] float offScreenMargin = 16f;

        [Tooltip("Height of the ridge the props stand on, in world units.")]
        [SerializeField] float standY;

        [SerializeField] int seed = 20260918;

        // What each slot is currently dressed as. A slot whose palette is not the wanted one is waiting
        // for its turn off screen.
        BiomePalette[] shown;
        BiomePalette wanted;
        System.Random random;

        void Awake()
        {
            shown = new BiomePalette[slots.Length];
            random = new System.Random(seed);
        }

        /// <summary>
        /// Tells the band which biome the props should be from. They change as they pass off screen.
        /// </summary>
        public void Adopt(BiomePalette palette)
        {
            wanted = palette;
        }

        /// <summary>
        /// Re-dresses every slot at once, for a restart where nothing should carry over.
        /// </summary>
        public void SnapTo(BiomePalette palette)
        {
            wanted = palette;
            for (int i = 0; i < slots.Length; i++)
            {
                Dress(i);
            }
        }

        void LateUpdate()
        {
            if (wanted == null)
            {
                return;
            }

            float cameraX = cameraTransform.position.x;

            for (int i = 0; i < slots.Length; i++)
            {
                if (shown[i] == wanted)
                {
                    // Already from the right place; only the tint has to keep up with the blend.
                    Tint(slots[i]);
                    continue;
                }

                if (Mathf.Abs(slots[i].transform.position.x - cameraX) > offScreenMargin)
                {
                    Dress(i);
                }
            }
        }

        void Dress(int index)
        {
            SpriteRenderer renderer = slots[index];
            shown[index] = wanted;

            if (wanted.PropCount == 0)
            {
                // A biome with nothing on its ridge - open water, say - leaves the slots empty rather than
                // borrowing the last biome's trees.
                renderer.enabled = false;
                return;
            }

            Sprite sprite = wanted.PropAt(random.Next(wanted.PropCount));
            renderer.enabled = true;
            renderer.sprite = sprite;
            Tint(renderer);

            // Props vary a little in size so a row of them does not read as a repeated stamp.
            float scale = wanted.PropScale * Mathf.Lerp(0.8f, 1.2f, (float)random.NextDouble());
            renderer.transform.localScale = Vector3.one * scale;

            // The art is pivoted at its centre, so a prop is lifted by half its own height to stand on
            // the ridge instead of sinking into it.
            Vector3 local = renderer.transform.localPosition;
            local.y = standY + sprite.bounds.extents.y * scale;
            renderer.transform.localPosition = local;
        }

        void Tint(SpriteRenderer renderer)
        {
            renderer.color = wanted.Props;
        }
    }
}
