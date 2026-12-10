using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Builds every screen: the running readouts, the title, pause, settings, credits, the licence check,
    /// the shop, the store notice, the IAP debug panel, the one-off tutorial and the game over screen.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The layout is authored in code for the same reason the scenes are: it stays reviewable, and it can
    /// be rebuilt identically after a change. Sizes are given against a 1920 by 1080 reference, which the
    /// canvas scaler maps onto whatever the device actually has.
    /// </para>
    /// <para>
    /// The game is landscape, and that turns the scaler's squeeze on its side. What used to be scarce was
    /// width; what is scarce now is height, and every panel here is measured against the least height a
    /// phone can hand back rather than against the 1080 the reference promises.
    /// </para>
    /// <para>
    /// The game lives in a single scene, so a screen is a panel rather than a scene of its own. That keeps
    /// the scene list out of the build settings and lets a restart reset the run in place, which is what
    /// keeps the coins and the record without saving anything across a load.
    /// </para>
    /// <para>
    /// Three decisions are worth stating, because the first version of this file got all three wrong.
    /// </para>
    /// <para>
    /// A button is two objects: a dark plate, and the face sitting eight pixels above it. Pressing drops
    /// the face onto the plate. A shadow drawn into the face sprite makes it taller than its face, and a
    /// nine-sliced border then stretches the shadow along with it; a separate plate of the same shape as
    /// the face keeps one measured border for both.
    /// </para>
    /// <para>
    /// A panel is never tinted towards white. The art is a button with a lighter top edge, and multiplying
    /// that by near-white pushes the edge to pure white and the panel grows a halo. Panels are left at the
    /// sprite's own colour and anything that needs a tint is tinted darker.
    /// </para>
    /// <para>
    /// The readouts carry no plate. A plate has to be as wide as the longest string it will ever hold, so
    /// at the value it shows most of the time it is a rectangle of empty sky, and a half transparent one
    /// over a sky that is bright in one place and dark in another reads as a smudge in both. The font's
    /// outlined material does the one job the plate was there for.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    internal static class UiBuilder
    {
        const string UiRoot = "Assets/ThirdParty/Kenney_UIPack/PNG/";
        const string PlateSprite = UiRoot + "Grey/Default/button_rectangle_flat.png";

        // The wood kit: every popup is a board hung on two ropes with a sign for its title, its contents on
        // parchment, and its buttons painted planks, so the screens look like the signposts and planks of the
        // level. Drawn for this game in Art/Ui/Source~/export.html and imported by WoodUiPostprocessor, which
        // owns the slice borders.
        // Everything in this file asks for a role below, never for a file, so the kit can be redrawn without
        // touching a layout.
        const string WoodRoot = WoodUiPostprocessor.Folder;
        const string BoardSprite = WoodRoot + "wood_board.png";
        const string PlankSprite = WoodRoot + "wood_plank.png";
        const string GrainSprite = WoodRoot + "wood_grain.png";
        const string PanelSprite = WoodRoot + "parchment.png";
        const string PrimarySprite = WoodRoot + "button_green.png";
        const string AccentSprite = WoodRoot + "button_gold.png";
        const string SecondarySprite = WoodRoot + "button_paper.png";
        const string ButtonPlateSprite = WoodRoot + "button_plate.png";
        const string ArrowSprite = WoodRoot + "arrow_sign.png";
        const string ArrowPlateSprite = WoodRoot + "arrow_plate.png";
        const string ChipSprite = WoodRoot + "chip.png";
        const string CloseSprite = WoodRoot + "close.png";
        const string MedallionSprite = WoodRoot + "medallion.png";
        const string KnobSprite = WoodRoot + "knob.png";
        const string CheckBoxSprite = WoodRoot + "check_box.png";
        const string CardFocusSprite = WoodRoot + "card_focus.png";
        const string DashSprite = WoodRoot + "dash.png";
        const string RopeSprite = WoodRoot + "rope.png";
        const string HeaderSprite = PlankSprite;

        /// <summary>
        /// The arrow sign's height in reference units when drawn at its own size (256 px at 200 ppu x 100).
        /// </summary>
        const float ArrowNativeHeight = 128f;

        // The pack ships every sprite at two sizes, and which one to take depends on how the image is
        // drawn rather than on how big it is on screen.
        //
        // A nine-sliced image takes its border from the sprite's own pixels, so a plate stretched across
        // half the screen still draws its corners at their authored size and gains nothing from a larger
        // source. Those stay on Default, where the eight pixel border in the meta is the right border.
        //
        // The ones below are drawn whole, and those were being enlarged: a round button is 112 across
        // from a 64 pixel circle, and the canvas then scales the whole screen up again on a 2340 wide
        // phone, so the edge arrived at better than twice its authored size. At Double the same circle is
        // 128 and the enlargement is gone.
        const string RoundSprite = UiRoot + "Grey/Double/button_round_flat.png";
        const string CheckMarkSprite = UiRoot + "Grey/Double/icon_checkmark.png";
        // Our own: a sixteen point burst for the bonus badge, generated white and tinted here.
        const string BadgeBurstSprite = "Assets/Game/Art/Ui/badge_burst.png";
        const string StarSprite = UiRoot + "Yellow/Double/star.png";
        const string CoinIconSprite = "Assets/ThirdParty/Kenney_JumperPack/PNG/HUD/coin_gold.png";
        // The title's five buttons are coloured and carry drawn pictures, not glyphs, so they sit with the
        // game's art rather than apart from it. The pack has no shop, gear or document picture in that
        // style; those three are our own, drawn to the coin's outline and fill (sources in Source~).
        const string TitleIconRoot = "Assets/Game/Art/Ui/";
        const string LicenseIconSprite = TitleIconRoot + "icon_license.png";
        const string ShopIconSprite = TitleIconRoot + "icon_shop.png";
        const string SettingsIconSprite = TitleIconRoot + "icon_settings.png";
        const string CharactersIconSprite = "Assets/ThirdParty/Kenney_JumperPack/PNG/HUD/lifes.png";
        const string CreditsIconSprite = StarSprite;
        const string IconRoot = "Assets/ThirdParty/Kenney_GameIcons/PNG/White/2x/";
        const string CheckIconSprite = IconRoot + "checkmark.png";
        const string StarIconSprite = IconRoot + "star.png";
        const string LockIconSprite = IconRoot + "locked.png";
        const string AlertIconSprite = IconRoot + "exclamation.png";

        /// <summary>
        /// The state chip glyphs, for the panels that pick one at runtime.
        /// </summary>
        internal static Sprite CheckIcon => AssetDatabase.LoadAssetAtPath<Sprite>(CheckIconSprite);
        internal static Sprite StarIcon => AssetDatabase.LoadAssetAtPath<Sprite>(StarIconSprite);
        internal static Sprite LockIcon => AssetDatabase.LoadAssetAtPath<Sprite>(LockIconSprite);
        internal static Sprite AlertIcon => AssetDatabase.LoadAssetAtPath<Sprite>(AlertIconSprite);

        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // The wood kit's ink: the outline of every sprite in Wood/, and the colour of words written on parchment.
        static readonly Color InkColor = new Color(0.29f, 0.17f, 0.08f);
        static readonly Color PaperColor = new Color(0.99f, 0.99f, 0.97f);
        static readonly Color MutedColor = new Color(0.48f, 0.35f, 0.23f);
        /// <summary>
        /// Letters painted on a wooden sign.
        /// </summary>
        static readonly Color CreamColor = new Color(1f, 0.95f, 0.84f);
        static readonly Color NoticeColor = new Color(0.78f, 0.27f, 0.24f);
        static readonly Color DimColor = new Color(0f, 0f, 0f, 0.66f);
        static readonly Color ShadowColor = new Color(0.16f, 0.09f, 0.04f, 0.85f);
        static readonly Color ChipColor = new Color(0.09f, 0.11f, 0.16f, 0.5f);
        static readonly Color GoldColor = new Color(1f, 0.84f, 0.35f);

        /// <summary>
        /// The unfilled part of a slider: darker than the panel so the groove reads as a groove.
        /// </summary>
        static readonly Color TrackColor = new Color(0.85f, 0.75f, 0.56f);

        /// <summary>
        /// The fill of a slider, the green of the kit's primary buttons.
        /// </summary>
        static readonly Color FillColor = new Color(0.37f, 0.75f, 0.27f);

        /// <summary>
        /// The outline for words on wood and on the green and gold buttons (<see cref="FontAssetBuilder.LoadWoodOutlinedMaterial"/>).
        /// Loaded once per build, because every button asks for it.
        /// </summary>
        static Material woodLabel;

        /// <summary>
        /// How far a face sits above its plate, and therefore how far a press drops it.
        /// </summary>
        const float ButtonLift = 8f;

        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);
        static readonly Vector2 LeftEdge = new Vector2(0f, 0.5f);
        static readonly Vector2 RightEdge = new Vector2(1f, 0.5f);

        /// <summary>
        /// How much height the layout is allowed to assume, in reference units, on the shortest screen
        /// the game is expected to run on.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is not 1080. The scaler matches width and height equally, so on a screen wider than the
        /// 1920 by 1080 reference the scale factor is pulled up by the width and the canvas ends up
        /// *shorter* than the reference in logical units: 978 on a 2340 by 1080 phone, 966 on a 20 by 9
        /// one, about 943 on a 21 by 9. Anything anchored to the middle and anything anchored to an edge
        /// are measured in the same shrinking space, so a panel that fits 1080 on paper is clipped top and
        /// bottom on a real handset.
        /// </para>
        /// <para>
        /// In portrait this same effect took away width, and it is what once put the title's readouts hard
        /// against the screen edges. Turning the game over turns the squeeze over with it: no panel here
        /// is taller than this number.
        /// </para>
        /// </remarks>
        const float ShortestHeight = 940f;

        /// <summary>
        /// How much width the layout is allowed to assume, in reference units.
        /// </summary>
        /// <remarks>
        /// The narrowest case is the opposite of the shortest one: a 4 by 3 tablet scales down rather than
        /// up and hands back 1662 logical units across. Everything measured from the middle of the screen
        /// fits inside this; anything wider is anchored to an edge instead, where the extra width of a
        /// phone only ever pushes it further out.
        /// </remarks>
        const float NarrowestWidth = 1662f;

        /// <summary>
        /// Gap between the safe area and anything placed against it.
        /// </summary>
        /// <remarks>
        /// Safe area keeps content out of a notch. It does not keep content off the glass edge on a device
        /// that has no notch to report, and in landscape the edge is where the hands are.
        /// </remarks>
        const float EdgeMargin = 48f;

        /// <summary>
        /// How tall a popup's title plate is.
        /// </summary>
        const float HeaderHeight = 124f;

        /// <summary>
        /// The smallest a button's label may shrink to before its button has to be widened instead; anything
        /// smaller was too small to read on a phone.
        /// </summary>
        const float MinimumButtonLabel = 24f;

        /// <summary>
        /// How thick the ropes the title's name hangs from are drawn.
        /// </summary>
        const float RopeWidth = 12f;

        /// <summary>
        /// How wide a popup's title sign is, at most. Wide enough for "Game Over" and "Characters" at full size.
        /// </summary>
        const float SignWidth = 460f;

        /// <summary>
        /// How far the parchment sits in from the board's sides and bottom.
        /// </summary>
        const float ParchmentInset = 40f;

        /// <summary>
        /// How far the parchment sits down from the board's top, below the title sign.
        /// </summary>
        const float ParchmentTop = 96f;

        /// <summary>
        /// Passed as a parchment bottom for a board that lays out its own parchment (the shop).
        /// </summary>
        const float NoParchment = -1f;

        /// <summary>
        /// How far the grain stops short of the board's edge: past the corner's curve and the nails.
        /// </summary>
        const float BoardGrainInset = 34f;

        /// <summary>
        /// How far a popup's title plate stands above the panel's top edge.
        /// </summary>
        /// <remarks>
        /// The most it stands above. A panel is centred, so the overhang counts twice against the shortest
        /// screen; the tallest panels get less (the IAP debug panel, 880, gets 30).
        /// </remarks>
        const float HeaderOverhang = 44f;

        /// <summary>
        /// How far the close disc stands above the board's top edge.
        /// </summary>
        const float CloseOverhang = 14f;


        /// <summary>
        /// How wide the centred distance readout is allowed to be.
        /// </summary>
        /// <remarks>
        /// It is centred, so half of this has to clear the coin block on the narrowest screen there is.
        /// 1662 across leaves 831 either side of the middle, the coin block starts 540 in from the right,
        /// and 260 of half width leaves 31 between them. Wider screens only ever add to that gap.
        /// </remarks>
        const float DistanceWidth = 520f;

        /// <summary>
        /// Where the coin block's left edge sits, measured in from the right of the safe area.
        /// </summary>
        /// <remarks>
        /// The edge margin, then the pause button, then a gap, then the block itself: an icon, a gap, and room
        /// for the digits. The room is measured for the largest balance there can be (int.MaxValue, thirteen
        /// characters) at the size the label may shrink to; 540 in from the right still leaves 31 between the
        /// block and the centred distance on the narrowest screen (see <see cref="DistanceWidth"/>).
        /// </remarks>
        const float CoinBlockLeft = -(EdgeMargin + 112f + 24f + 356f);

        /// <summary>
        /// How far down the left edge the combo counter starts.
        /// </summary>
        /// <remarks>
        /// Clear of the distance readout above it, and well above the character, which the camera puts a
        /// fifth of the way up. On the shortest canvas this leaves the counter between the two with room
        /// either side.
        /// </remarks>
        const float ComboTop = 220f;

        /// <summary>
        /// Everything the scene builder has to wire up after the canvas exists.
        /// </summary>
        internal struct Result
        {
            /// <summary>
            /// The canvas itself. Components that hide a screen live here rather than on the screen they
            /// hide, because a component that deactivates its own object stops receiving events.
            /// </summary>
            public GameObject Canvas;
            public Image Flash;

            public GameObject Hud;
            public TMP_Text HudDistance;
            public TMP_Text HudStage;
            public TMP_Text HudCoins;
            public RectTransform ComboGroup;
            public CanvasGroup ComboFade;
            public TMP_Text ComboCount;
            public TMP_Text ComboMultiplier;
            public Button PauseButton;

            public GameObject TitleRoot;
            public TMP_Text TitleBest;
            public TMP_Text TitleCoins;
            public Button StartButton;
            public Button ShopButton;
            public GameObject ShopBadge;
            public Button CharactersButton;
            public Button SettingsButton;
            public Button CreditsButton;
            public Button LicenseButton;
            public Button TitleCoinsButton;

            public GameObject ShopRoot;
            public TMP_Text ShopBalance;
            public TMP_Text ShopGain;
            public Button ShopCoinTab;
            public Button ShopCharacterTab;
            public GameObject ShopCoinContent;
            public GameObject ShopCharacterContent;
            public CoinPackCard[] CoinPackCards;
            public ShopCharacterCard[] ShopCharacterCards;
            public ShopAllPassCard ShopAllPass;
            public ShopPreview ShopPreview;
            public GameObject ShopTabs;
            public TMP_Text ShopTitle;
            public GameObject ManageGroup;
            public Button ManageButton;
            public GameObject MoreGroup;
            public Button MoreButton;
            public Button RestoreButton;
            public TMP_Text ShopToast;
            public GameObject ShopUnavailable;
            public Button ShopRetryButton;
            public Button ShopCloseButton;

            public GameObject NoticeRoot;
            public TMP_Text NoticeText;
            public TMP_Text NoticeCode;
            public GameObject NoticeOkGroup;
            public Button NoticeOk;
            public GameObject NoticeAnswerGroup;
            public Button NoticeNo;
            public TMP_Text NoticeNoLabel;
            public Button NoticeYes;
            public TMP_Text NoticeYesLabel;

            public GameObject PauseRoot;
            public TMP_Text PauseSpeed;
            public Button ResumeButton;
            public Button PauseTitleButton;

            public GameObject SettingsRoot;
            public Slider VolumeSlider;
            public Toggle MuteToggle;
            public Button LanguageButton;
            public TMP_Text LanguageLabel;
            public Button SettingsCloseButton;
            public Button VersionButton;
            public TMP_Text VersionLabel;

            public GameObject IapDebugRoot;
            public Button IapDebugClose;
            public Image IapDebugConnectionChip;
            public TMP_Text IapDebugConnectionText;
            public TMP_Text IapDebugStoreCode;
            public TMP_Text IapDebugPackage;
            public TMP_Text IapDebugVersion;
            public TMP_Text IapDebugBuild;
            public Button IapDebugConnect;
            public Button IapDebugSignIn;
            public Button IapDebugStoreInfo;
            public Button IapDebugUpdate;
            public Button IapDebugFetchProducts;
            public Button IapDebugFetchPurchases;
            public Button IapDebugConsumeAll;
            public Button IapDebugAckAll;
            public Button IapDebugManageSubs;
            public Button IapDebugMonthly;
            public TMP_Text IapDebugSummary;
            public Button IapDebugTabAll;
            public Button IapDebugTabInapp;
            public Button IapDebugTabSubs;
            public Button IapDebugTabOwned;
            public RectTransform IapDebugProducts;
            public Button IapDebugRowTemplate;
            public TMP_Text IapDebugDetailName;
            public Image IapDebugDetailChip;
            public TMP_Text IapDebugDetailChipText;
            public TMP_Text IapDebugDetailId;
            public TMP_Text IapDebugDetailPrice;
            public TMP_Text IapDebugDetailOrder;
            public TMP_Text IapDebugDetailAck;
            public TMP_Text IapDebugDetailToken;
            public TMP_Text IapDebugDetailTime;
            public TMP_Text IapDebugLogCount;
            public Button IapDebugLogTabAll;
            public Button IapDebugLogTabIssue;
            public Button IapDebugCopy;
            public Button IapDebugClear;
            public RectTransform IapDebugLogContent;
            public GameObject IapDebugLogTemplate;

            public GameObject CreditsRoot;
            public Button CreditsCloseButton;
            public Button CreditsIapDebugButton;

            public GameObject LicenseRoot;
            public TMP_Text LicenseStatus;
            public TMP_Text LicenseCode;
            public TMP_Text LicenseNote;
            public Button LicenseQueryButton;
            public Button LicenseStrictButton;
            public Button LicenseCloseButton;
            public GameObject LicenseEditorRow;
            public Button LicenseScenarioButton;
            public TMP_Text LicenseScenarioLabel;

            public GameObject TutorialRoot;
            public Button TutorialDismissButton;

            public GameObject GameOverRoot;
            public TMP_Text GameOverDistance;
            public TMP_Text GameOverBest;
            public TMP_Text GameOverCoins;
            public TMP_Text GameOverEarned;
            public TMP_Text GameOverCombo;
            public TMP_Text GameOverNotice;
            public Button ReviveButton;
            public TMP_Text ReviveLabel;
            public Button RestartButton;
            public Button GameOverTitleButton;
        }

        /// <summary>
        /// One coin pack's card on the shop's coin tab, for the panel to fill in from the store.
        /// </summary>
        internal struct CoinPackCard
        {
            public Image Plate;
            public TMP_Text Amount;
            public TMP_Text Title;
            public GameObject BadgeChip;
            public TMP_Text Badge;
            public Button Buy;
            public TMP_Text Price;
        }

        /// <summary>
        /// One character's card in the shop's character grid, for the panel to fill in.
        /// </summary>
        internal struct ShopCharacterCard
        {
            public Button Choose;
            public GameObject Focus;
            public Image Portrait;
            public TMP_Text Name;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
        }

        /// <summary>
        /// The card for the pass that unlocks every character, last in the character grid.
        /// </summary>
        internal struct ShopAllPassCard
        {
            public Button Choose;
            public GameObject Focus;
            public Image[] Portraits;
            public TMP_Text Title;
            public TMP_Text Blurb;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
        }

        /// <summary>
        /// The shop's big character card, and every button there is for the one it shows.
        /// </summary>
        internal struct ShopPreview
        {
            public Image Portrait;
            public Image[] Portraits;
            public TMP_Text Name;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
            public TMP_Text Abilities;
            public GameObject PrimaryGroup;
            public Button Primary;
            public TMP_Text PrimaryLabel;
            public GameObject SecondaryGroup;
            public Button Secondary;
            public TMP_Text SecondaryLabel;
            public Button Start;
            public TMP_Text StartLabel;
        }

        /// <summary>
        /// Builds the event system and the canvas with every screen on it, in the current scene.
        /// </summary>
        /// <param name="roster">characters the shop's character tab makes a card for</param>
        /// <returns>
        /// Every object the scene builder still has to wire to a component.
        /// </returns>
        public static Result Build(CharacterRoster roster)
        {
            TMP_FontAsset latin = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.LatinAssetPath);
            Material outlined = FontAssetBuilder.LoadOutlinedMaterial();
            woodLabel = FontAssetBuilder.LoadWoodOutlinedMaterial() ?? outlined;

            CreateEventSystem();

            GameObject canvasObject = new GameObject("UI");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();

            Result result = default;
            result.Canvas = canvasObject;

            // One font for everything. The Latin face carries the Korean ones as fallbacks, so a label
            // does not have to be told which language it is about to be given.
            BuildHud(canvasObject.transform, latin, outlined, ref result);
            BuildTitle(canvasObject.transform, latin, outlined, ref result);
            BuildPause(canvasObject.transform, latin, ref result);
            BuildSettings(canvasObject.transform, latin, ref result);
            BuildIapDebug(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.CoverageAssetPath), ref result);
            BuildCredits(canvasObject.transform, latin, ref result);
            BuildLicense(canvasObject.transform, latin, ref result);
            BuildShop(canvasObject.transform, latin, roster, ref result);
            BuildNotice(canvasObject.transform, latin, ref result);
            BuildTutorial(canvasObject.transform, latin, ref result);
            BuildGameOver(canvasObject.transform, latin, ref result);

            // Last, so it draws over every panel. A death has to read while the game over screen is
            // already on its way in, and it is twice the reference size because it is not fitted to the
            // safe area - a notch is part of the screen going dark.
            result.Flash = CreateImage("Flash", canvasObject.transform, null, Color.clear,
                new Vector2(0.5f, 0.5f), Vector2.zero, ReferenceResolution * 2f);
            result.Flash.raycastTarget = false;
            result.Flash.enabled = false;

            return result;
        }

        static void CreateEventSystem()
        {
            // The project runs on the Input System package, so the module that reads it has to be the one
            // on the event system; the legacy module would leave every button dead.
            GameObject events = new GameObject("Event System");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }

        static void BuildHud(Transform parent, TMP_FontAsset font, Material outlined, ref Result result)
        {
            GameObject hud = CreateStretched("HUD", parent);
            hud.AddComponent<SafeAreaFitter>();
            result.Hud = hud;

            // No plates. A chip has to be as wide as the longest string it will ever hold, so at the value
            // it shows most of the time it is a rectangle of empty sky - and a half transparent slab over
            // a sky that is bright in one place and dark in another reads as neither dark nor light, only
            // as a smudge with clouds going past behind it. An outline does the one job the plate was
            // there for, separating the glyph from what is behind it, and it costs the width of the glyph.
            //
            // Two numbers, not five. Best and the run's own coin total are both on the game over screen,
            // which is where they are read; speed moves to the pause panel. What is left is the number the
            // player is playing against and the number they are spending.
            result.HudDistance = CreateText("Distance", hud.transform, font, 86f, PaperColor,
                TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -EdgeMargin), new Vector2(DistanceWidth, 104f));

            // The place, in the top left. A run that has been going for three minutes has crossed three
            // of these and the only thing saying so was the scenery, which is the one thing a player
            // stops looking at.
            //
            // Not under the distance, though that is where it belongs: the sun sits a little past the
            // middle of the screen and a second centred line reaches down into it. The left is empty
            // since the distance moved to the middle.
            result.HudStage = CreateText("Stage", hud.transform, font, 38f, PaperColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(EdgeMargin, -EdgeMargin), new Vector2(380f, 52f));

            // Pause goes in the very corner, because in landscape that is where the right thumb already
            // rests. It keeps its plate: it is the one thing here that is pressed, and a press needs
            // something to aim at.
            result.PauseButton = CreateRoundButton("Pause", hud.transform, new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-EdgeMargin, -EdgeMargin), MedallionSprite);
            BuildPauseGlyph(result.PauseButton.transform);

            // The coin block hangs off a fixed left edge and grows to the right, rather than being right
            // aligned against the pause button. A balance gains digits as it goes, and a number whose left
            // edge stays put is one the eye does not have to find again every time it grows.
            CreateImage("Coin", hud.transform, CoinIconSprite, Color.white, new Vector2(1f, 1f),
                new Vector2(0f, 1f), new Vector2(CoinBlockLeft, -(EdgeMargin + 4f)),
                new Vector2(56f, 56f));

            result.HudCoins = CreateText("Balance", hud.transform, font, 56f, PaperColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(CoinBlockLeft + 68f, -EdgeMargin), new Vector2(288f, 64f));
            // Only a balance past seven digits shrinks; the size is worked out when the number changes, which
            // is a coin at a time, not every frame.
            FitLabel(result.HudCoins, 32f, 56f);

            // The chain counter, down the left where the character already is. It starts hidden and the
            // component decides when it is worth showing.
            RectTransform combo = CreateNode("Combo", hud.transform, new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(EdgeMargin, -ComboTop),
                new Vector2(420f, 120f)).GetComponent<RectTransform>();
            result.ComboGroup = combo;
            result.ComboFade = combo.gameObject.AddComponent<CanvasGroup>();

            // The multiplier goes on the top line beside the label, not beside the count. A chain runs to
            // four figures, the count is drawn at 72, and anything parked to the right of it is sitting
            // where the number will be a few seconds from now - which is what happened: 1,291 and x3.0
            // were printed on top of each other.
            Localize(CreateText("Combo label", combo, font, 34f, PaperColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(150f, 40f)), TextKey.HudCombo);

            result.ComboMultiplier = CreateText("Combo multiplier", combo, font, 40f, PaperColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(160f, 2f), new Vector2(160f, 46f));

            result.ComboCount = CreateText("Combo count", combo, font, 72f, PaperColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -40f), new Vector2(400f, 82f));

            if (outlined != null)
            {
                result.HudDistance.fontSharedMaterial = outlined;
                result.HudCoins.fontSharedMaterial = outlined;
                result.HudStage.fontSharedMaterial = outlined;
                result.ComboCount.fontSharedMaterial = outlined;
                result.ComboMultiplier.fontSharedMaterial = outlined;
            }
        }

        /// <summary>
        /// Two bars, because the pack has a play icon but no pause icon.
        /// </summary>
        static void BuildPauseGlyph(Transform parent)
        {
            CreateImage("Bar left", parent, null, InkColor, Centre, new Vector2(-14f, 0f),
                new Vector2(14f, 46f));
            CreateImage("Bar right", parent, null, InkColor, Centre, new Vector2(14f, 0f),
                new Vector2(14f, 46f));
        }

        static void BuildTitle(Transform parent, TMP_FontAsset font, Material outlined,
            ref Result result)
        {
            GameObject root = CreateStretched("Title", parent);
            root.AddComponent<SafeAreaFitter>();
            result.TitleRoot = root;

            // The title is built around where the character already stands. The camera puts it a little
            // over a quarter of the way in and a fifth of the way up, which is the lower left of the screen,
            // so the name and the record go above it and everything to press goes to the right. The left group hangs from the top left corner, the right group from the
            // top right, so a wider phone only opens the gap between them.
            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 topRight = new Vector2(1f, 1f);

            // The name: a sign hung from the top of the screen on two ropes.
            const float nameX = 90f;
            const float plateWidth = 600f;
            foreach (float ropeX in new[] { plateWidth * 0.18f, plateWidth * 0.82f })
            {
                Image rope = CreateImage("Rope", root.transform, RopeSprite, Color.white, topLeft,
                    new Vector2(0.5f, 1f), new Vector2(nameX + ropeX, 0f), new Vector2(RopeWidth, 80f));
                rope.type = Image.Type.Tiled;
            }

            Transform plate = CreatePlate("Name plate", root.transform, PlankSprite, topLeft, topLeft,
                new Vector2(nameX, -60f), new Vector2(plateWidth, 190f));
            TMP_Text name = CreateText("Name", plate, font, 110f, CreamColor, TextAlignmentOptions.Center,
                Centre, new Vector2(0f, 6f), new Vector2(plateWidth - 60f, 140f));
            name.fontSharedMaterial = woodLabel;
            FitLabel(name, 66f, 110f);
            Localize(name, TextKey.GameTitle);

            // The tagline on a strip of parchment, and the record on a plank of its own, under the sign. The
            // plank is measured for the largest record the save can hold, so no record ever overflows it.
            const float columnX = 120f;
            const float columnWidth = 540f;
            Image strip = CreateImage("Tagline strip", root.transform, PanelSprite, Color.white, topLeft, topLeft,
                new Vector2(columnX, -280f), new Vector2(columnWidth, 64f));
            strip.type = Image.Type.Sliced;
            TMP_Text tagline = CreateText("Tagline", strip.transform, font, 34f, InkColor, TextAlignmentOptions.Center,
                Centre, new Vector2(0f, 2f), new Vector2(columnWidth - 40f, 56f));
            FitLabel(tagline, 28f, 34f);
            Localize(tagline, TextKey.GameTagline);

            Transform bestPlank = CreatePlate("Best plank", root.transform, PlankSprite, topLeft, topLeft,
                new Vector2(columnX, -372f), new Vector2(columnWidth, 80f));
            CreateImage("Star", bestPlank, StarSprite, GoldColor, LeftEdge, LeftEdge, new Vector2(16f, 2f),
                new Vector2(56f, 56f)).preserveAspect = true;
            result.TitleBest = CreateText("Best", bestPlank, font, 42f, CreamColor, TextAlignmentOptions.MidlineLeft,
                LeftEdge, LeftEdge, new Vector2(88f, 2f), new Vector2(columnWidth - 112f, 60f));
            FitLabel(result.TitleBest, 28f, 42f);

            // The coins, top right, are also the way into the shop: a player who wants more taps the number
            // they have, and the green plus says so. The whole plank is the hit area, and it is measured for a
            // balance of int.MaxValue with "Coins" in front - nineteen characters in English - so no balance
            // ever overflows it.
            const float coinsWidth = 520f;
            Vector2 coinsPosition = new Vector2(-50f, -30f);
            Image coinsShadow = CreateImage("Coins shadow", root.transform, PlankSprite, ShadowColor, topRight, topRight,
                coinsPosition + Vector2.down * ButtonLift, new Vector2(coinsWidth, 86f));
            coinsShadow.type = Image.Type.Sliced;
            GameObject coinsButton = CreateNode("Coins button", root.transform, topRight, topRight, coinsPosition,
                new Vector2(coinsWidth, 86f));
            Image coinsFace = coinsButton.AddComponent<Image>();
            coinsFace.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlankSprite);
            coinsFace.type = Image.Type.Sliced;
            result.TitleCoinsButton = coinsButton.AddComponent<Button>();
            result.TitleCoinsButton.targetGraphic = coinsFace;
            coinsButton.AddComponent<ButtonPress>();

            CreateImage("Coin", coinsButton.transform, CoinIconSprite, Color.white, LeftEdge, LeftEdge,
                new Vector2(16f, 2f), new Vector2(60f, 60f));
            result.TitleCoins = CreateText("Coins", coinsButton.transform, font, 42f, CreamColor,
                TextAlignmentOptions.MidlineLeft, LeftEdge, LeftEdge, new Vector2(88f, 2f),
                new Vector2(coinsWidth - 88f - 80f, 60f));
            FitLabel(result.TitleCoins, 28f, 42f);

            Image plus = CreateImage("Plus", coinsButton.transform, ChipSprite, FillColor, RightEdge, RightEdge,
                new Vector2(-14f, 2f), new Vector2(58f, 58f));
            plus.type = Image.Type.Sliced;
            TMP_Text plusText = CreateText("Plus label", plus.transform, font, 46f, PaperColor, TextAlignmentOptions.Center,
                Centre, new Vector2(0f, 2f), new Vector2(58f, 58f));
            plusText.fontSharedMaterial = woodLabel;
            plusText.text = "+";

            // The version and the package name, in the bottom left corner on the dark strip under the ground.
            // It is also the hidden door to the IAP debug screen (five taps), so it is a button with an
            // invisible face rather than a plain label. Being part of the title, it leaves with the title when a
            // run starts. The width is set by "v10.10.10  |  com.onestorecorp.onesdk.demo.unity", which is 744
            // wide at 28 point in this font.
            result.VersionButton = CreateFlatButton("Version", root.transform, font, Vector2.zero, Vector2.zero,
                new Vector2(EdgeMargin, 18f), new Vector2(840f, 56f), 28f, out result.VersionLabel);
            result.VersionButton.targetGraphic.color = Color.clear;
            result.VersionLabel.color = PaperColor;
            result.VersionLabel.text = "v";

            result.TitleBest.fontSharedMaterial = woodLabel;
            result.TitleCoins.fontSharedMaterial = woodLabel;
            if (outlined != null)
            {
                result.VersionLabel.fontSharedMaterial = outlined;
            }

            // Play is an arrow signpost on its post, like the ones along the level, pointing the way the run
            // goes. It stands below the middle of the screen on the right, where the right thumb rests.
            const float signWidth = 640f;
            const float signHeight = 170f;
            Vector2 signPosition = new Vector2(-130f, -105f);
            Transform post = CreatePlate("Sign post", root.transform, PlankSprite, RightEdge, new Vector2(0.5f, 1f),
                new Vector2(signPosition.x - signWidth * 0.58f, signPosition.y - signHeight * 0.5f + 20f),
                new Vector2(36f, 200f));
            post.GetComponent<Image>().color = new Color(0.8f, 0.72f, 0.65f);
            result.StartButton = CreateArrowButton("Start", root.transform, font, RightEdge, RightEdge,
                signPosition, new Vector2(signWidth, signHeight), 72f, TextKey.TitleStart);

            // Five wooden discs in a row under the coins. The step is set by the English captions: "Characters"
            // is 171 wide at the 28 point floor for captions, so the discs are 180 apart and each caption gets
            // 176.
            const float step = 180f;
            const float iconRowY = -230f;
            float rightmost = -104f;
            Material labelOutlined = woodLabel;

            result.LicenseButton = CreateIconButton("License", root.transform, font, labelOutlined, MedallionSprite,
                LicenseIconSprite, topRight, new Vector2(rightmost - 4f * step, iconRowY), TextKey.TitleLicense);
            result.ShopButton = CreateIconButton("Shop", root.transform, font, labelOutlined, MedallionSprite,
                ShopIconSprite, topRight, new Vector2(rightmost - 3f * step, iconRowY), TextKey.Shop);
            result.CharactersButton = CreateIconButton("Characters", root.transform, font, labelOutlined,
                MedallionSprite, CharactersIconSprite, topRight, new Vector2(rightmost - 2f * step, iconRowY),
                TextKey.TitleCharacters);
            result.SettingsButton = CreateIconButton("Settings", root.transform, font, labelOutlined, MedallionSprite,
                SettingsIconSprite, topRight, new Vector2(rightmost - step, iconRowY), TextKey.TitleSettings);
            result.CreditsButton = CreateIconButton("Credits", root.transform, font, labelOutlined, MedallionSprite,
                CreditsIconSprite, topRight, new Vector2(rightmost, iconRowY), TextKey.TitleCredits);

            // A place for a "new" or promotion mark on the shop icon. Off until something wants it.
            Image badge = CreateImage("Badge", result.ShopButton.transform, RoundSprite, NoticeColor,
                new Vector2(1f, 1f), Centre, new Vector2(-10f, -10f), new Vector2(30f, 30f));
            result.ShopBadge = badge.gameObject;
            result.ShopBadge.SetActive(false);
        }

        /// <summary>
        /// A round coloured button with a picture on it and a small word underneath. The word is not
        /// optional: a cart and a gear are guessable, a rabbit's head much less so, and the label doubles as
        /// the place the two languages are checked on the title.
        /// </summary>
        static Button CreateIconButton(string name, Transform parent, TMP_FontAsset font, Material outlined,
            string faceSprite, string iconPath, Vector2 anchor, Vector2 position, TextKey label)
        {
            Button button = CreateRoundButton(name, parent, anchor, Centre, position, faceSprite);

            // The pictures carry their own colours, so they are drawn untinted.
            Image icon = CreateImage("Icon", button.transform, iconPath, Color.white, Centre, new Vector2(0f, 2f),
                new Vector2(64f, 64f));
            icon.preserveAspect = true;

            TMP_Text text = CreateText("Label", parent, font, 30f, PaperColor, TextAlignmentOptions.Center,
                anchor, Centre, position + new Vector2(0f, -90f), new Vector2(176f, 44f));
            FitLabel(text, 28f, 30f);
            if (outlined != null)
            {
                text.fontSharedMaterial = outlined;
            }

            Localize(text, label);
            return button;
        }

        /// <summary>
        /// The shop: one board with two binder tabs sticking out of its left edge - characters and coin packs.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Prices and names are left blank here and filled from the store at runtime; the panel never knows
        /// what anything costs.
        /// </para>
        /// <para>
        /// The character tab is a preview and a grid: tap a card to look at it on the left (and to use it, if it is the player's), and every button - use, buy,
        /// manage, start - sits under the preview, so no small card has to hold two buttons. The coin tab is
        /// five cards on parchment. Five of anything is two rows, which fits without scrolling.
        /// </para>
        /// <para>
        /// The board is centred like every other popup. With the open tab standing 190 out of its left edge it
        /// needs 910 either side of the middle, 1820 in all; a screen narrower than that (a 4:3 tablet gives
        /// 1662) shrinks the whole screen a little rather than pushing the board off centre (FitToWidth).
        /// </para>
        /// </remarks>
        static void BuildShop(Transform parent, TMP_FontAsset font, CharacterRoster roster, ref Result result)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 panelSize = new Vector2(1440f, 840f);

            GameObject root = CreateModal("Shop", parent, panelSize, font, TextKey.ShopTitle,
                out Transform panel, out result.ShopCloseButton, NoParchment);
            result.ShopRoot = root;
            // 910 either side of the middle (the open tab's 190 past the board's 720), and ten to spare.
            SerializedObject fit = new SerializedObject(root.AddComponent<FitToWidth>());
            fit.FindProperty("width").floatValue = 2f * (panelSize.x * 0.5f + 190f) + 20f;
            fit.ApplyModifiedPropertiesWithoutUndo();

            RectTransform board = (RectTransform)panel;
            RectTransform shadow = (RectTransform)root.transform.Find("Shadow");

            // The tabs are drawn before the board so it covers their inner ends. Their node has the board's
            // rect, so the popup's intro scales them about the same point as the board.
            RectTransform tabs = CreateNode("Tabs", root.transform, Centre, board.anchoredPosition, panelSize)
                .GetComponent<RectTransform>();
            tabs.SetSiblingIndex(shadow.GetSiblingIndex());
            SceneRig.WireArray(root.GetComponent<PopupIntro>(), "parts", board, shadow, tabs);
            result.ShopTabs = tabs.gameObject;

            // The sign says "Shop" or "Characters" by what the board was opened for, so the panel names it.
            result.ShopTitle = panel.Find("Header/Title").GetComponent<TMP_Text>();
            Object.DestroyImmediate(result.ShopTitle.GetComponent<LocalizedText>());
            result.ShopCharacterTab = CreateTab("Character tab", tabs, font, panelSize.x, CharactersIconSprite, 0,
                TextKey.TitleCharacters);
            result.ShopCoinTab = CreateTab("Coin tab", tabs, font, panelSize.x, CoinIconSprite, 1, TextKey.ShopCoinPacks);

            // The balance on a plank right of the title sign. The figure alone: the coin says what it counts,
            // and the plank is measured for int.MaxValue, so no balance ever overflows it.
            Transform plank = CreatePlate("Balance plank", panel, PlankSprite, top, new Vector2(445f, -73f),
                new Vector2(350f, 86f));
            CreateImage("Balance coin", plank, CoinIconSprite, Color.white, LeftEdge, LeftEdge, new Vector2(16f, 2f),
                new Vector2(58f, 58f));
            result.ShopBalance = CreateText("Balance", plank, font, 40f, CreamColor, TextAlignmentOptions.MidlineLeft,
                LeftEdge, LeftEdge, new Vector2(86f, 2f), new Vector2(246f, 60f));
            result.ShopBalance.fontSharedMaterial = woodLabel;
            FitLabel(result.ShopBalance, 26f, 40f);
            // "+3,200" rises over the plank for a moment when a pack pays out.
            result.ShopGain = CreateText("Gain", panel, font, 40f, GoldColor, TextAlignmentOptions.Center, top,
                new Vector2(445f, 18f), new Vector2(350f, 48f));
            result.ShopGain.fontSharedMaterial = woodLabel;

            result.ShopCoinContent = CreateStretched("Coin content", panel);
            BuildCoinTab(result.ShopCoinContent.transform, font, ref result);

            result.ShopCharacterContent = CreateStretched("Character content", panel);
            BuildCharacterTab(result.ShopCharacterContent.transform, font, roster, ref result);
            result.ShopCharacterContent.SetActive(false);

            // One line for "canceled", on the wood under the contents. Empty when there is nothing to say.
            result.ShopToast = CreateText("Toast", panel, font, 28f, CreamColor, TextAlignmentOptions.Center, top,
                new Vector2(0f, -818f), new Vector2(900f, 36f));
            result.ShopToast.fontSharedMaterial = woodLabel;

            // Shown over either tab when the store cannot be reached.
            GameObject unavailable = CreateNode("Unavailable", panel, top, new Vector2(0f, -455f), new Vector2(900f, 150f));
            result.ShopUnavailable = unavailable;
            Transform chip = CreatePlate("Chip", unavailable.transform, PlankSprite, Centre, Vector2.zero, new Vector2(900f, 150f));
            TMP_Text sorry = CreateText("Text", chip, font, 34f, CreamColor, TextAlignmentOptions.Center, top,
                new Vector2(0f, -40f), new Vector2(840f, 48f));
            sorry.fontSharedMaterial = woodLabel;
            Localize(sorry, TextKey.StoreUnavailable);
            result.ShopRetryButton = CreateButton("Retry", chip, font, SecondarySprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(280f, 60f), InkColor, 28f, TextKey.Retry);
            unavailable.SetActive(false);
        }

        /// <summary>
        /// A binder tab out of the board's left edge: a picture over a word. The open one is painted gold and
        /// slides further out (ShopPanel.ShowTab); the button and its plate sit in a group so they move together.
        /// </summary>
        static Button CreateTab(string name, Transform tabs, TMP_FontAsset font, float boardWidth, string iconPath, int index,
            TextKey label)
        {
            // 210 wide, the inner 40 under the board, so 170 shows when closed: room for "Characters" at the 24
            // point floor. Open, it shows 190.
            const float width = 210f;
            const float height = 170f;
            Vector2 position = new Vector2(-boardWidth * 0.5f - width * 0.5f + 40f, -150f - height * 0.5f - index * 190f);
            GameObject group = CreateNode(name + " group", tabs, new Vector2(0.5f, 1f), position, new Vector2(width, height));
            Button tab = CreateButton(name, group.transform, font, SecondarySprite, Centre, Vector2.zero,
                new Vector2(width, height), InkColor, 28f, out TMP_Text text);
            // The picture and the word sit in the part that shows, left of the board.
            RectTransform box = text.rectTransform;
            box.anchoredPosition = new Vector2(-20f, -40f);
            box.sizeDelta = new Vector2(width - 40f - 16f, 44f);
            Localize(text, label);
            CreateImage("Icon", tab.transform, iconPath, Color.white, Centre, new Vector2(-20f, 22f), new Vector2(76f, 76f))
                .preserveAspect = true;
            return tab;
        }

        static void BuildCoinTab(Transform content, TMP_FontAsset font, ref Result result)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Image sheet = CreateImage("Parchment", content, PanelSprite, Color.white, top, new Vector2(0f, -455f),
                new Vector2(1352f, 690f));
            sheet.type = Image.Type.Sliced;

            Vector2 cardSize = new Vector2(420f, 300f);
            const int packCount = 5;
            result.CoinPackCards = new CoinPackCard[packCount];
            for (int i = 0; i < packCount; i++)
            {
                Vector2 slot = new Vector2((i % 3 - 1) * 448f, -140f - i / 3 * 328f);
                result.CoinPackCards[i] = BuildCoinPackCard(content, font, i, slot, cardSize);
            }

            // Restore takes the sixth place in the grid.
            result.RestoreButton = CreateButton("Restore", content, font, SecondarySprite, top, new Vector2(448f, -603f),
                new Vector2(340f, 90f), InkColor, 32f, TextKey.RestorePurchases);
        }

        /// <summary>
        /// A coin pack: a nailed board with a cream label on it - coins, amount, name - a red bonus tag on the
        /// corner, and the price on a green button.
        /// </summary>
        static CoinPackCard BuildCoinPackCard(Transform parent, TMP_FontAsset font, int index, Vector2 position, Vector2 size)
        {
            CoinPackCard card = default;
            Vector2 top = new Vector2(0.5f, 1f);
            card.Plate = CreateCardPlate("Coin pack " + index, parent, BoardSprite, Color.white, position, size);
            Transform face = card.Plate.transform;

            Image label = CreateImage("Label", face, PanelSprite, Color.white, top, top, new Vector2(0f, -22f),
                new Vector2(size.x - 44f, 160f));
            label.type = Image.Type.Sliced;

            // A bigger pile for a bigger pack, up to three coins.
            for (int k = 0; k < Mathf.Min(3, index + 1); k++)
            {
                CreateImage("Coin", face, CoinIconSprite, Color.white, top, new Vector2(-size.x * 0.5f + 72f + k * 24f, -78f + k * 6f),
                    new Vector2(64f, 64f));
            }

            card.Amount = CreateText("Amount", face, font, 58f, InkColor, TextAlignmentOptions.MidlineRight, top, RightEdge,
                new Vector2(size.x * 0.5f - 36f, -80f), new Vector2(210f, 66f));
            FitLabel(card.Amount, 36f, 58f);
            card.Title = CreateText("Title", face, font, 28f, MutedColor, TextAlignmentOptions.MidlineRight, top, RightEdge,
                new Vector2(size.x * 0.5f - 36f, -142f), new Vector2(size.x - 80f, 38f));
            FitLabel(card.Title, 24f, 28f);

            card.BadgeChip = CreateBadgeTag(face, font, out card.Badge);

            card.Buy = CreateButton("Buy", face, font, PrimarySprite, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(size.x - 72f, 80f), PaperColor, 36f, out card.Price);
            return card;
        }

        /// <summary>
        /// A bonus tag nailed crooked over a card's top right corner, the way a sale sticker sits on a crate.
        /// </summary>
        static GameObject CreateBadgeTag(Transform face, TMP_FontAsset font, out TMP_Text text)
        {
            Image tag = CreateImage("Badge chip", face, ChipSprite, NoticeColor, new Vector2(1f, 1f), Centre,
                new Vector2(-110f, 0f), new Vector2(230f, 52f));
            tag.type = Image.Type.Sliced;
            tag.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            text = CreateText("Badge", tag.transform, font, 26f, PaperColor, TextAlignmentOptions.Center, Centre,
                new Vector2(0f, 2f), new Vector2(206f, 44f));
            text.fontSharedMaterial = woodLabel;
            FitLabel(text, 18f, 26f);
            return tag.gameObject;
        }

        static void BuildCharacterTab(Transform content, TMP_FontAsset font, CharacterRoster roster, ref Result result)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            const float previewX = -426f;
            const float previewWidth = 500f;
            const float inside = previewWidth - 60f;

            // The preview: parchment on the left, the one being looked at large, and every button under it.
            Image sheet = CreateImage("Preview", content, PanelSprite, Color.white, top, new Vector2(previewX, -455f),
                new Vector2(previewWidth, 690f));
            sheet.type = Image.Type.Sliced;

            ShopPreview preview = default;
            preview.Portrait = CreateImage("Portrait", content, null, Color.white, top, new Vector2(previewX, -251f),
                new Vector2(190f, 230f));
            preview.Portrait.preserveAspect = true;
            int count = roster.Count;
            preview.Portraits = new Image[count];
            for (int i = 0; i < count; i++)
            {
                preview.Portraits[i] = CreateImage("Portrait " + i, content, null, Color.white, top,
                    new Vector2(previewX + (i - (count - 1) * 0.5f) * 112f, -251f), new Vector2(100f, 130f));
                preview.Portraits[i].preserveAspect = true;
            }

            preview.Name = CreateText("Name", content, font, 48f, InkColor, TextAlignmentOptions.Center, top,
                new Vector2(previewX, -402f), new Vector2(inside, 62f));
            FitLabel(preview.Name, 32f, 48f);
            // Wide enough for the longest state in full: "Included in All Pass".
            CreateStateChip("State chip", content, font, top, Centre, new Vector2(previewX, -456f), new Vector2(inside - 20f, 48f),
                26f, out preview.StateIcon, out preview.State);
            preview.StateChip = content.Find("State chip").GetComponent<Image>();
            preview.Abilities = CreateText("Abilities", content, font, 30f, MutedColor, TextAlignmentOptions.Center, top,
                new Vector2(previewX, -510f), new Vector2(inside, 44f));
            FitLabel(preview.Abilities, 24f, 30f);

            // Each button with its shadow plate in a group, so hiding the group hides both.
            preview.PrimaryGroup = CreateNode("Primary group", content, top, new Vector2(previewX, -580f), new Vector2(inside, 76f));
            preview.Primary = CreateButton("Primary", preview.PrimaryGroup.transform, font, PrimarySprite, Centre, Vector2.zero,
                new Vector2(inside, 76f), PaperColor, 36f, out preview.PrimaryLabel);
            preview.SecondaryGroup = CreateNode("Secondary group", content, top, new Vector2(previewX, -661f), new Vector2(inside, 62f));
            preview.Secondary = CreateButton("Secondary", preview.SecondaryGroup.transform, font, SecondarySprite, Centre,
                Vector2.zero, new Vector2(inside, 62f), InkColor, 30f, out preview.SecondaryLabel);
            preview.Start = CreateArrowButton("Start", content, font, top, Centre, new Vector2(previewX, -744f),
                new Vector2(inside, 72f), 34f, TextKey.TitleStart);
            preview.StartLabel = preview.Start.GetComponentInChildren<TMP_Text>();
            // Filled in from the character in use, so the key it was built with does not keep overwriting it.
            Object.DestroyImmediate(preview.StartLabel.GetComponent<LocalizedText>());
            result.ShopPreview = preview;

            // The grid: three columns right of the preview. The characters first, the All Pass last across two
            // columns: the bundle is read after the things it bundles.
            float[] columns = { -20f, 262f, 544f };
            Vector2 cardSize = new Vector2(264f, 300f);
            result.ShopCharacterCards = new ShopCharacterCard[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 position = new Vector2(columns[i % 3], -260f - i / 3 * 318f);
                result.ShopCharacterCards[i] = BuildShopCharacterCard(content, font, i, position, cardSize);
            }

            result.ShopAllPass = BuildShopAllPassCard(content, font, roster,
                new Vector2((columns[1] + columns[2]) * 0.5f, -260f - count / 3 * 318f),
                new Vector2(columns[2] - columns[1] + cardSize.x, cardSize.y));

            // Every subscription at once, in the store's own list, under the grid. The character window, which
            // sells nothing, has a way into the shop in the same place instead.
            result.ManageGroup = CreateNode("Manage group", content, top, new Vector2(403f, -770f), new Vector2(360f, 54f));
            result.ManageButton = CreateButton("Manage", result.ManageGroup.transform, font, SecondarySprite, Centre,
                Vector2.zero, new Vector2(360f, 54f), InkColor, 28f, TextKey.SubscriptionList);
            result.MoreGroup = CreateNode("More group", content, top, new Vector2(403f, -770f), new Vector2(360f, 54f));
            result.MoreButton = CreateButton("More", result.MoreGroup.transform, font, PrimarySprite, Centre, Vector2.zero,
                new Vector2(360f, 54f), PaperColor, 28f, TextKey.MoreCharacters);
        }

        /// <summary>
        /// A parchment card with a gold frame for when it is the one being previewed.
        /// </summary>
        /// <remarks>
        /// The card and its shadow plate share a group node, so the character window can move a card into the
        /// next free place (it shows only the characters the player has) and the plate goes with it.
        /// </remarks>
        static Button CreateCard(string name, Transform parent, TMP_FontAsset font, Vector2 position, Vector2 size, out GameObject focus)
        {
            GameObject group = CreateNode(name + " group", parent, new Vector2(0.5f, 1f), position, size);
            Button card = CreateButton(name, group.transform, font, PanelSprite, Centre, Vector2.zero, size, InkColor, 1f,
                out TMP_Text unused);
            Object.DestroyImmediate(unused.gameObject);
            Image frame = CreateImage("Focus", card.transform, CardFocusSprite, Color.white, Centre, Vector2.zero, size);
            frame.type = Image.Type.Sliced;
            focus = frame.gameObject;
            focus.SetActive(false);
            return card;
        }

        static ShopCharacterCard BuildShopCharacterCard(Transform parent, TMP_FontAsset font, int index, Vector2 position, Vector2 size)
        {
            ShopCharacterCard card = default;
            Vector2 top = new Vector2(0.5f, 1f);
            card.Choose = CreateCard("Card " + index, parent, font, position, size, out card.Focus);
            Transform face = card.Choose.transform;

            card.Portrait = CreateImage("Portrait", face, null, Color.white, top, top, new Vector2(0f, -22f), new Vector2(130f, 165f));
            card.Portrait.preserveAspect = true;
            card.Name = CreateText("Name", face, font, 34f, InkColor, TextAlignmentOptions.Center, top, top,
                new Vector2(0f, -192f), new Vector2(size.x - 24f, 44f));
            FitLabel(card.Name, 26f, 34f);
            CreateStateChip("State chip", face, font, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f),
                new Vector2(size.x - 24f, 46f), 26f, out card.StateIcon, out card.State);
            card.StateChip = face.Find("State chip").GetComponent<Image>();
            return card;
        }

        static ShopAllPassCard BuildShopAllPassCard(Transform parent, TMP_FontAsset font, CharacterRoster roster, Vector2 position, Vector2 size)
        {
            ShopAllPassCard card = default;
            Vector2 top = new Vector2(0.5f, 1f);
            card.Choose = CreateCard("All Pass", parent, font, position, size, out card.Focus);
            Transform face = card.Choose.transform;

            // Every character it unlocks, side by side, where the other cards show their one character.
            int count = roster.Count;
            card.Portraits = new Image[count];
            for (int i = 0; i < count; i++)
            {
                card.Portraits[i] = CreateImage("Portrait " + i, face, null, Color.white, top, top,
                    new Vector2((i - (count - 1) * 0.5f) * 108f, -24f), new Vector2(94f, 125f));
                card.Portraits[i].preserveAspect = true;
            }

            card.Title = CreateText("Title", face, font, 36f, InkColor, TextAlignmentOptions.Center, top, top,
                new Vector2(0f, -166f), new Vector2(size.x - 40f, 44f));
            FitLabel(card.Title, 28f, 36f);
            card.Blurb = CreateText("Blurb", face, font, 26f, MutedColor, TextAlignmentOptions.Center, top, top,
                new Vector2(0f, -208f), new Vector2(size.x - 40f, 34f));
            FitLabel(card.Blurb, 24f, 26f);
            Localize(card.Blurb, TextKey.ShopAllPassBlurb);
            CreateStateChip("State chip", face, font, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f),
                new Vector2(280f, 46f), 26f, out card.StateIcon, out card.State);
            card.StateChip = face.Find("State chip").GetComponent<Image>();
            return card;
        }

        /// <summary>
        /// Lets a label shrink to fit its box. English runs a third longer than Korean for the same line, so
        /// every label that holds a translated word and sits in a fixed box (tabs, chips, buttons) gets this
        /// rather than a box sized for the longest language.
        /// </summary>
        static void FitLabel(TMP_Text label, float min, float max)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = min;
            label.fontSizeMax = max;
        }

        /// <summary>
        /// A state chip: a coloured plate with a glyph on the left and a word beside it. The colour and the
        /// glyph are set at runtime from the state (owned, in use, locked, subscribed, expiring), so the word
        /// is never the only thing telling the states apart.
        /// </summary>
        static Transform CreateStateChip(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, float fontSize, out Image icon, out TMP_Text text)
        {
            Image chip = CreateImage(name, parent, ChipSprite, ChipColor, anchor, pivot, position, size);
            chip.type = Image.Type.Sliced;
            float glyph = size.y - 14f;
            icon = CreateImage("Icon", chip.transform, CheckIconSprite, PaperColor, LeftEdge, LeftEdge,
                new Vector2(14f, 0f), new Vector2(glyph, glyph));
            icon.preserveAspect = true;
            text = CreateText("State", chip.transform, font, fontSize, PaperColor, TextAlignmentOptions.Center,
                LeftEdge, LeftEdge, new Vector2(20f + glyph, 1f), new Vector2(size.x - glyph - 38f, size.y - 6f));
            text.fontSharedMaterial = woodLabel;
            FitLabel(text, Mathf.Min(fontSize, 20f), fontSize);
            return chip.transform;
        }

        /// <summary>
        /// The notice: one small modal for anything the store has to tell the player - a failed purchase, a
        /// sign-in needed, a delivery being made good - or ask, such as whether to use a character just
        /// subscribed to. A friendly line in large type, the raw store code in small type under it for the
        /// developer, and one button, or two for a question.
        /// </summary>
        static void BuildNotice(Transform parent, TMP_FontAsset font, ref Result result)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 bottom = new Vector2(0.5f, 0f);
            // No X and no tap-outside: what a notice promises (coins from a restored purchase, say) happens on
            // its button, so the only way out is to take it.
            GameObject root = CreateModal("Notice", parent, new Vector2(960f, 480f), font, TextKey.NoticeTitle,
                out Transform panel, 150f);
            result.NoticeRoot = root;

            // The message on the parchment, the buttons on the wood under it.
            result.NoticeText = CreateText("Message", panel, font, 36f, InkColor, TextAlignmentOptions.Center, top,
                new Vector2(0f, -190f), new Vector2(820f, 110f));
            result.NoticeText.enableWordWrapping = true;
            FitLabel(result.NoticeText, 26f, 36f);
            result.NoticeCode = CreateText("Code", panel, font, 22f, MutedColor, TextAlignmentOptions.Center, top,
                new Vector2(0f, -284f), new Vector2(820f, 32f));

            // Each button with its plate in a group, so the panel can swap one OK for two answers.
            result.NoticeOkGroup = CreateNode("OK group", panel, bottom, new Vector2(0f, 80f), new Vector2(400f, 100f));
            result.NoticeOk = CreateButton("OK", result.NoticeOkGroup.transform, font, PrimarySprite, Centre, Vector2.zero,
                new Vector2(400f, 100f), PaperColor, 40f, TextKey.Ok);

            result.NoticeAnswerGroup = CreateNode("Answer group", panel, bottom, new Vector2(0f, 80f), new Vector2(820f, 100f));
            result.NoticeNo = CreateButton("No", result.NoticeAnswerGroup.transform, font, SecondarySprite, Centre,
                new Vector2(-210f, 0f), new Vector2(360f, 100f), InkColor, 38f, out result.NoticeNoLabel);
            result.NoticeYes = CreateButton("Yes", result.NoticeAnswerGroup.transform, font, PrimarySprite, Centre,
                new Vector2(210f, 0f), new Vector2(360f, 100f), PaperColor, 40f, out result.NoticeYesLabel);
            result.NoticeAnswerGroup.SetActive(false);
        }

        static Image CreateCardPlate(string name, Transform parent, string spritePath, Color color, Vector2 position, Vector2 size)
        {
            Image plate = CreateImage(name, parent, spritePath, color, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);
            plate.type = Image.Type.Sliced;
            return plate;
        }

        static void BuildPause(Transform parent, TMP_FontAsset font, ref Result result)
        {
            // Fifty taller than it was, which is what the speed row costs. The header ends 156 down and
            // the buttons want the bottom, so squeezing the row into the old panel left it seven units
            // clear of each - true, and it looked it.
            GameObject root = CreateModal("Pause", parent, new Vector2(960f, 470f), font,
                TextKey.PauseTitle, out Transform panel, 230f);
            result.PauseRoot = root;

            // Speed lives here rather than on the HUD. It is the one readout nobody has to find in a
            // hurry - it creeps up over a whole run and never asks for a decision - and a number like that
            // does not earn a permanent place on a screen the player is reading the level through.
            Localize(CreateText("Speed label", panel, font, 32f, MutedColor,
                TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 1f), RightEdge,
                new Vector2(-16f, -168f), new Vector2(300f, 52f)), TextKey.HudSpeed);
            result.PauseSpeed = CreateText("Speed", panel, font, 38f, InkColor,
                TextAlignmentOptions.MidlineLeft, new Vector2(0.5f, 1f), LeftEdge,
                new Vector2(16f, -168f), new Vector2(300f, 52f));

            // Two buttons side by side rather than stacked. There is width to spare and height to save.
            result.ResumeButton = CreateButton("Resume", panel, font, PrimarySprite,
                new Vector2(0.5f, 1f), new Vector2(-236f, -318f), new Vector2(440f, 116f),
                PaperColor, 48f, TextKey.Resume);
            result.PauseTitleButton = CreateButton("To title", panel, font, SecondarySprite,
                new Vector2(0.5f, 1f), new Vector2(236f, -318f), new Vector2(440f, 116f),
                InkColor, 48f, TextKey.GoToTitle);
        }

        static void BuildSettings(Transform parent, TMP_FontAsset font, ref Result result)
        {
            // Three rows on parchment - the name on the left, the control on the right, a dashed rule between
            // - and one OK on the wood under them.
            const float bottom = 170f;
            GameObject root = CreateModal("Settings", parent, new Vector2(1100f, 710f), font,
                TextKey.SettingsTitle, out Transform panel, out result.SettingsCloseButton, bottom);
            result.SettingsRoot = root;

            Vector2 top = new Vector2(0.5f, 1f);
            const float labelX = -456f;
            float[] rows = { -186f, -306f, -426f };

            Localize(CreateText("Volume label", panel, font, 44f, InkColor, TextAlignmentOptions.MidlineLeft, top,
                LeftEdge, new Vector2(labelX, rows[0]), new Vector2(380f, 60f)), TextKey.EffectVolume);
            result.VolumeSlider = CreateSlider("Volume", panel, top, new Vector2(186f, rows[0]));
            CreateDashes(panel, top, new Vector2(0f, -246f), 932f);

            Localize(CreateText("Mute label", panel, font, 44f, InkColor, TextAlignmentOptions.MidlineLeft, top,
                LeftEdge, new Vector2(labelX, rows[1]), new Vector2(380f, 60f)), TextKey.Mute);
            result.MuteToggle = CreateToggle("Mute", panel, top, new Vector2(406f, rows[1]));
            CreateDashes(panel, top, new Vector2(0f, -366f), 932f);

            Localize(CreateText("Language label", panel, font, 44f, InkColor, TextAlignmentOptions.MidlineLeft, top,
                LeftEdge, new Vector2(labelX, rows[2]), new Vector2(380f, 60f)), TextKey.Language);
            // The button names the language in use; the panel fills it in, since "System" is itself a word
            // that changes with the language.
            result.LanguageButton = CreateButton("Language", panel, font, SecondarySprite, top,
                new Vector2(276f, rows[2]), new Vector2(340f, 96f), InkColor, 36f, out result.LanguageLabel);

            // OK does what the X does. The settings are kept as they change, so there is nothing to confirm;
            // the button is there because a popup with a row of controls reads as unfinished without one.
            Button ok = CreateButton("OK", panel, font, PrimarySprite, top, new Vector2(0f, -598f),
                new Vector2(420f, 110f), PaperColor, 46f, TextKey.Ok);
            SceneRig.Wire(ok.gameObject.AddComponent<TapOutsideToClose>(), ("close", result.SettingsCloseButton));
        }

        // ---- IAP debug screen: its own canvas, flat design tokens, uGUI layout groups throughout ----

        static readonly Color DebugPink = Hex("D9376E");
        static readonly Color DebugCoral = Hex("F45C43");
        static readonly Color DebugForest = Hex("00473E");
        static readonly Color DebugPage = Hex("EFF0F3");
        static readonly Color DebugCard = Hex("FFFFFE");
        static readonly Color DebugRule = Hex("D9D9D9");
        static readonly Color DebugInk = Hex("1B1B1B");
        static readonly Color DebugMuted = Hex("474B52"); // darker than the handoff's 5D6068: on a phone the grey read too faint
        static readonly Color DebugMint = Hex("A2E5B5");

        static Color Hex(string rgb)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out Color color);
            return color;
        }

        /// <summary>
        /// The IAP debug screen, from the design handoff "1b": a header of status chips, a scrolling toolbar of store
        /// calls, a product table grouped by filter tabs with a status chip and three actions per row, and a column of
        /// the selected purchase's details over a full-height, level-badged log. It is a canvas of its own (reference
        /// 2400x1080, matched to height, drawn over everything) so that the game's wood theme and scaler do not apply.
        /// </summary>
        /// <summary>
        /// The faces the debug texts draw with (<see cref="FontAssetBuilder.LoadOrBuildDebugFont"/>): Roboto Medium and
        /// Bold with Noto Sans KR behind them, set for the duration of <see cref="BuildIapDebug"/>.
        /// </summary>
        static TMP_FontAsset _debugMedium, _debugBold;

        // A frame is a ring of the border's width and a face of the matching inner radius, so the border reads as one
        // width all the way round the corner: 2 px for buttons, 3 px for the product rows.
        static Sprite _ring2, _face2, _ring3, _face3;

        static void BuildIapDebug(TMP_FontAsset font, ref Result result)
        {
            Sprite rounded = DebugSpriteBuilder.Rounded();
            Sprite pill = DebugSpriteBuilder.Pill();
            _ring2 = DebugSpriteBuilder.Ring(2);
            _face2 = DebugSpriteBuilder.Face(2);
            _ring3 = DebugSpriteBuilder.Ring(3);
            _face3 = DebugSpriteBuilder.Face(3);
            _debugMedium = FontAssetBuilder.LoadOrBuildDebugFont(bold: false);
            _debugBold = FontAssetBuilder.LoadOrBuildDebugFont(bold: true);

            GameObject root = new GameObject("IAP debug", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2400f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();
            result.IapDebugRoot = root;

            // The page colour fills the whole screen, under the notch and the rounded corners too; only the content
            // sits inside the safe area.
            Image page = CreateStretched("Page", root.transform).AddComponent<Image>();
            page.color = DebugPage;
            page.raycastTarget = true;

            GameObject safe = CreateStretched("Safe", root.transform);
            safe.AddComponent<SafeAreaFitter>();
            VerticalLayoutGroup column = AddVertical(safe, 12f);
            column.padding = new RectOffset(48, 48, 28, 28);

            BuildDebugHeader(safe.transform, font, pill, ref result);
            BuildDebugToolbar(safe.transform, font, rounded, ref result);

            GameObject body = CreateLayoutNode("Body", safe.transform);
            AddHorizontal(body, 20f, expandHeight: true);
            Fix(body, flexibleHeight: 1f);
            BuildDebugProducts(body.transform, font, rounded, pill, ref result);
            BuildDebugDetailAndLog(body.transform, font, rounded, pill, ref result);
        }

        static void BuildDebugHeader(Transform parent, TMP_FontAsset font, Sprite pill, ref Result result)
        {
            GameObject header = CreateLayoutNode("Header", parent);
            HorizontalLayoutGroup group = AddHorizontal(header, 16f);
            group.childAlignment = TextAnchor.MiddleLeft;
            Fix(header, height: 88f);

            GameObject titles = CreateLayoutNode("Titles", header.transform);
            AddVertical(titles, 6f).childAlignment = TextAnchor.MiddleLeft;
            DebugText("Title", titles.transform, font, 44f, DebugPink, true, TextAlignmentOptions.MidlineLeft).text = "IAP Debug";
            DebugText("Subtitle", titles.transform, font, 26f, DebugMuted, false, TextAlignmentOptions.MidlineLeft).text = "ONE SDK for Unity · OneSdk.Purchase";

            result.IapDebugConnectionChip = DebugChip("Connection", header.transform, font, pill, 60f, 24f, 26f, true, out result.IapDebugConnectionText, withDot: true);
            // The facts about the build are plain text, not chips: a chip with an outline reads as a button, and only the
            // connection state is coloured.
            GameObject info = CreateLayoutNode("Info", header.transform);
            AddHorizontal(info, 12f, padLeft: 8f).childAlignment = TextAnchor.MiddleLeft;
            result.IapDebugStoreCode = DebugInfo("Store code", info.transform, font);
            DebugInfoSeparator(info.transform, font);
            result.IapDebugPackage = DebugInfo("Package", info.transform, font);
            DebugInfoSeparator(info.transform, font);
            result.IapDebugVersion = DebugInfo("Version", info.transform, font);
            DebugInfoSeparator(info.transform, font);
            result.IapDebugBuild = DebugInfo("Build", info.transform, font);

            Fix(CreateLayoutNode("Spacer", header.transform), flexibleWidth: 1f);

            Image close = DebugChip("Close", header.transform, font, pill, 80f, 40f, 28f, true, out TMP_Text closeLabel);
            close.color = DebugInk;
            closeLabel.color = DebugCard;
            closeLabel.text = "Close";
            close.raycastTarget = true;
            result.IapDebugClose = close.gameObject.AddComponent<Button>();
            result.IapDebugClose.targetGraphic = close;
            result.IapDebugClose.transition = Selectable.Transition.None;
            close.gameObject.AddComponent<PressFeedback>();
        }

        static TMP_Text DebugInfo(string name, Transform parent, TMP_FontAsset font)
            => DebugText(name, parent, font, 26f, DebugMuted, false, TextAlignmentOptions.MidlineLeft);

        static void DebugInfoSeparator(Transform parent, TMP_FontAsset font)
            => DebugText("Dot", parent, font, 26f, DebugMuted, false, TextAlignmentOptions.Midline).text = "·";

        static void BuildDebugToolbar(Transform parent, TMP_FontAsset font, Sprite rounded, ref Result result)
        {
            // The store calls on the left wrap by group (connection, fetch, confirm, subscriptions) when one more does
            // not fit, so a group is never split and no divider is left at the end of a row.
            Image card = DebugCardImage("Toolbar", parent, rounded);
            HorizontalLayoutGroup cardRow = AddHorizontal(card.gameObject, 0f);
            cardRow.padding = new RectOffset(12, 12, 12, 12);
            cardRow.childAlignment = TextAnchor.UpperLeft;
            Fix(card, flexibleHeight: 0f); // the card takes no spare height

            GameObject calls = CreateLayoutNode("Toolbar calls", card.transform);
            AddVertical(calls, 8f);
            Fix(calls, flexibleWidth: 1f);
            GameObject flow = CreateLayoutNode("Toolbar flow", calls.transform);
            flow.AddComponent<WrapLayoutGroup>();
            Transform connection = DebugButtonGroup("Connection", flow.transform);
            Transform fetch = DebugButtonGroup("Fetch", flow.transform);
            Transform confirm = DebugButtonGroup("Confirm", flow.transform);
            Transform subscriptions = DebugButtonGroup("Subscriptions", flow.transform);

            result.IapDebugConnect = DebugAction("Connect", connection, font, rounded, "Disconnect", 80f, 22f, 26f, true);
            result.IapDebugSignIn = DebugAction("Sign in", connection, font, rounded, "Sign in", 80f, 22f, 26f, false);
            result.IapDebugStoreInfo = DebugAction("Store info", connection, font, rounded, "Store info", 80f, 22f, 26f, false);
            result.IapDebugUpdate = DebugAction("Update", connection, font, rounded, "Update", 80f, 22f, 26f, false);
            result.IapDebugFetchProducts = DebugAction("Fetch products", fetch, font, rounded, "Products", 80f, 22f, 26f, false);
            result.IapDebugFetchPurchases = DebugAction("Fetch purchases", fetch, font, rounded, "Purchases", 80f, 22f, 26f, false);
            result.IapDebugConsumeAll = DebugAction("Consume all", confirm, font, rounded, "Consume all", 80f, 22f, 26f, false);
            result.IapDebugAckAll = DebugAction("Acknowledge all", confirm, font, rounded, "Ack all", 80f, 22f, 26f, false);
            result.IapDebugManageSubs = DebugAction("Manage subscriptions", subscriptions, font, rounded, "Manage subs", 80f, 22f, 26f, false);
            result.IapDebugMonthly = DebugAction("Monthly", subscriptions, font, rounded, "Cancel monthly", 80f, 22f, 26f, false);
        }

        static void BuildDebugProducts(Transform parent, TMP_FontAsset font, Sprite rounded, Sprite pill, ref Result result)
        {
            Image card = DebugCardImage("Products card", parent, rounded);
            VerticalLayoutGroup stack = AddVertical(card.gameObject, 12f);
            stack.padding = new RectOffset(24, 24, 20, 20);
            Fix(card, flexibleWidth: 1f);

            GameObject head = CreateLayoutNode("Products header", card.transform);
            AddHorizontal(head, 12f).childAlignment = TextAnchor.MiddleLeft;
            Fix(head, height: 60f);
            DebugText("Caption", head.transform, font, 36f, DebugInk, true, TextAlignmentOptions.MidlineLeft).text = "Products";
            result.IapDebugSummary = DebugText("Summary", head.transform, font, 26f, DebugMuted, false, TextAlignmentOptions.MidlineLeft);
            Fix(CreateLayoutNode("Spacer", head.transform), flexibleWidth: 1f);
            Transform tabs = DebugTabBar("Filter tabs", head.transform, pill);
            result.IapDebugTabAll = DebugTab("All", tabs, font, pill, 56f, 24f, 26f);
            result.IapDebugTabInapp = DebugTab("Inapp", tabs, font, pill, 56f, 24f, 26f);
            result.IapDebugTabSubs = DebugTab("Subs", tabs, font, pill, 56f, 24f, 26f);
            result.IapDebugTabOwned = DebugTab("Owned", tabs, font, pill, 56f, 24f, 26f);

            GameObject columns = CreateLayoutNode("Column header", card.transform);
            AddHorizontal(columns, 16f, padLeft: 20f, padRight: 20f);
            Fix(columns, height: 40f);
            DebugText("Product", columns.transform, font, 24f, DebugMuted, true, TextAlignmentOptions.MidlineLeft, flexibleWidth: 1f).text = "Product";
            DebugText("Type", columns.transform, font, 24f, DebugMuted, true, TextAlignmentOptions.Midline, width: 160f).text = "Type";
            DebugText("Price", columns.transform, font, 24f, DebugMuted, true, TextAlignmentOptions.Midline, width: 170f).text = "Price";
            DebugText("Status", columns.transform, font, 24f, DebugMuted, true, TextAlignmentOptions.Midline, width: 180f).text = "Status";
            DebugText("Actions", columns.transform, font, 24f, DebugMuted, true, TextAlignmentOptions.Midline, width: 150f).text = "Action";

            ScrollRect rows = CreateScroll("Rows", card.transform, 6f, out result.IapDebugProducts);
            Fix(rows, flexibleHeight: 1f);

            // The row template: a 3 px frame (pink when selected) around a face that holds the cells.
            Image frame = DebugImage("Row", result.IapDebugProducts, _ring3, Color.clear);
            frame.raycastTarget = true;
            Image face = DebugImage("Face", frame.transform, _face3, DebugPage);
            RectTransform faceRect = (RectTransform)face.transform;
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = new Vector2(3f, 3f);
            faceRect.offsetMax = new Vector2(-3f, -3f);
            face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            result.IapDebugRowTemplate = frame.gameObject.AddComponent<Button>();
            result.IapDebugRowTemplate.targetGraphic = face;
            result.IapDebugRowTemplate.transition = Selectable.Transition.None;
            AddHorizontal(frame.gameObject, 16f).padding = new RectOffset(20, 20, 10, 10); // 17 inside the 3 px frame: the cells start where the column header does

            GameObject product = CreateLayoutNode("Product", frame.transform);
            AddVertical(product, 2f).childAlignment = TextAnchor.MiddleLeft;
            Fix(product, flexibleWidth: 1f);
            DebugText("Name", product.transform, font, 28f, DebugInk, true, TextAlignmentOptions.MidlineLeft).text = "name";
            DebugText("Id", product.transform, font, 24f, DebugMuted, false, TextAlignmentOptions.MidlineLeft).text = "id";
            DebugText("Type", frame.transform, font, 26f, DebugInk, false, TextAlignmentOptions.Midline, width: 160f).text = "type";
            DebugText("Price", frame.transform, font, 28f, DebugPink, true, TextAlignmentOptions.MidlineRight, width: 170f).text = "price";
            GameObject statusSlot = CreateLayoutNode("Status", frame.transform);
            AddHorizontal(statusSlot, 0f).childAlignment = TextAnchor.MiddleCenter;
            Fix(statusSlot, width: 180f);
            DebugChip("Chip", statusSlot.transform, font, pill, 38f, 14f, 24f, true, out _);
            GameObject actions = CreateLayoutNode("Actions", frame.transform);
            HorizontalLayoutGroup actionGroup = AddHorizontal(actions, 8f);
            actionGroup.childForceExpandWidth = true;
            // One action per row, named for what comes next (Buy, Consume or Ack); IapDebugPanel sets it per state.
            Fix(actions, width: 150f);
            Fix(DebugAction("Action", actions.transform, font, rounded, "Buy", 64f, 0f, 24f, false), flexibleWidth: 1f);
            frame.gameObject.SetActive(false);
        }

        static void BuildDebugDetailAndLog(Transform parent, TMP_FontAsset font, Sprite rounded, Sprite pill, ref Result result)
        {
            Image card = DebugCardImage("Detail card", parent, rounded);
            VerticalLayoutGroup stack = AddVertical(card.gameObject, 12f);
            stack.padding = new RectOffset(24, 24, 20, 20);
            // 1000 rather than the handoff's 800: with one action per row the product column has room to spare,
            // and the log wraps less.
            Fix(card, width: 1000f);

            // Selected purchase: name and status, then three rows of key value key value.
            Image detail = DebugImage("Detail", card.transform, rounded, DebugPage);
            VerticalLayoutGroup detailStack = AddVertical(detail.gameObject, 8f);
            detailStack.padding = new RectOffset(20, 20, 16, 16);
            GameObject titleRow = CreateLayoutNode("Title row", detail.transform);
            AddHorizontal(titleRow, 12f).childAlignment = TextAnchor.MiddleLeft;
            Fix(titleRow, height: 40f);
            result.IapDebugDetailName = DebugText("Name", titleRow.transform, font, 30f, DebugInk, true, TextAlignmentOptions.MidlineLeft, flexibleWidth: 1f);
            result.IapDebugDetailChip = DebugChip("Chip", titleRow.transform, font, pill, 38f, 14f, 24f, true, out result.IapDebugDetailChipText);
            result.IapDebugDetailId = DebugDetailRow(detail.transform, font, "ID", "price", out result.IapDebugDetailPrice);
            result.IapDebugDetailOrder = DebugDetailRow(detail.transform, font, "orderId", "ack", out result.IapDebugDetailAck);
            result.IapDebugDetailToken = DebugDetailRow(detail.transform, font, "token", "time", out result.IapDebugDetailTime);

            GameObject head = CreateLayoutNode("Log header", card.transform);
            AddHorizontal(head, 12f).childAlignment = TextAnchor.MiddleLeft;
            Fix(head, height: 60f);
            DebugText("Caption", head.transform, font, 32f, DebugInk, true, TextAlignmentOptions.MidlineLeft).text = "Log";
            result.IapDebugLogCount = DebugText("Count", head.transform, font, 26f, DebugMuted, false, TextAlignmentOptions.MidlineLeft);
            Fix(CreateLayoutNode("Spacer", head.transform), flexibleWidth: 1f);
            Transform tabs = DebugTabBar("Log tabs", head.transform, pill);
            result.IapDebugLogTabAll = DebugTab("All", tabs, font, pill, 52f, 20f, 24f);
            result.IapDebugLogTabAll.GetComponentInChildren<TMP_Text>().text = "All";
            result.IapDebugLogTabIssue = DebugTab("Issues", tabs, font, pill, 52f, 20f, 24f);
            result.IapDebugLogTabIssue.GetComponentInChildren<TMP_Text>().text = "Issues";
            result.IapDebugCopy = DebugAction("Copy", head.transform, font, rounded, "Copy", 60f, 20f, 26f, false);
            result.IapDebugClear = DebugAction("Clear", head.transform, font, rounded, "Clear", 60f, 20f, 26f, false);

            ScrollRect log = CreateScroll("Log", card.transform, 0f, out result.IapDebugLogContent);
            Fix(log, flexibleHeight: 1f);

            // The entry template: a hairline, then time, level badge and the message.
            GameObject entry = CreateLayoutNode("Entry", result.IapDebugLogContent);
            AddVertical(entry, 0f);
            Fix(DebugImage("Rule", entry.transform, null, DebugPage), height: 1f);
            GameObject line = CreateLayoutNode("Line", entry.transform);
            AddHorizontal(line, 12f).padding = new RectOffset(0, 0, 6, 6);
            DebugText("Time", line.transform, font, 24f, DebugMuted, false, TextAlignmentOptions.TopLeft, width: 150f).text = "00:00:00.000";
            GameObject badgeSlot = CreateLayoutNode("Level", line.transform);
            AddHorizontal(badgeSlot, 0f).childAlignment = TextAnchor.UpperLeft;
            Fix(badgeSlot, width: 72f);
            Image badge = DebugChip("Badge", badgeSlot.transform, font, pill, 34f, 0f, 22f, true, out TMP_Text badgeText);
            Fix(badge, width: 72f, height: 34f);
            badgeText.alignment = TextAlignmentOptions.Center;
            TMP_Text message = DebugText("Message", line.transform, font, 26f, DebugInk, false, TextAlignmentOptions.TopLeft, flexibleWidth: 1f);
            message.enableWordWrapping = true;
            message.overflowMode = TextOverflowModes.Overflow;
            result.IapDebugLogTemplate = entry;
            entry.SetActive(false);
        }

        static TMP_Text DebugDetailRow(Transform parent, TMP_FontAsset font, string firstKey, string secondKey, out TMP_Text secondValue)
        {
            GameObject row = CreateLayoutNode(firstKey + " row", parent);
            AddHorizontal(row, 12f).childAlignment = TextAnchor.MiddleLeft;
            Fix(row, height: 32f);
            // The first value (an id, a token: Latin, Roboto's line height fits the 32 px row) is the long one and gets
            // the wider share and an ellipsis rather than spilling into the next key. The second (price, ack, time) is
            // short and may be Korean, whose fallback glyphs are taller than the row, which an ellipsis would hide.
            DebugText("Key", row.transform, font, 24f, DebugMuted, false, TextAlignmentOptions.MidlineLeft, width: 100f).text = firstKey;
            TMP_Text first = DebugText("Value", row.transform, font, 24f, DebugInk, false, TextAlignmentOptions.MidlineLeft, flexibleWidth: 1.4f);
            DebugText("Key 2", row.transform, font, 24f, DebugMuted, false, TextAlignmentOptions.MidlineLeft, width: 90f).text = secondKey;
            secondValue = DebugText("Value 2", row.transform, font, 24f, DebugInk, false, TextAlignmentOptions.MidlineLeft, flexibleWidth: 1f);
            first.overflowMode = TextOverflowModes.Ellipsis;
            return first;
        }

        // ---- debug screen pieces ----

        static Image DebugCardImage(string name, Transform parent, Sprite rounded) => DebugImage(name, parent, rounded, DebugCard);

        static Image DebugImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject node = CreateLayoutNode(name, parent);
            Image image = node.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text DebugText(string name, Transform parent, TMP_FontAsset font, float size, Color color, bool bold,
            TextAlignmentOptions alignment, float width = -1f, float height = -1f, float flexibleWidth = -1f)
        {
            // Weight is a face of its own (Roboto Medium or Bold), not the faux bold style, which barely shows.
            TMP_FontAsset face = (bold ? _debugBold : _debugMedium) ?? font;
            TMP_Text text = CreateLayoutText(name, parent, face, size, color, alignment, width, height, flexibleWidth);
            // The design's heights are a few pixels under this font's line height, and Ellipsis would hide a line
            // that does not fit vertically; Overflow lets it spill those pixels and still draw.
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        /// <summary>
        /// A pill with a label (and an optional dot before it) that sizes itself to the label: status and info chips,
        /// the close button, the level badges.
        /// </summary>
        static Image DebugChip(string name, Transform parent, TMP_FontAsset font, Sprite pill, float height, float padX, float textSize,
            bool bold, out TMP_Text label, bool withDot = false)
        {
            Image chip = DebugImage(name, parent, pill, DebugCard);
            RoundEnds(chip, height);
            HorizontalLayoutGroup group = AddHorizontal(chip.gameObject, 10f);
            group.padding = new RectOffset((int)padX, (int)padX, 0, 0);
            group.childAlignment = TextAnchor.MiddleCenter;
            Fix(chip, height: height);
            if (withDot)
            {
                Image dot = DebugImage("Dot", chip.transform, pill, DebugForest);
                RoundEnds(dot, 14f);
                Fix(dot, width: 14f, height: 14f);
            }

            label = DebugText("Label", chip.transform, font, textSize, DebugInk, bold, TextAlignmentOptions.Midline);
            return chip;
        }

        /// <summary>
        /// An action button of the design: a 2 px rule-coloured frame around a white face, the label centred. The
        /// panel turns it primary (pink) by recolouring the frame, the face and the label.
        /// </summary>
        static Button DebugAction(string name, Transform parent, TMP_FontAsset font, Sprite rounded, string label, float height,
            float padX, float textSize, bool bold)
        {
            Image frame = DebugImage(name, parent, _ring2, DebugRule);
            frame.raycastTarget = true;
            HorizontalLayoutGroup group = AddHorizontal(frame.gameObject, 0f);
            group.padding = new RectOffset((int)padX + 2, (int)padX + 2, 0, 0);
            group.childAlignment = TextAnchor.MiddleCenter;
            Fix(frame, height: height);

            Image face = DebugImage("Face", frame.transform, _face2, DebugCard);
            RectTransform faceRect = (RectTransform)face.transform;
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = new Vector2(2f, 2f);
            faceRect.offsetMax = new Vector2(-2f, -2f);
            face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            TMP_Text text = DebugText("Label", frame.transform, font, textSize, DebugInk, bold, TextAlignmentOptions.Midline);
            text.text = label;

            Button button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            frame.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        /// <summary>
        /// Makes a pill's ends true half circles at <paramref name="height"/>. The pill sprite's slice border is its
        /// radius (32) plus one; drawn shorter than twice that, Unity would shrink only the vertical border and the
        /// ends would come out as flattened ellipses. Scaling the sprite's pixels per unit instead shrinks the border
        /// on both axes to half the height.
        /// </summary>
        static void RoundEnds(Image pill, float height)
        {
            pill.pixelsPerUnitMultiplier = 33f / (height / 2f);
        }

        static Transform DebugTabBar(string name, Transform parent, Sprite pill)
        {
            Image bar = DebugImage(name, parent, pill, DebugPage);
            RoundEnds(bar, 68f);
            HorizontalLayoutGroup group = AddHorizontal(bar.gameObject, 4f);
            group.padding = new RectOffset(6, 6, 6, 6);
            group.childAlignment = TextAnchor.MiddleLeft;
            return bar.transform;
        }

        /// <summary>
        /// A filter tab: a pill the panel fills ink when selected and leaves clear otherwise.
        /// </summary>
        static Button DebugTab(string name, Transform parent, TMP_FontAsset font, Sprite pill, float height, float padX, float textSize)
        {
            Image tab = DebugChip(name, parent, font, pill, height, padX, textSize, true, out TMP_Text label);
            tab.color = Color.clear;
            tab.raycastTarget = true;
            label.text = name;
            Button button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = tab;
            button.transition = Selectable.Transition.None;
            tab.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        /// <summary>
        /// A run of buttons that wraps as one: ten pixels between them and twenty after, so groups read apart without
        /// a divider.
        /// </summary>
        static Transform DebugButtonGroup(string name, Transform parent)
        {
            GameObject group = CreateLayoutNode(name, parent);
            AddHorizontal(group, 10f, padRight: 20f);
            return group.transform;
        }

        static void DebugDivider(Transform parent)
        {
            GameObject slot = CreateLayoutNode("Divider", parent);
            AddHorizontal(slot, 0f).childAlignment = TextAnchor.MiddleCenter;
            Fix(slot, width: 14f);
            Fix(DebugImage("Rule", slot.transform, null, DebugRule), width: 2f, height: 48f);
        }

        // ---- uGUI layout helpers. Only the IAP debug screen uses them: every game screen is placed by hand. ----

        /// <summary>
        /// An empty RectTransform under <paramref name="parent"/>; a layout group gives it its place and size.
        /// </summary>
        static GameObject CreateLayoutNode(string name, Transform parent)
        {
            GameObject node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return node;
        }

        /// <summary>
        /// A text whose place a layout group decides; the optional sizes become its LayoutElement.
        /// </summary>
        static TMP_Text CreateLayoutText(string name, Transform parent, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment, float width = -1f, float height = -1f, float flexibleWidth = -1f)
        {
            TMP_Text text = CreateText(name, parent, font, size, color, alignment, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, Vector2.zero);
            if (width >= 0f || height >= 0f || flexibleWidth >= 0f)
            {
                Fix(text, width, height, flexibleWidth);
            }

            return text;
        }

        static VerticalLayoutGroup AddVertical(GameObject node, float spacing)
        {
            VerticalLayoutGroup group = node.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.childAlignment = TextAnchor.UpperLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        /// <summary>
        /// A row of children side by side. Only a group that should fill its parent's height sets
        /// <paramref name="expandHeight"/>: a group that forces its children to expand reports a flexible height of
        /// its own and would take a share of the column's spare space meant for the scroll view.
        /// </summary>
        static HorizontalLayoutGroup AddHorizontal(GameObject node, float spacing, float padLeft = 0f, float padRight = 0f, bool expandHeight = false)
        {
            HorizontalLayoutGroup group = node.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset((int)padLeft, (int)padRight, 0, 0);
            group.childAlignment = TextAnchor.MiddleLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = expandHeight;
            return group;
        }

        /// <summary>
        /// Sizes a layout child: a negative value leaves that dimension to the group. A flexible width starts from
        /// zero and a fixed width has no minimum, so a table's header and rows shrink the same way when the window is
        /// narrower than the design and their columns stay aligned.
        /// </summary>
        static LayoutElement Fix(Component child, float width = -1f, float height = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
            => Fix(child.gameObject, width, height, flexibleWidth, flexibleHeight);

        static LayoutElement Fix(GameObject child, float width = -1f, float height = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            LayoutElement element = child.GetComponent<LayoutElement>() ?? child.AddComponent<LayoutElement>();
            if (width >= 0f)
            {
                element.preferredWidth = width;
            }
            else if (flexibleWidth >= 0f)
            {
                element.minWidth = 0f;
                element.preferredWidth = 0f;
            }

            if (height >= 0f) element.preferredHeight = height;
            // A fixed size is fixed: without an explicit 0 the group's own flexible size (a spacer inside, say)
            // would leak through and the node would grow with its parent.
            element.flexibleWidth = flexibleWidth >= 0f ? flexibleWidth : width >= 0f ? 0f : -1f;
            element.flexibleHeight = flexibleHeight >= 0f ? flexibleHeight : height >= 0f ? 0f : -1f;
            return element;
        }

        /// <summary>
        /// A vertical scroll view whose content is a vertical layout group that grows with its children. The
        /// viewport's invisible image is what takes the drag.
        /// </summary>
        static ScrollRect CreateScroll(string name, Transform parent, float spacing, out RectTransform content)
        {
            ScrollRect scroll = CreateScrollShell(name, parent, out GameObject contentNode);
            content = contentNode.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            AddVertical(contentNode, spacing);
            contentNode.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.horizontal = false;
            scroll.vertical = true;
            return scroll;
        }

        static ScrollRect CreateScrollShell(string name, Transform parent, out GameObject contentNode)
        {
            GameObject node = CreateLayoutNode(name, parent);
            ScrollRect scroll = node.AddComponent<ScrollRect>();

            GameObject viewport = CreateLayoutNode("Viewport", node.transform);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            Image catcher = viewport.AddComponent<Image>();
            catcher.color = Color.clear;
            catcher.raycastTarget = true;

            contentNode = CreateLayoutNode("Content", viewport.transform);
            RectTransform content = contentNode.GetComponent<RectTransform>();
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            scroll.content = content;
            scroll.viewport = viewportRect;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return scroll;
        }

        /// <summary>
        /// A button without the drop plate: a flat face and a left aligned label. For dense, developer facing rows
        /// where the lifted look of <see cref="CreateButton(string,Transform,TMP_FontAsset,string,Vector2,Vector2,Vector2,Color,float,TextKey)"/>
        /// would be noise, and for anything that is cloned at runtime (the plate is a sibling and would not clone).
        /// </summary>
        static Button CreateFlatButton(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, float labelSize, out TMP_Text label)
        {
            GameObject node = CreateNode(name, parent, anchor, pivot, position, size);

            Image face = node.AddComponent<Image>();
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlateSprite);
            face.type = Image.Type.Sliced;
            face.color = new Color(0.93f, 0.94f, 0.96f);

            Button button = node.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.82f, 0.84f, 0.88f);
            colors.disabledColor = new Color(0.9f, 0.9f, 0.9f, 0.5f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            label = CreateText("Label", node.transform, font, labelSize, InkColor, TextAlignmentOptions.MidlineLeft,
                Centre, new Vector2(0f, 0f), new Vector2(size.x - 24f, size.y - 8f));
            return button;
        }

        static void BuildCredits(Transform parent, TMP_FontAsset font, ref Result result)
        {
            // One card per pack in a three by three grid, rather than one block of text. As a block the list
            // was twenty eight lines and only fitted at 18 point, which a phone held at arm's length cannot
            // read. Cards cut each entry to three short lines - the pack, who made it and under which
            // licence, and what the game uses it for - so the type can be 32 and 26 point and still fit.
            //
            // The words stay in the one TextKey.Credits string, one blank-line section per card: the licence
            // test reads that string against LICENSES.md, and LocalizedText picks each card's lines out of it.
            Vector2 panelSize = new Vector2(1560f, 860f);
            GameObject root = CreateModal("Credits", parent, panelSize, font,
                TextKey.CreditsTitle, out Transform panel, out result.CreditsCloseButton);
            result.CreditsRoot = root;

            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 topLeft = new Vector2(0f, 1f);
            const int columns = 3;
            const float gap = 18f;
            Vector2 cardSize = new Vector2(472f, 186f);
            float gridWidth = columns * cardSize.x + (columns - 1) * gap;
            int cards = GameText.Get(TextKey.Credits).Split(new[] { "\n\n" }, System.StringSplitOptions.None).Length;

            // The grid starts a little under the top of the parchment and the footer button sits under it, so the
            // cards are 16 shorter than they would be with the sheet to themselves.
            int rowCount = (cards + columns - 1) / columns;
            float gridHeight = rowCount * cardSize.y + (rowCount - 1) * gap;
            float gridTop = -ParchmentTop - 18f;

            for (int i = 0; i < cards; i++)
            {
                int column = i % columns;
                int row = i / columns;
                Vector2 position = new Vector2(-gridWidth / 2f + cardSize.x / 2f + column * (cardSize.x + gap),
                    gridTop - row * (cardSize.y + gap));
                Transform face = CreateCardPlate("Credit " + i, panel, PanelSprite, new Color(0.97f, 0.97f, 0.98f),
                    position, cardSize).transform;

                const float inset = 22f;
                float width = cardSize.x - inset * 2f;
                TMP_Text name = CreateText("Pack", face, font, 32f, InkColor, TextAlignmentOptions.MidlineLeft,
                    topLeft, topLeft, new Vector2(inset, -14f), new Vector2(width, 42f));
                FitLabel(name, 26f, 32f);
                LocalizePart(name, TextKey.Credits, i, 0);

                TMP_Text maker = CreateText("Licence", face, font, 24f, MutedColor, TextAlignmentOptions.MidlineLeft,
                    topLeft, topLeft, new Vector2(inset, -58f), new Vector2(width, 32f));
                FitLabel(maker, 20f, 24f);
                LocalizePart(maker, TextKey.Credits, i, 1);

                TMP_Text use = CreateText("Use", face, font, 26f, InkColor, TextAlignmentOptions.TopLeft,
                    topLeft, topLeft, new Vector2(inset, -96f), new Vector2(width, 80f));
                use.enableWordWrapping = true;
                FitLabel(use, 22f, 26f);
                LocalizePart(use, TextKey.Credits, i, 2);
            }

            // The way to the IAP debug screen, for whoever tests the store: a quiet paper button under the cards,
            // not the green of the screen's own action. Tapping the version on the title still opens it too.
            result.CreditsIapDebugButton = CreateButton("IAP debug", panel, font, SecondarySprite, top,
                new Vector2(0f, gridTop - gridHeight - 16f - 36f), new Vector2(360f, 72f), InkColor, 30f,
                TextKey.CreditsIapDebug);
        }

        /// <summary>
        /// The licence screen: ask ONE store whether this account acquired the app, and show the answer with
        /// the raw response code next to it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This panel exists to be read as much as used. It is the one place in the sample that touches the
        /// licensing module rather than purchasing, and it is deliberately small: two buttons, a verdict and a
        /// code. What a real game does on Denied - quit, warn, restrict - is its own decision, and the sample
        /// refuses to pretend otherwise, so nothing here changes the game.
        /// </para>
        /// <para>
        /// The code line is not debug output that got left in. A licence check fails in ways the player cannot
        /// act on and the developer can (wrong key, service too old, background call), so the number is the
        /// useful part of the screen.
        /// </para>
        /// </remarks>
        static void BuildLicense(Transform parent, TMP_FontAsset font, ref Result result)
        {
            // Two constraints pull against each other here. The header plate reaches down to -156 (centre -92,
            // 128 tall), so nothing may start above about -172; and the shop settled on body 26pt / buttons 34pt
            // after two rounds of "too small to read on the phone". Widening the panel to fit both was the wrong
            // answer - a modal that fills the screen is worse than one that is merely full. The copy is short
            // instead, so large type fits in a small frame.
            GameObject root = CreateModal("License", parent, new Vector2(1180f, 680f), font,
                TextKey.LicenseTitle, out Transform panel, out result.LicenseCloseButton);
            result.LicenseRoot = root;

            Vector2 top = new Vector2(0.5f, 1f);
            const float bodyWidth = 1060f;

            TMP_Text explain = CreateText("Explain", panel, font, 28f, MutedColor, TextAlignmentOptions.Top,
                top, top, new Vector2(0f, -174f), new Vector2(bodyWidth, 76f));
            explain.enableWordWrapping = true;
            Localize(explain, TextKey.LicenseExplain);

            // The verdict, at the size of a heading: it is the answer to the only question this screen asks.
            result.LicenseStatus = CreateText("Status", panel, font, 60f, InkColor, TextAlignmentOptions.Center,
                top, top, new Vector2(0f, -264f), new Vector2(bodyWidth, 78f));
            Localize(result.LicenseStatus, TextKey.LicenseUnknown);

            // The code and the note share one slot on purpose: a check either failed (code) or answered
            // (note), never both, and giving each its own line left a hole under the verdict.
            // The code slot is two lines tall and starts where the note does: a store message after the code
            // often wraps, and a one-line slot let the second line run into the buttons. Longer still, it shrinks.
            const float detailY = -352f;
            result.LicenseCode = CreateText("Code", panel, font, 26f, NoticeColor, TextAlignmentOptions.Top,
                top, top, new Vector2(0f, detailY), new Vector2(bodyWidth, 72f));
            result.LicenseCode.enableWordWrapping = true;
            FitLabel(result.LicenseCode, 22f, 26f);
            result.LicenseCode.text = string.Empty;

            result.LicenseNote = CreateText("Note", panel, font, 26f, MutedColor, TextAlignmentOptions.Top,
                top, top, new Vector2(0f, detailY), new Vector2(bodyWidth, 44f));
            result.LicenseNote.text = string.Empty;

            Vector2 buttonSize = new Vector2(420f, 88f);
            result.LicenseQueryButton = CreateButton("Query", panel, font, PrimarySprite, top,
                new Vector2(-230f, -476f), buttonSize, PaperColor, 34f, TextKey.LicenseCheck);
            result.LicenseStrictButton = CreateButton("Strict", panel, font, SecondarySprite, top,
                new Vector2(230f, -476f), buttonSize, InkColor, 34f, TextKey.LicenseStrictCheck);

            TMP_Text hint = CreateText("Hint", panel, font, 26f, MutedColor, TextAlignmentOptions.Top,
                top, top, new Vector2(0f, -536f), new Vector2(bodyWidth, 76f));
            hint.enableWordWrapping = true;
            Localize(hint, TextKey.LicenseStrictHint);

            // Android is the only place the checker answers at all, so the editor gets a scenario picker for
            // the same reason the shop does. It is stripped from builds by the panel, not by this builder.
            result.LicenseEditorRow = CreateNode("Editor row", panel, top, Centre, new Vector2(0f, -636f),
                new Vector2(500f, 44f));
            result.LicenseScenarioButton = CreateFlatButton("Scenario", result.LicenseEditorRow.transform, font,
                Centre, Centre, Vector2.zero, new Vector2(500f, 42f), 22f, out result.LicenseScenarioLabel);
        }

        static void BuildTutorial(Transform parent, TMP_FontAsset font, ref Result result)
        {
            GameObject root = CreateStretched("Tutorial", parent);
            root.AddComponent<SafeAreaFitter>();
            result.TutorialRoot = root;

            // The whole overlay is the button. A first-time player should not have to find a target to get
            // past a screen that is telling them to tap.
            Image dim = CreateImage("Dim", root.transform, null, DimColor, new Vector2(0.5f, 0.5f),
                Vector2.zero, ReferenceResolution * 2f);
            dim.raycastTarget = true;
            result.TutorialDismissButton = dim.gameObject.AddComponent<Button>();
            result.TutorialDismissButton.targetGraphic = dim;

            Transform chip = CreateChip("Hint chip", root.transform, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 170f));
            Localize(CreateText("Hint", chip, font, 58f, PaperColor, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 130f)), TextKey.TutorialHint);
        }

        static void BuildGameOver(Transform parent, TMP_FontAsset font, ref Result result)
        {
            // What the run came to on parchment - the distance large, the record under it, then coins, balance
            // and combo in three measured columns - and what to do about it on the wood below: continue, run
            // again, or leave. Every figure's box is measured for the largest value a run can reach, so a long
            // balance cannot run into the combo.
            const float width = 1360f;
            const float bottom = 310f;
            GameObject root = CreateModal("Game Over", parent, new Vector2(width, 840f), font,
                TextKey.GameOverTitle, out Transform panel, bottom);
            result.GameOverRoot = root;

            Vector2 top = new Vector2(0.5f, 1f);
            const float inner = width - 2f * ParchmentInset;

            result.GameOverDistance = CreateText("Distance", panel, font, 110f, InkColor, TextAlignmentOptions.Center,
                top, new Vector2(0f, -200f), new Vector2(inner - 120f, 124f));
            FitLabel(result.GameOverDistance, 66f, 110f);

            result.GameOverBest = CreateText("Best", panel, font, 38f, MutedColor, TextAlignmentOptions.Center,
                top, new Vector2(0f, -290f), new Vector2(inner - 120f, 52f));
            FitLabel(result.GameOverBest, 28f, 38f);

            CreateDashes(panel, top, new Vector2(0f, -350f), inner - 120f);

            const float rowY = -424f;
            CreateImage("Coin", panel, CoinIconSprite, Color.white, top, new Vector2(-572f, rowY), new Vector2(64f, 64f));
            result.GameOverEarned = CreateText("Earned", panel, font, 40f, InkColor, TextAlignmentOptions.MidlineLeft,
                top, LeftEdge, new Vector2(-532f, rowY), new Vector2(300f, 56f));
            FitLabel(result.GameOverEarned, 28f, 40f);

            result.GameOverCoins = CreateText("Coins", panel, font, 32f, MutedColor, TextAlignmentOptions.Center,
                top, new Vector2(40f, rowY), new Vector2(360f, 52f));
            FitLabel(result.GameOverCoins, 26f, 32f);

            result.GameOverCombo = CreateText("Best combo", panel, font, 32f, MutedColor, TextAlignmentOptions.MidlineRight,
                top, RightEdge, new Vector2(576f, rowY), new Vector2(320f, 52f));
            FitLabel(result.GameOverCombo, 26f, 32f);

            // Why a continue is not on offer, when it is not, at the bottom of the parchment.
            result.GameOverNotice = CreateText("Notice", panel, font, 30f, NoticeColor, TextAlignmentOptions.Center,
                top, new Vector2(0f, -490f), new Vector2(inner - 120f, 44f));
            FitLabel(result.GameOverNotice, 26f, 30f);

            // On the wood: continue (gold, it costs coins) beside the arrow that runs again, and the way out,
            // smaller, under both.
            const float buttonY = -625f;
            result.ReviveButton = CreateButton("Revive", panel, font, AccentSprite, top, new Vector2(-346f, buttonY),
                new Vector2(460f, 110f), PaperColor, 40f, out result.ReviveLabel);
            result.RestartButton = CreateArrowButton("Restart", panel, font, top, Centre, new Vector2(204f, buttonY),
                new Vector2(560f, 110f), 44f, TextKey.Restart);
            result.GameOverTitleButton = CreateButton("To title", panel, font, SecondarySprite, top,
                new Vector2(0f, -750f), new Vector2(340f, 80f), InkColor, 34f, TextKey.GoToTitle);
        }

        /// <summary>
        /// A modal that the player dismisses: the same frame as <see cref="CreateModal(string,Transform,Vector2,TMP_FontAsset,TextKey,out Transform)"/>
        /// plus one round X button over the panel's top right corner. Every dismissable screen gets its
        /// close from here, so it is always in the same place and never competes with the buttons that act.
        /// </summary>
        static GameObject CreateModal(string name, Transform parent, Vector2 panelSize, TMP_FontAsset font,
            TextKey title, out Transform panel, out Button close, float parchmentBottom = ParchmentInset)
        {
            GameObject root = CreateModal(name, parent, panelSize, font, title, out panel, parchmentBottom);

            // A red disc nailed over the board's top right corner, clear of the title sign in the middle. It
            // stands 14 above the edge - less than the sign's own overhang - so it never makes the popup taller.
            close = CreateRoundButton("Close", panel, new Vector2(1f, 1f), Centre, new Vector2(-30f, -40f),
                CloseSprite);

            // A tap on the dim around the panel closes it too, by way of the same button.
            Image dim = root.transform.Find("Dim").GetComponent<Image>();
            Button dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.targetGraphic = dim;
            dimButton.transition = Selectable.Transition.None;
            TapOutsideToClose outside = dim.gameObject.AddComponent<TapOutsideToClose>();
            SceneRig.Wire(outside, ("close", close));
            return root;
        }

        /// <summary>
        /// The frame every popup shares: the dim, the board and its shadow, the grain, the parchment and the
        /// title sign, fitted to the safe area.
        /// </summary>
        /// <param name="name">name of the root object</param>
        /// <param name="parent">canvas the popup is built on</param>
        /// <param name="panelSize">size of the board, in reference units</param>
        /// <param name="font">font for the title</param>
        /// <param name="title">text key for the title sign</param>
        /// <param name="panel">the board, which the popup's contents are built on</param>
        /// <param name="parchmentBottom">where the parchment stops above the board's bottom edge, or <see cref="NoParchment"/> for a board that lays out its own</param>
        /// <returns>
        /// The popup's root object, for the screen controller to show and hide.
        /// </returns>
        /// <remarks>
        /// A popup whose buttons act on what it says leaves them on the wood below the parchment: what the
        /// popup says, then what to do. A panel too tall or too wide for the smallest screen is logged as an
        /// error, so the fault shows up when the scene is built rather than only on a device.
        /// </remarks>
        static GameObject CreateModal(string name, Transform parent, Vector2 panelSize, TMP_FontAsset font,
            TextKey title, out Transform panel, float parchmentBottom = ParchmentInset)
        {
            // The sign rides as far over the top edge as the shortest screen allows this panel (it is centred,
            // so the overhang counts twice): the full amount for most popups, less for the tallest.
            float overhang = Mathf.Min(HeaderOverhang, (ShortestHeight - panelSize.y) * 0.5f);
            GameObject root = CreateStretched(name, parent);

            // Landscape puts a notch on the left or the right rather than the top, so a modal is fitted
            // to the safe area as well - the panel is centred inside what the device actually shows.
            root.AddComponent<SafeAreaFitter>();

            // A panel that outgrows what the shortest screen hands back is clipped top and bottom, and the
            // only place that shows up is a device. Saying so here turns a silent layout fault into a
            // failed build of the scene.
            if (panelSize.y + 2f * Mathf.Max(overhang, CloseOverhang) > ShortestHeight)
            {
                Debug.LogError("[Sample] The " + name + " panel is " + panelSize.y + " tall and its title "
                               + "stands " + overhang + " above it, which is more "
                               + "than the " + ShortestHeight + " a 21 by 9 screen gives back. It will be "
                               + "clipped.");
            }

            if (panelSize.x > NarrowestWidth)
            {
                Debug.LogError("[Sample] The " + name + " panel is " + panelSize.x + " wide, which is more "
                               + "than the " + NarrowestWidth + " a 4 by 3 tablet gives back. It will be "
                               + "clipped.");
            }

            // The dim is the one image here that takes taps: without it a button on the screen behind the
            // panel is still reachable through the darkened area.
            CreateImage("Dim", root.transform, null, DimColor, new Vector2(0.5f, 0.5f), Vector2.zero,
                ReferenceResolution * 2f).raycastTarget = true;

            // The board's own silhouette, darkened and dropped, so it reads as hanging in front of the game.
            Image shadow = CreateImage("Shadow", root.transform, BoardSprite, ShadowColor,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), panelSize);
            shadow.type = Image.Type.Sliced;
            shadow.raycastTarget = false;

            GameObject panelObject = CreateNode("Panel", root.transform, new Vector2(0.5f, 0.5f),
                Vector2.zero, panelSize);
            Image panelImage = panelObject.AddComponent<Image>();
            panelImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BoardSprite);
            panelImage.type = Image.Type.Sliced;
            panelImage.color = Color.white;

            // Grain across the board, inset past the rounded corners so no line runs off the wood.
            Image grain = CreateImage("Grain", panelObject.transform, GrainSprite, Color.white, Centre, Vector2.zero,
                Vector2.zero);
            grain.type = Image.Type.Tiled;
            Span(grain.rectTransform, Vector2.zero, Vector2.one, new Vector2(-2f * BoardGrainInset, -2f * BoardGrainInset));

            // What the popup says sits on parchment pinned inside the board, below the title sign.
            if (parchmentBottom >= 0f)
            {
                Image parchment = CreateImage("Parchment", panelObject.transform, PanelSprite, Color.white, Centre,
                    Vector2.zero, Vector2.zero);
                parchment.type = Image.Type.Sliced;
                RectTransform sheet = parchment.rectTransform;
                sheet.anchorMin = Vector2.zero;
                sheet.anchorMax = Vector2.one;
                sheet.offsetMin = new Vector2(ParchmentInset, parchmentBottom);
                sheet.offsetMax = new Vector2(-ParchmentInset, -ParchmentTop);
            }

            // The title is a small sign nailed over the board's top edge rather than a bar across it, so the
            // popup reads as one board with a name on it.
            float signWidth = Mathf.Min(SignWidth, panelSize.x - 280f);
            Transform header = CreatePlate("Header", panelObject.transform, HeaderSprite,
                new Vector2(0.5f, 1f), new Vector2(0f, overhang - HeaderHeight / 2f),
                new Vector2(signWidth, HeaderHeight));

            TMP_Text titleText = CreateText("Title", header, font, 62f, CreamColor, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(signWidth - 56f, 90f));
            titleText.fontSharedMaterial = woodLabel;
            FitLabel(titleText, 40f, 62f);
            Localize(titleText, title);

            PopupIntro intro = root.AddComponent<PopupIntro>();
            SceneRig.Wire(intro, ("dim", root.transform.Find("Dim").GetComponent<Image>()));
            SceneRig.WireArray(intro, "parts", panelObject.transform, shadow.rectTransform);

            panel = panelObject.transform;
            return root;
        }

        /// <summary>
        /// A plate of colour with its own drop shadow: a header, or the name on the title.
        /// </summary>
        static Transform CreatePlate(string name, Transform parent, string spritePath, Vector2 anchor,
            Vector2 position, Vector2 size)
        {
            return CreatePlate(name, parent, spritePath, anchor, Centre, position, size);
        }

        /// <summary>
        /// A plate whose <paramref name="pivot"/> is the point placed at <paramref name="position"/>.
        /// </summary>
        static Transform CreatePlate(string name, Transform parent, string spritePath, Vector2 anchor,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            Image shadow = CreateImage(name + " shadow", parent, spritePath, ShadowColor, anchor, pivot,
                position + Vector2.down * ButtonLift, size);
            shadow.type = Image.Type.Sliced;
            shadow.raycastTarget = false;

            Image plate = CreateImage(name, parent, spritePath, Color.white, anchor, pivot, position, size);
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;

            return plate.transform;
        }

        /// <summary>
        /// A dark translucent pill for a readout that has to stay legible over any sky.
        /// </summary>
        static Transform CreateChip(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size)
        {
            return CreateChip(name, parent, anchor, Centre, position, size);
        }

        /// <summary>
        /// A chip whose <paramref name="pivot"/> is the point placed at <paramref name="position"/>, for
        /// one hung off a corner of the screen rather than centred on a point.
        /// </summary>
        static Transform CreateChip(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            Image chip = CreateImage(name, parent, PlateSprite, ChipColor, anchor, pivot, position, size);
            chip.type = Image.Type.Sliced;
            chip.raycastTarget = false;
            return chip.transform;
        }

        static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string spritePath,
            Vector2 anchor, Vector2 position, Vector2 size, Color labelColor, float labelSize,
            TextKey label)
        {
            return CreateButton(name, parent, font, spritePath, anchor, Centre, position, size,
                labelColor, labelSize, label);
        }

        static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string spritePath,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color labelColor,
            float labelSize, TextKey label)
        {
            Button button = CreateButton(name, parent, font, spritePath, anchor, pivot, position, size,
                labelColor, labelSize, out TMP_Text text);
            Localize(text, label);
            return button;
        }

        static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string spritePath,
            Vector2 anchor, Vector2 position, Vector2 size, Color labelColor, float labelSize,
            out TMP_Text label)
        {
            return CreateButton(name, parent, font, spritePath, anchor, Centre, position, size,
                labelColor, labelSize, out label);
        }

        static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string spritePath,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color labelColor,
            float labelSize, out TMP_Text label)
        {
            // The plate is a sibling rather than a child so that the face can be moved onto it without
            // dragging it along, which is what a press looks like.
            // The kit's own ink plate, the same shape as every face, so a press drops the face onto it.
            Image plate = CreateImage(name + " plate", parent, ButtonPlateSprite, Color.white, anchor, pivot,
                position + Vector2.down * ButtonLift, size);
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;

            GameObject node = CreateNode(name, parent, anchor, pivot, position, size);

            Image face = node.AddComponent<Image>();
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            face.type = Image.Type.Sliced;

            Button button = node.AddComponent<Button>();
            button.targetGraphic = face;

            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f);
            colors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.6f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            node.AddComponent<ButtonPress>();

            label = CreateText("Label", node.transform, font, labelSize, labelColor,
                TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f),
                new Vector2(size.x - 28f, size.y - 16f));

            // White words on the painted buttons are edged in the wood's ink; dark words on parchment need no edge.
            if (labelColor == PaperColor)
            {
                label.fontSharedMaterial = woodLabel;
            }

            // A translated word or a price can be longer than the button was drawn for.
            FitLabel(label, Mathf.Min(labelSize, Mathf.Max(labelSize * 0.6f, MinimumButtonLabel)), labelSize);
            return button;
        }

        /// <summary>
        /// The arrow signpost: the button that starts a run (title, game over). It is a nine-sliced sign whose
        /// top and bottom borders are the whole height, so the tip's two slopes are never stretched apart;
        /// the sign is sized by scaling those borders to the height asked for.
        /// </summary>
        static Button CreateArrowButton(string name, Transform parent, TMP_FontAsset font, Vector2 anchor,
            Vector2 pivot, Vector2 position, Vector2 size, float labelSize, TextKey label)
        {
            float scale = ArrowNativeHeight / size.y;

            Image plate = CreateImage(name + " plate", parent, ArrowPlateSprite, Color.white, anchor, pivot,
                position + Vector2.down * ButtonLift, size);
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = scale;
            plate.raycastTarget = false;

            GameObject node = CreateNode(name, parent, anchor, pivot, position, size);
            Image face = node.AddComponent<Image>();
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowSprite);
            face.type = Image.Type.Sliced;
            face.pixelsPerUnitMultiplier = scale;

            Button button = node.AddComponent<Button>();
            button.targetGraphic = face;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f);
            colors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.6f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            node.AddComponent<ButtonPress>();

            // The label is centred on the sign's body, not on the whole shape: the tip takes half the height.
            float tip = size.y * 0.5f;
            TMP_Text text = CreateText("Label", node.transform, font, labelSize, PaperColor, TextAlignmentOptions.Center,
                Centre, new Vector2(-tip * 0.5f, 2f), new Vector2(size.x - tip - 48f, size.y - 24f));
            text.fontSharedMaterial = woodLabel;
            FitLabel(text, Mathf.Max(labelSize * 0.6f, MinimumButtonLabel), labelSize);
            Localize(text, label);
            return button;
        }

        /// <summary>
        /// A dashed rule across parchment, where a thin grey divider used to be.
        /// </summary>
        static void CreateDashes(Transform parent, Vector2 anchor, Vector2 position, float width)
        {
            Image dashes = CreateImage("Divider", parent, DashSprite, Color.white, anchor, position,
                new Vector2(width, 4f));
            dashes.type = Image.Type.Tiled;
        }

        static Button CreateRoundButton(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 position, string faceSprite = RoundSprite)
        {
            Vector2 size = new Vector2(112f, 112f);

            Image plate = CreateImage(name + " plate", parent, faceSprite, ShadowColor, anchor, pivot,
                position + Vector2.down * ButtonLift, size);
            plate.raycastTarget = false;

            GameObject node = CreateNode(name, parent, anchor, pivot, position, size);

            Image face = node.AddComponent<Image>();
            face.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(faceSprite);

            Button button = node.AddComponent<Button>();
            button.targetGraphic = face;
            node.AddComponent<ButtonPress>();

            return button;
        }

        /// <summary>
        /// A volume slider, built the way Unity's own slider is built.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The structure here is not decoration, it is the contract the Slider component drives. Slider
        /// moves its fill by writing the fill's *anchors* and never touches its size, so a fill that
        /// carries a width of its own ends up that width plus however far the anchors have been spread:
        /// at four fifths volume a 520 wide fill on a 520 wide track drew 936 wide and ran out of the
        /// panel, across the label on one side and over the buttons behind it on the other. It is the
        /// fill area that is sized; the fill inside it stretches to its anchors and carries only the
        /// handle's width as padding.
        /// </para>
        /// <para>
        /// The fill area and the slide area are both inset by one handle width, which is what keeps the
        /// handle's own body inside the track at either end rather than hanging off it.
        /// </para>
        /// <para>
        /// The UI pack's own slider art is not used. Its track is drawn as a thin groove with round stoppers
        /// at each end inside a sprite sixteen pixels tall, so at the height this needs to be the stoppers
        /// swell into circles and the bar between them stays thin - it reads as a bone rather than as a
        /// slider. The wood kit's chip is made to stretch, so the track and the fill are cut from that
        /// instead, and the handle is the kit's knob. The slider then looks like the rest of the screen,
        /// which the pack's own parts did not.
        /// </para>
        /// <para>
        /// The slider carries its own invisible hit area, and that is not optional. Images built here are
        /// decoration by default and take no taps, which for a track and a fill is right - but a slider
        /// made entirely of them receives nothing at all and cannot be dragged. Every other control in
        /// this file happens to escape that because its own graphic is added directly. The hit area is
        /// also what makes the slider a reasonable size to hit: the track is worth a fifth of an inch on
        /// a phone, and a finger is not.
        /// </para>
        /// </remarks>
        static Slider CreateSlider(string name, Transform parent, Vector2 anchor, Vector2 position)
        {
            const float sliderWidth = 520f;

            // The band a finger may land in. Forty eight density pixels is the smallest target a phone
            // should offer and the track alone is less than half of that.
            const float touchHeight = 112f;

            const float trackHeight = 28f;
            const float handleWidth = 48f;

            GameObject node = CreateNode(name, parent, anchor, position,
                new Vector2(sliderWidth, touchHeight));
            Slider slider = node.AddComponent<Slider>();

            // Invisible, and the only thing here that takes a tap. It sits on the slider's own object, so
            // a press anywhere across the band reaches the slider directly.
            Image hitArea = node.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;

            Image track = CreateImage("Track", node.transform, ChipSprite, TrackColor,
                Centre, Vector2.zero, new Vector2(sliderWidth, trackHeight));
            track.type = Image.Type.Sliced;

            RectTransform fillArea = CreateSpan("Fill Area", node.transform,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-handleWidth, trackHeight));

            Image fill = CreateImage("Fill", fillArea, ChipSprite, FillColor,
                Centre, Vector2.zero, Vector2.zero);
            fill.type = Image.Type.Sliced;
            Span(fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(handleWidth, 0f));

            // Held to the handle's own size rather than stretched down the whole touch band, or the knob
            // comes out as a tall capsule.
            RectTransform handleArea = CreateSpan("Handle Slide Area", node.transform,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-handleWidth, handleWidth));

            Image handle = CreateImage("Handle", handleArea, KnobSprite, Color.white,
                Centre, Vector2.zero, Vector2.zero);
            Span(handle.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(handleWidth, 0f));

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            return slider;
        }

        /// <summary>
        /// A rect that stretches between two anchors, sized relative to what it stretches over.
        /// </summary>
        static RectTransform CreateSpan(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 sizeDelta)
        {
            GameObject node = new GameObject(name);
            RectTransform rect = node.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            Span(rect, anchorMin, anchorMax, sizeDelta);
            return rect;
        }

        static void Span(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = Centre;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = sizeDelta;
        }

        static Toggle CreateToggle(string name, Transform parent, Vector2 anchor, Vector2 position)
        {
            GameObject node = CreateNode(name, parent, anchor, position, new Vector2(80f, 80f));
            Toggle toggle = node.AddComponent<Toggle>();

            Image box = node.AddComponent<Image>();
            box.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CheckBoxSprite);
            box.type = Image.Type.Sliced;

            Image mark = CreateImage("Checkmark", node.transform, CheckMarkSprite,
                new Color(0.26f, 0.54f, 0.3f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(56f, 56f));

            toggle.targetGraphic = box;
            toggle.graphic = mark;
            return toggle;
        }

        /// <summary>
        /// Marks a label as carrying one line of localised text, and fills it in now so the scene reads
        /// correctly when it is opened in the editor.
        /// </summary>
        static TMP_Text Localize(TMP_Text text, TextKey key)
        {
            LocalizedText localized = text.gameObject.AddComponent<LocalizedText>();
            SerializedObject serialized = new SerializedObject(localized);
            serialized.FindProperty("key").enumValueIndex = (int)key;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            text.text = GameText.Get(key);
            return text;
        }

        /// <summary>
        /// <see cref="Localize"/> for one line of one section of a long text (see <see cref="LocalizedText.Part"/>).
        /// </summary>
        static TMP_Text LocalizePart(TMP_Text text, TextKey key, int section, int line)
        {
            LocalizedText localized = text.gameObject.AddComponent<LocalizedText>();
            SerializedObject serialized = new SerializedObject(localized);
            serialized.FindProperty("key").enumValueIndex = (int)key;
            serialized.FindProperty("section").intValue = section;
            serialized.FindProperty("line").intValue = line;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            text.text = LocalizedText.Part(GameText.Get(key), section, line);
            return text;
        }

        static GameObject CreateStretched(string name, Transform parent)
        {
            GameObject node = new GameObject(name);
            RectTransform rect = node.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return node;
        }

        static GameObject CreateNode(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size)
        {
            return CreateNode(name, parent, anchor, Centre, position, size);
        }

        /// <summary>
        /// A rect whose <paramref name="pivot"/> is the point placed at <paramref name="position"/>.
        /// </summary>
        /// <remarks>
        /// The pivot matters for anything that has to sit inside something else. A right aligned readout
        /// with a centred pivot puts half of its box past the edge it was measured from, which is exactly
        /// how the coin readout ended up hanging off the side of the screen: the offset was read as "the
        /// right edge sits here" when it meant "the middle sits here". Giving the pivot explicitly makes
        /// the offset an inset from the named corner and nothing else.
        /// </remarks>
        static GameObject CreateNode(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            GameObject node = new GameObject(name);
            RectTransform rect = node.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return node;
        }

        static Image CreateImage(string name, Transform parent, string spritePath, Color color,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            return CreateImage(name, parent, spritePath, color, anchor, Centre, position, size);
        }

        static Image CreateImage(string name, Transform parent, string spritePath, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject node = CreateNode(name, parent, anchor, pivot, position, size);
            Image image = node.AddComponent<Image>();
            // Images here are decoration by default. The two that have to take taps - a modal's dim and
            // the tutorial overlay - say so at their call site.
            image.color = color;
            image.raycastTarget = false;

            if (spritePath != null)
            {
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            }

            return image;
        }

        static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions alignment, Vector2 anchor, Vector2 position, Vector2 bounds)
        {
            return CreateText(name, parent, font, size, color, alignment, anchor, Centre, position, bounds);
        }

        static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions alignment, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 bounds)
        {
            GameObject node = CreateNode(name, parent, anchor, pivot, position, bounds);
            TextMeshProUGUI text = node.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
