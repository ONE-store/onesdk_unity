namespace Sample.Game.Runner
{
    /// <summary>
    /// The abilities a character can be built from.
    /// </summary>
    /// <remarks>
    /// A character is an appearance and a set of these. Adding one is a value here, a class beside the
    /// others, and a line in the factory; adding a character that uses it is an asset and no code at all.
    /// </remarks>
    public enum AbilityKind
    {
        DoubleJump,
        Glide,
        Shield,

        /// <summary>
        /// A shorter, heavier glide than <see cref="Glide"/>, for a character whose strength lies elsewhere.
        /// </summary>
        /// <remarks>
        /// Last, because the assets store these as numbers.
        /// </remarks>
        ShortGlide
    }
}
