using System.Collections.Generic;
using System.Linq;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Adds the ONE SDK dependencies of the enabled modules to the unityLibrary build.gradle: the BOM as a platform and
    /// one implementation line per module, versioned by the BOM.
    /// </summary>
    /// <remarks>
    /// Everything this class writes sits between <see cref="BeginMarker"/> and <see cref="EndMarker"/>, so a later build
    /// can replace or remove exactly its own block and leave the rest of the file alone. Text transformation only,
    /// covered by EditMode tests. Thread-safe; it keeps no state.
    /// </remarks>
    public static class GradleDependenciesPatcher
    {
        // The marker text predates ONE SDK; it stays so that a build replaces a block an earlier plugin version wrote.
        /// <summary>
        /// First line of the block this class writes; a later build replaces everything from here to <see cref="EndMarker"/>.
        /// </summary>
        public const string BeginMarker = "// >>> ONE store Java SDK dependencies (auto-generated, do not edit)";
        /// <summary>
        /// Last line of the block this class writes.
        /// </summary>
        public const string EndMarker = "// <<< ONE store Java SDK dependencies";

        /// <summary>
        /// Appends a dependencies block with one platform line per BOM and one implementation line per spec exactly
        /// once; an existing block is replaced. With no spec, a block left by an earlier build is removed — a BOM alone
        /// adds nothing to the app.
        /// </summary>
        /// <param name="platformSpecs">BOM coordinates with a version; blank and duplicate entries are skipped</param>
        /// <param name="androidPackageSpecs">library coordinates, usually without a version; blank and duplicate entries are skipped</param>
        public static string Apply(string gradleText, IEnumerable<string> platformSpecs, IEnumerable<string> androidPackageSpecs)
        {
            var specs = Clean(androidPackageSpecs);
            if (specs.Count == 0)
            {
                return Remove(gradleText);
            }

            var lines = Clean(platformSpecs).Select(s => $"    implementation platform('{s}')")
                .Concat(specs.Select(s => $"    implementation '{s}'"));
            var block = $"{BeginMarker}\ndependencies {{\n{string.Join("\n", lines)}\n}}\n{EndMarker}\n";
            return MarkedBlock.Replace(gradleText, BeginMarker, EndMarker, block);
        }

        /// <summary>
        /// Removes the block of an earlier build. Text without one is returned unchanged, so a build.gradle that was
        /// never patched (or that a developer maintains by hand) is never touched.
        /// </summary>
        public static string Remove(string gradleText) => MarkedBlock.Replace(gradleText, BeginMarker, EndMarker, null);

        static List<string> Clean(IEnumerable<string> specs)
            => (specs ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList();
    }
}
