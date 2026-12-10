using System.Collections.Generic;
using Sample.Game.Runner;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// The shapes coins are laid out in, and the spacing every one of them uses.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Spacing is authored as time rather than as distance. The coin's own pitch climbs with each one
    /// taken, so the spacing is the tempo of that, and the floor is where a run of them stops reading as
    /// separate beats and becomes one sound - about an eighth of a second. Converted at the speed the game
    /// opens at, that is 0.9 units, and because it is a fixed distance the beat gets faster as the run
    /// speeds up, which is the point.
    /// </para>
    /// <para>
    /// It was 1.2, which is 0.17 s and comfortably clear of that floor. Closer together reads as more to
    /// collect, and the coins themselves were made smaller at the same time, so the line is denser without
    /// being a solid bar of gold. Going under 0.9 is not a tuning choice: the melody stops being a melody.
    /// </para>
    /// <para>
    /// The old layouts spaced an arc's coins as a fraction of the gap it crossed, so the same arc had a
    /// different rhythm over a narrow gap than over a wide one. Everything here is spaced the same way
    /// whatever it is crossing.
    /// </para>
    /// <para>
    /// The heights of the single arc are not derived, they were measured: a coin at the head height of a
    /// standing character passes under the feet of a jumping one, and an automated run over the first
    /// draft of this library collected seventy coins in three kilometres because of it. By a quarter of
    /// the way across a gap the character is already more than a unit and a half up.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class CoinPatterns
    {
        /// <summary>
        /// One pickup, and what kind it is.
        /// </summary>
        internal struct Spot
        {
            public float X;
            public float Y;
            public CollectibleKind Kind;
        }

        /// <summary>
        /// Distance between coins, from 0.129 s at the speed the game opens at.
        /// </summary>
        public const float Spacing = 0.9f;

        /// <summary>
        /// Tighter, for a bonus bunch that is meant to read as one thing.
        /// </summary>
        /// <remarks>
        /// Has to stay visibly under the run spacing or a bunch is just more of the same line, which is
        /// why it came down with it.
        /// </remarks>
        public const float ClusterSpacing = 0.6f;

        /// <summary>
        /// How high a coin sits over level ground to be taken while running.
        /// </summary>
        /// <remarks>
        /// Under the middle of a character 1.92 tall, so it is swept up by the body rather than needing
        /// the feet or the ears to line up with it.
        /// </remarks>
        public const float RunHeight = 1.1f;

        /// <summary>
        /// One pickup at a point in the chunk; a plain coin unless told otherwise.
        /// </summary>
        public static Spot At(float x, float y, CollectibleKind kind = CollectibleKind.Coin)
        {
            return new Spot { X = x, Y = y, Kind = kind };
        }

        /// <summary>
        /// Puts several patterns into one list, so a layout can combine them in one expression.
        /// </summary>
        public static Spot[] Join(params Spot[][] groups)
        {
            List<Spot> joined = new List<Spot>();
            foreach (Spot[] group in groups)
            {
                joined.AddRange(group);
            }

            return joined.ToArray();
        }

        /// <summary>
        /// No pickups, for a layout that has none.
        /// </summary>
        public static readonly Spot[] None = new Spot[0];

        /// <summary>
        /// Coins along level ground, taken without leaving it.
        /// </summary>
        public static Spot[] Line(float fromX, float toX, float groundY)
        {
            return Row(fromX, toX, Spacing, x => groundY + RunHeight);
        }

        /// <summary>
        /// Three coins strung along the jump that crosses a gap, so the reward sits over the pit rather
        /// than on the safe ground either side of it.
        /// </summary>
        public static Spot[] Arc(float fromX, float toX, float groundY)
        {
            float span = toX - fromX;
            return new[]
            {
                // Pushed out to the ends rather than sitting a quarter in. The middle one is bigger than
                // they are and worth ten of them, and a thing that is different has to have room around
                // it or it reads as one of the row that happens to be drawn large.
                //
                // Not lower as well as wider: a coin over a gap has to clear two units or the jump
                // crossing it passes underneath, which is a coin the player can see and cannot have.
                At(fromX + span * 0.12f, groundY + 2.3f),

                // The top one is a star. It is the highest point of the one jump in the chunk that has
                // to be committed to, which makes it the hardest pickup there is to reach - and a thing
                // that is harder to get should be worth more, or the difficulty is just difficulty.
                At(fromX + span * 0.5f, groundY + 3.4f, CollectibleKind.Star),
                At(fromX + span * 0.88f, groundY + 2.3f)
            };
        }

        /// <summary>
        /// Five coins along the higher, longer arc a second jump draws. The last two are above what one
        /// jump reaches, so the shape itself says which jump it is asking for.
        /// </summary>
        public static Spot[] DoubleArc(float fromX, float toX, float groundY)
        {
            float span = toX - fromX;
            float[] heights = { 2.5f, 3.4f, 5f, 5.8f, 4.6f };

            Spot[] spots = new Spot[heights.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                spots[i] = At(fromX + span * (i + 0.5f) / heights.Length, groundY + heights[i]);
            }

            return spots;
        }

        /// <summary>
        /// Coins climbing a ramp, held a constant height above its surface.
        /// </summary>
        public static Spot[] Stair(float fromX, float fromY, float toX, float toY)
        {
            float slope = (toY - fromY) / (toX - fromX);
            return Row(fromX, toX, Spacing, x => fromY + (x - fromX) * slope + RunHeight);
        }

        /// <summary>
        /// Coins laid out on the outline of a five pointed star, centred on a point in the air.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A shape rather than a run. Everything else in the library is a line of coins that says where
        /// to go; this says nothing about the route and is there to be looked at - which is the only
        /// reason a player ever leaves the ground for something that is not in their way.
        /// </para>
        /// <para>
        /// Ten coins, alternating between a far radius and a near one, which is what draws a star rather
        /// than a ring. The gap between neighbours comes out just under a unit at the sizes used, so no
        /// two of them crowd each other.
        /// </para>
        /// </remarks>
        public static Spot[] StarShape(float centreX, float centreY, float outer = 1.4f,
            float inner = 0.6f)
        {
            Spot[] spots = new Spot[10];

            for (int i = 0; i < spots.Length; i++)
            {
                // Starting at straight up, so the star stands on a point rather than leaning.
                float angle = (90f + i * 36f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? outer : inner;

                spots[i] = At(centreX + Mathf.Cos(angle) * radius,
                    centreY + Mathf.Sin(angle) * radius);
            }

            return spots;
        }

        /// <summary>
        /// A bunch of coins in a block, tighter than the run of them, as a bonus.
        /// </summary>
        public static Spot[] Cluster(float centreX, float centreY, int columns = 3, int rows = 2)
        {
            Spot[] spots = new Spot[columns * rows];
            float left = centreX - (columns - 1) * ClusterSpacing * 0.5f;
            float bottom = centreY - (rows - 1) * ClusterSpacing * 0.5f;

            int written = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    spots[written++] = At(left + column * ClusterSpacing, bottom + row * ClusterSpacing);
                }
            }

            return spots;
        }

        /// <summary>
        /// A short run of coins somewhere the safe line does not go.
        /// </summary>
        /// <remarks>
        /// The shape is nothing special - what makes bait bait is where the layout puts it. It is named
        /// separately so a layout says out loud which of its coins are the ones with a price on them.
        /// </remarks>
        public static Spot[] Bait(float fromX, float toX, float y)
        {
            return Row(fromX, toX, Spacing, x => y);
        }

        /// <summary>
        /// Coins evenly spaced across a span, centred in it.
        /// </summary>
        /// <remarks>
        /// Centred rather than started at the left edge, so that a span which is not a whole number of
        /// spacings leaves the same margin at both ends instead of a gap only at the far one.
        /// </remarks>
        static Spot[] Row(float fromX, float toX, float spacing, System.Func<float, float> heightAt)
        {
            float span = toX - fromX;
            int count = Mathf.Max(1, Mathf.FloorToInt(span / spacing) + 1);
            float used = (count - 1) * spacing;
            float start = fromX + (span - used) * 0.5f;

            Spot[] spots = new Spot[count];
            for (int i = 0; i < count; i++)
            {
                float x = start + i * spacing;
                spots[i] = At(x, heightAt(x));
            }

            return spots;
        }
    }
}
