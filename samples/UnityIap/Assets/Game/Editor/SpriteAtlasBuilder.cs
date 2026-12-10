using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Packs the sprites the game actually uses into two atlases.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The list is read from what the scenes and prefabs depend on rather than written by hand, so an
    /// atlas cannot drift out of step with the game: a sprite that stops being used leaves the atlas on the
    /// next rebuild, and one that starts being used joins it.
    /// </para>
    /// <para>
    /// Gameplay and interface art are kept apart because they are drawn at different moments. Mixing them
    /// would mean loading the menu's art to draw a run, and one atlas page being evicted would cost both.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class SpriteAtlasBuilder
    {
        const string Folder = "Assets/Game/Settings/Atlases";
        const string GameplayPath = Folder + "/Gameplay.spriteatlas";
        const string InterfacePath = Folder + "/Interface.spriteatlas";

        const string ThirdPartyRoot = "Assets/ThirdParty/";
        const string InterfacePackFolder = "Kenney_UIPack/";

        // The three terrain strips are left out of the atlases, and only those three. They are laid end
        // to end with their outermost pixel columns deliberately overlapping - those columns are drawn
        // half transparent so that two of them together make one solid one - and that only composites
        // correctly if the sampler can be trusted at the very edge of the sprite. Inside an atlas the
        // edge sits next to transparent padding, and bilinear sampling blends the two.
        //
        // Everything else from the same pack is a single object drawn once and belongs in the atlas.
        static readonly string[] TiledSprites =
        {
            "Kenney_BackgroundElements/PNG/Flat/hills1.png",
            "Kenney_BackgroundElements/PNG/Flat/hills2.png",
            "Kenney_BackgroundElements/PNG/Flat/pointy_mountains.png"
        };

        static readonly string[] Sources =
        {
            "Assets/Game/Scenes/Game.unity",
            "Assets/Game/Scenes/Playground.unity"
        };

        [MenuItem("Sample/Rebuild Sprite Atlases")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            List<string> gameplay = new List<string>();
            List<string> ui = new List<string>();
            Collect(gameplay, ui);

            Write(GameplayPath, "Gameplay", gameplay);
            Write(InterfacePath, "Interface", ui);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Sample] Sprite atlases rebuilt: {gameplay.Count} gameplay, {ui.Count} interface");
        }

        /// <summary>
        /// Sorts every licensed sprite the scenes and prefabs depend on into gameplay and interface,
        /// leaving out the tiled strips.
        /// </summary>
        static void Collect(List<string> gameplay, List<string> ui)
        {
            List<string> roots = new List<string>(Sources);
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                roots.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            HashSet<string> seen = new HashSet<string>();
            foreach (string dependency in AssetDatabase.GetDependencies(roots.ToArray(), true))
            {
                if (!dependency.StartsWith(ThirdPartyRoot) || !dependency.EndsWith(".png"))
                {
                    continue;
                }

                if (!seen.Add(dependency))
                {
                    continue;
                }

                if (IsTiled(dependency))
                {
                    continue;
                }

                if (dependency.Contains(InterfacePackFolder))
                {
                    ui.Add(dependency);
                }
                else
                {
                    gameplay.Add(dependency);
                }
            }

            gameplay.Sort();
            ui.Sort();
        }

        static bool IsTiled(string assetPath)
        {
            foreach (string tiled in TiledSprites)
            {
                if (assetPath.EndsWith(tiled))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Replaces the contents of one atlas with <paramref name="spritePaths"/> and sets how it packs.
        /// </summary>
        static void Write(string path, string name, List<string> spritePaths)
        {
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, path);
            }

            // Everything currently in the atlas is cleared first, so a sprite that is no longer used does
            // not linger in the build.
            Object[] existing = atlas.GetPackables();
            if (existing != null && existing.Length > 0)
            {
                atlas.Remove(existing);
            }

            List<Object> packables = new List<Object>(spritePaths.Count);
            foreach (string spritePath in spritePaths)
            {
                Object asset = AssetDatabase.LoadAssetAtPath<Object>(spritePath);
                if (asset != null)
                {
                    packables.Add(asset);
                }
            }

            atlas.Add(packables.ToArray());

            atlas.SetIncludeInBuild(true);

            SpriteAtlasPackingSettings packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            atlas.SetPackingSettings(packing);

            SpriteAtlasTextureSettings texture = atlas.GetTextureSettings();
            texture.generateMipMaps = false;

            // The art is a vector render, so the smooth filter that the individual sprites use has to
            // survive being packed.
            texture.filterMode = FilterMode.Bilinear;
            atlas.SetTextureSettings(texture);

            TextureImporterPlatformSettings platform = atlas.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 2048;
            platform.textureCompression = TextureImporterCompression.Compressed;
            atlas.SetPlatformSettings(platform);

            EditorUtility.SetDirty(atlas);
            Debug.Log($"[Sample] {name} atlas holds {packables.Count} sprites");
        }
    }
}
