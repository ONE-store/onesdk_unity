using System;
using System.Text;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Maps Java enum constant names (USER_CANCELED) to the C# enum members of the same meaning (UserCanceled) and back.
    /// The C# enums mirror the Java ones name for name, so the conversion is purely textual.
    /// </summary>
    internal static class JavaEnum
    {
        /// <summary>
        /// Returns the C# member for a Java constant name, or <paramref name="fallback"/> when there is none.
        /// </summary>
        /// <param name="javaName">Java constant name such as USER_CANCELED, or <see langword="null"/></param>
        /// <param name="fallback">value for a name that is empty, numeric or unknown to the C# enum</param>
        public static T Parse<T>(string javaName, T fallback) where T : struct, Enum
            // A leading letter keeps Enum.TryParse from accepting a number ("3") as a member.
            => !string.IsNullOrEmpty(javaName) && char.IsLetter(javaName[0])
               && Enum.TryParse(ToPascalCase(javaName), out T value) && Enum.IsDefined(typeof(T), value)
                ? value
                : fallback;

        /// <summary>
        /// Returns the Java constant name for a C# member: UserCanceled → USER_CANCELED.
        /// </summary>
        /// <param name="value">a defined member of the C# enum</param>
        public static string ToJavaName<T>(T value) where T : struct, Enum
        {
            var name = value.ToString();
            var builder = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    builder.Append('_');
                }

                builder.Append(char.ToUpperInvariant(name[i]));
            }

            return builder.ToString();
        }

        static string ToPascalCase(string javaName)
        {
            var builder = new StringBuilder(javaName.Length);
            foreach (var part in javaName.Split('_'))
            {
                if (part.Length > 0)
                {
                    builder.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1).ToLowerInvariant());
                }
            }

            return builder.ToString();
        }
    }
}
