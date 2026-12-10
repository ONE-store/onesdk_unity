using System;
using Sample.Game.Core;
using UnityEngine;

namespace Sample.Game.Economy
{
    /// <summary>
    /// Holds the player's coins and keeps them across sessions.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; called only from the Unity main thread.
    /// </remarks>
    public sealed class CoinWallet : MonoBehaviour, ICoinWallet
    {
        int balance;
        int earnedThisRun;
        bool loaded;

        public int Balance
        {
            get
            {
                Load();
                return balance;
            }
        }

        /// <summary>
        /// Coins picked up since the current run began.
        /// </summary>
        /// <remarks>
        /// Shown on the readout, because a balance that only ever creeps upward tells the player nothing about
        /// the run they are in.
        /// </remarks>
        public int EarnedThisRun => earnedThisRun;

        public event Action<int> BalanceChanged;

        /// <summary>
        /// Reads the saved balance the first time anyone asks.
        /// </summary>
        /// <remarks>
        /// Scene objects wake in no promised order, and the title readout asks in its OnEnable; when that ran
        /// before this wallet's Awake it showed 0 on the first frame and the saved coins looked lost.
        /// </remarks>
        void Load()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            balance = GameSave.CoinBalance;
        }

        public void Earn(int amount, string reason)
        {
            if (amount <= 0)
            {
                return;
            }

            Load();
            balance += amount;
            earnedThisRun += amount;
            Store(reason, amount);
        }

        /// <summary>
        /// Starts the per-run tally over.
        /// </summary>
        /// <remarks>
        /// Called when a fresh run begins; a revive continues the same run and deliberately keeps the tally,
        /// along with the coins it already earned.
        /// </remarks>
        public void BeginRun()
        {
            earnedThisRun = 0;
        }

        public bool TrySpend(int amount, string reason)
        {
            Load();
            if (amount <= 0 || balance < amount)
            {
                return false;
            }

            balance -= amount;
            Store(reason, -amount);
            return true;
        }

        /// <summary>
        /// Saves the balance and announces it; every change goes through here so the two never drift apart.
        /// </summary>
        void Store(string reason, int delta)
        {
            GameSave.CoinBalance = balance;
            BalanceChanged?.Invoke(balance);

            // The string is only built when the log is actually compiled in, so a run never pays for it.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[Sample] Coins " + (delta > 0 ? "+" : "") + delta + " (" + reason + "), balance " + balance);
#endif
        }
    }
}
