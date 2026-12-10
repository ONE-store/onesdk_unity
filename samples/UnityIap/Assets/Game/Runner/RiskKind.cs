namespace Sample.Game.Runner
{
    /// <summary>
    /// What a chunk asks the player to risk in order to take all of its coins.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Coins placed along the route the player is taking anyway are not a reward, they are scenery that
    /// adds up. A choice needs the coins to be somewhere the safe line does not go, and it needs giving
    /// them up to be a real option - so every one of these is a chunk that can be crossed perfectly well
    /// by ignoring what is in it.
    /// </para>
    /// <para>
    /// About one chunk in five, and none at all in the opening tier. Any more often and the player learns
    /// that coins are bait and stops taking them, which costs the coin its meaning everywhere else.
    /// </para>
    /// </remarks>
    public enum RiskKind
    {
        /// <summary>
        /// The coins are on the line the player was going to take.
        /// </summary>
        None,

        /// <summary>
        /// Coins past the landing, high and far. Chasing them spends the second jump, and the landing
        /// that follows is over the next gap rather than before it.
        /// </summary>
        OverJump,

        /// <summary>
        /// Coins directly above a spike. Clearing it is easy; clearing it while passing through a
        /// particular point is a timing the player can get wrong.
        /// </summary>
        OverHazard
    }
}
