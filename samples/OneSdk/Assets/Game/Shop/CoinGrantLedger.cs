using System;
using System.Collections.Generic;
using Sample.Game.Core;

namespace Sample.Game.Shop
{
    /// <summary>
    /// Which coin pack purchases have already been paid into the wallet, by purchase token.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The store keeps a purchase "pending" until the app confirms it, and hands it back on every fetch until
    /// then. If the app pays the coins, then dies before confirming, the next launch sees the same pending
    /// purchase again. Without a record it would pay again. The token is written here in the same save as the
    /// coins, and removed once the store has confirmed, so a purchase pays out exactly once whatever happens
    /// in between. Plain PlayerPrefs, like the rest of the save: a sample does not defend against a player
    /// editing their own device.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class CoinGrantLedger
    {
        const char EntrySeparator = ';';
        const char ValueSeparator = '=';

        /// <summary>
        /// Whether the purchase with <paramref name="token"/> has been paid but not yet confirmed.
        /// </summary>
        public static bool Contains(string token)
        {
            return Read().ContainsKey(token);
        }

        /// <summary>
        /// Notes that <paramref name="coins"/> were paid for <paramref name="token"/>.
        /// </summary>
        /// <remarks>
        /// Does not save; the caller does, with the coins, so both land in the same write.
        /// </remarks>
        public static void Record(string token, int coins)
        {
            Dictionary<string, int> entries = Read();
            entries[token] = coins;
            Write(entries);
        }

        /// <summary>
        /// Forgets <paramref name="token"/> once the store has confirmed it. Does not save.
        /// </summary>
        public static void Remove(string token)
        {
            Dictionary<string, int> entries = Read();
            if (entries.Remove(token))
            {
                Write(entries);
            }
        }

        /// <summary>
        /// Every unconfirmed payout, for the debug screen.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, int>> All()
        {
            return new List<KeyValuePair<string, int>>(Read());
        }

        static Dictionary<string, int> Read()
        {
            var entries = new Dictionary<string, int>();
            foreach (string entry in GameSave.CoinGrants.Split(EntrySeparator))
            {
                int split = entry.IndexOf(ValueSeparator);
                if (split <= 0)
                {
                    continue;
                }

                if (int.TryParse(entry.Substring(split + 1), out int coins))
                {
                    entries[entry.Substring(0, split)] = coins;
                }
            }

            return entries;
        }

        static void Write(Dictionary<string, int> entries)
        {
            var parts = new List<string>(entries.Count);
            foreach (KeyValuePair<string, int> pair in entries)
            {
                parts.Add(pair.Key + ValueSeparator + pair.Value);
            }

            GameSave.CoinGrants = string.Join(EntrySeparator.ToString(), parts);
        }
    }
}
