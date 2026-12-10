using Sample.Game.Runner;
using Sample.Game.Shop;

namespace Sample.Game.Core
{
    /// <summary>
    /// Which character the player is using, among the ones they may use.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ownership is not stored here or anywhere else in the save: it is a store subscription, read through
    /// <see cref="CharacterEntitlements"/>. What the save keeps is the choice, and a choice the player can no
    /// longer make - the pass ran out, the save came from another device - falls back to the free character
    /// rather than to nothing.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class CharacterProgress
    {
        /// <summary>
        /// Whether the player may use <paramref name="character"/> right now.
        /// </summary>
        public static bool Owns(CharacterDefinition character) => CharacterEntitlements.Owns(character);

        /// <summary>
        /// The character the player is running as: their choice when they still own it, the free one
        /// otherwise.
        /// </summary>
        public static CharacterDefinition Selected(CharacterRoster roster)
        {
            CharacterDefinition chosen = roster.Find(GameSave.SelectedCharacter);
            return Owns(chosen) ? chosen : roster.Default;
        }

        /// <summary>
        /// Raised after the choice changes, for screens that show which character is in use.
        /// </summary>
        public static event System.Action Changed;

        /// <summary>
        /// Makes <paramref name="character"/> the one the player runs as; ignored when the player does not own it.
        /// </summary>
        public static void Select(CharacterDefinition character)
        {
            if (Owns(character) && GameSave.SelectedCharacter != character.Id)
            {
                GameSave.SelectedCharacter = character.Id;
                Changed?.Invoke();
            }
        }
    }
}
