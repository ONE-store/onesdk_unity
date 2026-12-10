using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Import settings for the wood UI kit (<c>Assets/Game/Art/Ui/Wood</c>, drawn by <c>Assets/Game/Art/Ui/Source~/export.html</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The kit is drawn at twice the size it is shown at, so it imports at 200 pixels per unit and a sliced
    /// border of 80 pixels draws 40 reference units wide. The borders are a property of each drawing - where
    /// its corner, its nails or its arrow tip end - so they are listed here, beside each other, rather than
    /// tuned by hand in eighteen meta files. Unlike the third party settings they are applied on every import:
    /// redrawing a sprite and exporting it again must not leave a stale border behind.
    /// </para>
    /// <para>
    /// Not thread-safe; the asset pipeline calls it on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public sealed class WoodUiPostprocessor : AssetPostprocessor
    {
        internal const string Folder = "Assets/Game/Art/Ui/Wood/";

        /// <summary>
        /// Nine-slice border per sprite, in source pixels: left, bottom, right, top.
        /// </summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            // Wide enough to hold the nails, which must never stretch.
            { "wood_board", new Vector4(80, 80, 80, 80) },
            { "wood_plank", new Vector4(48, 48, 48, 48) },
            { "parchment", new Vector4(40, 40, 40, 40) },
            { "card_focus", new Vector4(44, 44, 44, 44) },
            { "button_green", new Vector4(44, 44, 44, 44) },
            { "button_gold", new Vector4(44, 44, 44, 44) },
            { "button_paper", new Vector4(44, 44, 44, 44) },
            { "button_plate", new Vector4(48, 48, 48, 48) },
            // The whole height is border, so nothing between the tip's two slopes is ever stretched; the
            // sign is sized by scaling those borders to its height (UiBuilder sets the multiplier).
            { "arrow_sign", new Vector4(48, 128, 140, 128) },
            { "arrow_plate", new Vector4(48, 128, 140, 128) },
            // A pill: the ends are the whole height.
            { "chip", new Vector4(47, 47, 47, 47) },
            { "check_box", new Vector4(32, 32, 32, 32) },
        };

        /// <summary>
        /// Drawn repeated along a line rather than stretched.
        /// </summary>
        static readonly HashSet<string> Tiled = new HashSet<string> { "wood_grain", "dash", "rope" };

        internal const float PixelsPerUnit = 200f;

        /// <summary>
        /// Imports the kit again, after export.html has written new PNGs or this table has changed.
        /// </summary>
        [MenuItem("Sample/Reimport Wood UI")]
        public static void Reimport()
        {
            AssetDatabase.ImportAsset(Folder.TrimEnd('/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
            {
                return;
            }

            string name = Path.GetFileNameWithoutExtension(assetPath);
            TextureImporter importer = (TextureImporter)assetImporter;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = PixelsPerUnit;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = Borders.TryGetValue(name, out Vector4 border) ? border : Vector4.zero;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = Tiled.Contains(name) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            importer.SetTextureSettings(settings);

            // Small and few, and flat colour with hard outlines, which is what block compression smears.
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
