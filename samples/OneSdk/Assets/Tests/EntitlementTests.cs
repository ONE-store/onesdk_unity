using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStore.Generated;
using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.Shop;
using Sample.OneStore.Purchasing;
using UnityEngine;

/// <summary>
/// From what the store lists to what the player owns: the seven card states, the All Pass over a single pass,
/// an expiry taking the running character with it, and a cache that is too old to trust.
/// </summary>
public class EntitlementTests
{
    CharacterDefinition scout;
    CharacterDefinition hopper;
    CharacterDefinition drifter;
    CharacterDefinition warden;

    [SetUp]
    public void Start()
    {
        SubscriptionCache.Forget();
        GameSave.SelectedCharacter = string.Empty;
        scout = Make("scout");
        hopper = Make("hopper");
        drifter = Make("drifter");
        warden = Make("warden");
    }

    [TearDown]
    public void Stop()
    {
        SubscriptionCache.Forget();
        GameSave.SelectedCharacter = string.Empty;
        foreach (CharacterDefinition character in new[] { scout, hopper, drifter, warden })
        {
            UnityEngine.Object.DestroyImmediate(character);
        }
    }

    static CharacterDefinition Make(string id)
    {
        var character = ScriptableObject.CreateInstance<CharacterDefinition>();
        character.SetAuthoredValues(id, TextKey.CharacterDefault, null, null, null, null, Color.white, new AbilityKind[0]);
        return character;
    }

    static SubscriptionInfo Sub(string productId, bool recurring = true) => new SubscriptionInfo(productId, "token-" + productId, recurring);

    static void Listed(params SubscriptionInfo[] subscriptions) => SubscriptionCache.Update(new List<SubscriptionInfo>(subscriptions));

    [Test]
    public void WithNoCacheOnlyTheFreeCharacterIsOwned()
    {
        Assert.IsTrue(CharacterEntitlements.Owns(scout));
        Assert.AreEqual(PassState.Owned, CharacterEntitlements.StateOf(scout));
        foreach (CharacterDefinition paid in new[] { hopper, drifter, warden })
        {
            Assert.IsFalse(CharacterEntitlements.Owns(paid), paid.Id);
            Assert.AreEqual(PassState.NotSubscribed, CharacterEntitlements.StateOf(paid), paid.Id);
        }

        Assert.AreEqual(PassState.NotSubscribed, CharacterEntitlements.StateOfAllPass());
        Assert.IsFalse(SubscriptionCache.Trusted, "nothing has been heard from the store");
    }

