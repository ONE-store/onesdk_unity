using TMPro;

namespace Sample.Game.UI
{
    /// <summary>
    /// Writes whole numbers into a text field without allocating.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The distance readout changes every frame. Formatting it with string.Format or an interpolated
    /// string would hand the collector a new string sixty times a second, which is exactly the garbage
    /// this game is supposed to be free of. The digits are written into a reusable buffer instead and
    /// handed to TextMeshPro as characters.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public sealed class NumberText
    {
        // Long enough for any int, its group separators and a short prefix and suffix.
        const int Capacity = 32;
        const char GroupSeparator = ',';
        const char DecimalPoint = '.';

        readonly char[] characters = new char[Capacity];

        // Scratch space for the digits, kept as a field so it is allocated once rather than per write.
        readonly char[] digitScratch = new char[11];

        int length;
        int lastValue = int.MinValue;
        bool written;

        /// <summary>
        /// Puts <paramref name="value"/> into <paramref name="target"/>, grouped in thousands and followed
        /// by <paramref name="suffix"/>. Does nothing when the value has not changed, because rebuilding
        /// the text mesh is the expensive part.
        /// </summary>
        public void Apply(TMP_Text target, int value, string suffix)
        {
            Apply(target, value, null, suffix);
        }

        /// <summary>
        /// As <see cref="Apply(TMP_Text,int,string)"/>, with text in front of the number too.
        /// </summary>
        public void Apply(TMP_Text target, int value, string prefix, string suffix)
        {
            if (written && value == lastValue)
            {
                return;
            }

            lastValue = value;
            written = true;

            length = 0;
            Append(prefix);
            AppendGrouped(value);
            Append(suffix);

            target.SetCharArray(characters, 0, length);
        }

        /// <summary>
        /// Writes <paramref name="tenths"/> as a number with one decimal place, so 14 reads as "1.4".
        /// </summary>
        /// <remarks>
        /// The speed readout is a float that drifts continuously while the difficulty blends. Quantising
        /// it to tenths before it gets here is what lets the unchanged-value check do its job: the text
        /// mesh is rebuilt when the displayed digit changes rather than on every frame of the blend.
        /// </remarks>
        public void ApplyTenths(TMP_Text target, int tenths, string prefix, string suffix)
        {
            if (written && tenths == lastValue)
            {
                return;
            }

            lastValue = tenths;
            written = true;

            length = 0;
            Append(prefix);

            if (tenths < 0)
            {
                characters[length++] = '-';
                tenths = -tenths;
            }

            AppendGrouped(tenths / 10);
            characters[length++] = DecimalPoint;
            characters[length++] = (char)('0' + tenths % 10);
            Append(suffix);

            target.SetCharArray(characters, 0, length);
        }

        void Append(string text)
        {
            if (text == null)
            {
                return;
            }

            for (int i = 0; i < text.Length; i++)
            {
                characters[length++] = text[i];
            }
        }

        void AppendGrouped(int value)
        {
            bool negative = value < 0;
            uint magnitude = negative ? (uint)-(long)value : (uint)value;

            // Digits come out least significant first, so they are written backwards into the scratch
            // buffer and then copied forwards with the separators in place.
            int digitCount = 0;
            char[] digits = digitScratch;
            do
            {
                digits[digitCount++] = (char)('0' + magnitude % 10);
                magnitude /= 10;
            }
            while (magnitude > 0);

            if (negative)
            {
                characters[length++] = '-';
            }

            for (int i = digitCount - 1; i >= 0; i--)
            {
                characters[length++] = digits[i];
                if (i > 0 && i % 3 == 0)
                {
                    characters[length++] = GroupSeparator;
                }
            }
        }
    }
}
