using Sample.Game.Economy;
using TMPro;
using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// Shows the coin chain while it is worth something, and gets out of the way when it is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It sits down the left edge rather than along the top. The character runs at just over a quarter of
    /// the way across, so the player's eye is already there; the top of the screen is where they have to
    /// look away to. A counter that has to be looked for is a counter that is read after the chain it was
    /// reporting has ended.
    /// </para>
    /// <para>
    /// Nothing is shown below the first multiplier. A short chain is what simply running forward produces,
    /// and a number that is always on the screen stops being a number that means something happened.
    /// </para>
    /// <para>
    /// The colour is the multiplier, not the count. Three steps, three colours, and the player learns what
    /// orange is worth without ever being told a number.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ComboCounter : MonoBehaviour
    {
        [SerializeField] ComboTracker combo;
        [SerializeField] RectTransform group;

        [Tooltip("Fades the whole counter, label included, rather than each text separately.")]
        [SerializeField] CanvasGroup fade;

        [SerializeField] TMP_Text countText;
        [SerializeField] TMP_Text multiplierText;

        [Tooltip("How far the counter swells when the multiplier steps up.")]
        [SerializeField, Range(1f, 1.8f)] float stepScale = 1.4f;

        [SerializeField, Min(0.05f)] float stepDuration = 0.18f;

        [Tooltip("How long the counter takes to drop away once the chain is gone.")]
        [SerializeField, Min(0.05f)] float leaveDuration = 0.3f;

        [SerializeField] Color tier1 = Color.white;
        [SerializeField] Color tier2 = new Color(1f, 0.69f, 0.23f);
        [SerializeField] Color tier3 = new Color(1f, 0.35f, 0.24f);

        [Tooltip("The multiplier, which never changes colour so that the count's change is the signal.")]
        [SerializeField] Color multiplierColour = new Color(1f, 0.84f, 0.35f);

        readonly NumberText countNumber = new NumberText();
        readonly NumberText multiplierNumber = new NumberText();

        float shownMultiplier = 1f;
        float popRemaining;
        float leaveRemaining;
        Vector2 restPosition;
        bool up;

        void Awake()
        {
            restPosition = group.anchoredPosition;
            group.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            combo.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            combo.Changed -= Refresh;
        }

        void Refresh()
        {
            float multiplier = combo.Multiplier;

            if (multiplier <= 1f)
            {
                if (up)
                {
                    // Dropped rather than switched off, so the end of a chain is something the player sees
                    // happen instead of something they notice has already happened.
                    up = false;
                    leaveRemaining = leaveDuration;
                }

                return;
            }

            if (!up)
            {
                up = true;

                // Put back whatever a leave that was still running had taken away. A chain that starts
                // again inside the three tenths of a second the last one takes to drop would otherwise
                // come back part way faded and stay there - and the label, which does not fade, would be
                // the only part of the counter on the screen.
                leaveRemaining = 0f;
                group.gameObject.SetActive(true);
                group.anchoredPosition = restPosition;
                group.localScale = Vector3.one;
                fade.alpha = 1f;
            }

            countNumber.Apply(countText, combo.Count, null);
            multiplierNumber.ApplyTenths(multiplierText, Mathf.RoundToInt(multiplier * 10f), "×", null);

            // Only the count changes colour. Painting both the same made the two numbers one block of
            // one colour, and a player reading it fast has to tell which is the chain and which is what
            // the chain is worth.
            countText.color = multiplier >= 3f ? tier3 : multiplier >= 2f ? tier2 : tier1;
            multiplierText.color = multiplierColour;

            if (!Mathf.Approximately(multiplier, shownMultiplier))
            {
                shownMultiplier = multiplier;
                popRemaining = stepDuration;
            }
        }

        void Update()
        {
            if (popRemaining > 0f)
            {
                popRemaining -= Time.unscaledDeltaTime;
                float progress = 1f - Mathf.Clamp01(popRemaining / stepDuration);
                group.localScale = Vector3.one * Mathf.Lerp(stepScale, 1f, progress);
            }

            if (leaveRemaining <= 0f)
            {
                return;
            }

            leaveRemaining -= Time.unscaledDeltaTime;
            float gone = 1f - Mathf.Clamp01(leaveRemaining / leaveDuration);

            group.anchoredPosition = restPosition + Vector2.down * (gone * 90f);
            fade.alpha = 1f - gone;

            if (leaveRemaining > 0f)
            {
                return;
            }

            group.gameObject.SetActive(false);
            group.anchoredPosition = restPosition;
            group.localScale = Vector3.one;
            fade.alpha = 1f;
            shownMultiplier = 1f;
        }
    }
}
