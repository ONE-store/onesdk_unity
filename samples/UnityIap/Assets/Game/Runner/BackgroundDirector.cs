using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Moves the background through its biomes as the run goes on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two kinds of change happen here, and they are separate on purpose.
    /// </para>
    /// <para>
    /// Colour is blended continuously: the sky, the strips, the floor below the platforms and the light on
    /// the props. Every tile of a band shares one colour at any instant, so a blend can never show up as a
    /// hard edge between two tiles of the same band.
    /// </para>
    /// <para>
    /// Shape is changed in place, off screen, by <see cref="PropBand"/>. Blending a silhouette into a
    /// different silhouette is what produces ghosting, so that never happens; only the palette crossfades.
    /// </para>
    /// <para>
    /// Nothing allocates. The colours come out of struct maths, the renderers are held in arrays filled in
    /// by the scene builder, and every field on a renderer is written rather than queried.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class BackgroundDirector : MonoBehaviour
    {
        [SerializeField] StageDirector stage;
        [SerializeField] Camera view;

        [Header("Bands")]
        [SerializeField] SpriteRenderer[] clouds;
        [SerializeField] SpriteRenderer[] peaks;
        [SerializeField] SpriteRenderer[] farHills;
        [SerializeField] SpriteRenderer[] nearHills;
        [SerializeField] SpriteRenderer[] ground;
        [SerializeField] SpriteRenderer[] groundEdge;

        [Header("Sky")]
        [SerializeField] SpriteRenderer sun;
        [SerializeField] SpriteRenderer sunHalo;
        [SerializeField] SpriteRenderer moon;
        [SerializeField] StarField stars;
        [SerializeField] SkyBirds birds;

        [Header("Ridge")]
        [SerializeField] PropBand props;

        [Header("Air")]
        [SerializeField] StageParticles particles;

        /// <summary>
        /// How far the halo is pulled towards the colour of the sky behind it.
        /// </summary>
        const float HaloSkyBlend = 0.25f;

        /// <summary>
        /// How faint the halo is at its strongest.
        /// </summary>
        const float HaloOpacity = 0.18f;

        /// <summary>
        /// How dark it is right now: zero in daylight, one at night.
        /// </summary>
        public float Nightness { get; private set; }

        /// <summary>
        /// The place the props are being dressed from, for tests and for the readouts.
        /// </summary>
        public BiomePalette Shown { get; private set; }

        void Start()
        {
            Apply(true);
        }

        void LateUpdate()
        {
            Apply(false);
        }

        void Apply(bool snap)
        {
            if (stage == null || stage.From == null)
            {
                return;
            }

            BiomePalette from = stage.From.Palette;
            BiomePalette to = stage.To.Palette;
            float blend = stage.Blend;

            view.backgroundColor = Color.Lerp(from.Sky, to.Sky, blend);

            Tint(clouds, Color.Lerp(from.Clouds, to.Clouds, blend));
            Tint(peaks, Color.Lerp(from.Peaks, to.Peaks, blend));
            Tint(farHills, Color.Lerp(from.FarHills, to.FarHills, blend));
            Tint(nearHills, Color.Lerp(from.NearHills, to.NearHills, blend));
            Tint(ground, Color.Lerp(from.Ground, to.Ground, blend));
            Tint(groundEdge, Color.Lerp(from.GroundEdge, to.GroundEdge, blend));

            // Read from the place rather than from the palette. A palette says what somewhere looks
            // like; being at night is a fact about the place itself.
            Nightness = stage.Air.Nightness;
            Fade(sun, 1f - Nightness);
            Fade(moon, Nightness);
            stars.SetNightness(Nightness);
            birds.SetVisibility(1f - Nightness);
            particles.Apply(stage.Air);

            // The halo is pulled towards whatever the sky is, or a white glow sits on the desert's yellow
            // afternoon looking like a hole in it.
            Color halo = Color.Lerp(sun.color, view.backgroundColor, HaloSkyBlend);
            halo.a = (1f - Nightness) * HaloOpacity;
            sunHalo.color = halo;

            // The props follow whichever place is the nearer of the two, so a prop that crosses the screen
            // edge during a handover comes back as the place the run is heading into.
            BiomePalette dressFrom = stage.Current.Palette;
            Shown = dressFrom;

            if (snap)
            {
                props.SnapTo(dressFrom);
            }
            else
            {
                props.Adopt(dressFrom);
            }
        }

        static void Tint(SpriteRenderer[] renderers, Color color)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].color = color;
            }
        }

        static void Fade(SpriteRenderer renderer, float alpha)
        {
            Color color = renderer.color;
            color.a = Mathf.Clamp01(alpha);
            renderer.color = color;
        }
    }
}
