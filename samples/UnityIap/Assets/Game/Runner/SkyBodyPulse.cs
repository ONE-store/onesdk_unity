using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The breathing of the sun: a small swell in the disc and a halo that swells against it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three per cent is not read as the sun changing size. It is read as light, which is the point - a
    /// disc that visibly grew and shrank would be a balloon. The halo moves the opposite way for the same
    /// reason: the two together read as something radiating rather than as one thing scaling.
    /// </para>
    /// <para>
    /// Only the sun gets this. The moon is left still, because a night that pulses is not a still night,
    /// and the stillness is most of what tells the two apart at a glance.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class SkyBodyPulse : MonoBehaviour
    {
        [SerializeField] Transform disc;

        [Tooltip("A second, larger copy behind the disc. It swells against the disc rather than with it.")]
        [SerializeField] Transform halo;

        [SerializeField, Min(0.1f)] float period = 3.2f;

        [Tooltip("How much the disc swells. Above a few per cent it stops being light and becomes size.")]
        [SerializeField, Range(0f, 0.2f)] float discSwell = 0.03f;

        [SerializeField, Range(0f, 0.5f)] float haloSwell = 0.12f;

        Vector3 discRest;
        Vector3 haloRest;

        void Awake()
        {
            discRest = disc.localScale;
            haloRest = halo.localScale;
        }

        void LateUpdate()
        {
            float wave = Mathf.Sin(Time.time / period * Mathf.PI * 2f);

            disc.localScale = discRest * (1f + wave * discSwell);
            halo.localScale = haloRest * (1f - wave * haloSwell);
        }

        /// <summary>
        /// The disc's scale right now, for the tests.
        /// </summary>
        public float DiscScale => disc.localScale.x;

        /// <summary>
        /// The halo's scale right now, for the tests.
        /// </summary>
        public float HaloScale => halo.localScale.x;
    }
}
