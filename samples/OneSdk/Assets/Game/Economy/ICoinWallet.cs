using System;

namespace Sample.Game.Economy
{
    /// <summary>
    /// The only way the game is allowed to change the player's coins.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Gameplay code never touches a balance field. Every gain and every spend goes through here, which is
    /// what keeps the balance in one place no matter how many places want to change it.
    /// </para>
    /// <para>
    /// Implementations need not be thread-safe; the game calls them only from the Unity main thread.
    /// </para>
    /// </remarks>
    public interface ICoinWallet
    {
        /// <summary>
        /// Coins the player has now.
        /// </summary>
        int Balance { get; }

        /// <summary>
        /// Raised after the balance changes, with the new balance.
        /// </summary>
        event Action<int> BalanceChanged;

        /// <summary>
        /// Adds coins; an amount of zero or less does nothing.
        /// </summary>
        /// <param name="amount">coins to add</param>
        /// <param name="reason">what the coins are for; used for logging only and never affects the amount</param>
        void Earn(int amount, string reason);

        /// <summary>
        /// Spends coins if the balance covers it, and reports whether it did.
        /// </summary>
        /// <param name="amount">coins to take; zero or less is refused</param>
        /// <param name="reason">what the coins are spent on; used for logging only</param>
        /// <returns>
        /// <see langword="true"/> if the coins were taken; <see langword="false"/> if the balance was short or the
        /// amount was not positive, in which case nothing changed.
        /// </returns>
        bool TrySpend(int amount, string reason);
    }
}
