using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Something in a chunk that is picked up by running into it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// There is exactly one of these today and it is the coin. The base class exists because the parts a
    /// pickup shares are the awkward parts - surviving the pool, and being reached at the right moment in
    /// a chunk's lifecycle - and a second pickup written from scratch would get them wrong in the same way
    /// the coin first did.
    /// </para>
    /// <para>
    /// A collected pickup hides itself instead of deactivating its object. The chunk it belongs to is what
    /// gets pooled, and a deactivated child would stay hidden when that chunk comes back around.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Collider2D))]
    public abstract class Collectible : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Collider2D trigger;
        bool collected;

        /// <summary>
        /// What this pickup is, for anything that has to tell them apart.
        /// </summary>
        public abstract CollectibleKind Kind { get; }

        /// <summary>
        /// True once this has been taken and before its chunk comes back out of the pool.
        /// </summary>
        public bool Collected => collected;

        /// <summary>
        /// Takes this out of play for as long as its chunk is on screen, without it counting as taken.
        /// </summary>
        /// <remarks>
        /// Used by a place that puts out fewer coins than the chunk was drawn with. It stays hidden only
        /// until the chunk comes back round, when the reset puts it back.
        /// </remarks>
        public void HideForThisPlacement()
        {
            Cache();

            spriteRenderer.enabled = false;
            trigger.enabled = false;
        }

        /// <summary>
        /// Puts this back the way its chunk was authored with it.
        /// </summary>
        public void ResetForReuse()
        {
            Cache();

            collected = false;
            spriteRenderer.enabled = true;
            trigger.enabled = true;
        }

        /// <summary>
        /// Acts on whatever ran into this. Called once; the pickup is already spent.
        /// </summary>
        protected abstract void OnCollected(Collider2D collector);

        /// <summary>
        /// Whether this pickup has anything to give the thing that touched it.
        /// </summary>
        protected abstract bool CanBeCollectedBy(Collider2D collector);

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

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected)
            {
                return;
            }

            Cache();

            if (!CanBeCollectedBy(other))
            {
                return;
            }

            collected = true;
            spriteRenderer.enabled = false;
            trigger.enabled = false;

            OnCollected(other);
        }
    }
}
