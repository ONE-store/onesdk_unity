using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// The screen shown when a run ends, and the only place the revive offer is drawn.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This panel renders whatever <see cref="ReviveFlow.DescribeOffer"/> returns and decides nothing of
    /// its own. Whether a revive is possible, what it costs and what to say when it is not are all
    /// answered in one place, so there is a single spot to change when that answer changes.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class GameOverPanel : MonoBehaviour
    {
        [SerializeField] RunSession session;
        [SerializeField] ReviveFlow revive;
        [SerializeField] CoinWallet wallet;
        [SerializeField] ComboTracker combo;

        [SerializeField] GameObject root;
        [SerializeField] TMP_Text distanceText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] TMP_Text coinText;
        [SerializeField] TMP_Text earnedText;
        [SerializeField] TMP_Text comboText;
        [SerializeField] TMP_Text noticeText;

        [SerializeField] Button reviveButton;
        [SerializeField] TMP_Text reviveLabel;
        [SerializeField] Button restartButton;
        [SerializeField] Button titleButton;

        void Awake()
        {
            root.SetActive(false);
            reviveButton.onClick.AddListener(OnRevivePressed);
            restartButton.onClick.AddListener(OnRestartPressed);
            titleButton.onClick.AddListener(session.GoToTitle);
        }

        void OnEnable()
        {
            session.Died += Show;
            session.Resumed += Hide;
            session.TitleEntered += Hide;
        }

        void OnDisable()
        {
            session.Died -= Show;
            session.Resumed -= Hide;
            session.TitleEntered -= Hide;
        }

        void Show()
        {
            root.SetActive(true);

            distanceText.text = string.Format(GameText.Get(TextKey.DistanceFormat), session.LastDistanceMetres);
            bestText.text = string.Format(GameText.Get(TextKey.BestFormat), GameSave.BestDistanceMetres);
            earnedText.text = string.Format(GameText.Get(TextKey.CoinsEarnedFormat), wallet.EarnedThisRun);
            coinText.text = string.Format(GameText.Get(TextKey.CoinBalanceFormat), wallet.Balance);

            // Read here rather than written when the chain broke: the run's best is the one to beat, and
            // the record only moves when the run is actually over.
            if (combo.BestThisRun > GameSave.BestCombo)
            {
                GameSave.BestCombo = combo.BestThisRun;
            }

            comboText.text = GameText.Get(TextKey.BestCombo) + " " + combo.BestThisRun
                             + " / " + GameSave.BestCombo;

            ReviveFlow.Offer offer = revive.DescribeOffer();
            reviveLabel.text = string.Format(GameText.Get(TextKey.ReviveFormat), offer.Cost);
            reviveButton.interactable = offer.Available;

            noticeText.text = offer.UnavailableReason ?? string.Empty;
            noticeText.gameObject.SetActive(offer.UnavailableReason != null);
        }

        void Hide()
        {
            root.SetActive(false);
        }

        void OnRevivePressed()
        {
            // The button is already disabled when the offer cannot be taken, so a press that fails here
            // means the balance changed underneath the screen; redrawing shows the player why.
            if (!revive.TryRevive())
            {
                Show();
            }
        }

        void OnRestartPressed()
        {
            session.Restart();
        }
    }
}
