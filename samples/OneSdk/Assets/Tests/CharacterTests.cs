using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.Shop;
using Sample.OneStore.Purchasing;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

/// <summary>
/// Owning and choosing a character, and what happens when the save says something this build cannot
/// honour.
/// </summary>
/// <remarks>
/// A save outlives the build that wrote it. It can name a character that has since been renamed, removed,
/// or that only exists in a newer version, and it can name one whose pass the player does not hold - a file
/// copied from another device, or a subscription that ran out. Every one of those has to land on somebody
/// rather than on nothing, and the only answer that cannot itself be missing is the character everybody
/// starts with.
/// </remarks>
public class CharacterTests
{
    const string RosterPath = "Assets/Game/Settings/Characters/CharacterRoster.asset";

    [SetUp]
    public void ClearSavedProgress()
    {
        PlayerPrefs.DeleteKey("sample.selectedCharacter");
        SubscriptionCache.Forget();
        PlayerPrefs.Save();
    }

    [TearDown]
    public void ClearAgain()
    {
        ClearSavedProgress();
    }

#if UNITY_EDITOR
    static CharacterRoster Roster()
    {
        CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);
        Assert.IsNotNull(roster, "the character roster is missing");
        return roster;
    }

    [Test]
    public void TheLineupOpensWithAFreeCharacterAndSellsTheRestAsPasses()
    {
        CharacterRoster roster = Roster();
        Assert.Greater(roster.Count, 1, "a lineup of one is not a lineup");

        Assert.IsTrue(CharacterEntitlements.IsFree(roster.Default), "the character everybody starts with is not free");
        Assert.IsEmpty(roster.Default.Abilities,
            "the character every gap in the library is measured against has an ability");

        for (int i = 1; i < roster.Count; i++)
        {
            Assert.IsNotNull(CharacterEntitlements.ProductFor(roster[i].Id), roster[i].Id + " has no pass but is not the default");
            Assert.IsNotEmpty(roster[i].Abilities, roster[i].Id + " costs a subscription and does nothing");
        }
    }

    /// <summary>
    /// The assets store their names as numbers, so a text key inserted mid-list renames them all without
    /// a single error. It happened once: every card read as the word two keys earlier.
    /// </summary>
    [Test]
    public void EveryCharacterIsCalledByItsOwnName()
    {
        CharacterRoster roster = Roster();
        var expected = new System.Collections.Generic.Dictionary<string, TextKey>
        {
            { "scout", TextKey.CharacterDefault },
            { "hopper", TextKey.CharacterRabbit },
            { "drifter", TextKey.CharacterGlider },
            { "warden", TextKey.CharacterGuardian }
        };

        for (int i = 0; i < roster.Count; i++)
        {
            Assert.IsTrue(expected.ContainsKey(roster[i].Id), roster[i].Id + " is not in this test's list");
            Assert.AreEqual(expected[roster[i].Id], roster[i].DisplayName, roster[i].Id + " is called by the wrong name");
        }
    }

    [Test]
    public void EveryCharacterHasItsOwnIdAndSomethingToDrawWith()
    {
        System.Collections.Generic.HashSet<string> ids =
            new System.Collections.Generic.HashSet<string>();

        CharacterRoster roster = Roster();
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterDefinition character = roster[i];

            Assert.IsTrue(ids.Add(character.Id),
                character.Id + " is used by two characters, so the save cannot tell them apart");

            Assert.IsNotNull(character.RunFrames, character.Id + " has no run frames");
            Assert.Greater(character.RunFrames.Length, 1, character.Id + " cannot animate a run");
            Assert.IsNotNull(character.JumpSprite, character.Id + " has nothing to draw in the air");
        }
    }

    [Test]
    public void TheFreeCharacterIsOwnedWithoutTheSaveSayingSo()
    {
        CharacterRoster roster = Roster();

        Assert.IsTrue(CharacterProgress.Owns(roster.Default));
        Assert.IsEmpty(GameSave.Subscriptions, "the free character was written to the save");
    }

    [Test]
    public void ASubscribedCharacterSurvivesTheGameBeingClosed()
    {
        CharacterRoster roster = Roster();
        CharacterDefinition bought = roster[1];

        Assert.IsFalse(CharacterProgress.Owns(bought));

        SubscriptionCache.Update(new[] { new SubscriptionInfo(CharacterEntitlements.ProductFor(bought.Id), "token", recurring: true) });
        CharacterProgress.Select(bought);

        // Nothing is held in memory: what the next start reads is what PlayerPrefs has.
        Assert.IsTrue(CharacterProgress.Owns(bought), "the subscription did not survive");
        Assert.AreEqual(bought, CharacterProgress.Selected(roster), "the choice did not survive");
    }

    [Test]
    public void ACharacterTheSaveNamesButThisBuildDoesNotHaveFallsBackToTheFreeOne()
    {
        CharacterRoster roster = Roster();

        GameSave.SelectedCharacter = "a-character-from-the-future";

        Assert.AreEqual(roster.Default, CharacterProgress.Selected(roster));
    }

    [Test]
    public void ACharacterTheSaveChoseButNobodyBoughtFallsBackToTheFreeOne()
    {
        CharacterRoster roster = Roster();

        // Selected without a pass behind it, which is what an edited or copied save looks like.
        GameSave.SelectedCharacter = roster[1].Id;

        Assert.AreEqual(roster.Default, CharacterProgress.Selected(roster));
    }

    [Test]
    public void ChoosingACharacterNobodyOwnsDoesNothing()
    {
        CharacterRoster roster = Roster();

        CharacterProgress.Select(roster[1]);

        Assert.AreEqual(roster.Default, CharacterProgress.Selected(roster));
        Assert.IsEmpty(GameSave.SelectedCharacter, "an unowned character was written to the save");
    }

    /// <summary>
    /// Adding a character is an asset and nothing else.
    /// </summary>
    /// <remarks>
    /// Built in memory rather than written to disk, because what is being checked is that the rest of the
    /// game works from the roster - not that the library builder can write a file. A character nobody has
    /// mapped to a pass is free (D-S19): the mapping is the one line that makes it a paid one.
    /// </remarks>
    [Test]
    public void ACharacterCanBeAddedWithoutTouchingAnyCode()
    {
        CharacterDefinition invented = ScriptableObject.CreateInstance<CharacterDefinition>();
        invented.SetAuthoredValues("invented", TextKey.CharacterDefault,
            Roster().Default.RunFrames, Roster().Default.IdleFrames, Roster().Default.JumpSprite,
            Roster().Default.FallSprite,
            Color.magenta, new[] { AbilityKind.Shield });

        CharacterRoster roster = ScriptableObject.CreateInstance<CharacterRoster>();
        roster.SetAuthoredValues(new[] { Roster().Default, invented });

        Assert.AreEqual(invented, roster.Find("invented"));
        Assert.IsTrue(CharacterProgress.Owns(invented), "a character with no pass is free");

        CharacterProgress.Select(invented);
        Assert.AreEqual(invented, CharacterProgress.Selected(roster));

        Object.DestroyImmediate(invented);
        Object.DestroyImmediate(roster);
    }
