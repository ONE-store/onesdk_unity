using System.IO;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Generates the small effect prefabs the game pools: landing dust, a coin glint, the ring a second
    /// jump leaves in the air, and the flare of a shield paying out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// All four are the same component. A ring is a circle that grows and fades with no drift, which is
    /// what Puff already does - giving it its own script would have been a second copy of the same four
    /// lines with a different sprite at the top.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class EffectPrefabBuilder
    {
        const string Folder = "Assets/Game/Prefabs/Effects";
        const string ParticleRoot = "Assets/ThirdParty/Kenney_JumperPack/PNG/Particles/";

        public const string DustPath = Folder + "/Dust.prefab";
        public const string SparklePath = Folder + "/Sparkle.prefab";
        public const string RingPath = Folder + "/Ring.prefab";
        public const string BurstPath = Folder + "/Burst.prefab";

        const string UiRoot = "Assets/ThirdParty/Kenney_UIPack/PNG/Grey/Double/";

        [MenuItem("Sample/Rebuild Effect Prefabs")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            Build("Dust", DustPath, ParticleRoot + "smoke.png", new Color(1f, 1f, 1f, 0.55f),
                new Vector2(0f, 0.6f), 0.3f, 0.75f, 0.35f);

            Build("Sparkle", SparklePath, ParticleRoot + "particle_beige.png",
                new Color(1f, 0.87f, 0.35f, 0.95f), new Vector2(0f, 2.2f), 0.5f, 0.1f, 0.3f);

            // An outline rather than a disc: a filled circle expanding out of the character reads as the
            // character exploding. The ring is the pack's own, at the double resolution, because it is
            // drawn whole and drawn large.
            Build("Ring", RingPath, UiRoot + "icon_outline_circle.png", new Color(1f, 1f, 1f, 0.8f),
                Vector2.zero, 0.2f, 1.5f, 0.25f);

            // Wider, slower and warm. A shield paying out is the one moment in a run worth a beat, and
            // the ring of a double jump is a thing that happens twenty times a minute.
            Build("Burst", BurstPath, UiRoot + "icon_outline_circle.png",
                new Color(1f, 0.95f, 0.6f, 0.95f), Vector2.zero, 0.3f, 3.2f, 0.4f);

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Effect prefabs rebuilt in " + Folder);
        }

        static void Build(string name, string path, string spritePath, Color color, Vector2 drift,
            float startScale, float endScale, float lifetime)
        {
            GameObject node = new GameObject(name);

            SpriteRenderer renderer = node.AddComponent<SpriteRenderer>();
            renderer.sprite = LevelArt.Load(spritePath);
            renderer.color = color;

            // Above the ground and the coins but below the character, so an effect never hides the thing
            // the player is actually watching.
            renderer.sortingOrder = 8;

            Puff puff = node.AddComponent<Puff>();
            SerializedObject serialized = new SerializedObject(puff);
            serialized.FindProperty("lifetime").floatValue = lifetime;
            serialized.FindProperty("startScale").floatValue = startScale;
            serialized.FindProperty("endScale").floatValue = endScale;
            serialized.FindProperty("drift").vector2Value = drift;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(node, path);
            Object.DestroyImmediate(node);
        }
    }
}