    [Test]
    public void ARecurringPassUnlocksItsCharacterAndNoOther()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));

        Assert.AreEqual(PassState.Subscribed, CharacterEntitlements.StateOf(hopper));
        Assert.IsTrue(CharacterEntitlements.Owns(hopper));
        Assert.AreEqual(PassState.NotSubscribed, CharacterEntitlements.StateOf(drifter));
        Assert.IsFalse(CharacterEntitlements.Owns(drifter));
        Assert.IsTrue(SubscriptionCache.Trusted);
    }

    [Test]
    public void ACancelledPassIsExpiringAndStillOwned()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper, recurring: false));

        Assert.AreEqual(PassState.Expiring, CharacterEntitlements.StateOf(hopper));
        Assert.IsTrue(CharacterEntitlements.Owns(hopper), "cancelled runs to the end of the period");
    }

    [Test]
    public void TheAllPassCoversEverySingleCard()
    {
        Listed(Sub(OneStoreProducts.SubCharAllpass));

        foreach (CharacterDefinition paid in new[] { hopper, drifter, warden })
        {
            Assert.AreEqual(PassState.IncludedInAllPass, CharacterEntitlements.StateOf(paid), paid.Id);
            Assert.IsTrue(CharacterEntitlements.Owns(paid), paid.Id);
        }

        Assert.AreEqual(PassState.Subscribed, CharacterEntitlements.StateOfAllPass());
    }

    [Test]
    public void TheAllPassWinsOverASinglePassOnTheSameCharacter()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper), Sub(OneStoreProducts.SubCharAllpass));

        Assert.AreEqual(PassState.IncludedInAllPass, CharacterEntitlements.StateOf(hopper), "the card must not sell or manage twice");
        Assert.IsTrue(SubscriptionCache.IsActive(OneStoreProducts.SubCharHopper), "the single pass is still recorded");
    }

    [Test]
    public void APassThatDropsOutReadsExpiredAndTakesTheRunningCharacterBackToTheFreeOne()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));
        GameSave.SelectedCharacter = "hopper";
        int changes = 0;
        SubscriptionCache.Changed += () => changes++;

        Listed();

        Assert.AreEqual(PassState.Expired, CharacterEntitlements.StateOf(hopper));
        Assert.IsFalse(CharacterEntitlements.Owns(hopper));
        Assert.AreEqual(PassState.NotSubscribed, CharacterEntitlements.StateOf(drifter), "never held is not expired");
        Assert.IsEmpty(GameSave.SelectedCharacter, "the choice should fall back to the free character");
        Assert.IsTrue(SubscriptionCache.ConsumeExpiredNotice(), "the title has something to say");
        Assert.IsFalse(SubscriptionCache.ConsumeExpiredNotice(), "and says it once");
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void AnExpiryOfAPassNobodyWasUsingIsNotAnnounced()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));
        GameSave.SelectedCharacter = "scout";

        Listed();

        Assert.AreEqual("scout", GameSave.SelectedCharacter);
        Assert.IsFalse(SubscriptionCache.ConsumeExpiredNotice());
    }

    [Test]
    public void ResubscribingClearsExpired()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));
        Listed();
        Assert.AreEqual(PassState.Expired, CharacterEntitlements.StateOf(hopper));

        SubscriptionCache.Activate(OneStoreProducts.SubCharHopper);

        Assert.AreEqual(PassState.Subscribed, CharacterEntitlements.StateOf(hopper));
        Assert.IsFalse(SubscriptionCache.WasActive(OneStoreProducts.SubCharHopper));
    }

    [Test]
    public void ACacheOlderThanThreeDaysUnlocksNothingUntilTheStoreIsHeardFromAgain()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));
        GameSave.SubscriptionsCheckedAtTicks = DateTime.UtcNow.AddDays(-4).Ticks;

        Assert.IsFalse(SubscriptionCache.Trusted);
        Assert.IsFalse(SubscriptionCache.IsActive(OneStoreProducts.SubCharHopper));
        Assert.IsTrue(SubscriptionCache.IsCached(OneStoreProducts.SubCharHopper), "the cache is kept, not cleared");
        Assert.AreEqual(PassState.CheckAgain, CharacterEntitlements.StateOf(hopper));
        Assert.AreEqual(PassState.NotSubscribed, CharacterEntitlements.StateOf(drifter), "check again is only for what was cached");
        Assert.IsFalse(CharacterEntitlements.Owns(hopper));

        Listed(Sub(OneStoreProducts.SubCharHopper));

        Assert.AreEqual(PassState.Subscribed, CharacterEntitlements.StateOf(hopper), "one fetch puts it all back");
    }

    [Test]
    public void TheStoreIsAskedAgainWhenTheAnswerIsOldOrAPassIsCancelled()
    {
        Assert.IsTrue(SubscriptionCache.ShouldRecheck, "never asked: ask");

        Listed(Sub(OneStoreProducts.SubCharHopper));
        Assert.IsFalse(SubscriptionCache.ShouldRecheck, "just asked, all recurring: do not ask");

        GameSave.SubscriptionsCheckedAtTicks = DateTime.UtcNow.AddMinutes(-11).Ticks;
        Assert.IsTrue(SubscriptionCache.ShouldRecheck, "eleven minutes old: ask");

        Listed(Sub(OneStoreProducts.SubCharHopper, recurring: false));
        Assert.IsTrue(SubscriptionCache.AnyCancelled);
        Assert.IsTrue(SubscriptionCache.ShouldRecheck, "a cancelled pass is about to end and the store will not say when: always ask");

        Listed();
        Assert.IsFalse(SubscriptionCache.ShouldRecheck, "nothing held, just asked: do not ask");
    }

    [Test]
    public void ACacheTwoDaysOldIsStillTrusted()
    {
        Listed(Sub(OneStoreProducts.SubCharHopper));
        GameSave.SubscriptionsCheckedAtTicks = DateTime.UtcNow.AddDays(-2).Ticks;

        Assert.IsTrue(SubscriptionCache.Trusted);
        Assert.IsTrue(CharacterEntitlements.Owns(hopper));
    }
}
