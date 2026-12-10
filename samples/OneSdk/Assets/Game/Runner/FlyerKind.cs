namespace Sample.Game.Runner
{
    /// <summary>
    /// Which flying enemy this is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Five, because one is a pattern. A player who has seen the same shape in the air twice stops
    /// reading the air and starts remembering it, and the point of putting something up there was to make
    /// them look.
    /// </para>
    /// <para>
    /// Four of these come from the platformer pack rather than the jumper pack the rest of the game is
    /// drawn from. Mixing packs is what was ruled out for the ground - the tiles are drawn in a different
    /// hand and the seam shows - but a creature is its own silhouette against the sky and has no seam to
    /// give away. The two packs are the same flat vector style, and side by side the bat and the bunny
    /// belong in the same game.
    /// </para>
    /// </remarks>
    public enum FlyerKind
    {
        /// <summary>
        /// The jumper pack's five frame flapper.
        /// </summary>
        Wing,

        Bat,
        Bee,
        Fly,
        Ladybug
    }
}
