using System.IO;
using Sample.Game.Runner;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Rebuilds the fixed playground used to tune how the character feels and to test it automatically.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The real game streams random chunks, which is the wrong thing to judge a jump against: the layout
    /// has to be identical every time before a change in the tuning asset can be felt, or measured. This
    /// scene is that fixed layout.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class PlaygroundSceneBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/Playground.unity";

        /// <summary>
        /// One run of platform pieces laid end to end.
        /// </summary>
        struct PlatformGroup
        {
            public float StartX;
            public float TopY;
            public int PieceCount;
            public bool Small;
        }

        // A single jump carries about 4.1 units at the starting speed, which is what sets the gaps: a
        // relaxed one, one that needs the whole arc, then one that only the second jump clears. The last
        // gap also offers a raised stepping stone, and walking off its edge is what exercises coyote time.
        static readonly PlatformGroup[] Platforms =
        {
            new PlatformGroup { StartX = -8f, TopY = 0f, PieceCount = 6 },
            new PlatformGroup { StartX = 17.8f, TopY = 0f, PieceCount = 2 },
            new PlatformGroup { StartX = 29f, TopY = 0f, PieceCount = 2 },
            new PlatformGroup { StartX = 42.6f, TopY = 0f, PieceCount = 3 },
            new PlatformGroup { StartX = 57f, TopY = 2.2f, PieceCount = 1, Small = true },
            new PlatformGroup { StartX = 62f, TopY = 0f, PieceCount = 8 },

            // The ramp section. It sits well past everything above so that the jump measurements are
            // taken on ground that has not changed, and the slope tests move the character here rather
            // than running it the whole way.
            new PlatformGroup { StartX = RampSectionX, TopY = 0f, PieceCount = 4 },
            new PlatformGroup { StartX = 119f, TopY = 0.95f, PieceCount = 2 },
            new PlatformGroup { StartX = 130.4f, TopY = 2.85f, PieceCount = 2 },
            new PlatformGroup { StartX = 141.8f, TopY = 0.95f, PieceCount = 2 },
            new PlatformGroup { StartX = 153.2f, TopY = 0f, PieceCount = 4 }
        };

        /// <summary>
        /// Where the level ground before the first ramp begins. The slope tests start here.
        /// </summary>
        public const float RampSectionX = 100f;

        /// <summary>
        /// One ramp, given as the two platform ends it joins.
        /// </summary>
        struct RampRun
        {
            public float Left;
            public float Bottom;
            public float Run;
            public float Rise;
        }

        // Up gently, up steeply, down steeply, down gently. Both angles are met going each way, and each
        // one has level ground either side so a measurement can be taken on the ramp alone.
        static readonly RampRun[] Ramps =
        {
            new RampRun { Left = 115.2f, Bottom = 0f, Run = 3.8f, Rise = 0.95f },
            new RampRun { Left = 126.6f, Bottom = 0.95f, Run = 3.8f, Rise = 1.9f },
            new RampRun { Left = 138f, Bottom = 2.85f, Run = 3.8f, Rise = -1.9f },
            new RampRun { Left = 149.4f, Bottom = 0.95f, Run = 3.8f, Rise = -0.95f }
        };

        [MenuItem("Sample/Rebuild Playground Scene")]
        public static void Rebuild()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // The tuning asset is fetched after the new scene exists. Closing the previous scene unloads
            // assets that nothing in the editor holds any more, which would leave a reference taken before
            // this point pointing at a destroyed object, and the scene would be saved with an empty field.
            RunnerTuning tuning = SceneRig.LoadOrCreateTuning();

            SceneRig.CreateBootstrap();
            GameObject player = SceneRig.CreatePlayer(tuning);
            SceneRig.CreateCamera(player.transform);
            CreatePlatforms();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Sample] Playground scene rebuilt at " + ScenePath);
        }

        static void CreatePlatforms()
        {
            GameObject root = new GameObject("Playground");

            for (int group = 0; group < Platforms.Length; group++)
            {
                PlatformGroup platform = Platforms[group];
                float pieceWidth = LevelArt.WidthOf(platform.Small);

                for (int piece = 0; piece < platform.PieceCount; piece++)
                {
                    LevelArt.CreatePlatform(root.transform, "Platform " + group + "-" + piece, platform.Small,
                        platform.StartX + pieceWidth * piece, platform.TopY);
                }
            }

            for (int i = 0; i < Ramps.Length; i++)
            {
                RampRun ramp = Ramps[i];
                LevelArt.CreateSlope(root.transform, "Ramp " + i, ramp.Left, ramp.Bottom, ramp.Run,
                    ramp.Rise);
            }
        }
    }
}
