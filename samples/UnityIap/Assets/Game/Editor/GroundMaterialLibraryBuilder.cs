using System.IO;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Writes the ground materials and the order the run travels through them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The Jumper Pack ships five grounds - grass, sand, stone, wood and snow - drawn in one hand and, as
    /// it turns out, at exactly the same size: every wide piece is 380 by 94 pixels and every small one
    /// 201 by 100. So a material is a swap of two sprites and nothing else, and none of the layout numbers
    /// move. That is the whole reason this is cheap.
    /// </para>
    /// <para>
    /// The pack's cake pieces are left out; they do not belong beside the rest. The broken variant of
    /// each ground is not a ground of its own: it is the same slab with cracks through it, so each
    /// material carries it as the cracked look of its ground, drawn under the chunks that are traps.
    /// </para>
    /// <para>
    /// Built from code for the same reason the biomes are: the values are reviewable in a diff and the
    /// whole set can be rebuilt identically.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class GroundMaterialLibraryBuilder
    {
        const string Folder = "Assets/Game/Settings/Ground";
        const string Environment = "Assets/ThirdParty/Kenney_JumperPack/PNG/Environment/";

        public const string CyclePath = Folder + "/GroundMaterialCycle.asset";

        /// <summary>
        /// How far the run travels on one material.
        /// </summary>
        /// <remarks>
        /// About a dozen chunks. Short enough that a run passes through several grounds, long enough that
        /// a ground reads as a place rather than as the generator changing its mind.
        /// </remarks>
        const float MetresPerBand = 200f;

        static readonly (string Label, string File)[] Materials =
        {
            ("Grass", "ground_grass"),
            ("Sand", "ground_sand"),
            ("Stone", "ground_stone"),
            ("Wood", "ground_wood"),
            ("Snow", "ground_snow")
        };

        [MenuItem("Sample/Rebuild Ground Material Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            GroundMaterialSet[] built = new GroundMaterialSet[Materials.Length];
            for (int i = 0; i < Materials.Length; i++)
            {
                built[i] = BuildMaterial(Materials[i].Label, Materials[i].File);
            }

            GroundMaterialCycle cycle = LoadOrCreate<GroundMaterialCycle>(CyclePath);
            cycle.SetAuthoredValues(built, MetresPerBand);
            EditorUtility.SetDirty(cycle);

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Rebuilt " + built.Length + " ground materials in " + Folder);
        }

        static GroundMaterialSet BuildMaterial(string label, string file)
        {
            GroundMaterialSet set = LoadOrCreate<GroundMaterialSet>(Folder + "/" + label + ".asset");

            Sprite wide = LevelArt.Load(Environment + file + ".png");
            Sprite small = LevelArt.Load(Environment + file + "_small.png");
            Sprite wideBroken = LevelArt.Load(Environment + file + "_broken.png");
            Sprite smallBroken = LevelArt.Load(Environment + file + "_small_broken.png");

            set.SetAuthoredValues(label, wide, small, wideBroken, smallBroken);
            EditorUtility.SetDirty(set);
            return set;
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
