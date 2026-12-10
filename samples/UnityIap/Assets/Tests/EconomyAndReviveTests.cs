using System.Collections;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
using Sample.Game.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class EconomyAndReviveTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    CoinWallet wallet;
    RunSession session;
    ReviveFlow revive;
    Transform player;

    [SetUp]
    public void ClearSavedProgress()
    {
        // Only this game's keys are removed, so the suite never wipes anything else on the machine.
        PlayerPrefs.DeleteKey("sample.coins");
        PlayerPrefs.DeleteKey("sample.bestDistance");
        PlayerPrefs.Save();
    }

    [TearDown]
    public void RestoreTime()
    {
        Time.timeScale = 1f;
    }

    IEnumerator LoadScene()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        wallet = Object.FindFirstObjectByType<CoinWallet>();
        session = Object.FindFirstObjectByType<RunSession>();
        revive = Object.FindFirstObjectByType<ReviveFlow>();
        player = GameObject.Find("Player").transform;

        Assert.IsNotNull(wallet, "no CoinWallet in the scene");
        Assert.IsNotNull(session, "no RunSession in the scene");
        Assert.IsNotNull(revive, "no ReviveFlow in the scene");

        // The scene opens on the title, so a run is started before anything that needs one. The tutorial
        // is marked as seen first, because it stops time until it is dismissed and these tests measure a
        // run that is actually moving.
        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return null;
    }

    [Test]
    public void TheWalletKnowsItsSavedBalanceBeforeItWakes()
    {
        // The title readout asks in OnEnable, which can run before the wallet's Awake. An inactive host
        // keeps Awake from running, so this is that first frame.
        int previous = GameSave.CoinBalance;
        GameSave.CoinBalance = 1234;

        GameObject host = new GameObject("Wallet");
        host.SetActive(false);
        CoinWallet bare = host.AddComponent<CoinWallet>();

        Assert.AreEqual(1234, bare.Balance, "the wallet reported 0 before it woke");

        Object.DestroyImmediate(host);
        GameSave.CoinBalance = previous;
    }

    [Test]
    public void TheWalletRefusesToOverspendAndKeepsTheBalance()
    {
        GameObject host = new GameObject("Wallet");
        CoinWallet bare = host.AddComponent<CoinWallet>();

        int seen = -1;
        ((ICoinWallet)bare).BalanceChanged += value => seen = value;

        bare.Earn(120, "test");
        Assert.AreEqual(120, bare.Balance);
        Assert.AreEqual(120, seen, "the balance change was not announced");

        Assert.IsFalse(bare.TrySpend(200, "test"), "spending more than the balance was allowed");
        Assert.AreEqual(120, bare.Balance, "a refused spend still moved the balance");

        Assert.IsTrue(bare.TrySpend(50, "test"));
        Assert.AreEqual(70, bare.Balance);
        Assert.AreEqual(70, GameSave.CoinBalance, "the balance was not written to the save");

        Object.DestroyImmediate(host);
    }

    [UnityTest]
    public IEnumerator DyingOnASpikeEndsTheRun()
    {
        yield return LoadScene();

        // A hazard is placed in the character's path rather than searched for, because the opening chunks
        // are deliberately free of them and the run has to be under way before one appears.
        GameObject spike = new GameObject("Test spike");
        spike.AddComponent<SpriteRenderer>();
        BoxCollider2D trigger = spike.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1f, 2f);
        spike.AddComponent<Hazard>();
        spike.transform.position = player.position + Vector3.right * 3f + Vector3.up;

        float deadline = Time.time + 3f;
        while (session.Current == RunSession.State.Running && Time.time < deadline)
        {
            yield return null;
        }

        Assert.AreEqual(RunSession.State.Dead, session.Current, "touching a spike did not end the run");
    }

    [UnityTest]
    public IEnumerator AShortWalletCannotReviveAndIsToldWhy()
    {
        yield return LoadScene();

        session.ReportDeath();
        yield return null;

        ReviveFlow.Offer offer = revive.DescribeOffer();
        Assert.IsFalse(offer.Available, "a revive was offered with an empty wallet");
        Assert.AreEqual(300, offer.Cost, "the first revive should still show its price");
        Assert.AreEqual(GameText.Get(TextKey.NotEnoughCoins), offer.UnavailableReason);
        Assert.IsFalse(revive.TryRevive(), "the revive went through without the coins for it");
        Assert.AreEqual(RunSession.State.Dead, session.Current);
    }

    [UnityTest]
    public IEnumerator EachReviveInARunCostsMoreThanTheLast()
    {
        yield return LoadScene();

        wallet.Earn(5000, "test");

        int[] expected = { 300, 600, 1200 };
        for (int i = 0; i < expected.Length; i++)
        {
            session.ReportDeath();
            yield return null;

            ReviveFlow.Offer offer = revive.DescribeOffer();
            Assert.IsTrue(offer.Available, $"revive {i + 1} was not offered");
            Assert.AreEqual(expected[i], offer.Cost, $"revive {i + 1} costs the wrong amount");

            int before = wallet.Balance;
            Assert.IsTrue(revive.TryRevive(), $"revive {i + 1} failed");
            Assert.AreEqual(before - expected[i], wallet.Balance, $"revive {i + 1} charged the wrong amount");
            Assert.AreEqual(RunSession.State.Running, session.Current, $"revive {i + 1} did not resume the run");

            yield return null;
        }

        session.ReportDeath();
        yield return null;

        ReviveFlow.Offer fourth = revive.DescribeOffer();
        Assert.IsFalse(fourth.Available, "a fourth revive was offered");
        Assert.AreEqual(GameText.Get(TextKey.NoRevivesLeft), fourth.UnavailableReason);
    }

    [UnityTest]
    public IEnumerator ARestartClearsTheRunButKeepsTheCoins()
    {
        yield return LoadScene();

        wallet.Earn(1800, "test");
        yield return new WaitForSeconds(1f);

        session.ReportDeath();
        yield return null;
        Assert.IsTrue(revive.TryRevive(), "the revive that sets up this test failed");

        session.Restart();
        yield return null;

        Assert.AreEqual(RunSession.State.Running, session.Current);
        Assert.AreEqual(1500, wallet.Balance, "restarting should not touch the coins");

        // The revive count is per run, so the first revive of the new run costs the opening price again.
        session.ReportDeath();
        yield return null;
        Assert.AreEqual(300, revive.DescribeOffer().Cost, "the revive price did not reset with the run");
    }

    [UnityTest]
    public IEnumerator TheGameOverScreenAppearsAndReportsTheRun()
    {
        yield return LoadScene();

        GameOverPanel panel = Object.FindFirstObjectByType<GameOverPanel>(FindObjectsInactive.Include);
        Assert.IsNotNull(panel, "no GameOverPanel in the scene");

        GameObject screen = null;
        foreach (Transform child in panel.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Game Over")
            {
                screen = child.gameObject;
            }
        }

        Assert.IsNotNull(screen, "the game over screen is missing from the canvas");
        Assert.IsFalse(screen.activeSelf, "the game over screen is up before anything happened");

        wallet.Earn(80, "test");
        yield return new WaitForSeconds(1f);

        session.ReportDeath();
        yield return null;

        Assert.IsTrue(screen.activeSelf, "dying did not bring up the game over screen");

        string shown = string.Empty;
        foreach (TMP_Text text in screen.GetComponentsInChildren<TMP_Text>(true))
        {
            shown += text.text + "|";
        }

        Debug.Log("[Test] game over screen reads: " + shown);
        Assert.IsTrue(shown.Contains(GameText.Get(TextKey.GameOverTitle)), "the title is missing");
        // The revive label carries a price, so only the fixed part of its format is compared.
        string reviveWithoutCost = GameText.Get(TextKey.ReviveFormat).Substring(0, GameText.Get(TextKey.ReviveFormat).IndexOf('{')).Trim();
        Assert.IsTrue(shown.Contains(reviveWithoutCost), "the revive button has no label");
        Assert.IsTrue(shown.Contains(GameText.Get(TextKey.Restart)), "the restart button has no label");
        Assert.IsTrue(shown.Contains("80"), "the coin balance is not shown");

        session.Restart();
        yield return null;
        Assert.IsFalse(screen.activeSelf, "restarting left the game over screen up");
    }

    /// <summary>A revive puts the character back on ground, with room to run.</summary>
    /// <remarks>
    /// This has been wrong twice. First the revive used the last place the character was grounded, which
    /// is by definition the lip of the gap it fell into - so the player paid and was airborne over the
    /// same hole before the screen finished fading. Then the fix cast a ray down to find the platform and
    /// the ray hit the character's own capsule first, so it put the character back at the top of its own
    /// head, in mid air, over the same hole. Both times it looked from the outside like the revive button
    /// doing nothing.
    ///
    /// So this asserts the two things that were false: there is ground immediately under the character,
    /// and there is ground ahead of it too.
    /// </remarks>
    [UnityTest]
    public IEnumerator AReviveLandsOnGroundWithRoomToRun()
    {
        yield return LoadScene();

        session.StartRun();
        yield return new WaitForSeconds(1.5f);

        // Off the side, the way a real death happens.
        player.position = player.position + Vector3.down * 12f;
        yield return null;

        session.ReportDeath();
        yield return null;

        wallet.Earn(5000, "test");
        Assert.IsTrue(revive.TryRevive(), "the revive was refused");

        yield return null;
        yield return null;

        ContactFilter2D solid = new ContactFilter2D { useTriggers = false, useLayerMask = false };
        RaycastHit2D[] hits = new RaycastHit2D[8];
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();

        Assert.IsTrue(Standing(player.position, solid, hits, body, out float under),
            $"nothing under the character after a revive; it is at y {player.position.y:F2}");

        Debug.Log($"[Test] revived {under:F2} above the ground, with ground {Ahead(player.position, solid, hits, body):F1} units ahead");

        Assert.Less(under, 0.6f, $"the character was put back {under:F2} above the ground, in the air");
        // Eight, which is two platforms and a bit - most of a second at the speed a late run moves. Two
        // and a half units was what the first fix gave back and it read as being dropped into the fall.
        Assert.GreaterOrEqual(Ahead(player.position, solid, hits, body), 6f,
            "the character was put back with no room to see where it is");
    }

    /// <summary>Whether there is ground under a point, and how far down it is.</summary>
    static bool Standing(Vector2 at, ContactFilter2D solid, RaycastHit2D[] hits, Rigidbody2D self,
        out float distance)
    {
        distance = float.MaxValue;

        int found = Physics2D.Raycast(at + Vector2.up * 0.2f, Vector2.down, solid, hits, 6f);
        for (int i = 0; i < found; i++)
        {
            if (hits[i].collider.attachedRigidbody != self)
            {
                distance = Mathf.Min(distance, hits[i].distance - 0.2f);
            }
        }

        return distance < float.MaxValue;
    }

    /// <summary>How far the ground keeps going in front of a point.</summary>
    static float Ahead(Vector2 at, ContactFilter2D solid, RaycastHit2D[] hits, Rigidbody2D self)
    {
        for (float step = 0.5f; step <= 12f; step += 0.5f)
        {
            if (!Standing(at + Vector2.right * step, solid, hits, self, out float under) || under > 0.6f)
            {
                return step - 0.5f;
            }
        }

        return 12f;
    }
}
