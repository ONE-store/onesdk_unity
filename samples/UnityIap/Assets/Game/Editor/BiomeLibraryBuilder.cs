using System.IO;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Writes the biome palettes and the order the run travels through them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The five places are a loop: meadow, desert, coast, highland, night, and round again. They are built
    /// from code for the same reason the scenes are: the numbers are reviewable in a diff, and the whole
    /// set can be rebuilt identically. They are ordinary assets, so a colour can be nudged in the
    /// inspector to try something - but a rebuild puts these values back, so a change worth keeping
    /// belongs here.
    /// </para>
    /// <para>
    /// Each place is a palette over the same three terrain strips. What separates them is where the
    /// lightness sits: the meadow is bright over a dark floor, the coast puts the dark in the water and
    /// keeps the sky pale, and night is uniformly dark with the props nearly black against it.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class BiomeLibraryBuilder
    {
        const string Folder = "Assets/Game/Settings/Biomes";
        const string Flat = "Assets/ThirdParty/Kenney_BackgroundElements/PNG/Flat/";

        [MenuItem("Sample/Rebuild Biome Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            BiomePalette meadow = Palette("Meadow", p =>
            {
                p.Sky = new Color(0.42f, 0.66f, 0.83f);
                p.Clouds = new Color(1f, 1f, 1f, 0.92f);
                p.Peaks = new Color(0.72f, 0.82f, 0.9f);
                p.FarHills = new Color(0.66f, 0.82f, 0.72f);
                p.NearHills = new Color(0.55f, 0.76f, 0.58f);
                p.Ground = new Color(0.28f, 0.37f, 0.32f);
                p.GroundEdge = new Color(0.4f, 0.5f, 0.42f);
                p.Props = new Color(0.4f, 0.57f, 0.44f);
                p.PropScale = 1.6f;
                p.PropArt = new[] { "tree01.png", "tree05.png", "tree08.png", "tree11.png" };
            });

            BiomePalette desert = Palette("Desert", p =>
            {
                p.Sky = new Color(0.95f, 0.8f, 0.56f);
                p.Clouds = new Color(1f, 0.95f, 0.86f, 0.85f);
                p.Peaks = new Color(0.9f, 0.78f, 0.62f);
                p.FarHills = new Color(0.93f, 0.81f, 0.56f);
                p.NearHills = new Color(0.86f, 0.69f, 0.43f);
                p.Ground = new Color(0.52f, 0.39f, 0.25f);
                p.GroundEdge = new Color(0.72f, 0.56f, 0.36f);
                p.Props = new Color(0.78f, 0.62f, 0.41f);
                p.PropScale = 1.9f;
                p.PropArt = new[] { "piramid.png", "temple.png", "tower.png" };
            });

            // The coast puts the dark tone in the water rather than in the sky, and the near band becomes
            // the sea instead of a hill. Nothing stands on open water, so the ridge is left empty.
            BiomePalette coast = Palette("Coast", p =>
            {
                p.Sky = new Color(0.6f, 0.83f, 0.91f);
                p.Clouds = new Color(1f, 1f, 1f, 0.95f);
                p.Peaks = new Color(0.66f, 0.78f, 0.86f);
                p.FarHills = new Color(0.5f, 0.7f, 0.62f);
                p.NearHills = new Color(0.24f, 0.55f, 0.72f);
                p.Ground = new Color(0.12f, 0.34f, 0.55f);
                p.GroundEdge = new Color(0.56f, 0.83f, 0.92f);
                p.Props = new Color(0.5f, 0.68f, 0.6f);
                p.PropScale = 1.6f;
                p.PropArt = new string[0];
            });

            BiomePalette highland = Palette("Highland", p =>
            {
                p.Sky = new Color(0.73f, 0.81f, 0.89f);
                p.Clouds = new Color(0.95f, 0.97f, 1f, 0.95f);
                p.Peaks = new Color(0.89f, 0.93f, 0.98f);
                p.FarHills = new Color(0.66f, 0.71f, 0.81f);
                p.NearHills = new Color(0.51f, 0.57f, 0.68f);
                p.Ground = new Color(0.26f, 0.29f, 0.37f);
                p.GroundEdge = new Color(0.46f, 0.5f, 0.59f);
                p.Props = new Color(0.6f, 0.65f, 0.76f);
                p.PropScale = 2.4f;
                p.PropArt = new[] { "mountain1.png", "mountain2.png", "mountain3.png" };
            });

            BiomePalette night = Palette("Night", p =>
            {
                p.Sky = new Color(0.09f, 0.12f, 0.25f);
                p.Clouds = new Color(0.3f, 0.34f, 0.5f, 0.75f);
                p.Peaks = new Color(0.19f, 0.23f, 0.39f);
                p.FarHills = new Color(0.15f, 0.19f, 0.33f);
                p.NearHills = new Color(0.11f, 0.15f, 0.27f);
                p.Ground = new Color(0.05f, 0.07f, 0.15f);
                p.GroundEdge = new Color(0.16f, 0.2f, 0.32f);
                p.Props = new Color(0.08f, 0.11f, 0.21f);
                p.PropScale = 1.9f;
                p.PropArt = new[] { "castle.png", "tower.png", "temple.png", "tree05.png" };
            });

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Biome library rebuilt in " + Folder);
        }

        /// <summary>
        /// The values one palette is written from, so the call sites read as a colour scheme.
        /// </summary>
        class Draft
        {
            public Color Sky;
            public Color Clouds;
            public Color Peaks;
            public Color FarHills;
            public Color NearHills;
            public Color Ground;
            public Color GroundEdge;
            public Color Props;
            public float PropScale = 1.8f;

            /// <summary>
            /// File names inside the flat background folder.
            /// </summary>
            public string[] PropArt = new string[0];
        }

        static BiomePalette Palette(string label, System.Action<Draft> fill)
        {
            Draft draft = new Draft();
            fill(draft);

            string path = Folder + "/" + label + ".asset";
            BiomePalette palette = LoadOrCreate<BiomePalette>(path);

            SerializedObject serialized = new SerializedObject(palette);
            serialized.FindProperty("label").stringValue = label;
            serialized.FindProperty("sky").colorValue = draft.Sky;
            serialized.FindProperty("clouds").colorValue = draft.Clouds;
            serialized.FindProperty("peaks").colorValue = draft.Peaks;
            serialized.FindProperty("farHills").colorValue = draft.FarHills;
            serialized.FindProperty("nearHills").colorValue = draft.NearHills;
            serialized.FindProperty("ground").colorValue = draft.Ground;
            serialized.FindProperty("groundEdge").colorValue = draft.GroundEdge;
            serialized.FindProperty("props").colorValue = draft.Props;
            serialized.FindProperty("propScale").floatValue = draft.PropScale;

            SerializedProperty sprites = serialized.FindProperty("propSprites");
            sprites.arraySize = draft.PropArt.Length;
            for (int i = 0; i < draft.PropArt.Length; i++)
            {
                sprites.GetArrayElementAtIndex(i).objectReferenceValue =
                    LevelArt.Load(Flat + draft.PropArt[i]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(palette);

            return palette;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
