using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// The white shapes the IAP debug screen is drawn with: rounded squares, rings of a border's width around them
    /// (a frame and its face use matching radii, so the border is the same width round the corners) and a pill, all
    /// 9-sliced so that any size keeps the corner radius. Written once as PNGs under Assets/Game/Art/Debug and
    /// imported at 100 pixels per unit, so one texture pixel is one canvas unit and the radii are what the design says.
    /// </summary>
    internal static class DebugSpriteBuilder
    {
        const string Folder = "Assets/Game/Art/Debug";
        const int Size = 72;

        /// <summary>Radius 20: cards, and the faces of frames drawn with <see cref="Ring"/>.</summary>
        public static Sprite Rounded() => LoadOrCreate(Folder + "/Rounded20.png", radius: 20);

        /// <summary>The face inside a ring of <paramref name="border"/>: radius 20 less the border, for the inset.</summary>
        public static Sprite Face(int border) => LoadOrCreate(Folder + $"/Rounded{20 - border}.png", radius: 20 - border);

        /// <summary>A ring <paramref name="border"/> wide with an outer radius of 20: a button's or a row's frame.</summary>
        public static Sprite Ring(int border) => LoadOrCreate(Folder + $"/Ring20x{border}.png", radius: 20, ring: border);

        /// <summary>Radius 32, which a smaller pill scales down to its half height: chips, tabs, badges, the close button.</summary>
        public static Sprite Pill() => LoadOrCreate(Folder + "/Pill32.png", radius: 32);

        static Sprite LoadOrCreate(string path, int radius, int ring = 0)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(Folder);
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[Size * Size];
            const int samples = 4;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Supersampled coverage of the rounded square, for a smooth edge at any scale.
                    int inside = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = x + (sx + 0.5f) / samples;
                            float py = y + (sy + 0.5f) / samples;
                            if (Covered(px, py, radius, 0) && !(ring > 0 && Covered(px, py, radius - ring, ring)))
                            {
                                inside++;
                            }
                        }
                    }

                    byte alpha = (byte)Mathf.RoundToInt(255f * inside / (samples * samples));
                    pixels[y * Size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            // The slice border is the radius plus one pixel of the straight edge, so the corners never stretch.
            float border = Mathf.Max(radius, ring) + 1;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Whether a point is inside the rounded square of <paramref name="radius"/> inset by <paramref name="inset"/>.
        /// </summary>
        static bool Covered(float px, float py, int radius, int inset)
        {
            if (px < inset || py < inset || px > Size - inset || py > Size - inset)
            {
                return false;
            }

            float cx = Mathf.Clamp(px, inset + radius, Size - inset - radius);
            float cy = Mathf.Clamp(py, inset + radius, Size - inset - radius);
            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
