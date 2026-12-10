using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Every character the game offers, in the order they are shown.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first is the one the player starts with, and it is the one anything falls back to. A saved
    /// selection that names a character this build no longer has - because it was renamed, or removed,
    /// or the save came from a newer version - has to land somewhere, and landing on "the first one" is
    /// the only answer that cannot itself be missing.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Character Roster", fileName = "CharacterRoster")]
    public sealed class CharacterRoster : ScriptableObject
    {
        [SerializeField] CharacterDefinition[] characters = new CharacterDefinition[0];

        public int Count => characters.Length;

        public CharacterDefinition this[int index] => characters[index];

        /// <summary>
        /// The character the player starts with and everything falls back to.
        /// </summary>
        public CharacterDefinition Default => characters[0];

        /// <summary>
        /// Returns the character with this id, or the default one if no such character is in this build.
        /// </summary>
        public CharacterDefinition Find(string id)
        {
            for (int i = 0; i < characters.Length; i++)
            {
                if (characters[i].Id == id)
                {
                    return characters[i];
                }
            }

            return Default;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Used by the character library builder to stamp the lineup onto the asset, first character first.
        /// </summary>
        public void SetAuthoredValues(CharacterDefinition[] lineup)
        {
            characters = lineup;
        }
#endif
    }
}
