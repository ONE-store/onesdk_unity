using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
using TMPro;
using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// The readouts shown while running: how far, how fast, and the coins.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two of these are on the screen the player is reading the level through, and one is not. Distance
    /// and the balance sit along the top, where the camera leaves sky because it frames the ground in the
    /// lower fifth. Speed is on the pause panel: it creeps up over a whole run and never asks for a
    /// decision, which is not worth a permanent place in front of the level.
    /// </para>
    /// <para>
    /// They carry no plate behind them any more. A plate has to be as wide as the longest string it will
    /// ever hold, so at the value it shows most of the time it is a rectangle of empty sky, and a half
    /// transparent one over a sky that is bright in one place and dark in another reads as a smudge in
    /// both. An outline separates the glyph from what is behind it and costs the width of the glyph.
    /// </para>
    /// <para>
    /// This component sits on the canvas rather than on the HUD it fills in. A component on a hidden
    /// object stops receiving events, and the HUD is hidden on the title and on the game over screen,
    /// which is exactly when the run has to be set up and read back. The speed readout it writes to is
    /// hidden most of the time for the same reason, which is harmless: writing to a text on an inactive
    /// object is allowed, and it is already up to date whenever the panel is shown.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class RunHud : MonoBehaviour
    {
        [SerializeField] RunDirector director;

        [Tooltip("Only to name the place the run is passing through.")]
        [SerializeField] StageDirector stage;
        [SerializeField] CoinWallet wallet;

        [Header("Readouts")]
        [SerializeField] TMP_Text distanceText;
        [SerializeField] TMP_Text speedText;
        [SerializeField] TMP_Text coinText;
        [SerializeField] TMP_Text stageText;

        [Tooltip("How much the coin readout swells when a coin is picked up.")]
        [SerializeField, Range(1f, 1.6f)] float coinPopScale = 1.3f;

        [SerializeField, Min(0.05f)] float coinPopDuration = 0.16f;

        readonly NumberText distanceNumber = new NumberText();
        readonly NumberText speedNumber = new NumberText();
        readonly NumberText coinNumber = new NumberText();

        int lastBalance;
        TextKey shownStage = (TextKey)(-1);
        float popRemaining;

        void OnEnable()
        {
            lastBalance = wallet.Balance;
            ((ICoinWallet)wallet).BalanceChanged += ShowBalance;

            ShowBalance(wallet.Balance);
        }

        void OnDisable()
        {
            ((ICoinWallet)wallet).BalanceChanged -= ShowBalance;
        }

        void Update()
        {
            // Every readout skips the work when its number has not changed, so a frame where nothing moved
            // costs nothing.
            distanceNumber.Apply(distanceText, Mathf.FloorToInt(director.DistanceMetres), " m");

            // Quantised to tenths before it gets to the readout, so the number is rebuilt when the digit
            // changes rather than on every frame the difficulty is blending.
            speedNumber.ApplyTenths(speedText, Mathf.RoundToInt(director.SpeedMultiplier * 10f), "×",
                null);

            UpdatePop();
        }

        /// <summary>
        /// The place is read after every Update has run, not during them.
        /// </summary>
        /// <remarks>
        /// <para>
        /// StageDirector answers once per frame and caches it, and the first caller of the frame decides
        /// what that answer is. Asking during Update puts this readout in a race with the run director
        /// that produces the distance the answer is derived from - and if this one wins, the whole frame
        /// gets last frame's place, including the background and the chunk the streamer picks.
        /// </para>
        /// <para>
        /// Several readers already ask during Update with no order between them, so any further reader has
        /// to be a late one.
        /// </para>
        /// </remarks>
        void LateUpdate()
        {
            ShowStage();
        }

        /// <summary>
        /// Names the place the run is in, and says nothing while it is between two.
        /// </summary>
        /// <remarks>
        /// Written only when the answer changes, because this is a string lookup rather than a number
        /// and doing it every frame would allocate one every frame.
        /// </remarks>
        void ShowStage()
        {
            if (stage == null || stage.Current == null)
            {
                return;
            }

            TextKey name = stage.Current.DisplayName;
            if (name == shownStage)
            {
                return;
            }

            shownStage = name;
            stageText.text = GameText.Get(name);
        }

        void ShowBalance(int balance)
        {
            coinNumber.Apply(coinText, balance, null);

            // Only a gain is worth celebrating; paying for a revive should not look like a reward.
            if (balance > lastBalance)
            {
                popRemaining = coinPopDuration;
            }

            lastBalance = balance;
        }

        void UpdatePop()
        {
            if (popRemaining <= 0f)
            {
                return;
            }

            // Unscaled, so a coin taken on the frame a pause begins still finishes its bounce.
            popRemaining -= Time.unscaledDeltaTime;
            float progress = 1f - Mathf.Clamp01(popRemaining / coinPopDuration);
            float scale = Mathf.Lerp(coinPopScale, 1f, progress);

            coinText.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
