using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Applies the project's import settings to the licensed art and audio the first time it is imported.
    /// </summary>
    /// <remarks>
    /// <para>
    /// These packs are vector renders, not pixel art, so the pixel art defaults would make every edge
    /// stair-step. Settings are applied only when an asset arrives without a meta file, which leaves any
    /// later hand tuning of a single asset intact and keeps a fresh clone consistent with this one.
    /// </para>
    /// <para>
    /// Not thread-safe; the asset pipeline calls it on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public sealed class ThirdPartyAssetPostprocessor : AssetPostprocessor
    {
        const string ThirdPartyRoot = "Assets/ThirdParty/";

        // The packs are drawn at different native scales. One hundred pixels per unit is what makes the
        // Jumper Pack - the pack this game is built from - land on whole-ish units: its character is
        // 120x201 pixels, so it stands 2 units tall.
        const float PixelsPerUnit = 100f;

        // The character is the only sprite anchored at its feet. Its poses are drawn at different heights,
        // and a centred pivot would make the feet slide up and down as the pose changes.
        const string CharacterFolder = "Kenney_JumperPack/PNG/Players/";

        // The UI art is drawn on a 64 pixel grid with the same rounded corner on every piece, so one
        // border serves all of it. Without a border a panel stretched to any size distorts its corners.
        // Eight pixels is the measured corner radius; a wider border drags the sprite's own highlight
        // along every edge and reads as a glow.
        const string UiFolder = "Kenney_UIPack/";
        const float UiCornerPixels = 8f;

        // A border cannot be larger than the sprite it is cut from. The slider track is sixteen pixels
        // tall and the divider is four, so those get the border only on the axis that has room for it.
        const int UiMinimumSliceSize = (int)(UiCornerPixels * 2f) + 8;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ThirdPartyRoot))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;

            // The nine-slice border is applied on every import, unlike the rest of these settings. It is a
            // property of the art, not a preference: a border that does not match the sprite's corner
            // drags the light top edge along all four sides and every panel grows a white frame.
            if (assetPath.Contains(UiFolder))
            {
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                float horizontal = width >= UiMinimumSliceSize ? UiCornerPixels : 0f;
                float vertical = height >= UiMinimumSliceSize ? UiCornerPixels : 0f;

                TextureImporterSettings border = new TextureImporterSettings();
                importer.ReadTextureSettings(border);
                border.spriteBorder = new Vector4(horizontal, vertical, horizontal, vertical);
                importer.SetTextureSettings(border);
            }

            if (!assetImporter.importSettingsMissing)
            {
                return;
            }

            // Sprite geometry lives on the settings struct rather than on the importer itself, so it is
            // read, edited and written back as one unit.
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = PixelsPerUnit;

            // Full rect is required by the tiled and sliced draw modes the ground and the UI panels use.
            settings.spriteMeshType = SpriteMeshType.FullRect;

            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.mipmapEnabled = false;

            if (assetPath.Contains(CharacterFolder))
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
            }

            importer.SetTextureSettings(settings);
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(ThirdPartyRoot) || !assetImporter.importSettingsMissing)
            {
                return;
            }

            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;

            // Every clip in this game is a short interface sound, so decompressing once at load costs
            // little memory and keeps the first play from stuttering.
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;

            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
        }
    }
}
