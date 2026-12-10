using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Makes the one plain white square the background needs, and imports it as a sprite.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The floor below the platforms used to be built from the pack's ground tiles, and the tiles have a
    /// zigzag pattern drawn into them. Repeated across the screen that pattern lines up into a grid of
    /// vertical stripes, which is what the artefact in the background turned out to be. A floor that is
    /// one flat colour cannot have a seam in it, and a flat colour is also what lets the floor become
    /// water in one biome and sand in the next.
    /// </para>
    /// <para>
    /// It is generated rather than committed as a picture so that what it is - eight by eight, opaque,
    /// white, one unit across - is stated here instead of being a file nobody can check.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class SolidSpriteBuilder
    {
        public const string Path = "Assets/Game/Art/Solid.png";

        const int Size = 8;

        public static Sprite LoadOrCreate()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(Path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));

            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            File.WriteAllBytes(Path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;

            // Eight pixels to the unit, so the sprite is exactly one unit square and anything built from
            // it can be sized by its scale in world units.
            importer.spritePixelsPerUnit = Size;

            // Nothing about a solid square benefits from filtering or mip maps, and point sampling keeps
            // its edges exactly where they are asked to be.
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(Path);
        }
    }
}
