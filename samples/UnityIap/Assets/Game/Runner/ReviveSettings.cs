using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// What a revive costs and how forgiving it is.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </remarks>
    [CreateAssetMenu(fileName = "ReviveSettings", menuName = "Sample/Revive Settings")]
    public sealed class ReviveSettings : ScriptableObject
    {
        [Tooltip("Cost of each revive within one run. The length of this list is also how many revives a " +
                 "run allows.")]
        [SerializeField] int[] costs = { 300, 600, 1200 };

        [Tooltip("How long the character cannot be hurt after coming back.")]
        [SerializeField, Min(0f)] float invulnerabilitySeconds = 1.5f;

        [Tooltip("Hazards within this distance of the revive point are taken out of play, so the player " +
                 "does not die again on the thing they just paid to survive.")]
        [SerializeField, Min(1f)] float clearRadius = 6f;

        public int MaxRevivesPerRun => costs.Length;
        public float InvulnerabilitySeconds => invulnerabilitySeconds;
        public float ClearRadius => clearRadius;

        /// <summary>
        /// Returns the price of the revive at <paramref name="reviveIndex"/> within a run (0 for the first).
        /// </summary>
        /// <remarks>
        /// An index past the end gets the last price rather than failing, so a caller asking after the limit still has a number to show.
        /// </remarks>
        public int CostOf(int reviveIndex) => costs[Mathf.Clamp(reviveIndex, 0, costs.Length - 1)];

#if UNITY_EDITOR
        /// <summary>
        /// Used by the scene builder to stamp the authored numbers onto the asset.
        /// </summary>
        /// <param name="reviveCosts">cost of each revive within one run; its length is the revive limit</param>
        /// <param name="invulnerable">seconds the character cannot be hurt after coming back</param>
        /// <param name="clear">radius around the revive point cleared of hazards, in world units</param>
        /// <remarks>
        /// Stamped rather than left to the field defaults. The asset is created once and kept, so a
        /// changed default never reaches it - the prices in this file went up by six times and the game
        /// went on charging fifty, because the asset written months earlier still said fifty and nothing
        /// ever wrote over it.
        /// </remarks>
        public void SetAuthoredValues(int[] reviveCosts, float invulnerable, float clear)
        {
            costs = reviveCosts;
            invulnerabilitySeconds = invulnerable;
            clearRadius = clear;
        }
#endif
    }
}
