using System;
using System.Collections.Generic;
using Sample.Game.Core;
using Sample.OneStore.Purchasing;

namespace Sample.Game.Shop
{
    /// <summary>
    /// What the store last said about the player's subscriptions, and when it said it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The store is asked at launch, when the shop opens and when the shop comes back from the store's own
    /// subscription screen; a purchase is written here directly. Everything in between reads this. The answer
    /// is trusted for three days: long enough for a flight, short enough that a cancelled pass does not run on
    /// for free. Past that, nothing is active until the store is heard from again - the cache is kept, not
    /// cleared, so one successful fetch puts everything back.
    /// </para>
    /// <para>
    /// An expiry is "it was in the last list and is not in this one". That is the only signal the SDK gives -
    /// a purchase fetch lists active subscriptions with no expiry date - and it is enough: the card reads
    /// "expired" instead of "not subscribed", and if the character the player was running as depended on it,
    /// the choice falls back to the free one and the title says so once.
    /// </para>
    /// <para>
    /// A pass can run out while the app stays open, so the answer is also re-asked when it is old
    /// (<see cref="ShouldRecheck"/>): at every run start and every return to the foreground, once ten minutes
    /// have passed - or at once, if any pass is cancelled and so about to end. The run itself never
    /// waits for the store; an expiry found mid-run takes effect from the next run.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class SubscriptionCache
    {
        /// <summary>
        /// How long the store's last answer is acted on; past it, no pass counts as active until the store answers again.
        /// </summary>
        public static readonly TimeSpan TrustFor = TimeSpan.FromDays(3);
        /// <summary>
        /// How old the last answer may be before a run start or a return to the foreground asks again.
        /// </summary>
        public static readonly TimeSpan RecheckAfter = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Raised after every change, so the screens showing ownership can repaint.
        /// </summary>
        public static event Action Changed;

        /// <summary>
        /// Replaces the cache with what the store returned, noting anything that has gone.
        /// </summary>
        public static void Update(IReadOnlyList<SubscriptionInfo> fetched)
        {
            Dictionary<string, bool> previous = Read(GameSave.Subscriptions);
            var current = new Dictionary<string, bool>();
            foreach (SubscriptionInfo sub in fetched)
            {
                current[sub.ProductId] = sub.Recurring;
            }

            var expired = new HashSet<string>(Read(GameSave.ExpiredSubscriptions).Keys);
            bool anyExpiredNow = false;
            foreach (string productId in previous.Keys)
            {
                if (!current.ContainsKey(productId))
                {
                    expired.Add(productId);
                    anyExpiredNow = true;
                }
            }

            expired.ExceptWith(current.Keys);

            GameSave.Subscriptions = Write(current);
            GameSave.ExpiredSubscriptions = string.Join(";", expired);
            GameSave.SubscriptionsCheckedAtTicks = DateTime.UtcNow.Ticks;

            if (anyExpiredNow)
            {
                FlagIfSelectedCharacterLost();
            }

            GameSave.Flush();
            Changed?.Invoke();
        }

        /// <summary>
        /// Marks a subscription active the moment its purchase comes through, before the next fetch confirms it.
        /// </summary>
        /// <remarks>
        /// A purchase is proof of a connection, so the trust window restarts too.
        /// </remarks>
        public static void Activate(string productId)
        {
            Dictionary<string, bool> current = Read(GameSave.Subscriptions);
            current[productId] = true;
            var expired = new HashSet<string>(Read(GameSave.ExpiredSubscriptions).Keys);
            expired.Remove(productId);

            GameSave.Subscriptions = Write(current);
            GameSave.ExpiredSubscriptions = string.Join(";", expired);
            GameSave.SubscriptionsCheckedAtTicks = DateTime.UtcNow.Ticks;
            GameSave.Flush();
            Changed?.Invoke();
        }

        /// <summary>
        /// True while the last fetch is recent enough to act on.
        /// </summary>
        public static bool Trusted
        {
            get
            {
                long ticks = GameSave.SubscriptionsCheckedAtTicks;
                return ticks > 0 && DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) <= TrustFor;
            }
        }

