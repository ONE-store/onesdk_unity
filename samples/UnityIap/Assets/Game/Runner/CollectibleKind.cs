namespace Sample.Game.Runner
{
    /// <summary>
    /// The kinds of pickup a chunk may hold.
    /// </summary>
    /// <remarks>
    /// The coin and the star are built. The rest are named here and nowhere else, so that the layouts and
    /// the pickup base class are already written in terms of a kind rather than in terms of coins - which
    /// is the part that would be expensive to change later.
    /// </remarks>
    public enum CollectibleKind
    {
        Coin,

        /// <summary>
        /// Worth five coins, and only ever placed where a coin would be hardest to reach.
        /// </summary>
        Star,
        Magnet,
        Shield,
        ScoreMultiplier
    }
}
