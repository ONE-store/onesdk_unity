using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Finds or creates the ScriptableObject settings assets under Assets/Resources so runtime code can Resources.Load them.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; AssetDatabase is used only from the Unity main thread.
    /// </remarks>
    public static class SettingsAssets
    {
        /// <summary>
        /// Folder where a new settings asset is created.
        /// </summary>
        public const string ResourcesFolder = "Assets/Resources";

        /// <summary>
        /// Project path where a new asset named <paramref name="resourceName"/> is created.
        /// </summary>
        public static string AssetPath(string resourceName) => $"{ResourcesFolder}/{resourceName}.asset";

        /// <summary>
        /// The settings asset of type <typeparamref name="T"/>, or null when the project has none.
        /// </summary>
        /// <remarks>
        /// Looks at the default path first, then anywhere in the project, so an asset the developer moved is still found.
        /// The result may sit outside Resources; check it with <see cref="IsLoadableAtRuntime"/>.
        /// </remarks>
        public static T Find<T>(string resourceName) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetPath(resourceName));
            if (asset != null)
            {
                return asset;
            }

            // Reuse an asset created elsewhere rather than create a second one that would shadow it.
            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        /// <summary>
        /// The settings asset of type <typeparamref name="T"/>, created under <see cref="ResourcesFolder"/> and saved when
        /// the project has none.
        /// </summary>
        public static T FindOrCreate<T>(string resourceName) where T : ScriptableObject
        {
            var asset = Find<T>(resourceName);
            if (asset != null)
            {
                return asset;
            }

            if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            {
                Directory.CreateDirectory(ResourcesFolder);
                AssetDatabase.Refresh();
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, AssetPath(resourceName));
            AssetDatabase.SaveAssets();
            Debug.Log($"[ONE SDK] Created settings asset: {AssetPath(resourceName)}");
            return asset;
        }

        /// <summary>
        /// Whether the asset sits where Resources.Load(resourceName) can find it at runtime.
        /// </summary>
        public static bool IsLoadableAtRuntime(ScriptableObject asset, string resourceName)
        {
            if (asset == null)
            {
                return false;
            }

            return IsLoadableAtRuntime(AssetDatabase.GetAssetPath(asset), resourceName);
        }

        /// <summary>
        /// Whether an asset at <paramref name="assetPath"/> is found by Resources.Load(resourceName) in a player: directly
        /// in a Resources folder, and not under an Editor folder, which the player leaves out.
        /// </summary>
        internal static bool IsLoadableAtRuntime(string assetPath, string resourceName)
        {
            var path = "/" + (assetPath ?? string.Empty).Replace('\\', '/');
            var resources = path.LastIndexOf("/Resources/", StringComparison.Ordinal);
            if (resources < 0 || path.IndexOf("/Editor/", StringComparison.Ordinal) >= 0)
            {
                return false;
            }

            var relative = path.Substring(resources + "/Resources/".Length);
            return Path.GetFileNameWithoutExtension(relative) == resourceName && relative.IndexOf('/') < 0;
        }

        /// <summary>
        /// The shared OneStoreSettings asset, or null when the project has none.
        /// </summary>
        public static OneStoreSettings FindCore() => Find<OneStoreSettings>(OneStoreSettings.DefaultResourceName);

        /// <summary>
        /// The shared OneStoreSettings asset, created when the project has none.
        /// </summary>
        public static OneStoreSettings FindOrCreateCore() => FindOrCreate<OneStoreSettings>(OneStoreSettings.DefaultResourceName);
    }
}
