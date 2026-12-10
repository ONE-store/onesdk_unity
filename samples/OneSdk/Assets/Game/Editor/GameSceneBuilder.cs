using System.IO;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
using Sample.Game.Shop;
using Sample.Game.UI;
using Sample.OneStore.Purchasing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Rebuilds the scene the game is played in: the character, the streamed level, the screens and the
    /// sound.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The scene is never edited by hand: every object and every reference between components is made
    /// here, so a rebuild gives the same scene and a change to it shows up in a diff. The libraries it
    /// reads - chunks, stages, ground materials, characters, effects - have to be built first, and it
    /// stops with an error naming the missing one if they are not.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class GameSceneBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/Game.unity";
        const string CatalogPath = "Assets/Game/Settings/ChunkCatalog.asset";
        const string CurvePath = "Assets/Game/Settings/DifficultyCurve.asset";
        const string RevivePath = "Assets/Game/Settings/ReviveSettings.asset";
        const string StageCyclePath = StageLibraryBuilder.CyclePath;
        const string GroundCyclePath = GroundMaterialLibraryBuilder.CyclePath;
        const string RosterPath = CharacterLibraryBuilder.RosterPath;

        const string InterfaceSounds = "Assets/ThirdParty/Kenney_InterfaceSounds/Audio/";

        [MenuItem("Sample/Rebuild Game Scene")]
        public static void Rebuild()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Assets are fetched after the new scene exists, because closing the previous one unloads
            // anything the editor no longer holds and a reference taken earlier would already be dead.
            RunnerTuning tuning = SceneRig.LoadOrCreateTuning();
            ChunkCatalog catalog = AssetDatabase.LoadAssetAtPath<ChunkCatalog>(CatalogPath);
            DifficultyCurve curve = AssetDatabase.LoadAssetAtPath<DifficultyCurve>(CurvePath);
            ReviveSettings reviveSettings = LoadOrCreate<ReviveSettings>(RevivePath);

            // The numbers live here rather than in the asset, so that changing them changes the game.
            // Three hundred is about a fifth of what a clean minute now pays.
            // Two and a half seconds of not being able to die, and hazards cleared for nine units. A
            // revive that hands the player back into the same situation is a revive they paid for twice.
            reviveSettings.SetAuthoredValues(new[] { 300, 600, 1200 }, 2.5f, 9f);
            EditorUtility.SetDirty(reviveSettings);
            StageCycle stages = AssetDatabase.LoadAssetAtPath<StageCycle>(StageCyclePath);
            GroundMaterialCycle groundMaterials =
                AssetDatabase.LoadAssetAtPath<GroundMaterialCycle>(GroundCyclePath);
            CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);

            if (catalog == null || curve == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Chunk Library first; the catalog or the "
                               + "difficulty curve is missing.");
                return;
            }

            if (stages == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Stage Library first; there are no places "
                               + "for the run to travel through.");
                return;
            }

            if (groundMaterials == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Ground Material Library first; the ground "
                               + "material cycle is missing and the level would have no ground art.");
                return;
            }

            if (roster == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Character Library first; there is no "
                               + "roster and the runner would have nobody to be.");
                return;
            }

            Storefront storefront = SceneRig.CreateBootstrap();
            GameObject player = SceneRig.CreatePlayer(tuning);
            GameObject cameraObject = SceneRig.CreateCamera(player.transform);
            Camera view = cameraObject.GetComponent<Camera>();
            BackgroundBuilder.Result background = BackgroundBuilder.Build(view);

            // The wallet lives on the character because that is what a coin's trigger finds when it is run
            // into; anywhere else and the pickup would have to go looking for it.
            CoinWallet wallet = player.AddComponent<CoinWallet>();
            // Pays coin packs into the wallet whenever the store reports one, shop open or not.
            CoinPurchaseHandler grants = storefront.gameObject.AddComponent<CoinPurchaseHandler>();
            SceneRig.Wire(grants, ("storefront", storefront), ("wallet", wallet));
            PlayerHazardSensor sensor = player.AddComponent<PlayerHazardSensor>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();

            GameAudio audio = CreateAudio();

            GameObject level = new GameObject("Level");
            RunDirector director = level.AddComponent<RunDirector>();
            SceneRig.Wire(director,
                ("motor", motor),
                ("tuning", tuning),
                ("curve", curve),
                ("player", player.transform));

            ChunkStreamer streamer = level.AddComponent<ChunkStreamer>();
            SceneRig.Wire(streamer,
                ("catalog", catalog),
                ("director", director),
                ("player", player.transform),
                ("groundMaterials", groundMaterials));

            GameObject stageNode = new GameObject("Stage director");
            StageDirector stageDirector = stageNode.AddComponent<StageDirector>();
            SceneRig.Wire(stageDirector, ("run", director), ("cycle", stages));

            SceneRig.Wire(streamer, ("stage", stageDirector));
            SceneRig.Wire(director, ("stage", stageDirector));
            SceneRig.Wire(motor, ("stage", stageDirector));

            WireBackground(background, stageDirector, view);

            GameObject run = new GameObject("Run");
            RunSession session = run.AddComponent<RunSession>();
            SceneRig.Wire(session,
                ("motor", motor),
                ("input", player.GetComponent<PlayerInputReader>()),
                ("sensor", sensor),
                ("director", director),
                ("streamer", streamer),
                ("body", player.GetComponent<Rigidbody2D>()),
                ("reviveSettings", reviveSettings),
                ("gameAudio", audio),
                ("wallet", wallet),
                ("cameraFollow", cameraObject.GetComponent<CameraFollow>()),
                ("visual", player.GetComponentInChildren<PlayerVisual>()),
                ("roster", roster));

            SceneRig.Wire(sensor, ("session", session), ("motor", motor));

            // Beside the wallet and for the same reason: a coin's trigger finds both by walking up from
            // the collider it hit.
            ComboTracker combo = player.AddComponent<ComboTracker>();
            SceneRig.Wire(combo, ("session", session));

            // Wired after the session exists rather than with the rest of the player, because the visual
            // only needs it to tell a character waiting on the title from one that is running.
            SceneRig.Wire(player.GetComponentInChildren<PlayerVisual>(),
                ("session", session), ("sensor", sensor));

            ReviveFlow revive = run.AddComponent<ReviveFlow>();
            SceneRig.Wire(revive,
                ("session", session),
                ("wallet", wallet),
                ("settings", reviveSettings));

            EffectDirector effects = CreateEffects();

            HitStop hitStop = run.AddComponent<HitStop>();
            RunFeedback feedback = run.AddComponent<RunFeedback>();
            SceneRig.Wire(feedback,
                ("session", session),
                ("motor", motor),
                ("wallet", wallet),
                ("effects", effects),
                ("combo", combo),
                ("cameraFollow", cameraObject.GetComponent<CameraFollow>()),
                ("hitStop", hitStop));

            RunAudioCues cues = run.AddComponent<RunAudioCues>();
            SceneRig.Wire(cues,
                ("gameAudio", audio),
                ("motor", motor),
                ("wallet", wallet),
                ("combo", combo));

            UiBuilder.Result ui = UiBuilder.Build(roster);

            // Wired back into the feedback after the fact: the screen it covers does not exist when the
            // feedback is built, and the feedback is what asks for it.
            ScreenFlash flash = ui.Canvas.AddComponent<ScreenFlash>();
            SceneRig.Wire(flash, ("sheet", ui.Flash));
            SceneRig.Wire(feedback, ("flash", flash));
            WireScreens(ui, session, director, stageDirector, wallet, combo, revive, audio, roster, storefront, grants);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Sample] Game scene rebuilt at " + ScenePath);
        }

        /// <summary>
        /// Adds the shop panel to the shop screen and wires it, card arrays included.
        /// </summary>
        /// <remarks>
        /// The shop's cards are arrays of structs with several references each, which SceneRig.Wire does
        /// not reach, so they are written through the serialized object the way the character cards are.
        /// </remarks>
        static ShopPanel WireShop(UiBuilder.Result ui, CoinWallet wallet, CharacterRoster roster, Storefront storefront,
            CoinPurchaseHandler grants, NoticePanel notice, RunSession session)
        {
            ShopPanel shop = ui.ShopRoot.AddComponent<ShopPanel>();
            SceneRig.Wire(shop,
                ("storefront", storefront),
                ("wallet", wallet),
                ("grants", grants),
                ("session", session),
                ("roster", roster),
                ("notice", notice),
                ("gainText", ui.ShopGain),
                ("balanceText", ui.ShopBalance),
                ("coinTab", ui.ShopCoinTab),
                ("characterTab", ui.ShopCharacterTab),
                ("coinContent", ui.ShopCoinContent),
                ("characterContent", ui.ShopCharacterContent),
                ("manageButton", ui.ManageButton),
                ("manageGroup", ui.ManageGroup),
                ("moreButton", ui.MoreButton),
                ("moreGroup", ui.MoreGroup),
                ("tabs", ui.ShopTabs),
                ("titleText", ui.ShopTitle),
                ("restoreButton", ui.RestoreButton),
                ("closeButton", ui.ShopCloseButton),
                ("toastText", ui.ShopToast),
                ("unavailableRoot", ui.ShopUnavailable),
                ("retryButton", ui.ShopRetryButton),
                ("checkIcon", UiBuilder.CheckIcon),
                ("starIcon", UiBuilder.StarIcon),
                ("lockIcon", UiBuilder.LockIcon),
                ("alertIcon", UiBuilder.AlertIcon));

            SerializedObject serialized = new SerializedObject(shop);

            SerializedProperty packs = serialized.FindProperty("coinCards");
            packs.arraySize = ui.CoinPackCards.Length;
            for (int i = 0; i < ui.CoinPackCards.Length; i++)
            {
                UiBuilder.CoinPackCard card = ui.CoinPackCards[i];
                Fill(packs.GetArrayElementAtIndex(i), ("Plate", card.Plate), ("Amount", card.Amount), ("Title", card.Title),
                    ("BadgeChip", card.BadgeChip), ("Badge", card.Badge), ("Buy", card.Buy), ("Price", card.Price));
            }

            SerializedProperty characters = serialized.FindProperty("characterCards");
            characters.arraySize = ui.ShopCharacterCards.Length;
            for (int i = 0; i < ui.ShopCharacterCards.Length; i++)
            {
                UiBuilder.ShopCharacterCard card = ui.ShopCharacterCards[i];
                Fill(characters.GetArrayElementAtIndex(i), ("Choose", card.Choose), ("Focus", card.Focus),
                    ("Portrait", card.Portrait), ("Name", card.Name), ("StateChip", card.StateChip),
                    ("StateIcon", card.StateIcon), ("State", card.State));
            }

            UiBuilder.ShopAllPassCard all = ui.ShopAllPass;
            SerializedProperty allPass = serialized.FindProperty("allPass");
            Fill(allPass, ("Choose", all.Choose), ("Focus", all.Focus), ("Title", all.Title), ("Blurb", all.Blurb),
                ("StateChip", all.StateChip), ("StateIcon", all.StateIcon), ("State", all.State));
            FillArray(allPass.FindPropertyRelative("Portraits"), all.Portraits);

            UiBuilder.ShopPreview view = ui.ShopPreview;
            SerializedProperty preview = serialized.FindProperty("preview");
            Fill(preview, ("Portrait", view.Portrait), ("Name", view.Name), ("StateChip", view.StateChip),
                ("StateIcon", view.StateIcon), ("State", view.State), ("Abilities", view.Abilities),
                ("PrimaryGroup", view.PrimaryGroup), ("Primary", view.Primary), ("PrimaryLabel", view.PrimaryLabel),
                ("SecondaryGroup", view.SecondaryGroup), ("Secondary", view.Secondary),
                ("SecondaryLabel", view.SecondaryLabel), ("Start", view.Start), ("StartLabel", view.StartLabel));
            FillArray(preview.FindPropertyRelative("Portraits"), view.Portraits);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return shop;
        }

        /// <summary>
        /// Fills the object fields of one serialized struct by name.
        /// </summary>
        static void Fill(SerializedProperty target, params (string Field, Object Value)[] fields)
        {
            foreach ((string field, Object value) in fields)
            {
                SerializedProperty found = target.FindPropertyRelative(field);
                if (found == null)
                {
                    Debug.LogError("[Sample] " + target.propertyPath + " has no field named " + field);
                    continue;
                }

                found.objectReferenceValue = value;
            }
        }

        static void FillArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        /// <summary>
        /// Hands the background director everything it retints.
        /// </summary>
        /// <remarks>
        /// The renderers are gathered by the background builder as it creates them, so nothing here has to
        /// go looking through the scene for them by name.
        /// </remarks>
        static void WireBackground(BackgroundBuilder.Result background, StageDirector stage, Camera view)
        {
            GameObject node = new GameObject("Background director");
            BackgroundDirector control = node.AddComponent<BackgroundDirector>();

            SceneRig.Wire(control,
                ("stage", stage),
                ("view", view),
                ("particles", background.Particles),
                ("sun", background.Sun),
                ("sunHalo", background.SunHalo),
                ("moon", background.Moon),
                ("stars", background.Stars),
                ("birds", background.Birds),
                ("props", background.Props));

            SceneRig.WireArray(control, "clouds", background.Clouds);
            SceneRig.WireArray(control, "peaks", background.Peaks);
            SceneRig.WireArray(control, "farHills", background.FarHills);
            SceneRig.WireArray(control, "nearHills", background.NearHills);
            SceneRig.WireArray(control, "ground", background.Ground);
            SceneRig.WireArray(control, "groundEdge", background.GroundEdge);
        }

        /// <summary>
        /// Adds the component behind every screen and popup, and wires each to the run and the store.
        /// </summary>
        static void WireScreens(UiBuilder.Result ui, RunSession session, RunDirector director,
            StageDirector stageDirector, CoinWallet wallet, ComboTracker combo, ReviveFlow revive,
            GameAudio gameAudio, CharacterRoster roster, Storefront storefront, CoinPurchaseHandler grants)
        {
            NoticePanel notice = ui.NoticeRoot.AddComponent<NoticePanel>();
            SceneRig.Wire(notice,
                ("messageText", ui.NoticeText),
                ("codeText", ui.NoticeCode),
                ("okButton", ui.NoticeOk),
                ("okGroup", ui.NoticeOkGroup),
                ("answerGroup", ui.NoticeAnswerGroup),
                ("noButton", ui.NoticeNo),
                ("noLabel", ui.NoticeNoLabel),
                ("yesButton", ui.NoticeYes),
                ("yesLabel", ui.NoticeYesLabel));
            SceneRig.Wire(grants, ("notice", notice));
            SubscriptionPurchaseHandler passes = storefront.gameObject.AddComponent<SubscriptionPurchaseHandler>();
            SceneRig.Wire(passes, ("storefront", storefront), ("notice", notice), ("session", session), ("roster", roster));

            WireShop(ui, wallet, roster, storefront, grants, notice, session);

            // On the canvas rather than on the HUD: the readouts have to be set up while the HUD is
            // hidden, and a component on a hidden object receives nothing.
            RunHud hud = ui.Canvas.AddComponent<RunHud>();
            SceneRig.Wire(hud,
                ("director", director),
                ("wallet", wallet),
                ("stage", stageDirector),
                ("distanceText", ui.HudDistance),
                ("stageText", ui.HudStage),
                ("speedText", ui.PauseSpeed),
                ("coinText", ui.HudCoins));

            TitleStats title = ui.TitleRoot.AddComponent<TitleStats>();
            SceneRig.Wire(title,
                ("wallet", wallet),
                ("bestText", ui.TitleBest),
                ("coinText", ui.TitleCoins));

            GameOverPanel panel = ui.Canvas.AddComponent<GameOverPanel>();
            SceneRig.Wire(panel,
                ("session", session),
                ("revive", revive),
                ("wallet", wallet),
                ("combo", combo),
                ("root", ui.GameOverRoot),
                ("distanceText", ui.GameOverDistance),
                ("bestText", ui.GameOverBest),
                ("coinText", ui.GameOverCoins),
                ("earnedText", ui.GameOverEarned),
                ("comboText", ui.GameOverCombo),
                ("noticeText", ui.GameOverNotice),
                ("reviveButton", ui.ReviveButton),
                ("reviveLabel", ui.ReviveLabel),
                ("restartButton", ui.RestartButton),
                ("titleButton", ui.GameOverTitleButton));

            ComboCounter counter = ui.Canvas.AddComponent<ComboCounter>();
            SceneRig.Wire(counter,
                ("combo", combo),
                ("group", ui.ComboGroup),
                ("fade", ui.ComboFade),
                ("countText", ui.ComboCount),
                ("multiplierText", ui.ComboMultiplier));

            ScreenController screens = ui.Canvas.AddComponent<ScreenController>();
            SceneRig.Wire(screens,
                ("session", session),
                ("storefront", storefront),
                ("titleRoot", ui.TitleRoot),
                ("hudRoot", ui.Hud),
                ("pauseRoot", ui.PauseRoot),
                ("settingsRoot", ui.SettingsRoot),
                ("creditsRoot", ui.CreditsRoot),
                ("licenseRoot", ui.LicenseRoot),
                ("tutorialRoot", ui.TutorialRoot),
                ("iapDebugRoot", ui.IapDebugRoot),
                ("shopRoot", ui.ShopRoot),
                ("notice", notice),
                ("startButton", ui.StartButton),
                ("settingsButton", ui.SettingsButton),
                ("creditsButton", ui.CreditsButton),
                ("licenseButton", ui.LicenseButton),
                ("charactersButton", ui.CharactersButton),
                ("shopButton", ui.ShopButton),
                ("titleCoinsButton", ui.TitleCoinsButton),
                ("settingsCloseButton", ui.SettingsCloseButton),
                ("creditsCloseButton", ui.CreditsCloseButton),
                ("creditsIapDebugButton", ui.CreditsIapDebugButton),
                ("licenseCloseButton", ui.LicenseCloseButton),
                ("tutorialDismissButton", ui.TutorialDismissButton),
                ("iapDebugCloseButton", ui.IapDebugClose),
                ("pauseButton", ui.PauseButton),
                ("resumeButton", ui.ResumeButton),
                ("pauseTitleButton", ui.PauseTitleButton));

            SettingsPanel settings = ui.SettingsRoot.AddComponent<SettingsPanel>();
            SceneRig.Wire(settings,
                ("gameAudio", gameAudio),
                ("volumeSlider", ui.VolumeSlider),
                ("muteToggle", ui.MuteToggle),
                ("languageButton", ui.LanguageButton),
                ("languageLabel", ui.LanguageLabel));

            VersionTap version = ui.VersionButton.gameObject.AddComponent<VersionTap>();
            SceneRig.Wire(version,
                ("versionButton", ui.VersionButton),
                ("versionLabel", ui.VersionLabel),
                ("iapDebugRoot", ui.IapDebugRoot));

            LicensePanel license = ui.LicenseRoot.AddComponent<LicensePanel>();
            SceneRig.Wire(license,
                ("gate", SceneRig.AppLicenseOf(storefront)),
                ("statusText", ui.LicenseStatus),
                ("codeText", ui.LicenseCode),
                ("noteText", ui.LicenseNote),
                ("queryButton", ui.LicenseQueryButton),
                ("strictButton", ui.LicenseStrictButton),
                ("editorRow", ui.LicenseEditorRow),
                ("scenarioButton", ui.LicenseScenarioButton),
                ("scenarioLabel", ui.LicenseScenarioLabel));

            IapDebugPanel iapDebug = ui.IapDebugRoot.AddComponent<IapDebugPanel>();
            SceneRig.Wire(iapDebug,
                ("storefront", storefront),
                ("connectionChip", ui.IapDebugConnectionChip),
                ("connectionText", ui.IapDebugConnectionText),
                ("storeCodeText", ui.IapDebugStoreCode),
                ("packageText", ui.IapDebugPackage),
                ("versionText", ui.IapDebugVersion),
                ("buildText", ui.IapDebugBuild),
                ("connectButton", ui.IapDebugConnect),
                ("signInButton", ui.IapDebugSignIn),
                ("storeInfoButton", ui.IapDebugStoreInfo),
                ("updateButton", ui.IapDebugUpdate),
                ("fetchProductsButton", ui.IapDebugFetchProducts),
                ("fetchPurchasesButton", ui.IapDebugFetchPurchases),
                ("consumeAllButton", ui.IapDebugConsumeAll),
                ("ackAllButton", ui.IapDebugAckAll),
                ("manageSubsButton", ui.IapDebugManageSubs),
                ("monthlyButton", ui.IapDebugMonthly),
                ("summaryText", ui.IapDebugSummary),
                ("tabAll", ui.IapDebugTabAll),
                ("tabInapp", ui.IapDebugTabInapp),
                ("tabSubs", ui.IapDebugTabSubs),
                ("tabOwned", ui.IapDebugTabOwned),
                ("productsContent", ui.IapDebugProducts),
                ("rowTemplate", ui.IapDebugRowTemplate),
                ("detailName", ui.IapDebugDetailName),
                ("detailChip", ui.IapDebugDetailChip),
                ("detailChipText", ui.IapDebugDetailChipText),
                ("detailId", ui.IapDebugDetailId),
                ("detailPrice", ui.IapDebugDetailPrice),
                ("detailOrder", ui.IapDebugDetailOrder),
                ("detailAck", ui.IapDebugDetailAck),
                ("detailToken", ui.IapDebugDetailToken),
                ("detailTime", ui.IapDebugDetailTime),
                ("logCountText", ui.IapDebugLogCount),
                ("logTabAll", ui.IapDebugLogTabAll),
                ("logTabIssue", ui.IapDebugLogTabIssue),
                ("copyButton", ui.IapDebugCopy),
                ("clearButton", ui.IapDebugClear),
                ("logContent", ui.IapDebugLogContent),
                ("logTemplate", ui.IapDebugLogTemplate));

            ButtonClickSound click = ui.Canvas.AddComponent<ButtonClickSound>();
            SceneRig.Wire(click, ("gameAudio", gameAudio));
        }

        static EffectDirector CreateEffects()
        {
            GameObject node = new GameObject("Effects");
            EffectDirector effects = node.AddComponent<EffectDirector>();

            SceneRig.Wire(effects,
                ("dustPrefab", LoadEffect(EffectPrefabBuilder.DustPath)),
                ("sparklePrefab", LoadEffect(EffectPrefabBuilder.SparklePath)),
                ("ringPrefab", LoadEffect(EffectPrefabBuilder.RingPath)),
                ("burstPrefab", LoadEffect(EffectPrefabBuilder.BurstPath)));

            return effects;
        }

        static Puff LoadEffect(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[Sample] Run Sample > Rebuild Effect Prefabs first; " + path + " is missing.");
                return null;
            }

            return prefab.GetComponent<Puff>();
        }

        static GameAudio CreateAudio()
        {
            GameObject node = new GameObject("Audio");
            AudioSource source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;

            // A second source for anything retuned. A one-shot follows its source's pitch while it is
            // sounding, so the coin's rising chain needs a source of its own or it bends the jump.
            GameObject pitchedNode = new GameObject("Pitched audio");
            pitchedNode.transform.SetParent(node.transform, false);
            AudioSource pitchedSource = pitchedNode.AddComponent<AudioSource>();
            pitchedSource.playOnAwake = false;

            GameAudio audio = node.AddComponent<GameAudio>();

            // These were chosen by measuring each candidate rather than by reading its file name: how long
            // it is, how bright, whether its pitch rises or falls, and how quickly it reaches full volume.
            // The first attempt picked by name and every one of them was the wrong shape - the jump peaked
            // two thirds of the way in, the landing thud arrived last, the coin was duller than the thud.
            //
            // A jump hits at once and rises. The second jump is brighter and shorter so the two are told
            // apart. The landing is low and immediate. Game over is long and clearly falling.
            //
            // The coin is the one that has to sound like a coin, and what makes it read that way is the
            // pitch climbing rather than the brightness: this clip sweeps upward more than anything else
            // in the pack, hits at once, and is short enough that three collected in a row do not smear.
            // The brightest clip available rings for seven tenths of a second, which does smear.
            //
            // The clip is only half of it. Coins taken in a row are played a step higher each time, which
            // is what the coin sounds people have in mind actually do - the rising run of notes as a line
            // of coins goes past is the sound. See RunAudioCues.PlayCoin.
            SceneRig.Wire(audio,
                ("source", source),
                ("pitchedSource", pitchedSource),
                ("jump", Clip(InterfaceSounds + "maximize_007.ogg")),
                ("airJump", Clip(InterfaceSounds + "toggle_004.ogg")),
                ("coin", Clip(InterfaceSounds + "confirmation_003.ogg")),
                ("land", Clip(InterfaceSounds + "drop_003.ogg")),
                ("gameOver", Clip(InterfaceSounds + "error_003.ogg")),
                ("buttonPress", Clip(InterfaceSounds + "click_004.ogg")));

            return audio;
        }

        static AudioClip Clip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning("[Sample] Missing audio clip: " + path);
            }

            return clip;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            // Only created when missing, so the asset keeps its identity, and every reference to it, across
            // scene rebuilds.
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
