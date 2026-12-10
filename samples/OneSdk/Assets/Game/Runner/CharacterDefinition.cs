using UnityEngine;
using Sample.Game.Core;

namespace Sample.Game.Runner
{
    /// <summary>
    /// One character: what it looks like and what it can do.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Everything a character is, is data. Adding one is an asset; adding an ability for it to carry is
    /// three lines beside the other abilities. Nothing here is allowed to change forward speed or jump
    /// height, because every gap in the library is measured against those.
    /// </para>
    /// <para>
    /// Nothing here says who owns it either. Characters are unlocked by store subscriptions, and which pass
    /// unlocks which character is written once, in <c>CharacterEntitlements</c> - not as a product id on the
    /// asset, which would be a second copy of the catalog.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Character", fileName = "Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [Tooltip("What the save file records. Renaming the asset or the character must not lose somebody " +
                 "the thing they bought, so this never changes once it has shipped.")]
        [SerializeField] string id = "character";

        [SerializeField] TextKey displayName = TextKey.CharacterDefault;

        [Header("Look")]
        [Tooltip("The two frames the run cycle alternates between.")]
        [SerializeField] Sprite[] runFrames;

        [Tooltip("What the character does standing still: the pack draws a stand and a crouch.")]
        [SerializeField] Sprite[] idleFrames;

        [SerializeField] Sprite jumpSprite;
        [SerializeField] Sprite fallSprite;

        [Tooltip("The pack ships two characters, so the rest are the same art in another colour.")]
        [SerializeField] Color tint = Color.white;

        [Header("Play")]
        [SerializeField] AbilityKind[] abilities = new AbilityKind[0];

        public string Id => id;
        public TextKey DisplayName => displayName;
        public Sprite[] RunFrames => runFrames;
        public Sprite[] IdleFrames => idleFrames;
        public Sprite JumpSprite => jumpSprite;
        public Sprite FallSprite => fallSprite;
        public Color Tint => tint;
        public AbilityKind[] Abilities => abilities;

        /// <summary>
        /// Returns whether this character carries <paramref name="kind"/>.
        /// </summary>
        public bool Has(AbilityKind kind) => System.Array.IndexOf(abilities, kind) >= 0;

#if UNITY_EDITOR
        /// <summary>
        /// Used by the character library builder to stamp the authored character onto the asset.
        /// </summary>
        public void SetAuthoredValues(string characterId, TextKey name, Sprite[] run, Sprite[] idle,
            Sprite jump, Sprite fall, Color colour, AbilityKind[] carried)
        {
            id = characterId;
            displayName = name;
            runFrames = run;
            idleFrames = idle;
            jumpSprite = jump;
            fallSprite = fall;
            tint = colour;
            abilities = carried;
        }
#endif
    }
}
