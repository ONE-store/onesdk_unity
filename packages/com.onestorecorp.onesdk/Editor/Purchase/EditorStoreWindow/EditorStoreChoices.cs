using System;
using System.Collections.Generic;
using OneStoreCorp.Sdk.Purchase;
using UnityEditor;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// What the Editor Store window chose: the scenario for the next request, the owned products and the delay. Kept for
    /// the editor session, applied to <see cref="EditorStore"/> when Play starts and at once while playing.
    /// </summary>
    /// <remarks>
    /// Play resets the editor store at every start; <see cref="EditorStore.PlayStarted"/> then calls <see cref="Apply"/>,
    /// so a choice made before Play still holds. The choices live in <see cref="SessionState"/> so that they outlast the
    /// domain reload of entering Play. Not thread-safe; used from the Unity main thread only.
    /// </remarks>
    [InitializeOnLoad]
    static class EditorStoreChoices
    {
        const string SessionKey = "OneStoreCorp.Sdk.EditorStoreChoices";

        [Serializable]
        sealed class Data
        {
            public int scenario = -1;
            public int screen;
            public float delay;
            public List<string> ownedIds = new List<string>();
            public List<int> ownedStates = new List<int>();
        }

        static Data _data;

        static EditorStoreChoices()
        {
            EditorStore.PlayStarted = Apply;
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingPlayMode)
                {
                    ForgetUsedScenario(true);
                }
            };
        }

        static Data Current
        {
            get
            {
                if (_data == null)
                {
                    var json = SessionState.GetString(SessionKey, null);
                    _data = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json) ?? new Data();
                }

                return _data;
            }
        }

        static void Save() => SessionState.SetString(SessionKey, JsonUtility.ToJson(Current));

        /// <summary>
        /// The scenario for the next request, or null for a normal one.
        /// </summary>
        internal static EditorScenario? Scenario => Current.scenario < 0 ? (EditorScenario?)null : (EditorScenario)Current.scenario;

        /// <summary>
        /// How the ONE store sign-in or install/update screen ends with <see cref="EditorScenario.NeedLogin"/> or
        /// <see cref="EditorScenario.NeedUpdate"/>.
        /// </summary>
        internal static EditorScreen Screen => (EditorScreen)Current.screen;

        /// <summary>
        /// Seconds every answer waits.
        /// </summary>
        internal static float Delay => Current.delay;

        /// <summary>
        /// Chooses how the next request ends; null for a normal one. Arms the editor store at once while playing.
        /// </summary>
        internal static void SetScenario(EditorScenario? scenario, EditorScreen screen, bool playing)
        {
            Current.scenario = scenario.HasValue ? (int)scenario.Value : -1;
            Current.screen = (int)screen;
            Save();
            if (!playing)
            {
                return;
            }

            if (scenario.HasValue)
            {
                EditorStore.Next(scenario.Value, screen);
            }
            else
            {
                EditorStore.State.Next = null;
                EditorStore.State.NextScreen = EditorScreen.Succeed;
            }
        }

        /// <summary>
        /// Sets the seconds every answer waits. Applies at once while playing.
        /// </summary>
        internal static void SetDelay(float seconds, bool playing)
        {
            Current.delay = Mathf.Max(0f, seconds);
            Save();
            if (playing)
            {
                EditorStore.Delay = Current.delay;
            }
        }

        /// <summary>
        /// What the player owns of a product, or null when not owned.
        /// </summary>
        /// <param name="productId">the product id in the chosen store</param>
        internal static EditorOwnership? OwnershipOf(string productId)
        {
            var index = Current.ownedIds.IndexOf(productId);
            return index < 0 ? (EditorOwnership?)null : (EditorOwnership)Current.ownedStates[index];
        }

        /// <summary>
        /// Sets what the player owns of a product; null takes it away. Applies at once while playing.
        /// </summary>
        /// <param name="productId">the product id in the chosen store</param>
        /// <param name="ownership">the state, or null for not owned</param>
        /// <param name="playing">whether the editor is in Play mode</param>
        internal static void SetOwnership(string productId, EditorOwnership? ownership, bool playing)
        {
            var index = Current.ownedIds.IndexOf(productId);
            if (index >= 0)
            {
                Current.ownedIds.RemoveAt(index);
                Current.ownedStates.RemoveAt(index);
            }

            if (ownership.HasValue)
            {
                Current.ownedIds.Add(productId);
                Current.ownedStates.Add((int)ownership.Value);
            }

            Save();
            if (playing && (ownership.HasValue || index >= 0))
            {
                EditorStore.Own(productId, ownership ?? EditorOwnership.Expired);
            }
        }

        /// <summary>
        /// Gives the editor store everything chosen: the delay, the owned products and the scenario.
        /// </summary>
        internal static void Apply()
        {
            EditorStore.Delay = Current.delay;
            for (var i = 0; i < Current.ownedIds.Count; i++)
            {
                EditorStore.Own(Current.ownedIds[i], (EditorOwnership)Current.ownedStates[i]);
            }

            if (Scenario.HasValue)
            {
                EditorStore.Next(Scenario.Value, Screen);
            }
        }

        /// <summary>
        /// Goes back to a normal next request once the editor store has used the chosen scenario, since a scenario ends
        /// one request.
        /// </summary>
        /// <param name="playing">whether the editor is in Play mode; outside it nothing has been used</param>
        /// <returns>
        /// Whether the scenario was used and so cleared.
        /// </returns>
        internal static bool ForgetUsedScenario(bool playing)
        {
            if (!playing || !Scenario.HasValue || EditorStore.State.Next.HasValue)
            {
                return false;
            }

            Current.scenario = -1;
            Current.screen = (int)EditorScreen.Succeed;
            Save();
            return true;
        }

        /// <summary>
        /// Clears every choice and the editor store itself.
        /// </summary>
        internal static void Clear()
        {
            _data = new Data();
            Save();
            EditorStore.Reset();
        }
    }
}