#if UNITY_EDITOR
    /// <summary>Every character has somewhere to stand, and it is not a running frame.</summary>
    /// <remarks>
    /// The title holds a character on ground that is not moving, and until now it played the run cycle
    /// there - a rabbit sprinting on the spot. The pack draws a stand and a crouch for every character and
    /// the game was loading neither.
    ///
    /// The second assertion is the one that matters: the idle has to be different frames from the run, or
    /// this is the same bug with more data behind it.
    /// </remarks>
    [Test]
    public void EveryCharacterHasSomewhereToStand()
    {
        CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);
        Assert.IsNotNull(roster, "the roster is missing");

        for (int i = 0; i < roster.Count; i++)
        {
            CharacterDefinition character = roster[i];

            Assert.IsNotNull(character.IdleFrames, character.Id + " has no idle frames at all");
            Assert.GreaterOrEqual(character.IdleFrames.Length, 2,
                character.Id + " has " + character.IdleFrames.Length + " idle frame, which does not move");

            for (int f = 0; f < character.IdleFrames.Length; f++)
            {
                Assert.IsNotNull(character.IdleFrames[f], character.Id + " is missing idle frame " + f);

                for (int r = 0; r < character.RunFrames.Length; r++)
                {
                    Assert.AreNotSame(character.RunFrames[r], character.IdleFrames[f],
                        character.Id + " stands in a running frame");
                }
            }
        }

        Debug.Log($"[Test] {roster.Count} characters each stand in frames of their own");
    }
#endif

#endif
}
