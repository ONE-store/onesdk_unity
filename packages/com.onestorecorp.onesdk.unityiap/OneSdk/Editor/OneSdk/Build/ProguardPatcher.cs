using System.Text.RegularExpressions;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Registers the ONE store ProGuard rules in the unityLibrary module.
    /// </summary>
    /// <remarks>
    /// Text transformation only, covered by EditMode tests. Thread-safe; it keeps no state.
    /// </remarks>
    public static class ProguardPatcher
    {
        /// <summary>
        /// File in unityLibrary that holds the rules of every enabled module.
        /// </summary>
        public const string RulesFileName = "proguard-onestore.txt";
        /// <summary>
        /// First line of the block this class writes; a later build replaces everything from here to <see cref="EndMarker"/>.
        /// </summary>
        public const string BeginMarker = "# >>> ONE SDK ProGuard rules (auto-generated, do not edit)";
        /// <summary>
        /// Last line of the block this class writes.
        /// </summary>
        public const string EndMarker = "# <<< ONE SDK ProGuard rules";

        static readonly Regex UnityProguardReference = new Regex(@"(['""])proguard-unity\.txt\1", RegexOptions.Compiled);

        /// <summary>
        /// Adds the rules file next to every 'proguard-unity.txt' reference in build.gradle, so a template that lists it
        /// in several build types gets the rules in each. Returns null when already registered or when no reference is
        /// found (the caller falls back to appending).
        /// </summary>
        public static string RegisterInGradle(string gradleText)
        {
            if (string.IsNullOrEmpty(gradleText) || gradleText.Contains(RulesFileName))
            {
                return null;
            }

            if (!UnityProguardReference.IsMatch(gradleText))
            {
                return null;
            }

            return UnityProguardReference.Replace(gradleText, match =>
            {
                var quote = match.Groups[1].Value;
                return $"{match.Value}, {quote}{RulesFileName}{quote}";
            });
        }

        /// <summary>
        /// Appends the ONE store rules block to proguard-unity.txt text exactly once; an existing block is replaced with
        /// the latest rules. Used when build.gradle has no proguard-unity.txt reference to register a separate file next to.
        /// </summary>
        public static string AppendRules(string existingText, string rules)
            => MarkedBlock.Replace(existingText, BeginMarker, EndMarker, $"{BeginMarker}\n{rules.Trim()}\n{EndMarker}\n");
    }
}
