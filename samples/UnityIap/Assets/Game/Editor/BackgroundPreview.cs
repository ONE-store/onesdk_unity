using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Turns the biome cycle's preview speed-up on and off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The night sky is the half of this background nobody has ever looked at. Reaching it means running
    /// a couple of kilometres, which cannot be done by tapping through a build, so the places that are not
    /// the first one have only ever been checked by reading colours out of a test. Ten times speed puts
    /// each of them on screen within seconds.
    /// </para>
    /// <para>
    /// It is a menu item rather than a field somebody edits because the value must be zero in anything
    /// that ships, and a switch that is turned on by hand is a switch that is left on by hand. Turning it
    /// off is one click and a test fails if the asset is saved with it on.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class BackgroundPreview
    {
        const float SpeedUp = 10f;

        [MenuItem("Sample/Preview Background (10x places)")]
        public static void TurnOn()
        {
            Apply(SpeedUp);
        }

        [MenuItem("Sample/Preview Background - Off")]
        public static void TurnOff()
        {
            Apply(0f);
        }

        static void Apply(float speedUp)
        {
            StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(StageLibraryBuilder.CyclePath);
            if (cycle == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Stage Library first; there is no cycle.");
                return;
            }

            SerializedObject serialized = new SerializedObject(cycle);
            serialized.FindProperty("previewSpeedUp").floatValue = speedUp;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(cycle);
            AssetDatabase.SaveAssets();

            Debug.Log(speedUp > 0f
                ? "[Sample] The background now runs through its places " + speedUp + " times faster. "
                  + "Turn it off before building."
                : "[Sample] The background is back to its real distances.");
        }
    }
}
