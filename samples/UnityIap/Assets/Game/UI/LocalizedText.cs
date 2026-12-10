using System.Collections.Generic;
using Sample.Game.Core;
using TMPro;
using UnityEngine;

namespace Sample.Game.UI
{
    /// <summary>
    /// Fills a text field with the words for its key, in the language the player sees.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The scene stores which line of text a label shows, not the line itself. Baking the words in at
    /// build time would ship whichever language the machine that built it happened to use.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] TextKey key;

        // A long text can be laid out in pieces: its blank-line separated sections, and the lines inside one.
        // -1 means the whole thing. The credits use this so one string (which the licence test reads) fills a
        // grid of cards, one card per section and one label per line.
        [SerializeField] int section = -1;
        [SerializeField] int line = -1;

        // Every label that is currently on screen, so a language change can be pushed to them at once.
        static readonly HashSet<LocalizedText> Active = new HashSet<LocalizedText>();

        void OnEnable()
        {
            Active.Add(this);
            Apply();
        }

        void OnDisable()
        {
            Active.Remove(this);
        }

        void Apply()
        {
            GetComponent<TMP_Text>().text = Part(GameText.Get(key), section, line);
        }

        /// <summary>
        /// The given section (split on blank lines) and line of a text; -1 keeps the whole of either.
        /// </summary>
        public static string Part(string text, int section, int line)
        {
            if (section >= 0)
            {
                string[] sections = text.Split(new[] { "\n\n" }, System.StringSplitOptions.None);
                text = section < sections.Length ? sections[section] : string.Empty;
            }

            if (line >= 0)
            {
                string[] lines = text.Split('\n');
                text = line < lines.Length ? lines[line] : string.Empty;
            }

            return text;
        }

        /// <summary>
        /// Re-reads every visible label after the language was switched by hand (the language button in the
        /// settings does this). Labels that are not on screen pick the new words up when they are next enabled.
        /// </summary>
        public static void RefreshAll()
        {
            foreach (LocalizedText text in Active)
            {
                text.Apply();
            }
        }
    }
}
