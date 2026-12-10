using System.Collections.Generic;
using OneStore.Generated;
using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.UI;
using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Shop
{
    /// <summary>
    /// Keeps the subscription cache in step with the store, and acknowledges a pass the moment it is bought.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The coin handler's twin, and simpler: a subscription grants nothing to count, so there is no ledger.
    /// A bought pass is marked active before the store is told (the player is looking at the card), and the
    /// next fetch - when the shop opens, on a recheck or a restore - is the truth. Buying the All Pass while a
    /// single pass is still running is allowed; the player is told the single one has to be cancelled in the
    /// store, because the game cannot do that for them.
    /// </para>
    /// <para>
    /// A single character's pass is followed by a question - use it now, or later.
    /// Not for the All Pass, which is every character and so no one in particular, and not when the character
    /// is already the one in use.
    /// </para>
    /// <para>
    /// It also asks the store again when the cache is old: at every run start (start, restart, revive) and
    /// every return to the foreground, if ten minutes have passed or a cancelled pass is about to end.
    /// The store is never waited for - the run starts on the cached answer, and an expiry found
    /// while running takes effect from the next run, with the title saying so.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class SubscriptionPurchaseHandler : MonoBehaviour
    {
        [SerializeField] Storefront storefront;
        [SerializeField] NoticePanel notice;
        [SerializeField] RunSession session;
        [SerializeField] CharacterRoster roster;

        int lastRecheckFrame = -1;

        void OnEnable()
        {
            storefront.PurchasePending += OnPurchasePending;
            storefront.PurchasesFetched += OnPurchasesFetched;
            session.RunStarted += Recheck;
            session.Resumed += Recheck;
        }

        void OnDisable()
        {
            storefront.PurchasePending -= OnPurchasePending;
            storefront.PurchasesFetched -= OnPurchasesFetched;
            session.RunStarted -= Recheck;
            session.Resumed -= Recheck;
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
                Recheck();
            }
        }

        /// <summary>
        /// Asks the store again if the cached answer is old enough to doubt. Never blocks the caller.
        /// </summary>
        void Recheck()
        {
            // Idle means Initialize has not run yet (launch is its own fetch); Busy means one is already out,
            // and the SDK fails a second query of the same kind rather than queueing it.
            // A run start raises RunStarted and Resumed in the same frame; one question is enough.
            if (storefront.Connection == StoreConnection.Idle || storefront.Connection == StoreConnection.Unavailable
                || storefront.Busy || lastRecheckFrame == Time.frameCount || !SubscriptionCache.ShouldRecheck)
            {
                return;
            }

            lastRecheckFrame = Time.frameCount;
            storefront.Restore();
        }

        void OnPurchasePending(PurchaseResult result)
        {
            if (!result.IsSubscription)
            {
                return;
            }

            bool singlePassRunning = result.ProductId == OneStoreProducts.SubCharAllpass && AnySinglePassActive();
            SubscriptionCache.Activate(result.ProductId);
            storefront.Confirm(result.Token);

            if (singlePassRunning && notice != null)
            {
                notice.Show(GameText.Get(TextKey.AllPassOverlapHint));
            }

            OfferToUse(result.ProductId);
        }

        /// <summary>
        /// Asks whether to switch to the character a single pass just unlocked.
        /// </summary>
        void OfferToUse(string productId)
        {
            CharacterDefinition character = CharacterFor(productId);
            if (character == null || notice == null || CharacterProgress.Selected(roster) == character)
            {
                return;
            }

            string name = GameText.Get(character.DisplayName);
            notice.Ask(string.Format(GameText.Get(TextKey.SubscribedAskFormat), name),
                GameText.Get(TextKey.CharacterSelect), GameText.Get(TextKey.Later), () =>
                {
                    CharacterProgress.Select(character);
                    session.ApplyChosenCharacter();
                    GameSave.Flush();
                });
        }

        /// <summary>
        /// The character a single pass unlocks; null for the All Pass and for anything else.
        /// </summary>
        CharacterDefinition CharacterFor(string productId)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                if (CharacterEntitlements.ProductFor(roster[i].Id) == productId)
                {
                    return roster[i];
                }
            }

            return null;
        }

        void OnPurchasesFetched(IReadOnlyList<SubscriptionInfo> subscriptions, int _)
        {
            SubscriptionCache.Update(subscriptions);
        }

        static bool AnySinglePassActive()
        {
            return SubscriptionCache.IsActive(OneStoreProducts.SubCharHopper)
                   || SubscriptionCache.IsActive(OneStoreProducts.SubCharDrifter)
                   || SubscriptionCache.IsActive(OneStoreProducts.SubCharWarden);
        }
    }
}
