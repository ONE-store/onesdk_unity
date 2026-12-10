namespace Sample.Game.Shop
{
    /// <summary>
    /// What one of the character preview's two buttons does.
    /// </summary>
    public enum CardAction
    {
        /// <summary>
        /// The button is hidden.
        /// </summary>
        None,
        /// <summary>
        /// Make this the character the player runs as.
        /// </summary>
        Use,
        /// <summary>
        /// Already the character in use: shown, but not pressable.
        /// </summary>
        InUse,
        /// <summary>
        /// Buy the pass; the label is its price.
        /// </summary>
        Subscribe,
        /// <summary>
        /// Buy a pass that has run out again.
        /// </summary>
        Resubscribe,
        /// <summary>
        /// Open the store's page for this subscription.
        /// </summary>
        Manage,
        /// <summary>
        /// Ask the store again, because the cached answer is too old to trust.
        /// </summary>
        CheckAgain,
    }

    /// <summary>
    /// Which buttons the shop's character preview shows, for a pass state and whether the character is the
    /// one in use.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Seven states by two, plus the All Pass, is too many cases to see through the screen; kept here as one
    /// table so it can be read, and tested, without a store. The primary button is the one thing to do next
    /// (use, or buy); the secondary is the store's page for a subscription that is running, or a retry.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class CharacterCardActions
    {
        /// <summary>
        /// The two buttons for one preview.
        /// </summary>
        /// <param name="state">the previewed pass's state</param>
        /// <param name="inUse">whether the previewed character is the one the player runs as</param>
        /// <param name="isAllPass">whether the preview is the All Pass rather than a character</param>
        /// <returns>
        /// The primary and secondary button actions; <see cref="CardAction.None"/> hides a button.
        /// </returns>
        public static (CardAction Primary, CardAction Secondary) For(PassState state, bool inUse, bool isAllPass)
        {
            switch (state)
            {
                case PassState.Owned:
                case PassState.IncludedInAllPass:
                    return (inUse ? CardAction.InUse : CardAction.Use, CardAction.None);
                case PassState.Subscribed:
                case PassState.Expiring:
                    // The All Pass is not a character, so there is nothing to use - only its subscription to manage.
                    return (isAllPass ? CardAction.None : inUse ? CardAction.InUse : CardAction.Use, CardAction.Manage);
                case PassState.Expired:
                    return (CardAction.Resubscribe, CardAction.None);
                case PassState.CheckAgain:
                    return (CardAction.None, CardAction.CheckAgain);
                default:
                    return (CardAction.Subscribe, CardAction.None);
            }
        }
    }
}
