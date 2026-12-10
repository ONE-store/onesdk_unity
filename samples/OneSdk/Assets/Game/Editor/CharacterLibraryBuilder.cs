using System.IO;
using Sample.Game.Core;
using Sample.Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Writes the characters and the order they are offered in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The pack ships two rabbits, so two of the four are those and the other two are the same art in
    /// another colour with the ability's own effect standing in for a silhouette - the shield draws a ring
    /// and the glider leaves a trail, and both of those had to exist anyway to show what the ability is
    /// doing. Taking a character pack from somewhere else would give four distinct bodies and cost the one
    /// thing this project has been careful about throughout, which is that everything on screen is drawn
    /// in the same hand.
    /// </para>
    /// <para>
    /// No prices. The characters after the first are unlocked by store subscriptions, and which pass is
    /// which character's is written in CharacterEntitlements, not here: a product id on the character
    /// asset would be a second copy of the store catalog.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class CharacterLibraryBuilder
    {
        const string Folder = "Assets/Game/Settings/Characters";
        const string Players = "Assets/ThirdParty/Kenney_JumperPack/PNG/Players/";

        public const string RosterPath = Folder + "/CharacterRoster.asset";

        struct Entry
        {
            public string Id;
            public TextKey Name;
            public string Art;
            public Color Tint;
            public AbilityKind[] Abilities;
        }

        static readonly AbilityKind[] Nothing = new AbilityKind[0];

        static readonly Entry[] Lineup =
        {
            // The one everybody starts with, and the one every gap in the library is measured against.
            new Entry
            {
                Id = "scout", Name = TextKey.CharacterDefault, Art = "bunny2", Tint = Color.white,
                Abilities = Nothing
            },

            new Entry
            {
                Id = "hopper", Name = TextKey.CharacterRabbit, Art = "bunny1", Tint = Color.white,
                Abilities = new[] { AbilityKind.DoubleJump }
            },

            new Entry
            {
                Id = "drifter", Name = TextKey.CharacterGlider, Art = "bunny1",
                Tint = new Color(0.66f, 0.8f, 1f),
                Abilities = new[] { AbilityKind.DoubleJump, AbilityKind.Glide }
            },

            new Entry
            {
                Id = "warden", Name = TextKey.CharacterGuardian, Art = "bunny2",
                Tint = new Color(1f, 0.85f, 0.45f),
                Abilities = new[] { AbilityKind.DoubleJump, AbilityKind.ShortGlide, AbilityKind.Shield }
            }
        };

        [MenuItem("Sample/Rebuild Character Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Folder);

            CharacterDefinition[] built = new CharacterDefinition[Lineup.Length];
            for (int i = 0; i < Lineup.Length; i++)
            {
                built[i] = BuildCharacter(Lineup[i]);
            }

            CharacterRoster roster = LoadOrCreate<CharacterRoster>(RosterPath);
            roster.SetAuthoredValues(built);
            EditorUtility.SetDirty(roster);

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Rebuilt " + built.Length + " characters in " + Folder);
        }

        static CharacterDefinition BuildCharacter(Entry entry)
        {
            CharacterDefinition character =
                LoadOrCreate<CharacterDefinition>(Folder + "/" + entry.Id + ".asset");

            character.SetAuthoredValues(
                entry.Id,
                entry.Name,
                new[]
                {
                    LevelArt.Load(Players + entry.Art + "_walk1.png"),
                    LevelArt.Load(Players + entry.Art + "_walk2.png")
                },

                // Standing and the crouch it drops into. The pack draws both and the game had been using
                // neither, so a character waiting on the title ran on the spot.
                new[]
                {
                    LevelArt.Load(Players + entry.Art + "_stand.png"),
                    LevelArt.Load(Players + entry.Art + "_ready.png")
                },
                LevelArt.Load(Players + entry.Art + "_jump.png"),
                LevelArt.Load(Players + entry.Art + "_jump.png"),
                entry.Tint,
                entry.Abilities);

            EditorUtility.SetDirty(character);
            return character;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
