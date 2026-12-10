using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Forces the licensed art and audio through the import rules again.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Most import settings are applied only the first time an asset arrives, so that a value tuned by
    /// hand survives. When a rule itself changes - the nine-slice border, say - the assets already in the
    /// project keep the old one until they are imported again, and this is what does that.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class ThirdPartyReimporter
    {
        const string Root = "Assets/ThirdParty";

        [MenuItem("Sample/Reimport Third-Party Assets")]
        public static void Reimport()
        {
            AssetDatabase.ImportAsset(Root, ImportAssetOptions.ImportRecursive
                                            | ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Third-party assets reimported through the current import rules.");
        }
    }
}
