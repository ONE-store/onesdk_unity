using System.Collections.Generic;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Lays out the bands of scenery behind the level, the silhouettes on the ridge and the sky.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The pack ships three strips that repeat horizontally, and those are the terrain. Everything that
    /// makes one place look different from another is colour, applied at runtime by
    /// <see cref="BackgroundDirector"/>; the colours set here are only what the scene shows when it is
    /// opened in the editor.
    /// </para>
    /// <para>
    /// Depth is how much of the camera's movement a band copies: zero leaves it fixed in the world so it
    /// rushes past, one pins it to the camera so it never appears to move. Higher is further away.
    /// </para>
    /// <para>
    /// Two things about the strips decide the layout, and one of them cost a while to find.
    /// </para>
    /// <para>
    /// They are filled solid below their silhouette, so each one's flat bottom edge has to be hidden by
    /// the band in front of it or it reads as a horizon line drawn across the sky. And they are only a
    /// little over a unit tall against a view seventeen units high, so they are scaled up or they look
    /// like ribbons along the bottom.
    /// </para>
    /// <para>
    /// The other one: a strip is 1001 pixels wide and its first and last columns are half transparent -
    /// 191 and 63 out of 255 - because they are meant to be laid overlapping. Tiled at their full 1001
    /// pixels they sit side by side instead, two part-transparent columns together, and the result is a
    /// pale vertical line down the screen at every seam. That was the artefact in the background. Tiles
    /// are spaced two pixels short of the sprite so the soft columns are covered by the opaque ones next
    /// to them, which makes every seam fully opaque whichever tile happens to draw first.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class BackgroundBuilder
    {
        const string FlatRoot = "Assets/ThirdParty/Kenney_BackgroundElements/PNG/Flat/";
        const string SkyRoot = "Assets/ThirdParty/Kenney_BackgroundElements/PNG/";

        const int TilesPerBand = 3;

        /// <summary>
        /// Width of a terrain strip in world units, as the sprite is authored.
        /// </summary>
        const float StripWidth = 10.01f;

        /// <summary>
        /// How much of a strip is covered by the next one along. Two pixels at a hundred pixels to the
        /// unit, which is what it takes for both soft edge columns to end up under an opaque one.
        /// </summary>
        const float StripOverlap = 0.02f;

        /// <summary>
        /// Everything the scene builder has to hand to the background director.
        /// </summary>
        internal struct Result
        {
            public SpriteRenderer[] Clouds;
            public SpriteRenderer[] Peaks;
            public SpriteRenderer[] FarHills;
            public SpriteRenderer[] NearHills;
            public SpriteRenderer[] Ground;
            public SpriteRenderer[] GroundEdge;

            public SpriteRenderer Sun;
            public SpriteRenderer SunHalo;
            public SpriteRenderer Moon;
            public SkyBodyPulse SunPulse;
            public StarField Stars;

            public PropBand Props;
            public SkyBirds Birds;
            public StageParticles Particles;
        }

        /// <summary>
        /// One repeating strip of scenery.
        /// </summary>
        struct Band
        {
            public string Name;
            public string Sprite;

            /// <summary>
            /// How much the strip is enlarged, so it reads at the size of the view.
            /// </summary>
            public float Scale;

            public float Depth;

            /// <summary>
            /// Height of the sprite's centre, in world units.
            /// </summary>
            public float CentreY;

            public int SortingOrder;
            public Color Tint;
        }

        // Laid out back to front, each band's bottom tucked behind the one in front of it. Clouds are
        // separate puffs rather than a strip: a filled cloud strip has nothing in front of it to hide its
        // bottom edge, which is what produced a hard line across the middle of the sky.
        static readonly Band Peaks = new Band
        {
            Name = "Peaks", Sprite = FlatRoot + "pointy_mountains.png", Scale = 3f,
            Depth = 0.86f, CentreY = 2.4f, SortingOrder = -50,
            Tint = new Color(0.72f, 0.82f, 0.9f)
        };

        static readonly Band FarHills = new Band
        {
            Name = "Far hills", Sprite = FlatRoot + "hills2.png", Scale = 2.6f,
            Depth = 0.74f, CentreY = 0.9f, SortingOrder = -40,
            Tint = new Color(0.66f, 0.82f, 0.72f)
        };

        static readonly Band NearHills = new Band
        {
            Name = "Near hills", Sprite = FlatRoot + "hills1.png", Scale = 2.2f,
            Depth = 0.58f, CentreY = -0.2f, SortingOrder = -30,
            Tint = new Color(0.55f, 0.76f, 0.58f)
        };

        // Clouds drift high in the sky and never touch the terrain bands.
        static readonly string[] CloudSprites =
        {
            "cloud1.png", "cloud3.png", "cloud5.png", "cloud7.png", "cloud9.png"
        };

        const float CloudDepth = 0.9f;
        const float CloudBandWidth = 16f;
        const int CloudsPerTile = 3;
        // The view reaches 9.2 units above the ground, where portrait reached 13.5, so clouds that used
        // to fill the sky now sit above the top of the screen.
        const float CloudMinY = 4f;
        const float CloudMaxY = 8f;
        const int CloudSortingOrder = -60;
        const int CloudSeed = 20260918;

        // The silhouettes stand between the two hill bands, so they are read as being on the far ridge
        // rather than on the ground the player is running along.
        const float PropDepth = 0.66f;
        const float PropBandWidth = 13f;
        const int PropsPerTile = 3;
        const float PropStandY = 0.1f;
        const int PropSortingOrder = -35;
        const int PropSeed = 771;

        // The floor below the platforms. The level is a chain of floating islands and with nothing beneath
        // them the gaps look like sky rather than like somewhere to fall. It is one flat colour: a floor
        // built from the pack's ground tiles carried their zigzag pattern, which repeated into a grid of
        // vertical stripes, and a flat colour is also what lets it be water in one biome and sand in the
        // next.
        const float FloorDepth = 0.34f;
        // Just under the platforms, whose walking surface is at zero and whose art reaches down to
        // -0.94. Any lower and a gap shows the green of the hills behind it, which reads as ground
        // rather than as somewhere to fall.
        const float FloorTopY = -1.1f;
        const float FloorHeight = 6f;
        const float FloorEdgeHeight = 0.22f;
        const float FloorTileWidth = 12f;
        const int FloorSortingOrder = -20;

        // The sun and the moon share one place in the view, so that one fades out exactly where the other
        // fades in. Both are held against the camera rather than parallaxed: see SkyAnchor.
        //
        // Just right of centre, and high. The offset is a fraction of the half width and half height, not a
        // viewport point, so 0.1 across is a tenth of the way from the middle to the edge - a little past
        // the middle of the screen.
        //
        // Far right was worse: that is the coin readout during a run and the whole button stack on the
        // title, and the sun spent both of those hidden. Straight up is no better, because the distance
        // readout is there now. So: the same column, as high as it can go without reaching the readouts.
        //
        // The height is a measured ceiling, not a taste. On the shortest canvas a phone hands back the
        // readouts come down to 83% of the way up; the halo is a further 9% of the view tall; so the
        // middle of the sun cannot go above 74%, which is an offset of 0.48. 0.46 sits under that.
        //
        // Going lower instead does not buy a clear sky. The clouds are scattered between 3 and 9 units up
        // in a view that spans 11.5, so they cover nearly everything above the hills - there is no band to
        // drop into, only a lower sun. One passing in front is what a sky does.
        static readonly Vector2 SkyBodyViewport = new Vector2(0.1f, 0.46f);
        const float SkyBodyScale = 1.6f;
        const int SkyBodySortingOrder = -70;

        /// <summary>
        /// How much larger the halo is than the disc it sits behind.
        /// </summary>
        const float SunHaloScale = 1.5f;

        static readonly Vector2 StarViewport = new Vector2(0f, 0.45f);

        // Forty rather than twenty six, because the view is three times wider than it was in portrait and
        // the same count over that width reads as a thin scattering.
        const int StarCount = 40;
        // The stars are placed in world units around a point held against the view. Half the view is now
        // 13.4 units across rather than four, so the old spread left them huddled in the middle third.
        const float StarSpreadX = 14f;
        const float StarSpreadY = 5f;
        const int StarSortingOrder = -65;
        const int StarSeed = 5150;

        // In front of the terrain but behind the platforms, so motes pass over the hills and under the
        // ground the player is running on.
        const int ParticleCapacity = 48;
        const float ParticleSpreadX = 14f;
        const float ParticleSpreadY = 6f;
        const int ParticleSortingOrder = -10;
        const int ParticleSeed = 90210;

        // Low enough to clear the readouts along the top and the title plate, high enough to stay well
        // above the terrain.
        static readonly Vector2 BirdViewport = new Vector2(0f, 0.3f);

        // Five rather than three. Each one carries its own speed, height, size and wingbeat, and it takes
        // a few of them overlapping before that reads as a flock rather than as three separate birds.
        const int BirdCount = 5;
        const int BirdSortingOrder = -55;

        public static Result Build(Camera view)
        {
            Transform cameraTransform = view.transform;
            GameObject root = new GameObject("Background");
            Sprite solid = SolidSpriteBuilder.LoadOrCreate();

            Result result = default;
            result.Stars = BuildStars(root.transform, view, solid);
            BuildSkyBodies(root.transform, view, ref result);
            result.Clouds = BuildClouds(root.transform, cameraTransform);
            result.Birds = BuildBirds(root.transform, view, solid);

            result.Particles = BuildParticles(root.transform, view, solid);

            result.Peaks = BuildBand(root.transform, Peaks, cameraTransform);
            result.FarHills = BuildBand(root.transform, FarHills, cameraTransform);
            result.Props = BuildProps(root.transform, cameraTransform);
            result.NearHills = BuildBand(root.transform, NearHills, cameraTransform);

            BuildFloor(root.transform, cameraTransform, solid, ref result);

            return result;
        }

        static SpriteRenderer[] BuildBand(Transform parent, Band band, Transform cameraTransform)
        {
            GameObject layer = new GameObject(band.Name);
            layer.transform.SetParent(parent, false);

            Sprite sprite = LevelArt.Load(band.Sprite);

            // The step between tiles, not the width of the art: the last two pixel columns of one tile are
            // deliberately covered by the first two of the next.
            float step = (StripWidth - StripOverlap) * band.Scale;

            Transform[] tiles = new Transform[TilesPerBand];
            SpriteRenderer[] renderers = new SpriteRenderer[TilesPerBand];

            for (int i = 0; i < TilesPerBand; i++)
            {
                GameObject tile = new GameObject("Tile " + i);
                tile.transform.SetParent(layer.transform, false);
                tile.transform.localPosition = new Vector3((i - 1) * step, band.CentreY, 0f);
                tile.transform.localScale = Vector3.one * band.Scale;

                SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = band.Tint;
                renderer.sortingOrder = band.SortingOrder;

                tiles[i] = tile.transform;
                renderers[i] = renderer;
            }

            Attach(layer, cameraTransform, band.Depth, step, tiles);
            return renderers;
        }

        /// <summary>
        /// The motes a place may carry: sand, and whatever a later place asks for.
        /// </summary>
        /// <remarks>
        /// Made at the largest number any place asks for and never made again. A handover fades them
        /// rather than creating them, because things appearing out of nowhere is exactly what a change of
        /// place must not look like - and because nothing is instantiated while the game runs.
        /// </remarks>
        static StageParticles BuildParticles(Transform parent, Camera view, Sprite solid)
        {
            System.Random random = new System.Random(ParticleSeed);
            GameObject layer = Anchored("Air", parent, view, Vector2.zero);

            Transform[] motes = new Transform[ParticleCapacity];
            SpriteRenderer[] renderers = new SpriteRenderer[ParticleCapacity];

            for (int i = 0; i < ParticleCapacity; i++)
            {
                GameObject mote = new GameObject("Mote " + i);
                mote.transform.SetParent(layer.transform, false);
                mote.transform.localPosition = new Vector3(
                    (float)(random.NextDouble() - 0.5) * 2f * ParticleSpreadX,
                    (float)(random.NextDouble() - 0.5) * 2f * ParticleSpreadY,
                    0f);

                // Small squares, like the stars. At this size a mote has no shape to get wrong.
                mote.transform.localScale = Vector3.one * Mathf.Lerp(0.05f, 0.11f,
                    (float)random.NextDouble());

                SpriteRenderer renderer = mote.AddComponent<SpriteRenderer>();
                renderer.sprite = solid;
                renderer.color = new Color(1f, 1f, 1f, 0f);
                renderer.sortingOrder = ParticleSortingOrder;

                motes[i] = mote.transform;
                renderers[i] = renderer;
            }

            StageParticles particles = layer.AddComponent<StageParticles>();
            SceneRig.WireArray(particles, "motes", motes);
            SceneRig.WireArray(particles, "renderers", renderers);

            SerializedObject serialized = new SerializedObject(particles);
            serialized.FindProperty("spanX").floatValue = ParticleSpreadX;
            serialized.FindProperty("spanY").floatValue = ParticleSpreadY;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return particles;
        }

        static SpriteRenderer[] BuildClouds(Transform parent, Transform cameraTransform)
        {
            System.Random random = new System.Random(CloudSeed);
            GameObject layer = new GameObject("Clouds");
            layer.transform.SetParent(parent, false);

            List<SpriteRenderer> renderers = new List<SpriteRenderer>();
            Transform[] tiles = new Transform[TilesPerBand];

            for (int i = 0; i < TilesPerBand; i++)
            {
                GameObject tile = new GameObject("Tile " + i);
                tile.transform.SetParent(layer.transform, false);
                tile.transform.localPosition = new Vector3((i - 1) * CloudBandWidth, 0f, 0f);

                for (int puff = 0; puff < CloudsPerTile; puff++)
                {
                    GameObject cloud = new GameObject("Cloud " + puff);
                    cloud.transform.SetParent(tile.transform, false);
                    cloud.transform.localPosition = new Vector3(
                        (float)(random.NextDouble() - 0.5) * CloudBandWidth,
                        Mathf.Lerp(CloudMinY, CloudMaxY, (float)random.NextDouble()),
                        0f);
                    cloud.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 2.6f,
                        (float)random.NextDouble());

                    SpriteRenderer renderer = cloud.AddComponent<SpriteRenderer>();
                    renderer.sprite = LevelArt.Load(SkyRoot + "Flat/"
                                                    + CloudSprites[random.Next(CloudSprites.Length)]);
                    renderer.color = new Color(1f, 1f, 1f, 0.92f);
                    renderer.sortingOrder = CloudSortingOrder;
                    renderers.Add(renderer);
                }

                tiles[i] = tile.transform;
            }

            Attach(layer, cameraTransform, CloudDepth, CloudBandWidth, tiles);
            return renderers.ToArray();
        }

        static void BuildSkyBodies(Transform parent, Camera view, ref Result result)
        {
            GameObject layer = Anchored("Sun and moon", parent, view, SkyBodyViewport);
            layer.transform.localScale = Vector3.one * SkyBodyScale;

            // The halo is the same disc again, larger and faint, sitting behind. Drawn first so it is
            // behind the disc without needing its own sorting order.
            result.SunHalo = SkyBody(layer.transform, "Sun halo", SkyRoot + "sun.png",
                new Color(1f, 0.93f, 0.62f, 0.18f));
            result.SunHalo.transform.localScale = Vector3.one * SunHaloScale;
            result.SunHalo.sortingOrder = SkyBodySortingOrder - 1;

            result.Sun = SkyBody(layer.transform, "Sun", SkyRoot + "sun.png",
                new Color(1f, 0.93f, 0.62f, 1f));

            result.Moon = SkyBody(layer.transform, "Moon", SkyRoot + "moon_full.png",
                new Color(0.95f, 0.96f, 0.86f, 0f));

            result.SunPulse = layer.AddComponent<SkyBodyPulse>();
            SceneRig.Wire(result.SunPulse,
                ("disc", result.Sun.transform),
                ("halo", result.SunHalo.transform));
        }

        /// <summary>
        /// A node pinned to a spot in the camera's view.
        /// </summary>
        static GameObject Anchored(string name, Transform parent, Camera view, Vector2 viewport)
        {
            GameObject node = new GameObject(name);
            node.transform.SetParent(parent, false);

            SkyAnchor anchor = node.AddComponent<SkyAnchor>();
            SceneRig.Wire(anchor, ("view", view));

            SerializedObject serialized = new SerializedObject(anchor);
            serialized.FindProperty("viewportOffset").vector2Value = viewport;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return node;
        }

        static SpriteRenderer SkyBody(Transform parent, string name, string spritePath, Color tint)
        {
            GameObject node = new GameObject(name);
            node.transform.SetParent(parent, false);

            SpriteRenderer renderer = node.AddComponent<SpriteRenderer>();
            renderer.sprite = LevelArt.Load(spritePath);
            renderer.color = tint;
            renderer.sortingOrder = SkyBodySortingOrder;
            return renderer;
        }

        static StarField BuildStars(Transform parent, Camera view, Sprite solid)
        {
            System.Random random = new System.Random(StarSeed);
            GameObject layer = Anchored("Stars", parent, view, StarViewport);

            Transform[] transforms = new Transform[StarCount];
            SpriteRenderer[] renderers = new SpriteRenderer[StarCount];
            for (int i = 0; i < StarCount; i++)
            {
                GameObject star = new GameObject("Star " + i);
                star.transform.SetParent(layer.transform, false);
                star.transform.localPosition = new Vector3(
                    (float)(random.NextDouble() - 0.5) * 2f * StarSpreadX,
                    (float)(random.NextDouble() - 0.5) * 2f * StarSpreadY,
                    0f);

                // Small squares. At a few pixels across a star has no shape to get wrong, and this is the
                // same solid sprite the floor is made of rather than another texture to load.
                star.transform.localScale = Vector3.one * Mathf.Lerp(0.06f, 0.13f,
                    (float)random.NextDouble());

                SpriteRenderer renderer = star.AddComponent<SpriteRenderer>();
                renderer.sprite = solid;
                renderer.color = new Color(1f, 1f, 0.92f, 0f);
                renderer.sortingOrder = StarSortingOrder;
                renderers[i] = renderer;
                transforms[i] = star.transform;
            }

            StarField field = layer.AddComponent<StarField>();
            SceneRig.WireArray(field, "stars", transforms);
            SceneRig.WireArray(field, "renderers", renderers);

            SerializedObject serialized = new SerializedObject(field);
            serialized.FindProperty("span").floatValue = StarSpreadX;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return field;
        }

        static SkyBirds BuildBirds(Transform parent, Camera view, Sprite solid)
        {
            // No parallax on this one: the flock is held against the view and each bird crosses it under
            // its own steam, because a bird is moving of its own accord rather than being scrolled past.
            GameObject layer = Anchored("Birds", parent, view, BirdViewport);

            Transform[] birds = new Transform[BirdCount];
            Transform[] left = new Transform[BirdCount];
            Transform[] right = new Transform[BirdCount];
            SpriteRenderer[] wings = new SpriteRenderer[BirdCount * 2];

            for (int i = 0; i < BirdCount; i++)
            {
                GameObject bird = new GameObject("Bird " + i);
                bird.transform.SetParent(layer.transform, false);
                birds[i] = bird.transform;

                left[i] = Wing(bird.transform, "Left wing", -1f, out wings[i * 2], solid);
                right[i] = Wing(bird.transform, "Right wing", 1f, out wings[i * 2 + 1], solid);
            }

            SkyBirds component = layer.AddComponent<SkyBirds>();
            SceneRig.WireArray(component, "birds", birds);
            SceneRig.WireArray(component, "leftWings", left);
            SceneRig.WireArray(component, "rightWings", right);
            SceneRig.WireArray(component, "wings", wings);

            return component;
        }

        static Transform Wing(Transform parent, string name, float side, out SpriteRenderer renderer,
            Sprite solid)
        {
            // A wing is a thin bar hinged at the body. Two of them, tilted the opposite way each, is what
            // a bird looks like from this far off.
            GameObject hinge = new GameObject(name);
            hinge.transform.SetParent(parent, false);

            GameObject bar = new GameObject("Bar");
            bar.transform.SetParent(hinge.transform, false);

            // A quarter of a unit from wingtip to wingtip, which is about thirty pixels on a phone. The
            // first attempt was two and a half times this and read as debris on the screen rather than as
            // something alive in the distance; the wings also have to meet at the body or the bird comes
            // apart into two separate marks.
            bar.transform.localPosition = new Vector3(side * 0.062f, 0f, 0f);
            bar.transform.localScale = new Vector3(0.13f, 0.03f, 1f);

            renderer = bar.AddComponent<SpriteRenderer>();
            renderer.sprite = solid;
            renderer.color = new Color(0.28f, 0.34f, 0.42f, 0.45f);
            renderer.sortingOrder = BirdSortingOrder;

            return hinge.transform;
        }

        static PropBand BuildProps(Transform parent, Transform cameraTransform)
        {
            System.Random random = new System.Random(PropSeed);
            GameObject layer = new GameObject("Ridge props");
            layer.transform.SetParent(parent, false);

            Transform[] tiles = new Transform[TilesPerBand];
            List<SpriteRenderer> slots = new List<SpriteRenderer>();

            for (int i = 0; i < TilesPerBand; i++)
            {
                GameObject tile = new GameObject("Tile " + i);
                tile.transform.SetParent(layer.transform, false);
                tile.transform.localPosition = new Vector3((i - 1) * PropBandWidth, 0f, 0f);

                for (int slot = 0; slot < PropsPerTile; slot++)
                {
                    GameObject prop = new GameObject("Prop " + slot);
                    prop.transform.SetParent(tile.transform, false);

                    // Spread across the tile with a nudge, so the row is not evenly spaced.
                    float spacing = PropBandWidth / PropsPerTile;
                    float x = (slot + 0.5f) * spacing - PropBandWidth * 0.5f
                              + (float)(random.NextDouble() - 0.5) * spacing * 0.5f;
                    prop.transform.localPosition = new Vector3(x, PropStandY, 0f);

                    SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
                    renderer.sortingOrder = PropSortingOrder;
                    slots.Add(renderer);
                }

                tiles[i] = tile.transform;
            }

            PropBand band = layer.AddComponent<PropBand>();
            SceneRig.Wire(band, ("cameraTransform", cameraTransform));
            SceneRig.WireArray(band, "slots", slots.ToArray());

            SerializedObject serialized = new SerializedObject(band);
            serialized.FindProperty("standY").floatValue = PropStandY;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Attach(layer, cameraTransform, PropDepth, PropBandWidth, tiles);
            return band;
        }

        static void BuildFloor(Transform parent, Transform cameraTransform, Sprite solid,
            ref Result result)
        {
            GameObject layer = new GameObject("Valley floor");
            layer.transform.SetParent(parent, false);

            Transform[] tiles = new Transform[TilesPerBand];
            SpriteRenderer[] body = new SpriteRenderer[TilesPerBand];
            SpriteRenderer[] edge = new SpriteRenderer[TilesPerBand];

            for (int i = 0; i < TilesPerBand; i++)
            {
                GameObject tile = new GameObject("Tile " + i);
                tile.transform.SetParent(layer.transform, false);
                tile.transform.localPosition = new Vector3((i - 1) * FloorTileWidth, 0f, 0f);

                // A hair wider than the step, so two neighbouring quads overlap instead of meeting on a
                // pixel boundary that rounding could open up.
                body[i] = Quad(tile.transform, "Body", solid,
                    new Vector2(FloorTileWidth + 0.04f, FloorHeight),
                    new Vector2(0f, FloorTopY - FloorHeight * 0.5f),
                    new Color(0.28f, 0.37f, 0.32f), FloorSortingOrder);

                // A lighter line along the top reads as a surface: a shoreline, a sand line, bare rock.
                edge[i] = Quad(tile.transform, "Edge", solid,
                    new Vector2(FloorTileWidth + 0.04f, FloorEdgeHeight),
                    new Vector2(0f, FloorTopY - FloorEdgeHeight * 0.5f),
                    new Color(0.4f, 0.5f, 0.42f), FloorSortingOrder + 1);

                tiles[i] = tile.transform;
            }

            Attach(layer, cameraTransform, FloorDepth, FloorTileWidth, tiles);

            result.Ground = body;
            result.GroundEdge = edge;
        }

        static SpriteRenderer Quad(Transform parent, string name, Sprite solid, Vector2 size,
            Vector2 centre, Color tint, int sortingOrder)
        {
            GameObject node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = new Vector3(centre.x, centre.y, 0f);

            // The solid sprite is one unit square, so its scale is its size in world units.
            node.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer renderer = node.AddComponent<SpriteRenderer>();
            renderer.sprite = solid;
            renderer.color = tint;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        static void Attach(GameObject layer, Transform cameraTransform, float depth, float width,
            Transform[] tiles)
        {
            ParallaxLayer parallax = layer.AddComponent<ParallaxLayer>();
            SerializedObject serialized = new SerializedObject(parallax);
            serialized.FindProperty("target").objectReferenceValue = cameraTransform;
            serialized.FindProperty("depth").floatValue = depth;
            serialized.FindProperty("tileWidth").floatValue = width;

            SerializedProperty list = serialized.FindProperty("tiles");
            list.arraySize = tiles.Length;
            for (int i = 0; i < tiles.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = tiles[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
