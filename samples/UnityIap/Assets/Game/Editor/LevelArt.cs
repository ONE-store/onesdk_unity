using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// The art the level generators place, and the world size of each piece.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The platform art is authored at a fixed width, so levels are laid out in whole pieces. At one
    /// hundred pixels per unit the wide piece is 3.8 units across and the small one is 2.01.
    /// </para>
    /// <para>
    /// Ramps are the wide piece turned. The pack has no ramp art of its own, and the one pack that does -
    /// Platformer Art Deluxe - draws on a 70 pixel tile grid in a different hand, so mixing them would
    /// show. A plank is a flat slab with a lighter top edge and nothing that says which way is up, so
    /// turning it reads as a ramp; the collider turns with it, which 2D physics handles directly.
    /// </para>
    /// <para>
    /// A turned plank has turned ends, and that is the one thing about it that has to be dealt with. Where
    /// a ramp meets a level platform, the platform's end is vertical and the ramp's is not, which leaves a
    /// wedge of daylight under the join - a quarter of a unit across at fourteen degrees, nearly half at
    /// twenty seven.
    /// </para>
    /// <para>
    /// Only the low end of a ramp can be fixed this way, and it is: the plank is built longer and run on
    /// past the join, where its surface has already dropped below the platform's and the platform's own
    /// body covers it. The high end cannot have the same treatment. Past that join the ramp's surface is
    /// *above* the platform's, so an overhang there is a lip standing proud of the ground - something the
    /// character rides over and the player can see - which is worse than the notch it would hide. So the
    /// high end stops exactly on the join and keeps its notch, which reads as one more gap between two
    /// floating planks in a game already built out of them.
    /// </para>
    /// <para>
    /// Either way a ramp needs a level piece on both sides of it.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class LevelArt
    {
        const string ArtRoot = "Assets/ThirdParty/Kenney_JumperPack/PNG/";

        public const string CharacterRoot = ArtRoot + "Players/";
        public const string EnvironmentRoot = ArtRoot + "Environment/";
        public const string ItemRoot = ArtRoot + "Items/";
        public const string HudRoot = ArtRoot + "HUD/";
        public const string EnemyRoot = ArtRoot + "Enemies/";

        public const string DeluxeEnemyRoot =
            "Assets/ThirdParty/Kenney_PlatformerArtDeluxe/Extra animations and enemies/Enemy sprites/";

        public const float WideWidth = 3.8f;
        public const float WideHeight = 0.94f;
        public const float SmallWidth = 2.01f;
        public const float SmallHeight = 1f;

        /// <summary>
        /// How far past its low end a ramp is extended, to be buried by the platform there.
        /// </summary>
        /// <remarks>
        /// Has to beat the wedge the turned end leaves, which is the plank's own thickness times the sine
        /// of the angle - 0.23 at fourteen degrees, 0.43 at twenty seven. Half a unit clears both.
        /// </remarks>
        const float SlopeBury = 0.5f;

        /// <summary>
        /// How much of its authored size a coin is drawn at.
        /// </summary>
        /// <remarks>
        /// The art is 0.84 units across, which is nearly a quarter of a platform piece. At the 0.9 spacing
        /// the patterns use now, full size coins sit 0.06 apart and read as a solid line.
        /// </remarks>
        const float CoinScale = 0.7f;

        /// <summary>
        /// What a star pays, in coins.
        /// </summary>
        /// <remarks>
        /// Ten, because it sits at the top of a jump across a gap - the one coin in a chunk that costs a
        /// committed jump to reach - and one more coin for that is not worth leaving the ground for.
        /// </remarks>
        const int StarWorth = 10;

        public static float WidthOf(bool small) => small ? SmallWidth : WideWidth;

        public static float HeightOf(bool small) => small ? SmallHeight : WideHeight;

        /// <summary>
        /// The sprite at <paramref name="path"/>, or <see langword="null"/> with a warning, so one missing
        /// file leaves a blank renderer instead of stopping the whole rebuild.
        /// </summary>
        public static Sprite Load(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning("[Sample] Missing sprite, it will be left unassigned: " + path);
            }

            return sprite;
        }

        /// <summary>
        /// Places one platform piece with its left edge at <paramref name="leftX"/> and its walking
        /// surface at <paramref name="topY"/>, and hands back the renderer so the chunk can re-skin it.
        /// </summary>
        public static SpriteRenderer CreatePlatform(Transform parent, string name, bool small, float leftX,
            float topY)
        {
            float width = WidthOf(small);
            float height = HeightOf(small);
            string spritePath = EnvironmentRoot + (small ? "ground_grass_small.png" : "ground_grass.png");

            GameObject piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = new Vector3(leftX + width * 0.5f, topY - height * 0.5f, 0f);

            SpriteRenderer renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(spritePath);

            BoxCollider2D collider = piece.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, height);

            return renderer;
        }

        /// <summary>
        /// Places a ramp whose walking surface runs from (<paramref name="leftX"/>,
        /// <paramref name="bottomY"/>) to (<paramref name="leftX"/> + <paramref name="run"/>,
        /// <paramref name="bottomY"/> + <paramref name="rise"/>).
        /// </summary>
        /// <remarks>
        /// <para>
        /// Authored as the two platforms it joins rather than as an angle, because that is what a layout
        /// actually knows: this platform is here, the next one is that far along and that much higher.
        /// The angle falls out of it and is checked rather than chosen.
        /// </para>
        /// <para>
        /// The plank is stretched along its own length to cover the run plus the buried ends. Stretching
        /// scales the collider with it, which is what is wanted here - unlike a platform, a ramp's solid
        /// part and its art are the same shape.
        /// </para>
        /// </remarks>
        public static SpriteRenderer CreateSlope(Transform parent, string name, float leftX, float bottomY,
            float run, float rise)
        {
            float length = Mathf.Sqrt(run * run + rise * rise);
            float cos = run / length;
            float sin = rise / length;

            // The plank covers the run and the buried low end, and the low end is whichever way it falls.
            float plank = length + SlopeBury;
            float toLowEnd = rise >= 0f ? -SlopeBury * 0.5f : SlopeBury * 0.5f;

            // Midpoint of the run, shifted along the surface towards the end that is buried, then down
            // along the surface's normal by half the plank's thickness to reach the transform's centre.
            float surfaceMidX = leftX + run * 0.5f + toLowEnd * cos;
            float surfaceMidY = bottomY + rise * 0.5f + toLowEnd * sin;

            GameObject piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = new Vector3(
                surfaceMidX + WideHeight * 0.5f * sin,
                surfaceMidY - WideHeight * 0.5f * cos,
                0f);
            piece.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(rise, run) * Mathf.Rad2Deg);
            piece.transform.localScale = new Vector3(plank / WideWidth, 1f, 1f);

            SpriteRenderer renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(EnvironmentRoot + "ground_grass.png");

            BoxCollider2D collider = piece.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(WideWidth, WideHeight);

            return renderer;
        }

        /// <summary>
        /// The angle of a ramp with this run and rise, in degrees.
        /// </summary>
        public static float SlopeAngle(float run, float rise)
        {
            return Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Places a pickup centred on the given point.
        /// </summary>
        /// <remarks>
        /// Only coins and stars exist; any other kind is logged as an error and nothing is placed. The kind
        /// is taken anyway so that the layouts are already written in terms of what a thing is rather than
        /// in terms of coins, which is the part that would be awkward to change once there are a hundred of
        /// them in the library.
        /// </remarks>
        public static void CreatePickup(Transform parent, string name, float x, float y,
            Sample.Game.Runner.CollectibleKind kind)
        {
            bool star = kind == Sample.Game.Runner.CollectibleKind.Star;

            if (kind != Sample.Game.Runner.CollectibleKind.Coin && !star)
            {
                Debug.LogError("[Sample] " + kind + " has no art or behaviour yet; only coins and stars "
                               + "can be placed.");
                return;
            }

            GameObject coin = new GameObject(name);
            coin.transform.SetParent(parent, false);
            coin.transform.localPosition = new Vector3(x, y, 0f);

            // Smaller than the art is drawn. At full size a line of them along a jump reads as one bar of
            // gold rather than as a count of things, and the tighter spacing they are laid out at now
            // would have had them touching.
            // A star is drawn larger as well as being worth more: the two things a player has to know
            // about it are that it is different and that it is better, and size says both at once.
            coin.transform.localScale = Vector3.one * (star ? CoinScale * 1.5f : CoinScale);

            SpriteRenderer renderer = coin.AddComponent<SpriteRenderer>();
            renderer.sprite = star
                ? Load("Assets/ThirdParty/Kenney_UIPack/PNG/Yellow/Double/star.png")
                : Load(ItemRoot + "gold_1.png");
            renderer.sortingOrder = 5;

            // The pickup radius is kept under the sprite's own size, because a coin that is taken before it
            // looks touched reads as the game being loose rather than generous. It is scaled with the
            // coin, so what the player has to reach is the same fraction of what they can see.
            CircleCollider2D trigger = coin.AddComponent<CircleCollider2D>();
            trigger.radius = 0.36f;
            trigger.isTrigger = true;

            coin.AddComponent<Sample.Game.Runner.Coin>().SetAuthoredValues(kind, star ? StarWorth : 1);
        }

        /// <summary>
        /// Stands an empty prop slot on the surface at <paramref name="topY"/>, for the place the run is
        /// in to fill or leave empty.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Empty rather than authored, because a chunk is one prefab shared by every place and a cactus
        /// baked into it would grow in the meadow too. The slot is pivoted at the plant's feet so that
        /// sprites of different heights all stand on the ground rather than being centred on it.
        /// </para>
        /// <para>
        /// Order two: above the ground it stands on, below the coins and spikes at five. A plant must
        /// never be able to hide a coin.
        /// </para>
        /// </remarks>
        public static SpriteRenderer CreateProp(Transform parent, string name, float x, float topY)
        {
            GameObject prop = new GameObject(name);
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = new Vector3(x, topY, 0f);

            SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 2;
            renderer.enabled = false;

            return renderer;
        }

        /// <summary>
        /// Hangs a flying enemy at (<paramref name="x"/>, <paramref name="y"/>), patrolling either side.
        /// </summary>
        /// <remarks>
        /// The lethal box is a good deal smaller than the wings. A player who reads the body as the thing
        /// to miss and misses it should not be killed by a wingtip, and the wings are more than half of
        /// what the sprite is.
        /// </remarks>
        public static void CreateFlyer(Transform parent, string name, float x, float y, float range,
            Sample.Game.Runner.FlyerKind kind = Sample.Game.Runner.FlyerKind.Wing)
        {
            const float bodyWidth = 0.7f;
            const float bodyHeight = 0.6f;

            GameObject flyer = new GameObject(name);
            flyer.transform.SetParent(parent, false);
            flyer.transform.localPosition = new Vector3(x, y, 0f);

            SpriteRenderer renderer = flyer.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 6;

            BoxCollider2D trigger = flyer.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(bodyWidth, bodyHeight);
            trigger.isTrigger = true;

            flyer.AddComponent<Sample.Game.Runner.Hazard>();

            Sprite[] wings = Wings(kind, out float period);
            renderer.sprite = wings[0];
            flyer.AddComponent<Sample.Game.Runner.Flyer>().SetAuthoredValues(wings, range, period);
        }

        /// <summary>
        /// The frames a flyer beats its wings through, and how long a round trip takes it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Two frames is enough for a creature seen from a distance: up and down is what a wingbeat is.
        /// The jumper pack's own flyer gets five because it has five, and its longer cycle is part of
        /// what makes it read as a different animal from the rest.
        /// </para>
        /// <para>
        /// The patrol periods differ on purpose. Two enemies crossing the same stretch in step look like
        /// one enemy drawn twice.
        /// </para>
        /// </remarks>
        static Sprite[] Wings(Sample.Game.Runner.FlyerKind kind, out float period)
        {
            switch (kind)
            {
                case Sample.Game.Runner.FlyerKind.Bat:
                    period = 3.1f;
                    return Pair("bat");

                case Sample.Game.Runner.FlyerKind.Bee:
                    period = 2.2f;
                    return Pair("bee");

                case Sample.Game.Runner.FlyerKind.Fly:
                    period = 1.8f;
                    return Pair("fly");

                case Sample.Game.Runner.FlyerKind.Ladybug:
                    period = 3.6f;
                    return Pair("ladyBug");

                default:
                    period = 2.6f;
                    Sprite[] wings = new Sprite[5];
                    for (int i = 0; i < wings.Length; i++)
                    {
                        wings[i] = Load(EnemyRoot + "wingMan" + (i + 1) + ".png");
                    }

                    return wings;
            }
        }

        /// <summary>
        /// The two frames of a creature: the pack draws each one at rest and mid beat, under those two
        /// names.
        /// </summary>
        static Sprite[] Pair(string creature)
        {
            return new[]
            {
                Load(DeluxeEnemyRoot + creature + ".png"),
                Load(DeluxeEnemyRoot + creature + "_fly.png")
            };
        }

        /// <summary>
        /// Stands a spiked ball on a surface at <paramref name="topY"/>.
        /// </summary>
        /// <remarks>
        /// Half again the height of a spike row and round rather than serrated, so the two read as two
        /// different problems at a glance. It is still only a thing to jump: making it move as well would
        /// be a third problem wearing the same shape.
        /// </remarks>
        public static void CreateBall(Transform parent, string name, float x, float topY)
        {
            const float diameter = 1.42f;

            GameObject ball = new GameObject(name);
            ball.transform.SetParent(parent, false);
            ball.transform.localPosition = new Vector3(x, topY + diameter * 0.5f, 0f);

            SpriteRenderer renderer = ball.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(EnemyRoot + "spikeBall1.png");
            renderer.sortingOrder = 5;

            CircleCollider2D trigger = ball.AddComponent<CircleCollider2D>();
            trigger.radius = diameter * 0.38f;
            trigger.isTrigger = true;

            ball.AddComponent<Sample.Game.Runner.Hazard>();
        }

        /// <summary>
        /// Places a row of spikes standing on a surface at <paramref name="topY"/>.
        /// </summary>
        public static void CreateSpikes(Transform parent, string name, float x, float topY)
        {
            const float spriteWidth = 0.95f;
            const float spriteHeight = 0.53f;

            GameObject spikes = new GameObject(name);
            spikes.transform.SetParent(parent, false);
            spikes.transform.localPosition = new Vector3(x, topY + spriteHeight * 0.5f, 0f);

            SpriteRenderer renderer = spikes.AddComponent<SpriteRenderer>();
            renderer.sprite = Load(EnvironmentRoot + "spikes_top.png");
            renderer.sortingOrder = 5;

            // The lethal box is smaller than the art. Brushing the very tip of a spike while clearing it
            // should not end a run the player felt they had made.
            BoxCollider2D trigger = spikes.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(spriteWidth * 0.7f, spriteHeight * 0.6f);
            trigger.isTrigger = true;

            spikes.AddComponent<Sample.Game.Runner.Hazard>();
        }
    }
}
