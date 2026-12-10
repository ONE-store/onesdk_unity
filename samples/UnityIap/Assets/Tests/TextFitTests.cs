using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Shop;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// No label runs out of its box, in the longer language, with the largest numbers the game can hold.
/// </summary>
/// <remarks>
/// The boxes were measured against Korean and today's balances, and that is what every other test sees. A
/// player with an English phone and a balance past a million is the one who finds the word hanging off a
/// button. This puts the whole canvas in that state - English, a balance of int.MaxValue, a record of
/// 999,999 m - opens every screen in turn and reads where each label actually drew.
/// </remarks>
public class TextFitTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";
    const int MaxRecord = 999999;

    /// <summary>Developer screens and labels that deliberately cut their text short.</summary>
    static readonly HashSet<string> Skipped = new HashSet<string> { "IAP debug", "Version" };

    SystemLanguage languageBefore;

    [SetUp]
    public void WorstCaseSave()
    {
        languageBefore = GameText.Language;
        GameSave.CoinBalance = int.MaxValue;
        GameSave.BestDistanceMetres = MaxRecord;
        GameSave.BestCombo = 999;
        GameSave.TutorialSeen = true;
        GameSave.Flush();
    }

    [TearDown]
    public void ClearSave()
    {
        PlayerPrefs.DeleteKey("sample.coins");
        PlayerPrefs.DeleteKey("sample.bestDistance");
        PlayerPrefs.DeleteKey("sample.bestCombo");
        PlayerPrefs.DeleteKey("sample.tutorialSeen");
        PlayerPrefs.DeleteKey("sample.language");
        PlayerPrefs.Save();
        GameText.Use(languageBefore);
        SubscriptionCache.Forget();
#if UNITY_EDITOR
        Sample.OneStore.Purchasing.FakeStore.Reset();
#endif
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator NoLabelRunsOutOfItsBoxInEnglishWithTheLargestNumbers()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;
        GameText.Use(SystemLanguage.English);
        yield return null;

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Assert.IsNotNull(canvas, "no canvas in the scene");
        FillGameOver(canvas);

        List<string> overflowing = new List<string>();
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            GameObject screen = canvas.transform.GetChild(i).gameObject;
            if (Skipped.Contains(screen.name))
            {
                continue;
            }

            bool wasActive = screen.activeSelf;
            screen.SetActive(true);
            // The popup intro scales the panel for a few frames; measure it at rest.
            yield return new WaitForSecondsRealtime(0.3f);
            Canvas.ForceUpdateCanvases();

            foreach (TMP_Text text in screen.GetComponentsInChildren<TMP_Text>(false))
            {
                if (Overflows(text, out string how) && !Skipped.Contains(text.name))
                {
                    overflowing.Add($"{screen.name}/{PathOf(text.transform, screen.transform)} \"{text.text}\": {how}");
                }
            }

            screen.SetActive(wasActive);
        }

        Assert.IsEmpty(overflowing, "these labels run out of their boxes:\n" + string.Join("\n", overflowing));
    }

#if UNITY_EDITOR
    /// <summary>
    /// The shop's words change with what the store says, so the first test sees only one of them. This one
    /// holds the All Pass - the longest words there are, "Included in All Pass" - and reads every card and
    /// every preview, in the shop and in the character window.
    /// </summary>
    [UnityTest]
    public IEnumerator NoShopLabelRunsOutWithTheAllPassHeld()
    {
        Sample.OneStore.Purchasing.FakeStore.Current = Sample.OneStore.Purchasing.FakeStore.Scenario.SubscribedRecurring;
        Sample.OneStore.Purchasing.FakeStore.ScenarioProductId = OneStore.Generated.OneStoreProducts.SubCharAllpass;
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        yield return null;
        GameText.Use(SystemLanguage.English);

        ShopPanel shop = Object.FindFirstObjectByType<ShopPanel>(FindObjectsInactive.Include);
        List<string> overflowing = new List<string>();
        foreach (bool window in new[] { false, true })
        {
            if (window)
            {
                shop.OpenCharacterWindow();
            }
            else
            {
                shop.Open(ShopPanel.Tab.Characters);
            }

            yield return new WaitForSecondsRealtime(0.3f);
            foreach (Button card in shop.GetComponentsInChildren<Button>(false))
            {
                if (!card.name.StartsWith("Card ") && card.name != "All Pass")
                {
                    continue;
                }

                card.onClick.Invoke();
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (TMP_Text text in shop.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (Overflows(text, out string how))
                    {
                        overflowing.Add($"{(window ? "window" : "shop")} after {card.name}: {PathOf(text.transform, shop.transform)} \"{text.text}\": {how}");
                    }
                }
            }
        }

        Assert.IsEmpty(overflowing, "these labels run out of their boxes:\n" + string.Join("\n", overflowing));
    }
#endif

    /// <summary>
    /// The game over panel is filled when a run ends. The figures are written straight in, in the panel's own
    /// formats, at the largest a run can reach.
    /// </summary>
    static void FillGameOver(Canvas canvas)
    {
        Transform panel = canvas.transform.Find("Game Over/Panel");
        Assert.IsNotNull(panel, "no game over panel");
        Set(panel, "Distance", string.Format(GameText.Get(TextKey.DistanceFormat), MaxRecord));
        Set(panel, "Best", string.Format(GameText.Get(TextKey.BestFormat), MaxRecord));
        Set(panel, "Earned", string.Format(GameText.Get(TextKey.CoinsEarnedFormat), 99999));
        Set(panel, "Coins", string.Format(GameText.Get(TextKey.CoinBalanceFormat), int.MaxValue));
        Set(panel, "Best combo", GameText.Get(TextKey.BestCombo) + " 999 / 999");
        Set(panel, "Label", string.Format(GameText.Get(TextKey.ReviveFormat), 1200), "Revive");
    }

    static void Set(Transform panel, string name, string value, string under = null)
    {
        foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == name && (under == null || text.transform.parent.name == under))
            {
                text.text = value;
                return;
            }
        }

        Assert.Fail($"the game over panel has no label {name}");
    }

    static bool Overflows(TMP_Text text, out string how)
    {
        how = null;
        if (string.IsNullOrEmpty(text.text) || text.overflowMode != TextOverflowModes.Overflow)
        {
            return false;
        }

        text.ForceMeshUpdate();
        Rect box = text.rectTransform.rect;
        Bounds drawn = text.textBounds;

        // Half a unit either way is rounding. A wrapping label has its width by construction; what it can
        // run out of is height.
        if (!text.enableWordWrapping && drawn.size.x > box.width + 1f)
        {
            how = $"{drawn.size.x:F0} wide in a box of {box.width:F0} at {text.fontSize:F0}pt";
            return true;
        }

        if (text.enableWordWrapping && drawn.size.y > box.height + 1f)
        {
            how = $"{drawn.size.y:F0} tall in a box of {box.height:F0} at {text.fontSize:F0}pt";
            return true;
        }

        return false;
    }

    static string PathOf(Transform node, Transform root)
    {
        string path = node.name;
        for (Transform up = node.parent; up != null && up != root; up = up.parent)
        {
            path = up.name + "/" + path;
        }

        return path;
    }
}
