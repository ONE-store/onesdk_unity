using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Brings TextMeshPro's own default assets into the project.
    /// </summary>
    /// <remarks>
    /// <para>
    /// TextMeshPro cannot build a font asset without its settings object, and that object ships inside the
    /// package as a unitypackage that every project has to import once. Doing it from code keeps a fresh
    /// clone one menu item away from a working build instead of relying on someone remembering the step.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class TextMeshProResourceImporter
    {
        const string EssentialResources = "Package Resources/TMP Essential Resources.unitypackage";
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static bool IsImported => AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath) != null;

        [MenuItem("Sample/Import TextMesh Pro Resources")]
        public static void Import()
        {
            if (IsImported)
            {
                Debug.Log("[Sample] TextMesh Pro resources are already present.");
                return;
            }

            UnityEditor.PackageManager.PackageInfo package =
                UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
            if (package == null)
            {
                Debug.LogError("[Sample] Could not locate the package that provides TextMesh Pro.");
                return;
            }

            string archive = Path.Combine(package.resolvedPath, EssentialResources);
            if (!File.Exists(archive))
            {
                Debug.LogError("[Sample] TextMesh Pro essential resources are missing at " + archive);
                return;
            }

            // The import is queued rather than immediate, so the font assets have to be built by a later
            // run of the editor once these assets exist.
            AssetDatabase.ImportPackage(archive, false);
            Debug.Log("[Sample] Importing TextMesh Pro resources from " + archive);
        }
    }
}
