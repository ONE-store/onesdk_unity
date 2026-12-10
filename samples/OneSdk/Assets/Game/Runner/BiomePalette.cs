using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// What one place the run passes through looks like: its colours, its silhouettes and its sky.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The pack ships exactly three strips that repeat horizontally, so a biome is not made of new terrain
    /// art. It is made of the same strips in a different palette, a different set of silhouettes standing
    /// on the ridge, and a different sky. Retinting is enough because the strips are flat shapes with no
    /// texture of their own: the green hills become dunes, then water, then bare rock, purely by colour.
    /// </para>
    /// <para>
    /// Everything a biome is, is data, so the whole look of a place can be changed without touching a line
    /// of code.
    /// </para>
    /// <para>
    /// Whether the place is dark is deliberately not here. This is what somewhere looks like; being at
    /// night is a fact about the place itself, and it lives with the rest of those in <see cref="StageEnvironment"/>.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Biome Palette", fileName = "Biome")]
    public sealed class BiomePalette : ScriptableObject
    {
        [Tooltip("Only for reading the asset list; the player never sees it.")]
        [SerializeField] string label = "Biome";

        [Header("Sky")]
        [SerializeField] Color sky = new Color(0.42f, 0.66f, 0.83f);
        [SerializeField] Color clouds = Color.white;

        [Header("Terrain")]
        [SerializeField] Color peaks = new Color(0.72f, 0.82f, 0.9f);
        [SerializeField] Color farHills = new Color(0.66f, 0.82f, 0.72f);
        [SerializeField] Color nearHills = new Color(0.55f, 0.76f, 0.58f);

        [Header("Below the platforms")]
        [SerializeField] Color ground = new Color(0.33f, 0.41f, 0.38f);
        [SerializeField] Color groundEdge = new Color(0.42f, 0.5f, 0.46f);

        [Header("Silhouettes on the ridge")]
        [SerializeField] Color props = new Color(0.45f, 0.6f, 0.5f);
        [SerializeField] Sprite[] propSprites;
        [SerializeField, Min(0.1f)] float propScale = 1.8f;

        public string Label => label;
        public Color Sky => sky;
        public Color Clouds => clouds;
        public Color Peaks => peaks;
        public Color FarHills => farHills;
        public Color NearHills => nearHills;
        public Color Ground => ground;
        public Color GroundEdge => groundEdge;
        public Color Props => props;
        public float PropScale => propScale;

        public int PropCount => propSprites == null ? 0 : propSprites.Length;

        /// <summary>
        /// Returns the silhouette sprite at <paramref name="index"/>, from zero to <see cref="PropCount"/> minus one.
        /// </summary>
        public Sprite PropAt(int index) => propSprites[index];
    }
}
