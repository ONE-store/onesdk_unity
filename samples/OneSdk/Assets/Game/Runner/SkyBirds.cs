using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// A few birds crossing the sky, flapping, that fade out once it gets dark.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each bird is two small dark bars hinged at a body. At this distance that is all a bird is, and
    /// building them from shapes rather than art means they sit in the flat style of everything else and
    /// cost nothing to draw.
    /// </para>
    /// <para>
    /// They drift the opposite way to the run so they read as passing rather than as being carried along,
    /// and each one has its own speed and height so the flock never lines up. Positions are local: the
    /// parent is held against the camera by <see cref="SkyAnchor"/>, so a bird only has to know where it
    /// is across the view.
    /// </para>
    /// <para>
    /// A bird is given a new height, speed, size and wingbeat every time it comes round, not once at the
    /// start. Drawn once and reused, the same three birds return at the same three heights for the whole
    /// run and the sky reads as a short loop; re-rolling costs nothing and is the difference between a
    /// flock and a carousel.
    /// </para>
    /// <para>
    /// The faster ones are the bigger ones. That is the only depth cue available here - everything is
    /// flat and untinted at this distance - and without it a slow small bird and a fast large one read as
    /// two speeds rather than two distances.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class SkyBirds : MonoBehaviour
    {
        [Tooltip("One per bird. Each is a small parent holding two wings.")]
        [SerializeField] Transform[] birds;

        [SerializeField] Transform[] leftWings;
        [SerializeField] Transform[] rightWings;
        [SerializeField] SpriteRenderer[] wings;

        [Tooltip("How far either side of the centre of the view a bird travels before it comes round. " +
                 "Half the view is 13.4 units at its widest, and a bird that turns round inside that is " +
                 "seen popping in and out rather than passing.")]
        [SerializeField, Min(4f)] float span = 16f;

        [SerializeField] float lowestY = -1.3f;
        [SerializeField] float highestY = 1.3f;

        // Birds are positioned against the view, not the world, so this is the speed they cross the
        // screen at rather than the speed they fly. A bird that takes much longer than eight seconds to
        // cross reads as flapping on the spot, so the slowest is set so that even the widest screen - 21 by
        // 9, which shows 26.8 units - is crossed in under eight seconds.
        [SerializeField, Min(0.1f)] float slowestDrift = 3.4f;
        [SerializeField, Min(0.1f)] float fastestDrift = 6f;

        [Tooltip("Slowest and fastest wingbeat. A flock on one beat reads as one bird copied.")]
        [SerializeField, Min(0.1f)] float slowestFlap = 2f;
        [SerializeField, Min(0.1f)] float fastestFlap = 3.4f;

        [Tooltip("Smallest and largest a bird is drawn, tied to its speed so that faster reads as nearer.")]
        [SerializeField, Min(0.1f)] float smallest = 0.8f;
        [SerializeField, Min(0.1f)] float largest = 1.3f;

        [SerializeField, Range(0f, 60f)] float flapDegrees = 12f;

        [Tooltip("How far the wings are held up when they are not flapping.")]
        [SerializeField, Range(-45f, 0f)] float restDegrees = -18f;

        [SerializeField, Range(0f, 1f)] float opacity = 0.45f;

        [SerializeField] int seed = 411;

        float[] offsets;
        float[] drifts;
        float[] phases;
        float[] flaps;
        System.Random random;
        float visibility = 1f;

        void Awake()
        {
            random = new System.Random(seed);

            offsets = new float[birds.Length];
            drifts = new float[birds.Length];
            phases = new float[birds.Length];
            flaps = new float[birds.Length];

            for (int i = 0; i < birds.Length; i++)
            {
                // Spread across the whole loop at the start, so the flock does not arrive as one line.
                offsets[i] = (float)random.NextDouble() * span * 2f;
                Reroll(i);
            }
        }

        /// <summary>
        /// Gives one bird a fresh height, speed, size and wingbeat.
        /// </summary>
        void Reroll(int index)
        {
            float nearness = (float)random.NextDouble();

            drifts[index] = Mathf.Lerp(slowestDrift, fastestDrift, nearness);
            phases[index] = (float)random.NextDouble() * Mathf.PI * 2f;
            flaps[index] = Mathf.Lerp(slowestFlap, fastestFlap, (float)random.NextDouble());

            Transform bird = birds[index];
            bird.localScale = Vector3.one * Mathf.Lerp(smallest, largest, nearness);

            Vector3 local = bird.localPosition;
            local.y = Mathf.Lerp(lowestY, highestY, (float)random.NextDouble());
            bird.localPosition = local;
        }

        /// <summary>
        /// Sets how visible the flock is: one in daylight, zero at night.
        /// </summary>
        public void SetVisibility(float amount)
        {
            visibility = Mathf.Clamp01(amount);
        }

        /// <summary>
        /// Returns how long the slowest bird takes to cross a view of this width, in seconds, for the tests.
        /// </summary>
        public float CrossingSeconds(float viewWidth) => viewWidth / slowestDrift;

        /// <summary>
        /// How far either side of the middle of the view a bird travels.
        /// </summary>
        public float Span => span;

        /// <summary>
        /// Returns the current speed of the bird at <paramref name="index"/> across the view, in units per second, for the tests.
        /// </summary>
        public float DriftOf(int index) => drifts[index];

        void LateUpdate()
        {
            for (int i = 0; i < birds.Length; i++)
            {
                offsets[i] -= drifts[i] * Time.deltaTime;
                if (offsets[i] < 0f)
                {
                    offsets[i] += span * 2f;

                    // Off the side of the view and about to come back on the other one, which is the only
                    // moment a bird can change into a different bird unseen.
                    Reroll(i);
                }

                Vector3 local = birds[i].localPosition;
                local.x = offsets[i] - span;
                birds[i].localPosition = local;

                // Held up, and flapping about that. Swinging around zero puts the wings through a flat
                // horizontal line twice a beat, and a level dash sliding across the sky does not read as
                // a bird at all - it reads as something drifting sideways. The range never reaches zero,
                // so the shape is always a shallow V.
                float flap = restDegrees
                             + Mathf.Sin((Time.time * flaps[i] + phases[i]) * Mathf.PI * 2f) * flapDegrees;

                leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
                rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
            }

            for (int i = 0; i < wings.Length; i++)
            {
                Color color = wings[i].color;
                color.a = visibility * opacity;
                wings[i].color = color;
            }
        }
    }
}
