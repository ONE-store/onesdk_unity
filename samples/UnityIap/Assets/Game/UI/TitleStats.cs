using System.Collections;
using Sample.Game.Core;
using Sample.Game.Economy;
using TMPro;
using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// The record and the coin balance, shown on the title screen.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A player coming back to the game wants to know what they are beating and what they can afford
    /// before they start, not after they die. The figures are read when the screen appears rather than
    /// every frame; the one thing that can change them while the title is up is a coin pack arriving,
    /// which rolls the balance up rather than snapping it.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class TitleStats : MonoBehaviour
    {
        [SerializeField] CoinWallet wallet;
        [SerializeField] TMP_Text bestText;
        [SerializeField] TMP_Text coinText;

        int shown;

        void OnEnable()
        {
            shown = wallet.Balance;
            Write();
            wallet.BalanceChanged += OnBalanceChanged;
            // The title stays up under the settings screen, whose language button can switch the words.
            GameText.LanguageChanged += Write;
        }

        void OnDisable()
        {
            wallet.BalanceChanged -= OnBalanceChanged;
            GameText.LanguageChanged -= Write;
        }

        void Write()
        {
            bestText.text = string.Format(GameText.Get(TextKey.BestFormat), GameSave.BestDistanceMetres);
            coinText.text = string.Format(GameText.Get(TextKey.CoinBalanceFormat), shown);
        }

        void OnBalanceChanged(int balance)
        {
            StopAllCoroutines();
            StartCoroutine(Roll(shown, balance));
        }

        IEnumerator Roll(int from, int to)
        {
            const float seconds = 0.6f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                shown = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                coinText.text = string.Format(GameText.Get(TextKey.CoinBalanceFormat), shown);
                yield return null;
            }

            shown = to;
            coinText.text = string.Format(GameText.Get(TextKey.CoinBalanceFormat), shown);
        }
    }
}
