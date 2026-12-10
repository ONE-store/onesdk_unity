using System.IO;
using Sample.Game.Core;
using Sample.OneStore.Purchasing;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;
using Sample.OneStore.Licensing;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Builds the parts every gameplay scene shares: the bootstrap object, the character and the camera.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Both the tuning playground and the real run need exactly the same character, and a character that
    /// differs between them would make the playground useless for judging the game.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class SceneRig
    {
        public const string TuningPath = "Assets/Game/Settings/RunnerTuning.asset";
        const string FrictionlessMaterialPath = "Assets/Game/Settings/Frictionless.physicsMaterial2D";

        // The character stands two units tall, and the capsule is kept narrower than the sprite so the ears
        // never catch on anything.
        const float ColliderWidth = 0.85f;
        const float ColliderHeight = 1.92f;

        /// <summary>
        /// Creates the bootstrap object with the store entry point and the licence gate on it.
        /// </summary>
        public static Storefront CreateBootstrap()
        {
            GameObject bootstrap = new GameObject("Bootstrap");
            GameBootstrap boot = bootstrap.AddComponent<GameBootstrap>();
            // The store entry point lives beside the bootstrap so it exists before any screen asks for it.
            Storefront storefront = bootstrap.AddComponent<Storefront>();
            // The licence gate sits on the same object for the same reason. It is a separate component and a
            // separate assembly from the storefront: a licence check needs no store connection, and keeping
            // the two apart here is what the plugin's own module split looks like from the game's side.
            bootstrap.AddComponent<AppLicense>();
            Wire(boot, ("storefront", storefront));
            return storefront;
        }

        /// <summary>
        /// The licence gate created by <see cref="CreateBootstrap"/>.
        /// </summary>
        public static AppLicense AppLicenseOf(Storefront storefront) => storefront.GetComponent<AppLicense>();

        /// <summary>
        /// Creates the character: collider, body, input, motor and the sprite it is drawn with.
        /// </summary>
        public static GameObject CreatePlayer(RunnerTuning tuning)
        {
            // The root sits at the character's feet. Its poses are drawn at different heights, so anchoring
            // anywhere else would make the feet drift as the pose changes.
            GameObject player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            CapsuleCollider2D collider = player.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Vertical;
            collider.size = new Vector2(ColliderWidth, ColliderHeight);
            collider.offset = new Vector2(0f, ColliderHeight * 0.5f);

            // Ground friction fights the forward speed every physics step, which measured about eleven per
            // cent slower than the tuning asset asks for. The runner's speed is authored, not simulated,
            // so the character slides without friction and the number in the asset is what it runs at.
            collider.sharedMaterial = LoadOrCreateFrictionlessMaterial();

            player.AddComponent<Rigidbody2D>();
            PlayerInputReader input = player.AddComponent<PlayerInputReader>();

            PlayerMotor motor = player.AddComponent<PlayerMotor>();
            Wire(motor, ("tuning", tuning), ("input", input));

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);

            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            // Standing, because the scene opens on the title.
            renderer.sprite = LevelArt.Load(LevelArt.CharacterRoot + "bunny1_stand.png");
            renderer.sortingOrder = 10;

            PlayerVisual playerVisual = visual.AddComponent<PlayerVisual>();
            SerializedObject visualObject = new SerializedObject(playerVisual);
            visualObject.FindProperty("motor").objectReferenceValue = motor;

            SerializedProperty runFrames = visualObject.FindProperty("runFrames");
            runFrames.arraySize = 2;
            runFrames.GetArrayElementAtIndex(0).objectReferenceValue =
                LevelArt.Load(LevelArt.CharacterRoot + "bunny1_walk1.png");
            runFrames.GetArrayElementAtIndex(1).objectReferenceValue =
                LevelArt.Load(LevelArt.CharacterRoot + "bunny1_walk2.png");

            SerializedProperty idleFrames = visualObject.FindProperty("idleFrames");
            idleFrames.arraySize = 2;
            idleFrames.GetArrayElementAtIndex(0).objectReferenceValue =
                LevelArt.Load(LevelArt.CharacterRoot + "bunny1_stand.png");
            idleFrames.GetArrayElementAtIndex(1).objectReferenceValue =
                LevelArt.Load(LevelArt.CharacterRoot + "bunny1_ready.png");

            // The pack draws one airborne pose, so the rise and the fall share it.
            Sprite airborne = LevelArt.Load(LevelArt.CharacterRoot + "bunny1_jump.png");
            visualObject.FindProperty("jumpSprite").objectReferenceValue = airborne;
            visualObject.FindProperty("fallSprite").objectReferenceValue = airborne;
            visualObject.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        /// <summary>
        /// Creates the orthographic main camera that follows <paramref name="target"/>.
        /// </summary>
        public static GameObject CreateCamera(Transform target)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 3.45f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;

            // The size is recomputed by CameraFollow from the visible width the game asks for, so whatever
            // is set here only matters until the first frame.
            camera.orthographicSize = 5.75f;
            camera.backgroundColor = new Color(0.42f, 0.66f, 0.83f);
            camera.clearFlags = CameraClearFlags.SolidColor;

            // Without a listener every sound is played into nothing, and Unity only says so as a warning.
            cameraObject.AddComponent<AudioListener>();

            CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
            Wire(follow, ("target", target));

            return cameraObject;
        }

        /// <summary>
        /// The shared tuning asset, created with its defaults when missing.
        /// </summary>
        public static RunnerTuning LoadOrCreateTuning()
        {
            RunnerTuning tuning = AssetDatabase.LoadAssetAtPath<RunnerTuning>(TuningPath);
            if (tuning != null)
            {
                return tuning;
            }

            // The asset is created on demand so that a fresh clone can build a scene without a manual step
            // first, and so that tuning values survive a rebuild once it exists.
            Directory.CreateDirectory(Path.GetDirectoryName(TuningPath));
            tuning = ScriptableObject.CreateInstance<RunnerTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            AssetDatabase.SaveAssets();
            return tuning;
        }

        /// <summary>
        /// Fills in several serialized references on one component at once.
        /// </summary>
        /// <remarks>
        /// The scene builders set private serialized fields, which only a SerializedObject can reach. Doing
        /// it in one pass per component keeps the builders readable and fails loudly on a field that has
        /// been renamed, rather than leaving a silently empty reference behind.
        /// </remarks>
        public static void Wire(Object target, params (string Property, Object Value)[] assignments)
        {
            SerializedObject serialized = new SerializedObject(target);

            foreach ((string property, Object value) in assignments)
            {
                SerializedProperty found = serialized.FindProperty(property);
                if (found == null)
                {
                    Debug.LogError("[Sample] " + target.GetType().Name + " has no serialized field named "
                                   + property);
                    continue;
                }

                found.objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Fills in one serialized array of references.
        /// </summary>
        public static void WireArray(Object target, string property, params Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty found = serialized.FindProperty(property);

            if (found == null)
            {
                Debug.LogError("[Sample] " + target.GetType().Name + " has no serialized field named "
                               + property);
                return;
            }

            found.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                found.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static PhysicsMaterial2D LoadOrCreateFrictionlessMaterial()
        {
            PhysicsMaterial2D material =
                AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(FrictionlessMaterialPath);
            if (material != null)
            {
                return material;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(FrictionlessMaterialPath));
            material = new PhysicsMaterial2D("Frictionless") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(material, FrictionlessMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
