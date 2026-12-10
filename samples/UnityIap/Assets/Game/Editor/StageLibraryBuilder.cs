using System.Collections.Generic;
using System.IO;
using Sample.Game.Core;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Writes the places the run travels through, and the order it meets them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The five palettes were already drawn and their silhouettes already chosen, so promoting them to
    /// places costs an environment and a choice of ground each. Cutting the set down to three would have
    /// thrown away work that is finished and checked.
    /// </para>
    /// <para>
    /// The order matters more than it looks. Three bright places, then a dim one, then a dark one: the
    /// light comes down gradually and goes back up in one step when the loop comes round, which reads as
    /// a night ending rather than as a light switch.
    /// </para>
    /// <para>
    /// Every place ships with ordinary air. The gravity fields exist for a place that has not been
    /// designed yet, and a test fails the moment one of them is set to something else, because a jump
    /// under different gravity is a different jump and every gap in the library was measured under this
    /// one.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class StageLibraryBuilder
    {
        const string Folder = "Assets/Game/Settings/Stages";
        const string Biomes = "Assets/Game/Settings/Biomes/";
        const string GroundFolder = "Assets/Game/Settings/Ground/";
        const string CurvePath = "Assets/Game/Settings/DifficultyCurve.asset";

        public const string CyclePath = Folder + "/StageCycle.asset";

        /// <summary>
        /// How far the run travels in one place.
        /// </summary>
        /// <remarks>
        /// Six hundred metres is about eighty five seconds at the speed the game opens at. The old value
        /// was 240, which was really a day length rather than a distance between places, and at that rate
        /// somewhere new arrived every thirty four seconds - which is not a place, it is a flicker. A long
        /// run now passes through a handful of them and a short one stays in the first, which is the right
        /// way round: the further you get, the more you see.
        /// </remarks>
        const float MetresPerStage = 600f;

        /// <summary>
        /// How much of that is spent handing over. Twenty eight seconds at the opening speed.
        /// </summary>
        const float BlendMetres = 200f;

        /// <summary>
        /// One place as authored: its name, palette, grounds, props and air.
        /// </summary>
        struct Entry
        {
            public string Id;
            public TextKey Name;
            public string Palette;
            public string[] Ground;

            /// <summary>
            /// File names in the environment folder, without the extension.
            /// </summary>
            public string[] Props;

            public float CoinDensity;
            public StageEnvironment Air;
        }

        static readonly Entry[] Places =
        {
            new Entry
            {
                Id = "meadow", Name = TextKey.StageMeadow, Palette = "Meadow", Ground = new[] { "Grass", "Stone" },
                Props = new[] { "grass1", "grass2", "mushroom_red", "mushroom_brown" },
                CoinDensity = 1f, Air = StageEnvironment.Default
            },

            new Entry
            {
                Id = "desert", Name = TextKey.StageDesert, Palette = "Desert", Ground = new[] { "Sand", "Stone" },
                Props = new[] { "cactus", "grass_brown1" },
                CoinDensity = 1f,
                Air = new StageEnvironment
                {
                    Nightness = 0f, GravityScale = 1f, FallSpeedScale = 1f,
                    ParticleCount = 40,
                    ParticleTint = new Color(0.95f, 0.85f, 0.62f, 0.5f),
                    ParticleDrift = new Vector2(2.6f, -0.35f)
                }
            },

            new Entry
            {
                // Boardwalk first, then the sand. Opening on sand would make the desert and the coast the
                // same ground underfoot at the moment one becomes the other.
                Id = "coast", Name = TextKey.StageCoast, Palette = "Coast", Ground = new[] { "Wood", "Sand" },
                Props = new[] { "grass2" },
                CoinDensity = 1f, Air = StageEnvironment.Default
            },

            // Higher up and already losing the light, which is what makes the night that follows arrive
            // rather than switch on.
            new Entry
            {
                Id = "highland", Name = TextKey.StageHighland, Palette = "Highland", Ground = new[] { "Stone", "Snow" },
                Props = new[] { "grass_brown1", "grass_brown2" },
                CoinDensity = 1f,
                Air = new StageEnvironment
                {
                    Nightness = 0.15f, GravityScale = 1f, FallSpeedScale = 1f,
                    ParticleCount = 0, ParticleTint = Color.white, ParticleDrift = Vector2.zero
                }
            },

            new Entry
            {
                // Wood first: the highland before it opens on stone, and two places that meet on the same
                // ground are two places the player cannot feel the change between.
                Id = "night", Name = TextKey.StageNight, Palette = "Night", Ground = new[] { "Wood", "Stone" },

                // Bare. Nothing on the ground is part of what makes it night, and every plant here would
                // be a shape the dark has to explain.
                Props = new string[0],
                CoinDensity = 1f,
                Air = new StageEnvironment
                {
                    Nightness = 1f, GravityScale = 1f, FallSpeedScale = 1f,
                    ParticleCount = 0, ParticleTint = Color.white, ParticleDrift = Vector2.zero
                }
            }
        };

        [MenuItem("Sample/Rebuild Stage Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            DifficultyCurve curve = AssetDatabase.LoadAssetAtPath<DifficultyCurve>(CurvePath);
            if (curve == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Chunk Library first; there is no curve.");
                return;
            }

            StageDefinition[] built = new StageDefinition[Places.Length];
            for (int i = 0; i < Places.Length; i++)
            {
                built[i] = BuildStage(Places[i], curve);
            }

            StageCycle cycle = LoadOrCreate<StageCycle>(CyclePath);
            cycle.SetAuthoredValues(built, MetresPerStage, BlendMetres);
            EditorUtility.SetDirty(cycle);

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Rebuilt " + built.Length + " stages in " + Folder);
        }

        /// <summary>
        /// Loads the plants a place grows, skipping any the pack turns out not to have.
        /// </summary>
        static Sprite[] BuildProps(string[] names)
        {
            if (names == null || names.Length == 0)
            {
                return new Sprite[0];
            }

            List<Sprite> sprites = new List<Sprite>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                Sprite sprite = LevelArt.Load(LevelArt.EnvironmentRoot + names[i] + ".png");
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            return sprites.ToArray();
        }

        /// <summary>
        /// Writes one place's asset, logging an error for a palette or ground that has not been built.
        /// </summary>
        static StageDefinition BuildStage(Entry entry, DifficultyCurve curve)
        {
            StageDefinition stage = LoadOrCreate<StageDefinition>(Folder + "/" + entry.Id + ".asset");

            BiomePalette palette = AssetDatabase.LoadAssetAtPath<BiomePalette>(
                Biomes + entry.Palette + ".asset");
            if (palette == null)
            {
                Debug.LogError("[Sample] " + entry.Palette + " is missing; run Rebuild Biome Library.");
            }

            stage.SetAuthoredValues(
                entry.Id,
                entry.Name,
                palette,
                BuildGround(entry.Id, entry.Ground),

                // No place brings chunks of its own yet. Every one it named would have to be pooled
                // before the run starts, so they are only worth adding when a place needs ground the
                // shared library cannot draw.
                null,
                curve,
                entry.CoinDensity,
                BuildProps(entry.Props),
                entry.Air);

            EditorUtility.SetDirty(stage);
            return stage;
        }

        /// <summary>
        /// The ground this place is made of, as a band cycle of its own.
        /// </summary>
        static GroundMaterialCycle BuildGround(string id, string[] materials)
        {
            GroundMaterialCycle cycle =
                LoadOrCreate<GroundMaterialCycle>(Folder + "/" + id + "-ground.asset");

            GroundMaterialSet[] sets = new GroundMaterialSet[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                sets[i] = AssetDatabase.LoadAssetAtPath<GroundMaterialSet>(
                    GroundFolder + materials[i] + ".asset");

                if (sets[i] == null)
                {
                    Debug.LogError("[Sample] " + materials[i] + " is missing; run Rebuild Ground "
                                   + "Material Library.");
                }
            }

            // Longer than the shared band, because a place only lasts 600 m and a 200 m band would give
            // it three stretches of ground where two reads as deliberate.
            cycle.SetAuthoredValues(sets, 300f);
            EditorUtility.SetDirty(cycle);
            return cycle;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
