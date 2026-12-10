using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Something that ends the run on contact.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A hazard can be switched off, which is what reviving does to whatever the player died on. Like a
    /// coin it hides rather than deactivates, so that the chunk it belongs to can be pooled and reused.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hazard : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Collider2D trigger;

        // The parent chunk's OnEnable can run before this component's Awake while the chunk is being
        // instantiated, so the lookup is done on demand rather than at a fixed point in the lifecycle.
        void Cache()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                trigger = GetComponent<Collider2D>();
            }
        }

        /// <summary>
        /// Puts this hazard back in play when its chunk is reused.
        /// </summary>
        public void ResetForReuse()
        {
            Cache();

            spriteRenderer.enabled = true;
            trigger.enabled = true;
        }

        /// <summary>
        /// Takes this hazard out of play for the rest of the time its chunk is on screen.
        /// </summary>
        public void Clear()
        {
            Cache();

            spriteRenderer.enabled = false;
            trigger.enabled = false;
        }
    }
}
