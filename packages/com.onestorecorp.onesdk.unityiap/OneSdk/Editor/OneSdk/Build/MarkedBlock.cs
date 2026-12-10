using System;
using UnityEngine;

namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Replaces, adds or removes one auto-generated block between a begin and an end marker line, leaving the rest of
    /// the file alone. Shared by the gradle patchers so that a later build replaces exactly its own block.
    /// </summary>
    /// <remarks>
    /// Thread-safe; it keeps no state.
    /// </remarks>
    static class MarkedBlock
    {
        /// <summary>
        /// Swaps the block between <paramref name="beginMarker"/> and <paramref name="endMarker"/> for
        /// <paramref name="block"/>, or drops it when that is null. Without an existing block, a non-null block is
        /// appended (after a blank line when the text is not empty) and a null one leaves the text unchanged. A begin
        /// marker without an end marker after it (one deleted by hand) logs a warning and leaves the text unchanged, so
        /// the content after it is never taken for the block.
        /// </summary>
        public static string Replace(string text, string beginMarker, string endMarker, string block)
        {
            text = text ?? string.Empty;
            var begin = text.IndexOf(beginMarker, StringComparison.Ordinal);
            if (begin >= 0)
            {
                var end = text.IndexOf(endMarker, begin + beginMarker.Length, StringComparison.Ordinal);
                if (end < 0)
                {
                    Debug.LogWarning($"[ONE SDK] '{beginMarker}' has no '{endMarker}' after it; the file was left unchanged. Restore or remove the marker line.");
                    return text;
                }

                var afterEnd = end + endMarker.Length;
                if (afterEnd + 1 < text.Length && text[afterEnd] == '\r' && text[afterEnd + 1] == '\n')
                {
                    afterEnd += 2;
                }
                else if (afterEnd < text.Length && text[afterEnd] == '\n')
                {
                    afterEnd++;
                }

                if (block == null)
                {
                    // Also take back the blank line that separated the block from the original text.
                    while (begin > 1 && text[begin - 1] == '\n' && text[begin - 2] == '\n')
                    {
                        begin--;
                    }
                }

                return text.Substring(0, begin) + block + text.Substring(afterEnd);
            }

            if (block == null)
            {
                return text;
            }

            if (text.Length > 0 && !text.EndsWith("\n"))
            {
                text += "\n";
            }

            return text + (text.Length > 0 ? "\n" : string.Empty) + block;
        }
    }
}
