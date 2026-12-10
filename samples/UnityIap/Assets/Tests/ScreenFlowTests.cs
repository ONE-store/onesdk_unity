using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TMPro;
using UnityEngine.UI;

public class ScreenFlowTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    RunSession session;

    [SetUp]
    public void ClearSavedProgress()
    {
        PlayerPrefs.DeleteKey("sample.coins");
        PlayerPrefs.DeleteKey("sample.bestDistance");
        PlayerPrefs.DeleteKey("sample.tutorialSeen");
        PlayerPrefs.DeleteKey("sample.effectVolume");
        PlayerPrefs.DeleteKey("sample.muted");
        PlayerPrefs.DeleteKey("sample.language");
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

        session = Object.FindFirstObjectByType<RunSession>();
        Assert.IsNotNull(session, "no RunSession in the scene");
    }

    static GameObject Screen(string name)
    {
        foreach (Transform node in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (node.name == name && node.parent != null && node.parent.name == "UI")
            {
                return node.gameObject;
            }
        }

        return null;
    }

    static Button ButtonUnder(GameObject root, string name)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.name == name)
            {
                return button;
            }
        }

        return null;
    }

    [UnityTest]
    public IEnumerator TheGameOpensOnTheTitleWithTheCharacterInPlace()
    {
        yield return LoadScene();

        Assert.AreEqual(RunSession.State.Title, session.Current);
        Assert.IsTrue(Screen("Title").activeSelf, "the title is not up");
        Assert.IsFalse(Screen("HUD").activeSelf, "the running readouts are up on the title");

        Transform player = GameObject.Find("Player").transform;
        float startX = player.position.x;
        yield return new WaitForSeconds(0.5f);

        Assert.That(player.position.x, Is.EqualTo(startX).Within(0.01f),
            "the character runs off while the title is up");
    }

    [UnityTest]
    public IEnumerator StartingARunSwapsTheTitleForTheReadouts()
    {
        yield return LoadScene();

        ButtonUnder(Screen("Title"), "Start").onClick.Invoke();
        yield return null;

        Assert.AreEqual(RunSession.State.Running, session.Current);
        Assert.IsFalse(Screen("Title").activeSelf, "the title stayed up");
        Assert.IsTrue(Screen("HUD").activeSelf, "the readouts did not come up");
    }

    [UnityTest]
    public IEnumerator TheTutorialIsShownOnceAndStopsTime()
    {
        yield return LoadScene();

        session.StartRun();
        yield return null;

        GameObject tutorial = Screen("Tutorial");
        Assert.IsTrue(tutorial.activeSelf, "the first run did not explain itself");
        Assert.AreEqual(0f, Time.timeScale, "the tutorial let the run carry on behind it");
        Assert.IsFalse(Screen("Pause").activeSelf, "the pause screen came up behind the tutorial");

        ButtonUnder(tutorial, "Dim").onClick.Invoke();
        yield return null;

        Assert.IsFalse(tutorial.activeSelf, "the tutorial did not go away");
        Assert.AreEqual(1f, Time.timeScale, "time did not resume");
        Assert.IsTrue(GameSave.TutorialSeen, "the tutorial was not remembered");

        session.GoToTitle();
        session.StartRun();
        yield return null;

        Assert.IsFalse(tutorial.activeSelf, "the tutorial came back on a later run");
    }

    [UnityTest]
    public IEnumerator PausingStopsTimeAndResumingStartsIt()
    {
        yield return LoadScene();

        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return null;

        ButtonUnder(Screen("HUD"), "Pause").onClick.Invoke();
        yield return null;

        Assert.IsTrue(session.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(Screen("Pause").activeSelf, "the pause screen did not come up");

        ButtonUnder(Screen("Pause"), "Resume").onClick.Invoke();
        yield return null;

        Assert.IsFalse(session.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(Screen("Pause").activeSelf, "the pause screen stayed up");
    }

    [UnityTest]
    public IEnumerator LeavingToTheTitleEndsTheRunAndUnpauses()
    {
        yield return LoadScene();

        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return new WaitForSeconds(0.6f);

        session.SetPaused(true);
        yield return null;

        ButtonUnder(Screen("Pause"), "To title").onClick.Invoke();
        yield return null;

        Assert.AreEqual(RunSession.State.Title, session.Current);
        Assert.IsFalse(session.IsPaused, "the game was left paused on the title");
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsTrue(Screen("Title").activeSelf);
        Assert.IsFalse(Screen("HUD").activeSelf);
    }

    [UnityTest]
    public IEnumerator LosingTheAppMidRunPausesItAndSavesProgress()
    {
        yield return LoadScene();

        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return new WaitForSeconds(0.6f);

        CoinWallet wallet = Object.FindFirstObjectByType<CoinWallet>();
        wallet.Earn(42, "test");

        // Unity delivers OnApplicationPause as a message, which nothing but the player loop sends. The
        // handler is called directly here so the behaviour is covered rather than assumed; going through
        // reflection keeps it private, since making it public only for a test would invite it being called
        // from somewhere it should not be.
        MethodInfo handler = typeof(RunSession).GetMethod("OnApplicationPause",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(handler, "RunSession no longer handles OnApplicationPause");

        handler.Invoke(session, new object[] { true });
        yield return null;

        Assert.IsTrue(session.IsPaused, "losing the app did not pause the run");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(Screen("Pause").activeSelf, "the pause screen did not come up");
        Assert.AreEqual(42, PlayerPrefs.GetInt("sample.coins", -1), "the coins were not written to disk");

        // Coming back does not resume on its own: the player decides when the run continues.
        handler.Invoke(session, new object[] { false });
        yield return null;

        Assert.IsTrue(session.IsPaused, "the run resumed by itself when the app came back");

        ButtonUnder(Screen("Pause"), "Resume").onClick.Invoke();
        yield return null;

        Assert.IsFalse(session.IsPaused);
        Assert.AreEqual(RunSession.State.Running, session.Current, "the run did not survive the interruption");
    }

    [Test]
    public void EveryLineOfTextExistsInEnglishAndKorean()
    {
        // English is the shipping language and has to answer every key. Korean is checked against the same
        // list, because a key added later is easy to translate and easy to forget.
        foreach (TextKey key in System.Enum.GetValues(typeof(TextKey)))
        {
            Assert.IsTrue(GameText.Has(key, UnityEngine.SystemLanguage.English),
                key + " has no English text, and English is what every other language falls back to");
            Assert.IsTrue(GameText.Has(key, UnityEngine.SystemLanguage.Korean),
                key + " has no Korean text");

            GameText.Use(UnityEngine.SystemLanguage.English);
            Assert.IsFalse(string.IsNullOrWhiteSpace(GameText.Get(key)), key + " is blank in English");

            GameText.Use(UnityEngine.SystemLanguage.Korean);
            Assert.IsFalse(string.IsNullOrWhiteSpace(GameText.Get(key)), key + " is blank in Korean");
        }

        GameText.Use(UnityEngine.SystemLanguage.English);
    }

    [Test]
    public void AnUnknownLanguageFallsBackToEnglish()
    {
        GameText.Use(UnityEngine.SystemLanguage.Hungarian);
        Assert.AreEqual("Play", GameText.Get(TextKey.TitleStart));

        GameText.Use(UnityEngine.SystemLanguage.English);
    }

    [UnityTest]
    public IEnumerator RestartingPutsTheCharacterBackOnSolidGround()
    {
        yield return LoadScene();

        GameSave.TutorialSeen = true;
        session.StartRun();

        // The run is allowed to get well away from the start, so that a reset which rebuilds the level in
        // the wrong place leaves the character standing in mid-air rather than on the opening chunk.
        yield return new WaitForSeconds(1.5f);

        Transform player = GameObject.Find("Player").transform;
        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        RunDirector director = Object.FindFirstObjectByType<RunDirector>();
        Assert.Greater(player.position.x, 5f, "the run did not get under way");

        session.ReportDeath();
        yield return null;
        session.Restart();

        // A few physics steps, which is all it takes to fall onto ground that is actually there.
        for (int i = 0; i < 10; i++)
        {
            yield return new WaitForFixedUpdate();
        }

        Debug.Log($"[Test] after restart: x {player.position.x:F2}, y {player.position.y:F2}, " +
                  $"grounded {motor.IsGrounded}, distance {director.DistanceMetres:F1} m");

        Assert.Less(Mathf.Abs(player.position.x), 2f, "the character did not return to the start");
        Assert.IsTrue(motor.IsGrounded, "the character is not standing on anything after a restart");
        Assert.Less(director.DistanceMetres, 2f, "the distance did not start over");
    }

    [UnityTest]
    public IEnumerator SoundSettingsAreKept()
    {
        yield return LoadScene();

        GameObject settings = Screen("Settings");
        settings.SetActive(true);
        yield return null;

        Slider volume = settings.GetComponentInChildren<Slider>(true);
        Toggle mute = settings.GetComponentInChildren<Toggle>(true);
        Assert.IsNotNull(volume, "the settings screen has no volume slider");
        Assert.IsNotNull(mute, "the settings screen has no mute switch");

        volume.value = 0.3f;
        mute.isOn = true;
        yield return null;

        Assert.That(GameSave.EffectVolume, Is.EqualTo(0.3f).Within(0.001f), "the volume was not saved");
        Assert.IsTrue(GameSave.Muted, "the mute switch was not saved");

        GameAudio audio = Object.FindFirstObjectByType<GameAudio>();
        Assert.That(audio.Volume, Is.EqualTo(0.3f).Within(0.001f));
        Assert.IsTrue(audio.Muted);
    }

    [UnityTest]
    public IEnumerator TheLanguageSettingCyclesAndIsKept()
    {
        yield return LoadScene();

        GameObject settings = Screen("Settings");
        settings.SetActive(true);
        yield return null;

        Button language = null;
        foreach (Button button in settings.GetComponentsInChildren<Button>(true))
        {
            if (button.name == "Language")
            {
                language = button;
            }
        }

        Assert.IsNotNull(language, "the settings screen has no language button");
        TMP_Text label = language.GetComponentInChildren<TMP_Text>(true);

        // One press per step of the cycle: device, Korean, English, and back to the device.
        language.onClick.Invoke();
        Assert.AreEqual(SystemLanguage.Korean, GameSave.Language, "Korean was not saved");
        Assert.AreEqual(SystemLanguage.Korean, GameText.Language);
        Assert.AreEqual("한국어", label.text);
        Assert.AreEqual("설정", GameText.Get(TextKey.SettingsTitle));

        language.onClick.Invoke();
        Assert.AreEqual(SystemLanguage.English, GameSave.Language, "English was not saved");
        Assert.AreEqual("English", label.text);

        language.onClick.Invoke();
        Assert.AreEqual(SystemLanguage.Unknown, GameSave.Language, "following the device was not saved");
        Assert.AreEqual(GameText.Get(TextKey.LanguageSystem), label.text);

        GameText.Use(SystemLanguage.English);
    }

    [UnityTest]
    public IEnumerator TheCreditsMatchTheLicenceFile()
    {
        yield return LoadScene();

        // The pack names are read out of LICENSES.md rather than written here, so the two lists cannot
        // drift apart: adding a pack to the file without crediting it fails, and so does crediting one
        // the file lists as unused. Both languages are checked, since a translation is where a pack
        // quietly goes missing.
        ReadLicenceFile(out List<string> used, out List<string> unused);

        Assert.IsNotEmpty(used, "no packs were read out of LICENSES.md; has the file moved?");

        foreach (UnityEngine.SystemLanguage language in
                 new[] { UnityEngine.SystemLanguage.English, UnityEngine.SystemLanguage.Korean })
        {
            GameText.Use(language);
            string credits = GameText.Get(TextKey.Credits);

            foreach (string pack in used)
            {
                Assert.IsTrue(credits.Contains(pack), $"{pack} is missing from the {language} credits");
            }

            // A pack that is downloaded but never referenced must not be credited as if it were used.
            foreach (string pack in unused)
            {
                Assert.IsFalse(credits.Contains(pack),
                    $"{pack} is credited in {language} but LICENSES.md lists it as unused");
            }
        }

        GameText.Use(UnityEngine.SystemLanguage.English);
    }

    /// <summary>
    /// Every Korean syllable the game shows has to be drawn by the Korean display face itself.
    /// </summary>
    /// <remarks>
    /// The display face covers about twenty seven hundred syllables, not the whole range, and Noto Sans
    /// KR stands behind it for the rest. That fallback is there so nothing is ever missing - but a
    /// sentence that borrows one syllable from Noto renders that one letter in a completely different
    /// typeface, which is worse than either face on its own. So the strings have to stay inside what the
    /// display face draws, and this is what says so when a new word steps outside it.
    /// </remarks>
    [Test]
    public void TheKoreanDisplayFontDrawsEveryWordTheGameShows()
    {
#if UNITY_EDITOR
        const string koreanFontPath = "Assets/Game/Settings/Fonts/BlackHanSans SDF.asset";

        TMP_FontAsset korean = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(koreanFontPath);
        Assert.IsNotNull(korean, $"{koreanFontPath} is missing; run Sample > Rebuild Font Assets");

        GameText.Use(UnityEngine.SystemLanguage.Korean);

        System.Text.StringBuilder everything = new System.Text.StringBuilder();
        foreach (TextKey key in System.Enum.GetValues(typeof(TextKey)))
        {
            everything.Append(GameText.Get(key));
        }

        GameText.Use(UnityEngine.SystemLanguage.English);

        // tryAddCharacter, because the face is a dynamic font asset: its character table is empty until
        // something asks for a glyph, so the plain call reports every letter in the game as missing.
        // With it, the question becomes the one worth asking - can this face render this letter at all.
        korean.HasCharacters(everything.ToString(), out uint[] missing, false, true);

        // Latin letters, digits and punctuation are drawn by the Latin face, which is the primary one, so
        // the display face not having them is expected and not what this is looking for.
        List<char> missingKorean = new List<char>();
        if (missing != null)
        {
            foreach (uint character in missing)
            {
                if (character >= 0xAC00 && character <= 0xD7A3)
                {
                    missingKorean.Add((char)character);
                }
            }
        }

        Assert.IsEmpty(missingKorean,
            "these Korean syllables would fall back to Noto Sans KR and render in a different typeface "
            + "mid-sentence: " + new string(missingKorean.ToArray()));
#else
        Assert.Ignore("the font asset is read through the asset database");
#endif
    }

    /// <summary>
    /// Pulls the pack names out of the two tables in LICENSES.md: the first column of every row under
    /// the "in use" heading, and the same under the "present but unused" one.
    /// </summary>
    static void ReadLicenceFile(out List<string> used, out List<string> unused)
    {
        const string path = "Assets/ThirdParty/LICENSES.md";
        const string usedHeading = "## 사용 중";
        const string unusedHeading = "## 들어 있지만 쓰지 않는 것";

        used = new List<string>();
        unused = new List<string>();

        Assert.IsTrue(File.Exists(path), $"{path} is missing");

        List<string> target = null;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();

            if (line.StartsWith("## "))
            {
                target = line == usedHeading ? used : line == unusedHeading ? unused : null;
                continue;
            }

            // A table row, but not its header or the dashes under it.
            if (target == null || !line.StartsWith("|") || line.Contains("---") || line.Contains("팩 이름"))
            {
                continue;
            }

            string name = line.Split('|')[1].Trim();
            if (name.Length > 0)
            {
                target.Add(name);
            }
        }
    }
}
