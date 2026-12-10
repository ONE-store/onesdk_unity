using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The stars: how bright they are, how they twinkle, and the very slow drift across the sky.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Stars placed once and only faded in at night make the night sky a photograph. Two things keep it
    /// alive, and neither of them should be noticeable while it happens.
    /// </para>
    /// <para>
    /// The drift is deliberately slower than anything else on screen - a star takes minutes to cross,
    /// where the background hills take seconds. It is not meant to read as movement. It is meant to make
    /// the sky a few minutes from now a different sky, which is a thing the eye notices without being
    /// able to say why.
    /// </para>
    /// <para>
    /// The twinkle never goes to nothing. A star that fades to zero and back is a star that blinks, and
    /// a sky full of blinking is a string of fairy lights rather than a night. Each one has its own rate
    /// and phase so the field never pulses together.
    /// </para>
    /// <para>
    /// Nothing here allocates: the per-star numbers are filled once into arrays and written back over
    /// every frame.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class StarField : MonoBehaviour
    {
        [SerializeField] Transform[] stars;
        [SerializeField] SpriteRenderer[] renderers;

        [Tooltip("How far either side of the middle of the view a star travels before it comes round.")]
        [SerializeField, Min(1f)] float span = 14f;

        [Tooltip("How fast the field crosses the view. Slow enough that it is not seen moving.")]
        [SerializeField, Min(0f)] float drift = 0.12f;

        [Tooltip("Dimmest a star gets while twinkling, as a share of its brightest. Zero would blink.")]
        [SerializeField, Range(0f, 1f)] float dimmest = 0.55f;

        [Tooltip("Slowest and fastest twinkle. A field on one rate pulses like a warning light.")]
        [SerializeField, Min(0.05f)] float slowestTwinkle = 0.4f;
        [SerializeField, Min(0.05f)] float fastestTwinkle = 1.1f;

        [SerializeField] Color tint = new Color(1f, 1f, 0.92f);
        [SerializeField] int seed = 5150;

        float[] rates;
        float[] phases;
        float nightness;

        void Awake()
        {
            System.Random random = new System.Random(seed);

            rates = new float[stars.Length];
            phases = new float[stars.Length];

            for (int i = 0; i < stars.Length; i++)
            {
                rates[i] = Mathf.Lerp(slowestTwinkle, fastestTwinkle, (float)random.NextDouble());
                phases[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            }
        }

        /// <summary>
        /// Sets how dark it is: zero hides the field entirely, one shows it.
        /// </summary>
        public void SetNightness(float amount)
        {
            nightness = Mathf.Clamp01(amount);
        }

        /// <summary>
        /// Returns how long a star takes to cross a view of this width, in seconds, for the tests.
        /// </summary>
        public float CrossingSeconds(float viewWidth) => drift > 0f ? viewWidth / drift : float.MaxValue;

        /// <summary>
        /// How fast the field drifts, for the tests.
        /// </summary>
        public float Drift => drift;

        void LateUpdate()
        {
            // Nothing to draw and nothing worth moving while it is daylight.
            if (nightness <= 0f)
            {
                Hide();
                return;
            }

            float loop = span * 2f;
            float step = drift * Time.deltaTime;

            for (int i = 0; i < stars.Length; i++)
            {
                Vector3 local = stars[i].localPosition;

                local.x -= step;
                if (local.x < -span)
                {
                    local.x += loop;
                }

                stars[i].localPosition = local;

                float twinkle = Mathf.Lerp(dimmest, 1f,
                    (Mathf.Sin(Time.time * rates[i] * Mathf.PI * 2f + phases[i]) + 1f) * 0.5f);

                Color colour = tint;
                colour.a = nightness * twinkle;
                renderers[i].color = colour;
            }
        }

        void Hide()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Color colour = renderers[i].color;
                if (colour.a == 0f)
                {
                    continue;
                }

                colour.a = 0f;
                renderers[i].color = colour;
            }
        }
    }
}
