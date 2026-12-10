using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Store an Android build is made for.
    /// </summary>
    public enum BuildStore
    {
        /// <summary>
        /// ONE store: no store define. The default, so a project without the define builds for ONE store.
        /// </summary>
        OneStore,
        /// <summary>
        /// Google Play: <see cref="StoreSelection.GooglePlayDefine"/> is set.
        /// </summary>
        GooglePlay,
    }

    /// <summary>
    /// Which store this project builds for, kept as the Android scripting define <see cref="GooglePlayDefine"/>. The
    /// define decides at compile time which store assembly is in the build, so one store's code never ships in the
    /// other store's build.
    /// </summary>
    public static class StoreSelection
    {
        /// <summary>
        /// Android scripting define of the Google Play build.
        /// </summary>
        public const string GooglePlayDefine = "ONESDK_STORE_GOOGLEPLAY";

        /// <summary>
        /// The store the Android scripting defines select now.
        /// </summary>
        public static BuildStore Current => Contains(Defines(), GooglePlayDefine) ? BuildStore.GooglePlay : BuildStore.OneStore;

        /// <summary>
        /// Whether the Android scripting defines select Google Play.
        /// </summary>
        public static bool IsGooglePlay => Current == BuildStore.GooglePlay;

        /// <summary>
        /// Adds or removes <see cref="GooglePlayDefine"/> in the Android scripting defines; other defines are kept.
        /// Scripts recompile after a change.
        /// </summary>
        /// <param name="store">the store to build for</param>
        public static void Set(BuildStore store)
        {
            var defines = Defines();
            var updated = WithStore(defines, store);
            if (!updated.SequenceEqual(defines))
            {
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, updated);
            }
        }

        /// <summary>
        /// Returns <paramref name="defines"/> with the store define set for <paramref name="store"/>. Pure function, for
        /// tests.
        /// </summary>
        internal static string[] WithStore(string[] defines, BuildStore store)
        {
            var others = defines.Where(d => d != GooglePlayDefine);
            return (store == BuildStore.GooglePlay ? others.Append(GooglePlayDefine) : others).ToArray();
        }

        static string[] Defines()
        {
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android, out string[] defines);
            return defines ?? Array.Empty<string>();
        }

        static bool Contains(string[] defines, string define) => Array.IndexOf(defines, define) >= 0;
    }
}
