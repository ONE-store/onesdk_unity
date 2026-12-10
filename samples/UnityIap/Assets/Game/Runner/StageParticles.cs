using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Motes drifting across the view: sand in the desert, and whatever a later place wants.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Made once, at the largest number any place asks for, and never created or destroyed again. A place
    /// that wants none fades them to nothing rather than removing them, because things appearing in the
    /// air is exactly what a handover must not look like.
    /// </para>
    /// <para>
    /// They are held against the view rather than the world, and drift against the run, for the same
    /// reason the birds are: a mote is carried by the air, not scrolled past like a hill.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class StageParticles : MonoBehaviour
    {
        [SerializeField] Transform[] motes;
        [SerializeField] SpriteRenderer[] renderers;

        [Tooltip("How far either side of the middle of the view a mote travels before it comes round.")]
        [SerializeField, Min(1f)] float spanX = 14f;

        [SerializeField, Min(1f)] float spanY = 6f;

        Vector2 drift;
        Color tint;
        int wanted;

        /// <summary>
        /// How many motes exist at all, which is the most any place may ask for.
        /// </summary>
        public int Capacity => motes == null ? 0 : motes.Length;

        /// <summary>
        /// How many are currently visible, for the tests.
        /// </summary>
        public int Showing { get; private set; }

        /// <summary>
        /// Tells the motes what the air is doing; takes effect from the next frame.
        /// </summary>
        public void Apply(StageEnvironment air)
        {
            wanted = Mathf.Min(air.ParticleCount, Capacity);
            drift = air.ParticleDrift;
            tint = air.ParticleTint;
        }

        void LateUpdate()
        {
            Showing = 0;

            for (int i = 0; i < motes.Length; i++)
            {
                bool carried = i < wanted && tint.a > 0.002f;

                Color colour = tint;
                if (!carried)
                {
                    colour.a = 0f;
                }
                else
                {
                    Showing++;
                }

                renderers[i].color = colour;

                if (!carried)
                {
                    continue;
                }

                Vector3 local = motes[i].localPosition;
                local += (Vector3)(drift * Time.deltaTime);

                if (local.x < -spanX) { local.x += spanX * 2f; }
                else if (local.x > spanX) { local.x -= spanX * 2f; }

                if (local.y < -spanY) { local.y += spanY * 2f; }
                else if (local.y > spanY) { local.y -= spanY * 2f; }

                motes[i].localPosition = local;
            }
        }
    }
}
