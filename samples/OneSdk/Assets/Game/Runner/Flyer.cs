using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// A hazard that will not stay where it was put: it patrols, and it flaps.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A spike is a shape that never moves. A player learns where the spikes are and stops looking; something that moves has to be read every
    /// time it comes round.
    /// </para>
    /// <para>
    /// It patrols across its own authored position rather than chasing the character. Chasing would make
    /// the danger depend on how the player is playing, which is a different game - and it would make a
    /// chunk's difficulty impossible to state, because the same chunk would be a different chunk every
    /// time it came out of the pool.
    /// </para>
    /// <para>
    /// The motion is a sine of the time since the chunk was placed rather than a stepped position, so a
    /// chunk reused later in a run does not carry the last placement's phase in with it. Nothing here
    /// draws a random number: the level is built from one sequence and an enemy is not allowed to reach
    /// into it.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Flyer : MonoBehaviour
    {
        [SerializeField] Sprite[] frames = new Sprite[0];

        [Tooltip("How long one wing frame is held.")]
        [SerializeField, Min(0.02f)] float secondsPerFrame = 0.08f;

        [Tooltip("How far either side of its post it travels, in world units.")]
        [SerializeField, Min(0f)] float range = 1.6f;

        [Tooltip("Seconds for one round trip.")]
        [SerializeField, Min(0.5f)] float period = 2.6f;

        /// <summary>
        /// How far either side of its post it travels, read by the layout tests.
        /// </summary>
        public float Range => range;

        SpriteRenderer view;
        Vector3 post;
        float age;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
            post = transform.localPosition;
        }

        void OnEnable()
        {
            // Started from its post every time the chunk is placed, so the same stretch of the level is
            // the same stretch of the level.
            age = 0f;
            transform.localPosition = post;
        }

        void Update()
        {
            age += Time.deltaTime;

            transform.localPosition = post + Vector3.right * (Mathf.Sin(age / period * Mathf.PI * 2f) * range);

            if (frames.Length == 0)
            {
                return;
            }

            int frame = (int)(age / secondsPerFrame) % frames.Length;
            view.sprite = frames[frame];
        }

#if UNITY_EDITOR
        /// <summary>
        /// Used by the level art builder to stamp the wings and the beat onto a new flyer.
        /// </summary>
        /// <param name="wings">wing frames, played in order</param>
        /// <param name="travel">how far either side of its post it travels, in world units</param>
        /// <param name="seconds">seconds for one round trip</param>
        public void SetAuthoredValues(Sprite[] wings, float travel, float seconds)
        {
            frames = wings;
            range = travel;
            period = seconds;
        }
#endif
    }
}
