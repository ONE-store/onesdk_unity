using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Builds the TextMeshPro font assets the game uses, and the outlined material the readouts need.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every face is dynamic. Baking the whole Hangul range into a static atlas would produce a texture
    /// measured in tens of megabytes for the handful of words this game shows, so glyphs are rendered as
    /// they are first needed instead.
    /// </para>
    /// <para>
    /// Three faces, chained as fallbacks: a heavy Latin display face, a heavy Korean display face, and
    /// Noto Sans KR behind both of them to cover any syllable the display face was not drawn for. A label
    /// can therefore mix a Korean word with a number without the studio choosing a font per label.
    /// </para>
    /// <para>
    /// The faces are display weights on purpose. The first two attempts both failed the same way and are
    /// worth recording: a squared display font whose digits read badly at a glance, and then Baloo 2,
    /// which is a variable font whose default instance is Regular - so it was built at book weight and
    /// looked like body text in a document rather than a game.
    /// </para>
    /// <para>
    /// The readouts sit over the sky and the terrain, so they get a material preset with an outline and a
    /// soft drop shadow. That is a preset rather than per-label settings because changing outlineWidth on
    /// a text component clones its material at runtime, once per label, for no gain.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class FontAssetBuilder
    {
        const string OutputFolder = "Assets/Game/Settings/Fonts";

        const string LatinSourcePath = "Assets/ThirdParty/TitanOne/TitanOne-Regular.ttf";
        const string KoreanSourcePath = "Assets/ThirdParty/BlackHanSans/BlackHanSans-Regular.ttf";
        const string CoverageSourcePath = "Assets/ThirdParty/NotoSansKR/NotoSansKR[wght].ttf";

        public const string LatinAssetPath = OutputFolder + "/TitanOne SDF.asset";
        public const string KoreanAssetPath = OutputFolder + "/BlackHanSans SDF.asset";
        public const string CoverageAssetPath = OutputFolder + "/NotoSansKR SDF.asset";

        /// <summary>
        /// Name of the outlined preset, looked up as a sub-asset of the Latin font.
        /// </summary>
        public const string OutlinedMaterialName = "TitanOne SDF Outlined";

        /// <summary>
        /// Name of the heavier outlined preset the title's button labels use.
        /// </summary>
        public const string ThickOutlinedMaterialName = "TitanOne SDF Outlined Thick";

        // A 90 pixel sample with 9 pixels of padding is TextMeshPro's own default for a signed distance
        // field, and it holds up from HUD size to the title.
        const int SamplingPointSize = 90;
        const int AtlasPadding = 9;
        const int AtlasSize = 1024;

        [MenuItem("Sample/Rebuild Font Assets")]
        public static void Rebuild()
        {
            if (!TextMeshProResourceImporter.IsImported)
            {
                Debug.LogError("[Sample] Run Sample > Import TextMesh Pro Resources first. A font asset "
                               + "cannot be built without TextMesh Pro's settings object.");
                return;
            }

            Directory.CreateDirectory(OutputFolder);

            TMP_FontAsset coverage = Build(CoverageSourcePath, CoverageAssetPath);
            TMP_FontAsset korean = Build(KoreanSourcePath, KoreanAssetPath);
            TMP_FontAsset latin = Build(LatinSourcePath, LatinAssetPath);

            if (coverage == null || korean == null || latin == null)
            {
                return;
            }

            // The display face is only drawn for the common syllables, so Noto stands behind it.
            korean.fallbackFontAssetTable = new List<TMP_FontAsset> { coverage };
            latin.fallbackFontAssetTable = new List<TMP_FontAsset> { korean, coverage };
            EditorUtility.SetDirty(korean);
            EditorUtility.SetDirty(latin);

            CreateOutlinedPreset(latin);

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Font assets rebuilt in " + OutputFolder);
        }

        /// <summary>
        /// The outlined preset, or <see langword="null"/> with a warning when it has not been built yet.
        /// </summary>
        const string RobotoMediumSourcePath = "Assets/ThirdParty/Roboto/Roboto-Medium.ttf";
        const string RobotoBoldSourcePath = "Assets/ThirdParty/Roboto/Roboto-Bold.ttf";
        const string NotoMediumSourcePath = "Assets/ThirdParty/NotoSansKR/NotoSansKR-Medium.ttf";
        const string NotoBoldSourcePath = "Assets/ThirdParty/NotoSansKR/NotoSansKR-Bold.ttf";

        public const string DebugMediumAssetPath = OutputFolder + "/Roboto Medium SDF.asset";
        public const string DebugBoldAssetPath = OutputFolder + "/Roboto Bold SDF.asset";
        const string NotoMediumAssetPath = OutputFolder + "/NotoSansKR Medium SDF.asset";
        const string NotoBoldAssetPath = OutputFolder + "/NotoSansKR Bold SDF.asset";

        /// <summary>
        /// The IAP debug screen's faces, the ones its design was made with: Roboto Medium or Bold for Latin text and
        /// numbers, with the matching Noto Sans KR weight behind it for Korean. Built on first use, like the game's.
        /// </summary>
        public static TMP_FontAsset LoadOrBuildDebugFont(bool bold)
        {
            TMP_FontAsset roboto = Build(bold ? RobotoBoldSourcePath : RobotoMediumSourcePath, bold ? DebugBoldAssetPath : DebugMediumAssetPath);
            TMP_FontAsset noto = Build(bold ? NotoBoldSourcePath : NotoMediumSourcePath, bold ? NotoBoldAssetPath : NotoMediumAssetPath);
            if (roboto == null || noto == null)
            {
                return roboto;
            }

            if (roboto.fallbackFontAssetTable == null || !roboto.fallbackFontAssetTable.Contains(noto))
            {
                roboto.fallbackFontAssetTable = new List<TMP_FontAsset> { noto };
                EditorUtility.SetDirty(roboto);
                AssetDatabase.SaveAssets();
            }

            return roboto;
        }

        public static Material LoadOutlinedMaterial()
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(LatinAssetPath);
            foreach (Object asset in all)
            {
                if (asset is Material material && material.name == OutlinedMaterialName)
                {
                    return material;
                }
            }

            Debug.LogWarning("[Sample] The outlined font material is missing; run Sample > Rebuild Font "
                             + "Assets. Readouts will be drawn without an outline.");
            return null;
        }

        /// <summary>
        /// Adds the outlined preset to the Latin font asset, unless it is already there.
        /// </summary>
        static void CreateOutlinedPreset(TMP_FontAsset latin)
        {
            if (LoadExistingPreset() != null)
            {
                return;
            }

            Material preset = new Material(latin.material) { name = OutlinedMaterialName };

            // Both effects are shader features, so the keyword has to be turned on as well as the value
            // set; a width on its own compiles out and the label renders plain.
            preset.EnableKeyword("OUTLINE_ON");
            preset.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
            preset.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.11f, 0.13f, 0.17f));

            preset.EnableKeyword("UNDERLAY_ON");
            preset.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.35f));
            preset.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            preset.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
            preset.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);

            AssetDatabase.AddObjectToAsset(preset, latin);
        }

        /// <summary>
        /// A heavier outline for the small words under the title's icon buttons, created on first use.
        /// </summary>
        /// <remarks>
        /// At 28 points the readouts' outline is a hairline, and these words sit over the clouds, where
        /// white on near white with a hairline edge all but disappears. Created here rather than in
        /// Rebuild so that the title can gain it without the three font assets being rebuilt. Returns
        /// <see langword="null"/> when the outlined preset it is copied from does not exist yet.
        /// </remarks>
        public static Material LoadThickOutlinedMaterial()
        {
            Material thick = LoadExistingPreset(ThickOutlinedMaterialName);
            if (thick != null)
            {
                return thick;
            }

            Material outlined = LoadExistingPreset(OutlinedMaterialName);
            if (outlined == null)
            {
                return null;
            }

            thick = new Material(outlined) { name = ThickOutlinedMaterialName };
            thick.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            AssetDatabase.AddObjectToAsset(thick, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LatinAssetPath));
            AssetDatabase.SaveAssets();
            return thick;
        }

        /// <summary>
        /// Name of the preset for words on the wood UI: cream or white letters edged in the wood's ink.
        /// </summary>
        public const string WoodOutlinedMaterialName = "TitanOne SDF Wood";

        /// <summary>
        /// The outline every label on the wood kit wears - signs, green buttons, chips, the icon captions -
        /// created on first use like the thick preset.
        /// </summary>
        /// <remarks>
        /// The readouts' outline is a blue-black made for the sky; on brown planks it reads as a second,
        /// colder colour. This one is the kit's own ink (the outline of every sprite in Wood/), and as heavy as
        /// the thick preset because the words sit on busy wood grain. Returns <see langword="null"/> when the
        /// outlined preset it is copied from does not exist yet.
        /// </remarks>
        public static Material LoadWoodOutlinedMaterial()
        {
            Material wood = LoadExistingPreset(WoodOutlinedMaterialName);
            if (wood != null)
            {
                return wood;
            }

            Material outlined = LoadExistingPreset(OutlinedMaterialName);
            if (outlined == null)
            {
                return null;
            }

            wood = new Material(outlined) { name = WoodOutlinedMaterialName };
            wood.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            wood.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.29f, 0.17f, 0.08f));
            AssetDatabase.AddObjectToAsset(wood, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LatinAssetPath));
            AssetDatabase.SaveAssets();
            return wood;
        }

        /// <summary>
        /// A preset stored inside the Latin font asset, or <see langword="null"/> without creating one.
        /// </summary>
        static Material LoadExistingPreset(string name = OutlinedMaterialName)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(LatinAssetPath);
            foreach (Object asset in all)
            {
                if (asset is Material material && material.name == name)
                {
                    return material;
                }
            }

            return null;
        }

        /// <summary>
        /// The font asset at <paramref name="assetPath"/>, created as a dynamic atlas only when missing.
        /// </summary>
        /// <remarks>
        /// An existing asset is returned untouched, so glyphs it has already rendered are kept. Returns
        /// <see langword="null"/>, and logs an error, when the source font is missing.
        /// </remarks>
        static TMP_FontAsset Build(string sourcePath, string assetPath)
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                Debug.LogError("[Sample] Missing font source: " + sourcePath);
                return null;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, SamplingPointSize, AtlasPadding,
                GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic);

            AssetDatabase.CreateAsset(asset, assetPath);

            // The atlas texture and the material are part of the font asset rather than files of their own.
            asset.atlasTextures[0].name = Path.GetFileNameWithoutExtension(assetPath) + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            return asset;
        }
    }
}