        /// <summary>
        /// True when a cached pass is cancelled and so will drop out at the end of its period.
        /// </summary>
        public static bool AnyCancelled
        {
            get
            {
                foreach (KeyValuePair<string, bool> pair in Read(GameSave.Subscriptions))
                {
                    if (!pair.Value)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Whether the store should be asked again now: never asked, asked more than <see cref="RecheckAfter"/>
        /// ago, or holding a cancelled pass whose end the store will not announce.
        /// </summary>
        public static bool ShouldRecheck
        {
            get
            {
                if (AnyCancelled)
                {
                    return true;
                }

                long ticks = GameSave.SubscriptionsCheckedAtTicks;
                return ticks == 0 || DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc) >= RecheckAfter;
            }
        }

        /// <summary>
        /// The store listed it, and that listing is still trusted.
        /// </summary>
        public static bool IsActive(string productId) => Trusted && IsCached(productId);

        /// <summary>
        /// The store listed it last time, trusted or not. What "check again" is asking about.
        /// </summary>
        public static bool IsCached(string productId) => Read(GameSave.Subscriptions).ContainsKey(productId);

        /// <summary>
        /// Listed once, gone since, and not back.
        /// </summary>
        public static bool WasActive(string productId) => Read(GameSave.ExpiredSubscriptions).ContainsKey(productId);

        /// <summary>
        /// <see langword="true"/> if it renews next period; <see langword="false"/> if it is cancelled and running
        /// out, or not cached.
        /// </summary>
        public static bool IsRecurring(string productId) =>
            Read(GameSave.Subscriptions).TryGetValue(productId, out bool recurring) && recurring;

        /// <summary>
        /// True once, when a subscription the player was using has run out since they last saw the title; clears
        /// the flag and saves.
        /// </summary>
        public static bool ConsumeExpiredNotice()
        {
            if (!GameSave.SubscriptionExpiredNotice)
            {
                return false;
            }

            GameSave.SubscriptionExpiredNotice = false;
            GameSave.Flush();
            return true;
        }

        /// <summary>
        /// Drops everything, so a test can start from nothing.
        /// </summary>
        public static void Forget()
        {
            GameSave.Subscriptions = string.Empty;
            GameSave.ExpiredSubscriptions = string.Empty;
            GameSave.SubscriptionsCheckedAtTicks = 0;
            GameSave.SubscriptionExpiredNotice = false;
        }

        /// <summary>
        /// Drops the chosen character and raises the title's notice when the pass it needed has just gone.
        /// </summary>
        static void FlagIfSelectedCharacterLost()
        {
            string selected = GameSave.SelectedCharacter;
            if (string.IsNullOrEmpty(selected) || CharacterEntitlements.OwnsById(selected))
            {
                return;
            }

            GameSave.SelectedCharacter = string.Empty;
            GameSave.SubscriptionExpiredNotice = true;
        }

        // "productId:1;productId:0" - the flag is the recurring state.
        static Dictionary<string, bool> Read(string saved)
        {
            var result = new Dictionary<string, bool>();
            if (string.IsNullOrEmpty(saved))
            {
                return result;
            }

            foreach (string entry in saved.Split(';'))
            {
                if (entry.Length == 0)
                {
                    continue;
                }

                int colon = entry.IndexOf(':');
                string productId = colon < 0 ? entry : entry.Substring(0, colon);
                bool recurring = colon < 0 || entry.Substring(colon + 1) == "1";
                result[productId] = recurring;
            }

            return result;
        }

        static string Write(Dictionary<string, bool> subscriptions)
        {
            var parts = new List<string>(subscriptions.Count);
            foreach (KeyValuePair<string, bool> pair in subscriptions)
            {
                parts.Add(pair.Key + ":" + (pair.Value ? "1" : "0"));
            }

            return string.Join(";", parts);
        }
    }
}
